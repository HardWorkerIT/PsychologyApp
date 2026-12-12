namespace PsychologyApp.Infrastructure.Data.Sql;

/// <summary>
/// Every insert is "INSERT … SELECT … WHERE NOT EXISTS (same moment, same content)": it reports 0 affected rows for a row the
/// database already has, which is what makes importing a backup twice harmless.
/// </summary>
internal static class BackupSql
{
    internal const string SelectTechniqueCompletions = """
        SELECT CompletionId, CompletionKind, ItemKey, ModuleName, PageName, CompletedAt, DurationSeconds
        FROM Completions WHERE CompletionKind = 'technique'
        ORDER BY CompletedAt DESC, CompletionId DESC LIMIT @limit;
        """;

    internal const string SelectSessionResults = """
        SELECT SessionResultId, ItemKey, CompletedAt, DurationSeconds, PayloadJson, PreIntensity,
            PostIntensity, ProgramType, ProgramWeek, Note, SavedToJournal, FollowUpEvent, FollowUpConclusion, FollowUpUpdatedAt, RestoreKey
        FROM SessionResults ORDER BY CompletedAt DESC, SessionResultId DESC LIMIT @limit;
        """;

    internal const string SelectTechniques = """
        SELECT Number, Date, Header, Description, Subject, Author, Algorithm, Image, IsCompleted
        FROM Techniques
        ORDER BY TechniqueId
        LIMIT @Limit;
        """;

    internal const string SelectExportMetrics = """
        SELECT
            (SELECT COUNT(*) FROM MoodEntries) AS MoodEntryCount,
            (SELECT COUNT(*) FROM TestResults) AS TestResultCount,
            (SELECT COUNT(*) FROM Completions WHERE CompletionKind = 'technique') AS CompletionCount,
            (SELECT COUNT(*) FROM SessionResults) AS SessionResultCount,
            (SELECT COUNT(*) FROM Techniques) AS TechniqueCount,
            (SELECT COUNT(*) FROM EscalationEvents) AS EscalationCount,
            COALESCE((SELECT SUM(COALESCE(length(CAST(Note AS BLOB)), 0)) FROM MoodEntries), 0)
            + COALESCE((SELECT SUM(
                COALESCE(length(CAST(TestId AS BLOB)), 0)
                + COALESCE(length(CAST(Summary AS BLOB)), 0)
                + COALESCE(length(CAST(DetailJson AS BLOB)), 0)
            ) FROM TestResults), 0)
            + COALESCE((SELECT SUM(
                COALESCE(length(CAST(CompletionKind AS BLOB)), 0)
                + COALESCE(length(CAST(ItemKey AS BLOB)), 0)
                + COALESCE(length(CAST(ModuleName AS BLOB)), 0)
                + COALESCE(length(CAST(PageName AS BLOB)), 0)
            ) FROM Completions WHERE CompletionKind = 'technique'), 0)
            + COALESCE((SELECT SUM(
                COALESCE(length(CAST(ItemKey AS BLOB)), 0)
                + COALESCE(length(CAST(PayloadJson AS BLOB)), 0)
                + COALESCE(length(CAST(FollowUpEvent AS BLOB)), 0)
                + COALESCE(length(CAST(FollowUpConclusion AS BLOB)), 0)
                + COALESCE(length(CAST(RestoreKey AS BLOB)), 0)
                + COALESCE(length(CAST(ProgramType AS BLOB)), 0)
                + COALESCE(length(CAST(Note AS BLOB)), 0)
            ) FROM SessionResults), 0)
            + COALESCE((SELECT SUM(
                COALESCE(length(CAST(Number AS BLOB)), 0)
                + COALESCE(length(CAST(Date AS BLOB)), 0)
                + COALESCE(length(CAST(Header AS BLOB)), 0)
                + COALESCE(length(CAST(Description AS BLOB)), 0)
                + COALESCE(length(CAST(Subject AS BLOB)), 0)
                + COALESCE(length(CAST(Author AS BLOB)), 0)
                + COALESCE(length(CAST(Algorithm AS BLOB)), 0)
                + COALESCE(length(CAST(Image AS BLOB)), 0)
            ) FROM Techniques), 0)
            + COALESCE((SELECT SUM(
                COALESCE(length(CAST(RiskLevel AS BLOB)), 0)
                + COALESCE(length(CAST(TriggerSource AS BLOB)), 0)
                + COALESCE(length(CAST(Action AS BLOB)), 0)
                + COALESCE(length(CAST(Notes AS BLOB)), 0)
            ) FROM EscalationEvents), 0)
            + COALESCE((SELECT
                COALESCE(length(CAST(Source AS BLOB)), 0)
                + COALESCE(length(CAST(Notes AS BLOB)), 0)
                + COALESCE(length(CAST(RiskLevel AS BLOB)), 0)
                FROM RiskAssessments
                ORDER BY RiskAssessmentId DESC
                LIMIT 1), 0)
            + COALESCE((SELECT SUM(length(CAST(Value AS BLOB)))
                FROM AppMetadata
                WHERE Key IN ('FavoriteQuoteTexts', 'BodyLog', 'ReadingState', 'ExposurePlan', 'SafetyPlan', 'SavedNextStep')), 0)
            AS Utf8PayloadBytes;
        """;

