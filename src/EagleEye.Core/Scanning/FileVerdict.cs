namespace EagleEye.Core.Scanning;

public enum VerdictLevel { Cleared, Suspect, Threat, NotChecked }

public enum FindingLevel { Good, Info, Warning, Danger }

public enum Check { Antivirus, FileType, FileName, Signature, Origin, Archive, Online, Fingerprint }

/// <summary>One line of the scan report.</summary>
/// <param name="Result">The short answer shown in the line.</param>
/// <param name="Help">The longer explanation shown on hover.</param>
public sealed record Finding(Check Check, FindingLevel Level, string Result, string Help);

/// <summary>The verdict for a file, with the reason in one line and every check behind it.</summary>
public sealed record FileVerdictResult(VerdictLevel Level, string Headline, IReadOnlyList<Finding> Findings);

/// <summary>
/// Judges a file from its <see cref="ScanFacts"/>. Any danger makes it a threat, any warning makes it suspect.
/// Without an antivirus scan Eagle Eye does not say "cleared".
/// </summary>
public static class FileVerdict
{
    /// <param name="family">The released Pixel Posse builds; <see cref="FamilyApps.BuiltIn"/> when null.</param>
    public static FileVerdictResult Decide(ScanFacts facts, FamilyApps? family = null)
    {
        family ??= FamilyApps.BuiltIn;
        var findings = new List<Finding>
        {
            AntivirusLine(facts.Antivirus),
            TypeLine(facts),
            NameLine(facts),
            SignatureLine(facts, family),
            OriginLine(facts.Origin),
        };
        if (facts.Archive is { } archive) findings.Add(ArchiveLine(archive, facts.Origin));
        if (OnlineLine(facts.Online) is { } online) findings.Add(online);
        findings.Add(facts.Sha256.Length > 0
            ? new Finding(Check.Fingerprint, FindingLevel.Info, facts.Sha256,
                "SHA-256: the file's fingerprint. Two files with the same fingerprint are the same file. " +
                "Use it to compare with the code on the maker's website.")
            : new Finding(Check.Fingerprint, FindingLevel.Info, "Not taken (very big file)",
                "In a folder scan, Eagle Eye skips the fingerprint of files over 300 MB to save time. Scan the file alone to get it."));

        if (facts.Online.State == OnlineState.KnownSafe)
            findings = findings.Select(f => f.Check == Check.Signature && f.Level == FindingLevel.Warning ? f with { Level = FindingLevel.Info } : f).ToList();

        var level = findings.Any(f => f.Level == FindingLevel.Danger) ? VerdictLevel.Threat
            : findings.Any(f => f.Level == FindingLevel.Warning) ? VerdictLevel.Suspect
            : facts.Antivirus.State == AntivirusState.NotRun ? VerdictLevel.NotChecked
            : VerdictLevel.Cleared;

        return new FileVerdictResult(level, Headline(level, findings), findings);
    }

    /// <summary>The one line under the verdict: the most serious finding, or the good news.</summary>
    private static string Headline(VerdictLevel level, IReadOnlyList<Finding> findings)
    {
        if (level == VerdictLevel.Cleared) return "No threats found. The file looks safe.";
        if (level == VerdictLevel.NotChecked) return "No warning signs, but the antivirus scan did not run.";
        var worst = findings.Where(f => f.Level == (level == VerdictLevel.Threat ? FindingLevel.Danger : FindingLevel.Warning)).First();
        return worst.Result;
    }

    private static Finding AntivirusLine(AntivirusFacts av) => av.State switch
    {
        AntivirusState.Clean => new(Check.Antivirus, FindingLevel.Good, "No threats found",
            $"{av.Engine ?? "Your antivirus"} scanned the file and found nothing."),
        AntivirusState.Detected => new(Check.Antivirus, FindingLevel.Danger, $"Threat found: {av.Threat ?? "unknown name"}",
            $"{av.Engine ?? "Your antivirus"} says this file is harmful. Do not open it."),
        AntivirusState.Blocked => new(Check.Antivirus, FindingLevel.Danger, "Blocked by your antivirus",
            "Your antivirus stopped Eagle Eye from reading the file. It does that only with files it finds harmful."),
        _ => new(Check.Antivirus, FindingLevel.Info, "Not scanned", av.Reason ?? "The antivirus scan did not run."),
    };

