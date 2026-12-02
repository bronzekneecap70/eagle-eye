using System.IO;
using System.Windows;
using System.Windows.Controls;
using EagleEye.App.Dialogs;
using EagleEye.App.Scanning;
using EagleEye.App.Services;
using EagleEye.Core;
using EagleEye.Core.Scanning;
using Microsoft.Win32;

namespace EagleEye.App;

/// <summary>Scan a whole folder (for example Downloads): every file gets the same checks as one file.</summary>
public partial class MainWindow
{
    /// <summary>One scanned file of the folder. Path is null after the file was moved to quarantine.</summary>
    private sealed record FolderFile(string? Path, string Shown, ScanFacts Facts, FileVerdictResult Verdict);

    private string? _folderPath;
    private List<FolderFile>? _folderFiles;
    private int _folderUnreadable;
    private bool _folderAtLimit;
    private bool _showFolder;
    private bool _folderShowAll;

    private async void ChooseFolder_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new OpenFolderDialog { Title = "Choose a folder to scan" };
        var downloads = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "Downloads");
        if (Directory.Exists(downloads)) dialog.InitialDirectory = downloads;
        if (dialog.ShowDialog(this) == true) await ScanFolderAsync(dialog.FolderName);
    }

    private static List<string> FilesIn(string folder, out bool atLimit)
    {
        var options = new EnumerationOptions
        {
            RecurseSubdirectories = true,
            IgnoreInaccessible = true,
            AttributesToSkip = FileAttributes.ReparsePoint | FileAttributes.System,
        };
        var files = Directory.EnumerateFiles(folder, "*", options).Take(FolderVerdict.MaxFiles + 1).ToList();
        atLimit = files.Count > FolderVerdict.MaxFiles;
        return atLimit ? files.Take(FolderVerdict.MaxFiles).ToList() : files;
    }

    private async Task ScanFolderAsync(string folder)
    {
        _scanCancel?.Cancel();
        using var cancel = new CancellationTokenSource();
        _scanCancel = cancel;
        var name = Path.GetFileName(folder.TrimEnd(Path.DirectorySeparatorChar));
        if (name.Length == 0) name = folder;

        ShowScanState(busy: true);
        BusyName.Text = name;
        BusyStep.Text = "Finding the files...";
        BusyBar.IsIndeterminate = true;
        Talon.Say("Airborne. Sweeping the folder from above.");
        Talon.Flying = true;
        Log.Info("folder", "Start");

        try
        {
            var (paths, atLimit) = await Task.Run(() => (FilesIn(folder, out var limit), limit), cancel.Token);
            BusyStep.Text = "Your antivirus is scanning the folder, and I check each file...";

            // One antivirus scan for the whole folder runs while Eagle Eye checks the files (4 at a time).
            var antivirusTask = Antivirus.ScanFolderAsync(folder, cancel.Token);
            var pending = AntivirusFacts.NotRun("pending");
            var facts = new ScanFacts?[paths.Count];
            var unreadable = 0;
            var done = 0;
            BusyBar.IsIndeterminate = false;
            BusyBar.Maximum = Math.Max(1, paths.Count);
            var quiet = new Progress<FileScanner.Step>();
            using (var gate = new SemaphoreSlim(4))
            {
                var work = paths.Select(async (path, index) =>
                {
                    await gate.WaitAsync(cancel.Token);
                    try
                    {
                        facts[index] = await FileScanner.ScanAsync(path, quiet, cancel.Token, pending);
                    }
                    catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
                    {
                        Interlocked.Increment(ref unreadable);
                    }
                    finally
                    {
                        gate.Release();
                        var n = Interlocked.Increment(ref done);
                        _ = Dispatcher.BeginInvoke(() =>
                        {
                            BusyBar.Value = n;
                            BusyStep.Text = $"Checked {n} of {paths.Count} files. Your antivirus is scanning the folder...";
                        });
                    }
                }).ToList();
                await Task.WhenAll(work);
            }
            BusyBar.IsIndeterminate = true;
            BusyStep.Text = "Waiting for your antivirus to finish the folder...";
            var scan = await antivirusTask;

            var results = new List<FolderFile>();
            for (var i = 0; i < paths.Count; i++)
            {
                if (facts[i] is not { } f) continue;
                if (f.Antivirus == pending)
                {
                    var av = !scan.Ran ? AntivirusFacts.NotRun(scan.Reason ?? "The antivirus scan did not run.")
                        : scan.Threats.TryGetValue(paths[i], out var threat) ? new AntivirusFacts(AntivirusState.Detected, scan.Engine, threat)
                        : new AntivirusFacts(AntivirusState.Clean, scan.Engine);
                    f = f with { Antivirus = av };
                }
                results.Add(new FolderFile(paths[i], Path.GetRelativePath(folder, paths[i]), f, FileVerdict.Decide(f)));
            }
            // Defender scans the whole folder: a threat in a file Eagle Eye skipped (over the limit, system or
            // unreadable) must still show.
            var listed = new HashSet<string>(results.Select(r => r.Path!), StringComparer.OrdinalIgnoreCase);
            foreach (var (threatPath, threat) in scan.Threats)
            {
                if (listed.Contains(threatPath)) continue;
                long size = 0;
                try { size = new FileInfo(threatPath).Length; } catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ArgumentException or NotSupportedException) { }
                var f = new ScanFacts
                {
                    FileName = Path.GetFileName(threatPath), Size = size, Content = ContentType.Unknown, Sha256 = "",
                    Antivirus = new AntivirusFacts(AntivirusState.Detected, scan.Engine, threat),
                };
                results.Insert(0, new FolderFile(threatPath, Path.GetRelativePath(folder, threatPath), f, FileVerdict.Decide(f)));
            }

            _facts = null;
            _verdict = null;
            _scannedPath = null;
            _folderPath = folder;
            _folderFiles = results;
            _folderUnreadable = unreadable;
            _folderAtLimit = atLimit;
            _folderShowAll = false;
            _showFolder = true;
            var levels = results.Select(r => r.Verdict.Level).ToList();
            var level = FolderVerdict.Level(levels);
            var headline = FolderVerdict.Headline(levels, unreadable, atLimit);
            Log.Info("folder", $"Verdict {level}, {results.Count} files, {unreadable} unreadable");
            ScanHistory.Add(new HistoryEntry(DateTime.Now, name, level, headline, IsFolder: true));
            ShowFolderResult();
            Talon.Say(TalonLines.ForVerdict(level));
        }
        catch (OperationCanceledException)
        {
            Log.Info("folder", "Cancelled");
            if (_scanCancel != cancel) return; // A newer scan took over; leave its screen alone.
            ShowScanState(busy: false);
            Talon.Say("Stand down. Scan cancelled.");
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            Log.Warn("folder", $"Could not read the folder: {ex.GetType().Name}");
            if (_scanCancel != cancel) return;
            ShowScanState(busy: false);
            MessageDialog.Show(this, "Eagle Eye can't read this folder", "Windows does not allow access to this folder.");
        }
        catch (Exception ex)
        {
            Log.Error("folder", ex);
            if (_scanCancel != cancel) return;
            ShowScanState(busy: false);
            MessageDialog.Show(this, "The scan stopped", "Something went wrong during the folder scan. Try again.");
        }
        finally
        {
            Talon.Flying = false;
            BusyBar.IsIndeterminate = true;
            if (_scanCancel == cancel) _scanCancel = null;
        }
    }

    private void ShowFolderResult()
    {
        if (_folderFiles is not { } files || _folderPath is null) return;
        var levels = files.Select(f => f.Verdict.Level).ToList();
        var level = FolderVerdict.Level(levels);
        FolderTag.Level = level;
        FolderName.Text = Path.GetFileName(_folderPath.TrimEnd(Path.DirectorySeparatorChar)) is { Length: > 0 } n ? n : _folderPath;
        FolderHeadline.Text = FolderVerdict.Headline(levels, _folderUnreadable, _folderAtLimit);

        var problems = files.Where(f => f.Verdict.Level is VerdictLevel.Threat or VerdictLevel.Suspect).ToList();
        var shown = _folderShowAll ? files : problems;
        FolderList.ItemsSource = shown
            .OrderBy(f => f.Verdict.Level switch { VerdictLevel.Threat => 0, VerdictLevel.Suspect => 1, VerdictLevel.NotChecked => 2, _ => 3 })
            .ThenBy(f => f.Shown, StringComparer.OrdinalIgnoreCase)
            .Select(f => new FolderRow(f.Shown, f.Verdict.Level, f.Verdict.Headline, f.Path is not null, f))
            .ToList();
        var canMove = problems.Count(f => f.Path is not null);
        FolderQuarantineAllButton.Visibility = Vis(canMove > 1);
        FolderQuarantineAllText.Text = $"Quarantine All {canMove}";
        FolderAllText.Text = _folderShowAll ? "Show Problems Only" : $"Show All {files.Count} Files";
        FolderAllButton.Visibility = Vis(files.Count > problems.Count);
        FolderNoProblems.Visibility = Vis(!_folderShowAll && problems.Count == 0 && files.Count > 0);
        _showFolder = true;
        ShowScanState(busy: false);
    }

    private void FolderAll_Click(object sender, RoutedEventArgs e)
    {
        _folderShowAll = !_folderShowAll;
        ShowFolderResult();
    }

    private void FolderDetails_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not Button { Tag: FolderRow { File: FolderFile file } }) return;
        _scannedPath = file.Path;
        _showFolder = false;
        ShowScanResult(file.Facts, remember: false);
        ScanFindings.Visibility = Visibility.Visible;
        DetailsText.Text = "Hide Details";
    }

    private void BackToFolder_Click(object sender, RoutedEventArgs e)
    {
        _facts = null;
        _verdict = null;
        _scannedPath = null;
        ShowFolderResult();
        ShowPage(Page.Scan, speak: false);
    }

    private void FolderQuarantine_Click(object sender, RoutedEventArgs e)
    {
        if (sender is Button { Tag: FolderRow { File: FolderFile file } }) QuarantineFolderFiles(new[] { file });
    }

    private void FolderQuarantineAll_Click(object sender, RoutedEventArgs e)
    {
        if (_folderFiles is null) return;
        QuarantineFolderFiles(_folderFiles.Where(f => f.Path is not null && f.Verdict.Level is VerdictLevel.Threat or VerdictLevel.Suspect).ToList());
    }

    private void QuarantineFolderFiles(IReadOnlyList<FolderFile> files)
    {
        if (_folderFiles is null) return;
        var moved = QuarantineFiles(files.Where(f => f.Path is not null).Select(f => (f.Path!, f.Verdict.Level, f.Facts.Sha256)).ToList());
        foreach (var (path, _) in moved)
        {
            var index = _folderFiles.FindIndex(f => f.Path == path);
            if (index >= 0) _folderFiles[index] = _folderFiles[index] with { Path = null, Shown = _folderFiles[index].Shown + "  (in quarantine)" };
        }
        ShowFolderResult();
    }

    /// <summary>Forget the folder result (a new single-file scan replaces it).</summary>
    private void ClearFolder()
    {
        _folderPath = null;
        _folderFiles = null;
        _showFolder = false;
    }
}
