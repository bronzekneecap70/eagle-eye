using System.Text.Json;

namespace EagleEye.App.Services;

/// <summary>
/// The three watches. All off until the user turns them on (Watch tab). They work only while Eagle Eye runs:
/// with a watch on, closing the window keeps Eagle Eye in the notification area.
/// </summary>
public static class WatchSettings
{
    private const string SettingsFile = "watch.json";

    private sealed record Saved(bool Downloads, bool Usb, bool Links, bool TrayNoteShown);

    private static Saved _saved = Load();

    public static bool Downloads => _saved.Downloads;
    public static bool Usb => _saved.Usb;
    public static bool Links => _saved.Links;
    public static bool AnyOn => Downloads || Usb || Links;

    /// <summary>True after the user saw the "still on watch in the notification area" note once.</summary>
    public static bool TrayNoteShown => _saved.TrayNoteShown;

    public static event Action? Changed;

    public static void SetDownloads(bool on) => Update(_saved with { Downloads = on });
    public static void SetUsb(bool on) => Update(_saved with { Usb = on });
    public static void SetLinks(bool on) => Update(_saved with { Links = on });
    public static void MarkTrayNoteShown() => Update(_saved with { TrayNoteShown = true }, quiet: true);

    private static void Update(Saved next, bool quiet = false)
    {
        if (next == _saved) return;
        _saved = next;
        if (App.ScreenshotFolder is null) AppData.Save(SettingsFile, JsonSerializer.Serialize(_saved));
        Log.Info("watch", $"Downloads {On(Downloads)}, USB {On(Usb)}, links {On(Links)}");
        if (!quiet) Changed?.Invoke();
    }

    private static string On(bool on) => on ? "on" : "off";

    private static Saved Load()
    {
        try
        {
            return AppData.Load(SettingsFile) is { } json
                ? JsonSerializer.Deserialize<Saved>(json) ?? new Saved(false, false, false, false)
                : new Saved(false, false, false, false);
        }
        catch (JsonException)
        {
            return new Saved(false, false, false, false);
        }
    }
}
