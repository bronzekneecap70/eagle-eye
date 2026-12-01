namespace EagleEye.Core.Scanning;

public enum SignatureState { NotChecked, Valid, Broken, Unsigned }

/// <summary>The digital signature: who made the file, and whether it is unchanged since then.</summary>
public sealed record SignatureFacts(SignatureState State, string? Signer = null)
{
    public static readonly SignatureFacts NotChecked = new(SignatureState.NotChecked);
}

public enum AntivirusState { NotRun, Clean, Detected, Blocked }

/// <summary>The result of the antivirus scan that Windows has installed.</summary>
/// <param name="Engine">The antivirus that scanned, e.g. "Microsoft Defender Antivirus".</param>
/// <param name="Threat">The threat name, when one was found.</param>
/// <param name="Reason">Why the scan did not run, when it did not.</param>
public sealed record AntivirusFacts(AntivirusState State, string? Engine = null, string? Threat = null, string? Reason = null)
{
    public static AntivirusFacts NotRun(string reason) => new(AntivirusState.NotRun, Reason: reason);
}

/// <summary>Where the file came from, read from the "downloaded from the internet" mark Windows adds.</summary>
/// <param name="Zone">3 = internet, 4 = blocked site; null when the file has no mark.</param>
/// <param name="Host">The website, domain only (no full address).</param>
public sealed record OriginFacts(int? Zone, string? Host)
{
    public static readonly OriginFacts Unknown = new(null, null);

    public bool FromInternet => Zone is 3 or 4;
}

/// <summary>What is inside a zip file (names only, nothing is unpacked).</summary>
public sealed record ArchiveFacts(int Files, int Programs, int Locked, IReadOnlyList<string> TrickNames);

public enum OnlineState { NotAsked, KnownSafe, NotListed, KnownBad, Failed }

/// <summary>The answer of the online lists for the file's SHA-256 (sent only after the user clicks).</summary>
/// <param name="DetectionPercent">For known bad files: the share of antivirus programs that flag it.</param>
public sealed record OnlineFacts(OnlineState State, int? DetectionPercent = null, string? Product = null)
{
    public static readonly OnlineFacts NotAsked = new(OnlineState.NotAsked);
}

/// <summary>Everything Eagle Eye found out about one file. Built by the scanner, judged by <see cref="FileVerdict"/>.</summary>
public sealed record ScanFacts
{
    public required string FileName { get; init; }
    public required long Size { get; init; }
    public required ContentType Content { get; init; }
    public required string Sha256 { get; init; }
    /// <summary>SHA-1 and MD5: older fingerprints, for websites that still list them and for the malware list.</summary>
    public string Sha1 { get; init; } = "";
    public string Md5 { get; init; } = "";
    public SignatureFacts Signature { get; init; } = SignatureFacts.NotChecked;
    public AntivirusFacts Antivirus { get; init; } = AntivirusFacts.NotRun("Not scanned.");
    public OriginFacts Origin { get; init; } = OriginFacts.Unknown;
    public ArchiveFacts? Archive { get; init; }
    public OnlineFacts Online { get; init; } = OnlineFacts.NotAsked;

    public string Extension => Path.GetExtension(FileName).TrimStart('.');
}
