using Moq;
using PsychologyApp.Application.ClinicalCare;
using PsychologyApp.Presentation.Pages.ClinicalCare.CrisisHub;
using PsychologyApp.Presentation.Shared.Common;
using PsychologyApp.Presentation.Shared.Common.Infrastructure;
using PsychologyApp.Presentation.Shared.Services.Clipboard;
using PsychologyApp.Presentation.Shared.UI.Overlays;
using Xunit;

namespace PsychologyApp.Presentation.Tests.ViewModels;

/// <summary>The crisis screen is the one a person in distress lands on, so its behaviour is pinned down here.</summary>
[Collection("StaticShims")]
public sealed class CrisisHubViewModelTests
{
    private readonly Mock<INavigationService> _navigation = new();
    private readonly Mock<IClinicalCareService> _care = new();
    private readonly Mock<IAppClipboardService> _clipboard = new();
    private readonly Mock<IAppBrowser> _browser = new();
    private readonly Mock<IPhoneCall> _phoneCall = new();

    public CrisisHubViewModelTests()
    {
        _phoneCall.Setup(phone => phone.TryDialAsync(It.IsAny<string>())).ReturnsAsync(true);
        _navigation.Setup(n => n.GoBackAsync()).Returns(Task.CompletedTask);
        _navigation.Setup(n => n.GoToPracticeTabAsync()).Returns(Task.CompletedTask);
        _navigation.Setup(n => n.GoToRiskCheckAsync(It.IsAny<string>())).Returns(Task.CompletedTask);
        _navigation.Setup(n => n.GoToSafetyPlanAsync()).Returns(Task.CompletedTask);
    }

    private async Task<CrisisHubViewModel> CreateAsync(bool red)
    {
        _care.Setup(c => c.ShouldRouteToCrisisHubAsync(It.IsAny<CancellationToken>())).ReturnsAsync(red);
        CrisisHubViewModel viewModel = new(_navigation.Object, _care.Object, _clipboard.Object, _browser.Object, _phoneCall.Object);
        await VmTestHelpers.WaitUntilAsync(() => _care.Invocations.Count > 0);
        await Task.Delay(30);
        return viewModel;
    }

    [Fact]
    public async Task ACurrentRedHidesTheShortcutBackToPractices()
    {
        CrisisHubViewModel viewModel = await CreateAsync(red: true);

        Assert.True(viewModel.IsRed);
        Assert.False(viewModel.ShowContinueSoft);
    }

    [Fact]
    public async Task WithoutARedTheShortcutBackIsOffered()
    {
        CrisisHubViewModel viewModel = await CreateAsync(red: false);

        Assert.False(viewModel.IsRed);
        Assert.True(viewModel.ShowContinueSoft);
    }

    [Fact]
    public async Task WhenTheRiskStateCannotBeReadTheScreenFailsClosed()
    {
        _care.Setup(c => c.ShouldRouteToCrisisHubAsync(It.IsAny<CancellationToken>())).ThrowsAsync(new InvalidOperationException("db"));
        CrisisHubViewModel viewModel = new(_navigation.Object, _care.Object, _clipboard.Object, _browser.Object, _phoneCall.Object);

        await VmTestHelpers.WaitUntilAsync(() => viewModel.IsRed);

        Assert.False(viewModel.ShowContinueSoft);
    }

    [Theory]
    [InlineData("RU", "88002000122", "112")]
    [InlineData("BR", "188", "192")]
    [InlineData("DE", "08001110111", "112")]
    public async Task TheDialButtonsCallTheLinesOfTheCountryThePhoneIsIn(string country, string hotline, string emergency)
    {
        DeviceCountry.Override = country;
        try
        {
            CrisisHubViewModel viewModel = await CreateAsync(red: true);

            await VmTestHelpers.RunAsync(viewModel.CallHotlineCommand);
            await VmTestHelpers.RunAsync(viewModel.CallEmergencyCommand);

            Assert.True(viewModel.HasHotline);
            Assert.Equal([hotline, emergency], _phoneCall.Invocations.Select(call => Assert.IsType<string>(call.Arguments[0])));
            Assert.Contains(emergency, viewModel.SafetyPlanStep3);
        }
        finally
        {
            DeviceCountry.Override = null;
        }
    }

