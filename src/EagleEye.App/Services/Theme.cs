using System.Text.Json;
using System.Windows;
using System.Windows.Media;
using Microsoft.Win32;

namespace EagleEye.App.Services;

public enum ThemeChoice { Windows, Dark, Light }

/// <summary>
/// "Night op" (dark) and "Briefing room" (light). Every brush is used as a DynamicResource, so a change shows at once.
/// "Same as Windows" follows the Windows app setting, which Eagle Eye only reads.
/// </summary>
public static class Theme
{
    private const string SettingsFile = "theme.json";

    private static readonly Dictionary<string, string> Dark = new()
    {
        ["BgBrush"] = "#0A0A0A", ["SidebarBrush"] = "#111111", ["CardBrush"] = "#161616", ["InputBrush"] = "#1E1E1E",
        ["HoverBrush"] = "#262626", ["LineBrush"] = "#2E2E2E", ["TextBrush"] = "#FFFFFF", ["MutedBrush"] = "#A8A8A8",
        ["AccentBrush"] = "#FFE014", ["AccentHoverBrush"] = "#FFE94D", ["OnAccentBrush"] = "#0A0A0A", ["HighlightBrush"] = "#FFE014",
        ["OkBrush"] = "#5ADC78", ["WarnBrush"] = "#FFE014", ["DangerBrush"] = "#FF5A5A",
        ["OkTagBrush"] = "#13291A", ["WarnTagBrush"] = "#2D2A0A", ["DangerTagBrush"] = "#331414", ["NeutralTagBrush"] = "#1E1E1E",
        ["BubbleBrush"] = "#FFFFFF", ["InkBrush"] = "#0A0A0A", ["BubbleEdgeBrush"] = "#FFE014", ["OverlayBrush"] = "#E60A0A0A",
    };

    private static readonly Dictionary<string, string> Light = new()
    {
        ["BgBrush"] = "#FAFAF6", ["SidebarBrush"] = "#F0F0E9", ["CardBrush"] = "#FFFFFF", ["InputBrush"] = "#F3F3EC",
        ["HoverBrush"] = "#E8E8DF", ["LineBrush"] = "#D9D9CF", ["TextBrush"] = "#0A0A0A", ["MutedBrush"] = "#555555",
        ["AccentBrush"] = "#0A0A0A", ["AccentHoverBrush"] = "#2A2A2A", ["OnAccentBrush"] = "#FFE014", ["HighlightBrush"] = "#8A7300",
        ["OkBrush"] = "#1E7A3C", ["WarnBrush"] = "#8A7300", ["DangerBrush"] = "#B32424",
        ["OkTagBrush"] = "#E3F2E7", ["WarnTagBrush"] = "#F7F0CC", ["DangerTagBrush"] = "#F8E1E1", ["NeutralTagBrush"] = "#EDEDE6",
        ["BubbleBrush"] = "#FFFFFF", ["InkBrush"] = "#0A0A0A", ["BubbleEdgeBrush"] = "#0A0A0A", ["OverlayBrush"] = "#E6FAFAF6",
    };

    public static ThemeChoice Choice { get; private set; } = Load();

    public static bool IsLight { get; private set; }

    /// <summary>Raised on the UI thread after the colors change.</summary>
    public static event Action? Changed;

    public static void Start()
    {
        SystemEvents.UserPreferenceChanged += (_, e) =>
        {
            if (e.Category == UserPreferenceCategory.General && Choice == ThemeChoice.Windows)
                Application.Current?.Dispatcher.BeginInvoke(Apply);
        };
        Apply();
    }

    public static void Next() => Set(Choice switch
    {
        ThemeChoice.Windows => ThemeChoice.Dark,
        ThemeChoice.Dark => ThemeChoice.Light,
        _ => ThemeChoice.Windows,
    });

    public static void Set(ThemeChoice choice, bool save = true)
    {
        Choice = choice;
        if (save) AppData.Save(SettingsFile, JsonSerializer.Serialize(new { theme = choice.ToString() }));
        Apply();
    }

    public static string ChoiceText => Choice switch
    {
        ThemeChoice.Light => "Light",
        ThemeChoice.Dark => "Dark",
        _ => "Same as Windows",
    };

    private static void Apply()
    {
        IsLight = Choice switch
        {
            ThemeChoice.Light => true,
            ThemeChoice.Dark => false,
            _ => WindowsUsesLightApps(),
        };
        var resources = Application.Current.Resources;
        foreach (var (key, hex) in IsLight ? Light : Dark)
        {
            var brush = new SolidColorBrush((Color)ColorConverter.ConvertFromString(hex));
            brush.Freeze();
            resources[key] = brush;
        }
        Changed?.Invoke();
    }

    public static Color Background => (Color)ColorConverter.ConvertFromString((IsLight ? Light : Dark)["BgBrush"]);

    public static Color Text => (Color)ColorConverter.ConvertFromString((IsLight ? Light : Dark)["TextBrush"]);

    private static bool WindowsUsesLightApps()
    {
        try
        {
            using var key = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize");
            return key?.GetValue("AppsUseLightTheme") is int value && value != 0;
        }
        catch (Exception ex) when (ex is System.Security.SecurityException or UnauthorizedAccessException or System.IO.IOException)
        {
            return false;
        }
    }

    private static ThemeChoice Load()
    {
        try
        {
            if (AppData.Load(SettingsFile) is not { } json) return ThemeChoice.Windows;
            using var doc = JsonDocument.Parse(json);
            return doc.RootElement.TryGetProperty("theme", out var t) && Enum.TryParse<ThemeChoice>(t.GetString(), out var c)
                ? c : ThemeChoice.Windows;
        }
        catch (JsonException)
        {
            return ThemeChoice.Windows;
        }
    }
}
