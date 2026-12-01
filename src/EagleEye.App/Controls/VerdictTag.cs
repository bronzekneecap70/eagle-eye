using System.Windows;
using System.Windows.Controls;
using EagleEye.Core.Scanning;

namespace EagleEye.App.Controls;

/// <summary>The colored verdict word (CLEARED, SUSPECT, THREAT, NOT CHECKED). Always a word, never color alone.</summary>
public sealed class VerdictTag : Border
{
    public static readonly DependencyProperty LevelProperty = DependencyProperty.Register(
        nameof(Level), typeof(VerdictLevel), typeof(VerdictTag), new PropertyMetadata(VerdictLevel.NotChecked, (d, _) => ((VerdictTag)d).Refresh()));

    public static readonly DependencyProperty IsLinkProperty = DependencyProperty.Register(
        nameof(IsLink), typeof(bool), typeof(VerdictTag), new PropertyMetadata(false, (d, _) => ((VerdictTag)d).Refresh()));

    public static readonly DependencyProperty BigProperty = DependencyProperty.Register(
        nameof(Big), typeof(bool), typeof(VerdictTag), new PropertyMetadata(false, (d, _) => ((VerdictTag)d).Refresh()));

    private readonly TextBlock _text = new() { FontWeight = FontWeights.Bold };

    public VerdictTag()
    {
        Child = _text;
        BorderThickness = new Thickness(1.5);
        CornerRadius = new CornerRadius(3);
        HorizontalAlignment = HorizontalAlignment.Left;
        VerticalAlignment = VerticalAlignment.Center;
        Cursor = System.Windows.Input.Cursors.Help;
        ToolTipService.SetInitialShowDelay(this, 200);
        _text.SetResourceReference(TextBlock.FontFamilyProperty, "TitleFont");
        Refresh();
    }

    public VerdictLevel Level { get => (VerdictLevel)GetValue(LevelProperty); set => SetValue(LevelProperty, value); }

    public bool IsLink { get => (bool)GetValue(IsLinkProperty); set => SetValue(IsLinkProperty, value); }

    public bool Big { get => (bool)GetValue(BigProperty); set => SetValue(BigProperty, value); }

    public static string Word(VerdictLevel level, bool isLink) => level switch
    {
        VerdictLevel.Cleared => isLink ? "LOOKS OK" : "CLEARED",
        VerdictLevel.Suspect => "SUSPECT",
        VerdictLevel.Threat => "THREAT",
        _ => "NOT CHECKED",
    };

    public static string Help(VerdictLevel level, bool isLink) => level switch
    {
        VerdictLevel.Cleared => isLink
            ? "No warning signs in the link. A clean link can still lead to a bad file, so scan the file after you download it."
            : "Your antivirus found nothing and no check showed a warning sign.",
        VerdictLevel.Suspect => "One or more warning signs. It may be fine, but only go on if you trust where it came from.",
        VerdictLevel.Threat => "A strong sign of harm. Do not open it. Quarantine moves it where it cannot run.",
        _ => "The antivirus scan could not run, so Eagle Eye cannot clear this file. The other checks found no warning signs.",
    };

    private void Refresh()
    {
        var (fg, bg) = Level switch
        {
            VerdictLevel.Cleared => ("OkBrush", "OkTagBrush"),
            VerdictLevel.Suspect => ("WarnBrush", "WarnTagBrush"),
            VerdictLevel.Threat => ("DangerBrush", "DangerTagBrush"),
            _ => ("MutedBrush", "NeutralTagBrush"),
        };
        SetResourceReference(BorderBrushProperty, fg);
        SetResourceReference(BackgroundProperty, bg);
        _text.SetResourceReference(TextBlock.ForegroundProperty, fg);
        _text.Text = Word(Level, IsLink);
        _text.FontSize = Big ? 20 : 11;
        Padding = Big ? new Thickness(14, 4, 14, 5) : new Thickness(8, 1, 8, 2);
        ToolTip = Help(Level, IsLink);
    }
}
