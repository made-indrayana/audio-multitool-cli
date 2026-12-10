namespace AudioMultitool.Core.Jobs;

/// <summary>Builds output paths the same way the original tool named its files:
/// the input's name, a suffix, then either the input's extension or a new one.</summary>
public static class OutputNaming
{
    /// <param name="input">The input file.</param>
    /// <param name="suffix">Text added after the file name, e.g. <c>-Nuendo</c>. May be empty.</param>
    /// <param name="newExtension">Extension including the dot, e.g. <c>.wav</c>; null keeps the input's extension.</param>
    /// <param name="outputDirectory">Folder for the result; null means the input's folder.</param>
    public static string For(string input, string suffix, string? newExtension, string? outputDirectory = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(input);
        var fullInput = Path.GetFullPath(input);
        var directory = string.IsNullOrWhiteSpace(outputDirectory)
            ? Path.GetDirectoryName(fullInput)!
            : Path.GetFullPath(outputDirectory);
        var stem = Path.GetFileNameWithoutExtension(fullInput);
        var extension = newExtension ?? Path.GetExtension(fullInput);
        return Path.Combine(directory, stem + suffix + extension);
    }
}
