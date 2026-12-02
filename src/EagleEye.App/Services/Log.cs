using System.IO;

namespace EagleEye.App.Services;

/// <summary>
/// One log file per day (logs\eagle-eye-yyyy-MM-dd.log), kept for 7 days, on this PC only.
/// The user folder, user name and PC name are replaced before a line is written, and file names are never logged.
/// </summary>
public static class Log
{
    public static string Folder { get; } = Path.Combine(AppData.Folder, "logs");

    private const int KeepDays = 7;
    private const string Prefix = "eagle-eye-";
    private static readonly object Gate = new();

    private static readonly (string Value, string Mark)[] Private = new[]
        {
            (Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "%USERPROFILE%"),
            (Environment.UserName, "<user>"),
            (Environment.MachineName, "<pc>"),
        }
        .Where(p => p.Item1.Length >= 3)
        .OrderByDescending(p => p.Item1.Length)
        .ToArray();

    private static string TodayFile => Path.Combine(Folder, $"{Prefix}{DateTime.Now:yyyy-MM-dd}.log");

    public static void Info(string area, string message) => Write("INFO ", area, message);

    public static void Warn(string area, string message) => Write("WARN ", area, message);

    public static void Error(string area, Exception ex) => Write("ERROR", area, $"{ex.GetType().FullName}{Environment.NewLine}{ex.StackTrace}"); // No message: it can hold a path.

    public static string Clean(string text)
    {
        foreach (var (value, mark) in Private)
            text = text.Replace(value, mark, StringComparison.OrdinalIgnoreCase);
        return text;
    }

    private static void Write(string level, string area, string message)
    {
        try
        {
            var line = $"{DateTime.Now:HH:mm:ss.fff} {level} [{area}] {Clean(message)}{Environment.NewLine}";
            lock (Gate)
            {
                Directory.CreateDirectory(Folder);
                File.AppendAllText(TodayFile, line);
            }
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            // A log must never stop the program.
        }
    }

    public static void CleanUpOldFiles()
    {
        try
        {
            if (!Directory.Exists(Folder)) return;
            foreach (var file in Directory.GetFiles(Folder, Prefix + "*.log"))
                if (File.GetLastWriteTime(file) < DateTime.Now.AddDays(-KeepDays)) File.Delete(file);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { }
    }

    /// <summary>The last lines of the newest log files, oldest first, for an opt-in bug report.</summary>
    public static IReadOnlyList<string> RecentLines(int max)
    {
        try
        {
            if (!Directory.Exists(Folder)) return Array.Empty<string>();
            var lines = new List<string>();
            foreach (var file in Directory.GetFiles(Folder, Prefix + "*.log").OrderByDescending(f => f, StringComparer.Ordinal).Take(2).Reverse())
            {
                using var stream = new FileStream(file, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
                using var reader = new StreamReader(stream);
                while (reader.ReadLine() is { } line) lines.Add(line);
            }
            return lines.Skip(Math.Max(0, lines.Count - max)).ToList();
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return Array.Empty<string>();
        }
    }
}
