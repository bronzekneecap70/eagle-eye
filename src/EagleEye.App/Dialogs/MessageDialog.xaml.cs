using System.Windows;
using System.Windows.Controls;
using EagleEye.App.Services;

namespace EagleEye.App.Dialogs;

/// <summary>
/// The program's message box: themed, grows to fit its text, buttons in a wrap panel. Not animated.
/// The first button is the main (yellow) one; Esc picks the last one.
/// </summary>
public partial class MessageDialog : Window
{
    private int _choice = -1;

    private MessageDialog(string title, string message, string? detail, IReadOnlyList<string> buttons)
    {
        InitializeComponent();
        WindowLook.Attach(this);
        TitleText.Text = title;
        MessageText.Text = message;
        if (detail is not null)
        {
            DetailBox.Text = detail;
            DetailBox.Visibility = Visibility.Visible;
        }
        // Esc means "no": the last button, but never Undo (Esc on an OK / Undo pop-up must not undo).
        var cancelIndex = buttons[^1] == "Undo" ? 0 : buttons.Count - 1;
        for (var i = 0; i < buttons.Count; i++)
        {
            var index = i;
            var button = new Button
            {
                Content = new TextBlock { Text = buttons[i] },
                Style = (Style)FindResource(i == 0 ? "PrimaryButton" : "GhostButton"),
                IsDefault = i == 0,
                IsCancel = i == cancelIndex,
                MinWidth = 90,
            };
            button.Click += (_, _) => { _choice = index; Close(); };
            Buttons.Children.Add(button);
        }
    }

    /// <summary>Shows the dialog and returns the index of the clicked button, or -1 when it was closed.</summary>
    public static int Show(Window? owner, string title, string message, string? detail = null, params string[] buttons)
    {
        var dialog = new MessageDialog(title, message, detail, buttons.Length > 0 ? buttons : new[] { "OK" });
        if (owner is { IsVisible: true }) dialog.Owner = owner;
        else dialog.WindowStartupLocation = WindowStartupLocation.CenterScreen;
        dialog.ShowDialog();
        return dialog._choice;
    }

    /// <summary>A dialog that is not shown modally, for the layout screenshots only.</summary>
    public static Window Preview(string title, string message) => new MessageDialog(title, message, null, new[] { "OK" });

    public static bool Confirm(Window? owner, string title, string message, string yes, string no = "Cancel", string? detail = null) =>
        Show(owner, title, message, detail, yes, no) == 0;
}
