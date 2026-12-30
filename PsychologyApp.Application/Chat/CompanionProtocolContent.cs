using PsychologyApp.Application.Articles;
using PsychologyApp.Application.Conversation;
using PsychologyApp.Application.Conversation.Companion;

namespace PsychologyApp.Application.Chat;

/// <summary>
/// Wording of the guided exercises the companion runs inside the chat (checking a thought, solving a problem step by step), of the
/// follow-up on a step decided in an earlier chat, and of pointing to a questionnaire or an article. Psychologist review before release.
/// </summary>
public static class CompanionProtocolContent
{
    public const string Think = "think";
    internal const string NextStep = "next-step";
    internal const string Experiment = "experiment";
    internal const string Review = "experiment-review";

    internal static string ExperimentQuestion(int step, bool english) => (step, english) switch
    {
        (0, true) => "What do you expect to happen? Pick something observable in a safe everyday situation.",
        (0, false) => "Что, по-вашему, произойдёт? Выберите безопасную бытовую ситуацию и конкретный результат, который можно заметить.",
        (1, true) => "How sure are you about this prediction, from 0 to 10?",
        (1, false) => "Насколько вы уверены в прогнозе, от 0 до 10?",
        (_, true) => "What small, safe step could test it? I'll keep the step and prediction for a later chat.",
        _ => "Какой небольшой безопасный шаг поможет это проверить? Сохраню шаг и прогноз для следующего разговора."
    };

    internal static string ReviewQuestion(string prediction, int step, bool english) => step == 0
        ? english ? $"You expected “{prediction}”. What actually happened?" : $"Ваш прогноз — «{prediction}». Что произошло на деле?"
        : english ? "How sure would you be of that prediction now, from 0 to 10?"
                  : "Насколько вы сейчас уверены в таком прогнозе, от 0 до 10?";
    public const string Solve = "solve";
    public const string Deeper = "deeper";

    public const int ThinkBeliefBefore = 1;
    public const int ThinkBeliefAfter = 6;
    public const int SolveSteps = 4;
    public const int DeeperSteps = 5;

    /// <summary>The step decided on is kept short: it is quoted back in the next chat.</summary>
    public const int MaxPlanLength = 160;

    // ----- offers -----

    public static ChatQuickReply ThinkChip(bool english) =>
        new(ChatQuickReplyKinds.Act, english ? "Check this thought together" : "Проверить эту мысль вместе", "protocol:" + Think);

    public static ChatQuickReply SolveChip(bool english) =>
        new(ChatQuickReplyKinds.Act, english ? "Work out what to do, step by step" : "Разобрать по шагам, что делать", "protocol:" + Solve);

    public static ChatQuickReply StopChip(bool english) =>
        new(ChatQuickReplyKinds.Act, english ? "Stop here" : "Остановиться", "protocol:stop");

    public static string Stopped(bool english) => english
        ? "Okay, we'll end this exercise here. We can keep talking about something else."
        : "Хорошо, закончим это упражнение. Можем продолжить разговор о чём-то другом.";

