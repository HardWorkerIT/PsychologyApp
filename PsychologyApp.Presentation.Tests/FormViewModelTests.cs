using Microsoft.Extensions.Options;
using Moq;
using PsychologyApp.Application.Configuration;
using PsychologyApp.Presentation.Shared.Common;
using PsychologyApp.Presentation.Shared.Common.Infrastructure;
using PsychologyApp.Presentation.Shared.Navigation;
using PsychologyApp.Presentation.Shared.Services.Dialogs;
using PsychologyApp.Presentation.Features.SendReviewForm;
using Xunit;

namespace PsychologyApp.Presentation.Tests;

public sealed class FormViewModelTests
{
    [Fact]
    public async Task Send_OpensADraftWithTheEnteredMessage()
    {
        Mock<IEmailComposer> compose = new();
        FormViewModel viewModel = CreateViewModel(Mock.Of<IDialogService>(), email: "feedback@example.com", composer: compose.Object);
        viewModel.MessageText = "  My feedback  ";

        await ViewModels.VmTestHelpers.RunAsync(viewModel.Send);

        compose.Verify(email => email.ComposeAsync("feedback@example.com", AppStrings.ReviewEmailSubject, "  My feedback  ", null), Times.Once);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Send_ShowsTheAppropriateEmailFailure(bool unsupported)
    {
        Mock<IDialogService> dialog = new();
        Mock<IEmailComposer> compose = new();
        compose.Setup(email => email.ComposeAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>(), null))
            .ThrowsAsync(unsupported ? new EmailComposerUnavailableException() : new InvalidOperationException());
        FormViewModel viewModel = CreateViewModel(dialog.Object, email: "feedback@example.com", composer: compose.Object);
        viewModel.MessageText = "My feedback";

        await ViewModels.VmTestHelpers.RunAsync(viewModel.Send);

        dialog.Verify(d => d.ShowAsync(null, unsupported ? AppStrings.ReviewEmailNotSupported : AppStrings.ReviewEmailFailed), Times.Once);
    }

    [Fact]
    public async Task Send_EmptyMessage_ShowsValidationDialog()
    {
        var dialog = new Mock<IDialogService>();
        var viewModel = CreateViewModel(dialog.Object, email: "a@b.com");

        viewModel.Send.Execute(null);
        await ViewModels.VmTestHelpers.WaitUntilAsync(() => dialog.Invocations.Count > 0);

        dialog.Verify(
            d => d.ShowAsync(It.IsAny<string>(), AppStrings.ReviewMessageRequired),
            Times.Once);
    }

    [Fact]
    public async Task Send_WhitespaceMessage_ShowsValidationDialog()
    {
        var dialog = new Mock<IDialogService>();
        var viewModel = CreateViewModel(dialog.Object, email: "a@b.com");
        viewModel.MessageText = "   ";

        viewModel.Send.Execute(null);
        await ViewModels.VmTestHelpers.WaitUntilAsync(() => dialog.Invocations.Count > 0);

        dialog.Verify(
            d => d.ShowAsync(It.IsAny<string>(), AppStrings.ReviewMessageRequired),
            Times.Once);
    }

    [Theory]
    [InlineData("a@b.com", "")]
    [InlineData("", "+123")]
    [InlineData("", "")]
    [InlineData("a@b.com", "+123")]
    public void ResolveChannel_AlwaysUsesEmail(string email, string sms)
    {
        var settings = new AppSettings
        {
            ReviewEmailAddress = email,
            ReviewSmsRecipient = sms
        };

        Assert.Equal(FeedbackChannel.Email, FormViewModel.ResolveChannel(settings));
    }

    private static FormViewModel CreateViewModel(IDialogService dialogService, string email = "", string sms = "",
        IEmailComposer? composer = null) =>
        new(
            dialogService,
            Options.Create(new AppSettings
            {
                ReviewEmailAddress = email,
                ReviewSmsRecipient = sms
            }),
            Mock.Of<INavigationService>(),
            composer ?? Mock.Of<IEmailComposer>());
}
