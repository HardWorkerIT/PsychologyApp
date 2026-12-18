using Microsoft.Extensions.Logging;
using PsychologyApp.Application.Models;
using PsychologyApp.Application.Quot;
using PsychologyApp.Presentation.Features.ManageQuotes;
using PsychologyApp.Presentation.Shared.Common;
using PsychologyApp.Presentation.Shared.Common.Infrastructure;
using PsychologyApp.Presentation.Entities.Quote;

namespace PsychologyApp.Presentation.Pages.ManageQuotes.QuoteFeed;

public partial class QuoteViewModel
{
    private async Task<bool> LoadFeedAsync(bool seedNewQuote, bool isInitialLoad, int generation)
    {
        _feedLoadCts?.Cancel();
        _feedLoadCts?.Dispose();
        CancellationTokenSource loadCts = OperationCancellation.CreateMiddleTimeoutSource(_settings);
        _feedLoadCts = loadCts;
        CancellationToken cancellationToken = loadCts.Token;

        try
        {
            if (isInitialLoad)
            {
                await Dispatcher.RunAsync(SetInit);
                await _databaseReadySignal.WaitAsync(cancellationToken);
            }

            await LoadDailyQuoteAsync(cancellationToken);
            if (generation != _feedLoadGeneration)
            {
                return false;
            }

            QuoteFeedLoadResult loadResult = await _feedCoordinator.LoadItemsAsync(
                _quotService,
                _quoteCommandsFactory,
                count: 20,
                resetKnown: true,
                seedNewQuote,
                DailyQuote?.Text,
                RefreshQuoteBindingAsync,
                SetFail,
                cancellationToken);

            if (generation != _feedLoadGeneration)
            {
                return false;
            }

            bool applied = false;
            await Dispatcher.RunAsync(() =>
            {
                if (generation != _feedLoadGeneration)
                {
                    return;
                }

                _feedState.SetFeedItems(loadResult.Items, IsSearching);
                ShowAllReadEmpty = loadResult.ShowAllCaughtUp;
                SetDone();
                NotifySearchRelatedProperties();
                applied = true;
            });

            return applied;
        }
        catch (OperationCanceledException)
        {
            if (generation == _feedLoadGeneration)
            {
                await Dispatcher.RunAsync(RestoreAfterCancelledLoad);
            }

            return false;
        }
        catch (Exception e)
        {
            if (generation == _feedLoadGeneration)
            {
                await Dispatcher.RunAsync(SetFail);
            }

            _logger.LogError(e, isInitialLoad ? "QuoteViewModel init failed." : "QuoteViewModel feed reload failed.");
            return false;
        }
        finally
        {
            if (ReferenceEquals(_feedLoadCts, loadCts))
            {
                _feedLoadCts = null;
            }

            loadCts.Dispose();
        }
    }

    private async Task LoadDailyQuoteAsync(CancellationToken cancellationToken)
    {
        QuotDTO? daily = await _quotService.GetDailyQuoteAsync(DateOnly.FromDateTime(DateTime.Now), cancellationToken);
        cancellationToken.ThrowIfCancellationRequested();
        if (daily is not { Text: not null and not "" } dailyDto)
        {
            await Dispatcher.RunAsync(() => DailyQuote = null);
            return;
        }

        QuoteItem item = _quoteCommandsFactory.CreateQuoteItem(
            dailyDto,
            RefreshDailyQuoteBindingAsync,
            SetFail,
            isDailyQuote: true);

        await Dispatcher.RunAsync(() => DailyQuote = item);
    }

    private Task RefreshQuoteBindingAsync(QuoteItem quoteItem) =>
        Dispatcher.RunAsync(() => _feedState.TryUpdateFeedItem(quoteItem, IsSearching));

    private Task RefreshDailyQuoteBindingAsync(QuoteItem quoteItem) =>
        Dispatcher.RunAsync(() =>
        {
            DailyQuote = quoteItem;
            OnPropertyChanged(nameof(DailyQuoteIsFavourite));
        });

    public async Task AddFreshQuotesAsync(CancellationToken cancellationToken = default)
    {
        if (IsSearching)
        {
            return;
        }

        using CancellationTokenSource? timeoutSource = cancellationToken.CanBeCanceled
            ? null
            : OperationCancellation.CreateSmallTimeoutSource(_settings);
        CancellationToken effectiveToken = timeoutSource?.Token ?? cancellationToken;

        try
        {
            IReadOnlyList<QuoteItem> items = await _feedCoordinator.AppendItemsAsync(
                _quotService,
                _quoteCommandsFactory,
                count: 5,
                seedSingleFirst: _feedCoordinator.FeedMode is QuoteFeedMode.All or QuoteFeedMode.ForYou,
                DailyQuote?.Text,
                RefreshQuoteBindingAsync,
                SetFail,
                effectiveToken);

            await Dispatcher.RunAsync(() =>
            {
                _feedState.AppendItems(items, IsSearching);
                if (items.Count > 0)
                {
                    OnPropertyChanged(nameof(IsQuoteAdEligible));
                    OnPropertyChanged(nameof(IsQuoteBannerEligible));
                }
            });

            bool allReadEmpty = await _feedCoordinator.ShouldShowAllReadEmptyAsync(
                _feedState.FeedItemCount,
                IsDone,
                _quotService,
                effectiveToken,
                DailyQuote?.Text);

            await Dispatcher.RunAsync(() => ShowAllReadEmpty = allReadEmpty);
        }
        catch (OperationCanceledException)
        {
        }
        catch (Exception e)
        {
            await Dispatcher.RunAsync(SetFail);
            _logger.LogError(e, "Failed to add fresh quotes.");
        }
    }
}
