using System.Text.Json;

namespace EagleEye.Core.Updates;

/// <summary>The newest published Eagle Eye, read from the GitHub "latest release" answer.</summary>
/// <param name="Sha256">The checksum of EagleEye.exe from the release page. Without it, Eagle Eye does not update.</param>
public sealed record ReleaseInfo(string Version, string ExeUrl, long Size, string? Sha256, string Notes)
{
    public const string ExeName = "EagleEye.exe";

    /// <summary>Reads the GitHub API answer. Returns null when the release has no EagleEye.exe.</summary>
    public static ReleaseInfo? Parse(string json)
    {
        using var doc = JsonDocument.Parse(json);
        var root = doc.RootElement;
        if (root.TryGetProperty("draft", out var draft) && draft.GetBoolean()) return null;
        if (root.TryGetProperty("prerelease", out var pre) && pre.GetBoolean()) return null;
        var version = (root.GetProperty("tag_name").GetString() ?? "").TrimStart('v', 'V');
        var notes = root.TryGetProperty("body", out var body) ? body.GetString() ?? "" : "";
        foreach (var asset in root.GetProperty("assets").EnumerateArray())
        {
            if (!string.Equals(asset.GetProperty("name").GetString(), ExeName, StringComparison.OrdinalIgnoreCase)) continue;
            var digest = asset.TryGetProperty("digest", out var d) ? d.GetString() : null;
            var sha = digest is not null && digest.StartsWith("sha256:", StringComparison.OrdinalIgnoreCase)
                ? digest[7..].ToLowerInvariant()
                : null;
            return new ReleaseInfo(version, asset.GetProperty("browser_download_url").GetString()!,
                asset.GetProperty("size").GetInt64(), sha is { Length: 64 } ? sha : null, notes);
        }
        return null;
    }

    /// <summary>True when <paramref name="candidate"/> is a newer version than <paramref name="current"/>.
    /// A test version ("1.0.0-test") counts as older than the same number without a tag.</summary>
    public static bool IsNewer(string candidate, string current)
    {
        var (a, aTag) = Split(candidate);
        var (b, bTag) = Split(current);
        if (a is null || b is null) return false;
        var c = a.CompareTo(b);
        return c > 0 || (c == 0 && aTag.Length == 0 && bTag.Length > 0);
    }

    private static (Version?, string) Split(string text)
    {
        var dash = text.IndexOf('-');
        var number = dash < 0 ? text : text[..dash];
        var tag = dash < 0 ? "" : text[(dash + 1)..];
        return (System.Version.TryParse(number, out var v) ? new Version(v.Major, v.Minor, Math.Max(0, v.Build)) : null, tag);
    }

    /// <summary>The release notes as at most <paramref name="max"/> short lines ("- " bullets only).</summary>
    public IReadOnlyList<string> NoteLines(int max = 6) => Notes.Split('\n')
        .Select(l => l.Trim())
        .Where(l => l.StartsWith("- ", StringComparison.Ordinal) || l.StartsWith("* ", StringComparison.Ordinal))
        .Select(l => l[2..].Trim())
        .Take(max)
        .ToList();
}
