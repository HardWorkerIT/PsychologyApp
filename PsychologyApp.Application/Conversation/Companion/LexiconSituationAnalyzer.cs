using System.Collections.Concurrent;
using System.Text.RegularExpressions;

namespace PsychologyApp.Application.Conversation.Companion;

/// <summary>
/// Offline, dependency-free analyzer: weighted stem lexicon (Russian and English) with simple negation handling.
/// Term syntax: <c>stem</c> matches any word that starts with it, <c>=word</c> matches exactly, and a term containing a space is a phrase.
/// </summary>
public sealed partial class LexiconSituationAnalyzer : ISituationAnalyzer
{
    private const double MinScore = 1.0;

    private static readonly HashSet<string> Negations = ["не", "нет", "ни", "без", "no", "not", "never", "dont", "cant", "cannot"];
    private static readonly HashSet<string> PostfixNegations = ["нет", "нету", "отсутствует", "отсутствуют", "absent"];
    private static readonly HashSet<string> PostfixNegationModifiers = ["совсем", "почти", "вообще", "практически", "совершенно", "at", "all"];

    // A negation is still recognised across a short chain of these ("не чувствую себя очень тревожной"), but not across an arbitrary word —
    // normalization drops sentence punctuation, so an unbounded look-back would misread "Не знаю. Тревожусь" as negated.
    private static readonly HashSet<string> NegationModifiers = ["сильно", "очень", "так", "особо", "слишком", "совсем", "прямо", "чувствую", "ощущаю", "себя", "really", "very", "so", "too", "that", "feel", "feeling"];
    private const int MaxNegationModifiers = 3;
    private static readonly char[] SentenceTerminators = ['.', '!', '?', '…', '。', '！', '？', ';', '；', '\r', '\n', '—', '–'];

    private sealed record Entry(int Weight, string[] Terms);

    // These tables are declared across this partial type. Build them lazily so the merge always runs after every
    // static lexicon field has initialized, then reuse the merged arrays for all messages.
    private static readonly Lazy<Dictionary<CompanionEmotion, Entry[]>> CachedEmotionEntries = new(BuildEmotionEntries, LazyThreadSafetyMode.ExecutionAndPublication);
    private static readonly Lazy<HashSet<string>> SharedMatchTerms = new(BuildSharedMatchTerms, LazyThreadSafetyMode.ExecutionAndPublication);

    private static Dictionary<CompanionEmotion, Entry[]> BuildEmotionEntries() => Emotions.ToDictionary(
            pair => pair.Key,
            pair => new[]
            {
                pair.Value,
                Colloquial.GetValueOrDefault(pair.Key, []),
                Extended.GetValueOrDefault(pair.Key, [])
            }.SelectMany(entries => entries).ToArray());

    private static HashSet<string> BuildSharedMatchTerms() => CachedEmotionEntries.Value.Values
        .SelectMany(entries => entries)
        .SelectMany(entry => entry.Terms)
        .Concat(BodyTerms)
        .Concat(IntensityTerms)
        .Concat(Themes.Values.SelectMany(terms => terms))
        .Concat(Events.Values.SelectMany(terms => terms))
        .GroupBy(term => term, StringComparer.Ordinal)
        .Where(group => group.Skip(1).Any())
        .Select(group => group.Key)
        .ToHashSet(StringComparer.Ordinal);

