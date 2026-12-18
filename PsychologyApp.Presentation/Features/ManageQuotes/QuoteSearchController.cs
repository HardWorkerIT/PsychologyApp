using Microsoft.Extensions.Logging;
using PsychologyApp.Application.Quot;
using PsychologyApp.Presentation.Entities.Quote;
using PsychologyApp.Presentation.Features.ManageQuotes.Index;
using PsychologyApp.Presentation.Shared.Common.Infrastructure;

namespace PsychologyApp.Presentation.Features.ManageQuotes;

public sealed class QuoteSearchController
{
    private readonly IQuoteSearchService _quoteSearchService;
    private readonly QuoteItemCommandsFactory _quoteCommandsFactory;
    private readonly QuoteFeedState _feedState;
    private readonly ILogger _logger;
    private readonly IAppDispatcher _dispatcher;
    private readonly Action _onStateChanged;
    private readonly Action _onSearchCleared;
    private readonly Action _onFail;
    private readonly Action? _onSearchFailed;
    private CancellationTokenSource? _searchDebounceCts;
    private string _query = string.Empty;
    private bool _isSearchInFlight;

    public QuoteSearchController(
        IQuoteSearchService quoteSearchService,
        QuoteItemCommandsFactory quoteCommandsFactory,
        QuoteFeedState feedState,
        ILogger logger,
        Action onStateChanged,
        Action onSearchCleared,
        Action onFail,
        Action? onSearchFailed = null,
        IAppDispatcher? dispatcher = null)
    {
        _quoteSearchService = quoteSearchService;
        _quoteCommandsFactory = quoteCommandsFactory;
        _feedState = feedState;
        _logger = logger;
        _dispatcher = dispatcher ?? new PsychologyApp.Presentation.Shared.Platform.MauiAppDispatcher();
        _onStateChanged = onStateChanged;
        _onSearchCleared = onSearchCleared;
        _onFail = onFail;
        _onSearchFailed = onSearchFailed;
    }

    public string Query
    {
        get => _query;
        set
        {
            if (_query == value)
            {
                return;
            }

            _query = value;
            _onStateChanged();
            SearchAsync().FireAndForget();
        }
    }

    public bool IsSearching => !string.IsNullOrWhiteSpace(_query);

    public bool IsSearchInFlight => _isSearchInFlight;

    public void ClearSilently()
    {
        CancelSearch();

        if (string.IsNullOrEmpty(_query))
        {
            return;
        }

        _query = string.Empty;
        SetSearchInFlight(false);
        _onStateChanged();
    }

    public void CancelPendingSearch() => Query = string.Empty;

    private void CancelSearch()
    {
        _searchDebounceCts?.Cancel();
        _searchDebounceCts?.Dispose();
        _searchDebounceCts = null;
        SetSearchInFlight(false);
    }

    private void SetSearchInFlight(bool value)
    {
        if (_isSearchInFlight == value)
        {
            return;
        }

        _isSearchInFlight = value;
        _onStateChanged();
    }

    private async Task SearchAsync()
    {
        if (!IsSearching)
        {
            CancelSearch();
            await _dispatcher.RunAsync(() =>
            {
                if (IsSearching)
                {
                    return;
                }

                _feedState.RestoreFeedDisplay();
                _onSearchCleared();
                _onStateChanged();
            });
            return;
        }

        CancelSearch();
        _searchDebounceCts = new CancellationTokenSource();
        CancellationToken token = _searchDebounceCts.Token;
        SetSearchInFlight(true);

        try
        {
            await Task.Delay(300, token);
            // A query that matches little scans the whole 200 KB catalog; that ran on the UI thread after the debounce.
            string query = _query;
            IReadOnlyList<Application.Abstractions.Integration.QuotSeed> seeds =
                await Task.Run(() => _quoteSearchService.SearchCatalogAsync(query, cancellationToken: token), token);

            List<QuoteItem> results = seeds
                .Select(seed => _quoteCommandsFactory.CreateSearchResultItem(
                    seed.Author,
                    seed.Text,
                    seed.Theme,
                    RefreshSearchResultBindingAsync,
                    _onFail))
                .ToList();

            await _dispatcher.RunAsync(() =>
            {
                if (token.IsCancellationRequested || !string.Equals(query, _query, StringComparison.Ordinal))
                {
                    return;
                }

                _feedState.SetDisplayItems(results);
                _onStateChanged();
            });
        }
        catch (OperationCanceledException) when (token.IsCancellationRequested)
        {
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Quote search failed.");
            await _dispatcher.RunAsync(() =>
            {
                if (!token.IsCancellationRequested)
                {
                    Query = string.Empty;
                    _onSearchFailed?.Invoke();
                }
            });
        }
        finally
        {
            await _dispatcher.RunAsync(() =>
            {
                if (!token.IsCancellationRequested)
                {
                    SetSearchInFlight(false);
                }
            });
        }
    }

    private Task RefreshSearchResultBindingAsync(QuoteItem quoteItem) =>
        _dispatcher.RunAsync(() =>
        {
            int index = _feedState.DisplayItems.IndexOf(quoteItem);
            if (IsSearching && index >= 0)
            {
                _feedState.UpdateDisplayItem(index, quoteItem);
            }
        });
}
