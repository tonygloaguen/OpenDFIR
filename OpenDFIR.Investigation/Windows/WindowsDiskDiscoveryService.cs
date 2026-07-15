using Microsoft.Management.Infrastructure;
using OpenDFIR.Investigation.Interfaces;
using OpenDFIR.Investigation.Models;

namespace OpenDFIR.Investigation.Windows;

public sealed class WindowsDiskDiscoveryService :
    IDiskDiscoveryService
{
    private const string StorageNamespace =
        @"root\Microsoft\Windows\Storage";

    public Task<IReadOnlyList<PhysicalDisk>> DiscoverAsync(
        CancellationToken cancellationToken = default)
    {
        if (!OperatingSystem.IsWindows())
        {
            throw new PlatformNotSupportedException(
                "La découverte CIM Windows est uniquement disponible sous Windows.");
        }

        return Task.Run<IReadOnlyList<PhysicalDisk>>(
            () => DiscoverInternal(cancellationToken),
            cancellationToken);
    }

    private static IReadOnlyList<PhysicalDisk> DiscoverInternal(
        CancellationToken cancellationToken)
    {
        List<PhysicalDisk> disks = [];

        using CimSession session =
            CimSession.Create(null);

        IEnumerable<CimInstance> instances =
            session.QueryInstances(
                StorageNamespace,
                "WQL",
                "SELECT * FROM MSFT_Disk");

        foreach (CimInstance instance in instances)
        {
            cancellationToken.ThrowIfCancellationRequested();

            disks.Add(MapDisk(instance));
        }

        return disks
            .OrderBy(disk => disk.Number)
            .ToArray();
    }

    private static PhysicalDisk MapDisk(
        CimInstance instance)
    {
        return new PhysicalDisk
        {
            Number = GetInt32(instance, "Number"),
            FriendlyName = GetString(
                instance,
                "FriendlyName"),
            Model = GetString(instance, "Model"),
            SerialNumber = GetString(
                instance,
                "SerialNumber"),
            BusType = DiskInfoMapper.MapBusType(
                GetUInt16(instance, "BusType")),
            SizeBytes = GetUInt64(instance, "Size"),
            PartitionStyle =
                DiskInfoMapper.MapPartitionStyle(
                    GetUInt16(
                        instance,
                        "PartitionStyle")),
            HealthStatus =
                DiskInfoMapper.MapHealthStatus(
                    GetUInt16(
                        instance,
                        "HealthStatus")),
            IsBootDisk = GetBoolean(
                instance,
                "IsBoot"),
            IsSystemDisk = GetBoolean(
                instance,
                "IsSystem"),
            IsReadOnly = GetBoolean(
                instance,
                "IsReadOnly"),
            IsRemovable = GetBoolean(
                instance,
                "IsRemovable")
        };
    }

    private static object? GetValue(
        CimInstance instance,
        string propertyName)
    {
        CimProperty? property =
            instance.CimInstanceProperties[
                propertyName];

        return property?.Value;
    }

    private static string GetString(
        CimInstance instance,
        string propertyName)
    {
        return Convert.ToString(
                   GetValue(instance, propertyName))
               ?.Trim()
               ?? string.Empty;
    }

    private static bool GetBoolean(
        CimInstance instance,
        string propertyName)
    {
        object? value = GetValue(
            instance,
            propertyName);

        return value is not null &&
               Convert.ToBoolean(value);
    }

    private static int GetInt32(
        CimInstance instance,
        string propertyName)
    {
        object? value = GetValue(
            instance,
            propertyName);

        return value is null
            ? -1
            : Convert.ToInt32(value);
    }

    private static ushort GetUInt16(
        CimInstance instance,
        string propertyName)
    {
        object? value = GetValue(
            instance,
            propertyName);

        return value is null
            ? (ushort)0
            : Convert.ToUInt16(value);
    }

    private static ulong GetUInt64(
        CimInstance instance,
        string propertyName)
    {
        object? value = GetValue(
            instance,
            propertyName);

        return value is null
            ? 0UL
            : Convert.ToUInt64(value);
    }
}
