namespace AudioMultitool.Core.Ffmpeg;

public interface IFfmpegRunner
{
    Task<FfmpegResult> RunAsync(
        IReadOnlyList<string> arguments,
        IProgress<FfmpegProgress>? progress = null,
        CancellationToken cancellationToken = default);
}
