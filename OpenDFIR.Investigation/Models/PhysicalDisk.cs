using OpenDFIR.Investigation.Enums;

namespace OpenDFIR.Investigation.Models;

public sealed class PhysicalDisk
{
    public int Number { get; init; }

    public string FriendlyName { get; init; } = string.Empty;

    public string Model { get; init; } = string.Empty;

    public string SerialNumber { get; init; } = string.Empty;

    public DiskBusType BusType { get; init; } =
        DiskBusType.Unknown;

    public ulong SizeBytes { get; init; }

    public DiskPartitionStyle PartitionStyle { get; init; } =
        DiskPartitionStyle.Unknown;

    public DiskHealthStatus HealthStatus { get; init; } =
        DiskHealthStatus.Unknown;

    public bool IsBootDisk { get; init; }

    public bool IsSystemDisk { get; init; }

    public bool IsReadOnly { get; init; }

    public bool IsRemovable { get; init; }

    public bool IsUsb =>
        BusType == DiskBusType.Usb;

    public bool IsBitLocker =>
        Partitions.Exists(
            partition =>
                partition.Volume?.IsBitLockerEncrypted == true);

    public List<PartitionInfo> Partitions { get; } = [];

    public double SizeGigabytes =>
        Math.Round(SizeBytes / 1024d / 1024d / 1024d, 2);
}

