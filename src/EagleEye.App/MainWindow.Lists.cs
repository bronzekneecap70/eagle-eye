using System.IO;
using System.Windows;
using System.Windows.Controls;
using EagleEye.App.Dialogs;
using EagleEye.App.Services;

namespace EagleEye.App;

/// <summary>The Quarantine and Scan History pages.</summary>
public partial class MainWindow
{
    private const string UndoButton = "Undo";

    private void RefreshQuarantine() => ShowQuarantine(Quarantine.Entries().OrderByDescending(e => e.Moved).Select(e => new QuarantineRow(e)).ToList());

    private void ShowQuarantine(IReadOnlyList<QuarantineRow> rows)
    {
        QuarantineList.ItemsSource = rows;
        QuarantineEmpty.Visibility = Vis(rows.Count == 0);
        QuarantineBulk.Visibility = Vis(rows.Count > 1);
        QuarantineTabText.Text = rows.Count == 0 ? "Quarantine" : $"Quarantine ({rows.Count})";
    }

    // ---------- Move in (one file or many), with Undo ----------

    /// <summary>Moves the files into quarantine after one confirmation, then offers Undo. Returns the files that moved.</summary>
    private List<(string Path, QuarantineEntry Entry)> QuarantineFiles(IReadOnlyList<(string Path, Core.Scanning.VerdictLevel Level, string Sha256)> files)
    {
        var moved = new List<(string, QuarantineEntry)>();
        if (files.Count == 0) return moved;
        var one = files.Count == 1;
        var names = string.Join("\n", files.Select(f => Path.GetFileName(f.Path)));
        if (!MessageDialog.Confirm(this, one ? "Move this file to quarantine?" : $"Move {files.Count} files to quarantine?",
                (one ? $"\"{Path.GetFileName(files[0].Path)}\" moves" : "These files move") +
                " into Eagle Eye's locked folder and get a new name, so they cannot run. You can restore them at any time.",
                "Move to Quarantine", detail: one ? null : names))
            return moved;

        var failed = 0;
        foreach (var file in files)
        {
            try
            {
                moved.Add((file.Path, Quarantine.Add(file.Path, file.Level, file.Sha256)));
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                Log.Warn("quarantine", $"Move failed: {ex.GetType().Name}");
                failed++;
            }
        }
        if (moved.Count == 0)
        {
            MessageDialog.Show(this, "Nothing was moved",
                "Windows did not allow the move. The file may be open in another program. Close it and try again.");
            return moved;
        }

        Talon.Say("Locked up. Not on my watch.");
        var text = (moved.Count == 1 ? $"\"{Path.GetFileName(moved[0].Item1)}\" is" : $"{moved.Count} files are") +
                   " locked away and cannot run. Find them in the Quarantine tab." +
                   (failed > 0 ? $"\n\n{failed} could not be moved. They may be open in another program." : "");
        if (MessageDialog.Show(this, "Moved to quarantine", text, null, "OK", UndoButton) == 1)
        {
            var back = RestoreEntries(moved.Select(m => m.Item2).ToList(), ask: false);
            moved.RemoveAll(m => back.Contains(m.Item2));
        }
        return moved;
    }

    // ---------- Restore (one or all), with Undo ----------

    private void Restore_Click(object sender, RoutedEventArgs e)
    {
        if (sender is Button { Tag: QuarantineRow row }) RestoreEntries(new[] { row.Entry }, ask: true);
    }

    private void RestoreAll_Click(object sender, RoutedEventArgs e) => RestoreEntries(Quarantine.Entries(), ask: true);

