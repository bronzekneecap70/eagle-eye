using System.Diagnostics;
using System.IO;
using System.Management;
using System.Runtime.InteropServices;
using EagleEye.App.Services;
using EagleEye.Core.Scanning;

namespace EagleEye.App.Scanning;

/// <summary>
/// Asks the antivirus that Windows already has to scan one file. Eagle Eye has no virus list of its own.
/// Microsoft Defender scans the file on disk (MpCmdRun, without removing anything). Other antivirus programs
/// answer through AMSI, the Windows scan interface. No admin rights are needed for either.
/// </summary>
public static class Antivirus
{
    private const long AmsiMaxBytes = 64L * 1024 * 1024;
    private const string DefenderName = "Microsoft Defender Antivirus";

    /// <summary>The antivirus programs that Windows Security Center reports as turned on (names only).</summary>
    public static IReadOnlyList<string> ActiveProducts()
    {
        var names = new List<string>();
        try
        {
            using var searcher = new ManagementObjectSearcher(@"root\SecurityCenter2", "SELECT displayName, productState FROM AntiVirusProduct");
            foreach (var item in searcher.Get())
            {
                var state = Convert.ToInt32(item["productState"] ?? 0);
                // Bits 12-15 of productState: 1 = on (the documented Security Center layout).
                if (((state >> 12) & 0xF) == 1 && item["displayName"] is string name) names.Add(name);
            }
        }
        catch (Exception ex) when (ex is ManagementException or COMException or UnauthorizedAccessException or PlatformNotSupportedException)
        {
            Log.Warn("antivirus", $"Security Center not readable: {ex.GetType().Name}");
        }
        return names;
    }

    public static async Task<AntivirusFacts> ScanAsync(string path, long size, CancellationToken cancel)
    {
        var products = await Task.Run(ActiveProducts, cancel);
        var defenderOn = products.Count == 0 || products.Any(p => p.Contains("Defender", StringComparison.OrdinalIgnoreCase)
                                                               || p.Contains("Windows Security", StringComparison.OrdinalIgnoreCase));
        if (defenderOn && FindDefender() is { } mpCmdRun)
        {
            var result = await RunDefenderAsync(mpCmdRun, path, cancel);
            if (result is not null) return result;
        }

        if (products.Count == 0)
            return AntivirusFacts.NotRun("Windows reports no antivirus that is turned on, so nothing could scan the file.");
        if (size > AmsiMaxBytes)
            return AntivirusFacts.NotRun($"The file is too big for a quick scan. {products[0]} checks it when you open it.");
        return await Task.Run(() => ScanWithAmsi(path, products[0]), cancel);
    }

    /// <summary>The result of one antivirus scan over a whole folder.</summary>
    /// <param name="Threats">Full path of each flagged file and the threat name.</param>
    public sealed record FolderScan(bool Ran, string? Engine, IReadOnlyDictionary<string, string> Threats, string? Reason);

