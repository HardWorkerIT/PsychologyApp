using PsychologyApp.Presentation.Shared.Common;
using PsychologyApp.Presentation.Models.Practice.Techniques;
using PsychologyApp.Application.Abstractions.Persistence;


namespace PsychologyApp.Presentation.Shared.Services.Preferences;

public sealed class MauiUserPreferencesStore(IOnboardingConcernRepository? onboardingConcernRepository = null) : IUserPreferencesStore
{
    private const string PendingContentRemindersKey = "PendingContentReminders";

    private IOnboardingConcernRepository ConcernRepository => onboardingConcernRepository
        ?? throw new InvalidOperationException("Onboarding concern persistence requires the registered encrypted repository.");

    public event Action? Changed
    {
        add => UserPreferences.Changed += value;
        remove => UserPreferences.Changed -= value;
    }

    public UserPreferencesState Load() => UserPreferences.Load();

    public async Task SaveAsync(UserPreferencesState state, CancellationToken cancellationToken = default)
    {
        string concern = UserPreferences.NormalizeOnboardingConcernKey(state.OnboardingConcern);
        if (!string.Equals(concern, UserPreferences.Load().OnboardingConcern, StringComparison.Ordinal))
        {
            await ConcernRepository.SaveAsync(concern, cancellationToken).ConfigureAwait(false);
        }

        UserPreferences.Save(state with { OnboardingConcern = concern });
    }

    public void ApplyAll() => UserPreferences.ApplyAll();

    public void ApplyPreview(UserPreferencesState state) => UserPreferences.ApplyPreview(state);

    public async Task RestoreOnboardingConcernAsync(CancellationToken cancellationToken = default)
    {
        string? storedConcern = await ConcernRepository.GetAsync(cancellationToken).ConfigureAwait(false);
        string? legacyConcern = UserPreferences.GetLegacyOnboardingConcern();
        string concern = UserPreferences.NormalizeOnboardingConcernKey(storedConcern ?? legacyConcern ?? UserPreferences.DefaultOnboardingConcern);

        if (storedConcern is null && legacyConcern is not null)
        {
            await ConcernRepository.SaveAsync(concern, cancellationToken).ConfigureAwait(false);
        }

        UserPreferences.SetOnboardingConcernFromEncryptedStore(concern);
        UserPreferences.RemoveLegacyOnboardingConcern();
    }

    public async Task CompleteOnboardingAsync(
        string concern,
        bool? practiceRemindersEnabled = null,
        int? practiceReminderHour = null,
        CancellationToken cancellationToken = default)
    {
        string normalizedConcern = UserPreferences.NormalizeOnboardingConcernKey(concern);
        await ConcernRepository.SaveAsync(normalizedConcern, cancellationToken).ConfigureAwait(false);
        UserPreferences.CompleteOnboarding(normalizedConcern, practiceRemindersEnabled, practiceReminderHour);
        UserPreferences.RemoveLegacyOnboardingConcern();
    }

    public void ResetOnboardingCompletion() => UserPreferences.ResetOnboardingCompletion();

    public void SetPendingTechnique(TechniqueId techniqueId) => UserPreferences.SetPendingTechnique(techniqueId);
    public void RestorePendingTechnique(TechniqueId techniqueId) => UserPreferences.RestorePendingTechnique(techniqueId);

    public TechniqueId? ConsumePendingTechnique() => UserPreferences.ConsumePendingTechnique();


    public void SetPendingOpenJournal() => UserPreferences.SetPendingOpenJournal();

    public bool ConsumePendingOpenJournal() => UserPreferences.ConsumePendingOpenJournal();

    public IReadOnlyList<ContentReminder> PendingContentReminders
    {
        get
        {
            string value = Microsoft.Maui.Storage.Preferences.Default.Get(PendingContentRemindersKey, string.Empty);
            List<ContentReminder> reminders = [];
            foreach (string item in value.Split(','))
            {
                if (Enum.TryParse(item, out ContentReminder reminder) && Enum.IsDefined(reminder) && !reminders.Contains(reminder))
                {
                    reminders.Add(reminder);
                }
            }

            return reminders;
        }
        set
        {
            if (value.Count == 0)
            {
                Microsoft.Maui.Storage.Preferences.Default.Remove(PendingContentRemindersKey);
                return;
            }

            Microsoft.Maui.Storage.Preferences.Default.Set(PendingContentRemindersKey, string.Join(",", value));
        }
    }

    public string PersistedLanguage => UserPreferences.GetPersistedLanguage();

}
