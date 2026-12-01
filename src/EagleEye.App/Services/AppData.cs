using System.IO;
using System.Reflection;

namespace EagleEye.App.Services;

/// <summary>The program's own folder, %LOCALAPPDATA%\EagleEye. Eagle Eye writes nowhere else, except when the user moves a file to quarantine and back.</summary>
public static class AppData
{
    public static string Folder { get; } =
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "EagleEye");

    public static string Version { get; } =
        Assembly.GetExecutingAssembly().GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion.Split('+')[0]
        ?? "0.0.0";

    public static string WindowsVersion => Environment.OSVersion.Version.Build >= 22000
        ? $"Windows 11 (build {Environment.OSVersion.Version.Build})"
        : $"Windows 10 (build {Environment.OSVersion.Version.Build})";

    /// <summary>Writes a small settings file. A failure only loses the setting for the next start.</summary>
    public static void Save(string fileName, string text)
    {
        try
        {
            Directory.CreateDirectory(Folder);
            File.WriteAllText(Path.Combine(Folder, fileName), text);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            Log.Warn("settings", $"Could not save {fileName}: {ex.GetType().Name}");
        }
    }

    public static string? Load(string fileName)
    {
        try
        {
            var path = Path.Combine(Folder, fileName);
            return File.Exists(path) ? File.ReadAllText(path) : null;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return null;
        }
    }
}
