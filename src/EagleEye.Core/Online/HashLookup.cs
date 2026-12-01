using System.Globalization;
using System.Text.Json;
using EagleEye.Core.Scanning;

namespace EagleEye.Core.Online;

public enum HashKind { None, Md5, Sha1, Sha256 }

/// <summary>
/// File fingerprints (hashes) and the answers of the two public lists Eagle Eye asks, only after the user clicks:
/// CIRCL hashlookup (known safe software) and the Team Cymru Malware Hash Registry (known harmful files).
/// Only the fingerprint is sent, never the file or its name.
/// </summary>
public static class HashLookup
{
    /// <summary>The hash type, by length, after <see cref="Normalize"/>.</summary>
    public static HashKind KindOf(string hash) => hash.Length switch
    {
        32 => HashKind.Md5,
        40 => HashKind.Sha1,
        64 => HashKind.Sha256,
        _ => HashKind.None,
    };

    /// <summary>Lower-case hex without spaces or a "sha256:" prefix; empty when the text is not a hash.</summary>
    public static string Normalize(string text)
    {
        var t = text.Trim();
        var colon = t.IndexOf(':');
        if (colon >= 0 && colon < 8) t = t[(colon + 1)..];
        t = new string(t.Where(c => !char.IsWhiteSpace(c)).ToArray()).ToLowerInvariant();
        return t.All(Uri.IsHexDigit) && KindOf(t) != HashKind.None ? t : "";
    }

    public static string CirclPath(HashKind kind, string hash) => kind switch
    {
        HashKind.Md5 => "md5/" + hash,
        HashKind.Sha1 => "sha1/" + hash,
        _ => "sha256/" + hash,
    };

    /// <summary>Reads a CIRCL hashlookup answer. Status 404 means the hash is not on the list.</summary>
    public static OnlineFacts ParseCircl(int status, string body)
    {
        if (status == 404) return new OnlineFacts(OnlineState.NotListed);
        if (status != 200) return new OnlineFacts(OnlineState.Failed);
        try
        {
            using var doc = JsonDocument.Parse(body);
            var root = doc.RootElement;
            if (root.TryGetProperty("KnownMalicious", out var bad) && bad.ValueKind == JsonValueKind.String && bad.GetString()!.Length > 0)
                return new OnlineFacts(OnlineState.KnownBad);
            string? product = null;
            if (root.TryGetProperty("ProductCode", out var pc) && pc.ValueKind == JsonValueKind.Object &&
                pc.TryGetProperty("ProductName", out var name) && name.ValueKind == JsonValueKind.String)
                product = name.GetString();
            return new OnlineFacts(OnlineState.KnownSafe, Product: string.IsNullOrWhiteSpace(product) ? null : product!.Trim());
        }
        catch (JsonException)
        {
            return new OnlineFacts(OnlineState.Failed);
        }
    }

    /// <summary>
    /// Reads the Team Cymru answer: a TXT record "&lt;last seen, unix time&gt; &lt;detection %&gt;", asked through
    /// DNS over HTTPS (JSON). No answer (status 3, NXDOMAIN) means the hash is not on the list.
    /// </summary>
    public static OnlineFacts ParseCymru(string dnsJson)
    {
        try
        {
            using var doc = JsonDocument.Parse(dnsJson);
            var root = doc.RootElement;
            var status = root.TryGetProperty("Status", out var s) ? s.GetInt32() : -1;
            if (status == 3) return new OnlineFacts(OnlineState.NotListed);
            if (status != 0) return new OnlineFacts(OnlineState.Failed);
            if (!root.TryGetProperty("Answer", out var answers) || answers.GetArrayLength() == 0)
                return new OnlineFacts(OnlineState.NotListed);
            foreach (var answer in answers.EnumerateArray())
            {
                if (!answer.TryGetProperty("data", out var data)) continue;
                var parts = data.GetString()?.Trim('"').Split(' ', StringSplitOptions.RemoveEmptyEntries) ?? Array.Empty<string>();
                if (parts.Length == 2 && int.TryParse(parts[1], NumberStyles.Integer, CultureInfo.InvariantCulture, out var percent))
                    return percent > 0 ? new OnlineFacts(OnlineState.KnownBad, percent) : new OnlineFacts(OnlineState.NotListed);
            }
            return new OnlineFacts(OnlineState.NotListed);
        }
        catch (Exception ex) when (ex is JsonException or InvalidOperationException or FormatException)
        {
            return new OnlineFacts(OnlineState.Failed);
        }
    }

    /// <summary>Joins both answers: a harmful listing wins, then a safe listing.</summary>
    public static OnlineFacts Combine(OnlineFacts circl, OnlineFacts cymru)
    {
        if (cymru.State == OnlineState.KnownBad) return cymru;
        if (circl.State == OnlineState.KnownBad) return circl;
        if (circl.State == OnlineState.KnownSafe) return circl;
        if (circl.State == OnlineState.Failed && cymru.State == OnlineState.Failed) return circl;
        return new OnlineFacts(OnlineState.NotListed);
    }
}
