using System.Text.Json;
using Reconexao.Api;
using Xunit;
using F = Reconexao.IntegrationTests.NativeFormsThreeFmFixtures;

namespace Reconexao.IntegrationTests;

// Vetores sintéticos da especificação T10 §7. Não usam o instrumento oficial (ainda não recebido).
public sealed class NativeFormsThreeFmEngineTests
{
    private static readonly ThreeFmOption[] Scale = F.Scale.Select((v, s) => new ThreeFmOption(v, s)).ToArray();

    // Definição aritmética: dimensão "global" com os itens do vetor; três itens "pad" separados apenas
    // garantem os quatro pilares não vazios e não entram no resultado da dimensão "global".
    private static readonly string[] Pad = ["pad1", "pad2", "pad3"];
    private static ThreeFmDefinition Global(int count, Func<int, decimal>? weight = null, Func<int, bool>? reverse = null) => new(true,
        [new("global", "Vetor global sintético"), new("pad", "Complemento sintético")], ThreeFmEngine.ApprovedBands,
        Enumerable.Range(1, count).Select(i => new ThreeFmQuestion(F.Q(i), "global", "fe", weight?.Invoke(i) ?? 1m, reverse?.Invoke(i) ?? false, Scale))
            .Concat(Pad.Select((id, i) => new ThreeFmQuestion(id, "pad", ThreeFmEngine.Pillars[i + 1].Key, 1m, false, Scale))).ToArray());

    private static ThreeFmScore GlobalScore(ThreeFmDefinition definition, Func<int, int> score)
    {
        var answers = F.Answers(score, definition.Questions.Count - Pad.Length);
        foreach (var id in Pad) answers[id] = "Nunca";
        return ThreeFmEngine.Calculate(definition, answers).Dimensions.Single(d => d.Key == "global");
    }

    [Theory]
    [InlineData(0, "0", "0.00", "Despertar")]
    [InlineData(1, "40", "25.00", "Reconexão")]
    [InlineData(2, "80", "50.00", "Desenvolvimento")]
    [InlineData(3, "120", "75.00", "Fortalecimento")]
    [InlineData(4, "160", "100.00", "Plenitude")]
    public void FortyUniformAnswersProduceApprovedPercentAndBand(int value, string numerator, string display, string band)
    {
        var result = GlobalScore(Global(40), _ => value);
        Assert.Equal(decimal.Parse(numerator, System.Globalization.CultureInfo.InvariantCulture), result.Numerator);
        Assert.Equal(160m, result.Denominator);
        Assert.Equal(display, result.Display.ToString("0.00", System.Globalization.CultureInfo.InvariantCulture));
        Assert.Equal(band, result.Band);
        Assert.Equal(ThreeFmEngine.ApprovedBands.Single(b => b.Name == band).Text, result.Text);
    }

    [Fact]
    public void TwentyZerosAndTwentyFoursIsFiftyPercent()
    {
        var result = GlobalScore(Global(40), i => i <= 20 ? 0 : 4);
        Assert.Equal((80m, 160m, 50m, "Desenvolvimento"), (result.Numerator, result.Denominator, result.Percent, result.Band));
    }

    [Fact]
    public void EightItemDimensionVector()
    {
        int[] values = [4, 3, 2, 4, 3, 2, 3, 3];
        var result = GlobalScore(Global(8), i => values[i - 1]);
        Assert.Equal((24m, 32m, 75m, "Fortalecimento"), (result.Numerator, result.Denominator, result.Percent, result.Band));
    }

    [Fact]
    public void WeightedVectorAndReverseScoring()
    {
        var weighted = GlobalScore(Global(2, i => i == 1 ? 1m : 3m), i => i == 1 ? 4 : 0);
        Assert.Equal((4m, 16m, 25m), (weighted.Numerator, weighted.Denominator, weighted.Percent));
        var reversedZero = GlobalScore(Global(1, reverse: _ => true), _ => 0);
        var reversedFour = GlobalScore(Global(1, reverse: _ => true), _ => 4);
        Assert.Equal((100m, 0m), (reversedZero.Percent, reversedFour.Percent));
    }

