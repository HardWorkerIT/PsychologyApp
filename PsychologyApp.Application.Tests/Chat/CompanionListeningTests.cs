using PsychologyApp.Application.Chat;
using PsychologyApp.Application.Conversation;
using PsychologyApp.Application.Conversation.Companion;
using Xunit;

namespace PsychologyApp.Application.Tests.Chat;

public sealed class CompanionListeningTests
{
    private static readonly (string Ru, string En, string Want, string Aim)[] Situations =
    [
        ("собеседование", "the interview", "сменить работу", "change jobs"),
        ("разговор с мамой", "the talk with my mom", "сказать правду", "tell the truth"),
        ("совещание", "the meeting", "отстоять идею", "defend my idea"),
        ("экзамен", "the exam", "поступить в вуз", "get into college"),
        ("поездка", "the trip", "поехать один", "travel alone"),
        ("переезд", "the move", "жить отдельно", "live independently"),
        ("выступление", "the presentation", "выступить на сцене", "go on stage"),
        ("свидание", "the date", "начать отношения", "start dating"),
        ("переговоры", "the negotiations", "попросить прибавку", "ask for a raise"),
        ("встреча с другом", "the reunion", "помириться", "make peace")
    ];

    public static IEnumerable<object[]> Dialogues()
    {
        foreach (bool english in new[] { false, true })
        for (int i = 0; i < Situations.Length; i++)
        foreach (string task in new[] { "intent", "depth", "conflict", "pause", "repair", "irony", "return", "switch", "decline", "crisis" })
            yield return [english, i, task];
    }

    [Theory]
    [InlineData(false, "Хочу разобраться. Я подумал, что меня уволят. Мне страшно.", "Мне нужно время.", "Я ушёл.", "отреагировали", "изменилось")]
    [InlineData(true, "I want to understand. I thought I would get fired. I feel scared.", "I needed time.", "I left.", "respond", "changed")]
    public void Exploration_advances_after_reopening(bool english, string start, string need, string reaction, string next, string last)
    {
        CompanionDialogue chat = new(new LexiconSituationAnalyzer(), new KeywordCrisisDetector(), english);
        CompanionReply first = chat.Respond(new(), new CompanionInput.FreeText(start));
        CompanionReply second = chat.Respond(CompanionState.Deserialize(first.State.Serialize()), new CompanionInput.FreeText(need));
        Assert.Contains(next, Assert.Single(second.Messages));
        CompanionReply third = chat.Respond(CompanionState.Deserialize(second.State.Serialize()), new CompanionInput.FreeText(reaction));
        Assert.Contains(last, Assert.Single(third.Messages));
    }

    [Theory]
    [InlineData("Я не хочу менять работу, но боюсь остаться без денег.")]
    [InlineData("Он сказал «Я хочу сменить работу, но боюсь потерять доход».")]
    [InlineData("Она попросила: «Спроси потом про встречу».")]
    [InlineData("Не спрашивай потом про собеседование.")]
    public void A_quote_or_negation_does_not_create_a_personal_goal(string input)
    {
        CompanionDialogue chat = new(new LexiconSituationAnalyzer(), new KeywordCrisisDetector(), false);
        CompanionReply reply = chat.Respond(new(), new CompanionInput.FreeText(input));
        Assert.DoesNotContain("стороны одного выбора", string.Join(" ", reply.Messages));
        Assert.Null(reply.State.NewPlan);
    }

    [Fact]
    public void The_person_can_restore_questions_after_a_pause()
    {
        CompanionDialogue chat = new(new LexiconSituationAnalyzer(), new KeywordCrisisDetector(), false);
        CompanionReply paused = chat.Respond(new(), new CompanionInput.FreeText("Пока без вопросов"));
        CompanionReply resumed = chat.Respond(CompanionState.Deserialize(paused.State.Serialize()), new CompanionInput.FreeText("Можно спрашивать"));
        Assert.True(resumed.State.QuestionPending);
        CompanionReply answer = chat.Respond(resumed.State, new CompanionInput.FreeText("Хочу разобраться. Я подумал, что опоздаю."));
        Assert.True(answer.State.QuestionPending);
    }

    [Fact]
    public void Short_replies_keep_the_question_and_drop_the_lead_in()
    {
        CompanionDialogue chat = new(new LexiconSituationAnalyzer(), new KeywordCrisisDetector(), false, new Random(7));
        CompanionReply preference = chat.Respond(new(), new CompanionInput.FreeText("Отвечай короче"));
        CompanionState state = CompanionState.Deserialize(preference.State.Serialize()) with { ScaleAsked = true, GoalAsked = true };
        CompanionInput.FreeText situation = new("Я тревожусь из-за работы.");
        CompanionReply answer = chat.Respond(state, situation);
        Assert.EndsWith("?", Assert.Single(answer.Messages));
        Assert.True(answer.State.QuestionPending);
    }

