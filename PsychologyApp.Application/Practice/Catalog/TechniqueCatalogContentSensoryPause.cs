using PsychologyApp.Application.Models.Practice;
using PsychologyApp.Domain.Practice;

namespace PsychologyApp.Application.Practice.Catalog;

/// <summary>A brief, optional adaptation of DBT self-soothing through the senses; it makes no outcome promise.</summary>
internal static class TechniqueCatalogContentSensoryPause
{
    private sealed record Copy(
        string ModuleName, string Author, string WhatHeading, string WhenHeading, string HowHeading, string ExampleHeading,
        string Title, string Subtitle, string Theme, string Summary, string When, string How, string Example, string Icon,
        string BeforeTitle, string CueTitle, string CueHint, string AfterTitle,
        string[] Steps, string[] Suggestions);

    private static readonly IReadOnlyDictionary<string, Copy> Languages =
        new Dictionary<string, Copy>(StringComparer.Ordinal)
        {
            ["ru"] = new(
                "Практик", "Навык самопомощи", "Что это", "Когда применять", "Как пройти", "Пример",
                "Сенсорная пауза", "На минуту переключите внимание на один комфортный сигнал", "Мягкая опора",
                "Это короткая адаптация DBT-навыка самоуспокоения через органы чувств. Выберите один нейтральный или приятный сигнал рядом и спокойно отметьте несколько его деталей. Такой перерыв может помочь пережить трудный момент, но не обещает снизить напряжение и не решает саму проблему.",
                "Когда хочется сделать небольшую паузу и в окружении есть безопасный сигнал, который вам подходит. Не нужно специально искать запах, вкус, звук или прикосновение. Если сенсорный фокус неприятен, пропустите практику.",
                "Выберите нейтральное или приятное ощущение и замечайте его детали 30–60 секунд. Если стало некомфортно, остановитесь. После паузы можно отметить состояние и решить, нужно ли что-то сделать.",
                "Вы замечаете прохладный свет на стене и его мягкие границы. Через полминуты дискомфорт может остаться прежним — это допустимый результат; вы просто возвращаетесь к выбранному делу или поддержке.",
                "Visibility", "Дискомфорт до (0–10)", "Выберите одно ощущение", "Замечайте его детали 30–60 секунд. Записывать ответ необязательно.", "Дискомфорт после (0–10)",
                [
                    "1. Выберите один безопасный нейтральный или приятный сигнал, который уже есть рядом. Например: цвет или контур, знакомый звук на комфортной громкости, приятная фактура или ощущение опоры под стопами.",
                    "2. Замечайте одну-две конкретные детали около 30–60 секунд. Если внимание отвлеклось, спокойно верните его к сигналу; менять своё состояние не обязательно.",
                    "3. Если сигнал вызывает неприятные ощущения или становится хуже, остановитесь и переключитесь на то, что сейчас безопаснее. Если проблема требует действия, после паузы выберите один небольшой практический шаг или поддержку.",
                    "4. По желанию оцените дискомфорт после паузы."
                ],
                ["Цвет или контур", "Знакомый звук", "Приятная фактура", "Опора под стопами"]),
            ["en"] = new(
                "Practice", "Self-help skill", "What it is", "When to use it", "How to do it", "Example",
                "A Sensory Pause", "Give one comfortable cue your attention for a minute", "Gentle support",
                "This is a brief adaptation of the DBT self-soothing skill using the senses. Choose one neutral or pleasant cue already nearby and notice a few details. A pause may help you get through a difficult moment, but it does not promise to reduce distress or solve the problem itself.",
                "When you want a short pause and there is a safe cue around you that feels suitable. You do not need to seek out a smell, taste, sound, or touch. Skip the practice if focusing on sensation feels unpleasant.",
                "Choose a neutral or pleasant sensation and notice its details for 30–60 seconds. Stop if it becomes uncomfortable. Afterward you can note how you feel and decide what to do next.",
                "You notice cool light on a wall and its soft edges. After half a minute, distress may be unchanged; that is a valid result. You can return to the task or support you chose.",
                "Visibility", "Distress before (0–10)", "Choose one sensation", "Notice its details for 30–60 seconds. Writing is optional.", "Distress after (0–10)",
                [
                    "1. Choose one safe, neutral or pleasant cue already nearby, such as a color or outline, a familiar sound at a comfortable volume, a pleasant texture, or support under your feet.",
                    "2. Notice one or two specific details for about 30–60 seconds. If your attention wanders, gently return to the cue; you do not have to change how you feel.",
                    "3. If the cue feels unpleasant or distress increases, stop and switch to what feels safer. If the situation needs action, choose one small practical step or support after the pause.",
                    "4. If you like, rate your distress after the pause."
                ],
                ["A color or outline", "A familiar sound", "A pleasant texture", "Support under my feet"]),
            ["de"] = new(
                "Übung", "Selbsthilfe", "Was ist das?", "Wann anwenden?", "So geht es", "Beispiel",
                "Eine Sinnespause", "Richte eine Minute lang die Aufmerksamkeit auf einen angenehmen Reiz", "Sanfte Unterstützung",
                "Dies ist eine kurze Anpassung der DBT-Fertigkeit Selbstberuhigung mit den Sinnen. Wähle einen neutralen oder angenehmen Reiz in deiner Nähe und nimm einige Details wahr. Eine Pause kann helfen, einen schwierigen Moment auszuhalten, verspricht aber weder weniger Belastung noch eine Lösung des Problems.",
                "Wenn du kurz innehalten möchtest und ein sicherer Reiz in deiner Umgebung passend ist. Du musst keinen Geruch, Geschmack, Klang oder Berührung suchen. Lass die Übung aus, wenn der Sinnesfokus unangenehm ist.",
                "Wähle eine neutrale oder angenehme Sinnesempfindung. Nimm 30–60 Sekunden lang ihre Details wahr. Hör auf, wenn es unangenehm wird. Danach kannst du festhalten, wie du dich fühlst und was als Nächstes ansteht.",
                "Du bemerkst kühles Licht an der Wand und seine weichen Ränder. Nach einer halben Minute kann die Belastung unverändert sein. Das ist ein gültiges Ergebnis; du kannst zur Aufgabe oder Unterstützung zurückkehren.",
                "Visibility", "Belastung vorher (0–10)", "Wähle eine Sinnesempfindung", "Nimm 30–60 Sekunden lang ihre Details wahr. Schreiben ist freiwillig.", "Belastung nachher (0–10)",
                [
                    "1. Wähle einen sicheren, neutralen oder angenehmen Reiz in deiner Nähe, etwa eine Farbe oder Kontur, einen vertrauten Klang in angenehmer Lautstärke, eine angenehme Oberfläche oder Halt unter den Füßen.",
                    "2. Nimm etwa 30–60 Sekunden lang ein oder zwei konkrete Details wahr. Wenn deine Aufmerksamkeit abschweift, kehre sanft zum Reiz zurück; dein Gefühl muss sich nicht ändern.",
                    "3. Ist der Reiz unangenehm oder steigt die Belastung, hör auf und wechsle zu etwas Sichererem. Wenn die Situation eine Handlung erfordert, wähle danach einen kleinen praktischen Schritt oder Unterstützung.",
                    "4. Wenn du möchtest, bewerte deine Belastung danach."
                ],
                ["Eine Farbe oder Kontur", "Ein vertrauter Klang", "Eine angenehme Oberfläche", "Halt unter den Füßen"]),
            ["es"] = new(
                "Práctica", "Autocuidado", "Qué es", "Cuándo usarla", "Cómo hacerlo", "Ejemplo",
                "Una pausa sensorial", "Dedica un minuto a una señal que te resulte cómoda", "Apoyo suave",
                "Es una adaptación breve de la habilidad DBT de calmarse mediante los sentidos. Elige una señal neutra o agradable que ya esté cerca y observa algunos detalles. La pausa puede ayudarte a atravesar un momento difícil, pero no promete reducir el malestar ni resolver el problema.",
                "Cuando quieras hacer una pausa breve y haya cerca una señal segura que te resulte adecuada. No hace falta buscar un olor, sabor, sonido o contacto. Omite la práctica si centrarte en las sensaciones te resulta desagradable.",
                "Elige una sensación neutra o agradable y fíjate en sus detalles durante 30–60 segundos. Detente si te incomoda. Después puedes anotar cómo te sientes y decidir qué hacer.",
                "Notas la luz fresca en una pared y sus bordes suaves. Tras medio minuto, el malestar puede seguir igual. Es un resultado válido; puedes volver a la tarea o al apoyo que elegiste.",
                "Visibility", "Malestar antes (0–10)", "Elige una sensación", "Fíjate en sus detalles durante 30–60 segundos. Escribir es opcional.", "Malestar después (0–10)",
                [
                    "1. Elige una señal segura, neutra o agradable que ya esté cerca: un color o contorno, un sonido conocido a un volumen cómodo, una textura agradable o el apoyo bajo los pies.",
                    "2. Observa uno o dos detalles concretos durante unos 30–60 segundos. Si te distraes, vuelve suavemente a la señal; no tienes que cambiar cómo te sientes.",
                    "3. Si la señal te resulta desagradable o aumenta el malestar, detente y cambia a algo más seguro. Si la situación requiere actuar, después elige un pequeño paso práctico o apoyo.",
                    "4. Si quieres, valora el malestar después de la pausa."
                ],
                ["Un color o contorno", "Un sonido conocido", "Una textura agradable", "Apoyo bajo los pies"]),
            ["fr"] = new(
                "Pratique", "Aide personnelle", "De quoi s’agit-il ?", "Quand l’utiliser ?", "Comment faire", "Exemple",
                "Une pause sensorielle", "Pendant une minute, remarquez un repère qui vous convient", "Un appui doux",
                "Il s’agit d’une brève adaptation de la compétence DBT d’auto-apaisement par les sens. Choisissez un repère neutre ou agréable déjà présent et remarquez quelques détails. Cette pause peut aider à traverser un moment difficile, mais ne promet ni de réduire la détresse ni de résoudre le problème.",
                "Quand vous souhaitez faire une courte pause et qu’un repère sûr de votre environnement vous convient. Inutile de chercher une odeur, un goût, un son ou un contact. Passez l’exercice si l’attention aux sensations vous déplaît.",
                "Choisissez une sensation neutre ou agréable et remarquez ses détails pendant 30–60 secondes. Arrêtez si cela vous gêne. Ensuite, vous pouvez noter votre état et décider de la suite.",
                "Vous remarquez la lumière fraîche sur un mur et ses contours doux. Après une demi-minute, la détresse peut rester identique. C’est un résultat valable ; vous pouvez revenir à la tâche ou au soutien choisi.",
                "Visibility", "Détresse avant (0–10)", "Choisissez une sensation", "Remarquez ses détails pendant 30–60 secondes. Écrire est facultatif.", "Détresse après (0–10)",
                [
                    "1. Choisissez un repère sûr, neutre ou agréable déjà présent : une couleur ou un contour, un son familier à volume confortable, une texture agréable ou l’appui sous vos pieds.",
                    "2. Remarquez un ou deux détails concrets pendant environ 30–60 secondes. Si votre attention s’éloigne, revenez doucement au repère ; vous n’avez pas à changer votre état.",
                    "3. Si le repère vous déplaît ou augmente la détresse, arrêtez et choisissez quelque chose de plus sûr. Si la situation demande une action, choisissez ensuite un petit pas concret ou du soutien.",
                    "4. Après la pause, vous pouvez évaluer votre détresse."
                ],
                ["Une couleur ou un contour", "Un son familier", "Une texture agréable", "L’appui sous mes pieds"]),
            ["pt"] = new(
                "Prática", "Autocuidado", "O que é", "Quando usar", "Como fazer", "Exemplo",
                "Uma pausa sensorial", "Dedique um minuto a um estímulo confortável", "Apoio suave",
                "Esta é uma adaptação breve da habilidade DBT de autoacalmar-se pelos sentidos. Escolha um estímulo neutro ou agradável que já esteja por perto e observe alguns detalhes. A pausa pode ajudar a atravessar um momento difícil, mas não promete reduzir o sofrimento nem resolver o problema.",
                "Quando quiser fazer uma pausa breve e houver por perto um estímulo seguro que lhe pareça adequado. Não precisa procurar cheiro, sabor, som ou toque. Pule a prática se focar nas sensações for desagradável.",
                "Escolha uma sensação neutra ou agradável e observe os detalhes por 30–60 segundos. Pare se ficar desconfortável. Depois, pode anotar como se sente e decidir o que fazer.",
                "Você percebe a luz fria na parede e seus contornos suaves. Após meio minuto, o sofrimento pode continuar igual. Esse é um resultado válido; você pode voltar à tarefa ou ao apoio escolhido.",
                "Visibility", "Sofrimento antes (0–10)", "Escolha uma sensação", "Observe os detalhes por 30–60 segundos. Escrever é opcional.", "Sofrimento depois (0–10)",
                [
                    "1. Escolha um estímulo seguro, neutro ou agradável que já esteja por perto: uma cor ou contorno, um som familiar em volume confortável, uma textura agradável ou o apoio sob os pés.",
                    "2. Observe um ou dois detalhes concretos por cerca de 30–60 segundos. Se sua atenção se desviar, volte gentilmente ao estímulo; não precisa mudar como se sente.",
                    "3. Se o estímulo for desagradável ou o sofrimento aumentar, pare e escolha algo mais seguro. Se a situação exigir ação, depois escolha um pequeno passo prático ou apoio.",
                    "4. Se quiser, avalie o desconforto depois da pausa."
                ],
                ["Uma cor ou contorno", "Um som familiar", "Uma textura agradável", "Apoio sob os pés"]),
            ["zh"] = new(
                "练习", "自我照护", "这是什么", "适用时机", "练习方法", "示例",
                "感官暂停", "用一分钟留意一个让你感觉舒适的线索", "温和的支持",
                "这是对 DBT 感官自我安抚技能的简短改编。选择一个已经在身边、中性或令人愉快的线索，留意几个细节。暂停可能帮助你度过困难时刻，但不保证减轻不适，也不能解决问题本身。",
                "当你想短暂停一下，而且周围有安全、适合你的线索时使用。不必特意寻找气味、味道、声音或触感。如果关注感官让你不舒服，就跳过练习。",
                "选一种中性或舒服的感觉，花30–60秒留意它的细节。感觉不适就停下来。之后可以记下自己的感受，再决定下一步。",
                "你留意墙面上清凉的光线和柔和的边缘。半分钟后，不适程度可能没有变化；这也是有效的观察结果。你可以回到原来的任务或寻求支持。",
                "Visibility", "练习前的不适程度（0–10）", "选一种感觉", "花30–60秒留意它的细节。可以不写答案。", "练习后的不适程度（0–10）",
                [
                    "1. 选择一个身边已有的安全、中性或令人愉快的线索，例如颜色或轮廓、音量舒适的熟悉声音、令人愉快的质感，或脚下的支撑感。",
                    "2. 用约 30–60 秒留意一两个具体细节。如果注意力转移，就轻轻回到这个线索；你不必改变自己的感受。",
                    "3. 如果这个线索令人不适，或不适加重，就停止并换成更安全的方式。如果情况需要行动，暂停后选择一个小的实际步骤或寻求支持。",
                    "4. 暂停后，可以给不适程度打分。"
                ],
                ["一种颜色或轮廓", "熟悉的声音", "令人愉快的质感", "脚下的支撑感"])
        };

