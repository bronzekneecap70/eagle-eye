using EagleEye.Core.Scanning;

namespace EagleEye.Core.Tests;

public static class FolderTests
{
    private static readonly VerdictLevel C = VerdictLevel.Cleared, S = VerdictLevel.Suspect, T = VerdictLevel.Threat, N = VerdictLevel.NotChecked;

    public static void WorstFileDecides()
    {
        Assert.Equal(T, FolderVerdict.Level(new[] { C, S, T }));
        Assert.Equal(S, FolderVerdict.Level(new[] { C, S, N }));
        Assert.Equal(N, FolderVerdict.Level(new[] { C, N }));
        Assert.Equal(C, FolderVerdict.Level(new[] { C, C }));
        Assert.Equal(N, FolderVerdict.Level(Array.Empty<VerdictLevel>()));
    }

    public static void HeadlineCountsProblems()
    {
        Assert.Equal("1 threat and 2 suspect files in 5 files.", FolderVerdict.Headline(new[] { T, S, S, C, C }, 0, false));
        Assert.Equal("2 threats in 2 files.", FolderVerdict.Headline(new[] { T, T }, 0, false));
        Assert.Equal("No threats in 1 file.", FolderVerdict.Headline(new[] { C }, 0, false));
        Assert.Equal("No warning signs in 2 files, but the antivirus did not scan 1.", FolderVerdict.Headline(new[] { C, N }, 0, false));
    }

    public static void HeadlineNamesSkippedFilesAndLimit()
    {
        Assert.Equal("No threats in 2 files. 1 file could not be read. Stopped at 500 files.",
            FolderVerdict.Headline(new[] { C, C }, 1, true));
        Assert.Equal("No files to check.", FolderVerdict.Headline(Array.Empty<VerdictLevel>(), 0, false));
    }
}
