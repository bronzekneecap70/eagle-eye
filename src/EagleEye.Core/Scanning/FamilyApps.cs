using System.Reflection;
using System.Text.Json;
using EagleEye.Core.Online;

namespace EagleEye.Core.Scanning;

/// <summary>One released file of a Pixel Posse app, as listed on its GitHub release page.</summary>
public sealed record FamilyBuild(string App, string Version, string File, string Sha256);

/// <summary>
/// The released builds of Eagle Eye's sister apps. These apps are not signed, so without this list
/// Eagle Eye would call its own family "No known maker". A match needs the exact fingerprint:
/// a file that only has the right name is not trusted.
/// </summary>
public sealed class FamilyApps
{
    private readonly Dictionary<string, FamilyBuild> _bySha256;

    public FamilyApps(IEnumerable<FamilyBuild> builds) =>
        _bySha256 = builds.GroupBy(b => b.Sha256.ToLowerInvariant()).ToDictionary(g => g.Key, g => g.First());

    /// <summary>The list built into this version (src/EagleEye.Core/Data/family-apps.json).</summary>
    public static FamilyApps BuiltIn { get; } = LoadBuiltIn();

    public static readonly FamilyApps None = new([]);

    public int Count => _bySha256.Count;

    public IEnumerable<string> AppNames => _bySha256.Values.Select(b => b.App).Distinct();

    public FamilyBuild? Find(string sha256) => _bySha256.GetValueOrDefault(sha256.ToLowerInvariant());

    /// <summary>The family app a file name points to ("SettingsSensei (2).exe" -> "Settings Sensei"), or null.</summary>
    public string? AppNamedIn(string fileName)
    {
        var name = Squash(Path.GetFileNameWithoutExtension(fileName));
        return AppNames.FirstOrDefault(app => name.Contains(Squash(app), StringComparison.Ordinal));
    }

    public static FamilyApps Parse(string json)
    {
        using var doc = JsonDocument.Parse(json);
        var builds = doc.RootElement.GetProperty("builds").EnumerateArray()
            .Select(b => new FamilyBuild(
                b.GetProperty("app").GetString()!,
                b.GetProperty("version").GetString()!,
                b.GetProperty("file").GetString()!,
                b.GetProperty("sha256").GetString()!))
            .Where(b => HashLookup.KindOf(b.Sha256) == HashKind.Sha256);
        return new FamilyApps(builds);
    }

    private static FamilyApps LoadBuiltIn()
    {
        using var stream = Assembly.GetExecutingAssembly().GetManifestResourceStream("EagleEye.family-apps.json");
        if (stream is null) return None;
        using var reader = new StreamReader(stream);
        return Parse(reader.ReadToEnd());
    }

    private static string Squash(string text) => new(text.Where(char.IsLetter).Select(char.ToLowerInvariant).ToArray());
}
