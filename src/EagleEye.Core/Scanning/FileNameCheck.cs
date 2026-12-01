namespace EagleEye.Core.Scanning;

/// <summary>Tricks in a file name that make a program look like a document.</summary>
public sealed record NameTrick(NameTrickKind Kind, string ShownName);

public enum NameTrickKind
{
    /// <summary>"photo.jpg.exe": Windows hides ".exe", so the user sees "photo.jpg".</summary>
    DoubleExtension,
    /// <summary>Many spaces before the real extension push it out of sight.</summary>
    HiddenExtension,
    /// <summary>Invisible text-direction characters turn "gpj.exe" into "exe.jpg" on screen.</summary>
    ReversedText,
}

public static class FileNameCheck
{
    // Invisible characters are written as \u escapes on purpose: as real characters they would hide in the code.
    private static readonly char[] DirectionMarks =
    {
        '\u202A', '\u202B', '\u202C', '\u202D', '\u202E', '\u2066', '\u2067', '\u2068', '\u2069', '\u200E', '\u200F',
    };

    private static readonly char[] Padding = { ' ', '_', '\u00A0', '\u3000' };
    private const int MinPadding = 5;

    /// <summary>The name trick in a file name, or null when the name is honest.</summary>
    public static NameTrick? Find(string fileName)
    {
        if (fileName.IndexOfAny(DirectionMarks) >= 0)
            return new NameTrick(NameTrickKind.ReversedText, new string(fileName.Where(c => Array.IndexOf(DirectionMarks, c) < 0).ToArray()));

        var lastDot = fileName.LastIndexOf('.');
        if (lastDot <= 0) return null;
        var extension = fileName[(lastDot + 1)..];
        if (FileKinds.Of(extension) != FileKind.RunsCode) return null;
        var stem = fileName[..lastDot];

        var visible = stem.TrimEnd(Padding);
        if (stem.Length - visible.Length >= MinPadding)
            return new NameTrick(NameTrickKind.HiddenExtension, visible);

        var innerDot = stem.LastIndexOf('.');
        if (innerDot > 0 && FileKinds.Of(stem[(innerDot + 1)..].TrimEnd()) is FileKind.Document or FileKind.Container)
            return new NameTrick(NameTrickKind.DoubleExtension, stem);
        return null;
    }
}

