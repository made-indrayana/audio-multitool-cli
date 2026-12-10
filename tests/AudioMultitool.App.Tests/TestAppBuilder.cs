using Avalonia;
using Avalonia.Headless;

[assembly: AvaloniaTestApplication(typeof(AudioMultitool.App.Tests.TestAppBuilder))]

namespace AudioMultitool.App.Tests;

public static class TestAppBuilder
{
    public static AppBuilder BuildAvaloniaApp() =>
        AppBuilder.Configure<App>()
            .UseSkia()
            .WithInterFont()
            .UseHeadless(new AvaloniaHeadlessPlatformOptions { UseHeadlessDrawing = false });
}
