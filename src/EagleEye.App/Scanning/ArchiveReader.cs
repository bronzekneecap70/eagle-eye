using System.IO;
using System.IO.Compression;
using EagleEye.Core.Scanning;

namespace EagleEye.App.Scanning;

/// <summary>Reads the list of names inside a zip file. Nothing is unpacked.</summary>
public static class ArchiveReader
{
    private const int MaxEntries = 20_000;

    public static ArchiveFacts? ReadZip(string path)
    {
        try
        {
            using var zip = ZipFile.OpenRead(path);
            int files = 0, programs = 0, locked = 0;
            var tricks = new List<string>();
            foreach (var entry in zip.Entries.Take(MaxEntries))
            {
                if (entry.FullName.EndsWith('/')) continue;
                files++;
                if (FileKinds.Of(Path.GetExtension(entry.Name)) == FileKind.RunsCode) programs++;
                if (entry.IsEncrypted) locked++;
                if (tricks.Count < 3 && FileNameCheck.Find(entry.Name) is not null) tricks.Add(entry.Name);
            }
            return new ArchiveFacts(files, programs, locked, tricks);
        }
        catch (Exception ex) when (ex is InvalidDataException or IOException or UnauthorizedAccessException or NotSupportedException)
        {
            return null;
        }
    }
}