    /// <summary>
    /// One Defender scan for the whole folder (much faster than one scan per file). When Defender is not the
    /// active antivirus, the result says so and the folder files are marked "not scanned" with the reason.
    /// </summary>
    public static async Task<FolderScan> ScanFolderAsync(string folder, CancellationToken cancel)
    {
        var none = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        var products = await Task.Run(ActiveProducts, cancel);
        var defenderOn = products.Count == 0 || products.Any(p => p.Contains("Defender", StringComparison.OrdinalIgnoreCase)
                                                               || p.Contains("Windows Security", StringComparison.OrdinalIgnoreCase));
        if (!defenderOn || FindDefender() is not { } mpCmdRun)
            return new FolderScan(false, null, none, products.Count == 0
                ? "Windows reports no antivirus that is turned on."
                : $"{products[0]} checks files when you open them. Eagle Eye can ask it about one file at a time: use Choose a File.");

        var start = new ProcessStartInfo(mpCmdRun)
        {
            UseShellExecute = false, CreateNoWindow = true, RedirectStandardOutput = true, RedirectStandardError = true,
        };
        foreach (var arg in new[] { "-Scan", "-ScanType", "3", "-File", folder, "-DisableRemediation" }) start.ArgumentList.Add(arg);
        try
        {
            using var process = Process.Start(start);
            if (process is null) return new FolderScan(false, null, none, "The antivirus scan did not start.");
            var output = process.StandardOutput.ReadToEndAsync(cancel);
            _ = process.StandardError.ReadToEndAsync(cancel);
            using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancel);
            timeout.CancelAfter(TimeSpan.FromMinutes(15));
            try
            {
                await process.WaitForExitAsync(timeout.Token);
            }
            catch (OperationCanceledException)
            {
                try { process.Kill(); } catch (InvalidOperationException) { }
                if (cancel.IsCancellationRequested) throw;
                return new FolderScan(false, null, none, "The antivirus scan took too long and was stopped.");
            }
            var text = await output;
            Log.Info("antivirus", $"Defender folder scan exit code {process.ExitCode}");
            return process.ExitCode is 0 or 2
                ? new FolderScan(true, DefenderName, ThreatFiles(text), null)
                : new FolderScan(false, null, none, "The antivirus scan did not finish.");
        }
        catch (Exception ex) when (ex is System.ComponentModel.Win32Exception or InvalidOperationException or IOException)
        {
            Log.Warn("antivirus", $"Defender did not start: {ex.GetType().Name}");
            return new FolderScan(false, null, none, "The antivirus scan did not start.");
        }
    }

    /// <summary>Reads "Threat : name" and the "file : path" lines under it from the Defender output.</summary>
    internal static Dictionary<string, string> ThreatFiles(string output)
    {
        var found = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        string? threat = null;
        foreach (var raw in output.Split('\n'))
        {
            var line = raw.Trim();
            var colon = line.IndexOf(':');
            if (colon <= 0) continue;
            var key = line[..colon].Trim();
            var value = line[(colon + 1)..].Trim();
            if (key.Equals("Threat", StringComparison.OrdinalIgnoreCase)) threat = value;
            else if (threat is not null && key.Equals("file", StringComparison.OrdinalIgnoreCase))
            {
                var arrow = value.IndexOf("->", StringComparison.Ordinal); // a file inside an archive: "zip->inner.exe"
                found[arrow > 0 ? value[..arrow] : value] = threat;
            }
        }
        return found;
    }

    /// <summary>The newest MpCmdRun.exe of Microsoft Defender, or null.</summary>
    private static string? FindDefender()
    {
        try
        {
            var platform = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData),
                "Microsoft", "Windows Defender", "Platform");
            if (Directory.Exists(platform))
            {
                var newest = Directory.GetDirectories(platform)
                    .Select(d => (Dir: d, Version: Version.TryParse(Path.GetFileName(d).Split('-')[0], out var v) ? v : null))
                    .Where(d => d.Version is not null && File.Exists(Path.Combine(d.Dir, "MpCmdRun.exe")))
                    .OrderByDescending(d => d.Version)
                    .FirstOrDefault();
                if (newest.Dir is not null) return Path.Combine(newest.Dir, "MpCmdRun.exe");
            }
            var classic = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), "Windows Defender", "MpCmdRun.exe");
            return File.Exists(classic) ? classic : null;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return null;
        }
    }

    /// <summary>Exit code 0 = no threat, 2 = threat found. Anything else: null, so AMSI is tried instead.</summary>
    private static async Task<AntivirusFacts?> RunDefenderAsync(string mpCmdRun, string path, CancellationToken cancel)
    {
        var start = new ProcessStartInfo(mpCmdRun)
        {
            UseShellExecute = false,
            CreateNoWindow = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
        };
        foreach (var arg in new[] { "-Scan", "-ScanType", "3", "-File", path, "-DisableRemediation" }) start.ArgumentList.Add(arg);
        try
        {
            using var process = Process.Start(start);
            if (process is null) return null;
            var output = process.StandardOutput.ReadToEndAsync(cancel);
            using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancel);
            timeout.CancelAfter(TimeSpan.FromMinutes(5));
            try
            {
                await process.WaitForExitAsync(timeout.Token);
            }
            catch (OperationCanceledException)
            {
                try { process.Kill(); } catch (InvalidOperationException) { }
                if (cancel.IsCancellationRequested) throw;
                Log.Warn("antivirus", "Defender scan took longer than 5 minutes");
                return AntivirusFacts.NotRun("The antivirus scan took too long and was stopped.");
            }
            var text = await output;
            Log.Info("antivirus", $"Defender exit code {process.ExitCode}");
            return process.ExitCode switch
            {
                0 => new AntivirusFacts(AntivirusState.Clean, DefenderName),
                2 => new AntivirusFacts(AntivirusState.Detected, DefenderName, ThreatName(text)),
                _ => null,
            };
        }
        catch (Exception ex) when (ex is System.ComponentModel.Win32Exception or InvalidOperationException or IOException)
        {
            Log.Warn("antivirus", $"Defender did not start: {ex.GetType().Name}");
            return null;
        }
    }

    /// <summary>The first "Threat : name" line of the Defender output.</summary>
    internal static string? ThreatName(string output)
    {
        foreach (var raw in output.Split('\n'))
        {
            var line = raw.Trim();
            if (!line.StartsWith("Threat", StringComparison.OrdinalIgnoreCase)) continue;
            var colon = line.IndexOf(':');
            if (colon > 0 && line[..colon].Trim().Equals("Threat", StringComparison.OrdinalIgnoreCase))
                return line[(colon + 1)..].Trim();
        }
        return null;
    }

    // ----- AMSI (amsi.dll) -----

    [DllImport("amsi.dll", CharSet = CharSet.Unicode)]
    private static extern int AmsiInitialize(string appName, out IntPtr context);

    [DllImport("amsi.dll")]
    private static extern void AmsiUninitialize(IntPtr context);

    [DllImport("amsi.dll")]
    private static extern int AmsiOpenSession(IntPtr context, out IntPtr session);

    [DllImport("amsi.dll")]
    private static extern void AmsiCloseSession(IntPtr context, IntPtr session);

    [DllImport("amsi.dll", CharSet = CharSet.Unicode)]
    private static extern int AmsiScanBuffer(IntPtr context, byte[] buffer, uint length, string contentName, IntPtr session, out int result);

    private const int AmsiResultDetected = 32768;

    private static AntivirusFacts ScanWithAmsi(string path, string engine)
    {
        try
        {
            var bytes = File.ReadAllBytes(path);
            if (AmsiInitialize("Eagle Eye", out var context) != 0)
                return AntivirusFacts.NotRun("The Windows scan interface did not answer.");
            try
            {
                AmsiOpenSession(context, out var session);
                try
                {
                    var hr = AmsiScanBuffer(context, bytes, (uint)bytes.Length, Path.GetFileName(path), session, out var result);
                    Log.Info("antivirus", $"AMSI result {result} (hr {hr:X})");
                    if (hr != 0) return AntivirusFacts.NotRun("The Windows scan interface did not answer.");
                    return result >= AmsiResultDetected
                        ? new AntivirusFacts(AntivirusState.Detected, engine)
                        : new AntivirusFacts(AntivirusState.Clean, engine);
                }
                finally
                {
                    AmsiCloseSession(context, session);
                }
            }
            finally
            {
                AmsiUninitialize(context);
            }
        }
        catch (DllNotFoundException)
        {
            return AntivirusFacts.NotRun("This Windows version has no scan interface.");
        }
        catch (IOException ex) when (FileAccess.IsVirusBlock(ex))
        {
            return new AntivirusFacts(AntivirusState.Blocked, engine);
        }
    }
}
