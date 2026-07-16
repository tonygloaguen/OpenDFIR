using OpenDFIR.Investigation.Enums;

namespace OpenDFIR.Investigation.Models;

public sealed class VolumeInfo
{
    public string DriveLetter { get; init; } = string.Empty;

    public string Path { get; init; } = string.Empty;

    public string Label { get; init; } = string.Empty;

    public string FileSystem { get; init; } = string.Empty;

    public ulong SizeBytes { get; init; }

    public ulong FreeBytes { get; init; }

    public DiskHealthStatus HealthStatus { get; init; } =
        DiskHealthStatus.Unknown;

    public BitLockerInfo? BitLocker { get; set; }

    public bool IsBitLockerEncrypted =>
        BitLocker?.IsEncrypted == true;

    public double SizeGigabytes =>
        Math.Round(SizeBytes / 1024d / 1024d / 1024d, 2);

    public double FreeGigabytes =>
        Math.Round(FreeBytes / 1024d / 1024d / 1024d, 2);
}
