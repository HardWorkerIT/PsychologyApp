using System.Text.RegularExpressions;
using PsychologyApp.Application.Conversation;

namespace PsychologyApp.Application.Chat;

internal enum CompanionDecisionKind { ReplyTiming, ContactChannel }

internal sealed record CompanionDecision(
    CompanionDecisionKind Kind, int Turn, bool FirstUnavailable = false, bool SecondUnavailable = false);

internal static partial class CompanionDecisionContent
{
    private const string Request = @"(?:help me (?:decide|choose|compare)(?: whether to)?|should i|what is better|whats better|лучше|что лучше|сравни|помоги (?:выбрать|решить|сравнить)) ";

    [GeneratedRegex(@"^(?:" + Request + @")?(?:reply|respond|answer|ответить) (?:сейчас или (?:подождать до )?завтра|завтра или сейчас|now or (?:wait until )?tomorrow|tomorrow or now)$", RegexOptions.CultureInvariant)]
    private static partial Regex TimingOptions();

    [GeneratedRegex(@"^(?:" + Request + @")?(?:позвонить или написать|написать или позвонить|call or text|text or call|call or send a message|send a message or call)$", RegexOptions.CultureInvariant)]
    private static partial Regex ChannelOptions();

    [GeneratedRegex("^" + Request, RegexOptions.CultureInvariant)]
    private static partial Regex ChoiceRequest();

    [GeneratedRegex(@"\b(?:после разговора|после беседы|после ссоры|after (?:the |that |our )?(?:conversation|argument)|after talking)\b", RegexOptions.CultureInvariant)]
    private static partial Regex AfterConversation();

