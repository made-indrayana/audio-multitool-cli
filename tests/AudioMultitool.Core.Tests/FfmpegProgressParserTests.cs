using AudioMultitool.Core.Ffmpeg;

namespace AudioMultitool.Core.Tests;

public class FfmpegProgressParserTests
{
    [Fact]
    public void ReportsFractionFromDurationAndOutTime()
    {
        var parser = new FfmpegProgressParser();
        parser.ReadStderrLine("Input #0, mov,mp4,m4a,3gp,3g2,mj2, from 'clip.mp4':");
        parser.ReadStderrLine("  Duration: 00:01:40.00, start: 0.000000, bitrate: 1205 kb/s");
        parser.ReadStderrLine("  Duration: 00:00:01.00, start: 0.000000"); // later lines are ignored

        Assert.Null(parser.ReadProgressLine("frame=100"));
        Assert.Null(parser.ReadProgressLine("out_time_us=25000000"));
        var snapshot = parser.ReadProgressLine("progress=continue");

        Assert.NotNull(snapshot);
        Assert.Equal(TimeSpan.FromSeconds(100), snapshot.Duration);
        Assert.Equal(TimeSpan.FromSeconds(25), snapshot.Position);
        Assert.Equal(0.25, snapshot.Fraction!.Value, 3);
        Assert.False(snapshot.Finished);
    }

    [Fact]
    public void EndIsAlwaysComplete()
    {
        var parser = new FfmpegProgressParser();
        parser.ReadProgressLine("out_time_ms=1000");
        var snapshot = parser.ReadProgressLine("progress=end");

        Assert.True(snapshot!.Finished);
        Assert.Equal(1.0, snapshot.Fraction);
    }

    [Fact]
    public void UnknownDurationGivesNoFraction()
    {
        var parser = new FfmpegProgressParser();
        parser.ReadProgressLine("out_time_us=N/A");
        var snapshot = parser.ReadProgressLine("progress=continue");

        Assert.Null(snapshot!.Fraction);
        Assert.Equal(TimeSpan.Zero, snapshot.Position);
    }
}
