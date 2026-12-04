using Microsoft.Extensions.DependencyInjection;
using PsychologyApp.Application.Abstractions.Persistence;
using PsychologyApp.Application.DataBackup;
using PsychologyApp.Application.Exposure;
using PsychologyApp.Domain.Exposure;
using PsychologyApp.Testing.Data;
using Xunit;

namespace PsychologyApp.Integration.Tests.Exposure;

/// <summary>The fear ladder through the real services and SQLite: every recorded task stays, and it travels with a backup.</summary>
public sealed class ExposureIntegrationTests : IAsyncLifetime
{
    private readonly SharedMemoryConnectionFactory _sourceFactory = new();
    private readonly SharedMemoryConnectionFactory _targetFactory = new();
    private ServiceProvider _source = null!;
    private ServiceProvider _target = null!;

    public Task InitializeAsync()
    {
        _source = IntegrationTestServiceCollection.BuildCoreProvider(_sourceFactory);
        _target = IntegrationTestServiceCollection.BuildCoreProvider(_targetFactory);
        return Task.CompletedTask;
    }

    private static async Task<ExposurePlan> WalkOneTaskAsync(IExposureService service)
    {
        await service.ScreenAsync(new ExposureScreeningAnswers(false, false, false, false, false, false));
        await service.SaveFormulationAsync(FearKind.Social, "They'll laugh at me", 80, ["Phone calls"], ["Rehearsing what I'll say"]);
        ExposurePlan plan = await service.SaveStepsAsync([new ExposureStep(string.Empty, "Call the clinic", 40)]);
        ExposureSession task = await service.StartTaskAsync(plan.Steps[0].Id, "My voice will shake and they'll notice", 75, ["Rehearsing what I'll say"]);
        ExposureReportResult result = await service.ReportTaskAsync(
            task.Id,
            new ExposureReport("They booked me in", PredictionOutcome.NotHappened, 30, 55, false, "Nobody noticed anything"));
        return result.Plan;
    }

    [Fact]
    public async Task A_walked_task_is_stored_and_read_back_whole()
    {
        ExposurePlan written = await WalkOneTaskAsync(_source.GetRequiredService<IExposureService>());

        ExposurePlan? read = await _source.GetRequiredService<IExposureService>().GetPlanAsync();

        Assert.NotNull(read);
        Assert.Equal(FearKind.Social, read.Kind);
        Assert.Equal(ExposureScreeningResult.Allowed, read.Screening);
        Assert.Equal(written.Steps, read.Steps);
        ExposureSession session = Assert.Single(read.Sessions);
        Assert.Equal(PredictionOutcome.NotHappened, session.Outcome);
        Assert.Equal(["Rehearsing what I'll say"], session.DroppedSafetyBehaviours);
        Assert.Equal(45, ExposureLadder.BeliefDrop(session));
    }

    [Fact]
    public async Task A_report_remains_in_progress_after_its_step_is_removed_and_the_backup_is_restored()
    {
        IExposureService source = _source.GetRequiredService<IExposureService>();
        ExposurePlan completed = await WalkOneTaskAsync(source);
        await source.SaveStepsAsync([new ExposureStep("other", "Another step", 40)]);
        string copy = await _source.GetRequiredService<IBackupService>().ExportAsync();

        await _target.GetRequiredService<IBackupService>().ImportAsync(copy);

        ExposurePlan restored = Assert.IsType<ExposurePlan>(await _target.GetRequiredService<IExposureService>().GetPlanAsync());
        Assert.Equal("other", Assert.Single(restored.Steps).Id);
        Assert.Equal(Assert.Single(completed.Sessions).Id, Assert.Single(restored.Sessions).Id);
        Assert.Equal(1, ExposureLadder.Progress(restored).Reported);
        Assert.Null(ExposureLadder.Pending(restored));
    }

    [Fact]
    public async Task A_future_dated_report_and_pending_task_on_removed_step_survive_restore()
    {
        ExposurePlan completed = await WalkOneTaskAsync(_source.GetRequiredService<IExposureService>());
        ExposureSession report = Assert.Single(completed.Sessions);
        DateTime future = DateTime.UtcNow.AddDays(1);
        await _source.GetRequiredService<IExposureRepository>().SaveAsync(completed with
        {
            Steps = [],
            Sessions =
            [
                report with { CreatedAt = future, ReportedAt = future },
                new ExposureSession { Id = "pending", StepId = report.StepId, CreatedAt = report.CreatedAt }
            ]
        });
        string copy = await _source.GetRequiredService<IBackupService>().ExportAsync();

        await _target.GetRequiredService<IBackupService>().ImportAsync(copy);

        ExposurePlan restored = Assert.IsType<ExposurePlan>(await _target.GetRequiredService<IExposureService>().GetPlanAsync());
        ExposureSession saved = Assert.Single(restored.Sessions, session => session.Id == report.Id);
        Assert.Equal(report.Outcome, saved.Outcome);
        Assert.Equal(report.WhatHappened, saved.WhatHappened);
        Assert.True(saved.CreatedAt <= DateTime.UtcNow);
        Assert.True(saved.ReportedAt >= saved.CreatedAt);
        Assert.Equal("pending", ExposureLadder.Pending(restored)?.Id);
    }

    [Fact]
    public async Task The_ladder_travels_with_a_backup_and_does_not_overwrite_a_newer_one()
    {
        await WalkOneTaskAsync(_source.GetRequiredService<IExposureService>());
        string json = await _source.GetRequiredService<IBackupService>().ExportAsync();
        IExposureService target = _target.GetRequiredService<IExposureService>();

        await _target.GetRequiredService<IBackupService>().ImportAsync(json);
        ExposurePlan restored = (await target.GetPlanAsync())!;
        Assert.Single(restored.Sessions);

        // Work done after the restore must survive importing the same (older) file again.
        ExposureSession more = await target.StartTaskAsync(restored.Steps[0].Id, "They'll hang up", 50, []);
        await _target.GetRequiredService<IBackupService>().ImportAsync(json);

        Assert.Contains((await target.GetPlanAsync())!.Sessions, session => session.Id == more.Id);
    }

    public async Task DisposeAsync()
    {
        await _sourceFactory.DisposeAsync();
        await _targetFactory.DisposeAsync();
        await _source.DisposeAsync();
        await _target.DisposeAsync();
    }
}
