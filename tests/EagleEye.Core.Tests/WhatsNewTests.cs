namespace EagleEye.Core.Tests;

public static class WhatsNewTests
{
    public static void NewUserSeesNothing() =>
        Assert.Equal(0, WhatsNew.LinesFor("1.1.1", null, existingUser: false).Count);

    public static void SameVersionSeesNothing() =>
        Assert.Equal(0, WhatsNew.LinesFor("1.1.1", "1.1.1", existingUser: true).Count);

    public static void TestBuildSeesNothing() =>
        Assert.Equal(0, WhatsNew.LinesFor("1.2.0-test", "1.1.1", existingUser: true).Count);

    public static void UpdatedUserWithoutSavedVersionSeesThisVersion()
    {
        var lines = WhatsNew.LinesFor(WhatsNew.Notes[0].Version, null, existingUser: true);
        Assert.Equal(WhatsNew.Notes[0].Lines.Length, lines.Count);
    }

    public static void UpdateFromOlderSeesEveryNewerVersion()
    {
        var current = WhatsNew.Notes[0].Version;
        var lines = WhatsNew.LinesFor(current, WhatsNew.Notes[2].Version, existingUser: true);
        Assert.Equal(WhatsNew.Notes[0].Lines.Length + WhatsNew.Notes[1].Lines.Length, lines.Count);
        Assert.Equal(WhatsNew.Notes[0].Lines.Length, WhatsNew.LinesFor(current, WhatsNew.Notes[1].Version, existingUser: true).Count);
    }

    public static void CurrentVersionHasNotes()
    {
        var csproj = File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "../../../../../src/EagleEye.App/EagleEye.App.csproj"));
        var version = System.Text.RegularExpressions.Regex.Match(csproj, "<Version>([^<]+)</Version>").Groups[1].Value;
        if (version.Contains('-')) return;
        Assert.True(WhatsNew.Notes.Any(n => n.Version == version), $"What's New has notes for {version}");
    }

    public static void WatchRulesWaitForEmptyPlaceholder() =>
        Assert.True(Watch.WatchRules.StillDownloading(0, partFileExists: false) && Watch.WatchRules.StillDownloading(10, partFileExists: true)
                    && !Watch.WatchRules.StillDownloading(10, partFileExists: false), "placeholder / .part file means not done");
}
