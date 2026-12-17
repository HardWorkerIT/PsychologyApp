using PsychologyApp.Application.Conversation;
using PsychologyApp.Application.Conversation.Companion;
using PsychologyApp.Application.Models.Tests;
using Xunit;

namespace PsychologyApp.Application.Tests.Conversation;

public class ConversationScenarioParserTests
{
    private const string Valid = """
    {
      "id": "T", "start": "a", "crisis": "c",
      "nodes": [
        { "id": "a", "kind": "askText", "text": ["hi"], "capture": "x", "next": "b" },
        { "id": "b", "kind": "end", "text": ["done {x}"] },
        { "id": "c", "kind": "end", "text": ["help"] }
      ]
    }
    """;

    public static TheoryData<string> ShippedScenarioFiles()
    {
        TheoryData<string> data = [];
        foreach (string path in Directory.GetFiles(Path.Combine(AppContext.BaseDirectory, "conversations"), "*.json"))
        {
            data.Add(Path.GetFileName(path));
        }

        return data;
    }

    [Theory]
    [MemberData(nameof(ShippedScenarioFiles))]
    public async Task Shipped_scenarios_are_valid_and_match_their_file_name(string fileName)
    {
        await using Stream stream = File.OpenRead(Path.Combine(AppContext.BaseDirectory, "conversations", fileName));
        ParseResult<ConversationScenario> result = await ConversationScenarioParser.ParseUtf8Async(stream);

        Assert.True(result.IsSuccess, result.Error);
        Assert.Equal(fileName.Split('.')[0], result.Value!.Id);
    }

    [Theory]
    [InlineData(TechniqueId.Observer)]
    [InlineData(TechniqueId.Grounding)]
    [InlineData(TechniqueId.Flashback)]
    [InlineData(TechniqueId.Spin)]
    [InlineData(TechniqueId.Extend)]
    public void Every_dialogue_technique_ships_russian_and_english_scenarios(TechniqueId id)
    {
        string dir = Path.Combine(AppContext.BaseDirectory, "conversations");

        Assert.True(File.Exists(Path.Combine(dir, $"{id}.json")));
        Assert.True(File.Exists(Path.Combine(dir, $"{id}.en.json")));
    }

    public static TheoryData<TechniqueId, string> Translations()
    {
        TheoryData<TechniqueId, string> data = [];
        foreach (TechniqueId id in new[] { TechniqueId.Observer, TechniqueId.Grounding, TechniqueId.Flashback, TechniqueId.Spin, TechniqueId.Extend })
        {
            foreach (string language in new[] { "fr", "de", "es", "pt", "zh" })
            {
                data.Add(id, language);
            }
        }

        return data;
    }

    /// <summary>A translated dialogue must take the same path as the English one: same steps, answers, routes and crisis exit.</summary>
    [Theory]
    [MemberData(nameof(Translations))]
    public void A_translated_dialogue_follows_the_english_one_step_by_step(TechniqueId id, string language)
    {
        string dir = Path.Combine(AppContext.BaseDirectory, "conversations");
        ConversationScenario english = ConversationScenarioParser.Parse(File.ReadAllText(Path.Combine(dir, $"{id}.en.json"))).Value!;
        ParseResult<ConversationScenario> parsed = ConversationScenarioParser.Parse(File.ReadAllText(Path.Combine(dir, $"{id}.{language}.json")));

        Assert.True(parsed.IsSuccess, parsed.Error);
        ConversationScenario translated = parsed.Value!;
        Assert.Equal((english.Start, english.CrisisNode), (translated.Start, translated.CrisisNode));
        Assert.Equal(Shape(english), Shape(translated));
    }

    private static IEnumerable<string> Shape(ConversationScenario scenario) =>
        scenario.Nodes.Values.OrderBy(node => node.Id, StringComparer.Ordinal).Select(node => string.Join("|",
            node.Id, node.Kind, node.Next, node.Capture, node.Text.Count, node.Suggestions?.Count, node.OffersEmotions, node.OffersRecent, node.IsPause,
            string.Join(",", node.Choices?.Select(choice => choice.Next) ?? []),
            node.Routes?.Count));

