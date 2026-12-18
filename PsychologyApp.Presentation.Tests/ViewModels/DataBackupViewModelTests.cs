using Microsoft.Maui.ApplicationModel.DataTransfer;
using Microsoft.Maui.Storage;
using Moq;
using PsychologyApp.Application.ClinicalCare;
using PsychologyApp.Application.DataBackup;
using PsychologyApp.Domain.Base.Constants;
using PsychologyApp.Presentation.Features.ManageProfile;
using PsychologyApp.Presentation.Pages.ManageProfile.ProfileDataBackup;
using PsychologyApp.Presentation.Shared.Common.Infrastructure;
using PsychologyApp.Presentation.Shared.Services.Dialogs;
using PsychologyApp.Presentation.Shared.Services.Preferences;
using PsychologyApp.Presentation.Shared.Services.Security;
using PsychologyApp.Presentation.Shared.Services.Toasts;
using PsychologyApp.Presentation.Shared.UI.Overlays;
using Xunit;

namespace PsychologyApp.Presentation.Tests.ViewModels;

/// <summary>Export and import of the person's whole history, including the passphrase flow.</summary>
[Collection("StaticShims")]
public sealed class DataBackupViewModelTests : IDisposable
{
    private readonly Mock<IBackupService> _backup = new();
    private readonly Mock<ISpecialistSummaryService> _summary = new();
    private readonly Mock<IDialogService> _dialogs = new();
    private readonly Mock<IToastService> _toasts = new();
    private readonly Mock<IPersonalDataEraser> _eraser = new();
    private readonly Mock<IAppLock> _appLock = new();
    private readonly Mock<IAppPinCredentialStore> _appPinCredentialStore = new();
    private readonly string _folder = Path.Combine(Path.GetTempPath(), $"backup-vm-{Guid.NewGuid():N}");
    private readonly SharedExportFile _exportFile;
    private readonly Mock<IEmailComposer> _emailComposer = new();
    private readonly Mock<IBackupFilePicker> _backupFilePicker = new();

    public DataBackupViewModelTests()
    {
        Directory.CreateDirectory(_folder);
        FileSystem.CacheDirectory = _folder;
        Share.Shared.Clear();
        Share.FileShareError = null;
        _exportFile = new SharedExportFile(new FakeAppFileSystem(_folder, _folder), new ShimShareSheet());
        _backup.Setup(b => b.ExportAsync(It.IsAny<CancellationToken>())).ReturnsAsync("PLAIN-BACKUP");
        _backup.Setup(b => b.ExportEncryptedAsync(It.IsAny<string>(), It.IsAny<CancellationToken>())).ReturnsAsync("ENCRYPTED-BACKUP");
    }

    public void Dispose()
    {
        Share.FileShareError = null;
        Directory.Delete(_folder, recursive: true);
    }

    private DataBackupViewModel Create() =>
        new(new Mock<INavigationService>().Object, _backup.Object, _summary.Object, _toasts.Object, new MauiUserPreferencesStore(), _dialogs.Object, _eraser.Object, _appLock.Object, _appPinCredentialStore.Object, _exportFile, _emailComposer.Object, _backupFilePicker.Object);

    private static async Task<T> WaitForCancellationAsync<T>(CancellationToken cancellationToken)
    {
        await Task.Delay(Timeout.InfiniteTimeSpan, cancellationToken);
        return default!;
    }

    private void Choose(string? option) =>
        _dialogs.Setup(d => d.PickOptionWithConfirmationAsync(
                It.IsAny<string>(), It.IsAny<string>(), It.IsAny<IReadOnlyList<string>>(), It.IsAny<string>(), It.IsAny<string>()))
            .ReturnsAsync(option);

    private void Passphrases(params string?[] answers)
    {
        Queue<string?> queue = new(answers);
        _dialogs.Setup(d => d.PromptPasswordSheetAsync(It.IsAny<string?>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>()))
            .ReturnsAsync(() => queue.Count > 0 ? queue.Dequeue() : null);
    }

