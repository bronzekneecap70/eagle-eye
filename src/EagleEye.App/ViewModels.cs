using System.Windows;
using EagleEye.Core.Scanning;

namespace EagleEye.App;

/// <summary>One line of a report on screen: an icon and a color for its level, so the meaning never depends on color alone.</summary>
public sealed record FindingRow(string Label, string Result, string Help, FindingLevel Level, bool CanCopy = false)
{
    public string Icon => Level switch
    {
        FindingLevel.Good => "✔",
        FindingLevel.Warning => "!",
        FindingLevel.Danger => "✖",
        _ => "•",
    };

    public string BrushKey => Level switch
    {
        FindingLevel.Good => "OkBrush",
        FindingLevel.Warning => "WarnBrush",
        FindingLevel.Danger => "DangerBrush",
        _ => "MutedBrush",
    };

    public string LevelHelp => Level switch
    {
        FindingLevel.Good => "Good sign.",
        FindingLevel.Warning => "Warning sign.",
        FindingLevel.Danger => "Strong sign of harm.",
        _ => "For your information.",
    };

    public Visibility CopyVisibility => CanCopy ? Visibility.Visible : Visibility.Collapsed;

    public static string FileLabel(Check check) => check switch
    {
        Check.Antivirus => "Antivirus",
        Check.FileType => "File type",
        Check.FileName => "File name",
        Check.Signature => "Maker",
        Check.Origin => "Came from",
        Check.Archive => "Inside",
        Check.Online => "Online lists",
        _ => "Fingerprint",
    };

    public static string LinkLabel(Check check) => check switch
    {
        Check.FileName => "File name",
        Check.FileType => "Download",
        Check.Online => "Link",
        _ => "Website",
    };
}

public sealed record QuarantineRow(Services.QuarantineEntry Entry)
{
    public string Name => Entry.Name;
    public string When => $"Moved {Entry.Moved:d MMM yyyy, HH:mm}";
    public VerdictLevel Verdict => Entry.Verdict;
}

public sealed record HistoryRow(Services.HistoryEntry Entry)
{
    public string Name => Entry.Name;
    public string When => Entry.When.Date == DateTime.Today ? $"Today, {Entry.When:HH:mm}" : $"{Entry.When:d MMM yyyy, HH:mm}";
    public string Kind => Entry.IsLink ? "Link" : Entry.IsFolder ? "Folder" : "File";
    public string Headline => Entry.Headline;
    public VerdictLevel Verdict => Entry.Verdict;
    public bool IsLink => Entry.IsLink;
}

/// <summary>One file in a folder scan. File is the scan behind it (kept as object so the page code owns its type).</summary>
public sealed record FolderRow(string Name, VerdictLevel Verdict, string Headline, bool CanQuarantine, object File)
{
    public Visibility QuarantineVisibility => CanQuarantine ? Visibility.Visible : Visibility.Collapsed;
}
