using EagleEye.Core.Scanning;

namespace EagleEye.Core.Links;

/// <summary>The verdict for a download link. Checked offline: the link is never opened or sent anywhere.</summary>
public sealed record LinkVerdictResult(VerdictLevel Level, string Headline, string? Host, IReadOnlyList<Finding> Findings);

public static class LinkCheck
{
    /// <summary>Official sites that fake download pages copy most (gaming, drivers, payment).</summary>
    private static readonly Dictionary<string, string[]> Brands = new(StringComparer.OrdinalIgnoreCase)
    {
        ["steam"] = new[] { "steampowered.com", "steamcommunity.com", "steamstatic.com", "steam-chat.com", "steamgames.com" },
        ["steampowered"] = new[] { "steampowered.com" },
        ["steamcommunity"] = new[] { "steamcommunity.com" },
        ["discord"] = new[] { "discord.com", "discord.gg", "discordapp.com", "discordapp.net", "discord.media" },
        ["epicgames"] = new[] { "epicgames.com", "unrealengine.com" },
        ["roblox"] = new[] { "roblox.com", "rbxcdn.com" },
        ["minecraft"] = new[] { "minecraft.net" },
        ["riotgames"] = new[] { "riotgames.com", "leagueoflegends.com", "playvalorant.com" },
        ["battle"] = new[] { "battle.net", "blizzard.com" },
        ["blizzard"] = new[] { "blizzard.com", "battle.net" },
        ["ubisoft"] = new[] { "ubisoft.com", "ubi.com" },
        ["ea"] = new[] { "ea.com" },
        ["xbox"] = new[] { "xbox.com", "microsoft.com" },
        ["microsoft"] = new[] { "microsoft.com", "live.com", "windows.com", "office.com", "msn.com" },
        ["nvidia"] = new[] { "nvidia.com", "geforce.com" },
        ["geforce"] = new[] { "geforce.com", "nvidia.com" },
        ["amd"] = new[] { "amd.com" },
        ["intel"] = new[] { "intel.com" },
        ["paypal"] = new[] { "paypal.com", "paypal.me" },
        ["google"] = new[] { "google.com", "googleusercontent.com", "gstatic.com", "youtube.com" },
        ["github"] = new[] { "github.com", "githubusercontent.com", "github.io" },
        ["twitch"] = new[] { "twitch.tv" },
        ["spotify"] = new[] { "spotify.com" },
        ["obsproject"] = new[] { "obsproject.com" },
    };

    private static readonly HashSet<string> Shorteners = new(StringComparer.OrdinalIgnoreCase)
    {
        "bit.ly", "tinyurl.com", "t.co", "goo.gl", "is.gd", "cutt.ly", "rb.gy", "shorturl.at", "ow.ly", "tiny.cc",
        "rebrand.ly", "t.ly", "s.id", "v.gd", "buff.ly", "adf.ly", "linktr.ee", "lnkd.in",
    };

    private static readonly HashSet<string> OpenFileHosts = new(StringComparer.OrdinalIgnoreCase)
    {
        "mediafire.com", "mega.nz", "mega.io", "dropbox.com", "dropboxusercontent.com", "drive.google.com", "1drv.ms",
        "wetransfer.com", "we.tl", "sendspace.com", "gofile.io", "pixeldrain.com", "anonfiles.com", "file.io", "transfer.sh",
        "catbox.moe", "4shared.com", "zippyshare.com", "uploadhaven.com", "krakenfiles.com",
        "cdn.discordapp.com", "media.discordapp.net",
    };

    /// <summary>Endings that cost almost nothing, or that look like file types (".zip", ".mov").</summary>
    private static readonly HashSet<string> RiskyEndings = new(StringComparer.OrdinalIgnoreCase)
    {
        "zip", "mov", "top", "xyz", "tk", "ml", "ga", "cf", "gq", "click", "country", "kim", "work", "rest", "cam", "monster", "sbs", "cfd",
    };

