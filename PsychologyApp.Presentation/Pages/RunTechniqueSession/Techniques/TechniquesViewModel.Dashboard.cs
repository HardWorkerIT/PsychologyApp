using Microsoft.Extensions.Logging;
using PsychologyApp.Application.Models;
using PsychologyApp.Domain.UserProgress;
using PsychologyApp.Presentation.Entities.Technique;
using PsychologyApp.Presentation.Models.Practice.Techniques;
using PsychologyApp.Presentation.Features.RunTechniqueSession;
using PsychologyApp.Presentation.Shared.Common;
using PsychologyApp.Presentation.Shared.Common.Infrastructure;

namespace PsychologyApp.Presentation.Pages.RunTechniqueSession.Techniques;

public partial class TechniquesViewModel
{
    private async Task RefreshDashboardOnAppearAsync(bool refreshRecommendation)
    {
        await _initGate.WaitAsync();
        try
        {
            using CancellationTokenSource timeoutSource = OperationCancellation.CreateMiddleTimeoutSource(_settings);
            CancellationToken cancellationToken = timeoutSource.Token;

            await _databaseReadySignal.WaitAsync(cancellationToken);

            if (!refreshRecommendation)
            {
                // The initial catalog load already resolved the recommendation and its activity indicators.
                await RefreshClinicalDashboardAsync(cancellationToken);
                return;
            }

            Task<int> streakTask = _dashboardLoader.LoadStreakDaysAsync(cancellationToken);
            Task<(bool HasAnyActivity, bool IsReturning)> engagementTask =
                _dashboardLoader.LoadEngagementStateAsync(cancellationToken);
            Task<IReadOnlyList<TechniqueItem>> staticItemsTask =
                _techniqueListBuilder.BuildStaticItemsAsync(_navigationService, cancellationToken);
            Task<TodayRecommendationResult> recommendationTask =
                _dashboardLoader.ResolveTodayRecommendationAsync(_navigationService, cancellationToken);

            await Task.WhenAll(
                streakTask,
                engagementTask,
                staticItemsTask,
                recommendationTask);

            int streakDays = await streakTask;
            (bool _, bool isReturning) = await engagementTask;
            IReadOnlyList<TechniqueItem> staticItems = await staticItemsTask;
            TodayRecommendationResult recommendation = await recommendationTask;
            await _todayRecommendationResolver.ApplyCatalogDateAsync(
                recommendation.Item,
                recommendation.TechniqueId,
                staticItems,
                cancellationToken);

            Task<bool> hasDraftTask =
                _dashboardLoader.HasSessionDraftAsync(recommendation.TechniqueId, cancellationToken);
            await Task.WhenAll(hasDraftTask, RefreshClinicalDashboardAsync(cancellationToken));

            bool hasDraft = await hasDraftTask;

            await Dispatcher.RunAsync(() =>
            {
                StreakDays = streakDays;
                IsReturning = isReturning;
                HasTodayDraft = hasDraft;
                bool recommendationChanged = _todayTechniqueId != recommendation.TechniqueId;
                _todayTechniqueId = recommendation.TechniqueId;
                TodayReasonText = recommendation.ReasonText;
                // Returning to the tab usually yields the same recommendation: keep the bound card instead of rebuilding it.
                if (!TechniqueItem.SameContent(TodayTechniqueItem, recommendation.Item))
                {
                    TodayTechniqueItem = recommendation.Item;
                    OnPropertyChanged(nameof(TodayTechniqueItem));
                }

                OnPropertyChanged(nameof(TodayReasonText));
                OnPropertyChanged(nameof(TodayActionText));
                if (recommendationChanged)
                {
                    RebuildSections();
                }
            });
        }
        catch (OperationCanceledException)
        {
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Practice tab dashboard refresh failed.");
        }
        finally
        {
            _initGate.Release();
        }
    }

    private async Task RefreshClinicalDashboardAsync(CancellationToken cancellationToken)
    {
        int savedNextStepsLoadVersion = Interlocked.Increment(ref _savedNextStepsLoadVersion);
        Task<IReadOnlyList<SavedNextStep>> savedNextStepsTask = _dashboardLoader.GetSavedNextStepsAsync(cancellationToken);
        Task<PracticeClinicalDashboardSnapshot> clinicalTask = _clinicalDashboardEnricher.LoadAsync(cancellationToken);
        await Task.WhenAll(savedNextStepsTask, clinicalTask);
        IReadOnlyList<SavedNextStep> savedNextSteps = await savedNextStepsTask;
        PracticeClinicalDashboardSnapshot clinical = await clinicalTask;

        await Dispatcher.RunAsync(() =>
        {
            TherapyProgramBanner = clinical.TherapyProgramBanner;
            ClinicalRiskBanner = clinical.ClinicalRiskBanner;
            _clinicalDashboardLoaded = true;
            OnPropertyChanged(nameof(IsPracticeFinderVisible));
            NotifyPracticeAdProperties();
            ApplyLoadedSavedNextSteps(savedNextSteps, savedNextStepsLoadVersion);
        });
    }