    internal const string InsertMood = """
        INSERT INTO MoodEntries (MoodLevel, Note, RecordedAt, BackupKey)
        SELECT @MoodLevel, @Note, @RecordedAt, @BackupKey
        WHERE NOT EXISTS (SELECT 1 FROM MoodEntries WHERE BackupKey = @BackupKey)
        AND NOT EXISTS (
            SELECT 1 FROM MoodEntries
            WHERE RecordedAt = @RecordedAt
              AND @Legacy
              AND ((MoodLevel = @MoodLevel AND IFNULL(Note, '') = IFNULL(@Note, ''))
                   OR (@AllowTimeMatch AND (SELECT COUNT(*) FROM MoodEntries WHERE RecordedAt = @RecordedAt) = 1)));
        """;

    internal const string InsertMoodCompletion = """
        INSERT INTO Completions (CompletionKind, ItemKey, ModuleName, PageName, CompletedAt, DurationSeconds)
        SELECT 'mood', 'mood', 'Practice', 'Mood', @RecordedAt, 0
        WHERE NOT EXISTS (SELECT 1 FROM Completions WHERE CompletionKind = 'mood' AND CompletedAt = @RecordedAt);
        """;

    internal const string InsertTestResult = """
        INSERT INTO TestResults (TestId, Score, Summary, DetailJson, CompletedAt)
        SELECT @TestId, @Score, @Summary, @DetailJson, @CompletedAt
        WHERE NOT EXISTS (
            SELECT 1 FROM TestResults
            WHERE TestId = @TestId AND CompletedAt = @CompletedAt
              AND Score IS @Score AND Summary IS @Summary AND DetailJson IS @DetailJson);
        """;

    internal const string InsertCompletion = """
        INSERT INTO Completions (CompletionKind, ItemKey, ModuleName, PageName, CompletedAt, DurationSeconds)
        SELECT @CompletionKind, @ItemKey, @ModuleName, @PageName, @CompletedAt, @DurationSeconds
        WHERE NOT EXISTS (
            SELECT 1 FROM Completions
            WHERE CompletionKind = @CompletionKind AND ItemKey = @ItemKey AND CompletedAt = @CompletedAt);
        """;

    private const string SessionResultIdentity = """
        ItemKey = @ItemKey AND CompletedAt = @CompletedAt
        AND DurationSeconds IS @DurationSeconds AND PayloadJson IS @PayloadJson
        AND PreIntensity IS @PreIntensity AND ProgramType IS @ProgramType AND ProgramWeek IS @ProgramWeek
        """;

    internal const string SelectSessionResultEdits = $"""
        SELECT PostIntensity, Note FROM SessionResults WHERE {SessionResultIdentity};
        """;

    private const string InsertSessionResultValues = """
        INSERT INTO SessionResults (
            ItemKey, CompletedAt, DurationSeconds, PayloadJson, PreIntensity, PostIntensity, ProgramType, ProgramWeek, Note,
            SavedToJournal, FollowUpEvent, FollowUpConclusion, FollowUpUpdatedAt, RestoreKey)
        SELECT
            @ItemKey, @CompletedAt, @DurationSeconds, @PayloadJson, @PreIntensity, @PostIntensity, @ProgramType, @ProgramWeek, @Note,
            @SavedToJournal, @FollowUpEvent, @FollowUpConclusion, @FollowUpUpdatedAt, @RestoreKey
        """;

