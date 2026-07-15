namespace OpenDFIR.Investigation.Models;

public sealed class VolumeInfo
{
    public string DriveLetter { get; init; } = string.Empty;

    public string Path { get; init; } = string.Empty;

    public string Label { get; init; } = string.Empty;

    public string FileSystem { get; init; } = string.Empty;

    public ulong SizeBytes { get; init; }

    public ulong FreeBytes { get; init; }

    public string HealthStatus { get; init; } = string.Empty;

    public bool IsBitLocker { get; set; }

    public double SizeGigabytes =>
        Math.Round(SizeBytes / 1024d / 1024d / 1024d, 2);

    public double FreeGigabytes =>
        Math.Round(FreeBytes / 1024d / 1024d / 1024d, 2);
}
