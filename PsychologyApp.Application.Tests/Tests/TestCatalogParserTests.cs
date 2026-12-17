using PsychologyApp.Application.Models.Tests;
using PsychologyApp.Application.Tests;
using Xunit;

namespace PsychologyApp.Application.Tests.Tests;

public sealed class TestCatalogParserTests
{
    [Theory]
    [InlineData("questionnaires.json")]
    [InlineData("questionnaires.en.json")]
    [InlineData("questionnaires.de.json")]
    [InlineData("questionnaires.es.json")]
    [InlineData("questionnaires.fr.json")]
    [InlineData("questionnaires.pt.json")]
    [InlineData("questionnaires.zh.json")]
    public async Task Published_Ipip_scales_use_their_scoring_keys_in_each_language(string asset)
    {
        await using var stream = File.OpenRead(Path.Combine(AppContext.BaseDirectory, "tests", asset));
        var parsed = await TestCatalogParser.DeserializeSimpleQuestionnairesAsync(stream);
        Assert.True(parsed.IsSuccess, parsed.Error);
        var catalog = TestCatalogParser.ParseSimpleQuestionnaires(parsed.Value!);

        AssertResult(TestIds.IpipAttention, firstReverseItem: 6);
        AssertResult(TestIds.IpipVariety, firstReverseItem: 8);
        AssertResult(TestIds.IpipSelfEfficacy, firstReverseItem: 7);
        AssertResult(TestIds.IpipAssertiveness, firstReverseItem: 6);
        TestDefinition pochebut = Assert.Single(catalog, test => test.TestId == TestIds.Pochebut);
        Assert.Equal(TestIds.PochebutKeyedAnalyzer, pochebut.AnalyzerId);
        Assert.Equal(40, pochebut.Questions!.Count);
        foreach (Question question in pochebut.Questions)
        {
            bool reverse = question.Number is 17 or 20 or 23 or 27 or 31;
            Assert.Equal(reverse ? new[] { 0, 1 } : new[] { 1, 0 },
                question.Answers.Select(answer => answer.Ball));
            question.Answers[reverse ? 1 : 0].Selected = true;
        }

        Assert.Equal(40, new QuestionnaireScoringService().Calculate(pochebut.Questions, pochebut.AnalyzerId).Score);
        TestDefinition trauma = Assert.Single(catalog, test => test.TestId == "pcptsd5");
        Assert.Equal(6, trauma.Questions!.Count);
        Assert.Equal(0, trauma.Questions[0].Number);
        Assert.False(string.IsNullOrWhiteSpace(trauma.Questions[0].Context));
        Assert.Equal(new[] { 0, 0 }, trauma.Questions[0].Answers.Select(answer => answer.Ball));
        TestDefinition somatic = Assert.Single(catalog, test => test.TestId == "phq15");
        Assert.Equal(new[] { 0, 1, 2, 0 }, somatic.Questions![3].Answers.Select(answer => answer.Ball));
        Assert.All(somatic.Questions.Where(question => question.Number != 4),
            question => Assert.Equal(3, question.Answers.Count));

        void AssertResult(string id, int firstReverseItem)
        {
            TestDefinition definition = Assert.Single(catalog, test => test.TestId == id);
            Assert.Equal(10, definition.QuestionCount);
            var questions = definition.Questions!;
            Assert.Equal(10, questions.Count);
            var scoring = new QuestionnaireScoringService();
            Assert.False(scoring.TryValidateAllAnswered(questions));

            foreach (Question question in questions)
            {
                bool reverse = question.Number >= firstReverseItem;
                Assert.Equal(reverse ? new[] { 5, 4, 3, 2, 1 } : new[] { 1, 2, 3, 4, 5 },
                    question.Answers.Select(answer => answer.Ball));
                Assert.Equal(questions[0].Answers.Select(answer => answer.Text), question.Answers.Select(answer => answer.Text));
                question.Answers[reverse ? 0 : 4].Selected = true;
            }

            Assert.True(scoring.TryValidateAllAnswered(questions));
            var result = scoring.Calculate(questions, definition.AnalyzerId);
            Assert.Equal(50, result.Score);
            Assert.Equal(-1, result.BandIndex);
            Assert.Null(result.RecommendedTechnique);

            foreach (Question question in questions)
            {
                bool reverse = question.Number >= firstReverseItem;
                question.Answers[reverse ? 0 : 4].Selected = false;
                question.Answers[reverse ? 4 : 0].Selected = true;
            }

            Assert.Equal(10, scoring.Calculate(questions, definition.AnalyzerId).Score);
        }
    }

