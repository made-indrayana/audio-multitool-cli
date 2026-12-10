using AudioMultitool.Core.Jobs;

namespace AudioMultitool.Core.Tests;

public class OutputNamingTests
{
    private static readonly string Dir = Path.GetTempPath();

    [Theory]
    [InlineData("clip.mp4", "-Nuendo", null, "clip-Nuendo.mp4")]
    [InlineData("clip.webm", "-Nuendo", null, "clip-Nuendo.webm")]   // 4-letter extension broke the C++ tool
    [InlineData("clip.mpeg", "-WavAudio", ".wav", "clip-WavAudio.wav")]
    [InlineData("my.final.cut.mov", "-NewAudio", ".mp4", "my.final.cut-NewAudio.mp4")]
    [InlineData("song.wav", "", ".mp3", "song.mp3")]
    [InlineData("no extension", "-Nuendo", null, "no extension-Nuendo")]
    public void BuildsNameFromStemSuffixAndExtension(string file, string suffix, string? ext, string expected)
    {
        Assert.Equal(Path.Combine(Dir, expected), OutputNaming.For(Path.Combine(Dir, file), suffix, ext));
    }

    [Theory]
    [InlineData("  \"C:\\Videos\\clip.mp4\"  ", "C:\\Videos\\clip.mp4")]
    [InlineData("\"/home/me/clip.mp4\"", "/home/me/clip.mp4")]
    [InlineData("/home/me/clip.mp4", "/home/me/clip.mp4")]
    [InlineData("\"", "\"")]
    public void InputPath_StripsSurroundingQuotes(string raw, string expected)
    {
        Assert.Equal(expected, InputPath.Normalize(raw));
    }
}
