# Architecture

Psychology App uses a **modular monolith**: Clean Architecture layers at the solution level, Feature-Sliced Design (FSD) inside Presentation.

## Solution layers

| Project | Role |
|---------|------|
| `PsychologyApp.Domain` | Entities, value objects, domain rules |
| `PsychologyApp.Application` | Use cases, DTOs, ports (`Abstractions/`) |
| `PsychologyApp.Infrastructure` | SQLite, Dapper, repository implementations |
| `PsychologyApp.Bootstrap` | Composition root: `AddPsychologyAppCore()` |
| `PsychologyApp.Presentation.Core` | Shared strings, chart layout math (`Charts/`), small models without MAUI |
| `PsychologyApp.Presentation` | MAUI UI (FSD slices) |
| `PsychologyApp.VkAds.Android` | Narrow Java binding for the VK Ads Android SDK; no app data or business rules |

Dependency flow:

```
Presentation → Application → Domain
Presentation → Bootstrap → Application + Infrastructure
Infrastructure → Application → Domain
```

ViewModels and Features must not reference `PsychologyApp.Infrastructure`.

### Presentation.Core folders

`Presentation.Core` is the MAUI-free half of the presentation layer (net11.0, no MAUI types). A shared primitive that does not touch MAUI belongs here, not in `Presentation/Shared/Common`, so the app and the tests use one compiled type instead of linked copies.

| Folder | Contents |
|--------|----------|
| `Common/` | `AppStrings`, navigation helpers, cross-cutting presentation utilities |
| `Shared/Common/Infrastructure/` | MAUI-free shared primitives: `AsyncCommand`/`AsyncCommand<T>`, `AsyncCommandExtensions` (`FireAndForget`), `SafeAsync`, `BestEffort`, `DebouncedCommand`, `OperationCancellation`, `AtomicFileWriter`, `RangeObservableCollection`, `IDatabaseReadySignal`, `DebugLogPrivacyFormatter`, `DebugFileLoggerProvider`, `AppLogFiles`, `SharedExportFile`, `MusicAudioCache`, and the ports `IAppFileSystem`, `IAppDispatcher`, `IShareSheet`, `IAppBrowser` (implemented in `Presentation/Shared/Platform` by `MauiAppFileSystem`, `MauiAppDispatcher`, `MauiShareSheet`, `MauiAppBrowser`) |
| `Charts/` | MAUI-free chart layout math (`TrendLineChartLayout`, `TrendChartPoint`) — rendering lives in `Presentation/Shared/UI/Drawing/` |
| `Navigation/` | Shared navigation coordination |
| `Models/` | Small presentation models without UI framework |

Presentation copy for charts (sparse subtitles via `AppStrings.ResolveChartSubtitle`) lives in `Presentation.Core/Common/AppStrings.cs`; layout math stays in `Presentation.Core/Charts/`.

`Presentation.Core` grants `InternalsVisibleTo` to `PsychologyApp.Presentation` (the app sets the process-wide error hooks and signals database readiness) and to the test project. Move more code here only after its MAUI dependency is abstracted away: helpers that still use `FileSystem`, `MainThread`, `Share`, or `Application` stay in `Presentation/Shared/Common` until then. The former static `UiThread` facade is gone: view models marshal to the UI thread through the injected `IAppDispatcher` port (`BaseViewModel.Dispatcher` defaults to the MAUI backend), and the platform ports are bound in `AddSharedPresentation`.

## Presentation (FSD)

Text sharing from quote commands and the journal timeline uses `IShareSheet`, the same port used for file exports. The MAUI adapter creates the native share requests.

The crisis hub, safety plan, app lock and shell pass phone numbers to `IPhoneCall` through DI. `MauiPhoneCall` opens the dialer with the number filled in, falls back to a `tel:` request and reports failure to callers that offer manual dialing.

The feedback form and diagnostics export use `IEmailComposer` to open a draft in the user's mail app. The MAUI adapter maps unsupported composition to `EmailComposerUnavailableException`. Diagnostics keep the existing temporary file hand-off and cleanup.

Backup import reads through `IBackupFilePicker`. Android keeps the document URI grant and reads directly from the document provider. Other platforms use the MAUI file picker. Both paths use the bounded `BackupFileReader`.

The app lock uses `IAppLockPreferences` for its separately stored switch. The MAUI adapter keeps the `AppLockEnabled` key, and the coordinator distinguishes an unset preference from an explicit off state when checking an existing PIN.

View models receive `IUiHaptics` through DI. XAML controls use `UiHaptics`, which calls the same stateless `MauiUiHaptics` adapter. The adapter owns the MAUI haptic API.

