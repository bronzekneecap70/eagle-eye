using EagleEye.Core.Online;
using EagleEye.Core.Scanning;

namespace EagleEye.Core.Tests;

public static class OnlineTests
{
    public static void NormalizeHashes()
    {
        var sha = new string('A', 64);
        Assert.Equal(new string('a', 64), HashLookup.Normalize("SHA256: " + sha));
        Assert.Equal(HashKind.Md5, HashLookup.KindOf(HashLookup.Normalize("d41d8cd98f00b204e9800998ecf8427e")));
        Assert.Equal("", HashLookup.Normalize("not a hash"));
        Assert.Equal("", HashLookup.Normalize(new string('g', 64)));
    }

    public static void CirclAnswers()
    {
        Assert.Equal(OnlineState.NotListed, HashLookup.ParseCircl(404, "").State);
        Assert.Equal(OnlineState.Failed, HashLookup.ParseCircl(500, "").State);
        var safe = HashLookup.ParseCircl(200, "{\"FileName\":\"x.exe\",\"ProductCode\":{\"ProductName\":\"Windows 10\"}}");
        Assert.Equal(OnlineState.KnownSafe, safe.State);
        Assert.Equal("Windows 10", safe.Product);
        Assert.Equal(OnlineState.KnownBad, HashLookup.ParseCircl(200, "{\"KnownMalicious\":\"malware-bazaar\"}").State);
    }

    public static void CymruAnswers()
    {
        Assert.Equal(OnlineState.NotListed, HashLookup.ParseCymru("{\"Status\":3}").State);
        var bad = HashLookup.ParseCymru("{\"Status\":0,\"Answer\":[{\"name\":\"x\",\"type\":16,\"data\":\"\\\"1221154281 53\\\"\"}]}");
        Assert.Equal(OnlineState.KnownBad, bad.State);
        Assert.Equal(53, bad.DetectionPercent);
        Assert.Equal(OnlineState.Failed, HashLookup.ParseCymru("not json").State);
    }

    public static void CombinePrefersHarmful()
    {
        var safe = new OnlineFacts(OnlineState.KnownSafe);
        var bad = new OnlineFacts(OnlineState.KnownBad, 20);
        Assert.Equal(OnlineState.KnownBad, HashLookup.Combine(safe, bad).State);
        Assert.Equal(OnlineState.KnownSafe, HashLookup.Combine(safe, new OnlineFacts(OnlineState.NotListed)).State);
        Assert.Equal(OnlineState.NotListed, HashLookup.Combine(new OnlineFacts(OnlineState.NotListed), new OnlineFacts(OnlineState.Failed)).State);
    }
}
