#if ANDROID
using Android.App;
using Android.Content;
using AndroidX.Core.App;
using PsychologyApp.Presentation.Shared.Common;
using PsychologyApp.Presentation.Shared.Services.Notifications;

namespace PsychologyApp.Presentation.Platforms.Android;

[BroadcastReceiver(Exported = false)]
public sealed class ChatReminderAlarmReceiver : BroadcastReceiver
{
    public override void OnReceive(Context? context, Intent? intent)
    {
        if (context is null || intent?.Action != ChatReminderConstants.ActionReminder)
        {
            return;
        }

        var preferences = UserPreferences.Load();
        if (!preferences.ChatRemindersEnabled || !preferences.HasCompletedOnboarding || !AppLanguages.HasChat(preferences.Language))
        {
            return;
        }

        if (intent.GetBooleanExtra(ChatReminderConstants.ExtraRescheduleOnly, false)
            || !AndroidNotificationPermission.CanPost(context))
        {
            ReminderSyncWork.Run<IChatReminderCoordinator>(this, coordinator => coordinator.RescheduleAsync());
            return;
        }

        string title = intent.GetStringExtra(ChatReminderConstants.ExtraTitle)
            ?? AppStrings.ChatReminderTitle;
        string body = intent.GetStringExtra(ChatReminderConstants.ExtraBody)
            ?? AppStrings.ChatReminderBody;

        AndroidChatReminderScheduler.EnsureNotificationChannel(context);
        PendingIntent tapIntent = AndroidChatReminderScheduler.CreateTapPendingIntent(context);
        int smallIcon = context.ApplicationInfo?.Icon ?? global::Android.Resource.Drawable.IcDialogInfo;

        var builder = new NotificationCompat.Builder(context, ChatReminderConstants.ChannelId);
        builder.SetContentTitle(title);
        builder.SetContentText(body);
        builder.SetSmallIcon(smallIcon);
        builder.SetAutoCancel(true);
        builder.SetContentIntent(tapIntent);

        Notification? notification = builder.Build();
        NotificationManagerCompat.From(context)?.Notify(ChatReminderConstants.NotificationId, notification);
        tapIntent.Dispose();

        ReminderSyncWork.Run<IChatReminderCoordinator>(this, coordinator => coordinator.RescheduleAsync());
    }
}
#endif