    [GeneratedRegex(@"^срок сегодня\s*,?\s*до\s+\d{1,2}(?::\d{2})?[.!]?$", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex TodayDeadlineWithTime();

    private static readonly char[] SentenceBreaks = ['.', '!', '?', ';', '…', '\r', '\n'];
    private static readonly char[] ConstraintBreaks = [.. SentenceBreaks, ','];

    internal static CompanionDecisionKind? ReadChoice(string text)
    {
        if (!text.Contains(" или ", StringComparison.OrdinalIgnoreCase) && !text.Contains(" or ", StringComparison.OrdinalIgnoreCase))
        {
            return null;
        }

        text = UtteranceText.WithoutQuotedSpeech(text);
        bool hasQuestion = text.Contains('?');
        foreach (string sentence in text.Split(SentenceBreaks, StringSplitOptions.RemoveEmptyEntries))
        {
            string clause = UtteranceText.Normalize(sentence);
            if (!hasQuestion && !ChoiceRequest().IsMatch(clause))
            {
                continue;
            }

            if (TimingOptions().IsMatch(clause))
            {
                return CompanionDecisionKind.ReplyTiming;
            }

            if (ChannelOptions().IsMatch(clause))
            {
                return CompanionDecisionKind.ContactChannel;
            }
        }

        return null;
    }

    internal static CompanionDecision? ApplyConstraints(CompanionDecision decision, string text, bool requireOnlyConstraints = false)
    {
        string normalized = UtteranceText.Normalize(UtteranceText.WithoutQuotedSpeech(text));
        if (decision.Kind == CompanionDecisionKind.ContactChannel
            && normalized is "не могу ни звонить ни писать" or "я не могу ни звонить ни писать" or "не могу ни позвонить ни написать"
                or "i cant call or text" or "i cannot call or text" or "neither calling nor texting is possible")
        {
            return decision with { FirstUnavailable = true, SecondUnavailable = true };
        }

        if (decision.Kind == CompanionDecisionKind.ReplyTiming && TodayDeadlineWithTime().IsMatch(text.Trim()))
        {
            return decision with { SecondUnavailable = true };
        }

        bool recognised = false;
        foreach (string part in UtteranceText.WithoutQuotedSpeech(text).Split(ConstraintBreaks, StringSplitOptions.RemoveEmptyEntries))
        {
            string clause = UtteranceText.Normalize(part);
            (bool? First, bool? Second) constraint = decision.Kind switch
            {
                CompanionDecisionKind.ReplyTiming => clause switch
                {
                    "сейчас не могу ответить" or "я не могу ответить сейчас" or "i cant reply now" or "i cannot reply right now" => (true, null),
                    "могу ответить сейчас" or "i can reply now" => (false, null),
                    "завтра уже поздно" or "завтра поздно" or "нужно ответить сегодня" or "надо ответить сегодня"
                        or "tomorrow is too late" or "tomorrow would be too late" or "i need to reply today"
                        or "the deadline is today" or "срок сегодня" or "срок до конца дня" => (null, true),
                    "завтра еще можно ответить" or "могу ответить завтра" or "tomorrow is still fine"
                        or "i can reply tomorrow" => (null, false),
                    _ => (null, null)
                },
                CompanionDecisionKind.ContactChannel => clause switch
                {
                    "не могу позвонить" or "позвонить не могу" or "я не могу позвонить" or "не хочу звонить" or "i dont want to call"
                        or "i cant call" or "i cannot call" => (true, null),
                    "могу позвонить" or "i can call" => (false, null),
                    "не могу написать" or "я не могу написать" or "i cant text" or "i cannot text" => (null, true),
                    "могу написать" or "i can text" => (null, false),
                    _ => (null, null)
                },
                _ => (null, null)
            };
            if (constraint is not (null, null))
            {
                recognised = true;
                decision = decision with
                {
                    FirstUnavailable = constraint.First ?? decision.FirstUnavailable,
                    SecondUnavailable = constraint.Second ?? decision.SecondUnavailable
                };
            }
            else if (requireOnlyConstraints && clause.Length > 0 && !UtteranceClassifier.ExplicitlyDeclinesPractices(part))
            {
                return null;
            }
        }

        return recognised ? decision : null;
    }

    internal static string Compare(CompanionDecision decision, bool english) =>
        (decision.Kind, decision.FirstUnavailable, decision.SecondUnavailable) switch
        {
            (_, true, true) => english
                ? "Neither of the two options fits what you described. Is there another time or way to get in touch?"
                : "Оба варианта отпадают с учётом ваших условий. Есть другое время или способ связаться?",
            (CompanionDecisionKind.ReplyTiming, _, true) => english
                ? "Waiting until tomorrow misses your deadline. You can reply briefly before the deadline and leave the longer discussion for later."
                : "Если ждать до завтра, вы пропустите срок. Можно коротко ответить до срока и оставить подробный разговор на потом.",
            (CompanionDecisionKind.ReplyTiming, true, _) => english
                ? "Replying now is out. If there is no earlier deadline, tomorrow gives you time to decide what you want to say."
                : "Ответ сейчас отпадает. Если нет более раннего срока, до завтра можно обдумать, что вы хотите сказать.",
            (CompanionDecisionKind.ReplyTiming, _, _) => english
                ? "Replying now can clear up an urgent point. Waiting until tomorrow gives you time to choose your words. Is there a deadline for replying?"
                : "Ответ сейчас поможет прояснить срочный вопрос. Пауза до завтра даст время подобрать слова. Есть срок, до которого нужно ответить?",
            (CompanionDecisionKind.ContactChannel, true, _) => english
                ? "A call is out for now. A short message gives you room to choose your words and leaves the other person time to reply."
                : "Звонок пока отпадает. В коротком сообщении можно подобрать слова и дать собеседнику время ответить.",
            (CompanionDecisionKind.ContactChannel, _, true) => english
                ? "A message is out for now. If a call is possible, you can start by asking whether it's a good time to talk."
                : "Сообщение пока отпадает. Если можно позвонить, начните с вопроса, удобно ли сейчас поговорить.",
            _ => english
                ? "A call lets you hear each other's tone and clarify things right away. A message gives you both time to choose your words. Which matters more this time?"
                : "Звонок позволяет услышать интонацию и сразу уточнить непонятное. Сообщение даёт обоим время подобрать слова. Что важнее в этой ситуации?"
        };

    internal static bool AsksAboutAfterConversation(string text) =>
        (text.Contains("после", StringComparison.OrdinalIgnoreCase) || text.Contains("after", StringComparison.OrdinalIgnoreCase))
        && UtteranceText.WithoutQuotedSpeech(text).Split(SentenceBreaks, StringSplitOptions.RemoveEmptyEntries)
            .Any(sentence => AfterConversation().IsMatch(UtteranceText.Normalize(sentence))
                && UtteranceClassifier.Classify(sentence, hasFeeling: false) == Utterance.AsksWhy);

    internal static bool IsConversationFollowUp(string text, string lastDisclosure) =>
        (UtteranceText.Normalize(text) is "почему" or "почему так" or "почему мне так плохо"
            or "why" or "why is that" or "why do i feel this way")
        && AfterConversation().IsMatch(UtteranceText.Normalize(UtteranceText.WithoutQuotedSpeech(lastDisclosure)));

    internal static string WhyAfterConversation(string disclosure, bool english)
    {
        if (CompanionCaseContent.SaidPhrase(disclosure) is not null)
        {
            return english
                ? "The words you mentioned might be part of what made the conversation hard. It's hard to know for sure. What affected you more: the words themselves or what you thought they meant?"
                : "Слова, которые вы привели, могли повлиять на то, как вы пережили разговор. Трудно сказать наверняка. Что задело сильнее: сами слова или то, как вы их поняли?";
        }

        return english
            ? "You mentioned the conversation. From the timing alone, it's hard to know what affected you. What stayed with you more: the words that were said or something left unsaid?"
            : "Вы упомянули разговор. По одному совпадению во времени трудно сказать, что именно повлияло на вас. Что больше осталось с вами: сказанные слова или то, что осталось несказанным?";
    }
}
