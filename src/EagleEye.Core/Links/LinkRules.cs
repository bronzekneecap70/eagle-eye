using System.Reflection;
using System.Text.Json;

namespace EagleEye.Core.Links;

/// <summary>The data behind the link check (src/EagleEye.Core/Data/link-rules.json), kept out of the code so it is easy to update.</summary>
public sealed class LinkRules
{
    public required IReadOnlyDictionary<string, string[]> Brands { get; init; }
    public required IReadOnlySet<string> Shorteners { get; init; }
    public required IReadOnlySet<string> OpenFileHosts { get; init; }
    public required IReadOnlySet<string> RiskyEndings { get; init; }

    public static LinkRules BuiltIn { get; } = Load();

    public static LinkRules Parse(string json)
    {
        using var doc = JsonDocument.Parse(json);
        var root = doc.RootElement;
        HashSet<string> Set(string name) => root.GetProperty(name).EnumerateArray()
            .Select(e => e.GetString()!).ToHashSet(StringComparer.OrdinalIgnoreCase);
        return new LinkRules
        {
            Brands = root.GetProperty("brands").EnumerateObject().ToDictionary(
                p => p.Name, p => p.Value.EnumerateArray().Select(e => e.GetString()!).ToArray(), StringComparer.OrdinalIgnoreCase),
            Shorteners = Set("shorteners"),
            OpenFileHosts = Set("openFileHosts"),
            RiskyEndings = Set("riskyEndings"),
        };
    }

    private static LinkRules Load()
    {
        using var stream = Assembly.GetExecutingAssembly().GetManifestResourceStream("EagleEye.link-rules.json")
                           ?? throw new InvalidOperationException("link-rules.json is missing from the build.");
        using var reader = new StreamReader(stream);
        return Parse(reader.ReadToEnd());
    }
}