    internal const string InsertSessionResult = $"""
        {InsertSessionResultValues}
        WHERE NOT EXISTS (
            SELECT 1 FROM SessionResults
            WHERE {SessionResultIdentity}
            LIMIT 1 OFFSET @MatchingResultIndex)
        AND NOT EXISTS (SELECT 1 FROM SessionResults WHERE RestoreKey = @RestoreKey);
        """;

    internal const string InsertAmbiguousJournalThoughtRecord = $"""
        {InsertSessionResultValues}
        WHERE (SELECT COUNT(*) FROM SessionResults WHERE {SessionResultIdentity}) > 1
        AND NOT EXISTS (SELECT 1 FROM SessionResults WHERE RestoreKey = @RestoreKey)
        AND NOT EXISTS (
            SELECT 1 FROM SessionResults WHERE {SessionResultIdentity}
            AND PostIntensity IS @PostIntensity AND Note IS @Note);
        """;

    private const string MatchJournalThoughtRecord = $"""
        SELECT SessionResultId FROM SessionResults
        WHERE {SessionResultIdentity}
            AND (RestoreKey = @RestoreKey
                OR ((NOT @HasPortableRestoreKey OR RestoreKey IS NULL)
                    AND NOT EXISTS (SELECT 1 FROM SessionResults WHERE RestoreKey = @RestoreKey)
                    AND ((PostIntensity IS @PostIntensity AND Note IS @Note)
                        OR (SELECT COUNT(*) FROM SessionResults WHERE {SessionResultIdentity}) = 1)))
        ORDER BY CASE WHEN RestoreKey = @RestoreKey THEN 0 ELSE 1 END, SessionResultId
        LIMIT 1
        """;

    internal const string HasConflictingJournalThoughtRecordKey = $"""
        SELECT EXISTS (SELECT 1 FROM SessionResults WHERE RestoreKey = @RestoreKey AND NOT ({SessionResultIdentity}));
        """;

    internal const string InsertPortableJournalThoughtRecord = $"""
        {InsertSessionResultValues}
        WHERE NOT EXISTS (SELECT 1 FROM SessionResults WHERE RestoreKey = @RestoreKey)
        AND NOT EXISTS ({MatchJournalThoughtRecord});
        """;

    internal const string MergeJournalThoughtRecord = $"""
        UPDATE SessionResults SET SavedToJournal = 1, RestoreKey = COALESCE(RestoreKey, @RestoreKey),
            FollowUpEvent = CASE WHEN @FollowUpUpdatedAt > COALESCE(FollowUpUpdatedAt, '') THEN @FollowUpEvent ELSE FollowUpEvent END,
            FollowUpConclusion = CASE WHEN @FollowUpUpdatedAt > COALESCE(FollowUpUpdatedAt, '') THEN @FollowUpConclusion ELSE FollowUpConclusion END,
            FollowUpUpdatedAt = CASE WHEN @FollowUpUpdatedAt > COALESCE(FollowUpUpdatedAt, '') THEN @FollowUpUpdatedAt ELSE FollowUpUpdatedAt END
        WHERE SessionResultId = ({MatchJournalThoughtRecord})
            AND (SavedToJournal = 0 OR @FollowUpUpdatedAt > COALESCE(FollowUpUpdatedAt, ''));
        """;

    internal const string BindJournalThoughtRecordRestoreKey = $"""
        UPDATE SessionResults SET RestoreKey = @RestoreKey
        WHERE SessionResultId = ({MatchJournalThoughtRecord}) AND RestoreKey IS NULL;
        """;

    internal const string InsertChatSession = """
        INSERT INTO ChatSessions (Title, CreatedAt, UpdatedAt, Emotion, Theme, FirstIntensity, LastIntensity, StateJson, BackupKey)
        SELECT @Title, @CreatedAt, @UpdatedAt, @Emotion, @Theme, @FirstIntensity, @LastIntensity, @StateJson, @BackupKey
        WHERE NOT EXISTS (SELECT 1 FROM ChatSessions WHERE BackupKey = @BackupKey);
        """;

