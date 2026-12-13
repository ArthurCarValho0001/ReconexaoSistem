using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace Reconexao.Api;

// Motor do 3FM com Propósito (D31, docs/T10_3FM_ESPECIFICACAO.md).
// Sem expressões livres: somente a média ponderada normalizada aprovada,
// R = 100 × Σ(resposta × peso) / (4 × Σ pesos), por dimensão e por pilar.
public sealed record ThreeFmDimension(string Key, string Name);
public sealed record ThreeFmBand(decimal Min, decimal Max, string Name, string Text);
public sealed record ThreeFmOption(string Value, int Score);
public sealed record ThreeFmQuestion(string QuestionId, string Dimension, string Pillar, decimal Weight, bool Reverse, IReadOnlyList<ThreeFmOption> Options);
public sealed record ThreeFmFeedback(string Target, string Band, string Text);
public sealed record ThreeFmDefinition(bool Synthetic, IReadOnlyList<ThreeFmDimension> Dimensions, IReadOnlyList<ThreeFmBand> Bands,
    IReadOnlyList<ThreeFmQuestion> Questions, IReadOnlyList<ThreeFmFeedback>? Feedbacks = null);

public sealed record ThreeFmIssue(string Code, string? Detail = null);
public sealed record ThreeFmFormQuestion(string QuestionId, string Title, bool Required, string? ChoiceType, IReadOnlyList<string> Options, bool HasOther);
public sealed record ThreeFmInstrument(string Title, IReadOnlyList<ThreeFmFormQuestion> Questions, bool Valid);

public sealed record ThreeFmScore(string Key, string Name, int QuestionCount, decimal Numerator, decimal Denominator, decimal Percent,
    decimal Display, string Band, int BandIndex, string Text, bool RoundedAtBoundary);
public sealed record ThreeFmCalculation(IReadOnlyList<ThreeFmScore> Dimensions, IReadOnlyList<ThreeFmScore> Pillars,
    IReadOnlyList<string> PillarHighlights, IReadOnlyList<string> PillarOpportunities,
    IReadOnlyList<string> DimensionHighlights, IReadOnlyList<string> DimensionOpportunities);

public sealed class ThreeFmAnswerException(string code, string? detail = null) : Exception(code)
{
    public string Code { get; } = code;
    public string? Detail { get; } = detail;
}

public static partial class ThreeFmEngine
{
    public const int QuestionCount = 40;
    public const int DimensionCount = 5;
    public const int MaxScore = 4;
    public const decimal MaxWeight = 100m;
    public const int MaxTextLength = 1000;
    public static readonly IReadOnlyList<(string Key, string Name)> Pillars = [("fe", "Fé"), ("forma", "Forma"), ("forca", "Força"), ("mudanca", "Mudança")];

    // Faixas e textos-base aprovados (T10 §3). Limite inferior inclusivo, superior exclusivo; 100 inclusivo.
    public static readonly IReadOnlyList<ThreeFmBand> ApprovedBands =
    [
        new(0, 20, "Despertar", "Suas respostas indicam uma oportunidade de dedicar mais atenção a esta área. Pequenas atitudes podem iniciar um processo significativo de transformação."),
        new(20, 40, "Reconexão", "Você está construindo uma conexão mais consciente com esta área da sua vida. Continue desenvolvendo hábitos que favoreçam seu crescimento."),
        new(40, 60, "Desenvolvimento", "Suas respostas demonstram avanços importantes. A continuidade e a prática podem contribuir para fortalecer ainda mais essa dimensão."),
        new(60, 80, "Fortalecimento", "Você demonstra uma percepção positiva nesta área. Preserve as atitudes que contribuíram para esse resultado e continue evoluindo."),
        new(80, 100, "Plenitude", "Suas respostas indicam uma área percebida como fortalecida. Continue cultivando esse equilíbrio e reconhecendo novas oportunidades de crescimento."),
    ];

