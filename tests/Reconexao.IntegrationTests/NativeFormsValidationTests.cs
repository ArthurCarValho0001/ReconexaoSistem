using Reconexao.Api;
using Xunit;

namespace Reconexao.IntegrationTests;

public sealed class NativeFormsValidationTests
{
    [Theory]
    [InlineData("short", "texto")]
    [InlineData("long", "texto extenso")]
    [InlineData("single", "a")]
    [InlineData("multiple", "a")]
    [InlineData("boolean", "true")]
    [InlineData("boolean", "false")]
    [InlineData("scale", "2.5")]
    public void AllSupportedQuestionTypesValidateInBackend(string type, string answer)
    {
        var question = new NativeQuestion("q", "FICTICIO", type, true, type is "single" or "multiple" ? [new("a", "A"), new("b", "B")] : [], Min: 0, Max: 4);
        var content = new NativeContent("FICTICIO", "Teste", true, [question]);
        Assert.Empty(NativeFormsValidation.Validate(new("ficticio", "common", content), true));
        Assert.Empty(NativeFormsValidation.Answers(content, new Dictionary<string, string[]> { ["q"] = [answer] }, true));
    }
    [Theory]
    [InlineData("single", "unknown")]
    [InlineData("multiple", "unknown")]
    [InlineData("boolean", "yes")]
    [InlineData("scale", "4.01")]
    [InlineData("scale", "NaN")]
    public void ServerRejectsInvalidValues(string type, string value)
    {
        var q = new NativeQuestion("q", "FICTICIO", type, true, [new("a", "A"), new("b", "B")], Min: 0, Max: 4);
        Assert.NotEmpty(NativeFormsValidation.Answers(new("FICTICIO", "", true, [q]), new Dictionary<string, string[]> { ["q"] = [value] }, true));
    }
    [Fact]
    public void MalformedNullAnswersAndOptionsAreValidationErrors()
    {
        var content = new NativeContent("FICTICIO", "", true, [new("q", "FICTICIO", "single", true, [null!])]);
        Assert.NotEmpty(NativeFormsValidation.Validate(new("ficticio", "common", content), true));
        var valid = content with { Questions = [new("q", "FICTICIO", "short", true, [])] };
        Assert.NotEmpty(NativeFormsValidation.Answers(valid, new Dictionary<string, string[]> { ["q"] = null! }, true));
        Assert.NotEmpty(NativeFormsValidation.Answers(valid, new Dictionary<string, string[]> { ["q"] = [null!] }, true));
    }
    [Fact]
    public void RequiredInitialAndDayRulesCannotBeDisabledByEditor()
    {
        var c = new NativeContent("FICTICIO", "", true, [new("q", "FICTICIO", "short", false, [])]);
        Assert.Contains("required_question", NativeFormsValidation.Validate(new("ficticio", "initial", c), true));
        Assert.Contains("day_five_questions", NativeFormsValidation.Validate(new("ficticio", "day", c, DayDate: new DateOnly(2026, 12, 13)), true));
    }
}
