namespace EagleEye.Core;

/// <summary>
/// The "What's New" pop-up after an update (family rule 24). One short list per version, newest first.
/// A new user sees nothing; an updated copy sees every version it has not seen yet.
/// </summary>
public static class WhatsNew
{
    public static readonly IReadOnlyList<(string Version, string[] Lines)> Notes = new[]
    {
        ("1.1.2", new[]
        {
            "Now built on .NET 10, Microsoft's current long-term version, so it gets Windows security fixes again (support for .NET 8 ended in November 2026).",
        }),
        ("1.1.1", new[]
        {
            "Downloads Watch waits until a download is really finished. Firefox downloads no longer give an extra pop-up for an empty file.",
            "New: this What's New window after each update.",
        }),
        ("1.1.0", new[]
        {
            "New Watch tab: Downloads Watch, USB Drive Check and Copied Link Check. Each one is off until you turn it on.",
            "Start with Windows (optional), so the watches keep working after a restart.",
        }),
    };

    /// <summary>The lines to show, or an empty list when nothing should show.</summary>
    /// <param name="lastSeen">The version saved the last time, or null when nothing was saved.</param>
    /// <param name="existingUser">True when Eagle Eye ran on this PC before (its data folder was there at start).</param>
    public static IReadOnlyList<string> LinesFor(string current, string? lastSeen, bool existingUser)
    {
        if (current.Contains('-')) return Array.Empty<string>(); // test builds
        if (lastSeen == current) return Array.Empty<string>();
        if (lastSeen is null && !existingUser) return Array.Empty<string>(); // a new user: no "what's new"
        var lines = new List<string>();
        foreach (var (version, notes) in Notes)
        {
            if (Compare(version, current) > 0) continue; // notes for a newer version than this program
            if (lastSeen is not null ? Compare(version, lastSeen) <= 0 : version != current) continue;
            lines.AddRange(notes);
        }
        return lines;
    }

    private static int Compare(string a, string b) =>
        Version.TryParse(a.Split('-')[0], out var x) && Version.TryParse(b.Split('-')[0], out var y) ? x.CompareTo(y) : string.CompareOrdinal(a, b);
}
