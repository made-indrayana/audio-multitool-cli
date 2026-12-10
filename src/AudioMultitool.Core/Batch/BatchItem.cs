using AudioMultitool.Core.Jobs;

namespace AudioMultitool.Core.Batch;

public enum BatchItemStatus
{
    Waiting,
    Running,
    Done,
    Skipped,
    Failed,
    Cancelled,
}

/// <summary>One file (or video and audio pair) in the queue. Raises <see cref="Changed"/> from worker threads.</summary>
public sealed class BatchItem(Job job, JobRequest request)
{
    public Job Job { get; } = job;

    public JobRequest Request { get; } = request;

    public BatchItemStatus Status { get; private set; } = BatchItemStatus.Waiting;

    /// <summary>0 to 1 while running, when the duration is known.</summary>
    public double? Progress { get; private set; }

    public string? OutputPath { get; private set; }

    /// <summary>Why the item failed or was skipped.</summary>
    public string? Message { get; private set; }

    /// <summary>The tail of ffmpeg's output, for failed items.</summary>
    public IReadOnlyList<string> Log { get; private set; } = [];

    public event EventHandler? Changed;

    internal void Update(
        BatchItemStatus? status = null,
        double? progress = null,
        string? outputPath = null,
        string? message = null,
        IReadOnlyList<string>? log = null)
    {
        if (status is { } s) Status = s;
        if (progress is not null) Progress = progress;
        if (outputPath is not null) OutputPath = outputPath;
        if (message is not null) Message = message;
        if (log is not null) Log = log;
        Changed?.Invoke(this, EventArgs.Empty);
    }

    /// <summary>Puts a finished item back in the queue so it runs again.</summary>
    public void Reset()
    {
        Status = BatchItemStatus.Waiting;
        Progress = null;
        Message = null;
        Log = [];
        Changed?.Invoke(this, EventArgs.Empty);
    }
}
