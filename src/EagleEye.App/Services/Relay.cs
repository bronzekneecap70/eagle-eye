using System.Net.Http;
using System.Text;
using System.Text.Json;

namespace EagleEye.App.Services;

/// <summary>
/// Bug reports and feature requests go through the Pixel Posse relay (a small Cloudflare Worker) into a private
/// inbox. The program never talks to the owner's accounts. Nothing is sent without the user's click on Send.
/// </summary>
public static class Relay
{
    private const string BaseUrl = "https://sensei-relay.quiet-lantern-b36d.workers.dev";
    private const string AppName = "eagle-eye";

    private static readonly HttpClient Http = CreateClient();

    private static HttpClient CreateClient()
    {
        var client = new HttpClient { Timeout = TimeSpan.FromSeconds(20) };
        client.DefaultRequestHeaders.UserAgent.ParseAdd($"EagleEye/{AppData.Version}");
        client.DefaultRequestHeaders.Add("X-Pixel-Posse", AppName);
        return client;
    }

    /// <summary>Sends a report. Returns null on success, or a short reason for the user.</summary>
    public static async Task<string?> SendAsync(bool bug, string title, string text)
    {
        if (!Network.CanUse) return "Eagle Eye is offline.";
        var body = JsonSerializer.Serialize(new { title, text, version = AppData.Version });
        try
        {
            using var content = new StringContent(body, Encoding.UTF8, "application/json");
            using var response = await Http.PostAsync($"{BaseUrl}/app/{AppName}/{(bug ? "report" : "idea")}", content);
            Log.Info("report", $"Relay answered {(int)response.StatusCode}");
            return response.IsSuccessStatusCode ? null
                : (int)response.StatusCode == 429 ? "Too many messages. Wait one minute."
                : "The mailbox is not open yet.";
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
        {
            Log.Warn("report", ex.GetType().Name);
            return "The mailbox could not be reached.";
        }
    }
}
