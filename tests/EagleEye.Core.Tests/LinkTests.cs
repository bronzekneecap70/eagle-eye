using EagleEye.Core.Links;
using EagleEye.Core.Scanning;

namespace EagleEye.Core.Tests;

public static class LinkTests
{
    public static void OfficialStoreHasNoWarnings()
    {
        var v = LinkCheck.Check("https://store.steampowered.com/about/");
        Assert.Equal(VerdictLevel.Cleared, v.Level);
        Assert.Equal("steampowered.com", v.Host);
    }

    public static void MissingSchemeStillWorks()
    {
        Assert.Equal(VerdictLevel.Cleared, LinkCheck.Check("github.com/owner/repo/releases").Level);
    }

    public static void FakeSteamIsAThreat()
    {
        var v = LinkCheck.Check("https://steamcommunlty-gift.com/claim");
        Assert.Equal(VerdictLevel.Threat, v.Level);
        Assert.Equal("Pretends to be Steam", v.Headline);
        Assert.Equal(VerdictLevel.Threat, LinkCheck.Check("https://dlscord.com/nitro").Level);
        Assert.Equal(VerdictLevel.Threat, LinkCheck.Check("https://discord-nitro.gift/x").Level);
    }

    public static void AtSignTrickIsAThreat()
    {
        var v = LinkCheck.Check("https://steamcommunity.com@evil.example/login");
        Assert.Equal(VerdictLevel.Threat, v.Level);
        Assert.Equal("The real website is evil.example", v.Headline);
    }

    public static void ScriptLinksAreThreats()
    {
        Assert.Equal(VerdictLevel.Threat, LinkCheck.Check("javascript:alert(1)").Level);
        Assert.Equal(VerdictLevel.Threat, LinkCheck.Check("file:///C:/Windows/System32/cmd.exe").Level);
    }

    public static void WarningSigns()
    {
        Assert.Equal(VerdictLevel.Suspect, LinkCheck.Check("http://example.com/file.zip").Level);
        Assert.Equal(VerdictLevel.Suspect, LinkCheck.Check("https://203.0.113.7/setup.exe").Level);
        Assert.Equal(VerdictLevel.Suspect, LinkCheck.Check("https://bit.ly/3abcde").Level);
        Assert.Equal(VerdictLevel.Suspect, LinkCheck.Check("https://github.com.update-files.zip/setup").Level);
        Assert.Equal(VerdictLevel.Suspect, LinkCheck.Check("https://xn--stam-wqa.com/").Level);
        Assert.Equal(VerdictLevel.Suspect, LinkCheck.Check("https://example.com/files/photo.jpg.exe").Level);
    }

    public static void ProgramDownloadIsInformationOnly()
    {
        var v = LinkCheck.Check("https://obsproject.com/downloads/OBS-Studio-Installer.exe");
        Assert.Equal(VerdictLevel.Cleared, v.Level);
        Assert.True(v.Findings.Any(f => f.Check == Check.FileType), "program download noted");
    }

    public static void OfficialSubdomainsAreNotLookalikes()
    {
        Assert.Null(LinkCheck.LookalikeOf("steamcommunity.com"));
        Assert.Null(LinkCheck.LookalikeOf("nvidia.com"));
        Assert.Null(LinkCheck.LookalikeOf("example.com"));
        Assert.Null(LinkCheck.LookalikeOf("steamboat.com"), "steamboat is not steam: \"steam\" alone matches only as a typo of official names");
    }

    public static void RegisteredDomain()
    {
        Assert.Equal("example.co.uk", Domains.Registered("www.shop.example.co.uk"));
        Assert.Equal("example.com", Domains.Registered("a.b.example.com"));
        Assert.Equal(1, Domains.EditDistance("dlscord", "discord"));
    }

    public static void EmptyInput()
    {
        Assert.Equal(VerdictLevel.NotChecked, LinkCheck.Check("   ").Level);
    }

    public static void RulesLoadFromData()
    {
        var rules = EagleEye.Core.Links.LinkRules.BuiltIn;
        Assert.True(rules.Brands.ContainsKey("steam"), "brand list");
        Assert.True(rules.Shorteners.Contains("bit.ly"), "shorteners");
        Assert.True(rules.RiskyEndings.Contains("zip"), "risky endings");
    }
}
