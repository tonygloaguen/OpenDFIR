using OpenDFIR.Investigation.Enums;

namespace OpenDFIR.Investigation.Windows;

internal static class DiskInfoMapper
{
    public static DiskBusType MapBusType(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return DiskBusType.Unknown;
        }

        return value.Trim().ToUpperInvariant() switch
        {
            "USB" => DiskBusType.Usb,
            "SATA" => DiskBusType.Sata,
            "NVME" => DiskBusType.Nvme,
            "SAS" => DiskBusType.Sas,
            "IDE" => DiskBusType.Ide,
            "SD" => DiskBusType.Sd,
            "MMC" => DiskBusType.Mmc,
            "VIRTUAL" => DiskBusType.Virtual,
            "FILE BACKED VIRTUAL" =>
                DiskBusType.FileBackedVirtual,
            "STORAGE SPACES" =>
                DiskBusType.StorageSpaces,
            "FIBRE CHANNEL" =>
                DiskBusType.FibreChannel,
            "ISCSI" => DiskBusType.Iscsi,
            _ => DiskBusType.Unknown
        };
    }

    public static DiskPartitionStyle MapPartitionStyle(
        string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return DiskPartitionStyle.Unknown;
        }

        return value.Trim().ToUpperInvariant() switch
        {
            "RAW" => DiskPartitionStyle.Raw,
            "MBR" => DiskPartitionStyle.Mbr,
            "GPT" => DiskPartitionStyle.Gpt,
            _ => DiskPartitionStyle.Unknown
        };
    }

    public static DiskHealthStatus MapHealthStatus(
        string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return DiskHealthStatus.Unknown;
        }

        return value.Trim().ToUpperInvariant() switch
        {
            "HEALTHY" => DiskHealthStatus.Healthy,
            "WARNING" => DiskHealthStatus.Warning,
            "UNHEALTHY" => DiskHealthStatus.Unhealthy,
            _ => DiskHealthStatus.Unknown
        };
    }
}