    private static Finding TypeLine(ScanFacts facts)
    {
        var ext = facts.Extension;
        var hidesProgram = facts.Content == ContentType.Program && !FileKinds.MayHoldProgramCode(ext)
                           || facts.Content == ContentType.Shortcut && !ext.Equals("lnk", StringComparison.OrdinalIgnoreCase);
        if (hidesProgram)
            return new(Check.FileType, FindingLevel.Danger, $"A program disguised as .{ext}",
                $"The name ends in .{ext}, but the inside is a Windows program. Real files of this type are never programs. " +
                "This is a common trick to make you run harmful code.");

        var kind = FileKinds.Of(ext);
        var text = facts.Content switch
        {
            ContentType.Program => "Windows program",
            ContentType.Shortcut => "Shortcut (opens a program)",
            ContentType.Zip or ContentType.Rar or ContentType.SevenZip or ContentType.Cab or ContentType.Gzip => "Archive (holds other files)",
            ContentType.DiskImage => "Disk image (holds other files)",
            ContentType.Pdf => "PDF document",
            ContentType.OfficeLegacy => kind == FileKind.RunsCode ? "Windows installer" : "Office document",
            ContentType.Image => "Picture",
            ContentType.Text => kind == FileKind.RunsCode ? "Script (runs commands)" : "Text",
            ContentType.Empty => "Empty file",
            _ => ext.Length > 0 ? $".{ext} file" : "File without a type",
        };
        var help = kind == FileKind.RunsCode
            ? "This type runs code when you open it. Open it only if you trust where it came from."
            : "The inside of the file matches its name.";
        return new(Check.FileType, FindingLevel.Info, text, help);
    }

    private static Finding NameLine(ScanFacts facts) => FileNameCheck.Find(facts.FileName) switch
    {
        { Kind: NameTrickKind.ReversedText } trick => new(Check.FileName, FindingLevel.Danger, "Hidden letters flip the name",
            $"The name has invisible characters that turn the letters around on screen. It looks like \"{trick.ShownName}\". " +
            "Honest files never do this."),
        { Kind: NameTrickKind.HiddenExtension } trick => new(Check.FileName, FindingLevel.Warning, "The real file type is pushed out of sight",
            $"Many spaces hide the real ending (.{facts.Extension}). You may only see \"{trick.ShownName}\"."),
        { Kind: NameTrickKind.DoubleExtension } trick => new(Check.FileName, FindingLevel.Warning, $"Fake double ending: {trick.ShownName}.{facts.Extension}",
            $"Windows often hides the last ending, so this program looks like \"{trick.ShownName}\". It is really a .{facts.Extension} file."),
        _ => new(Check.FileName, FindingLevel.Good, "No tricks in the name", "The name shows the real file type."),
    };

