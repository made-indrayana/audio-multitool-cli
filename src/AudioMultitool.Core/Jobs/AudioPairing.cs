namespace AudioMultitool.Core.Jobs;

public sealed record PairingResult(
    IReadOnlyList<(string Video, string Audio)> Pairs,
    IReadOnlyList<string> UnpairedVideos,
    IReadOnlyList<string> UnpairedAudios);

/// <summary>Pairs dropped video and audio files for the replace-audio jobs.</summary>
public static class AudioPairing
{
    /// <summary>
    /// First pairs files whose names match (ignoring extension and case, e.g. <c>Scene01.mp4</c>
    /// with <c>Scene01.wav</c>). If the files left over are equal in number, they are paired in
    /// name order; otherwise they are returned as unpaired.
    /// </summary>
    public static PairingResult Pair(IEnumerable<string> videos, IEnumerable<string> audios)
    {
        var remainingVideos = videos.Distinct().OrderBy(Path.GetFileName, StringComparer.OrdinalIgnoreCase).ToList();
        var remainingAudios = audios.Distinct().OrderBy(Path.GetFileName, StringComparer.OrdinalIgnoreCase).ToList();
        var pairs = new List<(string, string)>();

        foreach (var video in remainingVideos.ToList())
        {
            var stem = Path.GetFileNameWithoutExtension(video);
            var match = remainingAudios.FirstOrDefault(a =>
                string.Equals(Path.GetFileNameWithoutExtension(a), stem, StringComparison.OrdinalIgnoreCase));
            if (match is not null)
            {
                pairs.Add((video, match));
                remainingVideos.Remove(video);
                remainingAudios.Remove(match);
            }
        }

        if (remainingVideos.Count == remainingAudios.Count)
        {
            pairs.AddRange(remainingVideos.Zip(remainingAudios));
            remainingVideos.Clear();
            remainingAudios.Clear();
        }

        return new PairingResult(pairs, remainingVideos, remainingAudios);
    }
}
