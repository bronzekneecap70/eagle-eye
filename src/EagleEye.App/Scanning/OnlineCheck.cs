using System.Net;
using System.Net.Http;
using EagleEye.App.Services;
using EagleEye.Core.Online;
using EagleEye.Core.Scanning;

namespace EagleEye.App.Scanning;

/// <summary>
/// Asks two public lists about a file fingerprint. Runs only after the user clicks "Check online" and confirms.
/// Sends the fingerprint and nothing else: no file, no file name, no user data.
/// </summary>
public static class OnlineCheck
{
    public const string SafeListHost = "hashlookup.circl.lu";
    public const string MalwareListHost = "hash.cymru.com";
    public const string DnsHost = "cloudflare-dns.com";

    private static readonly HttpClient Http = CreateClient();

    private static HttpClient CreateClient()
    {
        var client = new HttpClient { Timeout = TimeSpan.FromSeconds(15) };
        client.DefaultRequestHeaders.UserAgent.ParseAdd($"EagleEye/{AppData.Version}");
        return client;
    }

    /// <summary>
    /// The malware list is asked through DNS, and a DNS name part holds at most 63 letters, so it gets the
    /// SHA-1 or MD5 fingerprint. The safe list takes any of the three.
    /// </summary>
    public static async Task<OnlineFacts> LookUpAsync(string hash, string? shortHash)
    {
        var kind = HashLookup.KindOf(hash);
        var circlTask = AskCirclAsync(kind, hash);
        var cymruHash = kind is HashKind.Md5 or HashKind.Sha1 ? hash : shortHash;
        var cymruTask = string.IsNullOrEmpty(cymruHash) ? Task.FromResult(new OnlineFacts(OnlineState.NotListed)) : AskCymruAsync(cymruHash);
        var result = HashLookup.Combine(await circlTask, await cymruTask);
        Log.Info("online", $"Fingerprint check: {result.State}");
        return result;
    }

    private static async Task<OnlineFacts> AskCirclAsync(HashKind kind, string hash)
    {
        try
        {
            using var request = new HttpRequestMessage(HttpMethod.Get, $"https://{SafeListHost}/lookup/{HashLookup.CirclPath(kind, hash)}");
            request.Headers.Accept.ParseAdd("application/json");
            using var response = await Http.SendAsync(request);
            return HashLookup.ParseCircl((int)response.StatusCode, await response.Content.ReadAsStringAsync());
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
        {
            Log.Warn("online", $"Safe list: {ex.GetType().Name}");
            return new OnlineFacts(OnlineState.Failed);
        }
    }

    private static async Task<OnlineFacts> AskCymruAsync(string hash)
    {
        try
        {
            using var request = new HttpRequestMessage(HttpMethod.Get,
                $"https://{DnsHost}/dns-query?name={WebUtility.UrlEncode(hash + "." + MalwareListHost)}&type=TXT");
            request.Headers.Accept.ParseAdd("application/dns-json");
            using var response = await Http.SendAsync(request);
            if (!response.IsSuccessStatusCode) return new OnlineFacts(OnlineState.Failed);
            return HashLookup.ParseCymru(await response.Content.ReadAsStringAsync());
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
        {
            Log.Warn("online", $"Malware list: {ex.GetType().Name}");
            return new OnlineFacts(OnlineState.Failed);
        }
    }
}
