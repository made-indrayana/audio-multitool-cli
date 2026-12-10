using AudioMultitool.Core.Jobs;

namespace AudioMultitool.Core.Tests;

public class JobArgumentTests
{
    private static readonly string Dir = Path.Combine(Path.GetTempPath(), "media folder");

    private static string In(string name) => Path.Combine(Dir, name);

    [Fact]
    public void NuendoVideo_IsAllIntraH264WithCopiedAudio()
    {
        var result = new NuendoVideoJob().Build(new JobRequest(In("Scene 01.mp4")));

        Assert.Equal(In("Scene 01-Nuendo.mp4"), result.OutputPath);
        Assert.Equal(
            ["-i", In("Scene 01.mp4"), "-c:v", "libx264", "-preset", "veryfast", "-g", "1", "-bf", "0", "-crf", "18",
             "-c:a", "copy", In("Scene 01-Nuendo.mp4")],
            result.Arguments);
    }

    [Fact]
    public void ExtractWav_MatchesOriginalCommand()
    {
        var result = new ExtractWavJob().Build(new JobRequest(In("clip.mov")));

        Assert.Equal(In("clip-WavAudio.wav"), result.OutputPath);
        Assert.Equal(["-i", In("clip.mov"), "-vn", "-c:a", "pcm_s24le", In("clip-WavAudio.wav")], result.Arguments);
    }

    [Fact]
    public void ReplaceAudioMov_MatchesOriginalCommand()
    {
        var result = new ReplaceAudioMovJob().Build(new JobRequest(In("clip.mp4"), In("mix.wav")));

        Assert.Equal(In("clip-NewAudio.mov"), result.OutputPath);
        Assert.Equal(
            ["-i", In("clip.mp4"), "-i", In("mix.wav"), "-map", "0:v:0", "-map", "1:a:0", "-c:v", "copy", "-c:a", "copy",
             In("clip-NewAudio.mov")],
            result.Arguments);
    }

    [Fact]
    public void ReplaceAudioMp4_MatchesOriginalCommand()
    {
        var result = new ReplaceAudioMp4Job().Build(new JobRequest(In("clip.mov"), In("mix.flac")));

        Assert.Equal(In("clip-NewAudio.mp4"), result.OutputPath);
        Assert.Equal(
            ["-i", In("clip.mov"), "-i", In("mix.flac"), "-map", "0:v:0", "-map", "1:a:0", "-c:v", "copy", "-c:a", "aac",
             In("clip-NewAudio.mp4")],
            result.Arguments);
    }

    [Fact]
    public void WavToMp3_MatchesOriginalCommand()
    {
        var result = new WavToMp3Job().Build(new JobRequest(In("song.wav")));

        Assert.Equal(In("song.mp3"), result.OutputPath);
        Assert.Equal(["-i", In("song.wav"), "-c:a", "libmp3lame", "-q:a", "2", In("song.mp3")], result.Arguments);
    }

    [Fact]
    public void OutputDirectory_IsUsedWhenGiven()
    {
        var outDir = Path.Combine(Path.GetTempPath(), "renders");
        var result = new ExtractWavJob().Build(new JobRequest(In("clip.mov"), OutputDirectory: outDir));

        Assert.Equal(Path.Combine(outDir, "clip-WavAudio.wav"), result.OutputPath);
        Assert.Equal(result.OutputPath, result.Arguments[^1]);
    }

    [Fact]
    public void WrongInputType_IsRejected()
    {
        Assert.Throws<ArgumentException>(() => new ExtractWavJob().Build(new JobRequest(In("song.wav"))));
        Assert.Throws<ArgumentException>(() => new WavToMp3Job().Build(new JobRequest(In("clip.mp4"))));
    }

    [Fact]
    public void ReplaceAudio_RequiresSuitableAudio()
    {
        Assert.Throws<ArgumentException>(() => new ReplaceAudioMovJob().Build(new JobRequest(In("clip.mp4"))));
        // MOV job stream-copies audio, so only PCM is accepted.
        Assert.Throws<ArgumentException>(() => new ReplaceAudioMovJob().Build(new JobRequest(In("clip.mp4"), In("mix.mp3"))));
        Assert.Throws<ArgumentException>(() => new ExtractWavJob().Build(new JobRequest(In("clip.mp4"), In("mix.wav"))));
    }

    [Fact]
    public void Catalog_HasFiveJobsInMenuOrderWithUniqueIds()
    {
        Assert.Equal(
            ["nuendo-video", "extract-wav", "replace-audio-mov", "replace-audio-mp4", "wav-to-mp3"],
            JobCatalog.All.Select(j => j.Id));
        Assert.Same(JobCatalog.All[2], JobCatalog.FindById("REPLACE-AUDIO-MOV"));
        Assert.Null(JobCatalog.FindById("nope"));
    }
}