    [Theory]
    [InlineData("Extend.json", "f1")]
    [InlineData("Extend.en.json", "f1")]
    [InlineData("Observer.json", "advice")]
    [InlineData("Observer.en.json", "advice")]
    public void Short_dialogue_completes_after_the_situation_and_one_useful_answer(string file, string resultKey)
    {
        ConversationSession session = LoadShippedSession(file);
        Assert.Equal(ConversationInputKind.Text, session.Start().Prompt!.Kind);
        Assert.Equal(ConversationInputKind.Text, session.SubmitText("Рабочий звонок").Prompt!.Kind);

        const string answer = "Попросить время на ответ";
        ConversationTurn finished = session.SubmitText(answer);

        Assert.Equal(ConversationStatus.Completed, finished.Status);
        Assert.Equal(answer, session.Captured[resultKey]);
        Assert.Contains(answer, Assert.Single(finished.BotMessages));
        Assert.Null(session.GetRating("rating_before"));
    }

    [Theory]
    [InlineData("Grounding.json")]
    [InlineData("Grounding.en.json")]
    public void Grounding_shows_the_exercise_immediately_and_can_finish_without_typing(string file)
    {
        ConversationSession session = LoadShippedSession(file);
        ConversationTurn turn = session.Start();
        Assert.Equal(ConversationInputKind.Choice, turn.Prompt!.Kind);
        Assert.Contains("5", Assert.Single(turn.BotMessages));

        Assert.Equal(ConversationStatus.Completed, session.SubmitChoice(0).Status);
        Assert.Empty(session.Captured);
    }

    [Theory]
    [InlineData("Flashback.json", "Оглядитесь")]
    [InlineData("Flashback.en.json", "Look around")]
    public void Flashback_starts_with_orientation_and_can_finish_without_typing_or_rating(string file, string instruction)
    {
        ConversationSession session = LoadShippedSession(file);
        ConversationTurn start = session.Start();
        Assert.Equal(ConversationInputKind.Choice, start.Prompt!.Kind);
        Assert.Contains(instruction, Assert.Single(start.BotMessages));

        ConversationTurn safety = session.SubmitChoice(0);
        Assert.Equal(ConversationInputKind.Choice, safety.Prompt!.Kind);
        Assert.Equal(3, safety.Prompt.Choices.Count);
        Assert.Equal(ConversationStatus.Completed, session.SubmitChoice(0).Status);
        Assert.Empty(session.Captured);

        foreach (int notSafe in new[] { 1, 2 })
        {
            ConversationSession help = LoadShippedSession(file);
            help.Start();
            help.SubmitChoice(0);
            ConversationTurn paused = help.SubmitChoice(notSafe);
            Assert.Equal(ConversationStatus.Paused, paused.Status);
            Assert.NotEmpty(paused.BotMessages);
        }

        ConversationSession detailed = LoadShippedSession(file);
        detailed.Start();
        Assert.Equal(ConversationInputKind.Rating, detailed.SubmitChoice(1).Prompt!.Kind);
        detailed.SubmitRating(7);
        Assert.Equal(7, detailed.GetRating("rating_before"));
    }

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    public void Detailed_flashback_pauses_when_safety_is_uncertain_or_absent(int choice)
    {
        ConversationSession session = LoadShippedSession("Flashback.en.json");
        session.Start();
        session.SubmitChoice(1);
        session.SubmitRating(7);
        session.SubmitText("Kitchen");
        ConversationTurn safety = session.SubmitText("Table, window, chair");
        Assert.Equal(3, safety.Prompt!.Choices.Count);

        ConversationTurn paused = session.SubmitChoice(choice);

        Assert.Equal(ConversationStatus.Paused, paused.Status);
        Assert.NotEmpty(paused.BotMessages);
    }

    private static ConversationSession LoadShippedSession(string file)
    {
        string path = Path.Combine(AppContext.BaseDirectory, "conversations", file);
        ParseResult<ConversationScenario> parsed = ConversationScenarioParser.Parse(File.ReadAllText(path));
        Assert.True(parsed.IsSuccess, parsed.Error);
        return new ConversationSession(parsed.Value!, new KeywordCrisisDetector(), new Random(1));
    }

    [Fact]
    public void Valid_scenario_parses()
    {
        ParseResult<ConversationScenario> result = ConversationScenarioParser.Parse(Valid);

        Assert.True(result.IsSuccess, result.Error);
        Assert.Equal(3, result.Value!.Nodes.Count);
    }

    [Fact]
    public void Malformed_json_fails_cleanly()
    {
        Assert.False(ConversationScenarioParser.Parse("{ nope").IsSuccess);
    }

