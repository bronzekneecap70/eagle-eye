using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using EagleEye.App.Dialogs;
using EagleEye.App.Services;
using EagleEye.Core;
using EagleEye.Core.Links;
using EagleEye.Core.Scanning;

namespace EagleEye.App;

/// <summary>
/// Layout check for test builds: "EagleEye.exe --screenshots &lt;folder&gt;" shows every page at three window sizes
/// (window, full screen wide, full screen tall) in dark and light, saves a PNG of each, and closes.
/// It uses made-up sample data, saves no settings, touches no files and makes no connections.
/// </summary>
public partial class MainWindow
{
    private static readonly (string Name, int Width, int Height)[] ShotSizes =
    {
        ("1-window", 1280, 800),
        ("2-wide", 1920, 1040),
        ("3-tall", 1080, 1880),
    };

    private async Task TakeScreenshotsAsync(string folder)
    {
        Directory.CreateDirectory(folder);
        Network.SetEnabled(false, save: false);
        // Sample state for the Watch tab (not saved in screenshot mode).
        WatchSettings.SetDownloads(true);
        WatchSettings.SetLinks(true);
        Log.Info("screenshots", "Start");

        // Windows does not let a window grow past the build machine's screen, so the page moves into a Canvas
        // (no size limit) and gets each test size itself.
        var root = RootGrid;
        Content = null;
        var canvas = new Canvas();
        canvas.Children.Add(root);
        Content = canvas;

        var pages = new (string Name, Action Show)[]
        {
            ("1-scan", () => { ResetScanPage(); ShowPage(Page.Scan); }),
            ("2-scan-result", () => { ShowPage(Page.Scan, speak: false); ShowSampleScan(); }),
            ("2b-folder-result", () => { ShowPage(Page.Scan, speak: false); ShowSampleFolder(); }),
            ("3-download", () => { ShowPage(Page.Download, speak: false); ShowSampleDownload(); }),
            ("3b-watch", () => { RefreshWatch(); ShowPage(Page.Watch); }),
            ("4-quarantine", () => { ShowQuarantine(SampleQuarantine()); ShowPage(Page.Quarantine); }),
            ("5-history", () => { ShowPage(Page.History); ShowHistory(SampleHistory()); }),
        };

        foreach (var theme in new[] { ThemeChoice.Dark, ThemeChoice.Light })
        {
            Theme.Set(theme, save: false);
            foreach (var (sizeName, w, h) in ShotSizes)
            {
                root.Width = w;
                root.Height = h;
                foreach (var (page, show) in pages)
                {
                    show();
                    await Task.Delay(2200); // layout, bubble pop-in and typing
                    Save(root, Path.Combine(folder, $"{sizeName}-{theme.ToString().ToLowerInvariant()}-{page}.png"), withMenu: false);
                }
                if (sizeName == "1-window") await SaveWhatsNewAsync(Path.Combine(folder, $"9-whats-new-{theme.ToString().ToLowerInvariant()}.png"));
                if (sizeName == "1-window") await SavePopupsAsync(Path.Combine(folder, $"8-popups-{theme.ToString().ToLowerInvariant()}.png"));
                ResetScanPage();
                ShowPage(Page.Scan, speak: false);
                SettingsMenu.IsOpen = true;
                await Task.Delay(700);
                Save(root, Path.Combine(folder, $"{sizeName}-{theme.ToString().ToLowerInvariant()}-6-menu.png"), withMenu: true);
                SettingsMenu.IsOpen = false;
            }
        }

        // Every holiday costume once, in the normal window.
        root.Width = 1280;
        root.Height = 800;
        Theme.Set(ThemeChoice.Dark, save: false);
        ResetScanPage();
        ShowPage(Page.Scan, speak: false);
        foreach (var holiday in Enum.GetValues<Holiday>().Where(h => h != Holiday.None))
        {
            HolidayCostume.Preview(holiday);
            Talon.Say(TalonLines.ForHoliday(holiday)[0], instantly: true);
            await Task.Delay(400);
            Save(root, Path.Combine(folder, $"7-holiday-{holiday.ToString().ToLowerInvariant()}.png"), withMenu: false);
        }

        Log.Info("screenshots", "Done");
        Application.Current.Shutdown(0);
    }

