using System.IO;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;
using EagleEye.App.Dialogs;
using EagleEye.App.Scanning;
using EagleEye.App.Services;
using EagleEye.Core;
using EagleEye.Core.Links;
using EagleEye.Core.Scanning;
using EagleEye.Core.Watch;

namespace EagleEye.App;

/// <summary>
/// The Watch tab: Downloads Watch, USB Drive Check, Copied Link Check and Start with Windows.
/// Everything is checked on this PC. A copied link is never opened, sent or written to the log.
/// </summary>
public partial class MainWindow
{
    private const int WmDeviceChange = 0x0219;
    private const int WmClipboardUpdate = 0x031D;
    private const int DbtDeviceArrival = 0x8000;
    private const int DbtDevTypVolume = 2;
    private const short DbtfMedia = 1, DbtfNet = 2;

    private bool _backgroundStarted;
    private bool _exiting;
    private HwndSource? _hwnd;
    private bool _clipboardListening;
    private FileSystemWatcher? _downloads;
    private Tray? _tray;
    private readonly HashSet<string> _waitingDownloads = new(StringComparer.OrdinalIgnoreCase);
    private readonly SemaphoreSlim _downloadGate = new(1);
    private string? _lastLink;
    private DateTime _lastLinkAt;

    /// <summary>Start with Windows: no window, only the icon next to the clock, and the watches.</summary>
    public void StartInTray()
    {
        Log.Info("watch", "Started in the notification area");
        new WindowInteropHelper(this).EnsureHandle();
        StartBackgroundWork();
    }

    /// <summary>Things that run once, shown or hidden: the second-start listener and the watches.</summary>
    private void StartBackgroundWork()
    {
        if (_backgroundStarted || App.ScreenshotFolder is not null) return;
        _backgroundStarted = true;
        SingleInstance.Listen(path => Dispatcher.BeginInvoke(async () => await OpenFromOutsideAsync(path)));
        _hwnd = HwndSource.FromHwnd(new WindowInteropHelper(this).EnsureHandle());
        _hwnd?.AddHook(WndProc);
        WatchSettings.Changed += ApplyWatches;
        ApplyWatches();
    }

    private void BringToFront()
    {
        if (!IsVisible) Show();
        if (WindowState == WindowState.Minimized) WindowState = WindowState.Normal;
        // Windows often only flashes the taskbar for Activate() from another start; a short Topmost brings it up.
        Topmost = true;
        Activate();
        Topmost = false;
    }

    // ---------- Watch tab ----------

    private void RefreshWatch()
    {
        SetWatchCard(DownloadsWatchState, DownloadsWatchButton, DownloadsWatchButtonText, WatchSettings.Downloads);
        SetWatchCard(UsbCheckState, UsbCheckButton, UsbCheckButtonText, WatchSettings.Usb);
        SetWatchCard(LinkWatchState, LinkWatchButton, LinkWatchButtonText, WatchSettings.Links);
        SetWatchCard(StartupWatchState, StartupWatchButton, StartupWatchButtonText, StartWithWindowsOn);
        var allOn = WatchSettings.Downloads && WatchSettings.Usb && WatchSettings.Links;
        AllWatchesText.Text = allOn ? "Turn All Off" : "Turn All On";
    }

    private static bool StartWithWindowsOn
    {
        get
        {
            try { return App.ScreenshotFolder is null && StartWithWindows.Enabled; }
            catch (Exception ex) when (ex is UnauthorizedAccessException or System.Security.SecurityException or IOException) { return false; }
        }
    }

    private void SetWatchCard(System.Windows.Controls.TextBlock state, System.Windows.Controls.Button button, System.Windows.Controls.TextBlock text, bool on)
    {
        state.Text = on ? "ON" : "OFF";
        state.SetResourceReference(ForegroundProperty, on ? "OkBrush" : "MutedBrush");
        text.Text = on ? "Turn Off" : "Turn On";
        button.Style = (Style)FindResource(on ? "GhostButton" : "PrimaryButton");
    }

    private void DownloadsWatch_Click(object sender, RoutedEventArgs e)
    {
        WatchSettings.SetDownloads(!WatchSettings.Downloads);
        Talon.Say(WatchSettings.Downloads ? TalonLines.DownloadsOn : TalonLines.WatchOff);
    }

    private void UsbCheck_Click(object sender, RoutedEventArgs e)
    {
        WatchSettings.SetUsb(!WatchSettings.Usb);
        Talon.Say(WatchSettings.Usb ? TalonLines.UsbOn : TalonLines.WatchOff);
    }

