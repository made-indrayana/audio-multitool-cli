namespace AudioMultitool.Core.Jobs;

/// <summary>A processing job: one fixed ffmpeg recipe applied to each file in a batch.</summary>
public abstract class Job
{
    /// <summary>Stable id, used for settings and a future command-line mode.</summary>
    public abstract string Id { get; }

    public abstract string DisplayName { get; }

    public abstract string Description { get; }

    /// <summary>Extensions accepted for <see cref="JobRequest.PrimaryInput"/>.</summary>
    public abstract IReadOnlySet<string> PrimaryExtensions { get; }

    /// <summary>Extensions accepted for <see cref="JobRequest.SecondaryInput"/>, or null when the job takes one input.</summary>
    public virtual IReadOnlySet<string>? SecondaryExtensions => null;

    public bool NeedsSecondaryInput => SecondaryExtensions is not null;

    /// <summary>Added after the input's file name in the output name.</summary>
    protected abstract string OutputSuffix { get; }

    /// <summary>Output extension including the dot, or null to keep the input's.</summary>
    protected abstract string? OutputExtension { get; }

    public bool AcceptsPrimary(string path) => MediaExtensions.Matches(path, PrimaryExtensions);

    public bool AcceptsSecondary(string path) =>
        SecondaryExtensions is { } extensions && MediaExtensions.Matches(path, extensions);

    public string OutputPathFor(JobRequest request) =>
        OutputNaming.For(request.PrimaryInput, OutputSuffix, OutputExtension, request.OutputDirectory);

    /// <summary>Validates the request and returns the ffmpeg arguments and output path.</summary>
    /// <exception cref="ArgumentException">The request does not fit this job.</exception>
    public FfmpegInvocation Build(JobRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);
        ArgumentException.ThrowIfNullOrWhiteSpace(request.PrimaryInput, nameof(request));
        if (!AcceptsPrimary(request.PrimaryInput))
        {
            throw new ArgumentException(
                $"{DisplayName} does not accept '{Path.GetFileName(request.PrimaryInput)}'.", nameof(request));
        }

        if (NeedsSecondaryInput)
        {
            if (string.IsNullOrWhiteSpace(request.SecondaryInput))
            {
                throw new ArgumentException($"{DisplayName} needs an audio file.", nameof(request));
            }
            if (!AcceptsSecondary(request.SecondaryInput))
            {
                throw new ArgumentException(
                    $"{DisplayName} does not accept '{Path.GetFileName(request.SecondaryInput)}' as audio.", nameof(request));
            }
        }
        else if (request.SecondaryInput is not null)
        {
            throw new ArgumentException($"{DisplayName} takes only one input file.", nameof(request));
        }

        var output = OutputPathFor(request);
        if (PathsEqual(output, request.PrimaryInput) ||
            (request.SecondaryInput is not null && PathsEqual(output, request.SecondaryInput)))
        {
            throw new ArgumentException("The output file would overwrite an input file.", nameof(request));
        }

        return new FfmpegInvocation(BuildArguments(request, output), output);
    }

    /// <summary>The job's ffmpeg arguments, from the first <c>-i</c> to the output path.</summary>
    protected abstract IReadOnlyList<string> BuildArguments(JobRequest request, string outputPath);

    private static bool PathsEqual(string a, string b) =>
        string.Equals(Path.GetFullPath(a), Path.GetFullPath(b),
            OperatingSystem.IsLinux() ? StringComparison.Ordinal : StringComparison.OrdinalIgnoreCase);
}
