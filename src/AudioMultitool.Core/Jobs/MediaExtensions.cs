namespace AudioMultitool.Core.Jobs;

/// <summary>File extensions the jobs accept, used to filter dropped files.</summary>
public static class MediaExtensions
{
    public static readonly IReadOnlySet<string> Video = Set(
        ".mp4", ".mov", ".m4v", ".mkv", ".avi", ".mxf", ".webm", ".mpg", ".mpeg", ".wmv", ".mts", ".m2ts");

    /// <summary>Uncompressed PCM audio that can be stream-copied into a MOV.</summary>
    public static readonly IReadOnlySet<string> PcmAudio = Set(".wav", ".wave", ".aif", ".aiff");

    public static readonly IReadOnlySet<string> AnyAudio = Set(
        ".wav", ".wave", ".aif", ".aiff", ".flac", ".mp3", ".m4a", ".aac", ".ogg", ".opus", ".wma");

    public static bool Matches(string path, IReadOnlySet<string> extensions) =>
        extensions.Contains(Path.GetExtension(path));

    private static HashSet<string> Set(params string[] values) => new(values, StringComparer.OrdinalIgnoreCase);
}
