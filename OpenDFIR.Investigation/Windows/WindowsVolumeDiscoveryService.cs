using Microsoft.Management.Infrastructure;
using OpenDFIR.Investigation.Interfaces;
using OpenDFIR.Investigation.Models;

namespace OpenDFIR.Investigation.Windows;

public sealed class WindowsVolumeDiscoveryService :
    IVolumeDiscoveryService
{
    private const string StorageNamespace =
        @"root\Microsoft\Windows\Storage";

    public Task<IReadOnlyList<VolumeInfo>> DiscoverAsync(
        CancellationToken cancellationToken = default)
    {
        if (!OperatingSystem.IsWindows())
        {
            throw new PlatformNotSupportedException(
                "La découverte des volumes Windows nécessite Windows.");
        }

        return Task.Run<IReadOnlyList<VolumeInfo>>(
            () => DiscoverInternal(cancellationToken),
            cancellationToken);
    }

    private static IReadOnlyList<VolumeInfo> DiscoverInternal(
        CancellationToken cancellationToken)
    {
        List<VolumeInfo> volumes = [];

        using CimSession session = CimSession.Create(null);

        IEnumerable<CimInstance> instances =
            session.QueryInstances(
                StorageNamespace,
                "WQL",
                "SELECT * FROM MSFT_Volume");

        foreach (CimInstance instance in instances)
        {
            cancellationToken.ThrowIfCancellationRequested();

            volumes.Add(
                new VolumeInfo
                {
                    DriveLetter = NormalizeDriveLetter(
                        GetString(instance, "DriveLetter")),

                    Path = GetString(instance, "Path"),

                    Label = GetString(
                        instance,
                        "FileSystemLabel"),

                    FileSystem = GetString(
                        instance,
                        "FileSystem"),

                    SizeBytes = GetUInt64(
                        instance,
                        "Size"),

                    FreeBytes = GetUInt64(
                        instance,
                        "SizeRemaining"),

                    HealthStatus = DiskInfoMapper.MapHealthStatus(
                        GetUInt16(
                            instance,
                            "HealthStatus"))
                });
        }

        return volumes
            .OrderBy(volume => volume.DriveLetter)
            .ThenBy(volume => volume.Path)
            .ToArray();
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
        object? value = GetValue(instance, propertyName);

        return value is null
            ? 0UL
            : Convert.ToUInt64(value);
    }
}



