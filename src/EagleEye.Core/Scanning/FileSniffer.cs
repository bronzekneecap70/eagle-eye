namespace EagleEye.Core.Scanning;

/// <summary>What the first bytes of a file say it really is, whatever its name says.</summary>
public enum ContentType
{
    Unknown,
    Program,
    Shortcut,
    Zip,
    Rar,
    SevenZip,
    Cab,
    Gzip,
    DiskImage,
    Pdf,
    OfficeLegacy,
    Image,
    Text,
    Empty,
}

public static class FileSniffer
{
    /// <summary>Bytes to read from the start of a file. A disk image marks itself at byte 32 769.</summary>
    public const int HeadLength = 0x8006;

    public static ContentType Detect(ReadOnlySpan<byte> head)
    {
        if (head.IsEmpty) return ContentType.Empty;
        if (StartsWith(head, "MZ"u8)) return ContentType.Program;
        if (StartsWith(head, [0x4C, 0x00, 0x00, 0x00, 0x01, 0x14, 0x02, 0x00])) return ContentType.Shortcut;
        if (StartsWith(head, "PK\x03\x04"u8) || StartsWith(head, "PK\x05\x06"u8)) return ContentType.Zip;
        if (StartsWith(head, "Rar!\x1A\x07"u8)) return ContentType.Rar;
        if (StartsWith(head, [0x37, 0x7A, 0xBC, 0xAF, 0x27, 0x1C])) return ContentType.SevenZip;
        if (StartsWith(head, "MSCF"u8)) return ContentType.Cab;
        if (StartsWith(head, [0x1F, 0x8B])) return ContentType.Gzip;
        if (StartsWith(head, "%PDF"u8)) return ContentType.Pdf;
        if (StartsWith(head, [0xD0, 0xCF, 0x11, 0xE0, 0xA1, 0xB1, 0x1A, 0xE1])) return ContentType.OfficeLegacy;
        if (StartsWith(head, [0x89, 0x50, 0x4E, 0x47]) || StartsWith(head, [0xFF, 0xD8, 0xFF]) ||
            StartsWith(head, "GIF8"u8) || StartsWith(head, "BM"u8) && head.Length > 14 ||
            StartsWith(head, "RIFF"u8) && head.Length >= 12 && head.Slice(8, 4).SequenceEqual("WEBP"u8))
            return ContentType.Image;
        if (head.Length >= 0x8006 && head.Slice(0x8001, 5).SequenceEqual("CD001"u8)) return ContentType.DiskImage;
        if (StartsWith(head, "vhdxfile"u8)) return ContentType.DiskImage;
        return LooksLikeText(head) ? ContentType.Text : ContentType.Unknown;
    }

    private static bool StartsWith(ReadOnlySpan<byte> data, ReadOnlySpan<byte> prefix) =>
        data.Length >= prefix.Length && data[..prefix.Length].SequenceEqual(prefix);

    /// <summary>Plain text: no zero bytes and almost no control characters in the first 4 KB.</summary>
    private static bool LooksLikeText(ReadOnlySpan<byte> head)
    {
        var sample = head[..Math.Min(head.Length, 4096)];
        var control = 0;
        foreach (var b in sample)
        {
            if (b == 0) return false;
            if (b < 0x09 || b is > 0x0D and < 0x20) control++;
        }
        return control * 100 < sample.Length;
    }
}
