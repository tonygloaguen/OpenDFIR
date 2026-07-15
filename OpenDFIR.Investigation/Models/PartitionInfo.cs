namespace OpenDFIR.Investigation.Models;

public sealed class PartitionInfo
{
    public uint Number { get; init; }

    public ulong OffsetBytes { get; init; }

    public ulong SizeBytes { get; init; }

    public Guid? Guid { get; init; }

    public string Type { get; init; } = string.Empty;

    public string DriveLetter { get; init; } = string.Empty;

    public bool IsBoot { get; init; }

    public bool IsSystem { get; init; }

    public bool IsHidden { get; init; }

    public VolumeInfo? Volume { get; set; }

    public double SizeGigabytes =>
        Math.Round(SizeBytes / 1024d / 1024d / 1024d, 2);
}
