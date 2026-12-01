using EagleEye.Core.Support;

namespace EagleEye.Core.Tests;

public static class ReportTests
{
    public static void LogIsOnlyAddedWhenGiven()
    {
        var without = ReportText.Build("It crashed", "0.1.0", "Windows 11", null, null);
        Assert.True(!without.Contains("Log (last lines):"), "no log");
        var with = ReportText.Build("It crashed", "0.1.0", "Windows 11", "E-12", new[] { "line 1", "line 2" });
        Assert.True(with.Contains("Log (last lines):\nline 1\nline 2"), "log added");
        Assert.True(with.Contains("Last error code: E-12"), "code added");
    }

    public static void LongLogsAreCut()
    {
        var log = Enumerable.Range(0, 1000).Select(i => $"line {i}").ToList();
        var text = ReportText.Build("x", "0.1.0", "w", null, log);
        Assert.True(!text.Contains("line 699\n") && text.Contains("line 999"), "last lines kept");
    }

    public static void TitleFromFirstLine()
    {
        Assert.Equal("Scan button does nothing", ReportText.Title("Scan button does nothing\nDetails here"));
    }
}
