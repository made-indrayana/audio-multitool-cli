using System.Collections.ObjectModel;
using System.Collections.Specialized;
using AudioMultitool.Core.Batch;
using AudioMultitool.Core.Ffmpeg;
using AudioMultitool.Core.Jobs;

namespace AudioMultitool.App.ViewModels;

public sealed class MainViewModel : ObservableObject
{
    private readonly Action<Action> _post;
    private readonly Func<string, IFfmpegRunner> _runnerFactory;
    private Job _selectedJob;
    private bool _isRunning;
    private string? _notice;
    private CancellationTokenSource? _cts;

    /// <param name="ffmpegPath">The ffmpeg to use, or null when none was found.</param>
    /// <param name="post">Runs an action on the UI thread.</param>
    /// <param name="runnerFactory">Creates the ffmpeg runner; tests pass a fake.</param>
    public MainViewModel(string? ffmpegPath, Action<Action> post, Func<string, IFfmpegRunner>? runnerFactory = null)
    {
        FfmpegPath = ffmpegPath;
        _post = post;
        _runnerFactory = runnerFactory ?? (path => new FfmpegRunner(path));
        _selectedJob = Jobs[0];

        StartCommand = new RelayCommand(() => _ = StartAsync(), CanStart);
        CancelCommand = new RelayCommand(Cancel, () => IsRunning);
        ClearCommand = new RelayCommand(Clear, () => !IsRunning && Items.Count > 0);
        RemoveCommand = new RelayCommand(p => Remove(p as QueueItemViewModel),
            p => !IsRunning && p is QueueItemViewModel);

        Items.CollectionChanged += OnItemsChanged;
    }

    public IReadOnlyList<Job> Jobs { get; } = JobCatalog.All;

    /// <summary>The job applied to every file in the queue. Changing it clears the queue.</summary>
    public Job SelectedJob
    {
        get => _selectedJob;
        set
        {
            if (value is null || IsRunning || ReferenceEquals(value, _selectedJob))
            {
                return;
            }
            _selectedJob = value;
            Items.Clear();
            Notice = null;
            OnPropertyChanged();
            OnPropertyChanged(nameof(DropHint));
        }
    }

    public string DropHint => SelectedJob.NeedsSecondaryInput
        ? "Drop videos and their audio files here. Files with the same name are paired."
        : "Drop files or folders here";

    public ObservableCollection<QueueItemViewModel> Items { get; } = [];

    public string? FfmpegPath { get; }

    public bool HasFfmpeg => FfmpegPath is not null;

    public string FfmpegStatus => FfmpegPath is null
        ? "ffmpeg not found. Put it in the ffmpeg folder next to the app, or on PATH."
        : $"ffmpeg: {FfmpegPath}";

    public bool IsRunning
    {
        get => _isRunning;
        private set
        {
            if (SetField(ref _isRunning, value))
            {
                OnPropertyChanged(nameof(IsIdle));
                RaiseCommands();
            }
        }
    }

    public bool IsIdle => !IsRunning;

    /// <summary>A one-line message about the last drop or run, e.g. files that were left out.</summary>
    public string? Notice
    {
        get => _notice;
        private set
        {
            if (SetField(ref _notice, value))
            {
                OnPropertyChanged(nameof(HasNotice));
            }
        }
    }

    public bool HasNotice => !string.IsNullOrEmpty(Notice);

    public bool IsEmpty => Items.Count == 0;

    public string Summary
    {
        get
        {
            if (Items.Count == 0)
            {
                return "No files";
            }
            var parts = new List<string> { Items.Count == 1 ? "1 file" : $"{Items.Count} files" };
            AddCount(parts, BatchItemStatus.Done, "done");
            AddCount(parts, BatchItemStatus.Failed, "failed");
            AddCount(parts, BatchItemStatus.Skipped, "skipped");
            AddCount(parts, BatchItemStatus.Cancelled, "cancelled");
            return string.Join(" · ", parts);
        }
    }

    public RelayCommand StartCommand { get; }

    public RelayCommand CancelCommand { get; }

    public RelayCommand ClearCommand { get; }

    public RelayCommand RemoveCommand { get; }