    // Duas perguntas: peso w1 com resposta 4 e peso w2 com resposta 0 ⇒ R = 100 × w1 / (w1 + w2).
    private static ThreeFmScore Ratio(decimal w1, decimal w2) => GlobalScore(Global(2, i => i == 1 ? w1 : w2), i => i == 1 ? 4 : 0);

    [Theory]
    [InlineData("0", "100", "Despertar")]
    [InlineData("19.99", "80.01", "Despertar")]
    [InlineData("20", "80", "Reconexão")]
    [InlineData("20.01", "79.99", "Reconexão")]
    [InlineData("39.99", "60.01", "Reconexão")]
    [InlineData("40", "60", "Desenvolvimento")]
    [InlineData("59.99", "40.01", "Desenvolvimento")]
    [InlineData("60", "40", "Fortalecimento")]
    [InlineData("79.99", "20.01", "Fortalecimento")]
    [InlineData("80", "20", "Plenitude")]
    [InlineData("80.01", "19.99", "Plenitude")]
    [InlineData("100", "0.0001", "Plenitude")]
    public void BandBoundariesUseInclusiveLowerAndExclusiveUpperLimits(string w1, string w2, string band)
    {
        var parse = (string v) => decimal.Parse(v, System.Globalization.CultureInfo.InvariantCulture);
        Assert.Equal(band, Ratio(parse(w1), parse(w2)).Band);
    }

    [Fact]
    public void HundredIsInclusiveAndNearHundredStillPlenitude()
    {
        Assert.Equal("Plenitude", GlobalScore(Global(40), _ => 4).Band);
        Assert.Equal(100m, GlobalScore(Global(40), _ => 4).Percent);
    }

    [Fact]
    public void DisplayRoundsAwayFromZeroWhileClassificationUsesExactValue()
    {
        var midpoint = Ratio(12.345m, 87.655m);
        Assert.Equal(12.345m, midpoint.Percent);
        Assert.Equal(12.35m, midpoint.Display);
        var masked = Ratio(19.996m, 80.004m);
        Assert.Equal(20.00m, masked.Display);
        Assert.Equal("Despertar", masked.Band);
        Assert.True(masked.RoundedAtBoundary);
        Assert.False(Ratio(20m, 80m).RoundedAtBoundary);
    }

    [Fact]
    public void RealTiesKeepAllHighlightsAndDisplayMaskedDifferencesDoNot()
    {
        var definition = F.Definition();
        var tied = ThreeFmEngine.Calculate(definition, F.Answers(i => F.Pillar(i) is "fe" or "forca" ? 4 : 1));
        Assert.Equal(["fe", "forca"], tied.PillarHighlights);
        Assert.Equal(["forma", "mudanca"], tied.PillarOpportunities);
        var equal = ThreeFmEngine.Calculate(definition, F.Answers(_ => 2));
        Assert.Equal(4, equal.PillarHighlights.Count);
        Assert.Equal(5, equal.DimensionHighlights.Count);

        // 1/3 (33,333…%) e 33,33% exibem 33,33, mas não empatam.
        var masked = new ThreeFmDefinition(true, [new("a", "A"), new("b", "B")], ThreeFmEngine.ApprovedBands,
        [
            new(F.Q(1), "a", "fe", 1m, false, Scale), new(F.Q(2), "a", "forma", 2m, false, Scale),
            new(F.Q(3), "b", "forca", 33.33m, false, Scale), new(F.Q(4), "b", "mudanca", 66.67m, false, Scale),
        ]);
        var result = ThreeFmEngine.Calculate(masked, F.Answers(i => i is 1 or 3 ? 4 : 0, 4));
        Assert.Equal(result.Dimensions[0].Display, result.Dimensions[1].Display);
        Assert.Equal(["a"], result.DimensionHighlights);
        Assert.Equal(["b"], result.DimensionOpportunities);
    }

