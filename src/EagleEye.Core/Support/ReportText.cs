namespace EagleEye.Core.Support;

/// <summary>The text of a bug report or feature request, exactly as the user sees it before Send.</summary>
public static class ReportText
{
    public const int MaxLogLines = 300;
    public const int MaxLength = 20_000;

    /// <param name="message">What the user typed.</param>
    /// <param name="log">The log lines, only when the user ticked "Attach the log".</param>
    public static string Build(string message, string version, string windows, string? errorCode, IReadOnlyList<string>? log)
    {
        var lines = new List<string> { message.Trim(), "", $"Eagle Eye {version}", windows };
        if (errorCode is not null) lines.Add($"Last error code: {errorCode}");
        if (log is { Count: > 0 })
        {
            lines.Add("");
            lines.Add("Log (last lines):");
            lines.AddRange(log.Skip(Math.Max(0, log.Count - MaxLogLines)));
        }
        var text = string.Join("\n", lines);
        return text.Length <= MaxLength ? text : text[..MaxLength];
    }

    /// <summary>A short title from the first line of the message.</summary>
    public static string Title(string message)
    {
        var first = message.Trim().Split('\n')[0].Trim();
        return first.Length <= 80 ? first : first[..77] + "...";
    }
}
