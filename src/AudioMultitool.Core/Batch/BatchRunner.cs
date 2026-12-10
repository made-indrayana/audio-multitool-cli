using AudioMultitool.Core.Ffmpeg;

namespace AudioMultitool.Core.Batch;

public sealed record BatchOptions(OverwriteMode Overwrite = OverwriteMode.Skip, int MaxParallel = 2);

/// <summary>Runs the waiting items of a queue through ffmpeg, a few at a time.</summary>
public sealed class BatchRunner(IFfmpegRunner runner, BatchOptions options)
{
    public async Task RunAsync(IEnumerable<BatchItem> items, CancellationToken cancellationToken = default)
    {
        var parallel = Math.Max(1, options.MaxParallel);
        using var slots = new SemaphoreSlim(parallel, parallel);
        var tasks = new List<Task>();

        foreach (var item in items.Where(i => i.Status == BatchItemStatus.Waiting).ToList())
        {
            try
            {
                await slots.WaitAsync(cancellationToken);
            }
            catch (OperationCanceledException)
            {
                item.Update(BatchItemStatus.Cancelled);
                continue;
            }

            tasks.Add(Task.Run(async () =>
            {
                try
                {
                    await RunItemAsync(item, cancellationToken);
                }
                finally
                {
                    slots.Release();
                }
            }, CancellationToken.None));
        }

        await Task.WhenAll(tasks);
    }

    private async Task RunItemAsync(BatchItem item, CancellationToken cancellationToken)
    {
        if (cancellationToken.IsCancellationRequested)
        {
            item.Update(BatchItemStatus.Cancelled);
            return;
        }

        Jobs.FfmpegInvocation invocation;
        try
        {
            invocation = item.Job.Build(item.Request);
        }
        catch (ArgumentException ex)
        {
            item.Update(BatchItemStatus.Failed, message: ex.Message);
            return;
        }

        var output = invocation.OutputPath;
        var existedBefore = File.Exists(output);
        if (existedBefore && options.Overwrite == OverwriteMode.Skip)
        {
            item.Update(BatchItemStatus.Skipped, outputPath: output, message: "Output file already exists.");
            return;
        }

        Directory.CreateDirectory(Path.GetDirectoryName(output)!);
        item.Update(BatchItemStatus.Running, progress: 0, outputPath: output);

        var progress = new InlineProgress<FfmpegProgress>(p =>
        {
            if (p.Fraction is { } fraction)
            {
                item.Update(progress: fraction);
            }
        });

        FfmpegResult result;
        try
        {
            result = await runner.RunAsync(FfmpegCommand.Compose(invocation, options.Overwrite), progress, cancellationToken);
        }
        catch (Exception ex) when (ex is System.ComponentModel.Win32Exception or IOException or InvalidOperationException)
        {
            item.Update(BatchItemStatus.Failed, message: $"Could not start ffmpeg: {ex.Message}");
            return;
        }

        if (result.Succeeded)
        {
            item.Update(BatchItemStatus.Done, progress: 1.0);
            return;
        }

        // Do not leave a half-written file behind, but never delete a file that was there before.
        if (!existedBefore)
        {
            TryDelete(output);
        }

        if (result.Cancelled)
        {
            item.Update(BatchItemStatus.Cancelled, message: "Cancelled.");
        }
        else
        {
            item.Update(BatchItemStatus.Failed, message: $"ffmpeg exited with code {result.ExitCode}.", log: result.ErrorOutput);
        }
    }

    private static void TryDelete(string path)
    {
        try
        {
            File.Delete(path);
        }
        catch (IOException)
        {
        }
        catch (UnauthorizedAccessException)
        {
        }
    }

    /// <summary>Reports on the calling thread, unlike <see cref="Progress{T}"/>, which posts to a captured context.</summary>
    private sealed class InlineProgress<T>(Action<T> handler) : IProgress<T>
    {
        public void Report(T value) => handler(value);
    }
}
