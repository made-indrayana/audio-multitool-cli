using AudioMultitool.Core.Batch;
using AudioMultitool.Core.Jobs;

namespace AudioMultitool.App.ViewModels;

/// <summary>One row of the queue. Mirrors a <see cref="BatchItem"/>, updated on the UI thread.</summary>
public sealed class QueueItemViewModel : ObservableObject
{
    private readonly Action<Action> _post;

    public QueueItemViewModel(BatchItem item, Action<Action> post)
    {
        Item = item;
        _post = post;
        item.Changed += (_, _) => _post(Refresh);
        Refresh();
    }

    public BatchItem Item { get; }

    public string FileName => Item.Request.SecondaryInput is { } audio
        ? $"{Path.GetFileName(Item.Request.PrimaryInput)}  +  {Path.GetFileName(audio)}"
        : Path.GetFileName(Item.Request.PrimaryInput);

    public string FullPath => Item.Request.PrimaryInput;

    public string OutputName => "→ " + Path.GetFileName(Item.Job.OutputPathFor(Item.Request));

    public BatchItemStatus Status { get; private set; }

    public string StatusText { get; private set; } = "";

    /// <summary>0 to 100.</summary>
    public double Progress { get; private set; }

    public bool ShowProgress { get; private set; }

    public bool IsProgressIndeterminate { get; private set; }

    public string? Message { get; private set; }

    public bool HasMessage => !string.IsNullOrEmpty(Message);

    public bool IsFinished => Status is BatchItemStatus.Done or BatchItemStatus.Failed
        or BatchItemStatus.Skipped or BatchItemStatus.Cancelled;

    public bool IsWaiting => Status == BatchItemStatus.Waiting;

    public bool IsDone => Status == BatchItemStatus.Done;

    public bool IsFailed => Status is BatchItemStatus.Failed or BatchItemStatus.Cancelled;

    private void Refresh()
    {
        Status = Item.Status;
        StatusText = Status switch
        {
            BatchItemStatus.Waiting => "Waiting",
            BatchItemStatus.Running => Item.Progress is { } p ? $"{p * 100:0}%" : "Running",
            BatchItemStatus.Done => "Done",
            BatchItemStatus.Skipped => "Skipped",
            BatchItemStatus.Failed => "Failed",
            BatchItemStatus.Cancelled => "Cancelled",
            _ => Status.ToString(),
        };
        ShowProgress = Status == BatchItemStatus.Running;
        IsProgressIndeterminate = Status == BatchItemStatus.Running && Item.Progress is null;
        Progress = (Item.Progress ?? 0) * 100;
        Message = Status == BatchItemStatus.Failed && Item.Log.Count > 0
            ? $"{Item.Message} {LastMeaningfulLine(Item.Log)}"
            : Item.Message;

        foreach (var name in new[]
                 {
                     nameof(Status), nameof(StatusText), nameof(Progress), nameof(ShowProgress),
                     nameof(IsProgressIndeterminate), nameof(Message), nameof(HasMessage), nameof(IsFinished),
                     nameof(IsWaiting), nameof(IsDone), nameof(IsFailed),
                 })
        {
            OnPropertyChanged(name);
        }
    }

    private static string LastMeaningfulLine(IReadOnlyList<string> log) =>
        log.LastOrDefault(l => !string.IsNullOrWhiteSpace(l))?.Trim() ?? "";
}
