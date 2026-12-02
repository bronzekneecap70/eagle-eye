using EagleEye.Core.Scanning;

namespace EagleEye.Core;

/// <summary>
/// What Agent Talon says. He speaks in the first person, calm and short, like a bodyguard.
/// The program shows every line in capital letters.
/// </summary>
public static class TalonLines
{
    public const string Catchphrase = "Not on my watch.";

    /// <summary>Rotating lines while nothing else is going on.</summary>
    public static readonly IReadOnlyList<string> Idle = new[]
    {
        "I check it first. You open it second.",
        "Every file gets a pat-down.",
        "Free skins are never free.",
        "If the file says \"crack\", I say no.",
        "Trust the maker, not the file name.",
        "Stay behind me. I take the first look.",
        "Sunglasses on. Threats off.",
        "Unknown file? I'll handle it.",
        "Read the ending. .exe means program.",
        "I never leave the briefcase. Or your PC.",
        "Your files stay here. I only share fingerprints, and only when you say so.",
    };

    // ---------- Watches (Downloads Watch, USB Drive Check, Copied Link Check) ----------

    public const string WatchPage = "I watch the doors while you work.";
    public const string DownloadsOn = "Downloads Watch on. New files meet me first.";
    public const string UsbOn = "USB Drive Check on. I'll ask before I sweep a drive.";
    public const string LinksOn = "Copied Link Check on. I read the address, nothing else.";
    public const string WatchOff = "Watch off. Stand down.";
    public const string UsbArrived = "New drive on the scene. Want me to sweep it?";
    public const string InTray = "Still on watch. Find me down by the clock.";

    public static readonly IReadOnlyList<string> Watch = new[]
    {
        WatchPage, DownloadsOn, UsbOn, LinksOn, WatchOff, UsbArrived, InTray,
    };

    public static string ForVerdict(VerdictLevel level) => level switch
    {
        VerdictLevel.Cleared => "File cleared. You may proceed.",
        VerdictLevel.Suspect => "Something is off. Proceed with caution.",
        VerdictLevel.Threat => "Not on my watch. Put it in quarantine.",
        _ => "My scanner could not run. I can't clear this one.",
    };

    public static string ForLink(VerdictLevel level) => level switch
    {
        VerdictLevel.Cleared => "Link checked. No warning signs.",
        VerdictLevel.Suspect => "I don't like this link. Be careful.",
        VerdictLevel.Threat => "Do not click that. Not on my watch.",
        _ => "Give me a real link and I'll check it.",
    };

    /// <summary>Holiday lines: the first one is the owner-approved line, then extras in the same voice.</summary>
    public static IReadOnlyList<string> ForHoliday(Holiday holiday) => holiday switch
    {
        Holiday.Halloween => new[] { "I'm undercover. Coo.", "Trick or treat? I scan the treats first.", "Nothing scares me. Except .scr files." },
        Holiday.Christmas => new[] { "Santa's route is secure.", "I checked the list twice. Then I scanned it.", "Unwrap gifts, not unknown programs." },
        Holiday.NewYear => new[] { "Countdown secured. Happy New Year.", "New year. Same rule: scan first.", "My resolution: zero threats." },
        Holiday.Valentine => new[] { "For your eyes only.", "Roses are red. Threats are blocked.", "My heart is guarded. So is your PC." },
        Holiday.StPatrick => new[] { "Four-leaf clover: cleared.", "Luck is not a security plan.", "Green means cleared." },
        Holiday.Easter => new[] { "Egg cleared. You may proceed.", "I check every basket.", "Hidden eggs are fine. Hidden programs are not." },
        Holiday.July4 => new[] { "Freedom secured. Happy Fourth.", "Fireworks outside. Firewall inside.", "I salute every cleared file." },
        Holiday.Thanksgiving => new[] { "The turkey is in protection. No comment.", "I'm thankful for signed files.", "Stuff the turkey, not your Downloads folder." },
        _ => Array.Empty<string>(),
    };
}