    private static readonly Dictionary<CompanionEmotion, Entry[]> Emotions = new()
    {
        [CompanionEmotion.Panic] =
        [
            new(2, ["паник", "паническ", "задыха", "не могу дышать", "трудно дышать", "не хватает воздуха", "нечем дышать", "сердце колотит", "сердце бьется", "сердце выскакива", "накрыло", "накрывает", "умру", "умираю",
                    "приступ", "дереализ", "нереальн", "=ужас", "такой ужас", "в ужасе", "теряю сознание", "потерять сознание", "пульс зашкаливает",
                    "panic", "cant breathe", "cannot breathe", "cant get air", "cannot get air", "heart racing", "heart pounding", "hyperventilat", "attack", "going to die"])
        ],
        [CompanionEmotion.Anxiety] =
        [
            new(2, ["тревог", "тревож", "боюсь", "страшно", "напугал", "dread", "anxi", "afraid", "scared"]),
            new(1, ["волную", "волнов", "беспокой", "страх", "бояться", "боязн", "переживаю", "нервнича", "неуверен", "не по себе", "неопределенн", "worr", "nervous", "fear", "uneasy", "on edge", "stress"])
        ],
        [CompanionEmotion.Overthinking] =
        [
            new(2, ["накручива", "прокручива", "зациклил", "не могу перестать думать", "не могу переключиться", "мысли крутятся", "крутятся мысли", "навязчив", "лезут мысли", "мысли лезут", "постоянно думаю", "все думаю", "не выходит из головы", "голова гудит",
                    "overthink", "ruminat", "cant stop thinking", "cannot stop thinking", "replaying", "spiral", "racing thoughts", "obsess"]),
            new(1, ["обдумыва"])
        ],
        [CompanionEmotion.Anger] =
        [
            new(2, ["злюсь", "злит", "злост", "разозлил", "=зол", "=зла", "=злой", "бесит", "бешу", "ярост", "бешенств", "ненавиж", "взбес", "выбесил", "хочется взорваться", "angry", "anger", "furious", "rage", "pissed", "hate"]),
            new(1, ["раздража", "достал", "достаёт", "достает", "терпеть не могу", "irritat", "annoy", "=mad", "mad at"])
        ],
        [CompanionEmotion.Resentment] =
        [
            new(2, ["обид", "обиж", "несправедлив", "предал", "унизил", "унижен", "resent", "unfair", "betray", "humiliat"]),
            new(1, ["игнорир", "не ценят", "не уважа", "оскорбил", "обесцен", "пренебрег", "задел", "ignored", "disrespect", "=hurt", "offended", "unappreciated", "sting"])
        ],
        [CompanionEmotion.Guilt] =
        [
            // "cant forgive myself" is kept as one phrase, negation and all: the inability to forgive is itself
            // the guilt signal, unlike most phrases where a preceding negation cancels the match.
            new(2, ["виноват", "чувство вины", "чувствую вину", "=вину", "винов", "=виню", "=винюсь", "стыд", "казню себя", "cant forgive myself", "cannot forgive myself", "guilt", "ashamed", "shame", "my fault"]),
            new(1, ["жалею", "ошибся", "ошиблась", "косяк", "подвел", "подвела", "не оправдал", "неловк", "regret", "let down", "screwed up"])
        ],
        [CompanionEmotion.Sadness] =
        [
            new(2, ["груст", "тоск", "печал", "расстроил", "безнадеж", "депресс", "ничего не радует", "хочется плакать", "не вижу смысла", "sad", "hopeless", "depress", "grief"]),
            new(1, ["плач", "слез", "пустот", "=пусто", "тяжело на душе", "унын", "подавлен", "нет настроения", "cry", "tears", "empty", "=down"])
        ],
        [CompanionEmotion.Exhaustion] =
        [
            new(2, ["устал", "выгор", "сгора", "нет сил", "сил нет", "измотан", "вымотан", "истощ", "батарейка на нуле", "тело отказывает", "спать сутками", "tired", "exhaust", "burnout", "burn out", "drained", "no energy", "wiped out"]),
            new(1, ["не хочу ничего", "апати", "перегруз", "не высыпа", "бессонниц", "не могу уснуть", "не сплю", "не спится", "без отдыха", "cant sleep", "cannot sleep", "insomnia", "overwhelm"])
        ],
        [CompanionEmotion.Loneliness] =
        [
            new(2, ["одинок", "никому не нужен", "никому не нужна", "никому нет дела", "lonely", "isolated"]),
            new(1, ["я одна", "я один", "никого нет", "никто не понима", "не с кем", "alone", "nobody", "no one cares"])
        ],
        [CompanionEmotion.Procrastination] =
        [
            new(2, ["прокрастин", "откладыва", "не могу заставить", "не могу начать", "не могу собраться", "не могу подступиться", "procrastinat", "putting off", "cant start", "cannot start"]),
            new(1, ["=лень", "лениться", "дедлайн", "сроки горят", "ничего не делаю", "не получается начать", "cant focus", "deadline", "lazy"])
        ]
    };

    private static readonly string[] DelayableActionUrgeTerms =
    [
        "тянет написать", "хочется написать", "хочется отправить сообщение",
        "тянет проверить телефон", "хочется проверить телефон",
        "urge to text", "want to text", "want to send a message", "urge to send a message",
        "want to check my phone", "urge to check my phone"
    ];

    // Exclude explicit harm urges from the narrow phrase flag used to offer the optional practice.
    private static readonly string[] UnsafeActionUrgeTerms =
    [
        "ударить", "избить", "убить", "причинить вред", "навредить себе", "покончить с собой", "порезать себя",
        "hit him", "hit her", "hit them", "hurt him", "hurt her", "hurt them",
        "hurt myself", "harm myself", "kill myself", "suicid", "self harm", "attack him", "attack her", "attack them"
    ];


