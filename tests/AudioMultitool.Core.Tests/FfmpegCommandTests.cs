using AudioMultitool.Core.Ffmpeg;
using AudioMultitool.Core.Jobs;

namespace AudioMultitool.Core.Tests;

public class FfmpegCommandTests
{
    [Theory]
    [InlineData(OverwriteMode.Overwrite, "-y")]
    [InlineData(OverwriteMode.Skip, "-n")]
    public void AddsGlobalOptionsBeforeJobArguments(OverwriteMode mode, string flag)
    {
        var invocation = new FfmpegInvocation(["-i", "in.wav", "out.mp3"], "out.mp3");

        Assert.Equal(
            ["-hide_banner", "-nostdin", flag, "-progress", "pipe:1", "-nostats", "-i", "in.wav", "out.mp3"],
            FfmpegCommand.Compose(invocation, mode));
    }
}
