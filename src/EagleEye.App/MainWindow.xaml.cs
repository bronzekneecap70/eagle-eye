using System.Diagnostics;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using EagleEye.App.Dialogs;
using EagleEye.App.Services;
using EagleEye.Core;
using EagleEye.Core.Updates;

namespace EagleEye.App;

/// <summary>The window frame: tabs, layout for wide and tall windows, the gear menu, Online/Offline and Agent Talon.</summary>
public partial class MainWindow : Window
{
    private enum Page { Scan, Download, Watch, Quarantine, History }

    private Page _page = Page.Scan;
    private bool? _tall;

    public MainWindow()
    {
        InitializeComponent();
        WindowLook.Attach(this);
        WindowLook.CenterOnPrimary(this);
        VersionText.Text = $"Version {AppData.Version}";

        Network.Changed += RefreshNetworkButton;
        Theme.Changed += RefreshMenu;
        HolidayCostume.Changed += RefreshMenu;
        Updater.Changed += RefreshMenu;
        Quarantine.Changed += RefreshQuarantine;
        ScanHistory.Changed += RefreshHistory;
        RefreshNetworkButton();
        RefreshMenu();
        RefreshQuarantine();
        RefreshHistory();
        RefreshWatch();

        Loaded += async (_, _) =>
        {
            if (App.ScreenshotFolder is { } folder)
            {
                await TakeScreenshotsAsync(folder);
                return;
            }
            StartBackgroundWork();
            if (App.JustUpdated)
            {
                Updater.CleanUpAfterUpdate();
                Talon.Say($"Upgrade complete. Version {AppData.Version} on duty.");
            }
            else if (Network.CanUse)
            {
                _ = CheckUpdatesQuietlyAsync();
            }
            ShowWhatsNew();
            if (App.StartPath is { } start)
            {
                await ScanPathAsync(start);
                return;
            }
            Talon.Say(HolidayCostume.Current != Holiday.None
                ? TalonLines.ForHoliday(HolidayCostume.Current)[0]
                : "Agent on duty. Nothing gets past me.");
        };
    }

    // ---------- What's New (family rule 24) ----------

    private const string WhatsNewFile = "whatsnew.json";

    /// <summary>After an update: one pop-up with what changed. A new user sees nothing. Shown once per version.</summary>
    private void ShowWhatsNew()
    {
        string? lastSeen = null;
        try
        {
            if (AppData.Load(WhatsNewFile) is { } json)
                lastSeen = System.Text.Json.JsonDocument.Parse(json).RootElement.GetProperty("seen").GetString();
        }
        catch (Exception ex) when (ex is System.Text.Json.JsonException or KeyNotFoundException or InvalidOperationException) { }

        var lines = WhatsNew.LinesFor(AppData.Version, lastSeen, App.ExistingUser || App.JustUpdated);
        if (!AppData.Version.Contains('-'))
            AppData.Save(WhatsNewFile, System.Text.Json.JsonSerializer.Serialize(new { seen = AppData.Version }));
        if (lines.Count > 0) MessageDialog.Show(this, WhatsNewTitle, WhatsNewText(lines));
        else if (App.JustUpdated)
            MessageDialog.Show(this, "Eagle Eye is updated", $"You now have Eagle Eye {AppData.Version}. Your quarantine, history and settings stay.");
    }

    private static string WhatsNewTitle => $"What's New in Eagle Eye {AppData.Version}";

    private static string WhatsNewText(IReadOnlyList<string> lines) =>
        string.Join("\n", lines.Select(l => "•  " + l)) + "\n\nYour quarantine, history and settings stay.";

    // ---------- Tabs ----------

    private void Tab_Checked(object sender, RoutedEventArgs e)
    {
        if (!IsLoaded && sender != ScanTab) return;
        var page = sender == DownloadTab ? Page.Download
            : sender == WatchTab ? Page.Watch
            : sender == QuarantineTab ? Page.Quarantine
            : sender == HistoryTab ? Page.History
            : Page.Scan;
        ShowPage(page, speak: IsLoaded);
    }

