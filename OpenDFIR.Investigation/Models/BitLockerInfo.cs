namespace OpenDFIR.Investigation.Models;

public sealed class BitLockerInfo
{
    public bool IsSupported { get; init; }

    public bool IsEncrypted { get; init; }

    public string ProtectionStatus { get; init; } = string.Empty;

    public string ConversionStatus { get; init; } = string.Empty;

    public string LockStatus { get; init; } = string.Empty;

    public string EncryptionMethod { get; init; } = string.Empty;

    public uint EncryptionPercentage { get; init; }

    public string PersistentVolumeId { get; init; } = string.Empty;

    public string ErrorMessage { get; init; } = string.Empty;
}
