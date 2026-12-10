using AudioMultitool.Core.Ffmpeg;

namespace AudioMultitool.Core.Tests;

public class FfmpegLocatorTests
{
    [Fact]
    public void PrefersBundledCopyOverPath()
    {
        using var app = new TempDir();
        using var path = new TempDir();
        var bundled = app.File("ffmpeg/ffmpeg.exe");
        path.File("ffmpeg.exe");

        Assert.Equal(bundled, FfmpegLocator.Find(app.Path, path.Path, isWindows: true));
    }

    [Fact]
    public void FindsCopyNextToApp()
    {
        using var app = new TempDir();
        var next = app.File("ffmpeg");

        Assert.Equal(next, FfmpegLocator.Find(app.Path, "", isWindows: false));
    }

    [Fact]
    public void FindsMacAppBundleResources()
    {
        using var bundle = new TempDir();
        var macos = Path.Combine(bundle.Path, "Contents", "MacOS");
        Directory.CreateDirectory(macos);
        var resource = bundle.File("Contents/Resources/ffmpeg/ffmpeg");

        Assert.Equal(resource, FfmpegLocator.Find(macos, "", isWindows: false));
    }

    [Fact]
    public void FallsBackToPath()
    {
        using var app = new TempDir();
        using var first = new TempDir();
        using var second = new TempDir();
        var onPath = second.File("ffmpeg.exe");

        Assert.Equal(onPath, FfmpegLocator.Find(app.Path, $"\"{first.Path}\";;{second.Path}", isWindows: true));
    }

    [Fact]
    public void ReturnsNullWhenMissing()
    {
        using var app = new TempDir();
        Assert.Null(FfmpegLocator.Find(app.Path, "", isWindows: false));
    }
}
