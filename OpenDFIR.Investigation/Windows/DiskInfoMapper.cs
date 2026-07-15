using OpenDFIR.Investigation.Enums;

namespace OpenDFIR.Investigation.Windows;

internal static class DiskInfoMapper
{
    public static DiskBusType MapBusType(ushort value)
    {
        return value switch
        {
            0 => DiskBusType.Unknown,
            1 => DiskBusType.Scsi,
            2 => DiskBusType.Atapi,
            3 => DiskBusType.Ata,
            4 => DiskBusType.Ieee1394,
            5 => DiskBusType.Ssa,
            6 => DiskBusType.FibreChannel,
            7 => DiskBusType.Usb,
            8 => DiskBusType.Raid,
            9 => DiskBusType.Iscsi,
            10 => DiskBusType.Sas,
            11 => DiskBusType.Sata,
            12 => DiskBusType.Sd,
            13 => DiskBusType.Mmc,
            14 => DiskBusType.Virtual,
            15 => DiskBusType.FileBackedVirtual,
            16 => DiskBusType.StorageSpaces,
            17 => DiskBusType.Nvme,
            18 => DiskBusType.StorageClassMemory,
            19 => DiskBusType.Ufs,
            20 => DiskBusType.NvmeOverFabrics,
            _ => DiskBusType.Unknown
        };
    }

    public static DiskPartitionStyle MapPartitionStyle(
        ushort value)
    {
        return value switch
        {
            0 => DiskPartitionStyle.Raw,
            1 => DiskPartitionStyle.Mbr,
            2 => DiskPartitionStyle.Gpt,
            _ => DiskPartitionStyle.Unknown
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