    /// <summary>Shorter, prewritten alternatives for standard guided prompts. Unmapped prompts are repeated exactly.</summary>
    public static string? RephraseQuestion(string? protocol, int step, bool english) => (protocol, step, english) switch
    {
        (Think, 0, false) => "Какая мысль сейчас давит сильнее всего? Запишите её одной фразой, как она звучит в голове.",
        (Think, 0, true) => "Which thought is weighing on you most right now? Write it in one sentence, just as it sounds in your head.",
        (Think, 1, false) => "От 0 до 10: насколько правдивой кажется эта мысль сейчас?",
        (Think, 1, true) => "From 0 to 10, how true does this thought feel right now?",
        (Think, 2, false) => "Какие конкретные факты подтверждают эту мысль?",
        (Think, 2, true) => "What concrete facts support this thought?",
        (Think, 3, false) => "Что не подходит к этой мысли? Даже небольшое исключение.",
        (Think, 3, true) => "What does not fit this thought, even a small exception?",
        (Think, 4, false) => "Что бы вы сказали близкому, если бы он думал так о себе?",
        (Think, 4, true) => "What would you say to someone close to you who thought this about themselves?",
        (Think, 5, false) => "Как сказать то же самое точнее и справедливее?",
        (Think, 5, true) => "How could you say the same thing more accurately and fairly?",
        (Think, 6, false) => "А сейчас насколько вы верите первой мысли — от 0 до 10?",
        (Think, 6, true) => "After looking at it, how much do you believe the original thought now, from 0 to 10?",
        (Deeper, 0, false) => "Какая мысль об этом тяжелее всего? Запишите её коротко, как она звучит у вас в голове.",
        (Deeper, 0, true) => "Which thought about this weighs on you most? Write it briefly, just as it sounds in your head.",
        (Deeper, 1, false) => "Если это правда, что в этом для вас самое тяжёлое?",
        (Deeper, 1, true) => "If this were true, what would be the hardest part for you?",
        (Deeper, 2, false) => "Какой вывод о себе стоит за этой мыслью? Можно начать с «я…».",
        (Deeper, 2, true) => "What does this thought imply about you? You could start with “I…”.",
        (Deeper, 3, false) => "Что бы вы сказали близкому, который думает о себе так же?",
        (Deeper, 3, true) => "What would you say to someone close to you who thought the same about themselves?",
        (Deeper, 4, false) => "Как сказать о себе добрее, не искажая правду?",
        (Deeper, 4, true) => "How could you be kinder to yourself without changing the facts?",
        (Solve, 0, false) => "Что именно нужно решить? Достаточно одного предложения.",
        (Solve, 0, true) => "What exactly needs solving? One sentence is enough.",
        (Solve, 1, false) => "Назовите два-три возможных пути, даже если они неидеальны.",
        (Solve, 1, true) => "Name two or three possible options, even if they are not ideal.",
        (Solve, 2, false) => "Какой вариант сейчас проще всего попробовать?",
        (Solve, 2, true) => "Which option feels easiest to try right now?",
        (Solve, 3, false) => "Какой небольшой шаг займёт 10–15 минут и когда вы его сделаете?",
        (Solve, 3, true) => "What small step could take 10–15 minutes, and when will you try it?",
        _ => null
    };

    // ----- checking a thought (cognitive restructuring) -----

    public static string ThinkQuestion(int step, IReadOnlyList<string> notes, bool english) => step switch
    {
        0 => english
            ? "Let's look at the thought itself. Which thought is the heaviest right now? Write it as one sentence, the way it sounds in your head."
            : "Давайте посмотрим на саму мысль. Какая мысль сейчас самая тяжёлая? Запишите её одной фразой, так, как она звучит в голове.",
        1 => english ? "How much do you believe it right now, from 0 to 10?" : "Насколько вы в неё верите прямо сейчас, от 0 до 10?",
        2 when AbsoluteWord(notes.FirstOrDefault(), english) is { } word => english
            ? $"You used “{word}”. Think of one recent example. What did you actually see or hear?"
            : $"Вы написали «{word}». Вспомните один недавний случай. Что именно вы видели или слышали?",
        2 => english
            ? "What supports this thought? Only facts, what someone watching from the side could see."
            : "Что говорит за эту мысль? Только факты, то, что увидел бы человек со стороны.",
        3 when string.IsNullOrWhiteSpace(notes.ElementAtOrDefault(1)) => english
            ? "What else could explain what happened?"
            : "Чем ещё можно объяснить случившееся?",
        3 => english
            ? "What doesn't fit this thought, even a small exception?"
            : "Что не вписывается в эту мысль, даже если это мелочь?",
        4 => english
            ? "If someone close to you had this thought, what would you tell them?"
            : "Если бы так думал близкий вам человек, что бы вы ему сказали?",
        5 when ExceptionNote(notes) is { } example => english
            ? $"You wrote “{example}”. How would you put the thought if you took that into account?"
            : $"Вы написали «{example}». Как бы вы сформулировали мысль с учётом этого?",
        5 => english
            ? "Taking all this into account, how could the same thing be said more accurately and fairly?"
            : "С учётом всего этого, как можно сказать то же самое точнее и честнее?",
        _ => english ? "How much do you believe the first thought now, from 0 to 10?" : "Насколько вы теперь верите первой мысли, от 0 до 10?"
    };

    private static string? AbsoluteWord(string? thought, bool english) =>
        thought is null ? null : UtteranceText.Normalize(thought).Split(' ', StringSplitOptions.RemoveEmptyEntries)
            .FirstOrDefault(word => english ? word is "always" or "never" : word is "всегда" or "никогда");

