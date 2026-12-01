namespace EagleEye.Core.Links;

/// <summary>Domain helpers: the registered name of a host ("store.steampowered.com" -> "steampowered.com").</summary>
public static class Domains
{
    /// <summary>Two-part endings where the name sits one level lower ("example.co.uk").</summary>
    private static readonly HashSet<string> TwoPartEndings = new(StringComparer.OrdinalIgnoreCase)
    {
        "co.uk", "org.uk", "ac.uk", "gov.uk", "com.au", "net.au", "org.au", "co.nz", "co.jp", "ne.jp", "or.jp",
        "com.br", "com.mx", "com.ar", "com.tr", "com.cn", "com.tw", "com.hk", "co.kr", "co.in", "co.za", "com.sg",
    };

    public static string Registered(string host)
    {
        var labels = host.TrimEnd('.').Split('.');
        if (labels.Length <= 2) return host.TrimEnd('.').ToLowerInvariant();
        var lastTwo = $"{labels[^2]}.{labels[^1]}";
        var take = TwoPartEndings.Contains(lastTwo) ? 3 : 2;
        return string.Join('.', labels[^take..]).ToLowerInvariant();
    }

    /// <summary>The name part of a registered domain, without the ending ("steampowered.com" -> "steampowered").</summary>
    public static string Label(string registered) => registered.Split('.')[0];

    /// <summary>Number of single-letter edits between two words (Levenshtein distance).</summary>
    public static int EditDistance(string a, string b)
    {
        var previous = new int[b.Length + 1];
        var current = new int[b.Length + 1];
        for (var j = 0; j <= b.Length; j++) previous[j] = j;
        for (var i = 1; i <= a.Length; i++)
        {
            current[0] = i;
            for (var j = 1; j <= b.Length; j++)
            {
                var cost = a[i - 1] == b[j - 1] ? 0 : 1;
                current[j] = Math.Min(Math.Min(current[j - 1] + 1, previous[j] + 1), previous[j - 1] + cost);
            }
            (previous, current) = (current, previous);
        }
        return previous[b.Length];
    }
}
