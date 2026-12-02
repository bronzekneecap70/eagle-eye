using System.IO;
using System.Text.Json;
using EagleEye.Core.Scanning;

namespace EagleEye.App.Services;

public sealed record QuarantineEntry(string Id, string Name, string OriginalFolder, DateTime Moved, VerdictLevel Verdict, string Sha256);

/// <summary>
/// Quarantine: the file is moved into Eagle Eye's own folder and renamed to "&lt;id&gt;.locked", so Windows cannot run it.
/// Restore moves it back. Delete removes it for good, only after the user confirms.
/// </summary>
public static class Quarantine
{
    public static string Folder { get; } = Path.Combine(AppData.Folder, "quarantine");
    private static string IndexFile => Path.Combine(Folder, "index.json");

    public static event Action? Changed;

    public static IReadOnlyList<QuarantineEntry> Entries()
    {
        try
        {
            if (!File.Exists(IndexFile)) return Array.Empty<QuarantineEntry>();
            return JsonSerializer.Deserialize<List<QuarantineEntry>>(File.ReadAllText(IndexFile)) ?? new List<QuarantineEntry>();
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or JsonException)
        {
            Log.Warn("quarantine", $"Index not readable: {ex.GetType().Name}");
            if (ex is JsonException)
            {
                // Keep the damaged list before the next save writes a new one, so no locked file is lost for good.
                try { File.Copy(IndexFile, IndexFile + $".damaged-{DateTime.Now:yyyyMMdd-HHmmss}.bak", overwrite: false); }
                catch (Exception copyEx) when (copyEx is IOException or UnauthorizedAccessException) { }
            }
            return Array.Empty<QuarantineEntry>();
        }
    }

    public static QuarantineEntry Add(string path, VerdictLevel verdict, string sha256)
    {
        Directory.CreateDirectory(Folder);
        var id = Guid.NewGuid().ToString("N")[..12];
        File.Move(path, LockedPath(id));
        var entry = new QuarantineEntry(id, Path.GetFileName(path), Path.GetDirectoryName(path) ?? "", DateTime.Now, verdict, sha256);
        Save(Entries().Append(entry));
        Log.Info("quarantine", $"Moved in ({verdict})");
        Changed?.Invoke();
        return entry;
    }

    /// <summary>Moves the file back. Returns the full path it got (a new name when the old one is taken).</summary>
    public static string Restore(QuarantineEntry entry)
    {
        Directory.CreateDirectory(entry.OriginalFolder);
        var target = FreeName(entry.OriginalFolder, entry.Name);
        File.Move(LockedPath(entry.Id), target);
        Save(Entries().Where(e => e.Id != entry.Id));
        Log.Info("quarantine", "Restored");
        Changed?.Invoke();
        return target;
    }

    public static void Delete(QuarantineEntry entry)
    {
        var path = LockedPath(entry.Id);
        if (File.Exists(path)) File.Delete(path);
        Save(Entries().Where(e => e.Id != entry.Id));
        Log.Info("quarantine", "Deleted");
        Changed?.Invoke();
    }

    private static string LockedPath(string id) => Path.Combine(Folder, id + ".locked");

    private static string FreeName(string folder, string name)
    {
        var target = Path.Combine(folder, name);
        if (!File.Exists(target)) return target;
        var stem = Path.GetFileNameWithoutExtension(name);
        var ext = Path.GetExtension(name);
        for (var i = 2; ; i++)
        {
            target = Path.Combine(folder, $"{stem} (restored {i}){ext}");
            if (!File.Exists(target)) return target;
        }
    }

    private static void Save(IEnumerable<QuarantineEntry> entries)
    {
        Directory.CreateDirectory(Folder);
        var temp = IndexFile + ".tmp";
        File.WriteAllText(temp, JsonSerializer.Serialize(entries.ToList(), new JsonSerializerOptions { WriteIndented = true }));
        File.Move(temp, IndexFile, overwrite: true);
    }
}
