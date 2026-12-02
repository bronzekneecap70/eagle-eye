using Microsoft.Win32;

namespace EagleEye.App.Services;

/// <summary>
/// Optional: start Eagle Eye in the notification area when you sign in to Windows, so the watches keep working
/// after a restart. Off by default. One value in the current user's own Run key (no admin rights).
/// </summary>
public static class StartWithWindows
{
    private const string RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run";
    private const string ValueName = "EagleEye";
    public const string Argument = "--background";

    public static bool Enabled => Command() is not null;

    public static void Enable()
    {
        var exe = Environment.ProcessPath ?? throw new InvalidOperationException("No program path.");
        using var key = Registry.CurrentUser.CreateSubKey(RunKey);
        key.SetValue(ValueName, $"\"{exe}\" {Argument}");
        Log.Info("startup", "Start with Windows on");
    }

    /// <summary>Removes only Eagle Eye's own value.</summary>
    public static void Disable()
    {
        using var key = Registry.CurrentUser.OpenSubKey(RunKey, writable: true);
        key?.DeleteValue(ValueName, throwOnMissingValue: false);
        Log.Info("startup", "Start with Windows off");
    }

    /// <summary>The user turned it on and then moved Eagle Eye: point it at the new place. Does nothing when off.</summary>
    public static void FollowMovedProgram()
    {
        try
        {
            var exe = Environment.ProcessPath;
            if (exe is null || Command() is not { } command || command.Contains(exe, StringComparison.OrdinalIgnoreCase)) return;
            Enable();
        }
        catch (Exception ex) when (ex is UnauthorizedAccessException or System.Security.SecurityException or System.IO.IOException)
        {
            Log.Warn("startup", $"Could not update the start entry: {ex.GetType().Name}");
        }
    }

    private static string? Command()
    {
        using var key = Registry.CurrentUser.OpenSubKey(RunKey);
        return key?.GetValue(ValueName) as string;
    }
}
