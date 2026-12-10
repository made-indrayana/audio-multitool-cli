using System.Globalization;
using System.Text.RegularExpressions;

namespace AudioMultitool.Core.Ffmpeg;

public sealed record FfmpegProgress(TimeSpan Position, TimeSpan? Duration, bool Finished)
{
    /// <summary>0 to 1, or null when the input's duration is unknown.</summary>
    public double? Fraction => Finished
        ? 1.0
        : Duration is { Ticks: > 0 } d ? Math.Clamp(Position.Ticks / (double)d.Ticks, 0.0, 1.0) : null;
}

/// <summary>Reads ffmpeg's <c>-progress</c> key=value output and the input duration from stderr.</summary>
public sealed partial class FfmpegProgressParser
{
    private TimeSpan _position;

    public TimeSpan? Duration { get; private set; }

    /// <summary>Feed one stderr line. Picks up the first <c>Duration:</c> line ffmpeg prints for the input.</summary>
    public void ReadStderrLine(string line)
    {
        if (Duration is not null)
        {
            return;
        }
        var match = DurationRegex().Match(line);
        if (match.Success)
        {
            Duration = new TimeSpan(0,
                int.Parse(match.Groups[1].Value, CultureInfo.InvariantCulture),
                int.Parse(match.Groups[2].Value, CultureInfo.InvariantCulture),
                0)
                + TimeSpan.FromSeconds(double.Parse(match.Groups[3].Value, CultureInfo.InvariantCulture));
        }
    }

    /// <summary>Feed one stdout line from <c>-progress pipe:1</c>. Returns a snapshot at the end of each block.</summary>
    public FfmpegProgress? ReadProgressLine(string line)
    {
        var equals = line.IndexOf('=');
        if (equals <= 0)
        {
            return null;
        }
        var key = line[..equals].Trim();
        var value = line[(equals + 1)..].Trim();

        switch (key)
        {
            // Both are microseconds (out_time_ms is misnamed in ffmpeg).
            case "out_time_us":
            case "out_time_ms":
                if (long.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out var micros) && micros >= 0)
                {
                    _position = TimeSpan.FromTicks(micros * 10);
                }
                return null;
            case "progress":
                return new FfmpegProgress(_position, Duration, value == "end");
            default:
                return null;
        }
    }

    [GeneratedRegex(@"Duration:\s*(\d+):(\d{2}):(\d{2}(?:\.\d+)?)")]
    private static partial Regex DurationRegex();
}
