using OpenDFIR.Investigation.Enums;

namespace OpenDFIR.Investigation.Windows;

internal static class DiskInfoMapper
{
    public static DiskBusType MapBusType(ushort value)
    {
        return value switch
        {
            1 => DiskBusType.Sas,
            2 => DiskBusType.Sata,
            3 => DiskBusType.Sd,
            4 => DiskBusType.Mmc,
            5 => DiskBusType.Virtual,
            6 => DiskBusType.FileBackedVirtual,
            7 => DiskBusType.StorageSpaces,
            8 => DiskBusType.Nvme,
            9 => DiskBusType.Usb,
            10 => DiskBusType.Iscsi,
            _ => DiskBusType.Unknown
        };
    }

    public static DiskPartitionStyle MapPartitionStyle(
        ushort value)
    {
        return value switch
        {
            1 => DiskPartitionStyle.Mbr,
            2 => DiskPartitionStyle.Gpt,
            _ => DiskPartitionStyle.Raw
        };
    }

    public static DiskHealthStatus MapHealthStatus(
        ushort value)
    {
        return value switch
        {
            0 => DiskHealthStatus.Healthy,
            1 => DiskHealthStatus.Warning,
            2 => DiskHealthStatus.Unhealthy,
            _ => DiskHealthStatus.Unknown
        };
    }
}
