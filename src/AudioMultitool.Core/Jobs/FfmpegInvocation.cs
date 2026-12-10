namespace AudioMultitool.Core.Jobs;

/// <summary>The ffmpeg arguments a job produced for one request, without global options
/// such as <c>-y</c> or <c>-progress</c> (see <see cref="Ffmpeg.FfmpegCommand"/>).</summary>
public sealed record FfmpegInvocation(IReadOnlyList<string> Arguments, string OutputPath);
