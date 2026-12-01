using System.IO;
using System.Windows;
using System.Windows.Controls;
using EagleEye.App.Dialogs;
using EagleEye.App.Scanning;
using EagleEye.App.Services;
using EagleEye.Core;
using EagleEye.Core.Online;
using EagleEye.Core.Scanning;
using Microsoft.Win32;

namespace EagleEye.App;

/// <summary>The Scan a File page.</summary>
public partial class MainWindow
{
    private CancellationTokenSource? _scanCancel;
    private string? _scannedPath;
    private ScanFacts? _facts;
    private FileVerdictResult? _verdict;

    private async void ChooseFile_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new OpenFileDialog { Title = "Choose a file to scan", CheckFileExists = true, DereferenceLinks = false };
        if (dialog.ShowDialog(this) == true) await ScanFileAsync(dialog.FileName);
    }

    private async Task ScanFileAsync(string path)
    {
        _scanCancel?.Cancel();
        using var cancel = new CancellationTokenSource();
        _scanCancel = cancel;
        ClearFolder();
        ShowScanState(busy: true);
        BusyName.Text = Path.GetFileName(path);
        BusyStep.Text = "Reading the file...";
        Talon.Say("Hold still. Checking it now.");

        var progress = new Progress<FileScanner.Step>(step => BusyStep.Text = step switch
        {
            FileScanner.Step.Reading => "Reading the file and taking its fingerprint...",
            FileScanner.Step.Antivirus => "Your antivirus is scanning it...",
            _ => "Done.",
        });
        try
        {
            var facts = await FileScanner.ScanAsync(path, progress, cancel.Token);
            _scannedPath = path;
            ShowScanResult(facts, remember: true);
        }
        catch (OperationCanceledException)
        {
            Log.Info("scan", "Cancelled");
            ShowScanState(busy: false);
            Talon.Say("Stand down. Scan cancelled.");
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            Log.Warn("scan", $"Could not read the file: {ex.GetType().Name}");
            ShowScanState(busy: false);
            MessageDialog.Show(this, "Eagle Eye can't read this file",
                "The file is open in another program, or Windows does not allow access to it. Close the other program and try again.");
        }
        finally
        {
            if (_scanCancel == cancel) _scanCancel = null;
        }
    }

    private void CancelScan_Click(object sender, RoutedEventArgs e) => _scanCancel?.Cancel();

    private void ShowScanState(bool busy)
    {
        var folder = !busy && _showFolder && _folderFiles is not null;
        DropZone.Visibility = Vis(!busy && !folder && _facts is null);
        ScanBusy.Visibility = Vis(busy);
        ScanResult.Visibility = Vis(!busy && !folder && _facts is not null);
        FolderResult.Visibility = Vis(folder);
    }

    private void ShowScanResult(ScanFacts facts, bool remember)
    {
        _facts = facts;
        _verdict = FileVerdict.Decide(facts);
        Log.Info("scan", $"Verdict {_verdict.Level}");

        ScanTag.Level = _verdict.Level;
        ScanName.Text = facts.FileName;
        ScanHeadline.Text = _verdict.Headline;
        ScanFindings.ItemsSource = _verdict.Findings
            .Select(f => new FindingRow(FindingRow.FileLabel(f.Check), f.Result, f.Help, f.Level, f.Check == Check.Fingerprint))
            .ToList();
        var risky = _verdict.Level is VerdictLevel.Threat or VerdictLevel.Suspect;
        QuarantineButton.Visibility = Vis(risky && _scannedPath is not null);
        QuarantineButton.Style = (Style)FindResource(_verdict.Level == VerdictLevel.Threat ? "PrimaryButton" : "GhostButton");
        OnlineButton.Visibility = Vis(facts.Online.State == OnlineState.NotAsked && facts.Sha256.Length > 0);
        BackToFolderButton.Visibility = Vis(_folderFiles is not null);
        ShowScanState(busy: false);
        Talon.Say(TalonLines.ForVerdict(_verdict.Level));

        if (remember)
            ScanHistory.Add(new HistoryEntry(DateTime.Now, facts.FileName, _verdict.Level, _verdict.Headline));
    }

    private void ToggleDetails_Click(object sender, RoutedEventArgs e)
    {
        var show = ScanFindings.Visibility != Visibility.Visible;
        ScanFindings.Visibility = Vis(show);
        DetailsText.Text = show ? "Hide Details" : "Show Details";
    }

    private void CopyFinding_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not Button { Tag: string text }) return;
        try
        {
            Clipboard.SetText(text);
            Talon.Say("Fingerprint copied.");
        }
        catch (System.Runtime.InteropServices.COMException)
        {
            Talon.Say("The clipboard is busy. Try again.");
        }
    }

    private void QuarantineFile_Click(object sender, RoutedEventArgs e)
    {
        if (_scannedPath is not { } path || _facts is null || _verdict is null) return;
        var name = Path.GetFileName(path);
        if (!MessageDialog.Confirm(this, "Move this file to quarantine?",
                $"\"{name}\" moves into Eagle Eye's locked folder and gets a new name, so it cannot run. " +
                "You can restore it from the Quarantine tab at any time.",
                "Move to Quarantine"))
            return;
        try
        {
            Quarantine.Add(path, _verdict.Level, _facts.Sha256);
            _scannedPath = null;
            QuarantineButton.Visibility = Visibility.Collapsed;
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

    private async void CheckOnline_Click(object sender, RoutedEventArgs e)
    {
        if (_facts is not { } facts) return;
        var sent = $"SHA-256: {facts.Sha256}" + (facts.Sha1.Length > 0 ? $"\nSHA-1: {facts.Sha1}" : "");
        if (!AskToSendFingerprint(sent)) return;
        OnlineButton.IsEnabled = false;
        Talon.Say("Checking the lists. Only the fingerprint goes out.");
        var online = await OnlineCheck.LookUpAsync(facts.Sha256, facts.Sha1);
        OnlineButton.IsEnabled = true;
        ShowScanResult(facts with { Online = online }, remember: false);
        ScanFindings.Visibility = Visibility.Visible;
        DetailsText.Text = "Hide Details";
    }

    /// <summary>Shows exactly what goes online and where, and asks. Goes online only with the user's yes.</summary>
    private bool AskToSendFingerprint(string sent)
    {
        var message = "Eagle Eye sends only the fingerprint below, a code made from the file. The file and its name stay on this PC.\n\n" +
                      $"It asks {OnlineCheck.SafeListHost} (a list of known safe software, run by CIRCL) and {OnlineCheck.MalwareListHost} " +
                      $"through {OnlineCheck.DnsHost} (a list of known harmful files, run by Team Cymru).";
        var yes = Network.Enabled ? "Send the Fingerprint" : "Go Online and Send";
        if (!MessageDialog.Confirm(this, "Check online?", message, yes, detail: sent)) return false;
        if (!Network.Enabled) Network.SetEnabled(true);
        if (Network.Connected) return true;
        MessageDialog.Show(this, "No internet connection", "Windows has no internet connection right now. Try again when you are connected.");
        return false;
    }
}