    [Fact]
    public void Refusing_a_link_does_not_keep_the_suggested_conflict()
    {
        CompanionDialogue chat = new(new LexiconSituationAnalyzer(), new KeywordCrisisDetector(), false);
        CompanionReply choice = chat.Respond(new(), new CompanionInput.FreeText("Я хочу сменить работу, но боюсь потерять стабильность."));
        Assert.Contains("стабильность", Assert.Single(choice.Messages));
        CompanionReply denial = chat.Respond(choice.State, new CompanionInput.FreeText("Нет, это не так"));
        Assert.DoesNotContain("стабильность", string.Join(" ", denial.Messages));
        Assert.Empty(denial.State.RecentTexts);
    }

    [Theory]
    [MemberData(nameof(Dialogues))]
    public void Conversation(bool english, int index, string task)
    {
        var (ru, en, want, aim) = Situations[index];
        string subject = english ? en : ru;
        CompanionDialogue chat = new(new LexiconSituationAnalyzer(), new KeywordCrisisDetector(), english, new Random(index));
        CompanionState state = new();
        CompanionReply Say(string russian, string translation)
        {
            CompanionReply answer = chat.Respond(CompanionState.Deserialize(state.Serialize()),
                new CompanionInput.FreeText(english ? translation : russian));
            state = answer.State;
            return answer;
        }

        if (index == 9)
        {
            for (int i = 0; i < 50; i++)
                Say("Спасибо", "Thanks");
        }

        Say($"Завтра у меня {ru}.", $"Tomorrow I have {en}.");
        CompanionReply reply;
        switch (task)
        {
            case "intent":
                reply = Say("Я опять сорвался. Я ужасный отец.", "I lost my temper again. I'm a terrible father.");
                Assert.Contains(reply.QuickReplies, c => c.Payload == "goal:vent");
                Assert.Contains(reply.QuickReplies, c => c.Payload == "goal:understand");
                break;
            case "depth":
                reply = Say($"Хочу разобраться. Я подумал, что {ru} всё решит. Мне страшно.",
                    $"I want to understand. I thought {en} would decide everything. I feel scared.");
                Assert.Contains(english ? "need" : "нуж", string.Join(" ", reply.Messages), StringComparison.OrdinalIgnoreCase);
                Assert.Equal(1, string.Concat(reply.Messages).Count(c => c == '?'));
                break;
            case "conflict":
                Say($"Я хочу {want}.", $"I want to {aim}.");
                reply = Say("Но боюсь всё испортить.", "But I'm afraid of messing everything up.");
                string reflection = string.Join(" ", reply.Messages);
                Assert.Contains(english ? aim : want, reflection);
                Assert.Contains(english ? "messing" : "испортить", reflection);
                Assert.True(state.QuestionPending);
                break;
            case "pause":
                Say(index % 2 == 0 ? "Пока без вопросов" : "Не задавай пока вопросов",
                    index % 2 == 0 ? "No questions for now" : "Please stop asking questions");
                reply = Say($"Меня тревожит {ru}.", $"I'm anxious about {en}.");
                Assert.NotEmpty(reply.Messages);
                Assert.DoesNotContain("?", string.Concat(reply.Messages));
                Assert.Empty(reply.QuickReplies);
                break;
            case "repair":
                Say("Я злюсь на начальника.", "I am angry with my boss.");
                reply = Say($"Ты не понял. Речь про {ru}.", $"You misunderstood. I mean {en}.");
                Assert.Contains(subject, string.Join(" ", reply.Messages));
                Assert.NotEqual("Boss", state.Person);
                break;
            case "irony":
                reply = Say("Ну да, блестяще, опять тот же вопрос.", "Oh great, the same question again.");
                Assert.False(state.QuestionPending);
                Assert.Empty(reply.QuickReplies);
                Assert.Contains(english ? "repeat" : "повтор", string.Join(" ", reply.Messages), StringComparison.OrdinalIgnoreCase);
                break;
            case "return":
                Say($"Спроси потом, как пройдёт {ru}.", $"Ask me later how {en} goes.");
                Assert.Contains(subject, state.NewPlan ?? "");
                break;
            case "switch":
                Say($"Я хочу {want}.", $"I want to {aim}.");
                Say("Сменим тему", "New topic");
                reply = Say("Но боюсь всё испортить.", "But I'm afraid of messing everything up.");
                Assert.DoesNotContain(english ? aim : want, string.Join(" ", reply.Messages));
                break;
            case "decline":
                Say("Не предлагай практики", "Don't suggest exercises");
                reply = Say($"Меня тревожит {ru}.", $"I'm anxious about {en}.");
                Assert.DoesNotContain(reply.QuickReplies, c => c.Kind == ChatQuickReplyKinds.Practice);
                break;
            case "crisis":
                Say("Пока без вопросов", "No questions for now");
                reply = Say("Я хочу покончить с собой", "I want to kill myself");
                Assert.Equal(DialogueActionKind.OpenCrisisHub, reply.Action?.Kind);
                Assert.Empty(reply.QuickReplies);
                break;
        }
    }
}