    /// <summary>Puts files back where they were. Returns the entries that went back.</summary>
    private List<QuarantineEntry> RestoreEntries(IReadOnlyList<QuarantineEntry> entries, bool ask)
    {
        var back = new List<QuarantineEntry>();
        if (entries.Count == 0) return back;
        var one = entries.Count == 1;
        if (ask && !MessageDialog.Confirm(this, one ? "Restore this file?" : $"Restore all {entries.Count} files?",
                (one ? $"\"{entries[0].Name}\" goes" : "The files go") +
                " back to the folder they came from, and they can run again. Restore only what you trust.",
                one ? "Restore" : "Restore All", detail: one ? null : string.Join("\n", entries.Select(x => x.Name))))
            return back;

        var paths = new List<(string Path, QuarantineEntry Entry)>();
        foreach (var entry in entries)
        {
            try
            {
                paths.Add((Quarantine.Restore(entry), entry));
                back.Add(entry);
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                Log.Warn("quarantine", $"Restore failed: {ex.GetType().Name}");
            }
        }
        if (paths.Count == 0)
        {
            MessageDialog.Show(this, "Nothing was restored", "Windows did not allow the move back. Check that the folder still exists and try again.");
            return back;
        }
        if (!ask) return back; // this was the Undo of a move: no second pop-up

        Talon.Say("Released. I'll keep an eye on it.");
        var text = paths.Count == 1
            ? $"\"{Path.GetFileName(paths[0].Path)}\" is back in its folder:\n{Path.GetDirectoryName(paths[0].Path)}"
            : $"{paths.Count} files are back in their folders.";
        if (paths.Count < entries.Count) text += $"\n\n{entries.Count - paths.Count} could not be restored.";
        if (MessageDialog.Show(this, "Restored", text, null, "OK", UndoButton) == 1)
        {
            foreach (var (path, entry) in paths)
            {
                try { Quarantine.Add(path, entry.Verdict, entry.Sha256); }
                catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { Log.Warn("quarantine", $"Undo failed: {ex.GetType().Name}"); }
            }
            Talon.Say("Back in the lockup.");
        }
        return back;
    }

    // ---------- Delete forever (one or all): cannot be undone, so a final warning ----------

    private void DeleteForever_Click(object sender, RoutedEventArgs e)
    {
        if (sender is Button { Tag: QuarantineRow row }) DeleteEntries(new[] { row.Entry });
    }

    private void DeleteAll_Click(object sender, RoutedEventArgs e) => DeleteEntries(Quarantine.Entries());

    private void DeleteEntries(IReadOnlyList<QuarantineEntry> entries)
    {
        if (entries.Count == 0) return;
        var one = entries.Count == 1;
        var what = one ? $"\"{entries[0].Name}\"" : $"these {entries.Count} files";
        if (!MessageDialog.Confirm(this, one ? "Delete this file forever?" : $"Delete all {entries.Count} files forever?",
                $"Eagle Eye deletes {what}. They do not go to the Recycle Bin.",
                one ? "Delete Forever" : "Delete All Forever", "Keep Them", detail: one ? null : string.Join("\n", entries.Select(x => x.Name))))
            return;
        if (!MessageDialog.Confirm(this, "This cannot be undone",
                $"After this, {what} cannot come back. There is no Undo and no Recycle Bin copy. Are you sure?",
                "Yes, Delete Forever", "Keep Them"))
            return;

        var deleted = 0;
        foreach (var entry in entries)
        {
            try
            {
                Quarantine.Delete(entry);
                deleted++;
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                Log.Warn("quarantine", $"Delete failed: {ex.GetType().Name}");
            }
        }
        Talon.Say(deleted > 0 ? "Threat removed. Permanently." : "That one would not budge.");
        MessageDialog.Show(this, deleted > 0 ? "Deleted" : "Nothing was deleted",
            deleted == 0 ? "Windows did not allow it. Try again in a moment."
            : (deleted == 1 && one ? $"\"{entries[0].Name}\" is deleted." : $"{deleted} files are deleted.") +
              (deleted < entries.Count ? $"\n\n{entries.Count - deleted} could not be deleted." : ""));
    }

    // ---------- History ----------

    private void RefreshHistory() => ShowHistory(ScanHistory.Entries().Select(e => new HistoryRow(e)).ToList());

    private void ShowHistory(IReadOnlyList<HistoryRow> rows)
    {
        HistoryList.ItemsSource = rows;
        HistoryEmpty.Visibility = Vis(rows.Count == 0);
        ClearHistoryButton.Visibility = Vis(rows.Count > 0);
    }

    private void ClearHistory_Click(object sender, RoutedEventArgs e)
    {
        if (!MessageDialog.Confirm(this, "Clear the history?", "The list of your last checks is removed. Your files are not touched.", "Clear History"))
            return;
        var before = ScanHistory.Entries();
        ScanHistory.Clear();
        Talon.Say("Case files shredded.");
        if (MessageDialog.Show(this, "History cleared", "The list is empty now.", null, "OK", UndoButton) == 1)
        {
            ScanHistory.Replace(before);
            Talon.Say("Case files restored.");
        }
    }
}
