#if ANDROID
using Android.App;
using Android.App.Job;
using Android.Content;
using Microsoft.Extensions.DependencyInjection;
using PsychologyApp.Presentation.Shared.Common;
using PsychologyApp.Presentation.Shared.Common.Diagnostics;
using PsychologyApp.Presentation.Shared.Services.Notifications;

namespace PsychologyApp.Presentation.Platforms.Android;

[Service(Exported = true, Permission = "android.permission.BIND_JOB_SERVICE")]
public sealed class ReminderSyncWork : JobService
{
    internal const string ActionTimeZoneOffsetChanged = "android.intent.action.TIMEZONE_OFFSET_CHANGED";
    private const long BootSyncDelayMs = 45_000;

    internal enum Kind
    {
        Chat = 24601,
        Mood = 24602,
        Practice = 24603,
        Quote = 24604
    }

    private readonly Dictionary<int, CancellationTokenSource> _activeJobs = [];

    internal static void Schedule(Context context, Kind kind, bool afterBoot = false)
    {
        try
        {
            if (context.GetSystemService(Context.JobSchedulerService) is not JobScheduler scheduler)
            {
                throw new InvalidOperationException("Android JobScheduler is unavailable.");
            }

            using ComponentName component = new(context, Java.Lang.Class.FromType(typeof(ReminderSyncWork)));
            using JobInfo.Builder builder = new((int)kind, component);
            builder.SetPersisted(true);
            if (afterBoot)
            {
                // Leave the boot burst to the system before cold-starting the app for reminder maintenance.
                builder.SetMinimumLatency(BootSyncDelayMs);
            }
            using JobInfo? job = builder.Build();
            if (job is null || scheduler.Schedule(job) != JobScheduler.ResultSuccess)
            {
                throw new InvalidOperationException("Android rejected reminder sync scheduling.");
            }
        }
        catch (Exception error)
        {
            BestEffort.Report(error);
        }
    }

    public override bool OnStartJob(JobParameters? parameters)
    {
        if (parameters is null || !Enum.IsDefined((Kind)parameters.JobId))
        {
            return false;
        }

        PerfTrace.Mark($"Reminder sync started: {(Kind)parameters.JobId}");
        var cancellation = new CancellationTokenSource();
        _activeJobs.Add(parameters.JobId, cancellation);
        Task.Run(() => SyncAsync(parameters, cancellation)).FireAndForget(error => BestEffort.Report(error));
        return true;
    }

    public override bool OnStopJob(JobParameters? parameters)
    {
        if (parameters is null || !_activeJobs.Remove(parameters.JobId, out CancellationTokenSource? cancellation))
        {
            return false;
        }

        cancellation.Cancel();
        return true;
    }

    private async Task SyncAsync(JobParameters parameters, CancellationTokenSource cancellation)
    {
        bool retry = false;
        try
        {
            AppStrings.LanguageProvider ??= UserPreferences.GetPersistedLanguage;
            IServiceProvider services = MauiApplication.Current?.Services
                ?? throw new InvalidOperationException("Application services are unavailable.");
            CancellationToken token = cancellation.Token;
            await ((Kind)parameters.JobId switch
            {
                Kind.Chat => services.GetRequiredService<IChatReminderCoordinator>().RescheduleAsync(token),
                Kind.Mood => services.GetRequiredService<IMoodReminderCoordinator>().RescheduleAsync(token),
                Kind.Practice => services.GetRequiredService<IPracticeReminderCoordinator>().RescheduleAsync(token),
                Kind.Quote => services.GetRequiredService<IQuoteReminderCoordinator>().RescheduleAsync(token),
                _ => throw new InvalidOperationException("Unknown reminder sync job.")
            }).ConfigureAwait(false);
        }
        catch (OperationCanceledException) when (cancellation.IsCancellationRequested)
        {
            // Android already requested a retry through OnStopJob.
        }
        catch (Exception error)
        {
            BestEffort.Report(error);
            retry = true;
        }
        finally
        {
            await MainThread.InvokeOnMainThreadAsync(() =>
            {
                // A stopped job can finish after Android has started its replacement.
                if (_activeJobs.TryGetValue(parameters.JobId, out CancellationTokenSource? active) && active == cancellation)
                {
                    _activeJobs.Remove(parameters.JobId);
                    JobFinished(parameters, retry);
                }

                cancellation.Dispose();
            });
        }
    }
}
#endif
