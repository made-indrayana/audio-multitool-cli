namespace AudioMultitool.Core.Jobs;

public static class InputPath
{
    /// <summary>Trims whitespace and one pair of surrounding double quotes, as Windows adds
    /// when a path is copied or dragged into a text box.</summary>
    public static string Normalize(string path)
    {
        ArgumentNullException.ThrowIfNull(path);
        var trimmed = path.Trim();
        if (trimmed.Length >= 2 && trimmed[0] == '"' && trimmed[^1] == '"')
        {
            trimmed = trimmed[1..^1].Trim();
        }
        return trimmed;
    }
}
