using System.Diagnostics;
using System.IO;
using System.Net.Http;
using System.Security.Cryptography;
using EagleEye.Core.Updates;

namespace EagleEye.App.Services;

/// <summary>A reason for the user when Eagle Eye cannot update itself. Nothing was changed.</summary>
public sealed class UpdateException(string message, Exception? inner = null) : Exception(message, inner);

/// <summary>
/// New versions from the public GitHub release page. Only when Eagle Eye is Online, and it installs only after
/// the user says yes: download, SHA-256 check against the release page, swap the .exe, start the new copy,
/// close this one. The new copy closes the old one if it is still open (family rule 14).
/// </summary>
public static class Updater
{
    public const string ReleasesPage = "https://github.com/bronzekneecap70/eagle-eye/releases/latest";
    private const string LatestApi = "https://api.github.com/repos/bronzekneecap70/eagle-eye/releases/latest";
    public const string UpdatedArgument = "--updated";
    private const string OldSuffix = ".old";
    private const string TempSuffix = ".update";

    private static readonly HttpClient Http = CreateClient();

    /// <summary>The newer release found by the last check, or null.</summary>
    public static ReleaseInfo? Available { get; private set; }

    public static event Action? Changed;

    private static HttpClient CreateClient()
    {
        var client = new HttpClient { Timeout = TimeSpan.FromMinutes(15) };
        client.DefaultRequestHeaders.UserAgent.ParseAdd($"EagleEye/{AppData.Version}");
        return client;
    }

    /// <summary>Asks GitHub for the newest release. Returns it when it is newer than this copy, else null.
    /// Throws <see cref="UpdateException"/> when the check fails.</summary>
    public static async Task<ReleaseInfo?> CheckAsync()
    {
        if (!Network.CanUse) throw new UpdateException("Eagle Eye is offline. Switch it Online first.");
        try
        {
            using var request = new HttpRequestMessage(HttpMethod.Get, LatestApi);
            request.Headers.Accept.ParseAdd("application/vnd.github+json");
            using var cancel = new CancellationTokenSource(TimeSpan.FromSeconds(20));
            using var response = await Http.SendAsync(request, cancel.Token);
            Log.Info("update", $"Check answered {(int)response.StatusCode}");
            if ((int)response.StatusCode == 404) return Set(null); // no release yet
            if (!response.IsSuccessStatusCode) throw new UpdateException("GitHub did not answer. Try again later.");
            var release = ReleaseInfo.Parse(await response.Content.ReadAsStringAsync(cancel.Token));
            return Set(release is not null && ReleaseInfo.IsNewer(release.Version, AppData.Version) ? release : null);
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or System.Text.Json.JsonException)
        {
            throw new UpdateException("Eagle Eye could not reach GitHub. Check your internet connection and try again.", ex);
        }
    }

    private static ReleaseInfo? Set(ReleaseInfo? release)
    {
        Available = release;
        Changed?.Invoke();
        return release;
    }

    public static void OpenReleasesPage() => Process.Start(new ProcessStartInfo(ReleasesPage) { UseShellExecute = true });