    /// <summary>Adds dropped or picked files and folders to the queue for the selected job.</summary>
    public void AddPaths(IEnumerable<string> paths)
    {
        if (IsRunning)
        {
            return;
        }

        var files = ExpandFiles(paths).ToList();
        var job = SelectedJob;
        var queued = new HashSet<string>(Items.Select(i => i.FullPath), PathComparer);
        var added = 0;
        var notes = new List<string>();

        if (job.NeedsSecondaryInput)
        {
            var videos = files.Where(job.AcceptsPrimary).ToList();
            var audios = files.Where(f => !job.AcceptsPrimary(f) && job.AcceptsSecondary(f)).ToList();
            var ignored = files.Count - videos.Count - audios.Count;
            var pairing = AudioPairing.Pair(videos, audios);
            foreach (var (video, audio) in pairing.Pairs)
            {
                if (queued.Add(video))
                {
                    Items.Add(NewItem(job, new JobRequest(video, audio)));
                    added++;
                }
            }
            if (pairing.UnpairedVideos.Count > 0)
            {
                notes.Add($"{Count(pairing.UnpairedVideos.Count, "video")} without a matching audio file");
            }
            if (pairing.UnpairedAudios.Count > 0)
            {
                notes.Add($"{Count(pairing.UnpairedAudios.Count, "audio file")} without a matching video");
            }
            if (ignored > 0)
            {
                notes.Add($"{Count(ignored, "file")} this job can't use");
            }
        }
        else
        {
            var ignored = 0;
            foreach (var file in files)
            {
                if (!job.AcceptsPrimary(file))
                {
                    ignored++;
                }
                else if (queued.Add(file))
                {
                    Items.Add(NewItem(job, new JobRequest(file)));
                    added++;
                }
            }
            if (ignored > 0)
            {
                notes.Add($"{Count(ignored, "file")} this job can't use");
            }
        }

        Notice = notes.Count == 0 ? null : $"Added {Count(added, "item")}. Left out: {string.Join("; ", notes)}.";
    }

    public async Task StartAsync()
    {
        if (!CanStart() || FfmpegPath is null)
        {
            return;
        }

        IsRunning = true;
        Notice = null;
        _cts = new CancellationTokenSource();
        try
        {
            var runner = new BatchRunner(_runnerFactory(FfmpegPath), new BatchOptions(OverwriteMode.Skip, MaxParallel: 1));
            await runner.RunAsync(Items.Select(i => i.Item).ToList(), _cts.Token);
        }
        finally
        {
            _cts.Dispose();
            _cts = null;
            _post(() =>
            {
                IsRunning = false;
                OnPropertyChanged(nameof(Summary));
            });
        }
    }

    private void Cancel() => _cts?.Cancel();

    private void Clear()
    {
        Items.Clear();
        Notice = null;
    }

    private void Remove(QueueItemViewModel? item)
    {
        if (item is not null)
        {
            Items.Remove(item);
        }
    }

    private bool CanStart() => !IsRunning && HasFfmpeg && Items.Any(i => i.IsWaiting);

    private QueueItemViewModel NewItem(Job job, JobRequest request)
    {
        var vm = new QueueItemViewModel(new BatchItem(job, request), _post);
        vm.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName == nameof(QueueItemViewModel.Status))
            {
                OnPropertyChanged(nameof(Summary));
                StartCommand.RaiseCanExecuteChanged();
            }
        };
        return vm;
    }

    private void OnItemsChanged(object? sender, NotifyCollectionChangedEventArgs e)
    {
        OnPropertyChanged(nameof(IsEmpty));
        OnPropertyChanged(nameof(Summary));
        RaiseCommands();
    }

    private void RaiseCommands()
    {
        StartCommand.RaiseCanExecuteChanged();
        CancelCommand.RaiseCanExecuteChanged();
        ClearCommand.RaiseCanExecuteChanged();
        RemoveCommand.RaiseCanExecuteChanged();
    }

    private void AddCount(List<string> parts, BatchItemStatus status, string label)
    {
        var count = Items.Count(i => i.Status == status);
        if (count > 0)
        {
            parts.Add($"{count} {label}");
        }
    }

    private static IEnumerable<string> ExpandFiles(IEnumerable<string> paths)
    {
        foreach (var raw in paths)
        {
            var path = InputPath.Normalize(raw);
            if (path.Length == 0)
            {
                continue;
            }
            if (Directory.Exists(path))
            {
                IEnumerable<string> inner;
                try
                {
                    inner = Directory.EnumerateFiles(path, "*", SearchOption.AllDirectories)
                        .OrderBy(p => p, StringComparer.OrdinalIgnoreCase).ToList();
                }
                catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
                {
                    continue;
                }
                foreach (var file in inner)
                {
                    yield return Path.GetFullPath(file);
                }
            }
            else if (File.Exists(path))
            {
                yield return Path.GetFullPath(path);
            }
        }
    }

    private static string Count(int n, string noun) => n == 1 ? $"1 {noun}" : $"{n} {noun}s";

    private static StringComparer PathComparer =>
        OperatingSystem.IsLinux() ? StringComparer.Ordinal : StringComparer.OrdinalIgnoreCase;
}
