using System.IO;
using EagleEye.Core.Scanning;

namespace EagleEye.App.Scanning;

/// <summary>
/// Reads the "downloaded from the internet" mark that Windows adds to a downloaded file (the Zone.Identifier stream).
/// Only the website's name is kept, never the full address.
/// </summary>
public static class Origin
{
    public static OriginFacts Read(string path)
    {
        string text;
        try
        {
            text = File.ReadAllText(path + ":Zone.Identifier");
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or NotSupportedException or ArgumentException)
        {
            return OriginFacts.Unknown;
        }
        return Parse(text);
    }

    internal static OriginFacts Parse(string text)
    {
        int? zone = null;
        string? host = null;
        foreach (var raw in text.Split('\n'))
        {
            var line = raw.Trim();
            if (line.StartsWith("ZoneId=", StringComparison.OrdinalIgnoreCase) && int.TryParse(line[7..], out var z)) zone = z;
            else if (line.StartsWith("HostUrl=", StringComparison.OrdinalIgnoreCase)) host ??= HostOf(line[8..]);
            else if (line.StartsWith("ReferrerUrl=", StringComparison.OrdinalIgnoreCase)) host ??= HostOf(line[12..]);
        }
        return new OriginFacts(zone, host);
    }

    private static string? HostOf(string url) =>
        Uri.TryCreate(url, UriKind.Absolute, out var uri) && uri.Scheme is "http" or "https" && uri.Host.Length > 0
            ? uri.Host.ToLowerInvariant()
            : null;
}