    [Fact]
    public void DimensionsWithDifferentQuestionCountsAreNormalizedIndependently()
    {
        var result = ThreeFmEngine.Calculate(F.Definition(), F.Answers(i => F.Dimension(i) == "d1" ? 4 : F.Dimension(i) == "d3" ? 2 : 0));
        Assert.Equal([12, 8, 6, 8, 6], result.Dimensions.Select(d => d.QuestionCount));
        Assert.Equal([100m, 0m, 50m, 0m, 0m], result.Dimensions.Select(d => d.Percent));
        Assert.Equal((48m, 48m), (result.Dimensions[0].Numerator, result.Dimensions[0].Denominator));
    }

    [Fact]
    public void IncompleteUnknownAndUnexpectedAnswersAreRejected()
    {
        var definition = F.Definition();
        Assert.Equal("answers_incomplete", Assert.Throws<ThreeFmAnswerException>(() => ThreeFmEngine.Calculate(definition, F.Answers(_ => 2, 39))).Code);
        var unknown = F.Answers(_ => 2); unknown[F.Q(5)] = "Talvez";
        Assert.Equal("answer_unknown_option", Assert.Throws<ThreeFmAnswerException>(() => ThreeFmEngine.Calculate(definition, unknown)).Code);
        var extra = F.Answers(_ => 2); extra["q99"] = "Sempre";
        Assert.Equal("answer_unexpected", Assert.Throws<ThreeFmAnswerException>(() => ThreeFmEngine.Calculate(definition, extra)).Code);
        var multiple = JsonSerializer.SerializeToElement(new { answers = new Dictionary<string, object> { [F.Q(1)] = new { textAnswers = new { answers = new[] { new { value = "Nunca" }, new { value = "Sempre" } } } } } });
        Assert.Equal("answer_format_invalid", Assert.Throws<ThreeFmAnswerException>(() => ThreeFmEngine.ExtractAnswers(multiple)).Code);
    }

    [Fact]
    public void CalculationIsDeterministic()
    {
        var definition = F.Definition(weight: i => i % 3 == 0 ? 2.5m : 1m, reverse: i => i % 7 == 0);
        var answers = F.Answers(i => i * 7 % 5);
        var first = JsonSerializer.Serialize(ThreeFmEngine.Calculate(definition, answers), ThreeFmEngine.Json);
        var second = JsonSerializer.Serialize(ThreeFmEngine.Calculate(ThreeFmEngine.Parse(ThreeFmEngine.Canonical(definition))!, answers), ThreeFmEngine.Json);
        Assert.Equal(first, second);
    }

    [Fact]
    public void SyntheticFixtureIsValidAgainstSyntheticInstrument()
    {
        Assert.Empty(ThreeFmEngine.Validate(F.Definition(), F.Instrument()));
        Assert.True(ThreeFmEngine.InstrumentSupported(F.Instrument()));
    }

    public static TheoryData<string, string> InvalidConfigurations => new()
    {
        { "weight_zero", "question_weight_invalid" }, { "weight_negative", "question_weight_invalid" }, { "weight_precision", "question_weight_invalid" },
        { "band_overlap", "band_overlap" }, { "band_gap", "band_gap" }, { "band_not_100", "band_gap" }, { "duplicate_question", "question_duplicate" },
        { "unmapped_option", "option_unmapped" }, { "unknown_option", "option_not_in_form" }, { "score_out_of_range", "option_score_invalid" },
        { "missing_question", "question_unmapped" }, { "four_dimensions", "dimension_count" }, { "empty_dimension", "dimension_empty" },
        { "empty_pillar", "pillar_empty" }, { "unknown_pillar", "question_pillar_invalid" }, { "feedback_unknown_band", "feedback_target_invalid" },
        { "duplicate_band_name", "band_name_duplicate" }, { "blank_dimension_name", "dimension_name_invalid" },
    };