    public static LinkVerdictResult Check(string input)
    {
        var text = input.Trim();
        var findings = new List<Finding>();
        if (text.Length == 0)
            return new(VerdictLevel.NotChecked, "Paste a link first.", null, findings);

        var schemeEnd = text.IndexOf("://", StringComparison.Ordinal);
        var scheme = schemeEnd > 0 ? text[..schemeEnd] : null;
        if (scheme is null && text.Contains(':') && !text.Contains('.'))
            scheme = text[..text.IndexOf(':')];
        if (scheme is not null && !scheme.Equals("http", StringComparison.OrdinalIgnoreCase) && !scheme.Equals("https", StringComparison.OrdinalIgnoreCase))
        {
            findings.Add(new(Scanning.Check.Online, FindingLevel.Danger, $"Not a web link ({scheme.ToLowerInvariant()}:)",
                "Download links start with https://. This kind of link can run code or open files on your PC."));
            return new(VerdictLevel.Threat, findings[0].Result, null, findings);
        }

        if (!Uri.TryCreate(scheme is null ? "https://" + text : text, UriKind.Absolute, out var uri) || string.IsNullOrEmpty(uri.Host))
            return new(VerdictLevel.NotChecked, "This does not look like a link.", null, findings);

        var host = uri.IdnHost.ToLowerInvariant();
        var shownHost = uri.Host.ToLowerInvariant();
        var registered = Domains.Registered(host);

        if (!string.IsNullOrEmpty(uri.UserInfo))
            findings.Add(new(Scanning.Check.Origin, FindingLevel.Danger, $"The real website is {shownHost}",
                $"Everything before the @ is ignored. \"{uri.UserInfo}\" is only there to fool you. The link really goes to {shownHost}."));

        if (scheme is not null && scheme.Equals("http", StringComparison.OrdinalIgnoreCase))
            findings.Add(new(Scanning.Check.Origin, FindingLevel.Warning, "Not secure (http, not https)",
                "Nothing protects this download on its way to you. Someone on the network can swap the file."));

        if (uri.HostNameType is UriHostNameType.IPv4 or UriHostNameType.IPv6)
            findings.Add(new(Scanning.Check.Origin, FindingLevel.Warning, "A number instead of a website name",
                "Real stores and makers use a name. A bare number hides who runs the server."));

        if (host.Split('.').Any(l => l.StartsWith("xn--", StringComparison.Ordinal)))
            findings.Add(new(Scanning.Check.Origin, FindingLevel.Warning, $"Lookalike letters in the name ({host})",
                $"The name uses letters from other alphabets, so \"{shownHost}\" can look like a site you know but is a different site."));

        if (LookalikeOf(registered) is { } brand)
            findings.Add(new(Scanning.Check.Origin, FindingLevel.Danger, $"Pretends to be {brand}",
                $"The site name looks like {brand}, but {registered} is not an official {brand} site. Fake download pages do this."));

        if (Shorteners.Contains(host))
            findings.Add(new(Scanning.Check.Origin, FindingLevel.Warning, "A short link hides the real address",
                "You cannot see where this link goes before you open it."));

        if (OpenFileHosts.Contains(host) || OpenFileHosts.Contains(registered))
            findings.Add(new(Scanning.Check.Origin, FindingLevel.Info, "A file sharing site",
                "Anyone can upload files there. Check who shared the link with you."));

        var ending = host.Split('.')[^1];
        if (RiskyEndings.Contains(ending))
            findings.Add(new(Scanning.Check.Origin, FindingLevel.Warning, $"Risky site ending (.{ending})",
                ending is "zip" or "mov"
                    ? $"\".{ending}\" is a site ending here, not a file. It makes a website look like a download."
                    : $"Many short-lived scam sites use .{ending}, because these names cost almost nothing."));

        if (host.Split('.').Length > 5)
            findings.Add(new(Scanning.Check.Origin, FindingLevel.Warning, "A very long site name",
                "Long chains of words before the real name try to hide it. The real site is " + registered + "."));

        var fileName = Uri.UnescapeDataString(uri.Segments[^1]);
        if (fileName.Contains('.'))
        {
            if (FileNameCheck.Find(fileName) is { } trick)
                findings.Add(new(Scanning.Check.FileName, trick.Kind == NameTrickKind.ReversedText ? FindingLevel.Danger : FindingLevel.Warning,
                    $"Fake file name: {fileName.Trim()}", "The file name hides that it is a program."));
            else if (FileKinds.Of(Path.GetExtension(fileName)) == FileKind.RunsCode)
                findings.Add(new(Scanning.Check.FileType, FindingLevel.Info, $"Downloads a program ({Path.GetExtension(fileName).ToLowerInvariant()})",
                    "Programs can change your PC. Scan the file with Eagle Eye before you open it."));
        }

        var level = findings.Any(f => f.Level == FindingLevel.Danger) ? VerdictLevel.Threat
            : findings.Any(f => f.Level == FindingLevel.Warning) ? VerdictLevel.Suspect
            : VerdictLevel.Cleared;
        var headline = level switch
        {
            VerdictLevel.Threat => findings.First(f => f.Level == FindingLevel.Danger).Result,
            VerdictLevel.Suspect => findings.First(f => f.Level == FindingLevel.Warning).Result,
            _ => $"No warning signs. The link goes to {registered}.",
        };
        return new(level, headline, registered, findings);
    }

    /// <summary>
    /// The brand a domain copies, or null. A copy uses the brand as one word of its name ("discord-nitro.gift")
    /// or misspells an official name by one letter ("dlscord.com", "steamcommunlty.com").
    /// </summary>
    internal static string? LookalikeOf(string registered)
    {
        var words = Domains.Label(registered).Split('-', StringSplitOptions.RemoveEmptyEntries);
        foreach (var (brand, official) in Brands)
        {
            if (official.Contains(registered, StringComparer.OrdinalIgnoreCase)) return null;
            var usesBrand = brand.Length >= 4 && words.Contains(brand, StringComparer.OrdinalIgnoreCase);
            var misspelled = words.Any(w => w.Length >= 6 && official.Any(o => Domains.EditDistance(w, Domains.Label(o)) == 1));
            if (usesBrand || misspelled) return Display(brand);
        }
        return null;
    }

    private static string Display(string brand) => brand switch
    {
        "steam" or "steampowered" or "steamcommunity" => "Steam",
        "epicgames" => "Epic Games",
        "riotgames" => "Riot Games",
        "battle" or "blizzard" => "Battle.net",
        "geforce" or "nvidia" => "NVIDIA",
        "amd" => "AMD",
        "obsproject" => "OBS",
        "paypal" => "PayPal",
        "github" => "GitHub",
        "xbox" => "Xbox",
        _ => char.ToUpperInvariant(brand[0]) + brand[1..],
    };
}
