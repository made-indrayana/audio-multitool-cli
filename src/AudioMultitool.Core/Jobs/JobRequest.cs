namespace AudioMultitool.Core.Jobs;

/// <summary>One unit of work for a job: the main input file, an optional second input
/// (the audio file for the replace-audio jobs) and an optional output folder.</summary>
/// <param name="PrimaryInput">The video or audio file the job works on.</param>
/// <param name="SecondaryInput">The audio file for jobs that need one; otherwise null.</param>
/// <param name="OutputDirectory">Where to write the result. Null means next to <paramref name="PrimaryInput"/>.</param>
public sealed record JobRequest(string PrimaryInput, string? SecondaryInput = null, string? OutputDirectory = null);