    [Fact]
    public async Task InACountryWithoutAListedLineOnlyTheEmergencyNumberAndTheDirectoryAreOffered()
    {
        DeviceCountry.Override = "JP";
        try
        {
            CrisisHubViewModel viewModel = await CreateAsync(red: true);

            await VmTestHelpers.RunAsync(viewModel.CallHotlineCommand);
            await VmTestHelpers.RunAsync(viewModel.CallEmergencyCommand);

            Assert.False(viewModel.HasHotline);
            _phoneCall.Verify(phone => phone.TryDialAsync("112"), Times.Once);
            _phoneCall.VerifyNoOtherCalls();
            Assert.Contains("112", viewModel.CallEmergencyText);
        }
        finally
        {
            DeviceCountry.Override = null;
        }
    }

    [Fact]
    public async Task ADialIntentThatFailsOffersToCopyTheNumber()
    {
        CrisisHubViewModel viewModel = await CreateAsync(red: true);
        _phoneCall.Setup(phone => phone.TryDialAsync(It.IsAny<string>())).ReturnsAsync(false);

        await VmTestHelpers.RunAsync(viewModel.CallEmergencyCommand);

        Assert.True(viewModel.ShowDialFailure);
        Assert.False(string.IsNullOrWhiteSpace(viewModel.DialFailureText));
        await VmTestHelpers.RunAsync(viewModel.CopyNumberCommand);
        _clipboard.Verify(s => s.CopyWithFeedbackAsync(It.Is<string>(number => viewModel.DialFailureText.Contains(number)),
            It.IsAny<string>(), AppToastKind.Success), Times.Once);
    }

    [Fact]
    public async Task TheHelplineLinkOpensTheInternationalDirectory()
    {
        CrisisHubViewModel viewModel = await CreateAsync(red: true);

        await VmTestHelpers.RunAsync(viewModel.OpenHelplineCommand);

        _browser.Verify(b => b.OpenAsync("https://findahelpline.com"), Times.Once);
    }

    [Fact]
    public async Task ContinueGoesBackAndThenToPractices()
    {
        CrisisHubViewModel viewModel = await CreateAsync(red: false);
        List<string> calls = [];
        _navigation.Setup(n => n.GoBackAsync()).Callback(() => calls.Add("back")).Returns(Task.CompletedTask);
        _navigation.Setup(n => n.GoToPracticeTabAsync()).Callback(() => calls.Add("practice")).Returns(Task.CompletedTask);

        await VmTestHelpers.RunAsync(viewModel.ContinueSoftCommand);

        Assert.Equal(["back", "practice"], calls);
    }

    [Fact]
    public async Task RecheckOpensTheRiskCheckAsAManualCheck()
    {
        CrisisHubViewModel viewModel = await CreateAsync(red: true);

        await VmTestHelpers.RunAsync(viewModel.RecheckCommand);

        _navigation.Verify(n => n.GoToRiskCheckAsync(AppStrings.RiskCheckSourceManual), Times.Once);
    }

    [Fact]
    public async Task TheSafetyPlanAndBackCommandsNavigate()
    {
        CrisisHubViewModel viewModel = await CreateAsync(red: true);

        await VmTestHelpers.RunAsync(viewModel.OpenSafetyPlanCommand);
        await VmTestHelpers.RunAsync(viewModel.BackCommand);

        _navigation.Verify(n => n.GoToSafetyPlanAsync(), Times.Once);
        _navigation.Verify(n => n.GoBackAsync(), Times.Once);
    }

    [Fact]
    public async Task ThePageTextIsNotEmptyInBothLanguages()
    {
        string? previous = AppStrings.LanguageOverride;
        try
        {
            foreach (string language in AppLanguages.All)
            {
                AppStrings.LanguageOverride = language;
                CrisisHubViewModel viewModel = await CreateAsync(red: true);
                foreach (string text in new[]
                         {
                             viewModel.PageTitle,
                             viewModel.LeadText,
                             viewModel.EmergencySectionTitle,
                             viewModel.CallEmergencyText,
                             viewModel.OpenHelplineText,
                             viewModel.OtherActionsTitle
                         })
                {
                    Assert.False(string.IsNullOrWhiteSpace(text), language);
                }
            }
        }
        finally
        {
            AppStrings.LanguageOverride = previous;
        }
    }
}