    private void ShowPage(Page page, bool speak = true)
    {
        if (ScanPage is null) return;
        if (page != _page) Log.Info("page", page.ToString());
        _page = page;
        ScanPage.Visibility = Vis(page == Page.Scan);
        DownloadPage.Visibility = Vis(page == Page.Download);
        WatchPage.Visibility = Vis(page == Page.Watch);
        QuarantinePage.Visibility = Vis(page == Page.Quarantine);
        HistoryPage.Visibility = Vis(page == Page.History);
        var tab = page switch
        {
            Page.Download => DownloadTab,
            Page.Watch => WatchTab,
            Page.Quarantine => QuarantineTab,
            Page.History => HistoryTab,
            _ => ScanTab,
        };
        if (tab.IsChecked != true) tab.IsChecked = true;
        if (!speak) return;
        Talon.Say(page switch
        {
            Page.Download => "Got a link from a stranger? Let me look first.",
            Page.Watch => TalonLines.WatchPage,
            Page.Quarantine => QuarantineList.Items.Count == 0 ? "Quiet shift. I like quiet." : "Everything in here stays under guard.",
            Page.History => "Every case, on record.",
            _ => "Agent on duty. Nothing gets past me.",
        });
    }

    private static Visibility Vis(bool show) => show ? Visibility.Visible : Visibility.Collapsed;

    // ---------- Layout: wide window, narrow window, tall window ----------

    private void Root_SizeChanged(object sender, SizeChangedEventArgs e)
    {
        Talon.FitTo(e.NewSize.Height);
        var tall = e.NewSize.Height > e.NewSize.Width;
        if (tall == _tall) return;
        _tall = tall;
        UseTallLayout(tall);
    }

    /// <summary>A narrow main area: Talon steps out, so the page keeps its room and he never covers a button.</summary>
    private void Main_SizeChanged(object sender, SizeChangedEventArgs e)
    {
        var room = e.NewSize.Width >= 860;
        AgentColumn.Width = new GridLength(room ? 300 : 0);
        Talon.Visibility = Vis(room);
    }

    /// <summary>Tall window (vertical monitor): the sidebar becomes a bar across the top, with the tabs side by side.</summary>
    private void UseTallLayout(bool tall)
    {
        SideDock.Children.Clear();
        TopBar.Children.Clear();
        if (tall)
        {
            Grid.SetColumn(BrandBlock, 0);
            Grid.SetColumn(TabList, 1);
            TopBar.Children.Add(BrandBlock);
            TopBar.Children.Add(TabList);
            TabList.Orientation = Orientation.Horizontal;
            TabList.Margin = new Thickness(36, 4, 0, 0);
            TabList.VerticalAlignment = VerticalAlignment.Center;
        }
        else
        {
            DockPanel.SetDock(BrandBlock, Dock.Top);
            DockPanel.SetDock(TabList, Dock.Top);
            DockPanel.SetDock(SideFooter, Dock.Bottom);
            SideDock.Children.Add(BrandBlock);
            SideDock.Children.Add(TabList);
            SideDock.Children.Add(SideFooter);
            TabList.Orientation = Orientation.Vertical;
            TabList.Margin = new Thickness(-8, 30, 0, 0);
            TabList.VerticalAlignment = VerticalAlignment.Top;
        }
        foreach (var tab in new[] { ScanTab, DownloadTab, WatchTab, QuarantineTab, HistoryTab })
            tab.Margin = tall ? new Thickness(0, 0, 4, 4) : new Thickness(0, 0, 0, 4);
        TopBar.Visibility = Vis(tall);
        SideDock.Visibility = Vis(!tall);

        Grid.SetRowSpan(SidebarBorder, tall ? 1 : 2);
        Grid.SetColumnSpan(SidebarBorder, tall ? 2 : 1);
        SidebarBorder.BorderThickness = tall ? new Thickness(0, 0, 0, 1) : new Thickness(0, 0, 1, 0);
        Grid.SetRow(MainArea, tall ? 1 : 0);
        Grid.SetRowSpan(MainArea, tall ? 1 : 2);
        Grid.SetColumn(MainArea, tall ? 0 : 1);
        Grid.SetColumnSpan(MainArea, tall ? 2 : 1);
    }

    // ---------- Online / Offline ----------

    private void Network_Click(object sender, RoutedEventArgs e)
    {
        Network.SetEnabled(!Network.Enabled);
        Talon.Say(Network.Enabled
            ? "Online. I still ask before anything leaves this PC."
            : "Offline. Nothing leaves this PC.");
    }

