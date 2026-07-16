using Microsoft.Management.Infrastructure;
using OpenDFIR.Investigation.Interfaces;
using OpenDFIR.Investigation.Models;

namespace OpenDFIR.Investigation.Windows;

public sealed class WindowsBitLockerDetectionService :
    IBitLockerDetectionService
{
    private const string BitLockerNamespace =
        @"root\CIMV2\Security\MicrosoftVolumeEncryption";

    public Task<BitLockerInfo> DetectAsync(
        string driveLetter,
        CancellationToken cancellationToken = default)
    {
        if (!OperatingSystem.IsWindows())
        {
            throw new PlatformNotSupportedException(
                "La détection BitLocker nécessite Windows.");
        }

        string normalizedDriveLetter =
            NormalizeDriveLetter(driveLetter);

        if (string.IsNullOrWhiteSpace(normalizedDriveLetter))
        {
            return Task.FromResult(
                new BitLockerInfo
                {
                    IsSupported = false,
                    ErrorMessage =
                        "Lettre de lecteur absente ou invalide."
                });
        }

        return Task.Run(
            () => DetectInternal(
                normalizedDriveLetter,
                cancellationToken),
            cancellationToken);
    }

    private static BitLockerInfo DetectInternal(
        string driveLetter,
        CancellationToken cancellationToken)
    {
        try
        {
            cancellationToken.ThrowIfCancellationRequested();

            using CimSession session =
                CimSession.Create(null);

            string query =
                "SELECT * FROM Win32_EncryptableVolume " +
                $"WHERE DriveLetter = '{driveLetter}'";

            using CimInstance? volume = session
                .QueryInstances(
                    BitLockerNamespace,
                    "WQL",
                    query)
                .FirstOrDefault();

            if (volume is null)
            {
                return CreateUnencryptedResult();
            }

            CimMethodResult conversionResult =
                session.InvokeMethod(
                    BitLockerNamespace,
                    volume,
                    "GetConversionStatus",
                    null);

            EnsureMethodSucceeded(
                conversionResult,
                "GetConversionStatus");

            uint conversionStatus = GetOutputUInt32(
                conversionResult,
                "ConversionStatus");

            uint encryptionPercentage = GetOutputUInt32(
                conversionResult,
                "EncryptionPercentage");

            CimMethodResult protectionResult =
                session.InvokeMethod(
                    BitLockerNamespace,
                    volume,
                    "GetProtectionStatus",
                    null);

            EnsureMethodSucceeded(
                protectionResult,
                "GetProtectionStatus");

            uint protectionStatus = GetOutputUInt32(
                protectionResult,
                "ProtectionStatus");

            CimMethodResult lockResult =
                session.InvokeMethod(
                    BitLockerNamespace,
                    volume,
                    "GetLockStatus",
                    null);

            EnsureMethodSucceeded(
                lockResult,
                "GetLockStatus");

            uint lockStatus = GetOutputUInt32(
                lockResult,
                "LockStatus");

            CimMethodResult encryptionMethodResult =
                session.InvokeMethod(
                    BitLockerNamespace,
                    volume,
                    "GetEncryptionMethod",
                    null);

            EnsureMethodSucceeded(
                encryptionMethodResult,
                "GetEncryptionMethod");

            uint encryptionMethod = GetOutputUInt32(
                encryptionMethodResult,
                "EncryptionMethod");

            bool isEncrypted =
                conversionStatus != 0 ||
                encryptionPercentage > 0;

            return new BitLockerInfo
            {
                IsSupported = true,
                IsEncrypted = isEncrypted,

                ProtectionStatus =
                    MapProtectionStatus(protectionStatus),

                ConversionStatus =
                    MapConversionStatus(conversionStatus),

                LockStatus =
                    MapLockStatus(lockStatus),

                EncryptionMethod =
                    MapEncryptionMethod(encryptionMethod),

                EncryptionPercentage =
                    encryptionPercentage,

                PersistentVolumeId =
                    GetInstanceString(
                        volume,
                        "PersistentVolumeID")
            };
        }
        catch (Exception exception)
        {
            return new BitLockerInfo
            {
                IsSupported = false,
                ErrorMessage =
                    $"Erreur BitLocker pour {driveLetter} : " +
                    exception.Message
            };
        }
    }

    private static BitLockerInfo CreateUnencryptedResult()
    {
        return new BitLockerInfo
        {
            IsSupported = false,
            IsEncrypted = false,
            ProtectionStatus = "Protection désactivée",
            ConversionStatus = "Entièrement déchiffré",
            LockStatus = "Déverrouillé",
            EncryptionMethod = "Aucune",
            EncryptionPercentage = 0
        };
    }

    private static void EnsureMethodSucceeded(
        CimMethodResult result,
        string methodName)
    {
        uint returnValue = Convert.ToUInt32(
            result.ReturnValue?.Value ?? uint.MaxValue);

        if (returnValue != 0)
        {
            throw new InvalidOperationException(
                $"{methodName} a retourné le code " +
                $"0x{returnValue:X8}.");
        }
    }

    private static uint GetOutputUInt32(
        CimMethodResult result,
        string parameterName)
    {
        CimMethodParameter? parameter =
            result.OutParameters[parameterName];

        if (parameter?.Value is null)
        {
            throw new InvalidOperationException(
                $"La méthode CIM n'a pas retourné " +
                $"le paramètre {parameterName}.");
        }

        return Convert.ToUInt32(parameter.Value);
    }

    private static string GetInstanceString(
        CimInstance instance,
        string propertyName)
    {
        object? value = instance
            .CimInstanceProperties[propertyName]
            ?.Value;

        return Convert.ToString(value)?.Trim()
               ?? string.Empty;
    }

    private static string NormalizeDriveLetter(
        string value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return string.Empty;
        }

        string cleaned = value
            .Replace("\0", string.Empty)
            .Trim()
            .TrimEnd(':');

        if (cleaned.Length != 1 ||
            !char.IsLetter(cleaned[0]))
        {
            return string.Empty;
        }

        return $"{char.ToUpperInvariant(cleaned[0])}:";
    }

    private static string MapProtectionStatus(
        uint value)
    {
        return value switch
        {
            0 => "Protection désactivée",
            1 => "Protection activée",
            2 => "État inconnu",
            _ => $"Inconnu ({value})"
        };
    }

    private static string MapConversionStatus(
        uint value)
    {
        return value switch
        {
            0 => "Entièrement déchiffré",
            1 => "Entièrement chiffré",
            2 => "Chiffrement en cours",
            3 => "Déchiffrement en cours",
            4 => "Chiffrement suspendu",
            5 => "Déchiffrement suspendu",
            _ => $"Inconnu ({value})"
        };
    }

    private static string MapLockStatus(
        uint value)
    {
        return value switch
        {
            0 => "Déverrouillé",
            1 => "Verrouillé",
            _ => $"Inconnu ({value})"
        };
    }

    private static string MapEncryptionMethod(
        uint value)
    {
        return value switch
        {
            0 => "Aucune",
            1 => "AES 128 + Diffuser",
            2 => "AES 256 + Diffuser",
            3 => "AES 128",
            4 => "AES 256",
            5 => "Chiffrement matériel",
            6 => "XTS-AES 128",
            7 => "XTS-AES 256",
            _ => $"Inconnue ({value})"
        };
    }
}
