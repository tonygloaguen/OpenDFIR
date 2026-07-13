using System.ComponentModel;
using System.Runtime.InteropServices;
using System.Security.Cryptography.X509Certificates;
using OpenDFIR.Contracts.Enums;
using OpenDFIR.Contracts.Models;
using OpenDFIR.Core.Interfaces;

namespace OpenDFIR.Infrastructure.Services;

public sealed class WindowsSignatureService : ISignatureService
{
    private static readonly Guid WinTrustActionGenericVerifyV2 =
        new("00AAC56B-CD44-11D0-8CC2-00C04FC295EE");

    private const uint ErrorSuccess = 0x00000000;
    private const uint TrustENoSignature = 0x800B0100;
    private const uint TrustEBadDigest = 0x80096010;

    public Task<SignatureValidationResult> ValidateAsync(
        string filePath,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        if (!OperatingSystem.IsWindows())
        {
            return Task.FromResult(
                new SignatureValidationResult
                {
                    Status = SignatureValidationStatus.NotApplicable,
                    Details = "Authenticode non applicable sur cette plateforme."
                });
        }

        if (!File.Exists(filePath))
        {
            return Task.FromResult(
                new SignatureValidationResult
                {
                    Status = SignatureValidationStatus.Error,
                    Details = $"Fichier introuvable : {filePath}"
                });
        }

        try
        {
            uint result = VerifyEmbeddedSignature(filePath);

            if (result == ErrorSuccess)
            {
                string signer = ReadSigner(filePath);

                return Task.FromResult(
                    new SignatureValidationResult
                    {
                        Status = SignatureValidationStatus.Valid,
                        Details = string.IsNullOrWhiteSpace(signer)
                            ? "Signature Authenticode valide."
                            : $"Signature Authenticode valide. Signataire : {signer}"
                    });
            }

            if (result == TrustENoSignature)
            {
                return Task.FromResult(
                    new SignatureValidationResult
                    {
                        Status = SignatureValidationStatus.NotSigned,
                        Details = "Le fichier ne possède pas de signature Authenticode."
                    });
            }

            if (result == TrustEBadDigest)
            {
                return Task.FromResult(
                    new SignatureValidationResult
                    {
                        Status = SignatureValidationStatus.Invalid,
                        Details = "Signature invalide : l’empreinte du fichier ne correspond pas."
                    });
            }

            return Task.FromResult(
                new SignatureValidationResult
                {
                    Status = SignatureValidationStatus.Invalid,
                    Details =
                        $"Signature non validée par Windows : 0x{result:X8} — " +
                        new Win32Exception(unchecked((int)result)).Message
                });
        }
        catch (Exception exception)
        {
            return Task.FromResult(
                new SignatureValidationResult
                {
                    Status = SignatureValidationStatus.Error,
                    Details = $"Erreur de vérification Authenticode : {exception.Message}"
                });
        }
    }

    private static uint VerifyEmbeddedSignature(string filePath)
    {
        var fileInfo = new WinTrustFileInfo(filePath);

        IntPtr fileInfoPointer = IntPtr.Zero;
        IntPtr trustDataPointer = IntPtr.Zero;

        try
        {
            fileInfoPointer = Marshal.AllocCoTaskMem(
                Marshal.SizeOf<WinTrustFileInfo>());

            Marshal.StructureToPtr(
                fileInfo,
                fileInfoPointer,
                false);

            var trustData = new WinTrustData(fileInfoPointer);

            trustDataPointer = Marshal.AllocCoTaskMem(
                Marshal.SizeOf<WinTrustData>());

            Marshal.StructureToPtr(
                trustData,
                trustDataPointer,
                false);

            Guid action = WinTrustActionGenericVerifyV2;

            return WinVerifyTrust(
                IntPtr.Zero,
                ref action,
                trustDataPointer);
        }
        finally
        {
            if (trustDataPointer != IntPtr.Zero)
            {
                Marshal.FreeCoTaskMem(trustDataPointer);
            }

            if (fileInfoPointer != IntPtr.Zero)
            {
                Marshal.DestroyStructure<WinTrustFileInfo>(
                    fileInfoPointer);

                Marshal.FreeCoTaskMem(fileInfoPointer);
            }
        }
    }

    private static string ReadSigner(string filePath)
    {
        try
        {
            using X509Certificate2 certificate =
                X509CertificateLoader.LoadCertificateFromFile(filePath);

            return certificate.Subject;
        }
        catch
        {
            return string.Empty;
        }
    }

    [DllImport(
        "wintrust.dll",
        ExactSpelling = true,
        SetLastError = true)]
    private static extern uint WinVerifyTrust(
        IntPtr windowHandle,
        ref Guid actionId,
        IntPtr trustData);

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    private sealed class WinTrustFileInfo
    {
        public uint StructSize =
            (uint)Marshal.SizeOf<WinTrustFileInfo>();

        [MarshalAs(UnmanagedType.LPWStr)]
        public string FilePath;

        public IntPtr FileHandle = IntPtr.Zero;
        public IntPtr KnownSubject = IntPtr.Zero;

        public WinTrustFileInfo(string filePath)
        {
            FilePath = filePath;
        }
    }

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    private sealed class WinTrustData
    {
        public uint StructSize =
            (uint)Marshal.SizeOf<WinTrustData>();

        public IntPtr PolicyCallbackData = IntPtr.Zero;
        public IntPtr SipClientData = IntPtr.Zero;

        public uint UiChoice = 2;          // WTD_UI_NONE
        public uint RevocationChecks = 0;  // WTD_REVOKE_NONE
        public uint UnionChoice = 1;       // WTD_CHOICE_FILE

        public IntPtr FileInfo;

        public uint StateAction = 0;
        public IntPtr StateData = IntPtr.Zero;
        public IntPtr UrlReference = IntPtr.Zero;

        // Pas d’accès réseau obligatoire pour vérifier la signature.
        public uint ProviderFlags = 0x00001010;

        public uint UiContext = 0;

        public WinTrustData(IntPtr fileInfo)
        {
            FileInfo = fileInfo;
        }
    }
}