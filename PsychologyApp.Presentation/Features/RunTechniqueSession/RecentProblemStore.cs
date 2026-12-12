using Microsoft.Extensions.Logging;
using PsychologyApp.Application.UserProgress;
using PsychologyApp.Presentation.Common;
using PsychologyApp.Presentation.Features.RunTechniqueSession.Serialization;

namespace PsychologyApp.Presentation.Features.RunTechniqueSession;

/// <summary>
/// The problem the person worked on in their last practice, so the next practice can start from it with one tap instead of
/// typing it again. Kept with the session drafts in the app's encrypted database, never in plain preferences.
/// </summary>
public sealed class RecentProblemStore(IUserProgressService progress, ILogger<RecentProblemStore> logger)
{
    internal const string StorageKey = "practice.recent-problem";
    private const string Field = "text";
    private const int MaxLength = 500;

    private readonly SemaphoreSlim _gate = new(1, 1);
    private volatile bool _isPreparingForErase;
    private string? _cached;

    public async Task<string> GetAsync(CancellationToken cancellationToken = default)
    {
        if (_isPreparingForErase)
        {
            return string.Empty;
        }

        await _gate.WaitAsync(cancellationToken);
        try
        {
            if (_isPreparingForErase)
            {
                return string.Empty;
            }

            if (_cached is null)
            {
                EntryDraft? stored = await SessionDraftStore.LoadAsync(
                    progress, StorageKey, SessionDraftJsonSerializerContext.Default.EntryDraft, logger, cancellationToken);
                _cached = stored?.Fields.GetValueOrDefault(Field) ?? string.Empty;
            }

            return _cached;
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            BestEffort.Report(ex);
            return string.Empty;
        }
        finally
        {
            _gate.Release();
        }
    }

    public async Task RememberAsync(string? problem, CancellationToken cancellationToken = default)
    {
        string text = problem?.Trim() ?? string.Empty;
        if (_isPreparingForErase || text.Length == 0)
        {
            return;
        }

        if (text.Length > MaxLength)
        {
            text = text[..MaxLength];
        }

        await _gate.WaitAsync(cancellationToken);
        try
        {
            if (_isPreparingForErase)
            {
                return;
            }

            _cached = text;
            await SessionDraftStore.SaveAsync(
                progress,
                StorageKey,
                new EntryDraft { Fields = new Dictionary<string, string>(StringComparer.Ordinal) { [Field] = text } },
                SessionDraftJsonSerializerContext.Default.EntryDraft,
                cancellationToken);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            // Only a convenience for the next practice.
            BestEffort.Report(ex);
        }
        finally
        {
            _gate.Release();
        }
    }

    internal async Task PrepareForEraseAsync()
    {
        _isPreparingForErase = true;
        await _gate.WaitAsync();
        _cached = null;
        _gate.Release();
    }

    internal void CompleteErase() => _isPreparingForErase = false;
}