Article and course pages each own a `ReadAloud` session in Presentation.Core. The `IReadAloudSpeech` port hands curated text to the local MAUI engine. Stopping cancels the wait for the voice list and prevents further blocks from being spoken. The adapter observes late failures from the native voice lookup.

```
PsychologyApp.Presentation/
├── App/              Routes, DI composition, Shell, MauiProgram
├── Features/         Business logic: loaders, coordinators, factories
├── Pages/            Screens: Page + ViewModel (+ XAML), grouped by feature slice
├── Widgets/          Composite reusable UI
├── Entities/         Presentation models and item factories
└── Shared/           UI kit, navigation ports, cross-cutting infra only
```

The Shell has four bottom tabs (Practices, AI chat, Tests, Journal), created lazily, and a burger menu (`AppShell.BuildMenu`).
A menu entry closes whatever is open over the current tab and pushes its page there through `INavigationService`, keeping the tab
bar; a page reached from the menu never links back to a tab root with a page of its own, so the navigation has no cycles. Because a
menu tap closes what is open, the menu exists only on tab roots and menu pages: every step page (a practice, a test, a chat, a form)
goes through `MauiNavigationService.PrepareSecondaryPage`, which hides the tab bar and disables the flyout.

Practice completion saves through the session service, then replaces the originating practice page if it is still active. Leaving the page while the save is in progress keeps the saved result. The completion screen offers another practice only after the saved outcome can be read and the local crisis check has cleared. Opening that practice replaces the completion screen in the same navigation operation.

A list card that is built often while scrolling may be drawn natively on Android: a plain MAUI `View` carries the data and a command
(`Widgets/TechniqueListCard/TechniqueCardNativeView`), a handler in `Platforms/Android` builds a small Android view tree from the app
resources (colours, fonts, text size) and takes the click itself; other platforms keep the XAML card through `OnPlatform` in the
template. Only where a Release measurement shows the XAML card costs frames: the practice card was about 17 native views with a MAUI
handler each.

The VK Ads Android binding exposes format hosts. MAUI handlers own the native view lifecycle. In the articles, courses, and quotes catalogs, `VkCatalogAdRows` owns the banner and native rows independently, attaches only bound rows while the page is visible, and disconnects them when rebound or when the page closes. Catalogs and handlers apply the placement and preference gates before requesting ads.

Small documents that are read and written whole (the fear ladder, the reading state, the body log) are JSON in `AppMetadata` through
`AppMetadataDocumentRepository<T>`; a document that cannot be read is copied to `<key>.unreadable` before a save replaces it.

Backup export reads its limits and all included data on one SQLite connection in a single read transaction. An unreadable saved document aborts the export. The application serializes the snapshot after the connection closes. Restoring a fear ladder preserves completed and interrupted reports for removed steps so progress survives the transfer.

Saving a thought record to the journal assigns its restore key. Schema version 23 derives keys from the legacy snapshot so identical copies on different devices keep the same identity. Identical rows on one device receive separate keys. Restore matches a key within the same stable practice session. Older backups can still match by session fields. Conflicts inside the backup are refused before restore, and a conflict with local data rolls back the transaction. The import summary counts visible updates to existing thought records independently from inserted rows and skipped duplicates.
Chat history, previews and pagination use the UTC message timestamp, the original timestamp for corrected messages, and the local message ID as the final tie breaker. The page cursor identifies a message in that order.
When the device clock goes back, a new turn uses at least the previous message timestamp. Chat activity uses the timestamp of the last stored message. Future timestamps from imported messages are capped when stored, and their original timestamp is retained for backup deduplication. Dialogue state and manually edited titles have independent revisions, both carried in the existing backup state.
Backup restore shares its write locks with chat, body log, reading, fear-ladder, safety-plan, and therapy-program mutations, including their read and write steps. Mood entries with a backup key are matched by that key. Only incoming entries without a key may fall back to their original timestamp. The chat opens from a single read transaction for its state and first page. Its state stores a fingerprint of the last prompt with quick replies, so a restored conversation only shows buttons that match its state and visible last reply.

### Page folder layout

All screens live under `Pages/{Slice}/` — one of the canonical slices listed below (~10). Legacy flat folders (e.g. `Pages/Question/`, `Pages/ReviewForm/`) have been removed; do not add new top-level folders under `Pages/`. Session sub-ViewModels live under `Pages/{Slice}/{Screen}/SubViewModels/`.

### GlobalUsings policy

`GlobalUsings.cs` must not import feature slice namespaces or `PsychologyApp.Presentation.App`. Cross-slice dependencies must use explicit `using` lines and, where applicable, import only `Features/{Slice}/Index` for documented cross-slice types.

### Feature slices

