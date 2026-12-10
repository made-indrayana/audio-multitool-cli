using AudioMultitool.App.ViewModels;
using AudioMultitool.Core.Batch;
using AudioMultitool.Core.Ffmpeg;
using AudioMultitool.Core.Jobs;

namespace AudioMultitool.App.Tests;

public class MainViewModelTests
{
    private sealed class FakeRunner(int exitCode = 0) : IFfmpegRunner
    {
        public List<IReadOnlyList<string>> Calls { get; } = [];

        public Task<FfmpegResult> RunAsync(IReadOnlyList<string> arguments, IProgress<FfmpegProgress>? progress = null,
            CancellationToken cancellationToken = default)
        {
            Calls.Add(arguments);
            File.WriteAllText(arguments[^1], "out");
            return Task.FromResult(new FfmpegResult(exitCode, false, exitCode == 0 ? [] : ["Invalid data found"]));
        }
    }

    private static MainViewModel Create(FakeRunner? runner = null, string? ffmpeg = "/fake/ffmpeg") =>
        new(ffmpeg, a => a(), _ => runner ?? new FakeRunner());

    [Fact]
    public void AddsAcceptedFilesAndReportsTheRest()
    {
        using var dir = new TempDir();
        var vm = Create();
        vm.SelectedJob = vm.Jobs.OfType<ExtractWavJob>().Single();

        vm.AddPaths([dir.File("a.mp4"), dir.File("b.mov"), dir.File("notes.txt"), dir.File("song.wav")]);

        Assert.Equal(["a.mp4", "b.mov"], vm.Items.Select(i => i.FileName));
        Assert.Equal("Added 2 items. Left out: 2 files this job can't use.", vm.Notice);
        Assert.Equal("2 files", vm.Summary);
    }

    [Fact]
    public void ExpandsFoldersAndSkipsDuplicates()
    {
        using var dir = new TempDir();
        dir.File("shoot/day1/a.mp4");
        dir.File("shoot/day2/b.mp4");
        var vm = Create();

        vm.AddPaths([Path.Combine(dir.Path, "shoot")]);
        vm.AddPaths([$"\"{Path.Combine(dir.Path, "shoot", "day1", "a.mp4")}\""]);

        Assert.Equal(["a.mp4", "b.mp4"], vm.Items.Select(i => i.FileName));
        Assert.Null(vm.Notice);
    }

    [Fact]
    public void PairsVideosWithAudioForReplaceJobs()
    {
        using var dir = new TempDir();
        var vm = Create();
        vm.SelectedJob = vm.Jobs.OfType<ReplaceAudioMovJob>().Single();

        vm.AddPaths([dir.File("Scene1.mp4"), dir.File("Scene1.wav"), dir.File("Scene2.mp4"), dir.File("Scene2.wav"),
            dir.File("Extra.mp4"), dir.File("Other.mp3"), dir.File("x.wav")]);

        // Extra.mp4 and x.wav are left over one-to-one, so they pair by order; Other.mp3 is not PCM.
        Assert.Equal(["Extra.mp4  +  x.wav", "Scene1.mp4  +  Scene1.wav", "Scene2.mp4  +  Scene2.wav"],
            vm.Items.Select(i => i.FileName).Order());
        Assert.Equal("Added 3 items. Left out: 1 file this job can't use.", vm.Notice);
        Assert.Contains(vm.Items, i => i.OutputName == "→ Scene1-NewAudio.mov");
    }

    [Fact]
    public void ReportsUnpairedFiles()
    {
        using var dir = new TempDir();
        var vm = Create();
        vm.SelectedJob = vm.Jobs.OfType<ReplaceAudioMp4Job>().Single();

        vm.AddPaths([dir.File("a.mp4"), dir.File("b.mp4"), dir.File("a.wav")]);

        Assert.Single(vm.Items);
        Assert.Equal("Added 1 item. Left out: 1 video without a matching audio file.", vm.Notice);
    }

    [Fact]
    public void ChangingJobClearsQueue()
    {
        using var dir = new TempDir();
        var vm = Create();
        vm.AddPaths([dir.File("a.mp4")]);

        vm.SelectedJob = vm.Jobs[1];

        Assert.True(vm.IsEmpty);
    }

    [Fact]
    public async Task StartRunsEachFileAndUpdatesStatus()
    {
        using var dir = new TempDir();
        var runner = new FakeRunner();
        var vm = Create(runner);
        vm.AddPaths([dir.File("a.mp4"), dir.File("b.mp4")]);
        Assert.True(vm.StartCommand.CanExecute(null));

        await vm.StartAsync();

        Assert.Equal(2, runner.Calls.Count);
        Assert.All(vm.Items, i => Assert.Equal(BatchItemStatus.Done, i.Status));
        Assert.Equal("2 files · 2 done", vm.Summary);
        Assert.False(vm.IsRunning);
        Assert.False(vm.StartCommand.CanExecute(null));
    }

    [Fact]
    public async Task FailedItemShowsFfmpegError()
    {
        using var dir = new TempDir();
        var vm = Create(new FakeRunner(exitCode: 1));
        vm.AddPaths([dir.File("a.mp4")]);

        await vm.StartAsync();

        var item = Assert.Single(vm.Items);
        Assert.True(item.IsFailed);
        Assert.Equal("ffmpeg exited with code 1. Invalid data found", item.Message);
        Assert.Equal("1 file · 1 failed", vm.Summary);
    }

    [Fact]
    public void CannotStartWithoutFfmpeg()
    {
        using var dir = new TempDir();
        var vm = Create(ffmpeg: null);
        vm.AddPaths([dir.File("a.mp4")]);

        Assert.False(vm.StartCommand.CanExecute(null));
        Assert.StartsWith("ffmpeg not found", vm.FfmpegStatus);
    }
}
