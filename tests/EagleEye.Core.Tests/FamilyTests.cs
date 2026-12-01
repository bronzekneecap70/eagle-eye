using EagleEye.Core.Scanning;

namespace EagleEye.Core.Tests;

public static class FamilyTests
{
    private static readonly string Official = new('b', 64);

    private static readonly FamilyApps Family = new([new FamilyBuild("Settings Sensei", "1.5.2", "SettingsSensei.exe", Official)]);

    private static ScanFacts Download(string name, string sha256) => new()
    {
        FileName = name,
        Size = 1000,
        Content = ContentType.Program,
        Sha256 = sha256,
        Antivirus = new AntivirusFacts(AntivirusState.Clean, "Microsoft Defender Antivirus"),
        Signature = new SignatureFacts(SignatureState.Unsigned),
        Origin = new OriginFacts(3, "github.com"),
    };

    public static void BuiltInListHasReleasedApps()
    {
        Assert.True(FamilyApps.BuiltIn.Count > 0, "built-in list loads");
        Assert.True(FamilyApps.BuiltIn.AppNames.Contains("Settings Sensei"), "Settings Sensei listed");
    }

    public static void OfficialBuildIsCleared()
    {
        var verdict = FileVerdict.Decide(Download("SettingsSensei.exe", Official.ToUpperInvariant()), Family);
        Assert.Equal(VerdictLevel.Cleared, verdict.Level);
        Assert.True(verdict.Findings.Any(f => f.Result == "Pixel Posse: Settings Sensei 1.5.2"), "family line shown");
    }

    public static void RenamedOfficialBuildIsStillCleared()
    {
        var verdict = FileVerdict.Decide(Download("tool (1).exe", Official), Family);
        Assert.Equal(VerdictLevel.Cleared, verdict.Level);
    }

    public static void FakeFamilyNameIsSuspect()
    {
        var verdict = FileVerdict.Decide(Download("Settings-Sensei-PRO.exe", new string('c', 64)), Family);
        Assert.Equal(VerdictLevel.Suspect, verdict.Level);
        Assert.Equal("Not an official Settings Sensei file", verdict.Headline);
    }

    public static void LocalTestBuildIsOnlyInformation()
    {
        var facts = Download("SettingsSensei.exe", new string('c', 64)) with { Origin = OriginFacts.Unknown };
        var verdict = FileVerdict.Decide(facts, Family);
        Assert.Equal(VerdictLevel.Cleared, verdict.Level);
    }

    public static void AntivirusStillWins()
    {
        var facts = Download("SettingsSensei.exe", Official) with
        {
            Antivirus = new AntivirusFacts(AntivirusState.Detected, "Microsoft Defender Antivirus", "Trojan:Win32/Test"),
        };
        Assert.Equal(VerdictLevel.Threat, FileVerdict.Decide(facts, Family).Level);
    }
}