    private static string? ExceptionNote(IReadOnlyList<string> notes) =>
        notes.ElementAtOrDefault(2) is { Length: > 0 and <= 120 } example ? example : null;

    public static string ThinkSummary(IReadOnlyList<string> notes, int before, int after, bool english)
    {
        string? thought = notes.ElementAtOrDefault(0);
        string? balanced = notes.ElementAtOrDefault(4);
        string detail = ExceptionNote(notes) is { } example && example != thought && example != balanced
            ? english ? $"\nYou also noted “{example}”." : $"\nВы также отметили «{example}»."
            : string.Empty;
        string next = after < before
            ? english ? "You can come back to this wording later." : "К этой формулировке можно вернуться позже."
            : english ? "You don't have to change your mind now." : "Необязательно менять своё мнение прямо сейчас.";
        return english
            ? $"“{thought}” — belief went from {before}/10 to {after}/10.{detail}\nYour wording now — “{balanced}”. {next}"
            : $"«{thought}» — уверенность в мысли была {before}/10, сейчас {after}/10.{detail}\nВаш вариант сейчас — «{balanced}». {next}";
    }

    // ----- looking deeper (the downward arrow): from a thought to what it says about oneself -----
    // No step asks what happened: the exercise follows the meaning of a thought, never the details of an event.

    public static ChatQuickReply DeeperChip(bool english) =>
        new(ChatQuickReplyKinds.Act, english ? "Look at what lies under it" : "Посмотреть, что под этим", "protocol:" + Deeper);

    public static string DeeperQuestion(int step, bool english) => step switch
    {
        0 => english
            ? "Let's look a little deeper. Which thought about this weighs on you most? Write it as one sentence, the way it sounds in your head."
            : "Давайте посмотрим чуть глубже. Какая мысль об этом тяготит больше всего? Запишите её одной фразой, так, как она звучит в голове.",
        1 => english
            ? "Suppose for a moment it is true. What would be the hardest thing about it, what would it mean?"
            : "Допустим на минуту, что это правда. Что в этом было бы самым тяжёлым, что бы это значило?",
        2 => english
            ? "And if that were so, what would it say about you? Under such thoughts there is often a short “I…”: “I can't cope”, “I don't matter”, “something is wrong with me”."
            : "А если и это так, что бы это говорило о вас самих? Под такими мыслями часто лежит короткое «я…»: «я не справляюсь», «я не важен», «со мной что-то не так».",
        3 => english
            ? "If someone close to you thought this about themselves, what would you tell them?"
            : "Если бы близкий вам человек думал так о себе, что бы вы ему сказали?",
        _ => english
            ? "Taking that into account, how could you say it about yourself more fairly and more kindly?"
            : "С учётом этого, как можно сказать о себе честнее и бережнее?"
    };

    public static string DeeperSummary(string thought, string belief, string kinder, bool english) => english
        ? $"Thought: “{thought}”. Under it: “{belief}”.\nThoughts like this about oneself usually form long ago and sound like the truth, though they are not. More fairly: “{kinder}”.\nIf this thought about yourself keeps coming back and gets in the way, it is worth working on with a psychologist: this is what therapy does best."
        : $"Мысль: «{thought}». Под ней: «{belief}».\nТакие мысли о себе обычно складываются давно и звучат как правда, хотя ею не являются. Честнее: «{kinder}».\nЕсли эта мысль о себе часто возвращается и мешает, с ней стоит поработать вместе с психологом: с этим терапия справляется лучше всего.";

    // ----- problem solving -----

    public static string SolveQuestion(int step, bool english) => step switch
    {
        0 => english
            ? "Let's take it apart. In one sentence: what exactly needs solving?"
            : "Давайте разберём. Одной фразой: что именно нужно решить?",
        1 => english
            ? "What options are there? Name two or three, even strange or imperfect ones."
            : "Какие есть варианты? Назовите два-три, даже странные или неидеальные.",
        2 => english ? "Which of them is the most doable right now?" : "Какой из них самый выполнимый прямо сейчас?",
        _ => english
            ? "What small step could you take in the next day?"
            : "Какой небольшой шаг вы можете сделать в ближайшие сутки?"
    };

