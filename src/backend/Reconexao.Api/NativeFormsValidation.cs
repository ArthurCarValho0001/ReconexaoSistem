using System.Globalization;

namespace Reconexao.Api;

public static class NativeFormsValidation
{
    private static readonly HashSet<string> Kinds = ["initial", "followup", "common", "day", "threefm"];
    private static readonly HashSet<string> Types = ["short", "long", "single", "multiple", "boolean", "scale"];
    public static IReadOnlyList<string> Validate(NativeFormInput input, bool publishing)
    {
        var errors = new List<string>();
        if (!Kinds.Contains(input.Kind) || string.IsNullOrWhiteSpace(input.ActivityId) || input.ActivityId.Length > 100 || input.ActivityId.Any(c => !(char.IsAsciiLetterOrDigit(c) || c is '-' or '_'))) errors.Add("activity_invalid");
        if ((input.Kind == "day") != input.DayDate.HasValue) errors.Add("day_date_invalid");
        if (input.ModuleId.HasValue && input.LessonId.HasValue || input.Kind != "common" && (input.ModuleId.HasValue || input.LessonId.HasValue)) errors.Add("placement_invalid");
        if (input.OpensAt.HasValue && input.ClosesAt.HasValue && input.OpensAt >= input.ClosesAt) errors.Add("window_invalid");
        var content = input.Content;
        if (content is null || string.IsNullOrWhiteSpace(content.Title) || content.Title.Length > 200 || content.Description is null || content.Description.Length > 4000) { errors.Add("content_invalid"); return errors; }
        if (content.Questions is null || content.Questions.Count > 100 || publishing && content.Questions.Count == 0) { errors.Add("question_count"); return errors; }
        var ids = new HashSet<string>(StringComparer.Ordinal);
        foreach (var q in content.Questions)
        {
            if (q is null || string.IsNullOrWhiteSpace(q.Id) || q.Id.Length > 80 || !ids.Add(q.Id) || string.IsNullOrWhiteSpace(q.Title) || q.Title.Length > 2000 || !Types.Contains(q.Type)) { errors.Add("question_invalid"); continue; }
            var opts = q.Options ?? [];
            if (opts.Count > 30 || opts.Any(o => o is null || string.IsNullOrWhiteSpace(o.Id) || o.Id.Length > 80 || string.IsNullOrWhiteSpace(o.Label) || o.Label.Length > 500) || opts.Where(o => o is not null).Select(o => o.Id).Distinct(StringComparer.Ordinal).Count() != opts.Count) errors.Add("options_invalid");
            if (q.Type is "single" or "multiple" && opts.Count < 2) errors.Add("options_required");
            if (q.Type is not ("single" or "multiple") && opts.Count != 0) errors.Add("options_not_allowed");
            if (q.Type == "scale" && (q.Min is null || q.Max is null || q.Min < -1000 || q.Max > 1000 || q.Min >= q.Max)) errors.Add("scale_invalid");
            if (input.Kind is "initial" or "followup" or "day" or "threefm" && !q.Required) errors.Add("required_question");
        }
        if (publishing && input.Kind == "day" && content.Questions.Count != 5) errors.Add("day_five_questions");
        if (publishing && input.Kind == "threefm" && errors.Count == 0)
            errors.AddRange(ThreeFmEngine.Validate(Definition(content), Instrument(content)).Select(x => x.Code));
        return errors;
    }
    public static ThreeFmDefinition Definition(NativeContent c) => new(c.Synthetic, c.Dimensions ?? [], ThreeFmEngine.ApprovedBands,
        c.Questions.Select(q => new ThreeFmQuestion(q.Id, q.Dimension ?? "", q.Pillar ?? "", q.Weight, q.Reverse, (q.Options ?? []).Select(o => new ThreeFmOption(o.Id, o.Value ?? -1)).ToArray())).ToArray(), c.Feedbacks);
    public static ThreeFmInstrument Instrument(NativeContent c) => new(c.Title, c.Questions.Select(q => new ThreeFmFormQuestion(q.Id, q.Title, q.Required, q.Type == "single" ? "RADIO" : null, (q.Options ?? []).Select(o => o.Id).ToArray(), false)).ToArray(), true);
    public static IReadOnlyList<string> Answers(NativeContent content, IReadOnlyDictionary<string, string[]>? answers, bool final)
    {
        var errors = new List<string>();
        if (answers is null || answers.Count > 100) return ["answers_invalid"];
        var known = content.Questions.ToDictionary(q => q.Id, StringComparer.Ordinal);
        foreach (var (id, values) in answers)
        {
            if (!known.TryGetValue(id, out var q) || values is null || values.Length > 30 || values.Any(v => v is null || v.Length > 10000 || v.Contains('\0'))) { errors.Add("answer_invalid"); continue; }
            if (values.Distinct(StringComparer.Ordinal).Count() != values.Length || q.Type != "multiple" && values.Length > 1) errors.Add("answer_count");
            if (q.Type is "single" or "multiple" && values.Any(v => !(q.Options ?? []).Any(o => o.Id == v))) errors.Add("answer_unknown_option");
            if (q.Type == "boolean" && values.Any(v => v is not ("true" or "false"))) errors.Add("answer_boolean");
            if (q.Type == "short" && values.Any(v => v.Length > 500)) errors.Add("answer_too_long");
            if (q.Type == "scale" && values.Any(v => !decimal.TryParse(v, NumberStyles.AllowLeadingSign | NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out var number) || number < q.Min || number > q.Max)) errors.Add("answer_scale");
        }
        if (final && content.Questions.Any(q => q.Required && (!answers.TryGetValue(q.Id, out var a) || a is null || a.Length == 0 || a.All(string.IsNullOrWhiteSpace)))) errors.Add("answers_incomplete");
        return errors;
    }
    public static object Calculate(NativeContent content, IReadOnlyDictionary<string, string[]> answers)
    {
        var definition = Definition(content);
        var mapped = answers.ToDictionary(x => x.Key, x => x.Value.Single(), StringComparer.Ordinal);
        var calculation = ThreeFmEngine.Calculate(definition, mapped);
        var weighted = definition.Questions.Sum(q => (q.Reverse ? 4 - q.Options.Single(o => o.Value == mapped[q.QuestionId]).Score : q.Options.Single(o => o.Value == mapped[q.QuestionId]).Score) * q.Weight);
        var denominator = 4 * definition.Questions.Sum(q => q.Weight);
        var percent = 100 * weighted / denominator;
        var band = ThreeFmEngine.ApprovedBands.First(b => 100m * weighted >= b.Min * denominator && (b.Max == 100 ? 100m * weighted <= b.Max * denominator : 100m * weighted < b.Max * denominator));
        return new { general = new { numerator = weighted, denominator, percent, display = decimal.Round(percent, 2, MidpointRounding.AwayFromZero), band = band.Name, text = band.Text }, calculation.Dimensions, calculation.Pillars, calculation.PillarHighlights, calculation.PillarOpportunities, calculation.DimensionHighlights, calculation.DimensionOpportunities };
    }
}