    private void LinkWatch_Click(object sender, RoutedEventArgs e)
    {
        WatchSettings.SetLinks(!WatchSettings.Links);
        Talon.Say(WatchSettings.Links ? TalonLines.LinksOn : TalonLines.WatchOff);
    }

    private void AllWatches_Click(object sender, RoutedEventArgs e)
    {
        var on = !(WatchSettings.Downloads && WatchSettings.Usb && WatchSettings.Links);
        WatchSettings.SetDownloads(on);
        WatchSettings.SetUsb(on);
        WatchSettings.SetLinks(on);
        Talon.Say(on ? TalonLines.Catchphrase : TalonLines.WatchOff);
    }

    /// <summary>A change to Windows (one Run entry): ask first, then an OK pop-up with Undo.</summary>
    private void StartupWatch_Click(object sender, RoutedEventArgs e)
    {
        var turnOn = !StartWithWindowsOn;
        if (turnOn && !MessageDialog.Confirm(this, "Start Eagle Eye with Windows?",
                "When you sign in, Eagle Eye starts next to the clock (no window) so your watches keep working.\n\n" +
                "Eagle Eye adds one entry for your user only (no admin rights). Turn it off here at any time; that removes it.",
                "Start with Windows"))
            return;
        try
        {
            if (turnOn) StartWithWindows.Enable();
            else StartWithWindows.Disable();
            RefreshWatch();
            var undo = MessageDialog.Show(this, turnOn ? "Eagle Eye starts with Windows" : "Eagle Eye no longer starts with Windows",
                turnOn ? "Next time you sign in, Eagle Eye starts next to the clock. If you move EagleEye.exe, start it once from the new place."
                       : "The start entry is removed. Start Eagle Eye yourself when you want the watches.", null, "OK", "Undo") == 1;
            if (undo)
            {
                if (turnOn) StartWithWindows.Disable();
                else StartWithWindows.Enable();
                RefreshWatch();
            }
        }
        catch (Exception ex) when (ex is UnauthorizedAccessException or System.Security.SecurityException or IOException)
        {
            Log.Warn("startup", $"Change failed: {ex.GetType().Name}");
            MessageDialog.Show(this, "Nothing was changed", "Windows did not allow the change.");
        }
    }

    // ---------- Turn the watches on and off ----------

    private void ApplyWatches()
    {
        RefreshWatch();

        if (WatchSettings.Downloads && _downloads is null) StartDownloadsWatch();
        else if (!WatchSettings.Downloads && _downloads is not null)
        {
            _downloads.Dispose();
            _downloads = null;
        }

        if (_hwnd is not null && WatchSettings.Links != _clipboardListening)
        {
            if (WatchSettings.Links)
            {
                _clipboardListening = AddClipboardFormatListener(_hwnd.Handle);
            }
            else
            {
                RemoveClipboardFormatListener(_hwnd.Handle);
                _clipboardListening = false;
            }
        }

        if (WatchSettings.AnyOn && _tray is null)
        {
            try
            {
                _tray = new Tray(BringToFront, ExitFromTray);
            }
            catch (Exception ex) when (ex is IOException or InvalidOperationException or ArgumentException)
            {
                Log.Warn("watch", $"No notification-area icon: {ex.GetType().Name}");
            }
        }
        if (_tray is not null) _tray.Visible = WatchSettings.AnyOn;
    }

    private void ExitFromTray()
    {
        _exiting = true;
        Close();
    }

    /// <summary>With a watch on, the close button hides the window: Eagle Eye keeps watching from the notification area.</summary>
    protected override void OnClosing(System.ComponentModel.CancelEventArgs e)
    {
        if (!_exiting && WatchSettings.AnyOn && _tray is { Visible: true } && App.ScreenshotFolder is null)
        {
            e.Cancel = true;
            Hide();
            Log.Info("watch", "Window hidden, still on watch");
            if (!WatchSettings.TrayNoteShown)
            {
                WatchSettings.MarkTrayNoteShown();
                new WatchPopup("EAGLE EYE", null, false, "Still on watch",
                    "Eagle Eye keeps watching from the notification area, next to the clock. Right-click its icon there to exit.",
                    new[] { new PopupButton("OK", () => { }, Primary: true) }).ShowInCorner();
            }
        }
        base.OnClosing(e);
    }

    protected override void OnClosed(EventArgs e)
    {
        _downloads?.Dispose();
        if (_clipboardListening && _hwnd is not null) RemoveClipboardFormatListener(_hwnd.Handle);
        _tray?.Dispose();
        foreach (var window in Application.Current.Windows.OfType<WatchPopup>().ToList()) window.Close();
        base.OnClosed(e);
    }

