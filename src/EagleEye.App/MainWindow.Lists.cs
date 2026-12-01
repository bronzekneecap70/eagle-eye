using System.IO;
using System.Windows;
using System.Windows.Controls;
using EagleEye.App.Dialogs;
using EagleEye.App.Services;

namespace EagleEye.App;

/// <summary>The Quarantine and Scan History pages.</summary>
public partial class MainWindow
{
    private void RefreshQuarantine() => ShowQuarantine(Quarantine.Entries().OrderByDescending(e => e.Moved).Select(e => new QuarantineRow(e)).ToList());

    private void ShowQuarantine(IReadOnlyList<QuarantineRow> rows)
    {
        QuarantineList.ItemsSource = rows;
        QuarantineEmpty.Visibility = Vis(rows.Count == 0);
        QuarantineTabText.Text = rows.Count == 0 ? "Quarantine" : $"Quarantine ({rows.Count})";
    }

    private void Restore_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not Button { Tag: QuarantineRow row }) return;
        if (!MessageDialog.Confirm(this, "Restore this file?",
                $"\"{row.Name}\" goes back to the folder it came from, and it can run again. Restore it only if you trust it.",
                "Restore"))
            return;
        try
        {
            var path = Quarantine.Restore(row.Entry);
            Talon.Say("File restored. I'll keep an eye on it.");
            MessageDialog.Show(this, "File restored", $"\"{Path.GetFileName(path)}\" is back in its folder:\n{Path.GetDirectoryName(path)}");
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            Log.Warn("quarantine", $"Restore failed: {ex.GetType().Name}");
            MessageDialog.Show(this, "The file was not restored", "Windows did not allow the move back. Check that the folder still exists and try again.");
        }
    }

    private void DeleteForever_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not Button { Tag: QuarantineRow row }) return;
        if (!MessageDialog.Confirm(this, "Delete this file forever?",
                $"\"{row.Name}\" will be deleted. It does not go to the Recycle Bin, so it cannot come back.",
                "Delete Forever", "Keep It"))
            return;
        try
        {
            Quarantine.Delete(row.Entry);
            Talon.Say("Threat removed.");
            MessageDialog.Show(this, "File deleted", $"\"{row.Name}\" is deleted.");
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            Log.Warn("quarantine", $"Delete failed: {ex.GetType().Name}");
            MessageDialog.Show(this, "The file was not deleted", "Windows did not allow it. Try again in a moment.");
        }
    }

    private void RefreshHistory() => ShowHistory(ScanHistory.Entries().Select(e => new HistoryRow(e)).ToList());

    private void ShowHistory(IReadOnlyList<HistoryRow> rows)
    {
        HistoryList.ItemsSource = rows;
        HistoryEmpty.Visibility = Vis(rows.Count == 0);
        ClearHistoryButton.Visibility = Vis(rows.Count > 0);
    }

    private void ClearHistory_Click(object sender, RoutedEventArgs e)
    {
        if (!MessageDialog.Confirm(this, "Clear the history?", "The list of your last checks is removed from this PC. Files are not touched.", "Clear History"))
            return;
        ScanHistory.Clear();
        Talon.Say("Case files shredded.");
    }
}
