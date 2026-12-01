using System.IO;

namespace EagleEye.App.Scanning;

internal static class FileAccess
{
    private const int ErrorVirusInfected = 225;
    private const int ErrorVirusDeleted = 226;

    /// <summary>True when Windows refused to open a file because the antivirus found it harmful.</summary>
    public static bool IsVirusBlock(IOException ex) => (ex.HResult & 0xFFFF) is ErrorVirusInfected or ErrorVirusDeleted;
}