    internal static readonly string MergeChatSession = $$"""
        WITH docs AS (
            SELECT UpdatedAt AS LocalRevision,
                CASE WHEN json_valid(StateJson) THEN StateJson ELSE '{}' END AS LocalDoc,
                CASE WHEN json_valid(@StateJson) THEN @StateJson ELSE '{}' END AS IncomingDoc,
                (SELECT CreatedAt FROM ChatMessages WHERE SessionId = @SessionId
                    ORDER BY CreatedAt DESC, MessageId DESC LIMIT 1) AS LocalMessageTime
            FROM ChatSessions WHERE SessionId = @SessionId
        ), revisions AS (
            SELECT
                CASE WHEN json_type(LocalDoc, '$.manualTitle') IS 'true' THEN
                    COALESCE({{UtcRevision("LocalDoc", "manualTitleChangedAt")}}, LocalRevision) END AS LocalTitleAt,
                CASE WHEN @Manual THEN
                    COALESCE({{UtcRevision("IncomingDoc", "manualTitleChangedAt")}}, @UpdatedAt) END AS IncomingTitleAt,
                COALESCE({{UtcRevision("LocalDoc", "dialogueChangedAt")}},
                    CASE WHEN json_type(LocalDoc, '$.manualTitle') IS 'true' THEN LocalMessageTime END, LocalRevision) AS LocalDialogueAt,
                COALESCE({{UtcRevision("IncomingDoc", "dialogueChangedAt")}},
                    CASE WHEN @Manual THEN @LastMessageAt END, @UpdatedAt) AS IncomingDialogueAt
            FROM docs
        ), choices AS (
            SELECT *,
                IncomingDialogueAt > LocalDialogueAt AS UseIncomingDialogue,
                CASE WHEN IncomingTitleAt IS NOT NULL THEN LocalTitleAt IS NULL OR IncomingTitleAt > LocalTitleAt
                    ELSE LocalTitleAt IS NULL AND IncomingDialogueAt > LocalDialogueAt END AS UseIncomingTitle
            FROM revisions
        ), merged AS (
            SELECT *,
                CASE WHEN UseIncomingTitle THEN IncomingTitleAt ELSE LocalTitleAt END AS TitleAt,
                CASE WHEN UseIncomingDialogue THEN @StateJson ELSE local.StateJson END AS Dialogue
            FROM choices JOIN ChatSessions AS local ON local.SessionId = @SessionId
        )
        UPDATE ChatSessions AS target SET
            Title = CASE WHEN UseIncomingTitle THEN @Title ELSE target.Title END,
            UpdatedAt = max(target.UpdatedAt, @UpdatedAt),
            Emotion = CASE WHEN UseIncomingDialogue THEN @Emotion ELSE target.Emotion END,
            Theme = CASE WHEN UseIncomingDialogue THEN @Theme ELSE target.Theme END,
            FirstIntensity = CASE WHEN UseIncomingDialogue THEN @FirstIntensity ELSE target.FirstIntensity END,
            LastIntensity = CASE WHEN UseIncomingDialogue THEN @LastIntensity ELSE target.LastIntensity END,
            StateJson = CASE WHEN TitleAt IS NOT NULL OR
                    CASE WHEN json_valid(Dialogue) THEN json_type(Dialogue) = 'object' ELSE 0 END
                THEN json_patch(CASE WHEN json_valid(Dialogue) THEN Dialogue ELSE '{}' END,
                    json_object('manualTitle', CASE WHEN TitleAt IS NOT NULL THEN json('true') END,
                        'manualTitleChangedAt', TitleAt, 'dialogueChangedAt', max(LocalDialogueAt, IncomingDialogueAt),
                        'promptKey', CASE WHEN json_valid(Dialogue) THEN
                            CASE WHEN json_type(Dialogue, '$.promptKey') = 'text' THEN json_extract(Dialogue, '$.promptKey')
                                ELSE '' END ELSE '' END))
                ELSE Dialogue
            END
        FROM merged
        WHERE target.SessionId = @SessionId AND (UseIncomingDialogue OR UseIncomingTitle OR target.UpdatedAt < @UpdatedAt
            OR CASE WHEN json_valid(Dialogue) THEN json_type(Dialogue) = 'object'
                AND json_type(Dialogue, '$.promptKey') IS NOT 'text' ELSE 0 END);
        """;

    // Text comparison preserves the ticks that SQLite's date functions would round off.
    private static string UtcRevision(string json, string key)
    {
        string value = $"json_extract({json}, '$.{key}')";
        return $"CASE WHEN json_type({json}, '$.{key}') = 'text' AND length({value}) = 28"
            + $" AND substr({value}, 28) = 'Z' AND julianday({value}) IS NOT NULL AND {value} <= @ImportTime THEN {value} END";
    }

