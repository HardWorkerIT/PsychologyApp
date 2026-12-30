using PsychologyApp.Presentation.Entities.Test;
using PsychologyApp.Presentation.Shared.Navigation;

namespace PsychologyApp.Presentation.App.Routes;

public interface INavigationService
{
    INavigation Navigation { get; }
    Task GoBackAsync();
    Task GoToRootAsync();
    Task GoToTechniqueAsync(TechniqueId techniqueId);
    Task<NavigationRunStatus> OpenReminderTechniqueAsync(TechniqueId techniqueId);
    string? ChatPracticeSituation { get; }
    Task GoToChatPracticeAsync(TechniqueId techniqueId, Action onCompleted, string? situation);
    Task<NavigationRunStatus> OpenNextPracticeAsync(TechniqueId techniqueId);
    Task GoToCreatedAsync(long techniqueId);
    Task GoToDesignerAsync(long techniqueId);
    Task GoToUserProfileAsync();
    Task GoToPracticeHistoryAsync();
    Task GoToJournalAsync();
    Task<NavigationRunStatus> OpenReminderJournalAsync();
    Task GoToJournalDayAsync(DateOnly day);
    Task GoToJournalOverviewAsync();
    Task GoToJournalTimelineAsync();
    Task GoToOptionsAsync();
    Task GoToInfoAsync();
    Task GoToFormAsync();
    Task GoToSettingsAsync();
    Task GoToTheoryAsync(string content, TechniqueId? techniqueId = null);
    Task GoToFindProblemAsync(string? description, List<string> algorithm, string? comment, Func<Task> startTest, string? testId = null);
    Task GoToQuestionPageAsync(List<Question> questions, Func<int, string> scoreAnalyzer, bool singleAnswer, TestSessionInfo? session = null);
    Task GoToLuscherTestAsync(LuscherMode mode);
    Task GoToStandardTestAsync();
    Task GoToAlternativeTestAsync();
    Task GoToTestHistoryAsync(string testId, string testTitle);
    Task GoToTestsListAsync();
    Task<NavigationRunStatus> GoToTestResultAsync(
        TestResultInfo result,
        CancellationToken cancellationToken = default);
    Task GoToTestsTabAsync();
    Task GoToPracticeTabAsync();
    Task GoToQuotesAsync();
    Task<NavigationRunStatus> GoToReminderQuotesAsync();
    Task GoToQuotesFavoritesAsync();
    Task GoToPrayersAsync();
    Task GoToForYouAsync();
    Task GoToCoursesAsync();
    Task GoToArticlesAsync();
    Task GoToAnchorThoughtsAsync();
    Task GoToBodyAsync();
    Task GoToInsightsAsync();
    Task<NavigationRunStatus> GoToPracticeCompletionAsync(int activeDays, string? completedItemKey = null, long? sessionResultId = null);
    Task ShowOnboardingAsync();
    Task GoToChatListAsync();
    /// <param name="opener">For a new chat: words the person picked to begin with, sent as their first message.</param>
    Task GoToChatAsync(long? sessionId = null, string? topic = null, string? opener = null);
    Task<NavigationRunStatus> GoToReminderChatAsync();
    Task GoToThoughtRecordChatAsync(PsychologyApp.Application.Chat.CompanionInput.ThoughtRecord record);
    Task GoToCompanionProfileAsync();

    /// <summary>The page about one chat: what it held, renaming and deleting it.</summary>
    Task GoToChatInfoAsync(long sessionId);
    Task GoToCrisisHubAsync();
    Task GoToRiskCheckAsync(string source);
    Task GoToSafetyPlanAsync();
    Task GoToExposureAsync();
    Task GoToArticleAsync(string articleId);
    Task GoToTestAsync(string testId);
    Task GoToCourseAsync(string courseId);
    Task GoToCourseDayAsync(string courseId, int day);
    Task GoToDataBackupAsync();
}