    /// <summary>The What's New pop-up with this version's lines.</summary>
    private async Task SaveWhatsNewAsync(string path)
    {
        var dialog = MessageDialog.Preview(WhatsNewTitle, WhatsNewText(WhatsNew.Notes[0].Lines));
        dialog.Show();
        await Task.Delay(600);
        if (dialog.Content is FrameworkElement content)
        {
            var w = content.ActualWidth;
            var h = content.ActualHeight;
            var visual = new DrawingVisual();
            using (var dc = visual.RenderOpen())
            {
                dc.DrawRectangle(dialog.Background, null, new Rect(0, 0, w, h));
                dc.DrawImage(Render(content, w, h), new Rect(0, 0, w, h));
            }
            var encoder = new PngBitmapEncoder();
            encoder.Frames.Add(BitmapFrame.Create(Render(visual, w, h)));
            using var file = File.Create(path);
            encoder.Save(file);
        }
        dialog.Close();
    }

    /// <summary>The four kinds of watch pop-ups, shown in the screen corner, saved one under the other.</summary>
    private async Task SavePopupsAsync(string path)
    {
        var threat = new ScanFacts
        {
            FileName = "invoice_october.pdf.exe", Size = 2_400_000, Content = ContentType.Program, Sha256 = new string('0', 64),
            Antivirus = new AntivirusFacts(AntivirusState.Clean, "Microsoft Defender Antivirus"),
            Signature = new SignatureFacts(SignatureState.Unsigned), Origin = new OriginFacts(3, "mail-attachments.example"),
        };
        var threatVerdict = FileVerdict.Decide(threat, FamilyApps.None);
        var popups = new List<WatchPopup>
        {
            new("DOWNLOADS WATCH", threatVerdict.Level, false, threat.FileName, threatVerdict.Headline,
                new[] { new PopupButton("Show Details", () => { }, Primary: true) }),
            ShowLinkPopup("https://store.steampowered.com/app/730", LinkCheck.Check("https://store.steampowered.com/app/730"), show: false),
            ShowLinkPopup("https://steamcommunlty-gift.com/claim/free-knife", LinkCheck.Check("https://steamcommunlty-gift.com/claim/free-knife"), show: false),
            new("USB DRIVE CHECK", null, false, "USB DRIVE (E:)", "A drive was connected. Do you want Eagle Eye to scan it?",
                new[] { new PopupButton("Scan Drive", () => { }, Primary: true), new PopupButton("Not Now", () => { }) }),
        };
        foreach (var popup in popups) popup.ShowInCorner();
        await Task.Delay(900);
        const double gap = 16;
        var width = popups.Max(p => p.PopupContent.ActualWidth) + 2 * gap;
        var height = popups.Sum(p => p.PopupContent.ActualHeight + gap) + gap;
        var visual = new DrawingVisual();
        using (var dc = visual.RenderOpen())
        {
            dc.DrawRectangle(Background, null, new Rect(0, 0, width, height));
            var y = gap;
            foreach (var popup in popups)
            {
                var c = popup.PopupContent;
                dc.DrawImage(Render(c, c.ActualWidth, c.ActualHeight), new Rect(gap, y, c.ActualWidth, c.ActualHeight));
                y += c.ActualHeight + gap;
            }
        }
        var bitmap = Render(visual, width, height);
        var encoder = new PngBitmapEncoder();
        encoder.Frames.Add(BitmapFrame.Create(bitmap));
        using (var file = File.Create(path)) encoder.Save(file);
        foreach (var popup in popups) popup.Close();
    }

    private void ResetScanPage()
    {
        _facts = null;
        _verdict = null;
        _scannedPath = null;
        ClearFolder();
        ShowScanState(busy: false);
    }

    private void ShowSampleScan()
    {
        _scannedPath = "sample";
        ShowScanResult(new ScanFacts
        {
            FileName = "free_skins_pack.zip",
            Size = 48_213_504,
            Content = ContentType.Zip,
            Sha256 = "9f2c4e7a1b0d63f5c8e2a4b6d1f0e9c7a3b5d2e8f4c6a1b9d7e3f5a2c4b6d8e0",
            Antivirus = new AntivirusFacts(AntivirusState.Clean, "Microsoft Defender Antivirus"),
            Origin = new OriginFacts(3, "free-skins-giveaway.example"),
            Archive = new ArchiveFacts(3, 1, 0, new[] { "skins_preview.png.exe" }),
        }, remember: false);
        ScanFindings.Visibility = Visibility.Visible;
        DetailsText.Text = "Hide Details";
    }

