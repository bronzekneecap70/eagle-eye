using System.Windows;
using System.Windows.Controls;
using EagleEye.App.Services;
using EagleEye.Core.Support;

namespace EagleEye.App.Dialogs;

/// <summary>Report a bug / Request a feature. The user sees the exact text first and must click Send.</summary>
public partial class ReportDialog : Window
{
    private readonly bool _bug;

    private ReportDialog(bool bug)
    {
        InitializeComponent();
        WindowLook.Attach(this);
        _bug = bug;
        TitleText.Text = bug ? "Report a Bug" : "Request a Feature";
        LeadText.Text = bug ? "What went wrong? What did you click just before?" : "What should Eagle Eye do for you?";
        AttachLog.Visibility = bug ? Visibility.Visible : Visibility.Collapsed;
        RefreshPreview();
        Loaded += (_, _) => InputText.Focus();
    }

    public static void Open(Window owner, bool bug) => new ReportDialog(bug) { Owner = owner }.ShowDialog();

    private string Text => ReportText.Build(InputText.Text, AppData.Version, AppData.WindowsVersion, App.LastErrorCode,
        AttachLog.IsChecked == true ? Log.RecentLines(ReportText.MaxLogLines) : null);

    private void RefreshPreview()
    {
        PreviewBox.Text = Text;
        SendButton.IsEnabled = InputText.Text.Trim().Length >= 10;
        SendButton.ToolTip = SendButton.IsEnabled ? null : "Write at least one short sentence first.";
    }

    private void Message_TextChanged(object sender, TextChangedEventArgs e) => RefreshPreview();

    private void AttachLog_Changed(object sender, RoutedEventArgs e) => RefreshPreview();

    private async void Send_Click(object sender, RoutedEventArgs e)
    {
        if (!Network.CanUse)
        {
            var go = MessageDialog.Confirm(this, "Eagle Eye is offline",
                "Sending needs the internet. Go online now? You can switch back to Offline at the top left at any time.",
                "Go Online and Send");
            if (!go) return;
            Network.SetEnabled(true);
        }
        SendButton.IsEnabled = false;
        StatusText.Visibility = Visibility.Visible;
        StatusText.Text = "Sending...";
        var error = await Relay.SendAsync(_bug, ReportText.Title(InputText.Text), Text);
        if (error is null)
        {
            Log.Info("report", _bug ? "Bug report sent" : "Feature request sent");
            MessageDialog.Show(this, "Sent", "Thank you. Your message arrived.");
            Close();
            return;
        }
        StatusText.Text = $"Not sent: {error} Use Copy Text and send it another way, or try again later.";
        SendButton.IsEnabled = true;
    }

    private void Copy_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            Clipboard.SetText(Text);
            StatusText.Visibility = Visibility.Visible;
            StatusText.Text = "Copied.";
        }
        catch (System.Runtime.InteropServices.COMException)
        {
            StatusText.Visibility = Visibility.Visible;
            StatusText.Text = "Another program is using the clipboard. Try again.";
        }
    }

    private void Cancel_Click(object sender, RoutedEventArgs e) => Close();
}