    public static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web) { MaxDepth = 16 };

    [GeneratedRegex("^[a-z0-9][a-z0-9_-]{0,39}$")]
    private static partial Regex KeyPattern();

    public static ThreeFmInstrument ReadInstrument(string snapshot)
    {
        try
        {
            using var document = JsonDocument.Parse(snapshot);
            var root = document.RootElement;
            var title = root.TryGetProperty("info", out var info) && info.ValueKind == JsonValueKind.Object ? GoogleTransport.String(info, "title") : "";
            if (!root.TryGetProperty("items", out var items) || items.ValueKind != JsonValueKind.Array) return new(title, [], false);
            var questions = new List<ThreeFmFormQuestion>();
            foreach (var item in items.EnumerateArray())
            {
                if (item.ValueKind != JsonValueKind.Object || !item.TryGetProperty("questionItem", out var qi) || qi.ValueKind != JsonValueKind.Object ||
                    !qi.TryGetProperty("question", out var q) || q.ValueKind != JsonValueKind.Object) return new(title, [], false);
                var id = GoogleTransport.String(q, "questionId");
                var required = q.TryGetProperty("required", out var r) && r.ValueKind == JsonValueKind.True;
                string? type = null; var options = new List<string>(); var other = false;
                if (q.TryGetProperty("choiceQuestion", out var choice) && choice.ValueKind == JsonValueKind.Object)
                {
                    type = GoogleTransport.String(choice, "type");
                    if (choice.TryGetProperty("options", out var list) && list.ValueKind == JsonValueKind.Array)
                        foreach (var option in list.EnumerateArray())
                        {
                            if (option.ValueKind != JsonValueKind.Object) return new(title, [], false);
                            if (option.TryGetProperty("isOther", out var isOther) && isOther.ValueKind == JsonValueKind.True) { other = true; continue; }
                            options.Add(GoogleTransport.String(option, "value"));
                        }
                }
                questions.Add(new(id, GoogleTransport.String(item, "title"), required, type, options, other));
            }
            return new(title, questions, true);
        }
        catch (JsonException) { return new("", [], false); }
    }

    // Formato aceito no cadastro: somente perguntas obrigatórias de escolha única, sem "Outro".
    public static bool InstrumentSupported(ThreeFmInstrument instrument) =>
        instrument.Valid && instrument.Questions.Count > 0 && instrument.Questions.All(q =>
            !string.IsNullOrWhiteSpace(q.QuestionId) && q.Required && q.ChoiceType == "RADIO" && !q.HasOther && q.Options.Count > 0 &&
            q.Options.All(o => !string.IsNullOrWhiteSpace(o)) && q.Options.Distinct(StringComparer.Ordinal).Count() == q.Options.Count) &&
        instrument.Questions.Select(q => q.QuestionId).Distinct(StringComparer.Ordinal).Count() == instrument.Questions.Count;

    private static bool Scale(decimal value, int digits) => decimal.Round(value, digits) == value;

    public static IReadOnlyList<ThreeFmIssue> Validate(ThreeFmDefinition? definition, ThreeFmInstrument instrument)
    {
        var issues = new List<ThreeFmIssue>();
        if (definition is null) { issues.Add(new("definition_missing")); return issues; }
        if (!InstrumentSupported(instrument)) issues.Add(new("form_unsupported"));
        if (instrument.Questions.Count != QuestionCount) issues.Add(new("form_question_count", instrument.Questions.Count.ToString(System.Globalization.CultureInfo.InvariantCulture)));

        var dimensions = definition.Dimensions ?? [];
        if (dimensions.Count != DimensionCount) issues.Add(new("dimension_count", dimensions.Count.ToString(System.Globalization.CultureInfo.InvariantCulture)));
        var dimensionKeys = new HashSet<string>(StringComparer.Ordinal);
        var dimensionNames = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var dimension in dimensions)
        {
            if (dimension is null || dimension.Key is null || !KeyPattern().IsMatch(dimension.Key)) { issues.Add(new("dimension_key_invalid", dimension?.Key)); continue; }
            if (!dimensionKeys.Add(dimension.Key)) issues.Add(new("dimension_key_duplicate", dimension.Key));
            if (string.IsNullOrWhiteSpace(dimension.Name) || dimension.Name.Trim().Length > 80) issues.Add(new("dimension_name_invalid", dimension.Key));
            else if (!dimensionNames.Add(dimension.Name.Trim())) issues.Add(new("dimension_name_duplicate", dimension.Key));
        }

        var bands = definition.Bands ?? [];
        if (bands.Count is < 2 or > 10 || bands.Any(b => b is null)) issues.Add(new("band_count"));
        else
        {
            var bandNames = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            for (var i = 0; i < bands.Count; i++)
            {
                var band = bands[i];
                if (!Scale(band.Min, 2) || !Scale(band.Max, 2) || band.Min < 0 || band.Max > 100 || band.Min >= band.Max) issues.Add(new("band_limits_invalid", band.Name));
                if (i == 0 && band.Min != 0) issues.Add(new("band_gap", band.Name));
                if (i > 0 && band.Min != bands[i - 1].Max) issues.Add(new(band.Min < bands[i - 1].Max ? "band_overlap" : "band_gap", band.Name));
                if (i == bands.Count - 1 && band.Max != 100) issues.Add(new("band_gap", band.Name));
                if (string.IsNullOrWhiteSpace(band.Name) || band.Name.Trim().Length > 40) issues.Add(new("band_name_invalid", band.Name));
                else if (!bandNames.Add(band.Name.Trim())) issues.Add(new("band_name_duplicate", band.Name));
                if (string.IsNullOrWhiteSpace(band.Text) || band.Text.Length > MaxTextLength) issues.Add(new("band_text_invalid", band.Name));
            }
        }

        var questions = definition.Questions ?? [];
        var form = instrument.Questions.ToDictionary(q => q.QuestionId, StringComparer.Ordinal);
        var mapped = new HashSet<string>(StringComparer.Ordinal);
        var pillarKeys = Pillars.Select(p => p.Key).ToHashSet(StringComparer.Ordinal);
        var dimensionUse = new HashSet<string>(StringComparer.Ordinal);
        var pillarUse = new HashSet<string>(StringComparer.Ordinal);
        if (questions.Count != QuestionCount) issues.Add(new("question_count", questions.Count.ToString(System.Globalization.CultureInfo.InvariantCulture)));
        foreach (var question in questions)
        {
            if (question is null || string.IsNullOrWhiteSpace(question.QuestionId)) { issues.Add(new("question_id_missing")); continue; }
            var id = question.QuestionId;
            if (!mapped.Add(id)) { issues.Add(new("question_duplicate", id)); continue; }
            if (!form.TryGetValue(id, out var formQuestion)) { issues.Add(new("question_not_in_form", id)); continue; }
            if (question.Dimension is null || !dimensionKeys.Contains(question.Dimension)) issues.Add(new("question_dimension_invalid", id)); else dimensionUse.Add(question.Dimension);
            if (question.Pillar is null || !pillarKeys.Contains(question.Pillar)) issues.Add(new("question_pillar_invalid", id)); else pillarUse.Add(question.Pillar);
            if (question.Weight <= 0 || question.Weight > MaxWeight || !Scale(question.Weight, 4)) issues.Add(new("question_weight_invalid", id));
            var options = question.Options ?? [];
            var values = new HashSet<string>(StringComparer.Ordinal);
            foreach (var option in options)
            {
                if (option is null || option.Value is null) { issues.Add(new("option_invalid", id)); continue; }
                if (!values.Add(option.Value)) issues.Add(new("option_duplicate", id));
                if (!formQuestion.Options.Contains(option.Value, StringComparer.Ordinal)) issues.Add(new("option_not_in_form", id));
                if (option.Score is < 0 or > MaxScore) issues.Add(new("option_score_invalid", id));
            }
            if (formQuestion.Options.Any(value => !values.Contains(value))) issues.Add(new("option_unmapped", id));
        }
        foreach (var question in instrument.Questions.Where(q => !mapped.Contains(q.QuestionId))) issues.Add(new("question_unmapped", question.QuestionId));
        foreach (var key in dimensionKeys.Where(k => !dimensionUse.Contains(k))) issues.Add(new("dimension_empty", key));
        foreach (var (key, _) in Pillars.Where(p => !pillarUse.Contains(p.Key))) issues.Add(new("pillar_empty", key));

        var targets = dimensionKeys.Select(k => "dimension:" + k).Concat(Pillars.Select(p => "pillar:" + p.Key)).ToHashSet(StringComparer.Ordinal);
        var bandSet = bands.Where(b => b is not null).Select(b => b.Name).ToHashSet(StringComparer.Ordinal);
        var feedbackKeys = new HashSet<string>(StringComparer.Ordinal);
        foreach (var feedback in definition.Feedbacks ?? [])
        {
            if (feedback is null || feedback.Target is null || !targets.Contains(feedback.Target) || feedback.Band is null || !bandSet.Contains(feedback.Band))
            { issues.Add(new("feedback_target_invalid", feedback?.Target)); continue; }
            if (!feedbackKeys.Add(feedback.Target + "|" + feedback.Band)) issues.Add(new("feedback_duplicate", feedback.Target));
            if (string.IsNullOrWhiteSpace(feedback.Text) || feedback.Text.Length > MaxTextLength) issues.Add(new("feedback_text_invalid", feedback.Target));
        }
        return issues;
    }

    public static string Canonical(ThreeFmDefinition definition) => JsonSerializer.Serialize(new ThreeFmDefinition(
        definition.Synthetic,
        definition.Dimensions.Select(d => new ThreeFmDimension(d.Key, d.Name.Trim())).ToArray(),
        definition.Bands.Select(b => new ThreeFmBand(b.Min, b.Max, b.Name.Trim(), b.Text.Trim())).ToArray(),
        definition.Questions.Select(q => new ThreeFmQuestion(q.QuestionId, q.Dimension, q.Pillar, q.Weight, q.Reverse,
            q.Options.Select(o => new ThreeFmOption(o.Value, o.Score)).ToArray())).ToArray(),
        (definition.Feedbacks ?? []).Select(f => new ThreeFmFeedback(f.Target, f.Band, f.Text.Trim())).ToArray()), Json);

    public static ThreeFmDefinition? Parse(string json)
    {
        try { return JsonSerializer.Deserialize<ThreeFmDefinition>(json, Json); }
        catch (JsonException) { return null; }
    }

    // Lê a resposta do Google Forms: uma única alternativa textual por pergunta.
    public static IReadOnlyDictionary<string, string> ExtractAnswers(JsonElement response)
    {
        if (!response.TryGetProperty("answers", out var answers) || answers.ValueKind != JsonValueKind.Object) throw new ThreeFmAnswerException("answers_missing");
        var result = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var property in answers.EnumerateObject())
        {
            var answer = property.Value;
            if (answer.ValueKind != JsonValueKind.Object || !answer.TryGetProperty("textAnswers", out var text) || text.ValueKind != JsonValueKind.Object ||
                !text.TryGetProperty("answers", out var values) || values.ValueKind != JsonValueKind.Array || values.GetArrayLength() != 1 ||
                values[0].ValueKind != JsonValueKind.Object || !values[0].TryGetProperty("value", out var value) || value.ValueKind != JsonValueKind.String)
                throw new ThreeFmAnswerException("answer_format_invalid", property.Name);
            result[property.Name] = value.GetString()!;
        }
        return result;
    }

    public static ThreeFmCalculation Calculate(ThreeFmDefinition definition, IReadOnlyDictionary<string, string> answers)
    {
        var scored = new List<(ThreeFmQuestion Question, int Score)>();
        foreach (var question in definition.Questions)
        {
            if (!answers.TryGetValue(question.QuestionId, out var value)) throw new ThreeFmAnswerException("answers_incomplete", question.QuestionId);
            var option = question.Options.SingleOrDefault(o => string.Equals(o.Value, value, StringComparison.Ordinal))
                ?? throw new ThreeFmAnswerException("answer_unknown_option", question.QuestionId);
            if (option.Score is < 0 or > MaxScore) throw new ThreeFmAnswerException("answer_score_invalid", question.QuestionId);
            scored.Add((question, question.Reverse ? MaxScore - option.Score : option.Score));
        }
        var known = definition.Questions.Select(q => q.QuestionId).ToHashSet(StringComparer.Ordinal);
        var unexpected = answers.Keys.FirstOrDefault(k => !known.Contains(k));
        if (unexpected is not null) throw new ThreeFmAnswerException("answer_unexpected", unexpected);

        var dimensions = definition.Dimensions.Select(d => Score(definition, "dimension:" + d.Key, d.Key, d.Name, scored.Where(s => s.Question.Dimension == d.Key))).ToArray();
        var pillars = Pillars.Select(p => Score(definition, "pillar:" + p.Key, p.Key, p.Name, scored.Where(s => s.Question.Pillar == p.Key))).ToArray();
        return new(dimensions, pillars, Extremes(pillars, true), Extremes(pillars, false), Extremes(dimensions, true), Extremes(dimensions, false));
    }

    private static ThreeFmScore Score(ThreeFmDefinition definition, string target, string key, string name, IEnumerable<(ThreeFmQuestion Question, int Score)> items)
    {
        var list = items.ToArray();
        var weights = list.Sum(x => x.Question.Weight);
        if (list.Length == 0 || weights <= 0) throw new ThreeFmAnswerException("denominator_zero", key);
        var numerator = list.Sum(x => x.Score * x.Question.Weight);
        var denominator = MaxScore * weights;
        var percent = 100m * numerator / denominator;
        // Classifica pela razão exata (100 × N ≥ limite × D), nunca pelo valor arredondado.
        var index = -1;
        for (var i = 0; i < definition.Bands.Count; i++)
        {
            var band = definition.Bands[i];
            var last = i == definition.Bands.Count - 1;
            if (100m * numerator >= band.Min * denominator && (last ? 100m * numerator <= band.Max * denominator : 100m * numerator < band.Max * denominator)) { index = i; break; }
        }
        if (index < 0) throw new ThreeFmAnswerException("band_not_found", key);
        var chosen = definition.Bands[index];
        var display = decimal.Round(percent, 2, MidpointRounding.AwayFromZero);
        var boundary = display != percent && definition.Bands.Any(b => b.Min > 0 && b.Min == display && 100m * numerator < b.Min * denominator);
        var text = (definition.Feedbacks ?? []).FirstOrDefault(f => f.Target == target && f.Band == chosen.Name)?.Text ?? chosen.Text;
        return new(key, name, list.Length, numerator, denominator, percent, display, chosen.Name, index, text, boundary);
    }

    // Empates reais: comparação exata das razões N/D por multiplicação cruzada, sem arredondar.
    private static string[] Extremes(IReadOnlyList<ThreeFmScore> scores, bool highest)
    {
        if (scores.Count == 0) return [];
        var best = scores[0];
        foreach (var score in scores.Skip(1))
        {
            var comparison = Compare(score, best);
            if (highest ? comparison > 0 : comparison < 0) best = score;
        }
        return scores.Where(s => Compare(s, best) == 0).Select(s => s.Key).ToArray();
    }

    public static int Compare(ThreeFmScore a, ThreeFmScore b) => (a.Numerator * b.Denominator).CompareTo(b.Numerator * a.Denominator);

    public static string Hash(string value) => GoogleIntegration.Hash(value);

    public static string Describe(IEnumerable<ThreeFmIssue> issues)
    {
        var builder = new StringBuilder();
        foreach (var issue in issues) builder.Append(issue.Code).Append(issue.Detail is null ? "" : ":" + issue.Detail).Append(';');
        return builder.ToString();
    }
}
