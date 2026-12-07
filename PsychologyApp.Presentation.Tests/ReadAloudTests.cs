using Moq;
using PsychologyApp.Presentation.Shared.Common.Infrastructure;
using Xunit;

namespace PsychologyApp.Presentation.Tests;

public sealed class ReadAloudTests
{
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task StoppingDuringSpeechSetupCancelsTheOperation(bool stopFromScreen)
    {
        string[] parts = ["Article text"];
        TaskCompletionSource setup = new(TaskCreationOptions.RunContinuationsAsynchronously);
        Mock<IReadAloudSpeech> speech = new();
        speech.Setup(engine => engine.SpeakAsync(parts, It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .Returns((IReadOnlyList<string> _, string _, CancellationToken token) => setup.Task.WaitAsync(token));
        ReadAloud reader = new(speech.Object);

        Task playback = reader.ToggleAsync(parts);
        Assert.True(reader.IsSpeaking);

        if (stopFromScreen)
        {
            reader.Stop();
        }
        else
        {
            await reader.ToggleAsync(parts);
        }

        await playback.WaitAsync(TimeSpan.FromSeconds(3));
        Assert.False(setup.Task.IsCompleted);
        Assert.False(reader.IsSpeaking);
        Assert.False(reader.HasError);
        speech.Verify(engine => engine.SpeakAsync(parts, It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task ALateFailureFromStoppedSpeechDoesNotShowAnErrorInTheNextSession()
    {
        TaskCompletionSource previous = new(TaskCreationOptions.RunContinuationsAsynchronously);
        TaskCompletionSource next = new(TaskCreationOptions.RunContinuationsAsynchronously);
        Mock<IReadAloudSpeech> speech = new();
        speech.SetupSequence(engine => engine.SpeakAsync(It.IsAny<IReadOnlyList<string>>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .Returns(previous.Task)
            .Returns(next.Task);
        ReadAloud reader = new(speech.Object);

        Task stoppedPlayback = reader.ToggleAsync(["First article"]);
        reader.Stop();
        Task currentPlayback = reader.ToggleAsync(["Next article"]);
        previous.SetException(new InvalidOperationException("The stopped speech engine failed."));
        await stoppedPlayback.WaitAsync(TimeSpan.FromSeconds(3));

        Assert.True(reader.IsSpeaking);
        Assert.False(reader.HasError);
        next.SetResult();
        await currentPlayback.WaitAsync(TimeSpan.FromSeconds(3));
        Assert.False(reader.IsSpeaking);
    }

    [Fact]
    public async Task AFailureInTheActiveSessionShowsTheUnavailableState()
    {
        Mock<IReadAloudSpeech> speech = new();
        speech.Setup(engine => engine.SpeakAsync(It.IsAny<IReadOnlyList<string>>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("No speech engine."));
        ReadAloud reader = new(speech.Object);

        await reader.ToggleAsync(["Article text"]);

        Assert.False(reader.IsSpeaking);
        Assert.True(reader.HasError);
    }
}