    [Fact]
    public async Task DeserializeAsync_ValidJson_ReturnsValue()
    {
        await using MemoryStream stream = new(System.Text.Encoding.UTF8.GetBytes("""{"title":"T","analyzerId":"beck"}"""));

        ParseResult<JsonGroupedQuestionnaireDefinition> result =
            await TestCatalogParser.DeserializeGroupedQuestionnaireAsync(stream);

        Assert.True(result.IsSuccess);
        Assert.Equal("beck", result.Value!.AnalyzerId);
    }

    [Fact]
    public async Task DeserializeAsync_InvalidJson_ReturnsFailure()
    {
        await using MemoryStream stream = new(System.Text.Encoding.UTF8.GetBytes("{not json"));

        ParseResult<JsonGroupedQuestionnaireDefinition> result =
            await TestCatalogParser.DeserializeGroupedQuestionnaireAsync(stream);

        Assert.False(result.IsSuccess);
        Assert.NotNull(result.Error);
    }

    [Fact]
    public void ParseLuscherDefinitions_MapsStandardAndBriefTargets()
    {
        IReadOnlyList<TestDefinition> items = TestCatalogParser.ParseLuscherDefinitions(
        [
            new JsonNavigationTestDefinition("Brief", "Sub", "Desc", ["Step"], "Note", "brief"),
            new JsonNavigationTestDefinition("Standard", "Sub", "Desc", ["Step"], "Note", "standard"),
            new JsonNavigationTestDefinition("Legacy", "Sub", "Desc", ["Step"], "Note", "StandardTestPage")
        ]);

        Assert.Equal(3, items.Count);
        Assert.Equal(TestIds.LuscherBrief, items[0].TestId);
        Assert.Equal(LuscherMode.Brief, items[0].LuscherMode);
        Assert.Equal(TestIds.LuscherStandard, items[1].TestId);
        Assert.Equal(TestIds.LuscherStandard, items[2].TestId);
    }

    [Fact]
    public void ParseSimpleQuestionnaires_SkipsUnknownAnalyzer()
    {
        IReadOnlyList<TestDefinition> items = TestCatalogParser.ParseSimpleQuestionnaires(
        [
            new JsonSimpleQuestionnaireDefinition(
                "Unknown",
                "Sub",
                "Desc",
                ["Step"],
                "Note",
                "unknown_analyzer",
                ["Yes", "No"],
                [1, 0],
                ["Q1"],
                true)
        ]);

        Assert.Empty(items);
    }

    [Fact]
    public void ParseSimpleQuestionnaires_IncludesRegisteredGad7Analyzer()
    {
        IReadOnlyList<TestDefinition> items = TestCatalogParser.ParseSimpleQuestionnaires(
        [
            new JsonSimpleQuestionnaireDefinition(
                "GAD-7",
                "Anxiety",
                "Desc",
                ["Step"],
                "Note",
                "gad7",
                ["Not at all", "Several days", "More than half", "Nearly every day"],
                [0, 1, 2, 3],
                ["Q1", "Q2", "Q3", "Q4", "Q5", "Q6", "Q7"],
                true,
                EstimatedMinutes: 2,
                QuestionCount: 7,
                Construct: "Anxiety")
        ]);

        Assert.Single(items);
        Assert.Equal("gad7", items[0].TestId);
        Assert.Equal(7, items[0].QuestionCount);
        Assert.Equal(7, items[0].Questions!.Count);
    }

    [Fact]
    public void ParseSimpleQuestionnaires_IncludesRegisteredPhq9Analyzer()
    {
        IReadOnlyList<TestDefinition> items = TestCatalogParser.ParseSimpleQuestionnaires(
        [
            new JsonSimpleQuestionnaireDefinition(
                "PHQ-9",
                "Depression",
                "Desc",
                ["Step"],
                "Note",
                "phq9",
                ["Not at all", "Several days", "More than half", "Nearly every day"],
                [0, 1, 2, 3],
                ["Q1", "Q2", "Q3", "Q4", "Q5", "Q6", "Q7", "Q8", "Q9"],
                true,
                EstimatedMinutes: 3,
                QuestionCount: 9,
                Construct: "Depression")
        ]);

        Assert.Single(items);
        Assert.Equal("phq9", items[0].TestId);
        Assert.Equal(9, items[0].QuestionCount);
        Assert.Equal(9, items[0].Questions!.Count);
    }