    private static Finding SignatureLine(ScanFacts facts, FamilyApps family)
    {
        var sig = facts.Signature;
        if (family.Find(facts.Sha256) is { } build)
            return new(Check.Signature, FindingLevel.Good, $"Pixel Posse: {build.App} {build.Version}",
                $"This is the official {build.App} {build.Version} file. Its fingerprint matches the one on the app's GitHub release page. " +
                "Pixel Posse apps are not signed, so Eagle Eye checks the fingerprint instead.");
        if (sig.State == SignatureState.Valid)
            return new(Check.Signature, FindingLevel.Good, $"Signed by {sig.Signer ?? "a known maker"}",
                "The maker signed the file, and nobody changed it after that. A signature says who made it, not that it is safe.");
        if (sig.State == SignatureState.Broken)
            return new(Check.Signature, FindingLevel.Warning, "The signature is broken",
                "The file has a signature, but Windows does not accept it. The file may have been changed after it was signed.");

        var runsCode = FileKinds.Of(facts.Extension) == FileKind.RunsCode || facts.Content is ContentType.Program;
        if (sig.State != SignatureState.Valid && runsCode && family.AppNamedIn(facts.FileName) is { } app)
            return facts.Origin.FromInternet
                ? new(Check.Signature, FindingLevel.Warning, $"Not an official {app} file",
                    $"The name says {app}, but the fingerprint does not match any official release. " +
                    "Get the app from its GitHub release page, or check for a newer Eagle Eye that knows the latest version.")
                : new(Check.Signature, FindingLevel.Info, $"Not a released {app} file",
                    $"The name says {app}, but the fingerprint does not match any official release. " +
                    "This is normal for a test build. It was not downloaded, so it was made or copied on this PC.");
        if (sig.State == SignatureState.Unsigned && runsCode)
            return facts.Origin.FromInternet
                ? new(Check.Signature, FindingLevel.Warning, "No known maker",
                    "The program is not signed, so nobody can confirm who made it. Many small free tools are like this. " +
                    "Run it only if you trust the website you got it from.")
                : new(Check.Signature, FindingLevel.Info, "Not signed",
                    "The program is not signed, so nobody can confirm who made it. It was not downloaded, so you or a program on this PC made it.");
        return new(Check.Signature, FindingLevel.Info, "Not needed for this type", "Only programs and installers carry a signature.");
    }

    private static Finding OriginLine(OriginFacts origin) => origin switch
    {
        { Zone: 4 } => new(Check.Origin, FindingLevel.Warning, origin.Host is null ? "A blocked website" : $"{origin.Host} (blocked website)",
            "Windows marked the website as one you blocked."),
        { FromInternet: true } => new(Check.Origin, FindingLevel.Info, origin.Host is null ? "The internet" : origin.Host,
            "Windows marks every downloaded file. This is the website it came from, when Windows knows it."),
        _ => new(Check.Origin, FindingLevel.Info, "This PC or a drive",
            "The file has no download mark. It was made on this PC, copied from a drive, or unpacked from an archive."),
    };

    private static Finding ArchiveLine(ArchiveFacts archive, OriginFacts origin)
    {
        if (archive.TrickNames.Count > 0)
            return new(Check.Archive, FindingLevel.Danger, $"Disguised program inside: {archive.TrickNames[0]}",
                "A file inside uses a fake name to look like a document or picture. Do not unpack it.");
        if (archive.Locked > 0 && archive.Programs > 0 && origin.FromInternet)
            return new(Check.Archive, FindingLevel.Warning, "Locked with a password",
                "The archive holds programs and is locked with a password. A password stops antivirus programs from looking inside. " +
                "Harmful downloads use this trick often.");
        var text = archive.Files == 1 ? "1 file" : $"{archive.Files} files";
        if (archive.Programs > 0) text += archive.Programs == 1 ? ", 1 program" : $", {archive.Programs} programs";
        return new(Check.Archive, FindingLevel.Info, text, "What is inside the archive. Eagle Eye reads only the names; nothing is unpacked.");
    }

    private static Finding? OnlineLine(OnlineFacts online) => online.State switch
    {
        OnlineState.KnownSafe => new(Check.Online, FindingLevel.Good,
            online.Product is null ? "On the list of known safe files" : $"Known safe file ({online.Product})",
            "The file's fingerprint is on a public list of known software (CIRCL hashlookup)."),
        OnlineState.KnownBad => new(Check.Online, online.DetectionPercent is >= 5 or null ? FindingLevel.Danger : FindingLevel.Warning,
            online.DetectionPercent is { } p ? $"On a malware list ({p}% of antivirus programs flag it)" : "On a list of known harmful files",
            "The file's fingerprint is on a public list of harmful files."),
        OnlineState.NotListed => new(Check.Online, FindingLevel.Info, "Not on the online lists",
            "The lists do not know this file. That is normal for new or rare files."),
        OnlineState.Failed => new(Check.Online, FindingLevel.Info, "Online check failed", "Eagle Eye could not reach the online lists."),
        _ => null,
    };
}
