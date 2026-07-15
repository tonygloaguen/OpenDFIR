using Microsoft.Management.Infrastructure;
using OpenDFIR.Investigation.Interfaces;
using OpenDFIR.Investigation.Models;

namespace OpenDFIR.Investigation.Windows;

public sealed class WindowsPartitionDiscoveryService :
    IPartitionDiscoveryService
{
    private const string StorageNamespace =
        @"root\Microsoft\Windows\Storage";

    private readonly IVolumeDiscoveryService _volumeService;

    public WindowsPartitionDiscoveryService(
        IVolumeDiscoveryService volumeService)
    {
        _volumeService = volumeService;
    }

    public async Task<IReadOnlyList<PartitionInfo>> DiscoverAsync(
        int diskNumber,
        CancellationToken cancellationToken = default)
    {
        if (!OperatingSystem.IsWindows())
        {
            throw new PlatformNotSupportedException(
                "La découverte des partitions Windows nécessite Windows.");
        }

        IReadOnlyList<VolumeInfo> volumes =
            await _volumeService.DiscoverAsync(cancellationToken);

        return await Task.Run<IReadOnlyList<PartitionInfo>>(
            () => DiscoverInternal(
                diskNumber,
                volumes,
                cancellationToken),
            cancellationToken);
    }

    private static IReadOnlyList<PartitionInfo> DiscoverInternal(
        int diskNumber,
        IReadOnlyList<VolumeInfo> volumes,
        CancellationToken cancellationToken)
    {
        List<PartitionInfo> partitions = [];

        using CimSession session = CimSession.Create(null);

        string query =
            $"SELECT * FROM MSFT_Partition " +
            $"WHERE DiskNumber = {diskNumber}";

        IEnumerable<CimInstance> instances =
            session.QueryInstances(
                StorageNamespace,
                "WQL",
                query);

        foreach (CimInstance instance in instances)
        {
            cancellationToken.ThrowIfCancellationRequested();

            string driveLetter = NormalizeDriveLetter(
                GetString(instance, "DriveLetter"));

            VolumeInfo? volume = volumes.FirstOrDefault(
                candidate =>
                    !string.IsNullOrWhiteSpace(driveLetter) &&
                    string.Equals(
                        candidate.DriveLetter,
                        driveLetter,
                        StringComparison.OrdinalIgnoreCase));

            partitions.Add(
                new PartitionInfo
                {
                    Number = GetUInt32(
                        instance,
                        "PartitionNumber"),

                    OffsetBytes = GetUInt64(
                        instance,
                        "Offset"),

                    SizeBytes = GetUInt64(
                        instance,
                        "Size"),

                    Guid = GetNullableGuid(
                        instance,
                        "Guid"),

                    Type = GetPartitionType(instance),

                    DriveLetter = driveLetter,

                    IsBoot = GetBoolean(
                        instance,
                        "IsBoot"),

                    IsSystem = GetBoolean(
                        instance,
                        "IsSystem"),

                    IsHidden = GetBoolean(
                        instance,
                        "IsHidden"),

                    Volume = volume
                });
        }

        return partitions
            .OrderBy(partition => partition.Number)
            .ToArray();
    }

    private static string GetPartitionType(CimInstance instance)
    {
        string gptType = GetString(instance, "GptType");

        if (!string.IsNullOrWhiteSpace(gptType))
        {
            return $"GPT {gptType}";
        }

        object? mbrType = GetValue(instance, "MbrType");

        return mbrType is null
            ? string.Empty
            : $"MBR 0x{Convert.ToByte(mbrType):X2}";
    }

    private static string NormalizeDriveLetter(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return string.Empty;
        }

        string cleaned = value
            .Replace("\0", string.Empty)
            .Trim()
            .TrimEnd(':');

        if (cleaned.Length != 1 ||
            !char.IsLetter(cleaned[0]))
        {
            return string.Empty;
        }

        return $"{char.ToUpperInvariant(cleaned[0])}:";
    }

    private static object? GetValue(
        CimInstance instance,
        string propertyName)
    {
        return instance
            .CimInstanceProperties[propertyName]
            ?.Value;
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
        object? value = GetValue(instance, propertyName);

        return value is not null &&
               Convert.ToBoolean(value);
    }

    private static uint GetUInt32(
        CimInstance instance,
        string propertyName)
    {
        object? value = GetValue(instance, propertyName);

        return value is null
            ? 0U
            : Convert.ToUInt32(value);
    }

    private static ulong GetUInt64(
        CimInstance instance,
        string propertyName)
    {
        object? value = GetValue(instance, propertyName);

        return value is null
            ? 0UL
            : Convert.ToUInt64(value);
    }

    private static Guid? GetNullableGuid(
        CimInstance instance,
        string propertyName)
    {
        string value = GetString(instance, propertyName);

        return Guid.TryParse(value, out Guid result)
            ? result
            : null;
    }
}