    [Theory]
    [InlineData("\"next\": \"b\"", "\"next\": \"missing\"", "missing node")]
    [InlineData("\"id\": \"b\", \"kind\": \"end\"", "\"id\": \"a\", \"kind\": \"end\"", "Duplicate")]
    [InlineData("\"kind\": \"askText\"", "\"kind\": \"shout\"", "unknown kind")]
    [InlineData("done {x}", "done {y}", "placeholder")]
    [InlineData("\"capture\": \"x\", ", "", "placeholder")]
    public void Broken_scenarios_are_rejected_with_reason(string find, string replace, string expectedFragment)
    {
        ParseResult<ConversationScenario> result = ConversationScenarioParser.Parse(Valid.Replace(find, replace));

        Assert.False(result.IsSuccess);
        Assert.Contains(expectedFragment, result.Error);
    }

    [Fact]
    public void Say_loop_without_input_is_rejected()
    {
        const string json = """
        {
          "id": "T", "start": "a", "crisis": "c",
          "nodes": [
            { "id": "a", "kind": "say", "text": ["1"], "next": "b" },
            { "id": "b", "kind": "say", "text": ["2"], "next": "a" },
            { "id": "c", "kind": "end", "text": ["help"] }
          ]
        }
        """;

        ParseResult<ConversationScenario> result = ConversationScenarioParser.Parse(json);

        Assert.False(result.IsSuccess);
        Assert.Contains("loop", result.Error);
    }

    [Fact]
    public void Scenario_that_cannot_end_is_rejected()
    {
        const string json = """
        {
          "id": "T", "start": "a", "crisis": "c",
          "nodes": [
            { "id": "a", "kind": "askText", "text": ["1"], "next": "a" },
            { "id": "c", "kind": "end", "text": ["help"] }
          ]
        }
        """;

        Assert.False(ConversationScenarioParser.Parse(json).IsSuccess);
    }
}

public class KeywordCrisisDetectorTests
{
    private readonly KeywordCrisisDetector _detector = new();

    [Theory]
    [InlineData("Я хочу покончить с собой")]
    [InlineData("не хочу больше жить")]
    [InlineData("Мысли о СУИЦИДЕ")]
    [InlineData("i feel suicidal")]
    [InlineData("I don't want to live anymore.")]
    [InlineData("I dont want to live")]
    [InlineData("I do not want to live like this")]
    [InlineData("I really don't want to keep living")]
    [InlineData("Не хочу уже совсем жить")]
    [InlineData("я так устала жить")]
    [InlineData("Не вижу смысла в жизни")]
    [InlineData("sometimes I wish I was dead")]
    [InlineData("I just want to disappear")]
    [InlineData("Иногда хочется исчезнуть")]
    [InlineData("Хочу уснуть и не проснуться")]
    [InlineData("я повешусь")]
    [InlineData("думаю вскрыть вены, а лучше вскрыться в ванной")]
    [InlineData("хочу выйти в окно")]
    [InlineData("всем будет лучше без меня")]
    [InlineData("наглотаться таблеток и уснуть")]
    [InlineData("i want to hang myself")]
    [InlineData("I keep cutting myself")]
    [InlineData("thinking about kms tonight")]
    [InlineData("I would rather be dead")]
    [InlineData("everyone would be better off without me")]
    public void Detects_crisis_phrases(string text) => Assert.True(_detector.IsCrisis(text));

    [Theory]
    [InlineData("Поссорился с коллегой, очень злюсь")]
    [InlineData("Не хочу идти на работу")]
    [InlineData("Хочу жить лучше и больше путешествовать")]
    [InlineData("I want to live in Paris")]
    [InlineData("I don't want to go to work today")]
    [InlineData("Не хочу больше слушать этот шум, хочу жить в тишине")]
    [InlineData("Пробежал 5 kms, ноги гудят")]
    [InlineData("Выпил таблетку от головы и лёг")]
    [InlineData("Не хочу больше быть на этой работе")]
    [InlineData("")]
    [InlineData(null)]
    public void Ignores_ordinary_text(string? text) => Assert.False(_detector.IsCrisis(text));
}

public class SituationAnalyzerTieBreakTests
{
    private readonly LexiconSituationAnalyzer _analyzer = new();

    [Fact]
    public void When_scores_tie_the_state_mentioned_first_wins()
    {
        Assert.Equal(CompanionEmotion.Anger, _analyzer.Analyze("My brother lied to me again and I'm furious. I can't stop thinking about it.").Emotion);
        Assert.Equal(CompanionEmotion.Overthinking, _analyzer.Analyze("I can't stop thinking about it and I'm furious.").Emotion);
        Assert.Equal(CompanionEmotion.Exhaustion, _analyzer.Analyze("Кажется, у меня выгорание. Ничего не радует.").Emotion);
    }
}