    private void ShowSampleFolder()
    {
        static ScanFacts Sample(string name, ContentType content, SignatureFacts signature, ArchiveFacts? archive = null) => new()
        {
            FileName = name,
            Size = 1_000_000,
            Content = content,
            Sha256 = new string('0', 64),
            Antivirus = new AntivirusFacts(AntivirusState.Clean, "Microsoft Defender Antivirus"),
            Signature = signature,
            Origin = new OriginFacts(3, "downloads.example"),
            Archive = archive,
        };
        var unsigned = new SignatureFacts(SignatureState.Unsigned);
        var signed = new SignatureFacts(SignatureState.Valid, "Example Software Ltd");
        var samples = new[]
        {
            Sample("free_skins_pack.zip", ContentType.Zip, SignatureFacts.NotChecked, new ArchiveFacts(3, 1, 0, new[] { "skins_preview.png.exe" })),
            Sample("invoice_october.pdf.exe", ContentType.Program, unsigned),
            Sample("mod-loader.exe", ContentType.Program, unsigned),
            Sample("GameLauncherSetup.exe", ContentType.Program, signed),
            Sample("patch-notes.pdf", ContentType.Pdf, SignatureFacts.NotChecked),
            Sample("wallpaper.png", ContentType.Image, SignatureFacts.NotChecked),
        };
        _folderFiles = samples.Select(f => new FolderFile("sample", f.FileName, f, FileVerdict.Decide(f, FamilyApps.None))).ToList();
        _folderPath = "Downloads";
        _folderUnreadable = 0;
        _folderAtLimit = false;
        _folderShowAll = false;
        ShowFolderResult();
        Talon.Say(TalonLines.ForVerdict(VerdictLevel.Threat));
    }

    private void ShowSampleDownload()
    {
        LinkBox.Text = "https://steamcommunlty-gift.com/claim/free-knife";
        CheckLink(remember: false);
        LinkFindings.Visibility = Visibility.Visible;
        LinkDetailsText.Text = "Hide Details";
        HashBox.Text = "9f2c4e7a1b0d63f5c8e2a4b6d1f0e9c7a3b5d2e8f4c6a1b9d7e3f5a2c4b6d8e0";
        ShowCompare(VerdictLevel.Cleared, "Same code. \"OBS-Studio-Installer.exe\" is the real file, unchanged.");
    }

    private static List<QuarantineRow> SampleQuarantine() => new()
    {
        new(new QuarantineEntry("a1", "crack_v2_FINAL.exe", "", DateTime.Today.AddHours(14).AddMinutes(2), VerdictLevel.Threat, "")),
        new(new QuarantineEntry("b2", "invoice_october.pdf.exe", "", DateTime.Today.AddDays(-2).AddHours(9), VerdictLevel.Suspect, "")),
    };

    private static List<HistoryRow> SampleHistory() => new()
    {
        new(new HistoryEntry(DateTime.Today.AddHours(14), "free_skins_pack.zip", VerdictLevel.Threat, "Disguised program inside: skins_preview.png.exe")),
        new(new HistoryEntry(DateTime.Today.AddHours(13).AddMinutes(41), "steamcommunlty-gift.com", VerdictLevel.Threat, "Pretends to be Steam", IsLink: true)),
        new(new HistoryEntry(DateTime.Today.AddDays(-1).AddHours(20), "OBS-Studio-Installer.exe", VerdictLevel.Cleared, "No threats found. The file looks safe.")),
        new(new HistoryEntry(DateTime.Today.AddDays(-3).AddHours(18), "mod_loader.exe", VerdictLevel.Suspect, "No known maker")),
    };

    /// <summary>The page on the window background; with the gear menu drawn on top when it is open (a popup is its own window).</summary>
    private void Save(FrameworkElement element, string path, bool withMenu)
    {
        UpdateLayout();
        var size = new Rect(0, 0, element.ActualWidth, element.ActualHeight);
        var visual = new DrawingVisual();
        using (var dc = visual.RenderOpen())
        {
            dc.DrawRectangle(Background, null, size);
            dc.DrawImage(Render(element, size.Width, size.Height), size);
            if (withMenu && SettingsMenu.Child is FrameworkElement menu && menu.ActualWidth > 0)
            {
                var at = GearButton.TranslatePoint(new Point(0, GearButton.ActualHeight + SettingsMenu.VerticalOffset), element);
                dc.DrawImage(Render(menu, menu.ActualWidth, menu.ActualHeight), new Rect(at, new Size(menu.ActualWidth, menu.ActualHeight)));
            }
        }
        var bitmap = Render(visual, size.Width, size.Height);
        var encoder = new PngBitmapEncoder();
        encoder.Frames.Add(BitmapFrame.Create(bitmap));
        using var file = File.Create(path);
        encoder.Save(file);
    }

    private static RenderTargetBitmap Render(Visual visual, double width, double height)
    {
        var bitmap = new RenderTargetBitmap((int)Math.Ceiling(width), (int)Math.Ceiling(height), 96, 96, PixelFormats.Pbgra32);
        bitmap.Render(visual);
        return bitmap;
    }
}
