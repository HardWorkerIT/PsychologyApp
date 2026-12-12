using System.Globalization;
using Microsoft.Maui.ApplicationModel;
using Microsoft.Maui.Controls.Shapes;
using PsychologyApp.Domain.Notifications;
using PsychologyApp.Domain.Practice;
using PsychologyApp.Presentation.Models.Practice.Techniques;

namespace PsychologyApp.Presentation.Shared.Common;

public static partial class UserPreferences
{
    public const string LanguageKey = "Language";
    public const string ThemeKey = "Theme";
    private const string LegacyAccentColorKey = "Color";
    public const string AdsDisabledKey = "AdsDisabled";
    private const string AdsRewardUntilUtcKey = "AdsRewardUntilUtcTicks";
    public const string PersonalizedAdsConsentKey = "PersonalizedAdsConsent";
    public const string FormKey = "Form";
    public const string SizeKey = "Size";
    public const string IsBoldKey = "IsBold";
    public const string QuestionnaireAutoAdvanceKey = "QuestionnaireAutoAdvance";
    public const string HasCompletedOnboardingKey = "HasCompletedOnboarding";
    public const string OnboardingConcernKey = "OnboardingConcern";
    public const string PendingTechniqueKey = "PendingTechnique";
    public const string PendingQuoteFeedKey = "PendingQuoteFeed";
    public const string PracticeRemindersEnabledKey = "PracticeRemindersEnabled";
    public const string PracticeReminderHourKey = "PracticeReminderHour";
    public const string QuoteRemindersEnabledKey = "QuoteRemindersEnabled";
    public const string QuoteReminderHourKey = "QuoteReminderHour";
    public const string MoodRemindersEnabledKey = "MoodRemindersEnabled";
    public const string MoodReminderHourKey = "MoodReminderHour";
    public const string ChatRemindersEnabledKey = "ChatRemindersEnabled";
    public const string ChatReminderHourKey = "ChatReminderHour";
    public const string PendingOpenJournalKey = "PendingOpenJournal";

    private static readonly WeakActionEvent ChangedHandlers = new();

    // Weak: view models, technique pages and quote cards subscribe here and never unsubscribe.
    public static event Action? Changed
    {
        add
        {
            if (value is not null)
            {
                ChangedHandlers.Add(value);
            }
        }
        remove
        {
            if (value is not null)
            {
                ChangedHandlers.Remove(value);
            }
        }
    }

    private static UserPreferencesState? _inMemoryState;

    internal static void UseInMemoryStorage(UserPreferencesState? seed = null) =>
        _inMemoryState = seed ?? new UserPreferencesState();

    internal static void ResetInMemoryStorage() => _inMemoryState = null;

    public static string GetPersistedLanguage() =>
        NormalizeLanguageKey(Current.Language);


    /// <summary>The current settings; change them with <c>with { … }</c> and pass the result to <see cref="Save"/>.</summary>
    public static UserPreferencesState Load() => Current;

    // Every localized string reads the language through Load (AppStrings.LanguageProvider), so a screen open asked
    // SharedPreferences for ~20 keys over JNI hundreds of times. All writes go through Save, which refreshes this cache.
    private static UserPreferencesState? _persistedCache;

    // A full reset clears Preferences outside Save; the next read must also discard the cached encrypted concern.
    internal static void InvalidateAfterErase() => _persistedCache = null;

    private static UserPreferencesState Current => _inMemoryState ?? (_persistedCache ??= ReadPersisted());

