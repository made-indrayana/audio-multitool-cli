using AudioMultitool.Core.Jobs;

namespace AudioMultitool.Core.Ffmpeg;

public enum OverwriteMode
{
    /// <summary>Leave an existing output file alone and skip the item.</summary>
    Skip,

    /// <summary>Replace an existing output file.</summary>
    Overwrite,
}

/// <summary>Adds the options every run needs around a job's own arguments.</summary>
public static class FfmpegCommand
{
    public static IReadOnlyList<string> Compose(FfmpegInvocation invocation, OverwriteMode overwrite)
    {
        ArgumentNullException.ThrowIfNull(invocation);
        var args = new List<string>
        {
            "-hide_banner",
            "-nostdin",
            overwrite == OverwriteMode.Overwrite ? "-y" : "-n",
            "-progress", "pipe:1",
            "-nostats",
        };
        args.AddRange(invocation.Arguments);
        return args;
    }
}
