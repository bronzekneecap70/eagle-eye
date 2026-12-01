using System.Text.Json;
using System.Windows.Threading;
using EagleEye.Core;

namespace EagleEye.App.Services;

/// <summary>
/// Agent Talon's holiday costume, from the PC clock only. Checked every minute, so it changes at midnight.
/// Can be turned off in the gear menu. Preview: EagleEye.exe --holiday=christmas
/// </summary>
public static class HolidayCostume
{
    private const string SettingsFile = "holidays.json";
    private static readonly DispatcherTimer Clock = new() { Interval = TimeSpan.FromMinutes(1) };
    private static Holiday? _preview;

    public static Holiday Current { get; private set; } = Holiday.None;

    public static bool Enabled { get; private set; } = LoadEnabled();

    public static event Action? Changed;

    public static void Start(IEnumerable<string> args)
    {
        foreach (var arg in args)
            if (arg.StartsWith("--holiday=", StringComparison.OrdinalIgnoreCase) &&
                Enum.TryParse<Holiday>(arg["--holiday=".Length..].Replace("'", "").Replace(".", "").Replace(" ", ""), true, out var h))
                _preview = h;
        Clock.Tick += (_, _) => Refresh();
        Clock.Start();
        Refresh();
    }

    /// <summary>Shows one costume now, whatever the date (layout screenshots only).</summary>
    public static void Preview(Holiday holiday)
    {
        _preview = holiday;
        Refresh();
    }

    public static void Toggle()
    {
        Enabled = !Enabled;
        AppData.Save(SettingsFile, JsonSerializer.Serialize(new { costumes = Enabled }));
        Refresh();
    }

    private static void Refresh()
    {
        var now = !Enabled ? Holiday.None : _preview ?? Holidays.Active(DateOnly.FromDateTime(DateTime.Now));
        if (now == Current) return;
        Current = now;
        Changed?.Invoke();
    }

    private static bool LoadEnabled()
    {
        try
        {
            if (AppData.Load(SettingsFile) is not { } json) return true;
            using var doc = JsonDocument.Parse(json);
            return !doc.RootElement.TryGetProperty("costumes", out var c) || c.ValueKind != JsonValueKind.False;
        }
        catch (JsonException)
        {
            return true;
        }
    }
}