    private IntPtr WndProc(IntPtr hwnd, int msg, IntPtr wParam, IntPtr lParam, ref bool handled)
    {
        if (msg == WmClipboardUpdate && WatchSettings.Links)
            Dispatcher.BeginInvoke(async () => await CheckCopiedLinkAsync());
        else if (msg == WmDeviceChange && wParam.ToInt64() == DbtDeviceArrival && WatchSettings.Usb && lParam != IntPtr.Zero)
            OnDeviceArrived(lParam);
        return IntPtr.Zero;
    }

    // ---------- Downloads Watch ----------

    private void StartDownloadsWatch()
    {
        var folder = KnownFolders.Downloads;
        try
        {
            _downloads = new FileSystemWatcher(folder)
            {
                NotifyFilter = NotifyFilters.FileName,
                IncludeSubdirectories = false,
                InternalBufferSize = 64 * 1024,
            };
            _downloads.Created += (_, e) => Dispatcher.BeginInvoke(() => QueueDownload(e.FullPath));
            _downloads.Renamed += (_, e) => Dispatcher.BeginInvoke(() => QueueDownload(e.FullPath));
            _downloads.Error += (_, e) => Log.Warn("watch", $"Downloads Watch error: {e.GetException().GetType().Name}");
            _downloads.EnableRaisingEvents = true;
            Log.Info("watch", "Downloads Watch started");
        }
        catch (Exception ex) when (ex is IOException or ArgumentException or UnauthorizedAccessException)
        {
            Log.Warn("watch", $"Downloads Watch could not start: {ex.GetType().Name}");
            _downloads?.Dispose();
            _downloads = null;
            new WatchPopup("DOWNLOADS WATCH", null, false, "Downloads Watch could not start",
                "Windows does not let Eagle Eye watch your Downloads folder. Scan files yourself with Scan a File.",
                new[] { new PopupButton("OK", () => { }, Primary: true) }).ShowInCorner();
        }
    }

    private void QueueDownload(string path)
    {
        if (!WatchSettings.Downloads) return;
        // Eagle Eye's own update files, when EagleEye.exe sits in Downloads.
        if (Environment.ProcessPath is { } exe && path.StartsWith(exe, StringComparison.OrdinalIgnoreCase)) return;
        if (!WatchRules.ShouldCheckDownload(Path.GetFileName(path))) return;
        if (!_waitingDownloads.Add(path)) return;
        _ = CheckDownloadAsync(path);
    }

    private async Task CheckDownloadAsync(string path)
    {
        try
        {
            if (!await WaitUntilFinishedAsync(path)) return;
            await _downloadGate.WaitAsync();
            try
            {
                if (!WatchSettings.Downloads || !File.Exists(path)) return;
                var facts = await FileScanner.ScanAsync(path, new Progress<FileScanner.Step>(), CancellationToken.None);
                var verdict = FileVerdict.Decide(facts);
                Log.Info("watch", $"Download checked: {verdict.Level}");
                ScanHistory.Add(new HistoryEntry(DateTime.Now, facts.FileName, verdict.Level, verdict.Headline));
                var alert = verdict.Level is VerdictLevel.Suspect or VerdictLevel.Threat;
                new WatchPopup("DOWNLOADS WATCH", verdict.Level, false, facts.FileName, verdict.Headline,
                    new[] { new PopupButton("Show Details", () => ShowWatchedFile(path, facts), Primary: alert) }).ShowInCorner();
            }
            finally
            {
                _downloadGate.Release();
            }
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            Log.Warn("watch", $"Download not checked: {ex.GetType().Name}");
        }
        finally
        {
            _waitingDownloads.Remove(path);
        }
    }

    /// <summary>
    /// Waits until the browser is done with the file: the size stays the same and no program still writes to it.
    /// False when the file went away (a browser renames its temporary file at the end; that new name is checked).
    /// </summary>
    private static async Task<bool> WaitUntilFinishedAsync(string path)
    {
        long lastSize = -1;
        var until = DateTime.UtcNow.AddMinutes(30);
        while (DateTime.UtcNow < until)
        {
            await Task.Delay(1500);
            if (!File.Exists(path)) return false;
            long size;
            try { size = new FileInfo(path).Length; }
            catch (IOException) { continue; }
            // Firefox: an empty file with the final name while "name.part" fills up. Wait for the real file.
            if (WatchRules.StillDownloading(size, File.Exists(path + ".part")))
            {
                lastSize = -1;
                continue;
            }
            if (size == lastSize)
            {
                try
                {
                    using var probe = new FileStream(path, FileMode.Open, System.IO.FileAccess.Read, FileShare.Read);
                    return true;
                }
                catch (IOException) { }
                catch (UnauthorizedAccessException) { return false; }
            }
            lastSize = size;
        }
        return false;
    }