    private void WriteFile(string content)
    {
        string path = Path.Combine(_folder, $"picked-{Guid.NewGuid():N}.json");
        File.WriteAllText(path, content);
        SelectBackup(() => File.OpenRead(path));
    }

    private void SelectBackup(Func<Stream> open)
    {
        _backupFilePicker.Setup(picker => picker.ReadAsync(AppStrings.DataBackupImportTitle, It.IsAny<CancellationToken>()))
            .Returns(async (string _, CancellationToken token) =>
            {
                await using Stream stream = open();
                return await BackupFileReader.ReadAsync(stream, token);
            });
    }

    [Fact]
    public async Task UnreadableBackupDataShowsAnErrorAndDoesNotShareAPartialFile()
    {
        Choose(AppStrings.BackupProtectWithout);
        _backup.Setup(b => b.ExportAsync(It.IsAny<CancellationToken>()))
            .ThrowsAsync(new BackupExportDataException("Unreadable", new InvalidDataException()));

        await VmTestHelpers.RunAsync(Create().ExportBackupCommand);

        Assert.Empty(Share.Shared);
        _toasts.Verify(t => t.LongToast(AppStrings.DataBackupExportUnreadableToast, AppToastKind.Error), Times.Once);
    }

    [Fact]
    public async Task AProtectedExportAsksTwiceAndSharesTheEncryptedFile()
    {
        Choose(AppStrings.BackupProtectWith);
        Passphrases("correct horse", "correct horse");

        await VmTestHelpers.RunAsync(Create().ExportBackupCommand);

        _backup.Verify(b => b.ExportEncryptedAsync("correct horse", It.IsAny<CancellationToken>()), Times.Once);
        _backup.Verify(b => b.ExportAsync(It.IsAny<CancellationToken>()), Times.Never);
        (string _, string fileName, string content) = Assert.Single(Share.Shared);
        Assert.Contains("-protected-", fileName);
        Assert.Equal("ENCRYPTED-BACKUP", content);
    }

    [Fact]
    public async Task TheReceivingAppCanReadTheBackupAfterTheShareSheetOpens()
    {
        Choose(AppStrings.BackupProtectWithout);
        await VmTestHelpers.RunAsync(Create().ExportBackupCommand);

        string file = Assert.Single(Directory.GetFiles(_folder, "psychologyapp-backup*.json", SearchOption.AllDirectories));
        Assert.Equal("PLAIN-BACKUP", await File.ReadAllTextAsync(file));
    }

    [Fact]
    public async Task AnUnprotectedExportNeedsNoPassphrase()
    {
        Choose(AppStrings.BackupProtectWithout);

        await VmTestHelpers.RunAsync(Create().ExportBackupCommand);

        _dialogs.Verify(d => d.PromptPasswordSheetAsync(It.IsAny<string?>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>()), Times.Never);
        (string _, string fileName, string content) = Assert.Single(Share.Shared);
        Assert.DoesNotContain("protected", fileName);
        Assert.Equal("PLAIN-BACKUP", content);
    }

