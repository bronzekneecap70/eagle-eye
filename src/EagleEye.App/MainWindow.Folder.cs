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
        Talon.Say("Sweeping the whole folder. Stand by.");
        Log.Info("folder", "Start");

        try
        {
            var (paths, atLimit) = await Task.Run(() => (FilesIn(folder, out var limit), limit), cancel.Token);
            var results = new List<FolderFile>();
            var unreadable = 0;
            BusyBar.IsIndeterminate = false;
            BusyBar.Maximum = Math.Max(1, paths.Count);
            var quiet = new Progress<FileScanner.Step>();
            for (var i = 0; i < paths.Count; i++)
            {
                var path = paths[i];
                BusyStep.Text = $"File {i + 1} of {paths.Count}: {Path.GetFileName(path)}";
                BusyBar.Value = i;
                try
                {
                    var facts = await FileScanner.ScanAsync(path, quiet, cancel.Token);
                    results.Add(new FolderFile(path, Path.GetRelativePath(folder, path), facts, FileVerdict.Decide(facts)));
                }
                catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
                {
                    unreadable++;
                }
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
            ShowScanState(busy: false);
            Talon.Say("Stand down. Scan cancelled.");
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            Log.Warn("folder", $"Could not read the folder: {ex.GetType().Name}");
            ShowScanState(busy: false);
            MessageDialog.Show(this, "Eagle Eye can't read this folder", "Windows does not allow access to this folder.");
        }
        finally
        {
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
            .Select(f => new FolderRow(f.Shown, f.Verdict.Level, f.Verdict.Headline, f.Path is not null && f.Verdict.Level is VerdictLevel.Threat or VerdictLevel.Suspect, f))
            .ToList();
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
        if (sender is not Button { Tag: FolderRow { File: FolderFile { Path: { } path } file } } || _folderFiles is null) return;
        var name = Path.GetFileName(path);
        if (!MessageDialog.Confirm(this, "Move this file to quarantine?",
                $"\"{name}\" moves into Eagle Eye's locked folder and gets a new name, so it cannot run. " +
                "You can restore it from the Quarantine tab at any time.",
                "Move to Quarantine"))
            return;
        try
        {
            Quarantine.Add(path, file.Verdict.Level, file.Facts.Sha256);
            var index = _folderFiles.IndexOf(file);
            if (index >= 0) _folderFiles[index] = file with { Path = null, Shown = file.Shown + "  (in quarantine)" };
            ShowFolderResult();
            Talon.Say("File quarantined. Not on my watch.");
            MessageDialog.Show(this, "File quarantined", $"\"{name}\" is locked away and cannot run. Find it in the Quarantine tab.");
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            Log.Warn("quarantine", $"Move failed: {ex.GetType().Name}");
            MessageDialog.Show(this, "The file was not moved",
                "Windows did not allow the move. The file may be open in another program. Close it and try again.");
        }
    }

    /// <summary>Forget the folder result (a new single-file scan replaces it).</summary>
    private void ClearFolder()
    {
        _folderPath = null;
        _folderFiles = null;
        _showFolder = false;
    }
}
