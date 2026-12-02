using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Effects;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;
using System.Windows.Threading;
using EagleEye.App.Controls;
using EagleEye.App.Services;
using EagleEye.Core.Scanning;

namespace EagleEye.App.Dialogs;

/// <summary>One button on a watch pop-up.</summary>
public sealed record PopupButton(string Text, Action Click, bool Primary = false);

/// <summary>
/// The small pop-up in the bottom-right corner of the screen for the three watches. It does not take the focus.
/// Clear results close by themselves after a few seconds. A SUSPECT or THREAT result stays, with a blinking alert
/// light, until you close it. Always a word as well as a color.
/// </summary>
public sealed class WatchPopup : Window
{
    private static readonly List<WatchPopup> Open = new();
    private const double Gap = 12;
    private readonly DispatcherTimer? _autoClose;
    private readonly Ellipse? _light;

    /// <param name="source">The watch, for example "DOWNLOADS WATCH".</param>
    /// <param name="level">The verdict, or null for a question (USB Drive Check).</param>
    public WatchPopup(string source, VerdictLevel? level, bool isLink, string title, string line, IReadOnlyList<PopupButton> buttons)
    {
        var alert = level is VerdictLevel.Suspect or VerdictLevel.Threat;

        // Left: the alert light, or Agent Talon's icon for a question.
        FrameworkElement badge;
        if (level is { } l)
        {
            var key = l switch
            {
                VerdictLevel.Cleared => "OkBrush",
                VerdictLevel.Suspect => "WarnBrush",
                VerdictLevel.Threat => "DangerBrush",
                _ => "MutedBrush",
            };
            _light = new Ellipse { Width = 22, Height = 22, VerticalAlignment = VerticalAlignment.Top, Margin = new Thickness(0, 4, 0, 0) };
            _light.SetResourceReference(Shape.FillProperty, key);
            _light.Effect = new DropShadowEffect { ShadowDepth = 0, BlurRadius = alert ? 18 : 8, Color = ((SolidColorBrush)FindResource(key)).Color, Opacity = 0.9 };
            _light.ToolTip = alert ? "Alert light: it blinks while there is a warning sign." : "All clear light.";
            badge = _light;
        }
        else
        {
            badge = new Image
            {
                Source = new BitmapImage(new Uri("pack://application:,,,/Assets/app.ico")),
                Width = 32, Height = 32, VerticalAlignment = VerticalAlignment.Top,
            };
            RenderOptions.SetBitmapScalingMode(badge, BitmapScalingMode.NearestNeighbor);
        }

        var sourceText = new TextBlock { Text = source, FontSize = 11, Margin = new Thickness(0, 0, 24, 4) };
        sourceText.SetResourceReference(TextBlock.ForegroundProperty, "MutedBrush");
        sourceText.SetResourceReference(TextBlock.FontFamilyProperty, "TitleFont");

        var titleText = new TextBlock
        {
            Text = title, FontSize = 15, TextWrapping = TextWrapping.Wrap, MaxHeight = 44, TextTrimming = TextTrimming.CharacterEllipsis,
        };
        titleText.SetResourceReference(TextBlock.ForegroundProperty, "TextBrush");
        titleText.SetResourceReference(TextBlock.FontFamilyProperty, "UiBoldFont");

        var lineText = new TextBlock { Text = line, FontSize = 13, TextWrapping = TextWrapping.Wrap, VerticalAlignment = VerticalAlignment.Center };
        lineText.SetResourceReference(TextBlock.ForegroundProperty, "TextBrush");
        var verdictRow = new DockPanel { Margin = new Thickness(0, 8, 0, 0), LastChildFill = true };
        if (level is { } v)
        {
            var tag = new VerdictTag { Level = v, IsLink = isLink, Margin = new Thickness(0, 0, 10, 0), VerticalAlignment = VerticalAlignment.Top };
            DockPanel.SetDock(tag, Dock.Left);
            verdictRow.Children.Add(tag);
        }
        verdictRow.Children.Add(lineText);

        var buttonRow = new WrapPanel { Margin = new Thickness(0, 12, 0, 0) };
        foreach (var b in buttons)
        {
            var button = new Button
            {
                Content = new TextBlock { Text = b.Text },
                Style = (Style)FindResource(b.Primary ? "PrimaryButton" : "GhostButton"),
                Padding = new Thickness(12, 5, 12, 6), Margin = new Thickness(0, 0, 8, 4), FontSize = 13,
            };
            button.Click += (_, _) => { Close(); b.Click(); };
            buttonRow.Children.Add(button);
        }

        var text = new StackPanel();
        text.Children.Add(sourceText);
        text.Children.Add(titleText);
        text.Children.Add(verdictRow);
        if (buttons.Count > 0) text.Children.Add(buttonRow);

        var body = new Grid { Margin = new Thickness(16, 14, 14, 12) };
        body.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(48) });
        body.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        body.Children.Add(badge);
        Grid.SetColumn(text, 1);
        body.Children.Add(text);

        var close = new Button
        {
            Content = new TextBlock { Text = "✕", FontSize = 12 },
            Style = (Style)FindResource("GhostButton"), Padding = new Thickness(7, 2, 7, 3), BorderThickness = new Thickness(0),
            HorizontalAlignment = HorizontalAlignment.Right, VerticalAlignment = VerticalAlignment.Top, Margin = new Thickness(0, 8, 8, 0),
            ToolTip = "Close",
        };
        close.Click += (_, _) => Close();

        // Family look: the color stripe on top.
        var stripe = new Border { Height = 4, VerticalAlignment = VerticalAlignment.Top };
        stripe.SetResourceReference(Border.BackgroundProperty, alert ? (level == VerdictLevel.Threat ? "DangerBrush" : "WarnBrush") : "AccentBrush");

        var frame = new Grid();
        frame.Children.Add(body);
        frame.Children.Add(stripe);
        frame.Children.Add(close);
        body.Margin = new Thickness(16, 16, 14, 12);

        var border = new Border { BorderThickness = new Thickness(1), Child = frame };
        border.SetResourceReference(Border.BackgroundProperty, "CardBrush");
        border.SetResourceReference(Border.BorderBrushProperty, alert ? (level == VerdictLevel.Threat ? "DangerBrush" : "WarnBrush") : "LineBrush");
        Content = border;
        PopupContent = border;

        Title = "Eagle Eye";
        WindowStyle = WindowStyle.None;
        ResizeMode = ResizeMode.NoResize;
        ShowInTaskbar = false;
        ShowActivated = false;
        Topmost = true;
        Width = 400;
        SizeToContent = SizeToContent.Height;
        SetResourceReference(BackgroundProperty, "CardBrush");
        SetResourceReference(FontFamilyProperty, "UiFont");

        if (alert && _light is not null)
        {
            var blink = new DoubleAnimation(1, 0.15, TimeSpan.FromMilliseconds(450)) { AutoReverse = true, RepeatBehavior = RepeatBehavior.Forever };
            _light.BeginAnimation(OpacityProperty, blink);
        }
        else if (level is not null)
        {
            // A clear result closes by itself; the mouse on the pop-up holds it open.
            _autoClose = new DispatcherTimer { Interval = TimeSpan.FromSeconds(isLink ? 6 : 8) };
            _autoClose.Tick += (_, _) => { if (!IsMouseOver) Close(); };
        }

        Loaded += (_, _) => { Place(); _autoClose?.Start(); };
        SizeChanged += (_, _) => Restack();
        Closed += (_, _) =>
        {
            _autoClose?.Stop();
            Open.Remove(this);
            Restack();
        };
    }

    /// <summary>The visible part, for the layout screenshots.</summary>
    public FrameworkElement PopupContent { get; }

    /// <summary>Shows the pop-up on top of the others in the corner (at most 4 at a time; the oldest goes).</summary>
    public void ShowInCorner()
    {
        while (Open.Count >= 4) Open[0].Close();
        Open.Add(this);
        Show();
    }

    private void Place() => Restack();

    /// <summary>Stacks the open pop-ups up from the bottom-right corner of the main screen, newest at the bottom.</summary>
    private static void Restack()
    {
        var area = SystemParameters.WorkArea;
        var bottom = area.Bottom - Gap;
        for (var i = Open.Count - 1; i >= 0; i--)
        {
            var popup = Open[i];
            if (!popup.IsLoaded) continue;
            popup.Left = area.Right - popup.ActualWidth - Gap;
            popup.Top = bottom - popup.ActualHeight;
            bottom = popup.Top - Gap;
        }
    }
}
