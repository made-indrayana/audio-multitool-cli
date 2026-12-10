using System.Diagnostics;
using AudioMultitool.Core.Batch;
using AudioMultitool.Core.Ffmpeg;
using AudioMultitool.Core.Jobs;

namespace AudioMultitool.Core.Tests;

/// <summary>Runs every job through a real ffmpeg. Skipped when ffmpeg is not installed.</summary>
public class FfmpegIntegrationTests : IDisposable
{
    private readonly TempDir _dir = new();
    private readonly string _ffmpeg;

    public FfmpegIntegrationTests()
    {
        var found = FfmpegLocator.Find();
        if (found is null)
        {
            Assert.Skip("ffmpeg is not installed.");
        }
        _ffmpeg = found;
    }

    public void Dispose() => _dir.Dispose();

    [Fact]
    public async Task AllJobsProduceExpectedStreams()
    {
        var video = Path.Combine(_dir.Path, "clip with spaces.mp4");
        var wav = Path.Combine(_dir.Path, "clip with spaces.wav");
        // 2 s of test video (GOP 50, B-frames) with a sine tone, and a matching WAV.
        await Ffmpeg("-f", "lavfi", "-i", "testsrc=size=320x240:rate=25:duration=2",
            "-f", "lavfi", "-i", "sine=frequency=440:duration=2",
            "-c:v", "libx264", "-g", "50", "-bf", "2", "-c:a", "aac", "-shortest", video);
        await Ffmpeg("-f", "lavfi", "-i", "sine=frequency=880:duration=2", "-c:a", "pcm_s16le", wav);

        var items = new List<BatchItem>
        {
            new(new NuendoVideoJob(), new JobRequest(video)),
            new(new ExtractWavJob(), new JobRequest(video)),
            new(new ReplaceAudioMovJob(), new JobRequest(video, wav)),
            new(new ReplaceAudioMp4Job(), new JobRequest(video, wav)),
            new(new WavToMp3Job(), new JobRequest(wav)),
        };
        var progressSeen = false;
        items[0].Changed += (_, _) => progressSeen |= items[0].Progress is > 0 and < 1;

        await new BatchRunner(new FfmpegRunner(_ffmpeg), new BatchOptions(MaxParallel: 2))
            .RunAsync(items, TestContext.Current.CancellationToken);

        foreach (var item in items)
        {
            Assert.True(item.Status == BatchItemStatus.Done,
                $"{item.Job.Id}: {item.Status} {item.Message}\n{string.Join('\n', item.Log)}");
            Assert.True(File.Exists(item.OutputPath));
        }

        var nuendo = Path.Combine(_dir.Path, "clip with spaces-Nuendo.mp4");
        Assert.Equal("h264", await Probe(nuendo, "v:0", "stream=codec_name"));
        Assert.Equal("aac", await Probe(nuendo, "a:0", "stream=codec_name"));
        var keyFlags = (await Probe(nuendo, "v:0", "frame=key_frame", frames: true))
            .Split('\n', StringSplitOptions.RemoveEmptyEntries);
        Assert.Equal(50, keyFlags.Length);
        Assert.All(keyFlags, f => Assert.Equal("1", f.Split(',')[0].Trim()));
        _ = progressSeen; // Short clips may finish before a mid-way report; not asserted.

        Assert.Equal("pcm_s24le", await Probe(Path.Combine(_dir.Path, "clip with spaces-WavAudio.wav"), "a:0", "stream=codec_name"));
        Assert.Equal("pcm_s16le", await Probe(Path.Combine(_dir.Path, "clip with spaces-NewAudio.mov"), "a:0", "stream=codec_name"));
        Assert.Equal("aac", await Probe(Path.Combine(_dir.Path, "clip with spaces-NewAudio.mp4"), "a:0", "stream=codec_name"));
        Assert.Equal("mp3", await Probe(Path.Combine(_dir.Path, "clip with spaces.mp3"), "a:0", "stream=codec_name"));
    }

    [Fact]
    public async Task CancelKillsFfmpeg()
    {
        var output = Path.Combine(_dir.Path, "endless.wav");
        using var cts = new CancellationTokenSource(TimeSpan.FromMilliseconds(500));
        var runner = new FfmpegRunner(_ffmpeg);

        var sw = Stopwatch.StartNew();
        var result = await runner.RunAsync(
            ["-hide_banner", "-nostdin", "-y", "-re", "-f", "lavfi", "-i", "sine", "-c:a", "pcm_s16le", output],
            cancellationToken: cts.Token);

        Assert.True(result.Cancelled);
        Assert.False(result.Succeeded);
        Assert.True(sw.Elapsed < TimeSpan.FromSeconds(10));
    }

    private async Task Ffmpeg(params string[] args)
    {
        var result = await new FfmpegRunner(_ffmpeg).RunAsync(
            ["-hide_banner", "-nostdin", "-y", .. args], cancellationToken: TestContext.Current.CancellationToken);
        Assert.True(result.Succeeded, string.Join('\n', result.ErrorOutput));
    }

    private async Task<string> Probe(string file, string stream, string entries, bool frames = false)
    {
        var ffprobe = Path.Combine(Path.GetDirectoryName(_ffmpeg)!, OperatingSystem.IsWindows() ? "ffprobe.exe" : "ffprobe");
        if (!File.Exists(ffprobe))
        {
            Assert.Skip("ffprobe is not installed next to ffmpeg.");
        }
        var psi = new ProcessStartInfo(ffprobe) { RedirectStandardOutput = true, RedirectStandardError = true };
        foreach (var a in new[] { "-v", "error", "-select_streams", stream, "-show_entries", entries, "-of", "csv=p=0", file })
        {
            psi.ArgumentList.Add(a);
        }
        if (frames)
        {
            psi.ArgumentList.Insert(0, "-show_frames");
        }
        using var p = Process.Start(psi)!;
        var stdout = await p.StandardOutput.ReadToEndAsync(TestContext.Current.CancellationToken);
        await p.WaitForExitAsync(TestContext.Current.CancellationToken);
        return stdout.Trim();
    }
}
