using System.IO;
using System.Windows;
using System.Windows.Threading;
using EagleEye.App.Dialogs;
using EagleEye.App.Services;

namespace EagleEye.App;

public partial class App : Application
{
    /// <summary>Set by "--screenshots &lt;folder&gt;": the layout check for test builds.</summary>
    public static string? ScreenshotFolder { get; private set; }

    /// <summary>Set by "--scan &lt;path&gt;" (the right-click menu): the file or folder to scan at start.</summary>
    public static string? StartPath { get; private set; }

    /// <summary>True when this copy was started by a self-update.</summary>
    public static bool JustUpdated { get; private set; }

    /// <summary>Set by "--background" (Start with Windows): start in the notification area when a watch is on.</summary>
    public static bool StartHidden { get; private set; }

    /// <summary>True when Eagle Eye's data folder was already there at start: this PC ran Eagle Eye before.</summary>
    public static bool ExistingUser { get; private set; }

    /// <summary>The code of the last error, for the bug report.</summary>
    public static string? LastErrorCode { get; private set; }

    protected override void OnStartup(StartupEventArgs e)
    {
        var args = e.Args;
        var shots = Array.IndexOf(args, "--screenshots");
        if (shots >= 0 && shots + 1 < args.Length) ScreenshotFolder = Path.GetFullPath(args[shots + 1]);
        JustUpdated = args.Contains(Updater.UpdatedArgument);
        StartHidden = args.Contains(StartWithWindows.Argument);
        var scan = Array.IndexOf(args, "--scan");
        if (scan >= 0 && scan + 1 < args.Length) StartPath = args[scan + 1];

        // A second start hands its file to the running copy and closes. Screenshot runs stay separate.
        if (ScreenshotFolder is null && !SingleInstance.Claim(StartPath))
        {
            Environment.Exit(0);
            return;
        }

        ExistingUser = Directory.Exists(AppData.Folder);
        DispatcherUnhandledException += OnUnhandledException;
        Log.CleanUpOldFiles();
        Log.Info("app", $"Start, version {AppData.Version}, {AppData.WindowsVersion}{(ScreenshotFolder is null ? "" : ", screenshot mode")}");
        Exit += (_, x) => Log.Info("app", $"Close, code {x.ApplicationExitCode}");
        Theme.Start();
        if (ScreenshotFolder is null)
        {
            ShellMenu.FollowMovedProgram();
            StartWithWindows.FollowMovedProgram();
        }
        HolidayCostume.Start(args);
        base.OnStartup(e);

        var window = new MainWindow();
        MainWindow = window;
        if (StartHidden && ScreenshotFolder is null && WatchSettings.AnyOn) window.StartInTray();
        else window.Show();
    }

    private static void OnUnhandledException(object sender, DispatcherUnhandledExceptionEventArgs e)
    {
        var root = e.Exception;
        while (root.InnerException is not null) root = root.InnerException;
        var window = Current?.MainWindow;
        var fatal = window is null || (!window.IsLoaded && window.IsVisible); // Hidden in the notification area: not fatal.
        LastErrorCode = $"{root.GetType().Name}@{root.TargetSite?.Name ?? "?"}";
        Log.Error("app", e.Exception);
        e.Handled = true;

        var message = $"{root.Message}\n\nError code: {LastErrorCode}\nThe details are in the log. To tell us, use Report a Bug in the gear menu." +
                      (fatal ? "\n\nEagle Eye will now close. Please start it again." : "");
        try
        {
            MessageDialog.Show(window, "Something went wrong", message);
        }
        catch (Exception)
        {
            MessageBox.Show(message, "Eagle Eye", MessageBoxButton.OK, MessageBoxImage.Warning);
        }
        if (fatal) Current?.Shutdown(1);
    }
}
