using System.Text;
using EagleEye.Core.Scanning;

namespace EagleEye.Core.Tests;

public static class FileCheckTests
{
    public static void SnifferReadsCommonHeaders()
    {
        Assert.Equal(ContentType.Program, FileSniffer.Detect("MZ\x90\0"u8));
        Assert.Equal(ContentType.Zip, FileSniffer.Detect("PK\x03\x04rest"u8));
        Assert.Equal(ContentType.Pdf, FileSniffer.Detect("%PDF-1.7"u8));
        Assert.Equal(ContentType.Image, FileSniffer.Detect(new byte[] { 0xFF, 0xD8, 0xFF, 0xE0 }));
        Assert.Equal(ContentType.Shortcut, FileSniffer.Detect(new byte[] { 0x4C, 0, 0, 0, 1, 0x14, 2, 0, 0 }));
        Assert.Equal(ContentType.Text, FileSniffer.Detect(Encoding.UTF8.GetBytes("@echo off\r\ndel *.*\r\n")));
        Assert.Equal(ContentType.Empty, FileSniffer.Detect(ReadOnlySpan<byte>.Empty));
        Assert.Equal(ContentType.Unknown, FileSniffer.Detect(new byte[] { 0, 1, 2, 3, 0, 0 }));
    }

    public static void SnifferFindsDiskImages()
    {
        var iso = new byte[FileSniffer.HeadLength];
        "CD001"u8.CopyTo(iso.AsSpan(0x8001));
        Assert.Equal(ContentType.DiskImage, FileSniffer.Detect(iso));
    }

    public static void DoubleExtensionIsFound()
    {
        var trick = FileNameCheck.Find("holiday photo.jpg.exe");
        Assert.Equal(NameTrickKind.DoubleExtension, trick?.Kind);
        Assert.Equal("holiday photo.jpg", trick?.ShownName);
    }

    public static void HonestNamesPass()
    {
        Assert.Null(FileNameCheck.Find("setup_game.exe"));
        Assert.Null(FileNameCheck.Find("report.final.pdf"));
        Assert.Null(FileNameCheck.Find("v1.2.0.exe"));
        Assert.Null(FileNameCheck.Find("README"));
    }

    public static void HiddenExtensionIsFound()
    {
        var trick = FileNameCheck.Find("invoice.pdf" + new string(' ', 40) + ".exe");
        Assert.Equal(NameTrickKind.HiddenExtension, trick?.Kind);
        Assert.Equal("invoice.pdf", trick?.ShownName);
    }

    public static void ReversedTextIsFound()
    {
        var name = "photo\u202Egpj.exe";
        var trick = FileNameCheck.Find(name);
        Assert.Equal(NameTrickKind.ReversedText, trick?.Kind);
        Assert.Equal("photogpj.exe", trick?.ShownName);
    }

    public static void KindsByExtension()
    {
        Assert.Equal(FileKind.RunsCode, FileKinds.Of(".EXE"));
        Assert.Equal(FileKind.RunsCode, FileKinds.Of("ps1"));
        Assert.Equal(FileKind.Container, FileKinds.Of("iso"));
        Assert.Equal(FileKind.Document, FileKinds.Of("pdf"));
        Assert.Equal(FileKind.Other, FileKinds.Of("blend"));
        Assert.True(FileKinds.CanBeSigned("msi"), "msi can be signed");
        Assert.True(!FileKinds.CanBeSigned("pdf"), "pdf cannot be signed");
    }
}
