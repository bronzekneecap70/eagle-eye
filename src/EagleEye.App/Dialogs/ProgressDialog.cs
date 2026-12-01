using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace EagleEye.App.Dialogs;

/// <summary>A small borderless window with one line and a progress bar (for the update download).</summary>
public sealed class ProgressDialog : Window
{
    private readonly ProgressBar _bar;

    public ProgressDialog(Window owner, string title)
    {
        _bar = new ProgressBar
        {
            Height = 6, Minimum = 0, Maximum = 1, Margin = new Thickness(0, 14, 0, 0), BorderThickness = new Thickness(0),
        };
        _bar.SetResourceReference(ForegroundProperty, "AccentBrush");
        _bar.SetResourceReference(BackgroundProperty, "InputBrush");

        var text = new TextBlock { Text = title, FontSize = 14, TextWrapping = TextWrapping.Wrap };
        text.SetResourceReference(TextBlock.ForegroundProperty, "TextBrush");
        text.SetResourceReference(TextBlock.FontFamilyProperty, "UiBoldFont");

        var panel = new StackPanel { Margin = new Thickness(24, 20, 24, 22) };
        panel.Children.Add(text);
        panel.Children.Add(_bar);

        Owner = owner.IsVisible ? owner : null;
        WindowStartupLocation = Owner is null ? WindowStartupLocation.CenterScreen : WindowStartupLocation.CenterOwner;
        WindowStyle = WindowStyle.None;
        ResizeMode = ResizeMode.NoResize;
        ShowInTaskbar = false;
        Width = 420;
        SizeToContent = SizeToContent.Height;
        BorderThickness = new Thickness(1);
        SetResourceReference(BackgroundProperty, "CardBrush");
        SetResourceReference(BorderBrushProperty, "AccentBrush");
        Content = panel;
    }

    /// <summary>0 to 1.</summary>
    public double Value
    {
        get => _bar.Value;
        set => _bar.Value = value;
    }
}
