#if ANDROID
using Android.App;
using Android.Content;
using AndroidX.Core.App;
using PsychologyApp.Domain.Practice;
using PsychologyApp.Presentation.Shared.Common;
using PsychologyApp.Presentation.Shared.Services.Notifications;

namespace PsychologyApp.Presentation.Platforms.Android;

[BroadcastReceiver(Enabled = true, Exported = false)]
public sealed class PracticeReminderAlarmReceiver : BroadcastReceiver
{
    public override void OnReceive(Context? context, Intent? intent)
    {
        if (context is null || intent?.Action != PracticeReminderConstants.ActionReminder)
        {
            return;
        }

        var preferences = UserPreferences.Load();
        if (!preferences.PracticeRemindersEnabled || !preferences.HasCompletedOnboarding)
        {
            return;
        }

        if (intent.GetBooleanExtra(PracticeReminderConstants.ExtraRescheduleOnly, false))
        {
            ReminderSyncWork.Run<IPracticeReminderCoordinator>(this, coordinator => coordinator.RescheduleAsync());
            return;
        }

        string? techniqueValue = intent.GetStringExtra(PracticeReminderConstants.ExtraTechniqueId);
        if (!Enum.TryParse(techniqueValue, out TechniqueId techniqueId))
        {
            techniqueId = TechniqueId.Grounding;
        }

        string title = intent.GetStringExtra(PracticeReminderConstants.ExtraTitle)
            ?? AppStrings.PracticeReminderTitle;
        string body = intent.GetStringExtra(PracticeReminderConstants.ExtraBody)
            ?? string.Empty;

        ShowNotification(context, techniqueId, title, body);
        ReminderSyncWork.Run<IPracticeReminderCoordinator>(this, coordinator => coordinator.RescheduleAsync());
    }

    private static void ShowNotification(Context context, TechniqueId techniqueId, string title, string body)
    {
        if (!AndroidNotificationPermission.CanPost(context))
        {
            return;
        }

        AndroidPracticeReminderScheduler.EnsureNotificationChannel(context);

        PendingIntent tapIntent = AndroidPracticeReminderScheduler.CreateTapPendingIntent(context, techniqueId);
        int smallIcon = context.ApplicationInfo?.Icon ?? global::Android.Resource.Drawable.IcDialogInfo;
        var builder = new NotificationCompat.Builder(context, PracticeReminderConstants.ChannelId);
        builder.SetContentTitle(title);
        builder.SetContentText(body);
        builder.SetSmallIcon(smallIcon);
        builder.SetAutoCancel(true);
        builder.SetContentIntent(tapIntent);
        builder.SetPriority((int)NotificationPriority.Default);

        Notification notification = builder.Build()!;
        NotificationManagerCompat.From(context)?.Notify(PracticeReminderConstants.NotificationId, notification);
        tapIntent.Dispose();
    }
}
#endif
