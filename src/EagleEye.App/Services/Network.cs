using System.Net.NetworkInformation;
using System.Text.Json;
using System.Windows;

namespace EagleEye.App.Services;

/// <summary>
/// The Online/Offline switch. A new copy of Eagle Eye starts Offline. Offline means no connections at all.
/// Online is needed only for the fingerprint check and for bug reports, and both still ask first.
/// </summary>
public static class Network
{
    private const string SettingsFile = "network.json";

    private static bool _enabled = LoadEnabled();

    public static event Action? Changed;

    static Network()
    {
        NetworkChange.NetworkAvailabilityChanged += (_, _) =>
            Application.Current?.Dispatcher.BeginInvoke(() => Changed?.Invoke());
    }

    public static bool Enabled => _enabled;

    public static bool Connected
    {
        get
        {
            try { return NetworkInterface.GetIsNetworkAvailable(); }
            catch (NetworkInformationException) { return false; }
        }
    }

    public static bool CanUse => _enabled && Connected;

    public static void SetEnabled(bool on, bool save = true)
    {
        if (_enabled == on) return;
        _enabled = on;
        if (save) AppData.Save(SettingsFile, JsonSerializer.Serialize(new { online = on, copy = CopyId }));
        Log.Info("network", on ? "Online" : "Offline");
        Changed?.Invoke();
    }

    /// <summary>The choice belongs to this copy of the program: a fresh download (a new location) starts Offline again.</summary>
    private static bool LoadEnabled()
    {
        try
        {
            if (AppData.Load(SettingsFile) is not { } json) return false;
            using var doc = JsonDocument.Parse(json);
            var root = doc.RootElement;
            return root.TryGetProperty("online", out var v) && v.ValueKind == JsonValueKind.True
                && root.TryGetProperty("copy", out var c) && c.GetString() == CopyId;
        }
        catch (JsonException)
        {
            return false;
        }
    }

    /// <summary>A short hash of where this EagleEye.exe is, so the path itself is never written down.</summary>
    private static string CopyId
    {
        get
        {
            var path = (Environment.ProcessPath ?? "").ToLowerInvariant();
            var hash = System.Security.Cryptography.SHA256.HashData(System.Text.Encoding.UTF8.GetBytes(path));
            return Convert.ToHexString(hash, 0, 8);
        }
    }
}
