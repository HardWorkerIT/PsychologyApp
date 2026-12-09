using System.Text.Json;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using PsychologyApp.Application.Abstractions.Persistence;
using PsychologyApp.Application.Abstractions.Startup;
using PsychologyApp.Application.Configuration;
using PsychologyApp.Application.Conversation.Companion;
using PsychologyApp.Application.Practice;
using PsychologyApp.Application.Quot;
using PsychologyApp.Application.Statistic;

namespace PsychologyApp.Application.Startup;

public sealed class AppStartupService(
    IDatabaseInitializer databaseInitializer,
    IQuotService quotService,
    IQuoteCatalogVersionStore quoteCatalogVersionStore,
    ITechniqueCatalogService techniqueCatalogService,
    IOptions<AppSettings> settings,
    ILogger<AppStartupService> logger,
    IStatisticService? statistics = null) : IAppStartupService
{
    private readonly object _warmupLock = new();
    private Task? _warmupTask;
    private bool _warmupPaused;
    private readonly SemaphoreSlim _quoteRefreshGate = new(1, 1);

    public async Task InitializeAsync(CancellationToken cancellationToken = default)
    {
        await databaseInitializer.InitializeAsync(cancellationToken).ConfigureAwait(false);
    }

    public Task WarmupAsync(Func<string>? getLanguage = null)
    {
        lock (_warmupLock)
        {
            return _warmupPaused ? Task.CompletedTask : _warmupTask ??= Task.Run(() => InitializeOptionalWorkAsync(getLanguage ?? (() => "ru")));
        }
    }

    public Task PauseWarmupAsync()
    {
        lock (_warmupLock)
        {
            _warmupPaused = true;
            return _warmupTask ?? Task.CompletedTask;
        }
    }

    public void ResumeWarmup()
    {
        lock (_warmupLock)
        {
            _warmupTask = null;
            _warmupPaused = false;
        }
    }

    private async Task InitializeOptionalWorkAsync(Func<string> getLanguage)
    {
        using var timeoutSource = new CancellationTokenSource();
        timeoutSource.CancelAfter(settings.Value.MiddleTimeoutMs);

        try
        {
            await Task.WhenAll(
                SynchronizeQuoteFeedAsync(getLanguage, preload: true, timeoutSource.Token),
                PrewarmTechniqueCatalogAsync(timeoutSource.Token),
                PrewarmEmotionGuesserAsync(),
                PruneStatisticsAsync(timeoutSource.Token)).ConfigureAwait(false);
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "Optional startup warmup failed; app can continue.");
        }
    }

    private static Task PrewarmEmotionGuesserAsync() => Task.Run(() => _ = EmotionGuesser.Bundled);

    /// <summary>Page-visit history is written on every screen view and read by nothing but a distinct-page count: keep 90 days of it.</summary>
    private async Task PruneStatisticsAsync(CancellationToken cancellationToken)
    {
        if (statistics is null)
        {
            return;
        }

        try
        {
            await statistics.PruneAsync(StatisticsRetention, cancellationToken).ConfigureAwait(false);
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "Pruning page statistics failed; app can continue.");
        }
    }

    private static readonly TimeSpan StatisticsRetention = TimeSpan.FromDays(90);

    public Task RefreshQuoteFeedAsync(Func<string> getLanguage, CancellationToken cancellationToken = default) =>
        SynchronizeQuoteFeedAsync(getLanguage, preload: false, cancellationToken);

    private async Task SynchronizeQuoteFeedAsync(Func<string> getLanguage, bool preload, CancellationToken cancellationToken)
    {
        await _quoteRefreshGate.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            QuoteCatalogStamp current = new(QuoteCatalogPolicy.CurrentVersion, getLanguage());
            QuoteCatalogStamp persisted = await quoteCatalogVersionStore.GetAsync(cancellationToken).ConfigureAwait(false);
            if (persisted != current)
            {
                // Invalidate the previous stamp before replacing the feed. A failed or superseded refresh must be retried.
                await quoteCatalogVersionStore.SetAsync(default, cancellationToken).ConfigureAwait(false);
                await quotService.ReseedFeedAsync(QuoteCatalogPolicy.DefaultFeedSeedCount, cancellationToken).ConfigureAwait(false);
                if (string.Equals(current.Language, getLanguage(), StringComparison.Ordinal))
                {
                    await quoteCatalogVersionStore.SetAsync(current, cancellationToken).ConfigureAwait(false);
                }
            }
            else if (preload)
            {
                await quotService.LoadSingleAsync(cancellationToken).ConfigureAwait(false);
            }
        }
        finally
        {
            _quoteRefreshGate.Release();
        }
    }

    private async Task PrewarmTechniqueCatalogAsync(CancellationToken cancellationToken)
    {
        try
        {
            await techniqueCatalogService.GetAllAsync(cancellationToken).ConfigureAwait(false);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Preload technique catalog failed; app can continue.");
        }
    }
}