    [Fact]
    public async Task CancellingTheChoiceExportsNothing()
    {
        Choose(null);

        await VmTestHelpers.RunAsync(Create().ExportBackupCommand);

        Assert.Empty(Share.Shared);
        _backup.Verify(b => b.ExportAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task LeavingThePageCancelsAnActiveBackupExportWithoutSharingIt()
    {
        Choose(AppStrings.BackupProtectWithout);
        TaskCompletionSource<CancellationToken> started = new(TaskCreationOptions.RunContinuationsAsynchronously);
        _backup.Setup(b => b.ExportAsync(It.IsAny<CancellationToken>()))
            .Returns((CancellationToken token) =>
            {
                started.TrySetResult(token);
                return WaitForCancellationAsync<string>(token);
            });
        DataBackupViewModel viewModel = Create();

        viewModel.ExportBackupCommand.Execute(null);
        CancellationToken token = await started.Task.WaitAsync(TimeSpan.FromSeconds(3));
        viewModel.CancelPendingOperations();
        await VmTestHelpers.WaitUntilAsync(() => viewModel.ExportBackupCommand.CanExecute(null));

        Assert.True(token.IsCancellationRequested);
        Assert.Empty(Share.Shared);
    }

    [Fact]
    public async Task LeavingThePageCancelsSpecialistSummaryGenerationWithoutSharingIt()
    {
        TaskCompletionSource<CancellationToken> started = new(TaskCreationOptions.RunContinuationsAsynchronously);
        _summary.Setup(s => s.BuildSummaryAsync(It.IsAny<string?>(), It.IsAny<CancellationToken>()))
            .Returns((string? _, CancellationToken token) =>
            {
                started.TrySetResult(token);
                return WaitForCancellationAsync<string>(token);
            });
        DataBackupViewModel viewModel = Create();

        viewModel.ExportSummaryCommand.Execute(null);
        CancellationToken token = await started.Task.WaitAsync(TimeSpan.FromSeconds(3));
        viewModel.CancelPendingOperations();
        await VmTestHelpers.WaitUntilAsync(() => viewModel.ExportSummaryCommand.CanExecute(null));

        Assert.True(token.IsCancellationRequested);
        Assert.Empty(Share.Shared);
    }

    [Theory]
    [InlineData("short", null)]
    [InlineData("correct horse", "different one")]
    public async Task ATooShortOrMismatchedPassphraseExportsNothingAndSaysWhy(string first, string? second)
    {
        Choose(AppStrings.BackupProtectWith);
        Passphrases(first, second);

        await VmTestHelpers.RunAsync(Create().ExportBackupCommand);

        Assert.Empty(Share.Shared);
        _backup.Verify(b => b.ExportEncryptedAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Never);
        _toasts.Verify(t => t.LongToast(It.IsAny<string>(), AppToastKind.Error), Times.Once);
    }

    [Fact]
    public async Task AnExpiredExportIsRemovedButARecentOneCanStillBeRead()
    {
        Choose(AppStrings.BackupProtectWithout);
        DataBackupViewModel viewModel = Create();
        await VmTestHelpers.RunAsync(viewModel.ExportBackupCommand);
        string expired = Assert.Single(Directory.GetFiles(_folder, "*.json", SearchOption.AllDirectories));
        Directory.SetLastWriteTimeUtc(Path.GetDirectoryName(expired)!, DateTime.UtcNow.AddHours(-1));
        await VmTestHelpers.RunAsync(viewModel.ExportBackupCommand);

        _exportFile.ResumeCleanup();

        Assert.False(File.Exists(expired));
        Assert.Single(Directory.GetFiles(_folder, "*.json", SearchOption.AllDirectories));
    }

    [Fact]
    public async Task AShareFailureRemovesTheUnsentFile()
    {
        Choose(AppStrings.BackupProtectWithout);
        Share.FileShareError = new IOException("Share unavailable");
        await VmTestHelpers.RunAsync(Create().ExportBackupCommand);

        Assert.Empty(Directory.GetFiles(_folder, "*.json", SearchOption.AllDirectories));
        _toasts.Verify(t => t.LongToast(AppStrings.DataBackupExportFailedToast, AppToastKind.Error), Times.Once);
    }

    [Fact]
    public async Task ImportKeepsTheOriginalSelectedDocument()
    {
        string original = Path.Combine(_folder, "renamed-backup.json");
        await File.WriteAllTextAsync(original, "{}");
        _backup.Setup(b => b.ImportAsync("{}", It.IsAny<CancellationToken>())).ReturnsAsync(new BackupImportResult(0, 0, 0, 0, 0, false));

        SelectBackup(() => File.OpenRead(original));
        await VmTestHelpers.RunAsync(Create().ImportBackupCommand);
        _backup.Verify(b => b.ImportAsync("{}", It.IsAny<CancellationToken>()), Times.Once);
        Assert.True(File.Exists(original));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task ErrorLogAttachmentSurvivesOnlyASuccessfulEmailHandoff(bool emailAvailable)
    {
        string original = FileSystem.AppDataDirectory;
        FileSystem.AppDataDirectory = _folder;
        _emailComposer.Setup(composer => composer.ComposeAsync(
                Constants.ReviewEmailAddress, AppStrings.ErrorLogTitle, AppStrings.ErrorLogEmailBody, It.IsAny<string?>()))
            .Returns(() => emailAvailable ? Task.CompletedTask : Task.FromException(new EmailComposerUnavailableException()));
        try
        {
            string path = AppLogFiles.ErrorLogPath(FileSystem.AppDataDirectory);
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            await File.WriteAllTextAsync(path, "Test diagnostics");
            await VmTestHelpers.RunAsync(Create().ShareErrorLogCommand);

            _emailComposer.Verify(composer => composer.ComposeAsync(
                Constants.ReviewEmailAddress, AppStrings.ErrorLogTitle, AppStrings.ErrorLogEmailBody, It.IsAny<string?>()), Times.Once);
            string attachmentPath = Assert.IsType<string>(Assert.Single(_emailComposer.Invocations).Arguments[3]);
            if (emailAvailable)
            {
                Assert.Equal("Test diagnostics", await File.ReadAllTextAsync(attachmentPath));
            }
            else
            {
                Assert.False(File.Exists(attachmentPath));
                _toasts.Verify(toasts => toasts.LongToast(AppStrings.ReviewEmailNotSupported, AppToastKind.Error), Times.Once);
            }
        }
        finally
        {
            FileSystem.AppDataDirectory = original;
        }
    }

    [Fact]
    public async Task APlainBackupIsImportedWithoutAskingForAPassphrase()
    {
        WriteFile("{}");
        _backup.Setup(b => b.IsEncrypted(It.IsAny<string>())).Returns(false);
        _backup.Setup(b => b.ImportAsync("{}", It.IsAny<CancellationToken>())).ReturnsAsync(new BackupImportResult(1, 2, 3, 4, 5, false));

        await VmTestHelpers.RunAsync(Create().ImportBackupCommand);

        _backup.Verify(b => b.ImportAsync("{}", It.IsAny<CancellationToken>()), Times.Once);
        _dialogs.Verify(d => d.PromptPasswordSheetAsync(It.IsAny<string?>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>()), Times.Never);
        _toasts.Verify(t => t.LongToast(It.IsAny<string>(), AppToastKind.Info), Times.Once);
    }

    [Fact]
    public async Task ImportNamesBothSectionsWhenLocalCopiesWereKept()
    {
        WriteFile("{}");
        _backup.Setup(b => b.ImportAsync("{}", It.IsAny<CancellationToken>())).ReturnsAsync(
            new BackupImportResult(0, 0, 0, 0, 0, false) { ExposurePlanKeptLocal = true, ReadingKeptLocal = true });

        await VmTestHelpers.RunAsync(Create().ImportBackupCommand);

        _dialogs.Verify(dialogs => dialogs.ShowAsync(
            AppStrings.DataBackupImportTitle,
            It.Is<string>(message => message.Contains(AppStrings.DataBackupKeptLocalExposure, StringComparison.Ordinal)
                && message.Contains(AppStrings.DataBackupKeptLocalReading, StringComparison.Ordinal))), Times.Once);
    }

    [Fact]
    public async Task CancellationAfterImportCommitsStillReportsWhatWasRestored()
    {
        WriteFile("{}");
        DataBackupViewModel viewModel = Create();
        _backup.Setup(b => b.ImportAsync("{}", It.IsAny<CancellationToken>()))
            .Callback(viewModel.CancelPendingOperations)
            .ReturnsAsync(new BackupImportResult(1, 2, 3, 4, 5, false));

        await VmTestHelpers.RunAsync(viewModel.ImportBackupCommand);

        _toasts.Verify(t => t.LongToast(AppStrings.DataBackupImportedToast(1, 2, 7, 5, 0), AppToastKind.Info), Times.Once);
    }

    [Fact]
    public async Task ABackupFromADocumentProviderIsImportedWithoutAFilePath()
    {
        SelectBackup(() => new NonSeekableBackupStream([0xEF, 0xBB, 0xBF, (byte)'{', (byte)'}']));
        _backup.Setup(b => b.ImportAsync("{}", It.IsAny<CancellationToken>())).ReturnsAsync(new BackupImportResult(1, 0, 0, 0, 0, false));

        await VmTestHelpers.RunAsync(Create().ImportBackupCommand);

        _backup.Verify(b => b.ImportAsync("{}", It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task AnInvalidUtf8BackupWithABomIsRejectedBeforeImport()
    {
        SelectBackup(() => new NonSeekableBackupStream([0xEF, 0xBB, 0xBF, 0xFF]));

        await VmTestHelpers.RunAsync(Create().ImportBackupCommand);

        _backup.Verify(b => b.IsEncrypted(It.IsAny<string>()), Times.Never);
        _backup.Verify(b => b.ImportAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Never);
        _toasts.Verify(t => t.LongToast(AppStrings.DataBackupImportFailedToast, AppToastKind.Error), Times.Once);
    }

    private sealed class NonSeekableBackupStream(byte[] content) : MemoryStream(content)
    {
        public override bool CanSeek => false;

        public override long Length => throw new NotSupportedException();
    }

    [Fact]
    public async Task AnUnreadableSelectedFileDoesNotReportARollback()
    {
        SelectBackup(() => File.OpenRead(Path.Combine(_folder, "unavailable.json")));

        await VmTestHelpers.RunAsync(Create().ImportBackupCommand);

        _backup.Verify(b => b.ImportAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Never);
        _toasts.Verify(t => t.LongToast(AppStrings.DataBackupImportFailedToast, AppToastKind.Error), Times.Once);
    }

    [Fact]
    public async Task AProtectedBackupAllowsThreeTriesAtThePassphrase()
    {
        WriteFile("ENC");
        _backup.Setup(b => b.IsEncrypted("ENC")).Returns(true);
        _backup.Setup(b => b.ImportEncryptedAsync("ENC", It.IsAny<string>(), It.IsAny<CancellationToken>())).ThrowsAsync(new BackupPassphraseException("wrong"));
        Passphrases("bad one", "bad two", "bad three", "bad four");

        await VmTestHelpers.RunAsync(Create().ImportBackupCommand);

        _backup.Verify(b => b.ImportEncryptedAsync("ENC", It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Exactly(3));
        _toasts.Verify(t => t.ShortToast(AppStrings.BackupPassphraseWrongToast, AppToastKind.Error), Times.Exactly(3));
    }

    [Fact]
    public async Task TheRightPassphraseAfterAWrongOneImports()
    {
        WriteFile("ENC");
        _backup.Setup(b => b.IsEncrypted("ENC")).Returns(true);
        _backup.Setup(b => b.ImportEncryptedAsync("ENC", "wrong", It.IsAny<CancellationToken>())).ThrowsAsync(new BackupPassphraseException("wrong"));
        _backup.Setup(b => b.ImportEncryptedAsync("ENC", "right", It.IsAny<CancellationToken>())).ReturnsAsync(new BackupImportResult(1, 0, 0, 0, 0, false));
        Passphrases("wrong", "right");

        await VmTestHelpers.RunAsync(Create().ImportBackupCommand);

        _backup.Verify(b => b.ImportEncryptedAsync("ENC", "right", It.IsAny<CancellationToken>()), Times.Once);
        _toasts.Verify(t => t.LongToast(It.IsAny<string>(), AppToastKind.Info), Times.Once);
    }

    [Fact]
    public async Task CancellingThePassphrasePromptImportsNothing()
    {
        WriteFile("ENC");
        _backup.Setup(b => b.IsEncrypted("ENC")).Returns(true);
        Passphrases((string?)null);

        await VmTestHelpers.RunAsync(Create().ImportBackupCommand);

        _backup.Verify(b => b.ImportEncryptedAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task CancellingTheFilePickerDoesNothing()
    {
        _backupFilePicker.Setup(picker => picker.ReadAsync(AppStrings.DataBackupImportTitle, It.IsAny<CancellationToken>()))
            .ReturnsAsync((string?)null);

        await VmTestHelpers.RunAsync(Create().ImportBackupCommand);

        _backupFilePicker.Verify(picker => picker.ReadAsync(AppStrings.DataBackupImportTitle, It.IsAny<CancellationToken>()), Times.Once);
        _backup.Verify(b => b.ImportAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Never);
        _toasts.Verify(t => t.LongToast(It.IsAny<string>(), It.IsAny<AppToastKind>()), Times.Never);
    }

    [Fact]
    public async Task LeavingDuringFileSelectionCancelsThePickerWithoutImporting()
    {
        DataBackupViewModel viewModel = Create();
        _backupFilePicker.Setup(picker => picker.ReadAsync(AppStrings.DataBackupImportTitle, It.IsAny<CancellationToken>()))
            .Returns((string _, CancellationToken token) =>
            {
                viewModel.CancelPendingOperations();
                return WaitForCancellationAsync<string?>(token);
            });

        await VmTestHelpers.RunAsync(viewModel.ImportBackupCommand);

        _backupFilePicker.Verify(picker => picker.ReadAsync(AppStrings.DataBackupImportTitle, It.IsAny<CancellationToken>()), Times.Once);
        _backup.Verify(b => b.ImportAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Never);
        _toasts.Verify(t => t.LongToast(It.IsAny<string>(), It.IsAny<AppToastKind>()), Times.Never);
    }

    [Fact]
    public async Task AnUnreadableFileAndAFailedImportAreReportedDifferently()
    {
        WriteFile("junk");
        _backup.Setup(b => b.IsEncrypted(It.IsAny<string>())).Returns(false);
        _backup.SetupSequence(b => b.ImportAsync("junk", It.IsAny<CancellationToken>()))
            .ThrowsAsync(new BackupFormatException("not a backup"))
            .ThrowsAsync(new InvalidOperationException("rolled back"));
        DataBackupViewModel viewModel = Create();

        await VmTestHelpers.RunAsync(viewModel.ImportBackupCommand);
        await VmTestHelpers.RunAsync(viewModel.ImportBackupCommand);

        _toasts.Verify(t => t.LongToast(AppStrings.DataBackupImportFailedToast, AppToastKind.Error), Times.Once);
        _toasts.Verify(t => t.LongToast(AppStrings.DataBackupImportRolledBackToast, AppToastKind.Error), Times.Once);
    }

    private void Answers(params bool[] answers)
    {
        Queue<bool> queue = new(answers);
        _dialogs.Setup(d => d.AskSheetAsync(It.IsAny<string?>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<bool>()))
            .ReturnsAsync(() => queue.Count > 0 && queue.Dequeue());
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true, false)]
    public async Task NothingIsDeletedUnlessBothQuestionsAreAnsweredYes(params bool[] answers)
    {
        Answers(answers);

        await VmTestHelpers.RunAsync(Create().EraseAllCommand);

        _eraser.Verify(e => e.EraseAllAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task TwoYesesDeleteEverything()
    {
        Answers(true, true);

        await VmTestHelpers.RunAsync(Create().EraseAllCommand);

        _eraser.Verify(e => e.EraseAllAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task LeavingThePageBeforeTheFinalConfirmationPreventsDeletion()
    {
        DataBackupViewModel viewModel = Create();
        Answers(true);
        _dialogs.Setup(d => d.AskSheetAsync(AppStrings.DataEraseFinalTitle, It.IsAny<string>(),
                It.IsAny<string>(), It.IsAny<string>(), true))
            .Callback(viewModel.CancelPendingOperations)
            .ReturnsAsync(true);

        await VmTestHelpers.RunAsync(viewModel.EraseAllCommand);

        _eraser.Verify(e => e.EraseAllAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task AFailedDeletionIsSaidOutLoud()
    {
        Answers(true, true);
        _eraser.Setup(e => e.EraseAllAsync(It.IsAny<CancellationToken>())).ThrowsAsync(new IOException("disk"));

        await VmTestHelpers.RunAsync(Create().EraseAllCommand);

        _toasts.Verify(t => t.LongToast(AppStrings.DataEraseFailedToast, AppToastKind.Error), Times.Once);
    }

    [Fact]
    public async Task PartialDeletionTellsTheUserTheirRecordsWereDeleted()
    {
        Answers(true, true);
        _eraser.Setup(e => e.EraseAllAsync(It.IsAny<CancellationToken>()))
            .ThrowsAsync(new PersonalDataEraseIncompleteException(new IOException("cache")));

        await VmTestHelpers.RunAsync(Create().EraseAllCommand);

        _toasts.Verify(t => t.LongToast(AppStrings.DataEraseIncompleteToast, AppToastKind.Error), Times.Once);
    }

    [Fact]
    public async Task WithoutAScreenLockOnThePhoneTheSwitchExplainsAndStaysOff()
    {
        _appLock.SetupGet(l => l.Availability).Returns(DeviceUnlockAvailability.NoScreenLock);
        DataBackupViewModel viewModel = Create();

        viewModel.AppLockEnabled = true;
        await VmTestHelpers.WaitUntilAsync(() => _dialogs.Invocations.Count > 0);

        _dialogs.Verify(d => d.ShowAsync(It.IsAny<string?>(), AppStrings.AppLockNoScreenLock), Times.Once);
        _appLock.Verify(l => l.TryEnableAsync(), Times.Never);
        Assert.False(viewModel.AppLockEnabled);
    }

    [Fact]
    public async Task TurningTheLockOnGoesThroughThePhonesUnlock()
    {
        _appLock.SetupGet(l => l.Availability).Returns(DeviceUnlockAvailability.Available);
        _appLock.Setup(l => l.TryEnableAsync()).ReturnsAsync(true);
        DataBackupViewModel viewModel = Create();

        viewModel.AppLockEnabled = true;
        await VmTestHelpers.WaitUntilAsync(() => _appLock.Invocations.Any(i => i.Method.Name == nameof(IAppLock.TryEnableAsync)));

        _appLock.Verify(l => l.TryEnableAsync(), Times.Once);
    }

    [Fact]
    public async Task ChangingTheAppPinUsesThePinPromptForEachStepAndSavesTheConfirmedPin()
    {
        _appLock.SetupGet(l => l.IsEnabled).Returns(true);
        _appPinCredentialStore.Setup(store => store.VerifyPinAsync("123456"))
            .ReturnsAsync(new AppPinVerificationResult(true, TimeSpan.Zero));
        _dialogs.SetupSequence(d => d.PromptPinSheetAsync(AppStrings.AppLockChangePin,
                It.IsAny<string>(), AppStrings.AppLockPinPrompt, It.IsAny<string>(), AppStrings.Cancel))
            .ReturnsAsync("123456")
            .ReturnsAsync("654321")
            .ReturnsAsync("654321");

        await VmTestHelpers.RunAsync(Create().ChangeAppPinCommand);

        _dialogs.Verify(d => d.PromptPinSheetAsync(AppStrings.AppLockChangePin,
            It.IsAny<string>(), AppStrings.AppLockPinPrompt, It.IsAny<string>(), AppStrings.Cancel), Times.Exactly(3));
        _dialogs.Verify(d => d.PromptPasswordSheetAsync(
            It.IsAny<string?>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>()), Times.Never);
        _appPinCredentialStore.Verify(store => store.SetPinAsync("654321"), Times.Once);
    }

    [Fact]
    public void TheSwitchIsHiddenWhereThePhoneCannotShowTheSystemPrompt()
    {
        _appLock.SetupGet(l => l.Availability).Returns(DeviceUnlockAvailability.Unsupported);

        Assert.False(Create().IsAppLockOffered);
    }
}