    private void ShowWatchedFile(string path, ScanFacts facts)
    {
        BringToFront();
        ShowPage(Page.Scan, speak: false);
        ClearFolder();
        _scannedPath = path;
        ShowScanResult(facts, remember: false);
    }

    // ---------- USB Drive Check ----------

    private void OnDeviceArrived(IntPtr lParam)
    {
        if (Marshal.ReadInt32(lParam, 4) != DbtDevTypVolume) return;
        var mask = Marshal.ReadInt32(lParam, 12);
        var flags = Marshal.ReadInt16(lParam, 16);
        if ((flags & (DbtfMedia | DbtfNet)) != 0) return; // a CD/DVD put in, or a network drive
        for (var i = 0; i < 26; i++)
        {
            if ((mask & (1 << i)) == 0) continue;
            var root = $"{(char)('A' + i)}:\\";
            Dispatcher.BeginInvoke(() => AskToScanDrive(root));
        }
    }

    private void AskToScanDrive(string root)
    {
        string name;
        try
        {
            var drive = new DriveInfo(root);
            if (!drive.IsReady || drive.DriveType is not (DriveType.Removable or DriveType.Fixed)) return;
            name = string.IsNullOrWhiteSpace(drive.VolumeLabel) ? $"Drive {root.TrimEnd('\\')}" : $"{drive.VolumeLabel} ({root.TrimEnd('\\')})";
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ArgumentException)
        {
            return;
        }
        Log.Info("watch", "Drive connected, asking");
        if (IsVisible) Talon.Say(TalonLines.UsbArrived);
        new WatchPopup("USB DRIVE CHECK", null, false, name, "A drive was connected. Do you want Eagle Eye to scan it?",
            new[]
            {
                new PopupButton("Scan Drive", () => _ = ScanDriveAsync(root), Primary: true),
                new PopupButton("Not Now", () => { }),
            }).ShowInCorner();
    }

    private async Task ScanDriveAsync(string root)
    {
        BringToFront();
        ShowPage(Page.Scan, speak: false);
        if (!Directory.Exists(root))
        {
            Talon.Say("That drive is gone. Plug it in again.");
            return;
        }
        await ScanFolderAsync(root);
    }

    // ---------- Copied Link Check ----------

    private async Task CheckCopiedLinkAsync()
    {
        // Copies inside Eagle Eye are not checked.
        if (IsActive) return;
        string? text = null;
        for (var attempt = 0; attempt < 4 && text is null; attempt++)
        {
            try
            {
                if (!Clipboard.ContainsText()) return;
                text = Clipboard.GetText();
            }
            catch (ExternalException)
            {
                await Task.Delay(120); // another program still holds the clipboard
            }
        }
        if (WatchRules.CopiedLink(text) is not { } link) return;
        if (link == _lastLink && DateTime.UtcNow - _lastLinkAt < TimeSpan.FromSeconds(15)) return;
        _lastLink = link;
        _lastLinkAt = DateTime.UtcNow;

        var verdict = LinkCheck.Check(link);
        if (verdict.Level == VerdictLevel.NotChecked) return;
        Log.Info("watch", $"Copied link checked: {verdict.Level}");
        ScanHistory.Add(new HistoryEntry(DateTime.Now, verdict.Host ?? "link", verdict.Level, verdict.Headline, IsLink: true));
        ShowLinkPopup(link, verdict);
    }

    private WatchPopup ShowLinkPopup(string link, LinkVerdictResult verdict, bool show = true)
    {
        var alert = verdict.Level is VerdictLevel.Suspect or VerdictLevel.Threat;
        var popup = new WatchPopup("COPIED LINK CHECK", verdict.Level, true, verdict.Host ?? "Link",
            alert ? $"Alert: {verdict.Headline}" : "All clear. No warning signs in this link.",
            alert ? new[] { new PopupButton("Show Details", () => ShowWatchedLink(link), Primary: true) } : Array.Empty<PopupButton>());
        if (show) popup.ShowInCorner();
        return popup;
    }

    private void ShowWatchedLink(string link)
    {
        BringToFront();
        ShowPage(Page.Download, speak: false);
        LinkBox.Text = link;
        CheckLink(remember: false);
        LinkFindings.Visibility = Visibility.Visible;
        LinkDetailsText.Text = "Hide Details";
    }

    [DllImport("user32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool AddClipboardFormatListener(IntPtr hwnd);

    [DllImport("user32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool RemoveClipboardFormatListener(IntPtr hwnd);
}