| Slice | Pages | Application | Domain |
|-------|-------|-------------|--------|
| **RunTests** | TestsList, TestHistory, FindProblem, Question, StandardTest, AlternativeTest, LuscherTest, TestResult | `Tests/*`, `Models/Tests/` | `Tests/` (`TestScoreBandClassifier`), `Colour/` (`LuscherInterpretationBands`) |
| **RunTechniqueSession** | Techniques, TechniqueSession, TechniqueCreated, TechniqueDesigner, TechniqueTheory, PracticeCompletion | `Practice/`, `Technique/`, `Recommendations/` | `Practice/`, `Technique/` |
| **ManageProfile** | ProfileUser, ProfileOptions, ProfileSettings, ProfileInfo, ProfileDataBackup (with the app lock switch and «Delete all my data»), AppLock (the lock screen) | `UserProgress/`, `Statistic/` | `UserProgress/`, `Statistic/` |
| **ManageJournal** | Journal, JournalOverview, JournalTimeline | `UserProgress/` (mood ports), journal UI loaders in Features | `UserProgress/` (`MoodStreakCalculator`, `MoodCheckInSlotPolicy`) |
| **ClinicalCare** | CrisisHub, RiskCheck, SafetyPlan, Exposure (fear ladder, docs/exposure-engine.md), BodyCheck (docs/body-check.md) | `ClinicalCare/`, `Exposure/`, `Body/` | `ClinicalCare/` (`RiskClassifier`, `RiskLevel`), `Exposure/` (`ExposureLadder`, `ExposureScreening`) |
| **ManageQuotes** | QuoteFeed | `Quot/` | `Quot/` |
| **ReadArticles** | The Library pages opened from the burger menu (For you, Courses, Articles; Prayers and Quotes come from their own slices), ArticleReader, Course, CourseDay (docs/articles-and-courses.md); the trauma module enters here (docs/trauma-module.md) | `Articles/` (content RU/EN) | — |
| **Onboarding** | Onboarding | `Recommendations/` | `Practice/OnboardingConcernKeys` |
| **PlayMusic** | MusicPlayer | — | — |
| **SendReviewForm** | ReviewForm | — | — |

Each slice under `Features/{Slice}/` exposes `Index/{Slice}PublicApi.cs` as the slice entry marker.

### Dependency rules (enforced by tests)

1. **Features** must not import other feature slices (`Features.*` cross-imports forbidden).
2. **Shared** must not import `Pages`, `Widgets`, `Features`, `Entities`, or `App` (except `Shared.Lib` navigation ports). This includes CLR namespace declarations in XAML.
3. **Pages** must live under `Pages/{Slice}/` and must not import other feature slices.
4. ViewModels use `INavigationService`; no direct `PopAsync` in page code-behind.

The FSD source checks use the .NET SDK's Roslyn parser to inspect qualified Presentation references across platform branches. They include aliases, global imports, and references relative to the Presentation namespace, such as `Features.Chat`. They check syntax. Project reference checks cover the solution-layer boundaries separately.

### Allowed cross-slice imports

Some screens intentionally compose multiple slices:

| Source slice | May import |
|--------------|------------|
| ManageProfile | ManageJournal (journal factors read by «Что мне помогает»), ManageQuotes.Index (profile quotes), RunTechniqueSession.Index (featured techniques) |
| RunTests | RunTechniqueSession.Index (test result technique recommendations) |
| Chat | RunTechniqueSession (`TechniqueFlavor`, `FlavorTile`: chat tiles take the colour groups of the practices, as test cards do) |

All other cross-feature imports are forbidden and enforced by architecture tests.

### What belongs in Shared

- `Shared/UI/Components/` — generic UI building blocks
- `Shared/Common/` — MAUI-bound helpers (exception handler, preferences, platform interop); MAUI-free primitives (`AsyncCommand`, `SafeAsync`, `BestEffort`, `OperationCancellation`, …) live in `Presentation.Core/Shared/Common/Infrastructure/`
- `Shared/Common/Localization/` — `LanguageContentReloader` (cross-feature language switch)
- `Shared/Services/` — toasts, dialogs, notifications
- `Shared/Platform/` — MAUI content providers (Quot, Test catalog)
- `Shared/Navigation/` — navigation coordinator, page activator
- `Shared/Lib/` — shared ports usable from Shared layer (e.g. `IShellTabNavigator`, `INavigateToTheory`, `ITodayRecommendationReasonFormatter`)

Feature-specific logic (loaders, mappers, presenters) belongs in `Features/{Slice}/`, not Shared. Shared must not import `Features.*`; inject slice implementations of `Shared.Lib` ports instead.

## Backend feature folders

Application and Domain group code by feature area:

