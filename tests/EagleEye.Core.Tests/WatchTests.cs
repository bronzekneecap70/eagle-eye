using EagleEye.Core.Watch;

namespace EagleEye.Core.Tests;

public static class WatchTests
{
    public static void RunningDownloadsWait()
    {
        Assert.True(!WatchRules.ShouldCheckDownload("setup.exe.crdownload"), "Chrome/Edge download in progress");
        Assert.True(!WatchRules.ShouldCheckDownload("movie.mp4.part"), "Firefox download in progress");
        Assert.True(!WatchRules.ShouldCheckDownload("desktop.ini"), "Windows file");
        Assert.True(!WatchRules.ShouldCheckDownload("~$report.docx"), "Office lock file");
        Assert.True(WatchRules.ShouldCheckDownload("setup.exe"), "finished program");
        Assert.True(WatchRules.ShouldCheckDownload("invoice.pdf.exe"), "disguised program");
    }

    public static void OnlyALinkOnItsOwnCounts()
    {
        Assert.Equal("https://example.com/file.zip", WatchRules.CopiedLink("  https://example.com/file.zip\r\n"));
        Assert.Equal("www.example.com", WatchRules.CopiedLink("www.example.com"));
        Assert.Equal("http://example.com", WatchRules.CopiedLink("<http://example.com>"));
        Assert.True(WatchRules.CopiedLink("Look at https://example.com today") is null, "text with a link in it");
        Assert.True(WatchRules.CopiedLink("hello") is null, "plain word");
        Assert.True(WatchRules.CopiedLink("C:\\Users\\file.exe") is null, "file path");
        Assert.True(WatchRules.CopiedLink("https://localhost") is null, "no dot in the host");
        Assert.True(WatchRules.CopiedLink("https://example.com/" + new string('a', 3000)) is null, "too long");
        Assert.True(WatchRules.CopiedLink(null) is null, "nothing copied");
    }

    public static void WatchLinesAreFirstPerson()
    {
        foreach (var line in TalonLines.Watch)
            Assert.True(!line.Contains("Talon", StringComparison.OrdinalIgnoreCase) && line.Length <= 90, $"watch line: {line}");
    }
}
