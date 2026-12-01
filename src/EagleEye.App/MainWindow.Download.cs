using System.IO;
using System.Security.Cryptography;
using System.Windows;
using System.Windows.Input;
using EagleEye.App.Scanning;
using EagleEye.App.Services;
using EagleEye.Core;
using EagleEye.Core.Links;
using EagleEye.Core.Online;
using EagleEye.Core.Scanning;
using Microsoft.Win32;

namespace EagleEye.App;

/// <summary>The Check a Download page: link check (offline) and compare a file with the website's code.</summary>
public partial class MainWindow
{
    private void LinkBox_KeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Enter) CheckLink();
    }

    private void CheckLink_Click(object sender, RoutedEventArgs e) => CheckLink();

    private void CheckLink(bool remember = true)
    {
        var verdict = LinkCheck.Check(LinkBox.Text);
        if (verdict.Host is null && verdict.Findings.Count == 0)
        {
            LinkResult.Visibility = Visibility.Collapsed;
            Talon.Say(TalonLines.ForLink(VerdictLevel.NotChecked));
            return;
        }
        Log.Info("link", $"Verdict {verdict.Level}");
        LinkTag.Level = verdict.Level;
        LinkHost.Text = verdict.Host ?? "Not a web link";
        LinkHeadline.Text = verdict.Headline;
        LinkFindings.ItemsSource = verdict.Findings.Select(f => new FindingRow(FindingRow.LinkLabel(f.Check), f.Result, f.Help, f.Level)).ToList();
        LinkDetailsButton.Visibility = Vis(verdict.Findings.Count > 0);
        LinkFindings.Visibility = Visibility.Collapsed;
        LinkDetailsText.Text = "Show Details";
        LinkResult.Visibility = Visibility.Visible;
        Talon.Say(TalonLines.ForLink(verdict.Level));
        if (remember)
            ScanHistory.Add(new HistoryEntry(DateTime.Now, verdict.Host ?? "link", verdict.Level, verdict.Headline, IsLink: true));
    }

    private void ToggleLinkDetails_Click(object sender, RoutedEventArgs e)
    {
        var show = LinkFindings.Visibility != Visibility.Visible;
        LinkFindings.Visibility = Vis(show);
        LinkDetailsText.Text = show ? "Hide Details" : "Show Details";
    }

    private string PastedHash => HashLookup.Normalize(HashBox.Text);

    private void HashBox_TextChanged(object sender, System.Windows.Controls.TextChangedEventArgs e)
    {
        var valid = PastedHash.Length > 0;
        CompareButton.IsEnabled = valid;
        HashOnlineButton.IsEnabled = valid;
        CompareButton.ToolTip = valid ? null : "Paste a SHA-256, SHA-1 or MD5 code first.";
        CompareResult.Visibility = Visibility.Collapsed;
    }

    private async void CompareFile_Click(object sender, RoutedEventArgs e)
    {
        var expected = PastedHash;
        if (expected.Length == 0) return;
        var dialog = new OpenFileDialog { Title = "Choose the downloaded file", CheckFileExists = true };
        if (dialog.ShowDialog(this) != true) return;

        var kind = HashLookup.KindOf(expected);
        CompareButton.IsEnabled = false;
        Talon.Say("Comparing fingerprints.");
        try
        {
            var actual = await Task.Run(() => HashFile(dialog.FileName, kind));
            var match = string.Equals(actual, expected, StringComparison.Ordinal);
            Log.Info("compare", match ? "Match" : "No match");
            ShowCompare(match ? VerdictLevel.Cleared : VerdictLevel.Threat,
                match ? $"Same code. \"{Path.GetFileName(dialog.FileName)}\" is the real file, unchanged."
                      : $"Different code. \"{Path.GetFileName(dialog.FileName)}\" is not the file the website lists. Do not open it.");
            Talon.Say(match ? "Fingerprints match. You may proceed." : "Fingerprints don't match. Not on my watch.");
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            ShowCompare(VerdictLevel.NotChecked, "Eagle Eye could not read the file. Close other programs that use it and try again.");
        }
        finally
        {
            CompareButton.IsEnabled = true;
        }
    }

    private async void HashOnline_Click(object sender, RoutedEventArgs e)
    {
        var hash = PastedHash;
        if (hash.Length == 0 || !AskToSendFingerprint($"{HashLookup.KindOf(hash).ToString().ToUpperInvariant()}: {hash}")) return;
        HashOnlineButton.IsEnabled = false;
        var online = await OnlineCheck.LookUpAsync(hash, null);
        HashOnlineButton.IsEnabled = true;
        var (level, text) = online.State switch
        {
            OnlineState.KnownBad => (VerdictLevel.Threat, online.DetectionPercent is { } p
                ? $"On a list of harmful files: {p}% of antivirus programs flag it."
                : "On a list of harmful files."),
            OnlineState.KnownSafe => (VerdictLevel.Cleared, online.Product is { } product
                ? $"On the list of known safe software ({product})."
                : "On the list of known safe software."),
            OnlineState.NotListed => (VerdictLevel.NotChecked, "Not on the online lists. That is normal for new or rare files."),
            _ => (VerdictLevel.NotChecked, "The online lists did not answer. Try again later."),
        };
        ShowCompare(level, text);
        Talon.Say(level switch
        {
            VerdictLevel.Threat => "That code is on the wanted list. Do not download it.",
            VerdictLevel.Cleared => "Known file. You may proceed.",
            _ => "No record of that code.",
        });
    }

    private void ShowCompare(VerdictLevel level, string text)
    {
        CompareTag.Level = level;
        CompareText.Text = text;
        CompareResult.Visibility = Visibility.Visible;
    }

    private static string HashFile(string path, HashKind kind)
    {
        using var stream = new FileStream(path, FileMode.Open, System.IO.FileAccess.Read, FileShare.ReadWrite | FileShare.Delete, 1 << 16, FileOptions.SequentialScan);
        using HashAlgorithm algorithm = kind switch
        {
            HashKind.Md5 => MD5.Create(),
            HashKind.Sha1 => SHA1.Create(),
            _ => SHA256.Create(),
        };
        return Convert.ToHexString(algorithm.ComputeHash(stream)).ToLowerInvariant();
    }
}