    /// <summary>Downloads, checks and installs the release, then starts the new copy. On failure nothing is changed.</summary>
    public static async Task InstallAsync(ReleaseInfo release, IProgress<double> progress)
    {
        var exe = Environment.ProcessPath ?? throw new UpdateException("Eagle Eye cannot find its own file.");
        var dir = Path.GetDirectoryName(exe)!;
        if (release.Sha256 is null)
            throw new UpdateException("The release page has no checksum for this file, so Eagle Eye cannot check the download. " +
                                      "It never installs a file it cannot check.");
        if (!CanWrite(dir))
            throw new UpdateException("Eagle Eye is in a folder that Windows protects. Move EagleEye.exe to your Desktop or " +
                                      "Documents and try again, or download the new version from the release page.");

        var temp = exe + TempSuffix;
        try
        {
            await DownloadAsync(release, temp, progress);
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or IOException or UnauthorizedAccessException)
        {
            TryDelete(temp);
            throw new UpdateException("The download did not finish. Check your internet connection and try again.", ex);
        }

        // A running program cannot overwrite itself, but Windows lets it rename itself.
        var old = exe + OldSuffix;
        try
        {
            TryDelete(old);
            File.Move(exe, old);
            try { File.Move(temp, exe); }
            catch { File.Move(old, exe); throw; }
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            TryDelete(temp);
            throw new UpdateException("Eagle Eye could not replace its file. Try again, or download the new version from the release page.", ex);
        }

        Log.Info("update", $"Installed {release.Version}, starting it");
        SingleInstance.Release();
        try
        {
            Process.Start(new ProcessStartInfo(exe, UpdatedArgument) { UseShellExecute = true, WorkingDirectory = dir });
        }
        catch (System.ComponentModel.Win32Exception ex)
        {
            throw new UpdateException("Eagle Eye is updated, but the new version did not start. Close this window and start Eagle Eye again.", ex);
        }
    }

    private static async Task DownloadAsync(ReleaseInfo release, string temp, IProgress<double> progress)
    {
        using var response = await Http.GetAsync(release.ExeUrl, HttpCompletionOption.ResponseHeadersRead);
        response.EnsureSuccessStatusCode();
        var total = response.Content.Headers.ContentLength ?? release.Size;
        string hash;
        await using (var input = await response.Content.ReadAsStreamAsync())
        await using (var output = File.Create(temp))
        using (var sha = IncrementalHash.CreateHash(HashAlgorithmName.SHA256))
        {
            var buffer = new byte[81920];
            long done = 0;
            int read;
            while ((read = await input.ReadAsync(buffer)) > 0)
            {
                await output.WriteAsync(buffer.AsMemory(0, read));
                sha.AppendData(buffer, 0, read);
                done += read;
                if (total > 0) progress.Report(Math.Min(1.0, done / (double)total));
            }
            hash = Convert.ToHexString(sha.GetHashAndReset()).ToLowerInvariant();
        }
        if (hash != release.Sha256)
        {
            TryDelete(temp);
            throw new UpdateException("The download did not match the checksum on the release page. Eagle Eye deleted it and changed nothing.");
        }
    }

    /// <summary>After an update: closes the old copy if it is still open, then removes the old file.</summary>
    public static void CleanUpAfterUpdate()
    {
        if (Environment.ProcessPath is not { } exe) return;
        _ = Task.Run(async () =>
        {
            var old = exe + OldSuffix;
            foreach (var p in Process.GetProcessesByName(Path.GetFileNameWithoutExtension(exe)))
            {
                using (p)
                {
                    try
                    {
                        if (p.Id == Environment.ProcessId || !string.Equals(p.MainModule?.FileName, old, StringComparison.OrdinalIgnoreCase)) continue;
                        Log.Info("update", "Closing the old version");
                        p.CloseMainWindow();
                        if (!p.WaitForExit(4000)) p.Kill();
                    }
                    catch (Exception ex) when (ex is InvalidOperationException or System.ComponentModel.Win32Exception or NotSupportedException)
                    {
                        Log.Warn("update", $"Could not close the old version: {ex.GetType().Name}");
                    }
                }
            }
            for (var i = 0; i < 10 && (File.Exists(old) || File.Exists(exe + TempSuffix)); i++)
            {
                TryDelete(old);
                TryDelete(exe + TempSuffix);
                await Task.Delay(1000);
            }
        });
    }

    private static bool CanWrite(string dir)
    {
        try
        {
            using (File.Create(Path.Combine(dir, ".eagle-eye-write-test"), 1, FileOptions.DeleteOnClose)) { }
            return true;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { return false; }
    }

    private static void TryDelete(string path)
    {
        try { if (File.Exists(path)) File.Delete(path); }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { }
    }
}