```
Application/
├── Abstractions/     Persistence (incl. IMood/ITestResult/IPractice progress ports), Integration, Analytics, Startup
├── Tests/
├── Practice/
├── Technique/
├── Quot/
├── Articles/
├── Statistic/
├── UserProgress/
├── ClinicalCare/
├── Recommendations/
└── Models/           Read models (Tests/, Practice/, Quot/)
```

Infrastructure keeps a single SQLite database and shared repository base classes.

## Adding a new feature

1. **Domain** — entities/rules in `PsychologyApp.Domain/{Area}/`
2. **Application** — service + port interfaces in `PsychologyApp.Application/{Area}/`
3. **Infrastructure** — repository if persisted
4. **Presentation**
   - `Features/{Slice}/Index/{Slice}PublicApi.cs`
   - `Features/{Slice}/DependencyInjection/{Slice}FeatureServiceCollectionExtensions.cs`
   - `Pages/{Slice}/` — Page + ViewModel
   - Register in `PresentationServiceCollectionExtensions.AddPsychologyAppPresentation()`
5. **Tests** — unit tests per layer; architecture tests must pass

## Composition root

Startup order in `MauiProgram.cs`:

1. `AddPsychologyAppCore()` — Infrastructure + Application
2. Platform content providers (Quot, Tests, Practice catalog)
3. `AddPsychologyAppPresentation()` — Shared + feature slices

## Presentation lifecycle

List/detail screens follow a shared async lifecycle:

1. **Lazy init** — constructors wire commands only; pages call `EnsureInitializedAsync()` from `OnAppearing` (not `InitAsync().FireAndForget()` in the ctor).
2. **Gate + timeout** — init is serialized with `SemaphoreSlim` and cancelled via `OperationCancellation` CTS from `appsettings.json` timeouts.
3. **Overlay cancel** — bind `ProgressBarView.CancelCommand="{Binding Cancel}"` (not ad-hoc `TapGestureRecognizer`). Cancel must abort the CTS / bump a load generation, not only dismiss the overlay.
4. **Lightweight reappear** — tabs that are already initialized refresh only dashboard/header state on reappear (e.g. Practice streak/mood/today), not a full catalog reload.
5. **Collections** — prefer in-place `ReplaceRange` / mutate existing groups over assigning new `ObservableCollection` instances on every refresh.
6. **Search** — debounce with CTS; expose an in-flight filtering flag for inline progress; surface failures with toast/`AppStrings`, not silent empty lists.
7. **CollectionView sizing** — use `ItemSizingStrategy="MeasureFirstItem"` only for uniform rows (e.g. truncated technique cards). Variable-height lists (Quotes, Tests with optional meta/result rows) must keep the default / `MeasureAllItems`.
8. **CollectionView.Footer** — when idle, collapse height (`HeightRequest=0`), do not rely on child `IsVisible=false` alone; MAUI often reserves footer space.
9. **List reveals** — `ListItemRevealBehavior` may run inside `CollectionView` for the first `LiteRevealMaxIndex` items only; deeper rows skip animation to protect scroll performance.
10. **Catalog ad rows** — a grouped `CollectionView` adds `LinearItemsLayout.ItemSpacing` to every adapter slot, including an empty ad group footer and an empty continuation header. A collapsed ad slot still keeps that spacing and reads as a phantom gap between items. Keep spacing in item and header margins (`ItemSpacing=0`), reset `MinimumHeightRequest` when collapsing an empty header, and reuse `Shared/Platform/CatalogAdsController` so the catalog pages carry no ad `#if`.

`AppShell` dispatches practice, mood, quote and chat reminders after onboarding, the app lock and clinical startup. Unlocking and modal dismissal retry pending reminders from any tab. `PendingReminderDispatcher` owns consumption and restoration of pending requests. The navigation gate covers both the final safety check and the switch to Practices. A practice request received during a push waits for that push and then consumes the latest pending request.

Before replacing the database, `AppShell` pauses and drains the personal practice caches (recent problem and answer chips). Both caches clear their in-memory content and resume loading against the current database when the erase lifecycle ends.

The quote route passes the initial feed to the page it creates. Opening Favorites from the profile requires no shared pending preference.

## UI components

See [PsychologyApp.Presentation/Shared/UI/README.md](PsychologyApp.Presentation/Shared/UI/README.md).

### EmptyStateView contract

- Action pill (`EmptyStateActionPillStyle`) is visible only when both `ActionText` and `ActionCommand` are set (`HasAction`).
- Icon halo is visible only when `IconName` resolves via `MaterialIconNames.TryResolve` (`HasIcon`); invalid strings must not reserve a tinted square.
- Reveal animation lives on the control (`EmptyStateRevealBehavior`); pages must not attach a second copy.
- Canonical empty-state icon strings live in `Shared/UI/Components/MaterialIconNames.cs`.
