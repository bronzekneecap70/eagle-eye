using EagleEye.Core.Updates;

namespace EagleEye.Core.Tests;

public static class UpdateTests
{
    private const string Sample = """
        {"tag_name":"v1.0.1","draft":false,"prerelease":false,"body":"Fixes\r\n- Faster folder scan\r\n- Fixed a crash\r\nThanks",
         "assets":[{"name":"EagleEye.zip","browser_download_url":"https://example.invalid/z","size":5,"digest":"sha256:00"},
                   {"name":"EagleEye.exe","browser_download_url":"https://example.invalid/e","size":70000000,
                    "digest":"sha256:ABCDEFABCDEFABCDEFABCDEFABCDEFABCDEFABCDEFABCDEFABCDEFABCDEFABCD"}]}
        """;

    public static void ReadsTheExeAndItsChecksum()
    {
        var release = ReleaseInfo.Parse(Sample)!;
        Assert.Equal("1.0.1", release.Version);
        Assert.Equal("https://example.invalid/e", release.ExeUrl);
        Assert.Equal("abcdefabcdefabcdefabcdefabcdefabcdefabcdefabcdefabcdefabcdefabcd", release.Sha256);
        Assert.Equal(2, release.NoteLines().Count);
    }

    public static void ReleaseWithoutExeIsIgnored()
    {
        Assert.True(ReleaseInfo.Parse("""{"tag_name":"v1.0.1","assets":[]}""") is null, "no exe");
        Assert.True(ReleaseInfo.Parse("""{"tag_name":"v2.0.0","prerelease":true,"assets":[]}""") is null, "prerelease");
    }

    public static void ComparesVersions()
    {
        Assert.True(ReleaseInfo.IsNewer("1.0.1", "1.0.0"), "patch");
        Assert.True(ReleaseInfo.IsNewer("1.1", "1.0.9"), "minor");
        Assert.True(ReleaseInfo.IsNewer("1.0.0", "1.0.0-test"), "release after test");
        Assert.True(!ReleaseInfo.IsNewer("1.0.0", "1.0.0"), "same");
        Assert.True(!ReleaseInfo.IsNewer("0.9.0", "1.0.0"), "older");
        Assert.True(!ReleaseInfo.IsNewer("garbage", "1.0.0"), "bad text");
    }
}
