namespace EagleEye.Core.Scanning;

/// <summary>What Windows does with a file, judged by its extension.</summary>
public enum FileKind
{
    /// <summary>Runs code when it is opened: a program, an installer, a script or a shortcut.</summary>
    RunsCode,
    /// <summary>Holds other files: zip, rar, 7z, disk images.</summary>
    Container,
    /// <summary>A document, picture, sound or video.</summary>
    Document,
    Other,
}

public static class FileKinds
{
    private static readonly HashSet<string> RunsCodeExtensions = new(StringComparer.OrdinalIgnoreCase)
    {
        "exe", "scr", "com", "pif", "cpl", "msi", "msp", "msix", "msixbundle", "appx", "appxbundle", "appinstaller",
        "bat", "cmd", "ps1", "psm1", "vbs", "vbe", "js", "jse", "wsf", "wsh", "hta", "lnk", "url", "reg", "jar",
        "application", "gadget", "inf", "scf", "chm", "sys", "dll", "ocx", "drv", "xll", "msc", "settingcontent-ms",
    };

    /// <summary>Extensions that may hold Windows program code (the "MZ" header).</summary>
    private static readonly HashSet<string> ProgramCodeExtensions = new(StringComparer.OrdinalIgnoreCase)
    {
        "exe", "scr", "com", "pif", "cpl", "sys", "dll", "ocx", "drv", "efi", "mui", "ax", "xll", "node", "winmd", "tlb", "acm", "tsp",
    };

    private static readonly HashSet<string> ContainerExtensions = new(StringComparer.OrdinalIgnoreCase)
    {
        "zip", "rar", "7z", "cab", "gz", "tgz", "tar", "iso", "img", "vhd", "vhdx",
    };

    private static readonly HashSet<string> DocumentExtensions = new(StringComparer.OrdinalIgnoreCase)
    {
        "pdf", "doc", "docx", "docm", "xls", "xlsx", "xlsm", "ppt", "pptx", "pptm", "odt", "ods", "rtf", "txt", "csv",
        "jpg", "jpeg", "png", "gif", "bmp", "webp", "heic", "svg", "ico",
        "mp3", "wav", "flac", "ogg", "m4a", "mp4", "mkv", "avi", "mov", "wmv", "webm",
    };

    public static FileKind Of(string extension)
    {
        var ext = extension.TrimStart('.');
        if (RunsCodeExtensions.Contains(ext)) return FileKind.RunsCode;
        if (ContainerExtensions.Contains(ext)) return FileKind.Container;
        if (DocumentExtensions.Contains(ext)) return FileKind.Document;
        return FileKind.Other;
    }

    public static bool MayHoldProgramCode(string extension) => ProgramCodeExtensions.Contains(extension.TrimStart('.'));

    /// <summary>File types that Windows can check for a digital signature.</summary>
    public static bool CanBeSigned(string extension) =>
        extension.TrimStart('.').ToLowerInvariant() is "exe" or "dll" or "sys" or "scr" or "cpl" or "ocx" or "msi" or "msp"
            or "msix" or "appx" or "msixbundle" or "appxbundle" or "cab" or "ps1" or "psm1" or "vbs" or "js" or "cat";
}
