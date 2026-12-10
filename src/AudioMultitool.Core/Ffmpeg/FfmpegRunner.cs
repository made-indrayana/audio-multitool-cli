using System.Diagnostics;

namespace AudioMultitool.Core.Ffmpeg;

public sealed record FfmpegResult(int ExitCode, bool Cancelled, IReadOnlyList<string> ErrorOutput)
{
    public bool Succeeded => !Cancelled && ExitCode == 0;
}

/// <summary>Runs ffmpeg as a child process, reporting progress and supporting cancellation.</summary>
public sealed class FfmpegRunner(string ffmpegPath) : IFfmpegRunner
{
    private const int ErrorLinesKept = 40;

    public string FfmpegPath { get; } = ffmpegPath;

    public async Task<FfmpegResult> RunAsync(
        IReadOnlyList<string> arguments,
        IProgress<FfmpegProgress>? progress = null,
        CancellationToken cancellationToken = default)
    {
        var startInfo = new ProcessStartInfo(FfmpegPath)
        {
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            RedirectStandardInput = false,
            UseShellExecute = false,
            CreateNoWindow = true,
        };
        foreach (var argument in arguments)
        {
            startInfo.ArgumentList.Add(argument);
        }

        var parser = new FfmpegProgressParser();
        var errorLines = new Queue<string>();
        var gate = new object();

        using var process = new Process { StartInfo = startInfo };
        process.Start();

        var stderrTask = Task.Run(async () =>
        {
            while (await process.StandardError.ReadLineAsync(CancellationToken.None) is { } line)
            {
                lock (gate)
                {
                    parser.ReadStderrLine(line);
                    errorLines.Enqueue(line);
                    if (errorLines.Count > ErrorLinesKept)
                    {
                        errorLines.Dequeue();
                    }
                }
            }
        }, CancellationToken.None);

        var stdoutTask = Task.Run(async () =>
        {
            while (await process.StandardOutput.ReadLineAsync(CancellationToken.None) is { } line)
            {
                FfmpegProgress? snapshot;
                lock (gate)
                {
                    snapshot = parser.ReadProgressLine(line);
                }
                if (snapshot is not null)
                {
                    progress?.Report(snapshot);
                }
            }
        }, CancellationToken.None);

        var cancelled = false;
        try
        {
            await process.WaitForExitAsync(cancellationToken);
        }
        catch (OperationCanceledException)
        {
            cancelled = true;
            try
            {
                process.Kill(entireProcessTree: true);
            }
            catch (InvalidOperationException)
            {
                // Already exited.
            }
            await process.WaitForExitAsync(CancellationToken.None);
        }

        await Task.WhenAll(stderrTask, stdoutTask);

        string[] errors;
        lock (gate)
        {
            errors = [.. errorLines];
        }
        return new FfmpegResult(process.ExitCode, cancelled, errors);
    }
}
