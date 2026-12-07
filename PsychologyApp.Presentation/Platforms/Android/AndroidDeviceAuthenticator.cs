#if ANDROID
using Android.App;
using Android.Content;
using Android.Hardware.Biometrics;
using Android.OS;
using Microsoft.Extensions.Logging;
using PsychologyApp.Presentation.Shared.Services.Security;

namespace PsychologyApp.Presentation.Platforms.Android;

/// <summary>
/// The system BiometricPrompt with the phone's own PIN, pattern or password allowed as well, so a person without a fingerprint
/// sensor (or with wet hands) is never stuck. It is part of the platform since Android 10, so no extra library is needed.
/// </summary>
public sealed class AndroidDeviceAuthenticator(ILogger<AndroidDeviceAuthenticator> logger) : IDeviceAuthenticator
{
    public bool CanOpenSecuritySettings => OperatingSystem.IsAndroidVersionAtLeast(29);

    public Task<bool> TryOpenSecuritySettingsAsync()
    {
        if (!CanOpenSecuritySettings || Platform.CurrentActivity is not Activity activity)
        {
            return Task.FromResult(false);
        }

        try
        {
            using var intent = new Intent(global::Android.Provider.Settings.ActionSecuritySettings);
            activity.StartActivity(intent);
            return Task.FromResult(true);
        }
        catch (ActivityNotFoundException ex)
        {
            logger.LogWarning(ex, "Device security settings are unavailable");
            return Task.FromResult(false);
        }
    }

    public DeviceUnlockAvailability Availability
    {
        get
        {
            if (!OperatingSystem.IsAndroidVersionAtLeast(29))
            {
                return DeviceUnlockAvailability.Unsupported;
            }

            KeyguardManager? keyguard = Platform.AppContext.GetSystemService(Context.KeyguardService) as KeyguardManager;
            return keyguard?.IsDeviceSecure == true ? DeviceUnlockAvailability.Available : DeviceUnlockAvailability.NoScreenLock;
        }
    }

    public Task<DeviceUnlockResult> AuthenticateAsync(string title, string subtitle)
    {
        if (!OperatingSystem.IsAndroidVersionAtLeast(29) || Platform.CurrentActivity is not Activity activity)
        {
            return Task.FromResult(DeviceUnlockResult.CannotAsk);
        }

        TaskCompletionSource<DeviceUnlockResult> result = new(TaskCreationOptions.RunContinuationsAsynchronously);
        try
        {
            BiometricPrompt.Builder builder = new BiometricPrompt.Builder(activity)
                .SetTitle(title)
                .SetSubtitle(subtitle);
            if (OperatingSystem.IsAndroidVersionAtLeast(30))
            {
                builder.SetAllowedAuthenticators((int)(BiometricManagerAuthenticators.BiometricWeak | BiometricManagerAuthenticators.DeviceCredential));
            }
            else
            {
#pragma warning disable CA1422 // The replacement, SetAllowedAuthenticators, exists only from Android 11; this branch is Android 10.
                builder.SetDeviceCredentialAllowed(true);
#pragma warning restore CA1422
            }

            builder.Build().Authenticate(new CancellationSignal(), activity.MainExecutor!, new Callback(result));
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "The system unlock prompt could not be shown");
            result.TrySetResult(DeviceUnlockResult.CannotAsk);
        }

        return result.Task;
    }

    private sealed class Callback(TaskCompletionSource<DeviceUnlockResult> result) : BiometricPrompt.AuthenticationCallback
    {
        public override void OnAuthenticationSucceeded(BiometricPrompt.AuthenticationResult? authenticationResult) =>
            result.TrySetResult(DeviceUnlockResult.Passed);

        public override void OnAuthenticationError(BiometricErrorCode errorCode, Java.Lang.ICharSequence? errString)
        {
            // The listed BiometricErrorCode members are compile-time constants, and the prompt that reports them is only
            // built on Android 10+, so referencing them here cannot call a newer API.
#pragma warning disable CA1416
            result.TrySetResult(errorCode switch
            {
                // The phone itself cannot confirm anyone right now: no screen lock any more, no working sensor, an update pending.
                BiometricErrorCode.NoDeviceCredential
                    or BiometricErrorCode.HwNotPresent
                    or BiometricErrorCode.HwUnavailable
                    or BiometricErrorCode.SecurityUpdateRequired => DeviceUnlockResult.CannotAsk,

                // Cancelled, timed out, too many attempts (the phone's PIN is still offered then): the lock screen stays.
                _ => DeviceUnlockResult.NotPassed
            });
#pragma warning restore CA1416
        }

        // A finger that was not recognised: the system prompt stays open for another try, so nothing is decided yet.
        public override void OnAuthenticationFailed()
        {
        }
    }
}
#endif
