namespace AudioMultitool.Core.Jobs;

// The ffmpeg arguments below reproduce the original C++ tool (Multitool-Actions.cpp), with one
// agreed change: the Nuendo/Cubase job sets libx264 all-intra settings explicitly and copies audio.

/// <summary>Menu 1: re-encodes video so every frame is a keyframe, for frame-accurate scrubbing.</summary>
public sealed class NuendoVideoJob : Job
{
    public override string Id => "nuendo-video";
    public override string DisplayName => "Video for Nuendo / Cubase";
    public override string Description =>
        "Re-encodes the video to all-intra H.264 (every frame a keyframe) so it scrubs frame by frame. Audio is copied.";
    public override IReadOnlySet<string> PrimaryExtensions => MediaExtensions.Video;
    protected override string OutputSuffix => "-Nuendo";
    protected override string? OutputExtension => null;

    protected override IReadOnlyList<string> BuildArguments(JobRequest request, string outputPath) =>
    [
        "-i", request.PrimaryInput,
        "-c:v", "libx264", "-preset", "veryfast", "-g", "1", "-bf", "0", "-crf", "18",
        "-c:a", "copy",
        outputPath,
    ];
}

/// <summary>Menu 2: extracts the audio as 24-bit WAV.</summary>
public sealed class ExtractWavJob : Job
{
    public override string Id => "extract-wav";
    public override string DisplayName => "Extract audio (WAV 24-bit)";
    public override string Description => "Extracts the audio track as 24-bit PCM WAV.";
    public override IReadOnlySet<string> PrimaryExtensions => MediaExtensions.Video;
    protected override string OutputSuffix => "-WavAudio";
    protected override string? OutputExtension => ".wav";

    protected override IReadOnlyList<string> BuildArguments(JobRequest request, string outputPath) =>
    [
        "-i", request.PrimaryInput,
        "-vn", "-c:a", "pcm_s24le",
        outputPath,
    ];
}

/// <summary>Menu 3: replaces the audio, copying both streams into a MOV.</summary>
public sealed class ReplaceAudioMovJob : Job
{
    public override string Id => "replace-audio-mov";
    public override string DisplayName => "Replace audio (MOV + WAV)";
    public override string Description =>
        "Puts the WAV into the video without re-encoding either stream. Output is MOV.";
    public override IReadOnlySet<string> PrimaryExtensions => MediaExtensions.Video;
    public override IReadOnlySet<string>? SecondaryExtensions => MediaExtensions.PcmAudio;
    protected override string OutputSuffix => "-NewAudio";
    protected override string? OutputExtension => ".mov";

    protected override IReadOnlyList<string> BuildArguments(JobRequest request, string outputPath) =>
    [
        "-i", request.PrimaryInput,
        "-i", request.SecondaryInput!,
        "-map", "0:v:0", "-map", "1:a:0",
        "-c:v", "copy", "-c:a", "copy",
        outputPath,
    ];
}

/// <summary>Menu 4: replaces the audio with AAC in an MP4, copying the video.</summary>
public sealed class ReplaceAudioMp4Job : Job
{
    public override string Id => "replace-audio-mp4";
    public override string DisplayName => "Replace audio (MP4 + AAC)";
    public override string Description =>
        "Puts the audio into the video as AAC; the video is copied. Output is MP4.";
    public override IReadOnlySet<string> PrimaryExtensions => MediaExtensions.Video;
    public override IReadOnlySet<string>? SecondaryExtensions => MediaExtensions.AnyAudio;
    protected override string OutputSuffix => "-NewAudio";
    protected override string? OutputExtension => ".mp4";

    protected override IReadOnlyList<string> BuildArguments(JobRequest request, string outputPath) =>
    [
        "-i", request.PrimaryInput,
        "-i", request.SecondaryInput!,
        "-map", "0:v:0", "-map", "1:a:0",
        "-c:v", "copy", "-c:a", "aac",
        outputPath,
    ];
}

/// <summary>Menu 5: converts WAV to VBR MP3 (LAME quality 2, about 190 kbps).</summary>
public sealed class WavToMp3Job : Job
{
    public override string Id => "wav-to-mp3";
    public override string DisplayName => "WAV to MP3";
    public override string Description => "Converts to VBR MP3 (LAME -q:a 2).";
    public override IReadOnlySet<string> PrimaryExtensions => MediaExtensions.PcmAudio;
    protected override string OutputSuffix => "";
    protected override string? OutputExtension => ".mp3";

    protected override IReadOnlyList<string> BuildArguments(JobRequest request, string outputPath) =>
    [
        "-i", request.PrimaryInput,
        "-c:a", "libmp3lame", "-q:a", "2",
        outputPath,
    ];
}

/// <summary>All jobs, in the order of the original menu.</summary>
public static class JobCatalog
{
    public static IReadOnlyList<Job> All { get; } =
    [
        new NuendoVideoJob(),
        new ExtractWavJob(),
        new ReplaceAudioMovJob(),
        new ReplaceAudioMp4Job(),
        new WavToMp3Job(),
    ];

    public static Job? FindById(string id) =>
        All.FirstOrDefault(j => string.Equals(j.Id, id, StringComparison.OrdinalIgnoreCase));
}