    internal const string CreateChatMessageImportKeys = """
        CREATE TEMP TABLE BackupChatMessageImportKeys (
            KeyId INTEGER NOT NULL PRIMARY KEY,
            SessionId INTEGER NOT NULL,
            Role INTEGER NOT NULL,
            Text TEXT NOT NULL,
            CreatedAt TEXT NOT NULL
        );
        CREATE INDEX temp.IX_BackupChatMessageImportKeys_Lookup
            ON BackupChatMessageImportKeys (SessionId, Role, CreatedAt);
        """;

    internal const string InsertChatMessageImportKey = """
        INSERT INTO temp.BackupChatMessageImportKeys (KeyId, SessionId, Role, Text, CreatedAt)
        VALUES (@KeyId, @SessionId, @Role, @Text, @CreatedAt);
        """;

    internal const string SelectChatMessageCounts = """
        SELECT keys.KeyId, COUNT(messages.MessageId) AS MessageCount
        FROM ChatMessages AS messages INDEXED BY IX_ChatMessages_Session_Role_MessageId
        CROSS JOIN temp.BackupChatMessageImportKeys AS keys
        WHERE messages.SessionId IN @SessionIds
            AND keys.SessionId = messages.SessionId
            AND keys.Role = messages.Role
            AND keys.Text = messages.Text
            AND keys.CreatedAt = COALESCE(messages.OriginalCreatedAt, messages.CreatedAt)
        GROUP BY keys.KeyId;
        """;

    internal const string ClearChatMessageImportKeys = "DELETE FROM temp.BackupChatMessageImportKeys;";
    internal const string DropChatMessageImportKeys = "DROP TABLE temp.BackupChatMessageImportKeys;";

    internal const string InsertChatMessage = """
        INSERT INTO ChatMessages (SessionId, Role, Text, CreatedAt, OriginalCreatedAt, QuickRepliesJson)
        VALUES (@SessionId, @Role, @Text, @CreatedAt, @OriginalCreatedAt, @QuickRepliesJson);
        """;

    internal const string InsertChatMemoryIfMissing = """
        INSERT INTO ChatMemory (MemoryKey, MemoryValue) VALUES (@Key, @Value)
        ON CONFLICT(MemoryKey) DO NOTHING;
        """;

    internal const string RestoreFavoriteQuote = """
        INSERT INTO Quots (Title, Text, Theme, IsReaded, IsFavourite)
        VALUES ('', @Text, '', 1, 1)
        ON CONFLICT(Text) DO UPDATE SET IsFavourite = 1 WHERE Quots.IsFavourite = 0;
        """;

    internal const string InsertTechnique = """
        INSERT INTO Techniques (Number, Date, Header, Description, Subject, Author, Algorithm, Image, IsCompleted)
        SELECT @Number, @Date, @Header, @Description, @Subject, @Author, @Algorithm, @Image, @IsCompleted
        WHERE NOT EXISTS (
            SELECT 1 FROM Techniques WHERE Number = @Number AND Date = @Date AND Header = @Header AND Algorithm = @Algorithm);
        """;

    internal const string InsertRiskAssessmentIfNewest = """
        INSERT INTO RiskAssessments (
            AssessedAt, Source, Notes, HasSelfHarmThoughts, HasSevereDisorientation, HasSubstanceRisk, HasSevereInsomnia, RiskLevel)
        SELECT
            @AssessedAt, @Source, @Notes, @HasSelfHarmThoughts, @HasSevereDisorientation, @HasSubstanceRisk, @HasSevereInsomnia, @RiskLevel
        WHERE @AssessedAt > IFNULL((SELECT MAX(AssessedAt) FROM RiskAssessments), '');
        """;

    internal const string InsertProgramIfNoneActive = """
        INSERT INTO TherapyPrograms (ProgramKey, StartedAt, CurrentWeek, IsActive)
        SELECT @ProgramKey, @StartedAt, @CurrentWeek, @IsActive
        WHERE NOT EXISTS (SELECT 1 FROM TherapyPrograms WHERE IsActive = 1)
        ON CONFLICT(ProgramKey) DO NOTHING;
        """;

    internal const string InsertEscalation = """
        INSERT INTO EscalationEvents (CreatedAt, RiskLevel, TriggerSource, Action, Notes)
        SELECT @CreatedAt, @RiskLevel, @TriggerSource, @Action, @Notes
        WHERE NOT EXISTS (
            SELECT 1 FROM EscalationEvents WHERE CreatedAt = @CreatedAt AND TriggerSource = @TriggerSource AND Action = @Action);
        """;
}
