using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using PsychologyApp.Presentation.Features.ManageProfile;
using PsychologyApp.Presentation.Pages.ManageProfile.AppLock;
using PsychologyApp.Presentation.Shared.Common.Infrastructure;
using PsychologyApp.Presentation.Shared.Platform;
using PsychologyApp.Presentation.Shared.Services.Clipboard;
using PsychologyApp.Presentation.Shared.Services.Security;
using Xunit;

namespace PsychologyApp.Presentation.Tests.ViewModels;

[Collection("StaticShims")]
public sealed class AppLockCoordinatorTests
{
    [Theory]
    [InlineData(DeviceUnlockAvailability.Available)]
    [InlineData(DeviceUnlockAvailability.NoScreenLock)]
    public async Task AnExistingPinKeepsPersonalContentHiddenUntilTheFallbackAuthenticates(DeviceUnlockAvailability availability)
    {
        Mock<INavigation> navigation = new();
        navigation.Setup(n => n.PushModalAsync(It.IsAny<Page>(), false))
            .ThrowsAsync(new InvalidOperationException("Navigation unavailable"));
        Page privatePage = new() { Handler = new object(), Navigation = navigation.Object };
        Window window = new(privatePage);
        var app = new Microsoft.Maui.Controls.Application();
        var previous = Microsoft.Maui.Controls.Application.Current;
        app.Windows.Add(window);
        Microsoft.Maui.Controls.Application.Current = app;

        Mock<IDeviceAuthenticator> authenticator = new();
        authenticator.SetupGet(a => a.Availability).Returns(availability);
        Mock<IAppPinCredentialStore> pins = new();
        pins.Setup(p => p.HasPinAsync()).ReturnsAsync(true);
        pins.Setup(p => p.VerifyPinAsync("123456")).ReturnsAsync(new AppPinVerificationResult(true, TimeSpan.Zero));
        Mock<IAppLockPreferences> preferences = new();
        AppLockCoordinator coordinator = new(authenticator.Object, pins.Object, Mock.Of<IAppClipboardService>(),
            Mock.Of<IPhoneCall>(), preferences.Object, NullLogger<AppLockCoordinator>.Instance);

        try
        {
            Task guard = coordinator.GuardAsync();

            Assert.True(coordinator.IsCovering);
            Assert.False(guard.IsCompleted);
            preferences.Verify(p => p.SetEnabled(It.IsAny<bool>()), Times.Never);
            AppLockPage fallback = Assert.IsType<AppLockPage>(window.Page);
            await fallback.ViewModel.InitializeAsync();
            fallback.ViewModel.PinInput = "123456";
            await VmTestHelpers.RunAsync(fallback.ViewModel.SubmitPinCommand);
            await guard.WaitAsync(TimeSpan.FromSeconds(3));

            Assert.Same(privatePage, window.Page);
            Assert.False(coordinator.IsCovering);
            preferences.Verify(p => p.SetEnabled(true), Times.Once);
        }
        finally
        {
            Microsoft.Maui.Controls.Application.Current = previous;
        }
    }

    [Theory]
    [InlineData(DeviceUnlockAvailability.Available)]
    [InlineData(DeviceUnlockAvailability.NoScreenLock)]
    public async Task AnExplicitOffPreferenceDoesNotActivateAnExistingPin(DeviceUnlockAvailability availability)
    {
        Mock<IDeviceAuthenticator> authenticator = new();
        authenticator.SetupGet(a => a.Availability).Returns(availability);
        Mock<IAppPinCredentialStore> pins = new();
        pins.Setup(p => p.HasPinAsync()).ReturnsAsync(true);
        Mock<IAppLockPreferences> preferences = new();
        preferences.Setup(p => p.GetEnabled()).Returns(false);
        AppLockCoordinator coordinator = new(authenticator.Object, pins.Object, Mock.Of<IAppClipboardService>(),
            Mock.Of<IPhoneCall>(), preferences.Object, NullLogger<AppLockCoordinator>.Instance);

        await coordinator.GuardAsync().WaitAsync(TimeSpan.FromSeconds(3));

        Assert.False(coordinator.IsEnabled);
        Assert.False(coordinator.IsCovering);
        pins.Verify(p => p.HasPinAsync(), Times.Never);
        preferences.Verify(p => p.SetEnabled(It.IsAny<bool>()), Times.Never);
    }

    [Theory]
    [InlineData(DeviceUnlockResult.Passed, true)]
    [InlineData(DeviceUnlockResult.NotPassed, false)]
    public async Task EnablingSavesThePreferenceOnlyAfterSuccessfulAuthentication(DeviceUnlockResult result, bool enabled)
    {
        Mock<IDeviceAuthenticator> authenticator = new();
        authenticator.SetupGet(a => a.Availability).Returns(DeviceUnlockAvailability.Available);
        authenticator.Setup(a => a.AuthenticateAsync(It.IsAny<string>(), It.IsAny<string>())).ReturnsAsync(result);
        Mock<IAppLockPreferences> preferences = new();
        AppLockCoordinator coordinator = new(authenticator.Object, Mock.Of<IAppPinCredentialStore>(),
            Mock.Of<IAppClipboardService>(), Mock.Of<IPhoneCall>(), preferences.Object, NullLogger<AppLockCoordinator>.Instance);

        Assert.Equal(enabled, await coordinator.TryEnableAsync());
        preferences.Verify(p => p.SetEnabled(true), enabled ? Times.Once() : Times.Never());
    }

    [Fact]
    public void ThePlatformAdapterReadsAndWritesTheExistingLockPreference()
    {
        const string key = "AppLockEnabled";
        bool? previous = Preferences.Default.ContainsKey(key) ? Preferences.Default.Get(key, false) : null;
        IAppLockPreferences preferences = new MauiAppLockPreferences();
        try
        {
            Preferences.Default.Remove(key);
            Assert.Null(preferences.GetEnabled());

            Preferences.Default.Set(key, true);
            Assert.True(preferences.GetEnabled());

            preferences.SetEnabled(false);
            Assert.False(Preferences.Default.Get(key, true));
            Assert.False(preferences.GetEnabled());
        }
        finally
        {
            if (previous is bool enabled)
            {
                Preferences.Default.Set(key, enabled);
            }
            else
            {
                Preferences.Default.Remove(key);
            }
        }
    }
}
