using AudioMultitool.App.ViewModels;
using AudioMultitool.App.Views;
using AudioMultitool.Core.Ffmpeg;
using AudioMultitool.Core.Jobs;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Threading;

namespace AudioMultitool.App.Tests;

public class MainWindowTests
{
    private sealed class NoopRunner : IFfmpegRunner
    {
        public Task<FfmpegResult> RunAsync(IReadOnlyList<string> arguments, IProgress<FfmpegProgress>? progress = null,
            CancellationToken cancellationToken = default) => Task.FromResult(new FfmpegResult(0, false, []));
    }

    [AvaloniaFact]
    public void ShowsDropHintWhenEmptyAndQueueAfterAdding()
    {
        using var dir = new TempDir();
        var vm = new MainViewModel("/fake/ffmpeg", a => a(), _ => new NoopRunner());
        var window = new MainWindow { DataContext = vm };
        window.Show();

        var list = window.GetVisualDescendantsOfType<ListBox>().Single();
        Assert.False(list.IsVisible);

        vm.AddPaths([dir.File("Interview.mp4"), dir.File("B-roll.mov")]);
        Dispatcher.UIThread.RunJobs();

        Assert.True(list.IsVisible);
        Assert.Equal(2, list.ItemCount);
        SaveScreenshot(window, "queue");
    }

    [AvaloniaFact]
    public void JobPickerListsAllJobs()
    {
        var vm = new MainViewModel(null, a => a());
        var window = new MainWindow { DataContext = vm };
        window.Show();

        var picker = window.FindControl<ComboBox>("JobPicker")!;
        Assert.Equal(JobCatalog.All.Count, picker.ItemCount);
        Assert.Same(JobCatalog.All[0], picker.SelectedItem);
        SaveScreenshot(window, "empty");
    }

    /// <summary>Writes a PNG when AMT_SCREENSHOT_DIR is set, for looking at the layout.</summary>
    private static void SaveScreenshot(Window window, string name)
    {
        var dir = Environment.GetEnvironmentVariable("AMT_SCREENSHOT_DIR");
        if (string.IsNullOrEmpty(dir))
        {
            return;
        }
        Directory.CreateDirectory(dir);
        Dispatcher.UIThread.RunJobs();
#pragma warning disable CS0618 // Simple PNG save is enough for a debug screenshot.
        window.CaptureRenderedFrame()?.Save(Path.Combine(dir, name + ".png"));
#pragma warning restore CS0618
    }
}

internal static class VisualExtensions
{
    public static IEnumerable<T> GetVisualDescendantsOfType<T>(this Avalonia.Visual visual) =>
        Avalonia.VisualTree.VisualExtensions.GetVisualDescendants(visual).OfType<T>();
}
