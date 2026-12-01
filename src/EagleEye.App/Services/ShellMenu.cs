using Microsoft.Win32;

namespace EagleEye.App.Services;

/// <summary>
/// The optional "Scan with Eagle Eye" entry in the right-click menu of files and folders.
/// Off by default. Turned on and off only from the gear menu. It lives in the current user's own part of the
/// registry (HKEY_CURRENT_USER\Software\Classes), so it needs no admin rights and touches no other user.
/// On Windows 11 it is under "Show more options".
/// </summary>
public static class ShellMenu
{
    private const string Verb = "EagleEye.Scan";
    private static readonly string[] Targets = { @"Software\Classes\*\shell\" + Verb, @"Software\Classes\Directory\shell\" + Verb };

    public static bool Enabled => CommandOf(Targets[0]) is not null;

    /// <summary>Puts the entry in, pointing at this copy of Eagle Eye.</summary>
    public static void Enable()
    {
        var exe = Environment.ProcessPath ?? throw new InvalidOperationException("No program path.");
        foreach (var target in Targets)
        {
            using var key = Registry.CurrentUser.CreateSubKey(target);
            key.SetValue("MUIVerb", "Scan with Eagle Eye");
            key.SetValue("Icon", $"\"{exe}\",0");
            using var command = key.CreateSubKey("command");
            command.SetValue("", $"\"{exe}\" --scan \"%1\"");
        }
        Log.Info("shell", "Right-click entry on");
    }

    /// <summary>Removes the entry (only the keys Eagle Eye made).</summary>
    public static void Disable()
    {
        foreach (var target in Targets) Registry.CurrentUser.DeleteSubKeyTree(target, throwOnMissingSubKey: false);
        Log.Info("shell", "Right-click entry off");
    }

    /// <summary>
    /// The user turned the entry on earlier and then moved Eagle Eye: point it at the new place.
    /// Does nothing when the entry is off.
    /// </summary>
    public static void FollowMovedProgram()
    {
        try
        {
            var exe = Environment.ProcessPath;
            if (exe is null || CommandOf(Targets[0]) is not { } command || command.Contains(exe, StringComparison.OrdinalIgnoreCase)) return;
            Enable();
            Log.Info("shell", "Right-click entry moved to this copy");
        }
        catch (Exception ex) when (ex is UnauthorizedAccessException or System.Security.SecurityException or System.IO.IOException)
        {
            Log.Warn("shell", $"Could not update the right-click entry: {ex.GetType().Name}");
        }
    }

    private static string? CommandOf(string target)
    {
        using var key = Registry.CurrentUser.OpenSubKey(target + @"\command");
        return key?.GetValue("") as string;
    }
}