    private static UserPreferencesState ReadPersisted()
    {
        return new UserPreferencesState
        {
            Language = ResolveLanguagePreference(),
            Theme = ResolveThemePreference(),
            Form = NormalizeFormKey(Preferences.Get(FormKey, DefaultForm)),
            Size = NormalizeSizeKey(Preferences.Get(SizeKey, DefaultSize)),
            IsBold = Preferences.Get(IsBoldKey, false),
            AdsDisabled = Preferences.Get(AdsDisabledKey, false),
            AdsRewardUntilUtcTicks = Preferences.Get(AdsRewardUntilUtcKey, 0L),
            PersonalizedAdsConsent = Preferences.Get(PersonalizedAdsConsentKey, false),
            QuestionnaireAutoAdvance = Preferences.Get(QuestionnaireAutoAdvanceKey, true),
            HasCompletedOnboarding = Preferences.ContainsKey(HasCompletedOnboardingKey)
                ? Preferences.Get(HasCompletedOnboardingKey, false)
                : Preferences.ContainsKey(LanguageKey)
                  || Preferences.ContainsKey(ThemeKey)
                  || Preferences.ContainsKey(LegacyAccentColorKey),
            OnboardingConcern = Preferences.Get(OnboardingConcernKey, DefaultOnboardingConcern),
            PracticeRemindersEnabled = Preferences.Get(PracticeRemindersEnabledKey, true),
            PracticeReminderHour = NormalizePracticeReminderHour(Preferences.Get(PracticeReminderHourKey, DefaultPracticeReminderHour)),
            QuoteRemindersEnabled = Preferences.Get(QuoteRemindersEnabledKey, false),
            QuoteReminderHour = NormalizeQuoteReminderHour(Preferences.Get(QuoteReminderHourKey, DefaultQuoteReminderHour)),
            MoodRemindersEnabled = Preferences.Get(MoodRemindersEnabledKey, false),
            MoodReminderHour = NormalizeMoodReminderHour(Preferences.Get(MoodReminderHourKey, DefaultMoodReminderHour)),
            ChatRemindersEnabled = Preferences.Get(ChatRemindersEnabledKey, false),
            ChatReminderHour = NormalizeChatReminderHour(Preferences.Get(ChatReminderHourKey, DefaultChatReminderHour))
        };
    }

    public static void Save(UserPreferencesState state)
    {
        if (_inMemoryState is not null)
        {
            _inMemoryState = state with { PersonalizedAdsConsent = _inMemoryState.PersonalizedAdsConsent };
            return;
        }

        Preferences.Set(LanguageKey, NormalizeLanguageKey(state.Language));
        Preferences.Set(ThemeKey, NormalizeThemeKey(state.Theme));
        Preferences.Set(FormKey, NormalizeFormKey(state.Form));
        Preferences.Set(SizeKey, NormalizeSizeKey(state.Size));
        Preferences.Set(IsBoldKey, state.IsBold);
        Preferences.Set(AdsDisabledKey, state.AdsDisabled);
        // Consent is persisted immediately by SetPersonalizedAdsConsent and must not be overwritten by an older settings snapshot.
        Preferences.Set(QuestionnaireAutoAdvanceKey, state.QuestionnaireAutoAdvance);
        Preferences.Set(HasCompletedOnboardingKey, state.HasCompletedOnboarding);
        Preferences.Set(PracticeRemindersEnabledKey, state.PracticeRemindersEnabled);
        Preferences.Set(PracticeReminderHourKey, NormalizePracticeReminderHour(state.PracticeReminderHour));
        Preferences.Set(QuoteRemindersEnabledKey, state.QuoteRemindersEnabled);
        Preferences.Set(QuoteReminderHourKey, NormalizeQuoteReminderHour(state.QuoteReminderHour));
        Preferences.Set(MoodRemindersEnabledKey, state.MoodRemindersEnabled);
        Preferences.Set(MoodReminderHourKey, NormalizeMoodReminderHour(state.MoodReminderHour));
        Preferences.Set(ChatRemindersEnabledKey, state.ChatRemindersEnabled);
        Preferences.Set(ChatReminderHourKey, NormalizeChatReminderHour(state.ChatReminderHour));
        Preferences.Remove(LegacyAccentColorKey);
        // The selected topic is stored in encrypted AppMetadata; keep it in the cache while ordinary settings are refreshed.
        _persistedCache = ReadPersisted() with
        {
            OnboardingConcern = NormalizeOnboardingConcernKey(state.OnboardingConcern)
        };
    }

    public static void SetPersonalizedAdsConsent(bool consent)
    {
        UserPreferencesState updated = Current with { PersonalizedAdsConsent = consent };
        if (_inMemoryState is not null)
        {
            _inMemoryState = updated;
        }
        else
        {
            Preferences.Set(PersonalizedAdsConsentKey, consent);
            _persistedCache = updated;
        }

        RaiseChanged();
    }

    internal static void GrantAdsReward()
    {
        UserPreferencesState current = Current;
        // The reward window is real wall-clock time (an ad grant), so it is not routed through TimeProvider.
        long until = Math.Max(current.AdsRewardUntilUtcTicks,
            DateTime.UtcNow.AddMinutes(AdvertisingConfiguration.AdsRewardMinutes).Ticks);
        UserPreferencesState updated = current with { AdsRewardUntilUtcTicks = until };
        if (_inMemoryState is not null)
        {
            _inMemoryState = updated;
        }
        else
        {
            Preferences.Set(AdsRewardUntilUtcKey, until);
            _persistedCache = updated;
        }

        RaiseChanged();
    }