    public static string SolveSummary(string problem, string choice, string step, bool english) => english
        ? $"Task: “{problem}”. The way you chose: “{choice}”. First step: “{step}”.\nNext time we talk, I'll ask how it went."
        : $"Задача: «{problem}». Выбранный путь: «{choice}». Первый шаг: «{step}».\nВ следующий раз я спрошу, как получилось.";

    // ----- the step decided in an earlier chat -----

    public static string PlanQuestion(string plan, bool english) => english
        ? $"Last time you decided: “{plan}”. How did it go?"
        : $"В прошлый раз вы решили: «{plan}». Как получилось?";

    public static IReadOnlyList<ChatQuickReply> PlanChips(bool english) =>
    [
        new(ChatQuickReplyKinds.Act, english ? "I did it" : "Получилось", "plan:done"),
        new(ChatQuickReplyKinds.Act, english ? "Partly" : "Частично", "plan:partly"),
        new(ChatQuickReplyKinds.Act, english ? "It didn't work out" : "Не вышло", "plan:no")
    ];

    public static string PlanAnswer(string result, bool english) => result switch
    {
        "done" => english
            ? "That's a real step, and you took it. What helped you do it?"
            : "Это настоящий шаг, и вы его сделали. Что помогло?",
        "partly" => english
            ? "Partly is already movement. What got in the way of the rest?"
            : "Частично — это уже движение. Что помешало сделать остальное?",
        _ => english
            ? "That happens. What got in the way, or does the step no longer fit?"
            : "Так бывает. Что помешало или этот шаг уже не подходит?"
    };

    // ----- a questionnaire when heavy days keep coming back -----

    public static string TestNudge(string testName, bool english) => english
        ? $"This isn't the first hard conversation in the last two weeks. The short {testName} questionnaire shows how strong it is; its result is useful to a specialist too."
        : $"За последние две недели это уже не первый тяжёлый разговор. Короткий опросник {testName} покажет, насколько это сильно; его результат пригодится и специалисту.";

    public static ChatQuickReply TestNudgeChip(string testId, string testName, bool english) =>
        new(ChatQuickReplyKinds.Act, english ? $"Take {testName}" : $"Пройти {testName}", "test:" + testId);

    public static string TestNudgeTransition(bool english) => english ? "Opening it." : "Открываю.";

    public static string TestName(string testId) => testId switch
    {
        "phq9" => "PHQ-9",
        "gad7" => "GAD-7",
        "pcl5" => "PCL-5",
        _ => testId
    };

    /// <summary>Which questionnaire measures a feeling that keeps coming back; null when none fits.</summary>
    public static string? TestFor(CompanionEmotion emotion, bool flashback) => flashback
        ? "pcl5"
        : emotion switch
        {
            CompanionEmotion.Sadness or CompanionEmotion.Exhaustion or CompanionEmotion.Loneliness => "phq9",
            CompanionEmotion.Anxiety or CompanionEmotion.Panic or CompanionEmotion.Overthinking => "gad7",
            _ => null
        };

    // ----- an article for what was talked about -----

    /// <summary>The article that explains the recognised state; a closed table, like the practices.</summary>
    public static string? ArticleFor(CompanionEmotion emotion, bool flashback) => flashback
        ? ArticleIds.TraumaFlashbacks
        : emotion switch
        {
            CompanionEmotion.Panic => ArticleIds.Panic,
            CompanionEmotion.Anxiety => ArticleIds.Anxiety,
            CompanionEmotion.Overthinking => ArticleIds.Rumination,
            CompanionEmotion.Anger => ArticleIds.Anger,
            CompanionEmotion.Resentment => ArticleIds.Conflicts,
            CompanionEmotion.Guilt => ArticleIds.ShameAndGuilt,
            CompanionEmotion.Sadness => ArticleIds.LowMood,
            CompanionEmotion.Exhaustion => ArticleIds.Burnout,
            CompanionEmotion.Loneliness => ArticleIds.Loneliness,
            CompanionEmotion.Procrastination => ArticleIds.Procrastination,
            _ => null
        };

    public static ChatQuickReply ArticleChip(Article article, bool english) =>
        new(ChatQuickReplyKinds.Act, english ? $"Read: {article.Title}" : $"Почитать: {article.Title}", "article:" + article.Id);

    public static string ArticleTransition(bool english) => english ? "Opening the article." : "Открываю статью.";
}