    private void RefreshNetworkButton()
    {
        var on = Network.Enabled;
        NetworkText.Text = !on ? "Offline" : Network.Connected ? "Online" : "No connection";
        NetworkButton.SetResourceReference(ForegroundProperty, on && Network.Connected ? "OkBrush" : "MutedBrush");
        NetworkButton.ToolTip = on
            ? "Online: Eagle Eye may connect, but only when you click Check Online or Send, and it asks first. Click to go Offline."
            : "Offline: Eagle Eye makes no connections. Everything except the online fingerprint check and bug reports works offline. Click to go Online.";
    }

    // ---------- Gear menu ----------

    private DateTime _menuClosedAt = DateTime.MinValue;

    private void Gear_Click(object sender, RoutedEventArgs e)
    {
        // A click on the gear also closes the open menu (it counts as a click outside). Do not open it again then.
        if ((DateTime.UtcNow - _menuClosedAt).TotalMilliseconds < 300) return;
        SettingsMenu.IsOpen = !SettingsMenu.IsOpen;
    }

    private void SettingsMenu_Closed(object sender, EventArgs e) => _menuClosedAt = DateTime.UtcNow;

    private void Theme_Click(object sender, RoutedEventArgs e)
    {
        Theme.Next();
        Talon.Say(Theme.Choice switch
        {
            ThemeChoice.Light => "Briefing room lights on.",
            ThemeChoice.Dark => "Night op. Lights off.",
            _ => "I follow your Windows setting for light or dark. I only read it.",
        });
    }

    private void Costume_Click(object sender, RoutedEventArgs e)
    {
        HolidayCostume.Toggle();
        Talon.Say(HolidayCostume.Enabled
            ? "Holiday costumes on. Near a holiday, I dress for it."
            : "Holiday costumes off. Black suit all year.");
    }

    private void RefreshMenu()
    {
        ThemeText.Text = "Theme: " + Theme.ChoiceText;
        ThemeButton.ToolTip = "Click to switch: Same as Windows, Dark, Light. \"Same as Windows\" follows your Windows setting for apps.";
        CostumeText.Text = "Holiday costumes: " + (HolidayCostume.Enabled ? "On" : "Off");
        ShellMenuText.Text = "Right-click menu: " + (ShellMenu.Enabled ? "On" : "Off");
        UpdateText.Text = Updater.Available is { } release ? $"Update to {release.Version}" : "Check for Updates";
        UpdateText.Foreground = (System.Windows.Media.Brush)FindResource(Updater.Available is null ? "TextBrush" : "HighlightBrush");
        CostumeButton.ToolTip = "Near a holiday (7 days before to 1 day after), Agent Talon wears a costume. Uses only your PC clock." +
                                (HolidayCostume.Current != Holiday.None ? $" Now: {Holidays.Name(HolidayCostume.Current)}." : "");
    }

    private void ReportBug_Click(object sender, RoutedEventArgs e)
    {
        SettingsMenu.IsOpen = false;
        ReportDialog.Open(this, bug: true);
    }

    private void RequestFeature_Click(object sender, RoutedEventArgs e)
    {
        SettingsMenu.IsOpen = false;
        ReportDialog.Open(this, bug: false);
    }

    private void OpenLogs_Click(object sender, RoutedEventArgs e)
    {
        SettingsMenu.IsOpen = false;
        Directory.CreateDirectory(Log.Folder);
        Process.Start(new ProcessStartInfo("explorer.exe", $"\"{Log.Folder}\"") { UseShellExecute = true });
    }

    // ---------- Updates ----------

    private async Task CheckUpdatesQuietlyAsync()
    {
        try
        {
            if (await Updater.CheckAsync() is { } release) Talon.Say($"New orders: version {release.Version} is out. See the gear menu.");
        }
        catch (UpdateException ex)
        {
            Log.Info("update", $"Quiet check failed: {ex.InnerException?.GetType().Name ?? "no answer"}");
        }
    }

