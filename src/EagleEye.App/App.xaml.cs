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

    /// <summary>The code of the last error, for the bug report.</summary>
    public static string? LastErrorCode { get; private set; }

    protected override void OnStartup(StartupEventArgs e)
    {
        var args = e.Args;
        var shots = Array.IndexOf(args, "--screenshots");
        if (shots >= 0 && shots + 1 < args.Length) ScreenshotFolder = Path.GetFullPath(args[shots + 1]);

        DispatcherUnhandledException += OnUnhandledException;
        Log.CleanUpOldFiles();
        Log.Info("app", $"Start, version {AppData.Version}, {AppData.WindowsVersion}{(ScreenshotFolder is null ? "" : ", screenshot mode")}");
        Exit += (_, x) => Log.Info("app", $"Close, code {x.ApplicationExitCode}");
        Theme.Start();
        HolidayCostume.Start(args);
        base.OnStartup(e);
    }

    private static void OnUnhandledException(object sender, DispatcherUnhandledExceptionEventArgs e)
    {
        var root = e.Exception;
        while (root.InnerException is not null) root = root.InnerException;
        var window = Current?.MainWindow;
        var fatal = window is null || !window.IsLoaded;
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