    private static readonly string[] BodyTerms =
    [
        "давит груд", "сдавл груд", "сжимает груд", "боль груд", "болит груд", "тяжест груд", "сердц колот", "сердц бьет", "сердц выскакива",
        "болит живот", "боль живот", "крутит живот", "голов болит", "головная боль", "тошн", "комок горл", "сжимает горл", "зажим плеч", "мышц зажим",
        "дрож", "трясет", "трясу", "потею", "спазм", "пульс зашкаливает", "ледяные руки", "не могу дышать",
        "tight chest", "chest tight", "tightness chest", "chest pain", "heart racing", "racing heart", "heart pounding", "pounding heart",
        "stomach ache", "stomach pain", "stomach cramps", "headache", "nausea", "shaking", "trembl", "sweat", "numb", "throat tight", "shoulder tension", "muscle tension", "cant breathe", "cannot breathe"
    ];

    private static readonly string[] BodyFocusAvoidanceTerms =
    [
        "не хочу дыхательн", "не хочу делать дыхательн", "не хочу упражнений с дыханием", "без упражнений с дыханием",
        "не предлагай дыхательн", "не предлагай дыхание", "не надо дыхательн", "без дыхательн", "не хочу следить за дыханием",
        "не хочу фокусироваться на дыхании", "не хочу концентрироваться на дыхании", "не хочу сосредотачиваться на дыхании",
        "не хочу фокусироваться на теле", "не хочу концентрироваться на теле", "не хочу сосредотачиваться на теле",
        "мне хуже от дыхания", "дыхание делает хуже", "мне не подходят дыхательные упражнения", "не люблю дыхательные упражнения",
        "no breathing exercise", "no breathing technique", "no breathwork", "dont want breathing", "dont want a breathing", "dont want to do breathing", "dont want to do breathwork", "dont suggest breathing", "dont suggest a breathing",
        "dont suggest breathwork", "dont want to focus on breathing", "dont want to focus on my body", "rather not focus on breathing", "rather not focus on my body",
        "breathing makes it worse", "breathwork makes it worse", "breathing exercises make it worse",
        "breathing feels uncomfortable", "breathing exercises feel uncomfortable", "i dont like breathing exercises", "body focused exercises make it worse"
    ];

    private static readonly string[] BodyFocusAcceptanceTerms =
    [
        "хочу дыхательную практику", "хочу дыхательное упражнение", "давай дыхательную практику",
        "давай дыхательное упражнение", "можно дыхательную практику", "можно дыхательное упражнение",
        "хочу попробовать дыхание", "мне подходят дыхательные упражнения",
        "i want a breathing exercise", "i want to try breathing", "give me a breathing exercise",
        "suggest a breathing exercise", "can we do a breathing exercise", "im okay with breathing",
        "i am okay with breathing", "im open to breathing exercises", "i am open to breathing exercises"
    ];

    private static readonly string[] IntensityTerms =
    [
        "очень", "сильн", "невыносим", "ужасн", "жутк", "крайне", "совсем", "постоянно", "все время", "не выдерживаю", "на пределе", "хуже некуда", "катастроф",
        "very", "extremely", "unbearable", "terrible", "awful", "constantly", "all the time", "at my limit", "worst"
    ];

    private static readonly Dictionary<CompanionTheme, string[]> Themes = new()
    {
        [CompanionTheme.Work] = ["работ", "начальник", "коллег", "проект", "зарплат", "офис", "увол", "собеседован", "=boss", "=work", "=job", "colleague", "office", "interview"],
        [CompanionTheme.Relationships] = ["отношен", "парень", "парня", "девушк", "=муж", "мужа", "жена", "жену", "партнер", "расстал", "бывш", "свидан", "boyfriend", "girlfriend", "husband", "=wife", "partner", "breakup", "relationship", "dating"],
        [CompanionTheme.Family] = ["мама", "мамы", "маму", "мамой", "=папа", "папой", "родител", "ребен", "=дети", "семь", "=брат", "сестр", "дочь", "дочк", "дочер", "=сын", "=сына", "=сыну", "=сыном", "внук", "внучк", "бабушк", "дедушк", "тёщ", "теща", "свекров", "mother", "father", "parents", "=child", "=kids", "family", "sister", "brother"],
        [CompanionTheme.Health] = ["здоров", "болезн", "врач", "диагноз", "болит", "=боль", "анализ", "обследовани", "health", "doctor", "illness", "diagnos", "=pain"],
        [CompanionTheme.Money] = ["=деньги", "денег", "=долг", "долги", "кредит", "ипотек", "=money", "=debt", "=loan", "=rent", "=bills"],
        [CompanionTheme.Study] = ["экзамен", "учеб", "сесси", "универ", "школ", "диплом", "зачет", "=exam", "=study", "university", "=school", "thesis", "=grade"],
        [CompanionTheme.News] = ["новост", "заголов", "=news", "headline", "newsfeed", "news feed"],
        [CompanionTheme.Feedback] = ["обратн связ", "замечан", "критик", "отзыв", "=feedback", "criticism", "review", "comment"]
    };

