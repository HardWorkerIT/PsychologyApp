using Moq;
using PsychologyApp.Presentation.Shared.Common;
using PsychologyApp.Presentation.Entities.Audio;
using PsychologyApp.Presentation.Features.PlayMusic;
using PsychologyApp.Presentation.Pages.PlayMusic.MusicPlayer;
using PsychologyApp.Presentation.Shared.Navigation;
using Xunit;

namespace PsychologyApp.Presentation.Tests;

[Collection("Localization")]
public sealed class MusicPlayerViewModelTests
{
    public MusicPlayerViewModelTests()
    {
        AppStrings.LanguageOverride = UserPreferences.DefaultLanguage;
    }

    private static MusicPlayerViewModel CreateViewModel(Mock<IAudioPlaybackService>? playbackMock = null)
    {
        playbackMock ??= new Mock<IAudioPlaybackService>();
        playbackMock.Setup(p => p.PlayAsync(It.IsAny<string>(), It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);
        playbackMock.Setup(p => p.Duration).Returns(TimeSpan.FromMinutes(3));
        playbackMock.Setup(p => p.Position).Returns(TimeSpan.Zero);
        MusicAudioCache cache = new(new FakeAppFileSystem(Path.GetTempPath(), Path.GetTempPath()));
        return new MusicPlayerViewModel(
            Mock.Of<INavigationService>(),
            Microsoft.Extensions.Logging.Abstractions.NullLogger<MusicPlayerViewModel>.Instance,
            playbackMock.Object,
            new MusicPlaylistPresenter(cache),
            new MusicPlaybackPresenter(
                Microsoft.Extensions.Logging.Abstractions.NullLogger<MusicPlaybackPresenter>.Instance,
                new MusicPlaylistPresenter(cache)),
            cache);
    }

    [Fact]
    public void InitializePlaylist_LoadsVerifiedPrayersImmediately()
    {
        MusicPlayerViewModel viewModel = CreateViewModel();

        Assert.True(viewModel.IsDone);
        Assert.Equal(5, viewModel.AllItems.Count);
        Assert.Equal(5, viewModel.FilteredItems.Count);
        Assert.Equal(4, viewModel.CategoryFilters.Count);
    }

    [Fact]
    public void SearchText_FiltersPrayerList()
    {
        MusicPlayerViewModel viewModel = CreateViewModel();

        viewModel.SearchText = AppStrings.CleanerPsalm50;

        Assert.Single(viewModel.FilteredItems);
        Assert.Equal(AppStrings.CleanerPsalm50, viewModel.FilteredItems[0].Name);
    }

    [Fact]
    public void SelectCategory_FiltersByCategory()
    {
        MusicPlayerViewModel viewModel = CreateViewModel();

        viewModel.SelectCategoryCommand.Execute(AppStrings.CleanerCategoryCore);

        Assert.Equal(3, viewModel.FilteredItems.Count);
        Assert.All(viewModel.FilteredItems, item => Assert.Equal(AppStrings.CleanerCategoryCore, item.Category));
    }

    [Fact]
    public async Task Playback_controls_remain_paused_when_the_player_denies_audio_focus()
    {
        Mock<IAudioPlaybackService> playback = new();
        playback.Setup(p => p.PlayAsync(It.IsAny<string>(), It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);
        playback.Setup(p => p.ResumeAsync(It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);
        MusicPlaybackPresenter presenter = new(
            Microsoft.Extensions.Logging.Abstractions.NullLogger<MusicPlaybackPresenter>.Instance,
            new MusicPlaylistPresenter(TestMusicCache.Create()));
        Audio track = CreateViewModel(playback).AllItems[0];

        Assert.False(await presenter.PlayTrackAsync(playback.Object, track, CancellationToken.None));
        Assert.False(await presenter.TogglePlayPauseAsync(playback.Object, isPlaying: false));
    }

    [Fact]
    public async Task PlayCommand_SetsActiveTrackAndPlaybackFlags()
    {
        Mock<IAudioPlaybackService> playback = new();
        playback.Setup(p => p.PlayAsync(It.IsAny<string>(), It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);
        MusicPlayerViewModel viewModel = CreateViewModel(playback);
        Audio track = viewModel.AllItems[0];

        track.ClickCommand?.Execute(null);
        await ViewModels.VmTestHelpers.WaitUntilAsync(() => track.IsActive);

        Assert.True(track.IsActive);
        playback.Verify(p => p.PlayAsync(track.URL!, It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task APlaybackFailureOffersToRetryTheSameTrack()
    {
        var playback = new Mock<IAudioPlaybackService>();
        var viewModel = CreateViewModel(playback);
        Audio track = viewModel.AllItems[0];
        playback.SetupSequence(service => service.PlayAsync(track.URL!, It.IsAny<CancellationToken>()))
            .ThrowsAsync(new IOException("Audio unavailable"))
            .Returns(Task.CompletedTask);
        playback.SetupGet(service => service.IsPlaying).Returns(true);

        await ViewModels.VmTestHelpers.RunAsync(Assert.IsAssignableFrom<System.Windows.Input.ICommand>(track.ClickCommand));
        Assert.True(viewModel.PlaybackFailed);
        Assert.False(viewModel.IsPlaying);

        await ViewModels.VmTestHelpers.RunAsync(viewModel.RetryPlaybackCommand);
        Assert.True(viewModel.IsPlaying);
        Assert.False(viewModel.PlaybackFailed);
        playback.Verify(service => service.PlayAsync(track.URL!, It.IsAny<CancellationToken>()), Times.Exactly(2));
    }

    [Fact]
    public async Task Leaving_music_cancels_a_pending_track_without_restoring_playback_state()
    {
        Mock<IAudioPlaybackService> playback = new();
        MusicPlayerViewModel viewModel = CreateViewModel(playback);
        TaskCompletionSource buffering = new(TaskCreationOptions.RunContinuationsAsynchronously);
        CancellationToken playbackToken = default;
        playback.Setup(p => p.PlayAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .Returns((string _, CancellationToken cancellationToken) =>
            {
                playbackToken = cancellationToken;
                return buffering.Task.WaitAsync(cancellationToken);
            });
        Audio track = viewModel.AllItems[0];
        System.Windows.Input.ICommand play = Assert.IsAssignableFrom<System.Windows.Input.ICommand>(track.ClickCommand);
        TaskCompletionSource commandFinished = new(TaskCreationOptions.RunContinuationsAsynchronously);
        play.CanExecuteChanged += (_, _) =>
        {
            if (play.CanExecute(null))
            {
                commandFinished.TrySetResult();
            }
        };

        play.Execute(null);
        Assert.True(viewModel.IsBuffering);
        viewModel.OnPageLeaving();
        buffering.SetResult();
        await commandFinished.Task.WaitAsync(TimeSpan.FromSeconds(5));

        Assert.True(playbackToken.IsCancellationRequested);
        Assert.False(viewModel.IsBuffering);
        Assert.False(viewModel.IsPlaying);
    }
}
