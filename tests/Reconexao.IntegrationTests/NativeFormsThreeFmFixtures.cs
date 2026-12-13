using System.Text.Json;
using Reconexao.Api;

namespace Reconexao.IntegrationTests;

// Fixtures SINTÉTICAS do 3FM. Não representam o instrumento oficial: dimensões, vínculos e
// pilares abaixo existem apenas para exercitar o motor e a infraestrutura em Test.
internal static class NativeFormsThreeFmFixtures
{
    public static readonly string[] Scale = ["Nunca", "Raramente", "Às vezes", "Frequentemente", "Sempre"];
    public static string Q(int i) => "q" + i.ToString("00", System.Globalization.CultureInfo.InvariantCulture);
    // Dimensões com quantidades diferentes de perguntas: 12, 8, 6, 8 e 6.
    public static string Dimension(int i) => i <= 12 ? "d1" : i <= 20 ? "d2" : i <= 26 ? "d3" : i <= 34 ? "d4" : "d5";
    public static string Pillar(int i) => i <= 10 ? "fe" : i <= 20 ? "forma" : i <= 30 ? "forca" : "mudanca";

    public static object Snapshot(string formId, int count = ThreeFmEngine.QuestionCount, bool other = false, string type = "RADIO") => new
    {
        formId, info = new { title = "3FM SINTÉTICO — fixture de teste, não oficial" },
        responderUri = "https://docs.google.com/forms/d/e/" + formId + "/viewform",
        settings = new { emailCollectionType = "VERIFIED" },
        items = Enumerable.Range(1, count).Select(i => new
        {
            title = "Pergunta sintética " + i,
            questionItem = new { question = new { questionId = Q(i), required = true, choiceQuestion = new
            {
                type,
                options = Scale.Select(v => (object)new { value = v }).Concat(other && i == 1 ? new object[] { new { isOther = true } } : Array.Empty<object>()).ToArray()
            } } }
        }).ToArray()
    };

    public static ThreeFmInstrument Instrument(int count = ThreeFmEngine.QuestionCount) =>
        ThreeFmEngine.ReadInstrument(JsonSerializer.Serialize(Snapshot("FICTICIO_3FM", count)));

    public static ThreeFmDefinition Definition(bool synthetic = true, Func<int, decimal>? weight = null, Func<int, bool>? reverse = null) => new(
        synthetic,
        Enumerable.Range(1, 5).Select(i => new ThreeFmDimension("d" + i, "Dimensão sintética " + i)).ToArray(),
        ThreeFmEngine.ApprovedBands,
        Enumerable.Range(1, ThreeFmEngine.QuestionCount).Select(i => new ThreeFmQuestion(Q(i), Dimension(i), Pillar(i), weight?.Invoke(i) ?? 1m,
            reverse?.Invoke(i) ?? false, Scale.Select((v, s) => new ThreeFmOption(v, s)).ToArray())).ToArray(),
        []);

    public static Dictionary<string, string> Answers(Func<int, int> score, int count = ThreeFmEngine.QuestionCount) =>
        Enumerable.Range(1, count).ToDictionary(Q, i => Scale[score(i)]);

    public static JsonElement Response(string id, string email, DateTimeOffset at, Func<int, int> score, int count = ThreeFmEngine.QuestionCount, string? replaceFirst = null)
    {
        var instant = at.UtcDateTime.ToString("O");
        var answers = Enumerable.Range(1, count).ToDictionary(Q, i => (object)new { textAnswers = new { answers = new[] { new { value = i == 1 && replaceFirst is not null ? replaceFirst : Scale[score(i)] } } } });
        return JsonSerializer.SerializeToElement(new { responseId = id, respondentEmail = email, createTime = instant, lastSubmittedTime = instant, answers });
    }
}
