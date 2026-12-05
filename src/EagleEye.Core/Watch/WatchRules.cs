namespace EagleEye.Core.Watch;

/// <summary>Small decisions for the three watches (Downloads Watch, USB Drive Check, Copied Link Check).</summary>
public static class WatchRules
{
    /// <summary>Endings that browsers use while a download is still running. Eagle Eye waits for the real file.</summary>
    private static readonly HashSet<string> UnfinishedEndings = new(StringComparer.OrdinalIgnoreCase)
    {
        ".crdownload", ".part", ".partial", ".download", ".opdownload", ".tmp", ".temp", ".!ut", ".aria2",
    };

    private static readonly HashSet<string> SkipNames = new(StringComparer.OrdinalIgnoreCase)
    {
        "desktop.ini", "thumbs.db", ".ds_store",
    };

    /// <summary>True for a file name in Downloads that Downloads Watch should check (not a running download or a Windows file).</summary>
    public static bool ShouldCheckDownload(string fileName)
    {
        if (string.IsNullOrWhiteSpace(fileName)) return false;
        if (SkipNames.Contains(fileName)) return false;
        if (fileName.StartsWith("~$", StringComparison.Ordinal)) return false;
        var ending = Path.GetExtension(fileName);
        return !UnfinishedEndings.Contains(ending);
    }

    /// <summary>
    /// True while a browser is still busy with a file in Downloads: Firefox first makes an empty file with the final
    /// name and writes into "name.part" beside it. Eagle Eye waits for the real file.
    /// </summary>
    public static bool StillDownloading(long size, bool partFileExists) => size == 0 || partFileExists;

    /// <summary>The longest text that still counts as one copied link.</summary>
    public const int MaxLinkLength = 2048;

    /// <summary>
    /// The link in copied text, or null. Only text that is one web link on its own counts (a copied address,
    /// not a paragraph that has a link in it), so Copied Link Check stays quiet while you copy normal text.
    /// </summary>
    public static string? CopiedLink(string? text)
    {
        if (text is null) return null;
        var link = text.Trim().Trim('<', '>', '"', '\'');
        if (link.Length is < 8 or > MaxLinkLength) return null;
        if (link.Any(char.IsWhiteSpace)) return null;
        var web = link.StartsWith("https://", StringComparison.OrdinalIgnoreCase)
                  || link.StartsWith("http://", StringComparison.OrdinalIgnoreCase)
                  || link.StartsWith("www.", StringComparison.OrdinalIgnoreCase);
        if (!web) return null;
        var withScheme = link.StartsWith("www.", StringComparison.OrdinalIgnoreCase) ? "https://" + link : link;
        return Uri.TryCreate(withScheme, UriKind.Absolute, out var uri) && uri.Host.Contains('.') ? link : null;
    }
}
