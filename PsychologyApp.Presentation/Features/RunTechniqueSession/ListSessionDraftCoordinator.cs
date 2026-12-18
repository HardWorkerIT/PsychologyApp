using System.Text.Json.Serialization.Metadata;
using Microsoft.Extensions.Logging;
using PsychologyApp.Application.UserProgress;
using PsychologyApp.Presentation.Features.RunTechniqueSession.Serialization;
using PsychologyApp.Presentation.Shared.Common.Infrastructure;

namespace PsychologyApp.Presentation.Features.RunTechniqueSession;

public interface IListSessionDraft<TDraftItem>
{
    List<TDraftItem> Items { get; set; }
}

public class ListSessionDraftCoordinator<TItem, TDraft, TDraftItem>
    where TDraft : IListSessionDraft<TDraftItem>, new()
{
    private readonly JsonTypeInfo<TDraft> _draftTypeInfo;
    private readonly ILogger? _logger;
    private readonly IAppDispatcher _dispatcher;
    private readonly SemaphoreSlim _saveGate = new(1, 1);
    private string _techniqueKey = string.Empty;
    private IUserProgressService _userProgressService = default!;

    protected ListSessionDraftCoordinator(JsonTypeInfo<TDraft> draftTypeInfo, ILogger? logger = null, IAppDispatcher? dispatcher = null)
    {
        _draftTypeInfo = draftTypeInfo;
        _logger = logger;
        _dispatcher = dispatcher ?? new PsychologyApp.Presentation.Shared.Platform.MauiAppDispatcher();
    }

    public void Attach(string techniqueKey, IUserProgressService userProgressService)
    {
        _techniqueKey = techniqueKey;
        _userProgressService = userProgressService;
    }

    public async Task LoadAsync(
        ICollection<TItem> target,
        Func<TDraftItem, TItem> map,
        Action<bool> setHasItems)
    {
        try
        {
            TDraft? draft = await SessionDraftStore.LoadAsync(
                _userProgressService,
                _techniqueKey,
                _draftTypeInfo,
                _logger);
            if (draft?.Items is null)
            {
                return;
            }

            await _dispatcher.RunAsync(() =>
            {
                foreach (TDraftItem item in draft.Items)
                {
                    target.Add(map(item));
                }

                setHasItems(target.Count > 0);
            });
        }
        catch (Exception error)
        {
            _logger?.LogWarning(error, "Failed to load session draft for {TechniqueKey}.", _techniqueKey);
        }
    }

    public async Task SaveAsync(IEnumerable<TItem> source, Func<TItem, TDraftItem> map)
    {
        TDraft draft = new() { Items = source.Select(map).ToList() };
        await _saveGate.WaitAsync();
        try
        {
            if (draft.Items.Count == 0)
            {
                await _userProgressService.DeleteSessionDraftAsync(_techniqueKey);
            }
            else
            {
                await SessionDraftStore.SaveAsync(_userProgressService, _techniqueKey, draft, _draftTypeInfo);
            }
        }
        finally
        {
            _saveGate.Release();
        }
    }
}

public sealed class PaperListDraft : IListSessionDraft<PaperListDraftItem>
{
    public List<PaperListDraftItem> Items { get; set; } = [];
}

public sealed class PaperListDraftItem
{
    public string? Id { get; set; }
    public string? Text { get; set; }
}

public sealed class PaperListDraftCoordinator(ILogger<PaperListDraftCoordinator> logger, IAppDispatcher? dispatcher = null)
    : ListSessionDraftCoordinator<Models.Practice.Techniques.Paper, PaperListDraft, PaperListDraftItem>(
        SessionDraftJsonSerializerContext.Default.PaperListDraft,
        logger,
        dispatcher);

public sealed class PolarityListDraft : IListSessionDraft<PolarityListDraftItem>
{
    public List<PolarityListDraftItem> Items { get; set; } = [];
}

public sealed class PolarityListDraftItem
{
    public string? Id { get; set; }
    public string? Positive { get; set; }
    public string? Negative { get; set; }
}

public sealed class PolarityListDraftCoordinator(ILogger<PolarityListDraftCoordinator> logger, IAppDispatcher? dispatcher = null)
    : ListSessionDraftCoordinator<Models.Practice.Techniques.Polarity, PolarityListDraft, PolarityListDraftItem>(
        SessionDraftJsonSerializerContext.Default.PolarityListDraft,
        logger,
        dispatcher);