    internal static string? GetLegacyOnboardingConcern() =>
        Preferences.ContainsKey(OnboardingConcernKey)
            ? NormalizeOnboardingConcernKey(Preferences.Get(OnboardingConcernKey, DefaultOnboardingConcern))
            : null;

    internal static void SetOnboardingConcernFromEncryptedStore(string concern)
    {
        UserPreferencesState current = Current;
        UserPreferencesState updated = current with
        {
            OnboardingConcern = NormalizeOnboardingConcernKey(concern)
        };

        if (_inMemoryState is not null)
        {
            _inMemoryState = updated;
        }
        else
        {
            _persistedCache = updated;
        }

        RaiseChanged();
    }

    internal static void RemoveLegacyOnboardingConcern() => Preferences.Remove(OnboardingConcernKey);

    public static void SetPendingTechnique(TechniqueId techniqueId) =>
        Preferences.Set(PendingTechniqueKey, techniqueId.ToString());

    public static void RestorePendingTechnique(TechniqueId techniqueId)
    {
        if (!Preferences.ContainsKey(PendingTechniqueKey))
        {
            SetPendingTechnique(techniqueId);
        }
    }

    public static TechniqueId? ConsumePendingTechnique()
    {
        if (!Preferences.ContainsKey(PendingTechniqueKey))
        {
            return null;
        }

        string value = Preferences.Get(PendingTechniqueKey, string.Empty);
        Preferences.Remove(PendingTechniqueKey);
        return Enum.TryParse(value, out TechniqueId id) ? id : null;
    }

    public static void SetPendingQuoteFeed(string feedKey) =>
        Preferences.Set(PendingQuoteFeedKey, feedKey);

    public static string? ConsumePendingQuoteFeed()
    {
        if (!Preferences.ContainsKey(PendingQuoteFeedKey))
        {
            return null;
        }

        string value = Preferences.Get(PendingQuoteFeedKey, string.Empty);
        Preferences.Remove(PendingQuoteFeedKey);
        return string.IsNullOrWhiteSpace(value) ? null : value;
    }

    public static void CompleteOnboarding(
        string concern,
        bool? practiceRemindersEnabled = null,
        int? practiceReminderHour = null)
    {
        UserPreferencesState current = Load();
        Save(current with
        {
            HasCompletedOnboarding = true,
            OnboardingConcern = NormalizeOnboardingConcernKey(concern),
            PracticeRemindersEnabled = practiceRemindersEnabled ?? current.PracticeRemindersEnabled,
            PracticeReminderHour = practiceReminderHour is int hour
                ? NormalizePracticeReminderHour(hour)
                : current.PracticeReminderHour
        });
        RaiseChanged();
    }

    public static void ApplyAll()
    {
        // A language that follows the system one can change while the process lives on.
        string concern = Current.OnboardingConcern;
        _persistedCache = null;
        AppStrings.LanguageOverride = null;
        AppStrings.LanguageProvider = () => Current.Language;
        UserPreferencesState state = Load() with { OnboardingConcern = concern };
        _persistedCache = state;
        RemoveLegacyAccentColorPreference(state);
        ApplyLanguage(state.Language);
        ApplyTheme(state.Theme);
        ApplyTypography(state.Size, state.IsBold);
        ApplyForm(state.Form);
        RaiseChanged();
    }

    public static void ApplyPreview(UserPreferencesState state)
    {
        AppStrings.LanguageOverride = NormalizeLanguageKey(state.Language);
        ApplyLanguage(state.Language);
        ApplyTheme(state.Theme);
        ApplyTypography(state.Size, state.IsBold);
        ApplyForm(state.Form);
        RaiseChanged();
    }

    private static void RaiseChanged()
    {
        if (MainThread.IsMainThread)
        {
            ChangedHandlers.Raise();
            return;
        }

        MainThread.BeginInvokeOnMainThread(ChangedHandlers.Raise);
    }

