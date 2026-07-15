namespace OpenDFIR.Investigation.Models;

public sealed class PhysicalDisk
{
    public int Number { get; init; }

    public string FriendlyName { get; init; } = string.Empty;

    public string Model { get; init; } = string.Empty;

    public string SerialNumber { get; init; } = string.Empty;

    public string BusType { get; init; } = string.Empty;

    public ulong SizeBytes { get; init; }

    public string PartitionStyle { get; init; } = string.Empty;

    public string HealthStatus { get; init; } = string.Empty;

    public bool IsBootDisk { get; init; }

    public bool IsSystemDisk { get; init; }

    public bool IsReadOnly { get; init; }

    public bool IsRemovable { get; init; }

    public bool IsUsb { get; init; }

    public bool IsBitLocker { get; set; }

    public List<PartitionInfo> Partitions { get; } = [];
}