    public SituationAnalysis Analyze(string text) => AnalyzeCore(text, separateSpeakers: true);

    private SituationAnalysis AnalyzeCore(string text, bool separateSpeakers)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            return SituationAnalysis.Empty;
        }

        text = DropEndedClauses(text);
        if (string.IsNullOrWhiteSpace(text))
        {
            return SituationAnalysis.Empty;
        }

        string normalized = UtteranceText.Normalize(text);
        string[] tokens = normalized.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        int[] offsets = TokenOffsets(tokens);
        string outsideQuotes = UtteranceText.WithoutQuotedSpeech(text);
        string emotionText = outsideQuotes == text ? normalized : UtteranceText.Normalize(outsideQuotes);
        string[] emotionTokens = emotionText == normalized ? tokens : emotionText.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        int[] emotionOffsets = ReferenceEquals(emotionTokens, tokens) ? offsets : TokenOffsets(emotionTokens);
        bool[] sentenceStarts = SentenceStarts(text, tokens);
        bool[] emotionSentenceStarts = ReferenceEquals(emotionTokens, tokens) ? sentenceStarts : SentenceStarts(outsideQuotes, emotionTokens);
        bool emotionAttributedToOther = HasExplicitOtherEmotion(emotionText)
            || (outsideQuotes != text && ReportsOtherSpeech().IsMatch(emotionText));

        static int[] TokenOffsets(string[] words)
        {
            int[] positions = new int[words.Length];
            for (int i = 1; i < words.Length; i++)
            {
                positions[i] = positions[i - 1] + words[i - 1].Length + 1;
            }

            return positions;
        }

        Dictionary<(string Term, bool RespectNegation), int> matchCache = [];
        int MatchIndex(string term, bool respectNegation)
        {
            if (!SharedMatchTerms.Value.Contains(term))
            {
                return IndexOf(term, normalized, tokens, offsets, respectNegation, sentenceStarts);
            }

            var key = (term, respectNegation);
            if (!matchCache.TryGetValue(key, out int index))
            {
                index = IndexOf(term, normalized, tokens, offsets, respectNegation, sentenceStarts);
                matchCache.Add(key, index);
            }

            return index;
        }

        CompanionEmotion[] negatedEmotions = emotionTokens.Any(Negations.Contains)
            ? CachedEmotionEntries.Value
                .Where(pair => pair.Value.SelectMany(entry => entry.Terms)
                    .Where(term => !LexiconWords(term).Any(Negations.Contains))
                    .Any(term => HasNegatedMatch(term, emotionTokens, emotionSentenceStarts)))
                .Select(pair => pair.Key)
                .ToArray()
            : [];
        CompanionEvent[] negatedEvents = tokens.Any(Negations.Contains)
            ? Events
                .Where(pair => pair.Value
                    .Where(term => !LexiconWords(term).Any(Negations.Contains))
                    .Any(term => HasNegatedMatch(term, tokens, sentenceStarts)))
                .Select(pair => pair.Key)
                .ToArray()
            : [];

        Dictionary<CompanionEmotion, double> scores = [];
        Dictionary<CompanionEmotion, int> firstMention = [];
        HashSet<int> countedOffsets = [];
        foreach ((CompanionEmotion emotion, Entry[] entries) in CachedEmotionEntries.Value)
        {
            double score = 0;
            int first = int.MaxValue;
            // One word can be a near-typo of more than one listed stem for the same emotion (e.g. "тревога"
            // exactly matches "тревог" and, with typo tolerance, also "тревож") — count each starting position once.
            countedOffsets.Clear();
            foreach (Entry entry in entries)
            {
                foreach (string term in entry.Terms)
                {
                    int at = ReferenceEquals(emotionTokens, tokens)
                        ? MatchIndex(term, respectNegation: true)
                        : IndexOf(term, emotionText, emotionTokens, emotionOffsets, respectNegation: true, sentenceStarts: emotionSentenceStarts);
                    if (at >= 0 && countedOffsets.Add(at))
                    {
                        score += entry.Weight;
                        first = Math.Min(first, at);
                    }
                }
            }

            if (score > 0)
            {
                scores[emotion] = score;
                firstMention[emotion] = first;
            }
        }

        bool Matches(string term, bool respectNegation) => MatchIndex(term, respectNegation) >= 0;

        // Conservatively suppress the practice on any explicit harm mention, including a negated one; this is not crisis assessment.
        bool mentionsUnsafeAction = UnsafeActionUrgeTerms.Any(term =>
            normalized.Contains(term, StringComparison.Ordinal) || Matches(term, respectNegation: false)) ||
            UtteranceText.MentionsHarmToAnother(tokens);
        bool hasDelayableActionUrge = DelayableActionUrgeTerms.Any(term => Matches(term, respectNegation: true)) &&
            !mentionsUnsafeAction;
        bool hasBody = BodyTerms.Any(term => Matches(term, respectNegation: true));
        bool avoidsBodyFocus = BodyFocusAvoidanceTerms.Any(term => normalized.Contains(term, StringComparison.Ordinal));
        bool allowsBodyFocus = !avoidsBodyFocus && BodyFocusAcceptanceTerms.Any(term => normalized.Contains(term, StringComparison.Ordinal));
        if (hasBody && scores.ContainsKey(CompanionEmotion.Anxiety))
        {
            scores[CompanionEmotion.Panic] = scores.GetValueOrDefault(CompanionEmotion.Panic) + 1;
            firstMention.TryAdd(CompanionEmotion.Panic, firstMention[CompanionEmotion.Anxiety]);
        }

        // A flashback counts as acute distress, so the reply is the urgent path: help first, talk later.
        bool isFlashback = FlashbackTerms.Any(term => Matches(term, respectNegation: true));
        bool mentionsTrauma = TraumaTerms.Any(term => Matches(term, respectNegation: true));
        if (isFlashback)
        {
            scores[CompanionEmotion.Panic] = scores.GetValueOrDefault(CompanionEmotion.Panic) + 4;
            firstMention[CompanionEmotion.Panic] = 0;
        }

        bool hasLoss = LossTerms.Any(term => Matches(term, respectNegation: true));
        if (hasLoss)
        {
            // A death outweighs a stray "обида" or "тревога" elsewhere, while an explicitly denied death is not treated as grief.
            scores[CompanionEmotion.Sadness] = scores.GetValueOrDefault(CompanionEmotion.Sadness) + 4;
            firstMention.TryAdd(CompanionEmotion.Sadness, 0);
        }

        bool intense = IntensityTerms.Any(term => Matches(term, respectNegation: true));
        // Most hits first; a tie goes to the theme mentioned first ("the kids all day, my husband at work" is about the family, not the job).
        (CompanionTheme Theme, int Hits, int First) ScoreTheme(KeyValuePair<CompanionTheme, string[]> pair)
        {
            int hits = 0;
            int first = int.MaxValue;
            foreach (string term in pair.Value)
            {
                int at = MatchIndex(term, respectNegation: false);
                if (at >= 0)
                {
                    hits++;
                    first = Math.Min(first, at);
                }
            }

            return (pair.Key, hits, first);
        }

        IReadOnlyList<CompanionTheme> themes = Themes
            .Select(ScoreTheme)
            .Where(x => x.Hits > 0)
            .OrderByDescending(x => x.Hits)
            .ThenBy(x => x.First)
            .Take(2)
            .Select(x => x.Theme)
            .ToArray();

        IReadOnlyList<CompanionPerson> persons = PersonTerms
            .Select(pair => (Person: pair.Key, Hits: pair.Value.Count(term => Matches(term, respectNegation: false))))
            .Where(x => x.Hits > 0)
            .OrderByDescending(x => x.Hits)
            .Take(2)
            .Select(x => x.Person)
            .ToArray();

        // Equal scores are broken by whichever state the person mentioned first.
        List<KeyValuePair<CompanionEmotion, double>> ranked = scores
            .OrderByDescending(p => p.Value)
            .ThenBy(p => firstMention[p.Key])
            .ToList();
        CompanionEvent detectedEvent = DetectEvent(normalized, tokens, offsets, hasLoss, sentenceStarts);
        if (separateSpeakers && detectedEvent == CompanionEvent.JobLoss
            && !hasLoss && !mentionsTrauma && !isFlashback && !mentionsUnsafeAction)
        {
            string[] clauses = SpeakerClauseBoundary().Split(outsideQuotes);
            string ownText = string.Join(". ", clauses.Where(clause => ExplicitSelfClause().IsMatch(clause)));
            if (ownText.Length > 0 && clauses.Any(clause => OtherPersonJobLoss().IsMatch(clause)))
            {
                return AnalyzeCore(ownText, separateSpeakers: false);
            }
        }
        if (emotionAttributedToOther && separateSpeakers && !hasLoss && !mentionsTrauma && !isFlashback && !mentionsUnsafeAction)
        {
            string ownText = string.Join(". ", SpeakerClauseBoundary().Split(outsideQuotes)
                .Where(clause => ExplicitSelfClause().IsMatch(clause) && !HasExplicitOtherEmotion(UtteranceText.Normalize(clause))));
            SituationAnalysis own = AnalyzeCore(ownText, separateSpeakers: false);
            if (own.Emotion != CompanionEmotion.Unknown)
            {
                return own with
                {
                    Themes = themes,
                    Persons = persons,
                    Event = DetectEvent(normalized, tokens, offsets, hasLoss, sentenceStarts),
                    NegatedEvents = negatedEvents,
                    AvoidsBodyFocus = avoidsBodyFocus,
                    AllowsBodyFocus = allowsBodyFocus,
                    HasDelayableActionUrge = hasDelayableActionUrge
                };
            }
        }

        if (ranked.Count == 0 || ranked[0].Value < MinScore || emotionAttributedToOther)
        {
            return new SituationAnalysis(CompanionEmotion.Unknown, 0, hasBody, intense, themes, CompanionEmotion.Unknown, persons, hasLoss, DetectEvent(normalized, tokens, offsets, hasLoss, sentenceStarts)) { MentionsTrauma = mentionsTrauma, NegatedEmotions = negatedEmotions, NegatedEvents = negatedEvents, EmotionAttributedToOther = emotionAttributedToOther, HasDelayableActionUrge = hasDelayableActionUrge, AvoidsBodyFocus = avoidsBodyFocus, AllowsBodyFocus = allowsBodyFocus };
        }

        double top = ranked[0].Value;
        double second = ranked.Count > 1 ? ranked[1].Value : 0;
        CompanionEmotion secondary = ranked.Count > 1 && ranked[1].Value >= 2 && ranked[1].Value >= top * 0.6 ? ranked[1].Key : CompanionEmotion.Unknown;
        return new SituationAnalysis(ranked[0].Key, top / (top + second + 1), hasBody, intense, themes, secondary, persons, hasLoss, DetectEvent(normalized, tokens, offsets, hasLoss, sentenceStarts)) { IsFlashback = isFlashback, MentionsTrauma = mentionsTrauma, NegatedEmotions = negatedEmotions, NegatedEvents = negatedEvents, EmotionAttributedToOther = emotionAttributedToOther, HasDelayableActionUrge = hasDelayableActionUrge, AvoidsBodyFocus = avoidsBodyFocus, AllowsBodyFocus = allowsBodyFocus };
    }

    [GeneratedRegex(@"\b(?:он|она|они|мама|папа|друг|подруга|коллега) (?:мне )?(?:сказал\w*|написал\w*|ответил\w*)\b|\b(?:he|she|they|my (?:mother|father|friend|colleague)) (?:said|wrote|replied|told me)\b", RegexOptions.CultureInvariant)]
    private static partial Regex ReportsOtherSpeech();

    [GeneratedRegex(@"[.!?;\r\n]+|\s+(?:а|но|и|but|and)\s+", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex SpeakerClauseBoundary();

    [GeneratedRegex(@"^\s*(?:я|мне|меня|i)\b", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex ExplicitSelfClause();

    [GeneratedRegex(@"\b(?:уволили|сократили)\s+(?:моего\s+|мою\s+)?(?:мужа|жену|маму|папу|брата|сестру|друга|подругу|коллегу)\b|\bmy\s+(?:husband|wife|partner|friend|colleague|mother|father|brother|sister)\s+(?:was|got)\s+(?:fired|laid off|made redundant)\b", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex OtherPersonJobLoss();

    private static bool HasExplicitOtherEmotion(string normalized)
    {
        string[] clauses = normalized.Split([" а ", " и ", " но ", " and ", " but ", "."], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        foreach (string clause in clauses)
        {
            Match subject = OtherEmotionSubject().Match(clause);
            Match predicate = OtherEmotionPredicate().Match(clause);
            bool emotionFollowsOtherSubject = subject.Success
                && predicate.Success
                && subject.Index < predicate.Index
                && clause[subject.Index..predicate.Index].Count(char.IsWhiteSpace) <= 4;
            bool describesUserReactionToOther = CausesUserEmotion().IsMatch(clause);
            if (emotionFollowsOtherSubject && !describesUserReactionToOther)
            {
                return true;
            }
        }

        return false;
    }

    [GeneratedRegex(@"\b(?:мама|мам[ыуеой]|папа|пап[уы]|мать|отец|родител\w*|он|она|они|брат|сестр\w*|друг|подруг\w*|муж|жена|сын|дочь|mother|mom|father|dad|parent|he|she|they|brother|sister|friend|husband|wife|son|daughter)\b", RegexOptions.CultureInvariant)]
    private static partial Regex OtherEmotionSubject();

    [GeneratedRegex(@"\b(?:тревож\w*|пережива\w*|бою\w*|боится|груст\w*|злится|злятся|злюсь|сердится|устал\w*|виноват\w*|стыдится|одинок\w*|невидим\w*|worr\w*|anxious|afraid|scared|sad|angry|furious|tired|guilty|lonely|invisible|feels? (?:sad|angry|anxious|tired))\b", RegexOptions.CultureInvariant)]
    private static partial Regex OtherEmotionPredicate();

    [GeneratedRegex(@"\b(?:он|она|они)\s+(?:меня|мне)\s+(?:разозлил\w*|обидел\w*|напугал\w*|расстроил\w*)\b|\b(?:he|she|they)\s+made\s+me\s+(?:angry|sad|afraid|anxious)\b", RegexOptions.CultureInvariant)]
    private static partial Regex CausesUserEmotion();

    private const int PhraseWordGap = 3;

    // Lexicon terms are constant. Cache their tokenization once instead of allocating split arrays on every message.
    private static readonly ConcurrentDictionary<string, string[]> TermWords = new(StringComparer.Ordinal);

    private static string[] LexiconWords(string term) => TermWords.GetOrAdd(
        term,
        static value => value.Replace('-', ' ').Split(' ', StringSplitOptions.RemoveEmptyEntries));

    /// <returns>Character position of the earliest match in the normalised text, or -1.</returns>
    private static int IndexOf(string term, string normalized, string[] tokens, int[] offsets, bool respectNegation, bool[] sentenceStarts)
    {
        string t = term.Replace('ё', 'е');

        if (t.Contains(' ') || t.Contains('-'))
        {
            // Normalization turns a hyphen into a token boundary just like a space, so a term written with one
            // ("вдруг что-то случится") must be split the same way, or its hyphenated word can never match.
            return IndexOfPhrase(LexiconWords(t), tokens, offsets, respectNegation, sentenceStarts);
        }

        bool exact = t.StartsWith('=');
        string key = exact ? t[1..] : t;
        for (int i = 0; i < tokens.Length; i++)
        {
            bool hit = exact
                ? tokens[i] == key
                : tokens[i].StartsWith(key, StringComparison.Ordinal) || IsNearPrefixMatch(tokens[i], key);
            if (!hit)
            {
                continue;
            }

            if (respectNegation && (IsNegated(tokens, i, sentenceStarts) || IsNegatedAfter(tokens, i, sentenceStarts)))
            {
                continue;
            }

            return offsets[i];
        }

        return -1;
    }

    /// <summary>Typo tolerance for stems typed on a phone keyboard: one inserted or missing letter anywhere in the
    /// stem still counts as a match ("тревожусь" typed "тревжусь" or "тревоожусь"). Kept to stems of 6+ letters so
    /// short, already-ambiguous stems do not start colliding with unrelated words.</summary>
    private static bool IsNearPrefixMatch(string token, string key)
    {
        // The first letter must match exactly: typos rarely land on it, and without this guard a deletion-typo
        // window can drop the key's own first letter and start colliding with unrelated words (e.g. "устал" minus
        // its "у" becomes "стал", which then fuzzy-matches "стало"). Stems shorter than 6 letters are excluded
        // entirely: a single edit is too large relative to their length, e.g. "страх" (fear) vs "странный" (strange)
        // differ by one letter yet mean nothing alike.
        if (key.Length < 6 || token.Length < key.Length - 1 || token[0] != key[0])
        {
            return false;
        }

        // Only insertion (key.Length+1) and deletion (key.Length-1) windows are tried — same-length substitution
        // is deliberately excluded: Russian's rich vowel inflection means two unrelated words of equal length often
        // differ by exactly one letter ("пределе", at the limit, vs "предал", betrayed), which made substitution
        // tolerance a net false-positive source rather than a real typo-catcher.
        foreach (int take in stackalloc[] { key.Length - 1, key.Length + 1 })
        {
            if (take >= 1 && take <= token.Length && IsOneEditApart(token.AsSpan(0, take), key.AsSpan()))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>True when <paramref name="a"/> and <paramref name="b"/> differ by at most one substituted, inserted
    /// or deleted character (their lengths may differ by at most one).</summary>
    private static bool IsOneEditApart(ReadOnlySpan<char> a, ReadOnlySpan<char> b)
    {
        int diff = a.Length - b.Length;
        if (diff is < -1 or > 1)
        {
            return false;
        }

        int i = 0;
        int j = 0;
        bool usedEdit = false;
        while (i < a.Length && j < b.Length)
        {
            if (a[i] == b[j])
            {
                i++;
                j++;
                continue;
            }

            if (usedEdit)
            {
                return false;
            }

            usedEdit = true;
            if (a.Length == b.Length)
            {
                i++;
                j++;
            }
            else if (a.Length > b.Length)
            {
                i++;
            }
            else
            {
                j++;
            }
        }

        return true;
    }

    /// <summary>A negation word right before the match, or one <see cref="NegationModifiers"/> word away from it
    /// ("не сильно тревожусь"). Not checked after the match: normalization drops sentence punctuation, so "тревожусь.
    /// Не могу спать" and "тревожусь не могу спать" become indistinguishable and a look-ahead would misfire on the first.</summary>
    private static bool IsNegated(string[] tokens, int index, bool[] sentenceStarts)
    {
        if (sentenceStarts[index])
        {
            return false;
        }

        int modifiers = 0;
        for (int position = index - 1; position >= 0 && modifiers <= MaxNegationModifiers; position--)
        {
            if (sentenceStarts[position + 1])
            {
                break;
            }

            if (Negations.Contains(tokens[position]))
            {
                return true;
            }

            if (!NegationModifiers.Contains(tokens[position]) || modifiers == MaxNegationModifiers)
            {
                break;
            }

            modifiers++;
        }

        return false;
    }

    private static bool IsNegatedAfter(string[] tokens, int index, bool[] sentenceStarts)
    {
        for (int position = index + 1; position < tokens.Length && position <= index + 2; position++)
        {
            if (sentenceStarts[position])
            {
                break;
            }

            if (PostfixNegations.Contains(tokens[position]))
            {
                return true;
            }

            if (!PostfixNegationModifiers.Contains(tokens[position]))
            {
                break;
            }
        }

        return false;
    }

    private static bool HasNegatedMatch(string term, string[] tokens, bool[] sentenceStarts)
    {
        string[] words = LexiconWords(term);
        string firstWord = words[0];
        bool exact = firstWord.StartsWith('=');
        if (exact)
        {
            firstWord = firstWord[1..];
        }

        for (int start = 0; start < tokens.Length; start++)
        {
            bool firstMatches = exact
                ? tokens[start] == firstWord
                : tokens[start].StartsWith(firstWord, StringComparison.Ordinal) || (words.Length == 1 && IsNearPrefixMatch(tokens[start], firstWord));
            if (!firstMatches)
            {
                continue;
            }

            bool negatedBefore = IsNegated(tokens, start, sentenceStarts);

            int cursor = start;
            bool matched = true;
            for (int word = 1; word < words.Length; word++)
            {
                int next = -1;
                int limit = Math.Min(tokens.Length - 1, cursor + PhraseWordGap + 1);
                for (int candidate = cursor + 1; candidate <= limit; candidate++)
                {
                    if (sentenceStarts[candidate])
                    {
                        break;
                    }

                    if (tokens[candidate].StartsWith(words[word], StringComparison.Ordinal))
                    {
                        next = candidate;
                        break;
                    }
                }

                if (next < 0)
                {
                    matched = false;
                    break;
                }

                cursor = next;
            }

            if (matched && (negatedBefore || IsNegatedAfter(tokens, cursor, sentenceStarts)))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Matches a multi-word term even when up to <see cref="PhraseWordGap"/> extra words are inserted between
    /// its words ("не могу нормально дышать" still matches "не могу дышать"), and skips it when immediately negated.</summary>
    /// <returns>Character position of the phrase's first word, or -1.</returns>
    private static int IndexOfPhrase(string[] words, string[] tokens, int[] offsets, bool respectNegation, bool[] sentenceStarts)
    {
        for (int start = 0; start < tokens.Length; start++)
        {
            if (!tokens[start].StartsWith(words[0], StringComparison.Ordinal))
            {
                continue;
            }

            if (respectNegation && IsNegated(tokens, start, sentenceStarts))
            {
                continue;
            }

            int cursor = start;
            bool matched = true;
            for (int w = 1; w < words.Length; w++)
            {
                int next = -1;
                int limit = Math.Min(tokens.Length - 1, cursor + PhraseWordGap + 1);
                for (int k = cursor + 1; k <= limit; k++)
                {
                    if (sentenceStarts[k])
                    {
                        break;
                    }

                    if (tokens[k].StartsWith(words[w], StringComparison.Ordinal))
                    {
                        next = k;
                        break;
                    }

                    if (Negations.Contains(tokens[k]))
                    {
                        break;
                    }
                }

                if (next < 0)
                {
                    matched = false;
                    break;
                }

                cursor = next;
            }

            if (matched && (!respectNegation || !IsNegatedAfter(tokens, cursor, sentenceStarts)))
            {
                return offsets[start];
            }
        }

        return -1;
    }

    private static bool[] SentenceStarts(string text, string[] tokens)
    {
        bool[] starts = new bool[tokens.Length];
        int tokenIndex = 0;
        foreach (string sentence in text.Split(SentenceTerminators, StringSplitOptions.RemoveEmptyEntries))
        {
            string normalized = UtteranceText.Normalize(sentence);
            if (normalized.Length == 0)
            {
                continue;
            }

            string[] sentenceTokens = normalized.Split(' ', StringSplitOptions.RemoveEmptyEntries);
            if (tokenIndex + sentenceTokens.Length > tokens.Length)
            {
                return new bool[tokens.Length];
            }

            starts[tokenIndex] = true;
            tokenIndex += sentenceTokens.Length;
        }

        return tokenIndex == tokens.Length ? starts : new bool[tokens.Length];
    }
}