    [Theory]
    [MemberData(nameof(InvalidConfigurations))]
    public void InvalidConfigurationsAreRejected(string scenario, string expected)
    {
        var valid = F.Definition();
        var questions = valid.Questions.ToList();
        var bands = valid.Bands.ToList();
        var dimensions = valid.Dimensions.ToList();
        IReadOnlyList<ThreeFmFeedback> feedbacks = [];
        ThreeFmQuestion Change(int index, Func<ThreeFmQuestion, ThreeFmQuestion> change) => questions[index] = change(questions[index]);
        switch (scenario)
        {
            case "weight_zero": Change(0, q => q with { Weight = 0 }); break;
            case "weight_negative": Change(0, q => q with { Weight = -1 }); break;
            case "weight_precision": Change(0, q => q with { Weight = 1.00001m }); break;
            case "band_overlap": bands[1] = bands[1] with { Min = 19 }; break;
            case "band_gap": bands[1] = bands[1] with { Min = 21 }; break;
            case "band_not_100": bands[4] = bands[4] with { Max = 99 }; break;
            case "duplicate_question": questions[1] = questions[0]; break;
            case "unmapped_option": Change(0, q => q with { Options = q.Options.Take(4).ToArray() }); break;
            case "unknown_option": Change(0, q => q with { Options = [.. q.Options, new ThreeFmOption("Talvez", 2)] }); break;
            case "score_out_of_range": Change(0, q => q with { Options = q.Options.Select(o => o with { Score = o.Score + 1 }).ToArray() }); break;
            case "missing_question": questions.RemoveAt(39); break;
            case "four_dimensions": dimensions.RemoveAt(4); break;
            case "empty_dimension": questions = questions.Select(q => q.Dimension == "d5" ? q with { Dimension = "d4" } : q).ToList(); break;
            case "empty_pillar": questions = questions.Select(q => q.Pillar == "mudanca" ? q with { Pillar = "fe" } : q).ToList(); break;
            case "unknown_pillar": Change(0, q => q with { Pillar = "fe2" }); break;
            case "feedback_unknown_band": feedbacks = [new("pillar:fe", "Inexistente", "Texto sintético")]; break;
            case "duplicate_band_name": bands[1] = bands[1] with { Name = bands[0].Name }; break;
            case "blank_dimension_name": dimensions[0] = dimensions[0] with { Name = " " }; break;
        }
        var issues = ThreeFmEngine.Validate(valid with { Questions = questions, Bands = bands, Dimensions = dimensions, Feedbacks = feedbacks }, F.Instrument());
        Assert.Contains(issues, issue => issue.Code == expected);
    }

    [Fact]
    public void InstrumentMustHaveFortyRequiredSingleChoiceQuestionsWithoutOther()
    {
        Assert.Contains(ThreeFmEngine.Validate(F.Definition(), F.Instrument(39)), x => x.Code == "form_question_count");
        Assert.False(ThreeFmEngine.InstrumentSupported(ThreeFmEngine.ReadInstrument(JsonSerializer.Serialize(F.Snapshot("X", other: true)))));
        Assert.False(ThreeFmEngine.InstrumentSupported(ThreeFmEngine.ReadInstrument(JsonSerializer.Serialize(F.Snapshot("X", type: "CHECKBOX")))));
        Assert.Contains(ThreeFmEngine.Validate(null, F.Instrument()), x => x.Code == "definition_missing");
    }

    [Fact]
    public void SpecificFeedbackOverridesBaseTextOnlyForItsTargetAndBand()
    {
        var definition = F.Definition() with { Feedbacks = [new("pillar:fe", "Plenitude", "Devolutiva sintética específica de teste.")] };
        Assert.Empty(ThreeFmEngine.Validate(definition, F.Instrument()));
        var result = ThreeFmEngine.Calculate(definition, F.Answers(_ => 4));
        Assert.Equal("Devolutiva sintética específica de teste.", result.Pillars.Single(p => p.Key == "fe").Text);
        Assert.Equal(ThreeFmEngine.ApprovedBands[4].Text, result.Pillars.Single(p => p.Key == "forma").Text);
    }
}
