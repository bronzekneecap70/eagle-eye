using System.IO;
using System.Text.Json;
using EagleEye.Core.Scanning;

namespace EagleEye.App.Services;

public sealed record HistoryEntry(DateTime When, string Name, VerdictLevel Verdict, string Headline, bool IsLink = false, bool IsFolder = false);

/// <summary>The last 100 scans and link checks, on this PC only. "Clear History" removes them.</summary>
public static class ScanHistory
{
    private const int Keep = 100;
    private static string FilePath => Path.Combine(AppData.Folder, "history.json");

    public static event Action? Changed;

    public static IReadOnlyList<HistoryEntry> Entries()
    {
        try
        {
            if (!File.Exists(FilePath)) return Array.Empty<HistoryEntry>();
            return JsonSerializer.Deserialize<List<HistoryEntry>>(File.ReadAllText(FilePath)) ?? new List<HistoryEntry>();
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or JsonException)
        {
            return Array.Empty<HistoryEntry>();
        }
    }

    public static void Add(HistoryEntry entry) => Save(new[] { entry }.Concat(Entries()).Take(Keep));

    public static void Clear() => Save(Enumerable.Empty<HistoryEntry>());

    /// <summary>Puts a saved list back (the Undo of Clear History).</summary>
    public static void Replace(IEnumerable<HistoryEntry> entries) => Save(entries.Take(Keep));

    private static void Save(IEnumerable<HistoryEntry> entries)
    {
        AppData.Save("history.json", JsonSerializer.Serialize(entries.ToList()));
        Changed?.Invoke();
    }
}