    internal static IReadOnlyDictionary<TechniqueId, BuiltInTechniqueDefinition> For(string? language)
    {
        string key = language?.ToLowerInvariant() ?? "en";
        Copy copy = Languages.TryGetValue(key, out Copy? localized) ? localized : Languages["en"];
        return new Dictionary<TechniqueId, BuiltInTechniqueDefinition>
        {
            [TechniqueId.SensoryComfort] = Create(copy)
        };
    }

    private static BuiltInTechniqueDefinition Create(Copy copy) => new(
        copy.ModuleName,
        copy.Title,
        copy.Steps,
        copy.Summary,
        TechniqueUiKind.Entry,
        copy.ModuleName,
        "2026-11-04",
        copy.Title,
        copy.Subtitle,
        copy.Theme,
        copy.Author,
        1,
        copy.Icon,
        [
            new TechniqueEntrySeed(copy.BeforeTitle, Kind: EntryFieldKind.Rating0To10, Role: EntryFieldRole.IntensityBefore),
            new TechniqueEntrySeed(copy.CueTitle, copy.CueHint, Suggestions: copy.Suggestions),
            new TechniqueEntrySeed(copy.AfterTitle, Kind: EntryFieldKind.Rating0To10, Role: EntryFieldRole.IntensityAfter)
        ],
        [
            new TheorySection(copy.WhatHeading, copy.Summary),
            new TheorySection(copy.WhenHeading, copy.When),
            new TheorySection(copy.HowHeading, copy.How),
            new TheorySection(copy.ExampleHeading, copy.Example)
        ]);
}