    private async Task ApplyTechniqueMessageAsync(TechniqueMessage message)
    {
        if (message.MessageType is not (TechniqueMessageType.Add or TechniqueMessageType.Remove or TechniqueMessageType.Change))
        {
            return;
        }

        if (!_initialized)
        {
            return;
        }

        await _initGate.WaitAsync();
        try
        {
            switch (message.MessageType)
            {
                case TechniqueMessageType.Add:
                    await ApplyTechniqueAddedAsync(message.Technique);
                    break;
                case TechniqueMessageType.Remove:
                    await ApplyTechniqueRemovedAsync(message.Technique.TechniqueId);
                    break;
                case TechniqueMessageType.Change:
                    await ApplyTechniqueChangedAsync(message.Technique);
                    break;
            }
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Failed to apply technique list message surgically; falling back to full reload.");
            using CancellationTokenSource timeoutSource = OperationCancellation.CreateMiddleTimeoutSource(_settings);
            await InitAsync(timeoutSource.Token, showLoadingOverlay: false);
        }
        finally
        {
            _initGate.Release();
        }
    }

    private async Task ApplyTechniqueAddedAsync(TechniqueDTO dto)
    {
        TechniqueItem item = _techniqueListBuilder
            .MapCustomItems([dto], _navigationService)
            .Single();

        await Dispatcher.RunAsync(() =>
        {
            if (!IsTechniquesGrouped || _customTechniquesGroup is null)
            {
                IReadOnlyList<TechniqueItem> staticItems = ExtractCurrentStaticItems();
                TechniqueListLayout layout = _techniqueListBuilder.BuildLayout(
                    staticItems,
                    [item],
                    MyTechniquesLabel);
                ApplyLayout(layout, hasMore: _hasMoreCustomTechniques, offset: 1);
                return;
            }

            if (_customTechniquesGroup.Any(existing => existing.Id == item.Id))
            {
                return;
            }

            _customTechniquesGroup.Insert(0, item);
            _customTechniquesOffset++;
        });
    }

    private async Task ApplyTechniqueRemovedAsync(long techniqueId)
    {
        await Dispatcher.RunAsync(() =>
        {
            TechniqueGroup? group = _customTechniquesGroup;
            if (group is null)
            {
                return;
            }

            TechniqueItem? existing = group.FirstOrDefault(i => i.Id == techniqueId);
            if (existing is null)
            {
                return;
            }

            group.Remove(existing);
            _customTechniquesOffset = Math.Max(0, _customTechniquesOffset - 1);

            if (group.Count == 0)
            {
                IReadOnlyList<TechniqueItem> staticItems = ExtractCurrentStaticItems();
                TechniqueListLayout layout = _techniqueListBuilder.BuildLayout(
                    staticItems,
                    [],
                    MyTechniquesLabel);
                ApplyLayout(layout, hasMore: false, offset: 0);
            }
        });
    }

    private async Task ApplyTechniqueChangedAsync(TechniqueDTO dto)
    {
        TechniqueItem mapped = _techniqueListBuilder
            .MapCustomItems([dto], _navigationService)
            .Single();

        await Dispatcher.RunAsync(() =>
        {
            TechniqueGroup? group = _customTechniquesGroup;
            if (group is null)
            {
                return;
            }

            for (int index = 0; index < group.Count; index++)
            {
                if (group[index].Id != dto.TechniqueId)
                {
                    continue;
                }

                group[index] = mapped;
                return;
            }
        });
    }

    private void UpdateTodayRecommendation(IReadOnlyList<TechniqueItem>? staticItems = null) =>
        UpdateTodayRecommendationCoreAsync(staticItems).FireAndForget();

    private async Task UpdateTodayRecommendationCoreAsync(IReadOnlyList<TechniqueItem>? staticItems = null)
    {
        TodayRecommendationResult recommendation = await _dashboardLoader.ResolveTodayRecommendationAsync(
            _navigationService);

        bool hasDraft = await _dashboardLoader.HasSessionDraftAsync(recommendation.TechniqueId);

        if (staticItems is not null)
        {
            await _todayRecommendationResolver.ApplyCatalogDateAsync(
                recommendation.Item,
                recommendation.TechniqueId,
                staticItems);
        }

        bool recommendationChanged = _todayTechniqueId != recommendation.TechniqueId;
        _todayTechniqueId = recommendation.TechniqueId;
        TodayReasonText = recommendation.ReasonText;
        TodayTechniqueItem = recommendation.Item;
        HasTodayDraft = hasDraft;
        OnPropertyChanged(nameof(TodayReasonText));
        OnPropertyChanged(nameof(TodayActionText));
        NotifyEngagementNudge();
        if (recommendationChanged)
        {
            RebuildSections();
        }
    }

    private IReadOnlyList<TechniqueItem> ExtractCurrentStaticItems()
    {
        if (_staticItemsAll is { Count: > 0 } all)
        {
            // The programme cards are added on every layout; the builder gets only the catalogue.
            return all.Where(item => !_programmeItems.Contains(item)).ToList();
        }

        return [];
    }

    private void ApplyLayout(TechniqueListLayout layout, bool hasMore, int offset)
    {
        TechniqueDashboardUiState ui = TechniqueDashboardApplier.CreateUiState(layout);
        ApplyUiState(ui);
        _hasMoreCustomTechniques = hasMore;
        _customTechniquesOffset = offset;
        _customTechniquesGroup = TechniqueGroups.LastOrDefault(group => group.IsCustom);
    }
}
