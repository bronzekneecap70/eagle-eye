using EagleEye.Core.Scanning;

namespace EagleEye.Core.Tests;

public static class VerdictTests
{
    private static ScanFacts Facts(string name, ContentType content) => new()
    {
        FileName = name,
        Size = 1000,
        Content = content,
        Sha256 = new string('a', 64),
        Antivirus = new AntivirusFacts(AntivirusState.Clean, "Microsoft Defender Antivirus"),
    };

    public static void SignedProgramIsCleared()
    {
        var facts = Facts("setup_game.exe", ContentType.Program) with
        {
            Signature = new SignatureFacts(SignatureState.Valid, "Valve Corp."),
            Origin = new OriginFacts(3, "store.steampowered.com"),
        };
        var verdict = FileVerdict.Decide(facts);
        Assert.Equal(VerdictLevel.Cleared, verdict.Level);
        Assert.True(verdict.Findings.Any(f => f.Result == "Signed by Valve Corp."), "signer shown");
    }

    public static void AntivirusDetectionIsAThreat()
    {
        var facts = Facts("crack.exe", ContentType.Program) with
        {
            Antivirus = new AntivirusFacts(AntivirusState.Detected, "Microsoft Defender Antivirus", "Trojan:Win32/Wacatac.B!ml"),
        };
        var verdict = FileVerdict.Decide(facts);
        Assert.Equal(VerdictLevel.Threat, verdict.Level);
        Assert.Equal("Threat found: Trojan:Win32/Wacatac.B!ml", verdict.Headline);
    }

    public static void BlockedFileIsAThreat()
    {
        var facts = Facts("x.exe", ContentType.Unknown) with { Antivirus = new AntivirusFacts(AntivirusState.Blocked) };
        Assert.Equal(VerdictLevel.Threat, FileVerdict.Decide(facts).Level);
    }

    public static void DisguisedProgramIsAThreat()
    {
        var verdict = FileVerdict.Decide(Facts("invoice.pdf", ContentType.Program));
        Assert.Equal(VerdictLevel.Threat, verdict.Level);
        Assert.Equal("A program disguised as .pdf", verdict.Headline);
    }

    public static void UnsignedDownloadedProgramIsSuspect()
    {
        var facts = Facts("free_skins.exe", ContentType.Program) with
        {
            Signature = new SignatureFacts(SignatureState.Unsigned),
            Origin = new OriginFacts(3, "free-skins.example"),
        };
        var verdict = FileVerdict.Decide(facts);
        Assert.Equal(VerdictLevel.Suspect, verdict.Level);
        Assert.Equal("No known maker", verdict.Headline);
    }

    public static void KnownSafeListClearsAnUnknownMaker()
    {
        var facts = Facts("tool.exe", ContentType.Program) with
        {
            Signature = new SignatureFacts(SignatureState.Unsigned),
            Origin = new OriginFacts(3, null),
            Online = new OnlineFacts(OnlineState.KnownSafe, Product: "Some Tool"),
        };
        Assert.Equal(VerdictLevel.Cleared, FileVerdict.Decide(facts).Level);
    }

    public static void UnsignedLocalProgramIsOnlyInformation()
    {
        var facts = Facts("mytool.exe", ContentType.Program) with { Signature = new SignatureFacts(SignatureState.Unsigned) };
        Assert.Equal(VerdictLevel.Cleared, FileVerdict.Decide(facts).Level);
    }

    public static void NoAntivirusMeansNotChecked()
    {
        var facts = Facts("notes.txt", ContentType.Text) with { Antivirus = AntivirusFacts.NotRun("No antivirus answered.") };
        var verdict = FileVerdict.Decide(facts);
        Assert.Equal(VerdictLevel.NotChecked, verdict.Level);
    }

    public static void WarningsStillShowWithoutAntivirus()
    {
        var facts = Facts("a.jpg.exe", ContentType.Program) with { Antivirus = AntivirusFacts.NotRun("x") };
        Assert.Equal(VerdictLevel.Suspect, FileVerdict.Decide(facts).Level);
    }

    public static void BrokenSignatureIsSuspect()
    {
        var facts = Facts("driver.exe", ContentType.Program) with { Signature = new SignatureFacts(SignatureState.Broken) };
        Assert.Equal(VerdictLevel.Suspect, FileVerdict.Decide(facts).Level);
    }

    public static void ArchiveWithDisguisedFileIsAThreat()
    {
        var facts = Facts("free_skins.zip", ContentType.Zip) with
        {
            Archive = new ArchiveFacts(3, 1, 0, new[] { "skins.png.exe" }),
        };
        Assert.Equal(VerdictLevel.Threat, FileVerdict.Decide(facts).Level);
    }

    public static void LockedDownloadedArchiveWithProgramsIsSuspect()
    {
        var facts = Facts("game_full.zip", ContentType.Zip) with
        {
            Archive = new ArchiveFacts(4, 1, 4, Array.Empty<string>()),
            Origin = new OriginFacts(3, "mediafire.com"),
        };
        Assert.Equal(VerdictLevel.Suspect, FileVerdict.Decide(facts).Level);
    }

    public static void KnownBadOnlineIsAThreat()
    {
        var facts = Facts("x.exe", ContentType.Program) with { Online = new OnlineFacts(OnlineState.KnownBad, 64) };
        Assert.Equal(VerdictLevel.Threat, FileVerdict.Decide(facts).Level);
    }

    public static void EveryFindingHasHelp()
    {
        var facts = Facts("free_skins.zip", ContentType.Zip) with
        {
            Archive = new ArchiveFacts(3, 1, 0, Array.Empty<string>()),
            Online = new OnlineFacts(OnlineState.NotListed),
        };
        foreach (var f in FileVerdict.Decide(facts).Findings)
            Assert.True(f.Help.Length > 10 && f.Result.Length > 0, $"{f.Check} has text and help");
    }
}
