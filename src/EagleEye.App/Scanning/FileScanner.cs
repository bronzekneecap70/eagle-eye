using System.IO;
using System.Security.Cryptography;
using EagleEye.App.Services;
using EagleEye.Core.Scanning;

namespace EagleEye.App.Scanning;

/// <summary>Scans one file: reads it, takes its fingerprints, and runs every offline check. The file is never changed.</summary>
public static class FileScanner
{
    public enum Step { Reading, Antivirus, Done }

    /// <summary>In a folder scan, files bigger than this get no fingerprint (it would take minutes); every other check still runs.</summary>
    public const long FolderHashLimit = 300L * 1024 * 1024;

    /// <param name="antivirus">Null: scan this file with the antivirus. Otherwise the answer is already known (folder scan).</param>
    public static async Task<ScanFacts> ScanAsync(string path, IProgress<Step> progress, CancellationToken cancel, AntivirusFacts? antivirus = null)
    {
        var quick = antivirus is not null;
        var name = Path.GetFileName(path);
        var size = new System.IO.FileInfo(path).Length;
        Log.Info("scan", $"Start: {Path.GetExtension(path).ToLowerInvariant()} file, {size / 1024} KB");
        progress.Report(Step.Reading);

        ContentType content;
        (string Sha256, string Sha1, string Md5) hashes;
        try
        {
            (content, hashes) = await Task.Run(() => ReadAndHash(path, quick && size > FolderHashLimit, cancel), cancel);
        }
        catch (IOException ex) when (FileAccess.IsVirusBlock(ex))
        {
            Log.Info("scan", "Blocked by the antivirus");
            return new ScanFacts
            {
                FileName = name,
                Size = size,
                Content = ContentType.Unknown,
                Sha256 = "",
                Antivirus = new AntivirusFacts(AntivirusState.Blocked),
                Origin = Origin.Read(path),
            };
        }

        var signature = FileKinds.CanBeSigned(Path.GetExtension(path)) || content == ContentType.Program
            ? await Task.Run(() => Signature.Check(path), cancel)
            : SignatureFacts.NotChecked;
        var archive = content == ContentType.Zip ? await Task.Run(() => ArchiveReader.ReadZip(path), cancel) : null;

        progress.Report(Step.Antivirus);
        antivirus ??= await Antivirus.ScanAsync(path, size, cancel);

        progress.Report(Step.Done);
        return new ScanFacts
        {
            FileName = name,
            Size = size,
            Content = content,
            Sha256 = hashes.Sha256,
            Sha1 = hashes.Sha1,
            Md5 = hashes.Md5,
            Signature = signature,
            Antivirus = antivirus,
            Origin = Origin.Read(path),
            Archive = archive,
        };
    }

    /// <summary>Reads the file once: the first bytes tell the real type, and every byte goes into the fingerprints.</summary>
    private static (ContentType, (string, string, string)) ReadAndHash(string path, bool headOnly, CancellationToken cancel)
    {
        using var stream = new FileStream(path, FileMode.Open, System.IO.FileAccess.Read, FileShare.ReadWrite | FileShare.Delete,
            1 << 16, FileOptions.SequentialScan);
        using var sha256 = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        using var sha1 = IncrementalHash.CreateHash(HashAlgorithmName.SHA1);
        using var md5 = IncrementalHash.CreateHash(HashAlgorithmName.MD5);

        var head = new byte[FileSniffer.HeadLength];
        var headLength = 0;
        var buffer = new byte[1 << 20];
        int read;
        while ((read = stream.Read(buffer, 0, buffer.Length)) > 0)
        {
            cancel.ThrowIfCancellationRequested();
            if (headLength < head.Length)
            {
                var take = Math.Min(read, head.Length - headLength);
                Array.Copy(buffer, 0, head, headLength, take);
                headLength += take;
            }
            if (headOnly)
            {
                if (headLength >= head.Length) break;
                continue;
            }
            sha256.AppendData(buffer, 0, read);
            sha1.AppendData(buffer, 0, read);
            md5.AppendData(buffer, 0, read);
        }
        var content = FileSniffer.Detect(head.AsSpan(0, headLength));
        return headOnly ? (content, ("", "", "")) : (content, (Hex(sha256), Hex(sha1), Hex(md5)));
    }

    private static string Hex(IncrementalHash hash) => Convert.ToHexString(hash.GetHashAndReset()).ToLowerInvariant();
}
