using System.ComponentModel;
using Microsoft.Extensions.Logging;
using PsychologyApp.Application.UserProgress;
using PsychologyApp.Presentation.Common;
using PsychologyApp.Presentation.Features.RunTechniqueSession.Serialization;
using PsychologyApp.Presentation.Shared.Common.Infrastructure;
using PsychologyApp.Presentation.Models.Practice.Techniques;

namespace PsychologyApp.Presentation.Features.RunTechniqueSession;

public sealed class EntryDraftCoordinator(ILogger<EntryDraftCoordinator> logger, IAppDispatcher? dispatcher = null)
{
    private const int DraftSaveDebounceMs = 400;

    private readonly ILogger<EntryDraftCoordinator> _logger = logger;
    private readonly IAppDispatcher _dispatcher = dispatcher ?? new PsychologyApp.Presentation.Shared.Platform.MauiAppDispatcher();
    private readonly SemaphoreSlim _draftGate = new(1, 1);
    private readonly List<EntryItem> _wiredEntries = [];
    private readonly HashSet<EntryItem> _editedWhileLoading = [];

    private CancellationTokenSource? _draftSaveCts;
    private bool _handlersWired;
    private bool _sessionCompleted;
    private bool _loading;
    private bool _applyingDraft;
    private bool _stepChangedWhileLoading;
    private int? _stepIndex;
    private TechniqueId _techniqueId;
    private List<EntryItem> _entries = [];
    private IUserProgressService _userProgressService = default!;

    public void Attach(TechniqueId techniqueId, List<EntryItem> entries, IUserProgressService userProgressService)
    {
        _techniqueId = techniqueId;
        _entries = entries;
        _userProgressService = userProgressService;
    }

    public void WireHandlers()
    {
        UnwireHandlers();
        foreach (EntryItem entry in _entries)
        {
            entry.PropertyChanged += OnEntryFieldChanged;
            _wiredEntries.Add(entry);
        }

        _handlersWired = true;
    }

    public void UnwireHandlers()
    {
        if (!_handlersWired)
        {
            return;
        }

        foreach (EntryItem entry in _wiredEntries)
        {
            entry.PropertyChanged -= OnEntryFieldChanged;
        }

        _wiredEntries.Clear();
        _handlersWired = false;
    }

    public async Task MarkSessionCompletedAsync()
    {
        _sessionCompleted = true;
        CancelDraftSave();
        UnwireHandlers();

        // A debounced or page-exit save may already be writing. Drain it before deleting the completed session's draft.
        await _draftGate.WaitAsync();
        try
        {
            await _userProgressService.DeleteSessionDraftAsync(_techniqueId.ToString());
        }
        catch (Exception exception)
        {
            _logger.LogWarning(exception, "Failed to delete a completed technique session draft.");
        }
        finally
        {
            _draftGate.Release();
        }
    }

    public void SaveIfNeeded()
    {
        if (_sessionCompleted)
        {
            return;
        }

        SaveAsync().FireAndForget();
    }

    public async Task LoadAsync(Action<int?> onDraftApplied, int? initialStep = null)
    {
        _loading = true;
        await _draftGate.WaitAsync();
        try
        {
            EntryDraft? draft = await SessionDraftStore.LoadAsync(
                _userProgressService,
                _techniqueId.ToString(),
                SessionDraftJsonSerializerContext.Default.EntryDraft,
                _logger);

            if (draft is null)
            {
                return;
            }

            await _dispatcher.RunAsync(() =>
            {
                if (_sessionCompleted)
                {
                    return;
                }

                _applyingDraft = true;
                try
                {
                    for (int i = 0; i < _entries.Count; i++)
                    {
                        EntryItem entry = _entries[i];
                        if (!_editedWhileLoading.Contains(entry)
                            && draft.Fields?.TryGetValue(i.ToString(), out string? value) == true)
                        {
                            entry.Text = value;
                        }
                    }

                    if (!_stepChangedWhileLoading)
                    {
                        _stepIndex = _editedWhileLoading.Count > 0 && initialStep is not null
                            ? initialStep
                            : draft.StepIndex is int index && index >= 0 && index < _entries.Count ? index : null;
                    }

                    onDraftApplied(_stepIndex);
                }
                finally
                {
                    _applyingDraft = false;
                }
            });
        }
        finally
        {
            _loading = false;
            _editedWhileLoading.Clear();
            _stepChangedWhileLoading = false;
            _draftGate.Release();
        }
    }

    public async Task SaveAsync()
    {
        await _draftGate.WaitAsync();
        try
        {
            if (_sessionCompleted)
            {
                return;
            }

            Dictionary<string, string> fields = new(StringComparer.Ordinal);
            for (int i = 0; i < _entries.Count; i++)
            {
                if (!string.IsNullOrWhiteSpace(_entries[i].Text))
                {
                    fields[i.ToString()] = _entries[i].Text;
                }
            }

            string key = _techniqueId.ToString();
            if (fields.Count == 0 && _stepIndex is not > 0)
            {
                await _userProgressService.DeleteSessionDraftAsync(key);
                return;
            }

            await SessionDraftStore.SaveAsync(
                _userProgressService,
                key,
                new EntryDraft { Fields = fields, StepIndex = _stepIndex },
                SessionDraftJsonSerializerContext.Default.EntryDraft);
        }
        finally
        {
            _draftGate.Release();
        }
    }

    private void OnEntryFieldChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (!_applyingDraft && e.PropertyName == nameof(EntryItem.Text) && sender is EntryItem entry)
        {
            if (_loading)
            {
                _editedWhileLoading.Add(entry);
            }

            ScheduleSave();
        }
    }

    public void UpdateStep(int stepIndex)
    {
        _stepIndex = stepIndex;
        if (!_applyingDraft)
        {
            _stepChangedWhileLoading |= _loading;
            ScheduleSave();
        }
    }

    private void ScheduleSave()
    {
        if (_sessionCompleted)
        {
            return;
        }

        CancelDraftSave();
        _draftSaveCts = new CancellationTokenSource();
        DebouncedSaveAsync(_draftSaveCts.Token).FireAndForget();
    }

    private async Task DebouncedSaveAsync(CancellationToken token)
    {
        try
        {
            await Task.Delay(DraftSaveDebounceMs, token);
            await _dispatcher.RunAsync(async () =>
            {
                if (_sessionCompleted || token.IsCancellationRequested)
                {
                    return;
                }

                await SaveAsync();
            });
        }
        catch (TaskCanceledException)
        {
        }
    }

    private void CancelDraftSave()
    {
        _draftSaveCts?.Cancel();
        _draftSaveCts?.Dispose();
        _draftSaveCts = null;
    }
}