    [Fact]
    public void ParseSimpleQuestionnaires_IncludesRegisteredPhq15Analyzer()
    {
        IReadOnlyList<TestDefinition> items = TestCatalogParser.ParseSimpleQuestionnaires(
        [
            new JsonSimpleQuestionnaireDefinition(
                "PHQ-15",
                "Somatic",
                "Desc",
                ["Step"],
                "Note",
                "phq15",
                ["Not at all", "A little", "A lot"],
                [0, 1, 2],
                ["Q1", "Q2", "Q3", "Q4", "Q5", "Q6", "Q7", "Q8", "Q9", "Q10", "Q11", "Q12", "Q13", "Q14", "Q15"],
                true,
                EstimatedMinutes: 4,
                QuestionCount: 15,
                Construct: "Somatic symptoms")
        ]);

        Assert.Single(items);
        Assert.Equal("phq15", items[0].TestId);
        Assert.Equal(15, items[0].QuestionCount);
        Assert.Equal(15, items[0].Questions!.Count);
    }

    [Fact]
    public void ParseGroupedQuestionnaire_BuildsQuestionsForKnownAnalyzer()
    {
        ParseResult<TestDefinition> result = TestCatalogParser.ParseGroupedQuestionnaire(
            new JsonGroupedQuestionnaireDefinition(
                "Beck",
                "Sub",
                "Desc",
                ["Step"],
                "Note",
                "beck",
                true,
                [new JsonGroupedQuestionDefinition([new JsonAnswerDefinition(1, "A"), new JsonAnswerDefinition(0, "B")])]));

        Assert.True(result.IsSuccess);
        Assert.Equal("beck", result.Value!.TestId);
        Assert.Single(result.Value.Questions!);
        Assert.Equal(2, result.Value.Questions![0].Answers.Count);
        Assert.Equal(new[] { 1, 2 }, result.Value.Questions[0].Answers.Select(answer => answer.Number));
    }

    [Fact]
    public void ParseGroupedQuestionnaire_BuildsContextForPss10StyleQuestions()
    {
        ParseResult<TestDefinition> result = TestCatalogParser.ParseGroupedQuestionnaire(
            new JsonGroupedQuestionnaireDefinition(
                "PSS-10",
                "Stress",
                "Desc",
                ["Step"],
                "Note",
                "pss10",
                true,
                [
                    new JsonGroupedQuestionDefinition(
                        [new JsonAnswerDefinition(0, "Never"), new JsonAnswerDefinition(1, "Rarely")],
                        "How often were you upset?")
                ]));

        Assert.True(result.IsSuccess);
        Assert.Equal("How often were you upset?", result.Value!.Questions![0].Context);
    }

    [Fact]
    public void ParseGroupedQuestionnaire_BuildsRsesWithReverseScoredAnswers()
    {
        ParseResult<TestDefinition> result = TestCatalogParser.ParseGroupedQuestionnaire(
            new JsonGroupedQuestionnaireDefinition(
                "RSES",
                "Self-esteem",
                "Desc",
                ["Step"],
                "Note",
                "rses",
                true,
                [
                    new JsonGroupedQuestionDefinition(
                        [new JsonAnswerDefinition(3, "Strongly agree"), new JsonAnswerDefinition(0, "Strongly disagree")]),
                    new JsonGroupedQuestionDefinition(
                        [new JsonAnswerDefinition(0, "Strongly agree"), new JsonAnswerDefinition(3, "Strongly disagree")])
                ]));

        Assert.True(result.IsSuccess);
        Assert.Equal("rses", result.Value!.TestId);
        Assert.Equal(2, result.Value.Questions!.Count);
        Assert.Equal(3, result.Value.Questions![0].Answers[0].Ball);
        Assert.Equal(0, result.Value.Questions![1].Answers[0].Ball);
    }
}
