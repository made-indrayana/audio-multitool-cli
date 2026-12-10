namespace AudioMultitool.Core.Ffmpeg;

/// <summary>Finds the ffmpeg executable: the copy bundled with the app first, then PATH.</summary>
public static class FfmpegLocator
{
    /// <summary>Folder next to the app where the bundled ffmpeg lives.</summary>
    public const string BundledFolder = "ffmpeg";

    /// <param name="appDirectory">The app's folder; defaults to <see cref="AppContext.BaseDirectory"/>.</param>
    /// <param name="pathVariable">The PATH value to search; defaults to the process's PATH.</param>
    /// <param name="isWindows">Whether to look for <c>ffmpeg.exe</c>; defaults to the current OS.</param>
    /// <returns>The full path, or null when ffmpeg is not found.</returns>
    public static string? Find(string? appDirectory = null, string? pathVariable = null, bool? isWindows = null)
    {
        var windows = isWindows ?? OperatingSystem.IsWindows();
        var exe = windows ? "ffmpeg.exe" : "ffmpeg";
        appDirectory ??= AppContext.BaseDirectory;

        foreach (var candidate in BundledCandidates(appDirectory, exe))
        {
            if (File.Exists(candidate))
            {
                return Path.GetFullPath(candidate);
            }
        }

        pathVariable ??= Environment.GetEnvironmentVariable("PATH") ?? "";
        var separator = windows ? ';' : Path.PathSeparator;
        foreach (var rawEntry in pathVariable.Split(separator, StringSplitOptions.RemoveEmptyEntries))
        {
            var entry = rawEntry.Trim().Trim('"');
            if (entry.Length == 0)
            {
                continue;
            }
            var candidate = Path.Combine(entry, exe);
            if (File.Exists(candidate))
            {
                return Path.GetFullPath(candidate);
            }
        }

        return null;
    }

    private static IEnumerable<string> BundledCandidates(string appDirectory, string exe)
    {
        yield return Path.Combine(appDirectory, BundledFolder, exe);
        yield return Path.Combine(appDirectory, exe);
        // macOS .app bundle: Contents/MacOS/<app> next to Contents/Resources/ffmpeg/ffmpeg.
        yield return Path.Combine(appDirectory, "..", "Resources", BundledFolder, exe);
    }
}
