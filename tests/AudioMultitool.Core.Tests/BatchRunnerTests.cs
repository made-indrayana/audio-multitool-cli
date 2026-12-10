using AudioMultitool.Core.Batch;
using AudioMultitool.Core.Ffmpeg;
using AudioMultitool.Core.Jobs;

namespace AudioMultitool.Core.Tests;

public class BatchRunnerTests
{
    private sealed class FakeRunner(Func<IReadOnlyList<string>, CancellationToken, Task<FfmpegResult>> run) : IFfmpegRunner
    {
        public List<IReadOnlyList<string>> Calls { get; } = [];

        public Task<FfmpegResult> RunAsync(IReadOnlyList<string> arguments, IProgress<FfmpegProgress>? progress = null,
            CancellationToken cancellationToken = default)
        {
            lock (Calls) Calls.Add(arguments);
            progress?.Report(new FfmpegProgress(TimeSpan.FromSeconds(1), TimeSpan.FromSeconds(2), false));
            return run(arguments, cancellationToken);
        }
    }

    private static FakeRunner Writing(int exitCode = 0) => new((args, _) =>
    {
        File.WriteAllText(args[^1], "out");
        return Task.FromResult(new FfmpegResult(exitCode, false, exitCode == 0 ? [] : ["boom"]));
    });

    [Fact]
    public async Task RunsEachWaitingItem()
    {
        using var dir = new TempDir();
        var items = new[] { dir.File("a.wav"), dir.File("b.wav") }
            .Select(f => new BatchItem(new WavToMp3Job(), new JobRequest(f))).ToList();
        var runner = Writing();

        await new BatchRunner(runner, new BatchOptions()).RunAsync(items, TestContext.Current.CancellationToken);

        Assert.All(items, i => Assert.Equal(BatchItemStatus.Done, i.Status));
        Assert.All(items, i => Assert.Equal(1.0, i.Progress));
        Assert.Equal(2, runner.Calls.Count);
        Assert.All(runner.Calls, c => Assert.Equal("-n", c[2]));
    }

    [Fact]
    public async Task SkipsExistingOutputUnlessOverwriting()
    {
        using var dir = new TempDir();
        var input = dir.File("a.wav");
        dir.File("a.mp3", "keep");

        var skipItem = new BatchItem(new WavToMp3Job(), new JobRequest(input));
        var skipRunner = Writing();
        await new BatchRunner(skipRunner, new BatchOptions(OverwriteMode.Skip)).RunAsync([skipItem], TestContext.Current.CancellationToken);
        Assert.Equal(BatchItemStatus.Skipped, skipItem.Status);
        Assert.Empty(skipRunner.Calls);

        var overwriteItem = new BatchItem(new WavToMp3Job(), new JobRequest(input));
        var overwriteRunner = Writing();
        await new BatchRunner(overwriteRunner, new BatchOptions(OverwriteMode.Overwrite)).RunAsync([overwriteItem], TestContext.Current.CancellationToken);
        Assert.Equal(BatchItemStatus.Done, overwriteItem.Status);
        Assert.Equal("-y", overwriteRunner.Calls.Single()[2]);
    }

    [Fact]
    public async Task FailureDeletesPartialOutputAndKeepsLog()
    {
        using var dir = new TempDir();
        var item = new BatchItem(new WavToMp3Job(), new JobRequest(dir.File("a.wav")));

        await new BatchRunner(Writing(exitCode: 1), new BatchOptions()).RunAsync([item], TestContext.Current.CancellationToken);

        Assert.Equal(BatchItemStatus.Failed, item.Status);
        Assert.Equal(["boom"], item.Log);
        Assert.False(File.Exists(Path.Combine(dir.Path, "a.mp3")));
    }

    [Fact]
    public async Task InvalidRequestFailsWithoutRunning()
    {
        using var dir = new TempDir();
        var item = new BatchItem(new ReplaceAudioMovJob(), new JobRequest(dir.File("a.mp4")));
        var runner = Writing();

        await new BatchRunner(runner, new BatchOptions()).RunAsync([item], TestContext.Current.CancellationToken);

        Assert.Equal(BatchItemStatus.Failed, item.Status);
        Assert.Contains("audio", item.Message);
        Assert.Empty(runner.Calls);
    }

    [Fact]
    public async Task CancelStopsRunningAndWaitingItems()
    {
        using var dir = new TempDir();
        using var cts = new CancellationTokenSource();
        var started = new TaskCompletionSource();
        var runner = new FakeRunner(async (args, ct) =>
        {
            File.WriteAllText(args[^1], "partial");
            started.TrySetResult();
            try { await Task.Delay(Timeout.Infinite, ct); }
            catch (OperationCanceledException) { }
            return new FfmpegResult(-1, true, []);
        });
        var items = Enumerable.Range(0, 3)
            .Select(i => new BatchItem(new WavToMp3Job(), new JobRequest(dir.File($"{i}.wav")))).ToList();

        var run = new BatchRunner(runner, new BatchOptions(MaxParallel: 1)).RunAsync(items, cts.Token);
        await started.Task;
        cts.Cancel();
        await run;

        Assert.All(items, i => Assert.Equal(BatchItemStatus.Cancelled, i.Status));
        Assert.Single(runner.Calls);
        Assert.False(File.Exists(Path.Combine(dir.Path, "0.mp3")));
    }

    [Fact]
    public async Task NeverRunsMoreThanMaxParallel()
    {
        using var dir = new TempDir();
        int running = 0, peak = 0;
        var runner = new FakeRunner(async (args, _) =>
        {
            var now = Interlocked.Increment(ref running);
            InterlockedMax(ref peak, now);
            await Task.Delay(30);
            Interlocked.Decrement(ref running);
            File.WriteAllText(args[^1], "out");
            return new FfmpegResult(0, false, []);
        });
        var items = Enumerable.Range(0, 8)
            .Select(i => new BatchItem(new WavToMp3Job(), new JobRequest(dir.File($"{i}.wav")))).ToList();

        await new BatchRunner(runner, new BatchOptions(MaxParallel: 3)).RunAsync(items, TestContext.Current.CancellationToken);

        Assert.InRange(peak, 1, 3);
        Assert.All(items, i => Assert.Equal(BatchItemStatus.Done, i.Status));
    }

    private static void InterlockedMax(ref int target, int value)
    {
        int current;
        while ((current = Volatile.Read(ref target)) < value &&
               Interlocked.CompareExchange(ref target, value, current) != current)
        {
        }
    }
}
