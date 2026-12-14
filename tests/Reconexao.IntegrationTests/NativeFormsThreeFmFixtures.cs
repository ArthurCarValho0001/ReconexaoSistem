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

    public static ThreeFmInstrument Instrument(int count = ThreeFmEngine.QuestionCount) => new(
        "3FM SINTÉTICO — fixture de teste, não oficial",
        Enumerable.Range(1, count).Select(i => new ThreeFmFormQuestion(Q(i), "Pergunta sintética " + i, true, "RADIO", Scale, false)).ToArray(), true);

    public static ThreeFmDefinition Definition(bool synthetic = true, Func<int, decimal>? weight = null, Func<int, bool>? reverse = null) => new(
        synthetic,
        Enumerable.Range(1, 5).Select(i => new ThreeFmDimension("d" + i, "Dimensão sintética " + i)).ToArray(),
        ThreeFmEngine.ApprovedBands,
        Enumerable.Range(1, ThreeFmEngine.QuestionCount).Select(i => new ThreeFmQuestion(Q(i), Dimension(i), Pillar(i), weight?.Invoke(i) ?? 1m,
            reverse?.Invoke(i) ?? false, Scale.Select((v, s) => new ThreeFmOption(v, s)).ToArray())).ToArray(),
        []);

    public static Dictionary<string, string> Answers(Func<int, int> score, int count = ThreeFmEngine.QuestionCount) =>
        Enumerable.Range(1, count).ToDictionary(Q, i => Scale[score(i)]);

}
