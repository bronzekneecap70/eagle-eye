namespace EagleEye.Core.Scanning;

/// <summary>The verdict for a whole folder: the worst file decides, and one line counts the problems.</summary>
public static class FolderVerdict
{
    /// <summary>A folder scan stops after this many files, so a full drive does not run for hours.</summary>
    public const int MaxFiles = 500;

    public static VerdictLevel Level(IReadOnlyCollection<VerdictLevel> files) =>
        files.Contains(VerdictLevel.Threat) ? VerdictLevel.Threat
        : files.Contains(VerdictLevel.Suspect) ? VerdictLevel.Suspect
        : files.Count == 0 || files.Contains(VerdictLevel.NotChecked) ? VerdictLevel.NotChecked
        : VerdictLevel.Cleared;

    /// <param name="files">The verdict of every file that was read.</param>
    /// <param name="unreadable">Files that Windows did not let Eagle Eye read.</param>
    /// <param name="stoppedAtLimit">True when the folder had more than <see cref="MaxFiles"/> files.</param>
    public static string Headline(IReadOnlyCollection<VerdictLevel> files, int unreadable, bool stoppedAtLimit)
    {
        var threats = files.Count(l => l == VerdictLevel.Threat);
        var suspects = files.Count(l => l == VerdictLevel.Suspect);
        var notChecked = files.Count(l => l == VerdictLevel.NotChecked);
        var total = Count(files.Count, "file");

        var text = files.Count == 0 ? "No files to check."
            : threats + suspects > 0 ? $"{Join(Count(threats, "threat"), Count(suspects, "suspect file"))} in {total}."
            : notChecked > 0 ? $"No warning signs in {total}, but the antivirus did not scan {notChecked}."
            : $"No threats in {total}.";
        if (unreadable > 0) text += $" {Count(unreadable, "file")} could not be read.";
        if (stoppedAtLimit) text += $" Stopped at {MaxFiles} files.";
        return text;
    }

    private static string Count(int n, string noun) => n == 0 ? "" : n == 1 ? $"1 {noun}" : $"{n} {noun}s";

    private static string Join(string a, string b) => a.Length == 0 ? b : b.Length == 0 ? a : $"{a} and {b}";
}