    private static void RemoveLegacyAccentColorPreference(UserPreferencesState state)
    {
        if (_inMemoryState is not null || !Preferences.ContainsKey(LegacyAccentColorKey))
        {
            return;
        }

        // Older installs used the color key to infer that onboarding had been completed.
        if (!Preferences.ContainsKey(HasCompletedOnboardingKey) && state.HasCompletedOnboarding)
        {
            Preferences.Set(HasCompletedOnboardingKey, true);
        }

        Preferences.Remove(LegacyAccentColorKey);
    }

    public static void ResetOnboardingCompletion()
    {
        Save(Load() with { HasCompletedOnboarding = false });
    }

    public static void ApplyTheme()
    {
        ApplyTheme(Current.Theme);
    }

    public static void ApplyTheme(string theme)
    {
        if (Microsoft.Maui.Controls.Application.Current is null)
        {
            return;
        }

        Microsoft.Maui.Controls.Application.Current.UserAppTheme =
            IsDarkTheme(theme) ? AppTheme.Dark : AppTheme.Light;
    }

    public static void ApplyLanguage()
    {
        ApplyLanguage(Current.Language);
    }

    public static void ApplyLanguage(string language)
    {
        CultureInfo culture = CultureInfo.GetCultureInfo(AppLanguages.CultureName(NormalizeLanguageKey(language)));
        CultureInfo.CurrentCulture = culture;
        CultureInfo.CurrentUICulture = culture;
        CultureInfo.DefaultThreadCurrentCulture = culture;
        CultureInfo.DefaultThreadCurrentUICulture = culture;
#if ANDROID
        AndroidLocale.Apply(culture.Name);
#endif
    }

    public static void ApplyTypography(string size, bool isBold)
    {
        if (Microsoft.Maui.Controls.Application.Current?.Resources is not ResourceDictionary resources)
        {
            return;
        }

        (double pageTitle, double section, double body, double caption) = PsychologyApp.Presentation.Common.TypographyScale.For(NormalizeSizeKey(size));
        resources["PageTitleFontSize"] = pageTitle;
        resources["SectionTitleFontSize"] = section;
        resources["BodyFontSize"] = body;
        resources["CaptionFontSize"] = caption;
        resources["NavTitleFontSize"] = section;
        resources["QuoteDisplayFontSize"] = body + 4;
        resources["QuoteHeroFontSize"] = body + 6;
        resources["BodyFontFamily"] = isBold ? "InterSemiBold" : "InterRegular";
    }

    public static void ApplyForm(string form)
    {
        if (Microsoft.Maui.Controls.Application.Current?.Resources is not ResourceDictionary resources)
        {
            return;
        }

        double radius = IsRoundedForm(form) ? 12 : 4;
        SetCornerRadiusResources(resources, radius);
    }

    public static void SetPendingOpenJournal() =>
        Preferences.Set(PendingOpenJournalKey, true);

    public static bool ConsumePendingOpenJournal()
    {
        if (!Preferences.ContainsKey(PendingOpenJournalKey))
        {
            return false;
        }

        Preferences.Remove(PendingOpenJournalKey);
        return true;
    }

    private static string ResolveLanguagePreference()
    {
        if (Preferences.ContainsKey(LanguageKey))
        {
            return NormalizeLanguageKey(Preferences.Get(LanguageKey, DefaultLanguage));
        }

        // The first start follows the phone's language when the app has it, Russian otherwise.
        return AppLanguages.FromSystem(CultureInfo.CurrentUICulture.TwoLetterISOLanguageName) ?? DefaultLanguage;
    }

    private static string ResolveThemePreference()
    {
        if (Preferences.ContainsKey(ThemeKey))
        {
            return NormalizeThemeKey(Preferences.Get(ThemeKey, DefaultTheme));
        }

        AppTheme requestedTheme = Microsoft.Maui.Controls.Application.Current?.RequestedTheme ?? AppTheme.Light;
        return requestedTheme == AppTheme.Dark ? "dark" : "light";
    }

    private static bool IsRoundedForm(string form) =>
        NormalizeFormKey(form) == "rounded";

    /// <summary>The main colour of an accent, as its buttons get it.</summary>
    private static void SetCornerRadiusResources(ResourceDictionary resources, double radius)
    {
        double buttonRadius = radius <= 4 ? 4 : 8;
        double entryRadius = radius;
        resources["UiButtonCornerRadius"] = buttonRadius;
        resources["UiCornerRadiusCompactShape"] = new RoundRectangle { CornerRadius = buttonRadius };
        resources["UiCornerRadiusEntryShape"] = new RoundRectangle { CornerRadius = entryRadius };
    }
}
