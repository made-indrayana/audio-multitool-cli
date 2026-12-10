using AudioMultitool.Core.Jobs;

namespace AudioMultitool.Core.Tests;

public class AudioPairingTests
{
    [Fact]
    public void PairsByMatchingNameFirst()
    {
        var result = AudioPairing.Pair(["/v/B.mp4", "/v/A.mp4"], ["/a/a.wav", "/a/b.wav"]);

        Assert.Equal([("/v/A.mp4", "/a/a.wav"), ("/v/B.mp4", "/a/b.wav")], result.Pairs);
        Assert.Empty(result.UnpairedVideos);
        Assert.Empty(result.UnpairedAudios);
    }

    [Fact]
    public void PairsLeftoversInNameOrderWhenCountsMatch()
    {
        var result = AudioPairing.Pair(["/v/shot2.mp4", "/v/intro.mp4", "/v/shot1.mp4"], ["/a/mix2.wav", "/a/intro.wav", "/a/mix1.wav"]);

        Assert.Equal(
            [("/v/intro.mp4", "/a/intro.wav"), ("/v/shot1.mp4", "/a/mix1.wav"), ("/v/shot2.mp4", "/a/mix2.wav")],
            result.Pairs);
    }

    [Fact]
    public void LeavesLeftoversUnpairedWhenCountsDiffer()
    {
        var result = AudioPairing.Pair(["/v/a.mp4", "/v/x.mp4", "/v/y.mp4"], ["/a/a.wav", "/a/z.wav"]);

        Assert.Equal([("/v/a.mp4", "/a/a.wav")], result.Pairs);
        Assert.Equal(["/v/x.mp4", "/v/y.mp4"], result.UnpairedVideos);
        Assert.Equal(["/a/z.wav"], result.UnpairedAudios);
    }
}