    private async void CheckUpdates_Click(object sender, RoutedEventArgs e)
    {
        SettingsMenu.IsOpen = false;
        if (!Network.Enabled)
        {
            if (!MessageDialog.Confirm(this, "Go Online to check for updates?",
                    "Eagle Eye asks the Eagle Eye page on GitHub which version is the newest. It sends nothing about you or your files.",
                    "Go Online and Check"))
                return;
            Network.SetEnabled(true);
        }
        ReleaseInfo? release;
        try
        {
            UpdateButton.IsEnabled = false;
            release = Updater.Available ?? await Updater.CheckAsync();
        }
        catch (UpdateException ex)
        {
            MessageDialog.Show(this, "Could not check for updates", ex.Message);
            return;
        }
        finally
        {
            UpdateButton.IsEnabled = true;
        }
        if (release is null)
        {
            MessageDialog.Show(this, "You have the newest version", $"Eagle Eye {AppData.Version} is the newest version.");
            return;
        }

        var news = release.NoteLines();
        var text = $"You have Eagle Eye {AppData.Version}. Version {release.Version} is out." +
                   (news.Count > 0 ? "\n\nWhat is new:\n" + string.Join("\n", news.Select(n => "• " + n)) : "") +
                   $"\n\nEagle Eye downloads it (about {Math.Max(1, release.Size / 1_000_000)} MB), checks it against the release page, and starts again. Your quarantine, history and settings stay. To go back later, download the old version from the release page.";
        if (!MessageDialog.Confirm(this, "Update Eagle Eye?", text, "Update Now")) return;

        var progress = new ProgressDialog(this, $"Downloading Eagle Eye {release.Version}...");
        try
        {
            IsEnabled = false;
            progress.Show();
            await Updater.InstallAsync(release, new Progress<double>(p => progress.Value = p));
            progress.Close();
            Log.Info("update", "This copy closes");
            Application.Current.Shutdown(0);
        }
        catch (UpdateException ex)
        {
            progress.Close();
            IsEnabled = true;
            Log.Warn("update", $"Update failed: {ex.InnerException?.GetType().Name ?? "check"}");
            if (MessageDialog.Confirm(this, "Eagle Eye could not update", ex.Message, "Open Release Page"))
                Updater.OpenReleasesPage();
        }
        finally
        {
            IsEnabled = true;
        }
    }

    // ---------- Right-click menu and second starts ----------

    private void ShellMenu_Click(object sender, RoutedEventArgs e)
    {
        SettingsMenu.IsOpen = false;
        var turnOn = !ShellMenu.Enabled;
        if (turnOn && !MessageDialog.Confirm(this, "Add \"Scan with Eagle Eye\" to the right-click menu?",
                "Right-click a file or folder and choose \"Scan with Eagle Eye\". On Windows 11 it is under \"Show more options\".\n\n" +
                "Eagle Eye adds 2 small entries for your user only (no admin rights). Turn it off here at any time; that removes them.",
                "Add to Right-Click Menu"))
            return;
        try
        {
            if (turnOn) ShellMenu.Enable();
            else ShellMenu.Disable();
            RefreshMenu();
            var undo = MessageDialog.Show(this, turnOn ? "Right-click entry added" : "Right-click entry removed",
                turnOn ? "Right-click a file or folder and choose \"Scan with Eagle Eye\". If you move EagleEye.exe, start it once from the new place."
                       : "\"Scan with Eagle Eye\" is no longer in the right-click menu.", null, "OK", "Undo") == 1;
            if (undo)
            {
                if (turnOn) ShellMenu.Disable();
                else ShellMenu.Enable();
                RefreshMenu();
            }
        }
        catch (Exception ex) when (ex is UnauthorizedAccessException or System.Security.SecurityException or IOException)
        {
            Log.Warn("shell", $"Change failed: {ex.GetType().Name}");
            MessageDialog.Show(this, "Nothing was changed", "Windows did not allow the change to the right-click menu.");
        }
    }

    /// <summary>A second start (for example the right-click menu) sent a path, or "" to show the window.</summary>
    private async Task OpenFromOutsideAsync(string path)
    {
        BringToFront();
        if (path.Length > 0) await ScanPathAsync(path);
    }

    private async Task ScanPathAsync(string path)
    {
        ShowPage(Page.Scan, speak: false);
        if (Directory.Exists(path)) await ScanFolderAsync(path);
        else if (File.Exists(path)) await ScanFileAsync(path);
        else Talon.Say("I can't find that file. It may have moved.");
    }

    // ---------- Drag and drop ----------

    private void Window_DragOver(object sender, DragEventArgs e)
    {
        e.Effects = e.Data.GetDataPresent(DataFormats.FileDrop) ? DragDropEffects.Copy : DragDropEffects.None;
        e.Handled = true;
    }

    private async void Window_Drop(object sender, DragEventArgs e)
    {
        if (e.Data.GetData(DataFormats.FileDrop) is not string[] { Length: > 0 } paths) return;
        ShowPage(Page.Scan, speak: false);
        if (paths.Length > 1)
        {
            Talon.Say("One at a time, please. Drop one file or one folder.");
            return;
        }
        await ScanPathAsync(paths[0]);
    }
}
