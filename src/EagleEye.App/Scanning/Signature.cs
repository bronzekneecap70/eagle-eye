using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using EagleEye.App.Services;
using EagleEye.Core.Scanning;

namespace EagleEye.App.Scanning;

/// <summary>
/// Checks a file's digital signature with Windows (WinVerifyTrust). Offline: no revocation check and no downloads,
/// so the check never goes online.
/// </summary>
public static class Signature
{
    private static readonly Guid GenericVerifyV2 = new("00AAC56B-CD44-11d0-8CC2-00C04FC295EE");

    private const uint UiNone = 2;
    private const uint RevokeNone = 0;
    private const uint ChoiceFile = 1;
    private const uint ActionVerify = 1;
    private const uint ActionClose = 2;
    private const uint RevocationCheckNone = 0x10;
    private const uint CacheOnlyUrlRetrieval = 0x1000;

    private const uint TrustNoSignature = 0x800B0100;
    private const uint TrustSubjectFormUnknown = 0x800B0003;
    private const uint TrustProviderUnknown = 0x800B0001;

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    private struct FileInfo
    {
        public uint StructSize;
        public IntPtr FilePath;
        public IntPtr FileHandle;
        public IntPtr KnownSubject;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct TrustData
    {
        public uint StructSize;
        public IntPtr PolicyCallbackData;
        public IntPtr SipClientData;
        public uint UiChoice;
        public uint RevocationChecks;
        public uint UnionChoice;
        public IntPtr File;
        public uint StateAction;
        public IntPtr StateData;
        public IntPtr UrlReference;
        public uint ProviderFlags;
        public uint UiContext;
        public IntPtr SignatureSettings;
    }

    [DllImport("wintrust.dll", ExactSpelling = true, SetLastError = false, CharSet = CharSet.Unicode)]
    private static extern uint WinVerifyTrust(IntPtr window, [MarshalAs(UnmanagedType.LPStruct)] Guid action, ref TrustData data);

    public static SignatureFacts Check(string path)
    {
        var pathPtr = Marshal.StringToCoTaskMemUni(path);
        var fileInfo = new FileInfo { StructSize = (uint)Marshal.SizeOf<FileInfo>(), FilePath = pathPtr };
        var filePtr = Marshal.AllocCoTaskMem(Marshal.SizeOf<FileInfo>());
        Marshal.StructureToPtr(fileInfo, filePtr, false);
        var data = new TrustData
        {
            StructSize = (uint)Marshal.SizeOf<TrustData>(),
            UiChoice = UiNone,
            RevocationChecks = RevokeNone,
            UnionChoice = ChoiceFile,
            File = filePtr,
            StateAction = ActionVerify,
            ProviderFlags = RevocationCheckNone | CacheOnlyUrlRetrieval,
        };
        try
        {
            var result = WinVerifyTrust(IntPtr.Zero, GenericVerifyV2, ref data);
            Log.Info("signature", $"WinVerifyTrust 0x{result:X8}");
            return result switch
            {
                0 => new SignatureFacts(SignatureState.Valid, SignerName(path)),
                TrustNoSignature or TrustSubjectFormUnknown or TrustProviderUnknown => new SignatureFacts(SignatureState.Unsigned),
                _ => new SignatureFacts(SignatureState.Broken, SignerName(path)),
            };
        }
        catch (DllNotFoundException)
        {
            return SignatureFacts.NotChecked;
        }
        finally
        {
            data.StateAction = ActionClose;
            WinVerifyTrust(IntPtr.Zero, GenericVerifyV2, ref data);
            Marshal.FreeCoTaskMem(filePtr);
            Marshal.FreeCoTaskMem(pathPtr);
        }
    }

    private static string? SignerName(string path)
    {
        try
        {
#pragma warning disable SYSLIB0057 // The signed-file reader is the only built-in way to read an Authenticode signer.
            using var cert = new X509Certificate2(X509Certificate.CreateFromSignedFile(path));
#pragma warning restore SYSLIB0057
            var name = cert.GetNameInfo(X509NameType.SimpleName, false);
            return string.IsNullOrWhiteSpace(name) ? null : name;
        }
        catch (CryptographicException)
        {
            return null;
        }
    }
}
