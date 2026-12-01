using EagleEye.Core.Scanning;

namespace EagleEye.Core.Tests;

public static class VoiceTests
{
    private static IEnumerable<string> AllLines() =>
        TalonLines.Idle
            .Concat(Enum.GetValues<VerdictLevel>().SelectMany(v => new[] { TalonLines.ForVerdict(v), TalonLines.ForLink(v) }))
            .Concat(Enum.GetValues<Holiday>().SelectMany(TalonLines.ForHoliday))
            .Append(TalonLines.Catchphrase);

    /// <summary>Agent Talon speaks in the first person: he never calls himself "Talon" or "the agent".</summary>
    public static void FirstPersonOnly()
    {
        foreach (var line in AllLines())
            Assert.True(!line.Contains("Talon", StringComparison.OrdinalIgnoreCase) &&
                        !line.Contains("the agent", StringComparison.OrdinalIgnoreCase) &&
                        !line.Contains("Sensei", StringComparison.OrdinalIgnoreCase), $"first person: {line}");
    }

    public static void LinesFitTheBubble()
    {
        foreach (var line in AllLines())
            Assert.True(line.Length <= 90, $"short line: {line}");
    }
}
