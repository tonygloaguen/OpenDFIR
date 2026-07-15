using OpenDFIR.Investigation.Windows;

Console.WriteLine("OpenDFIR Diagnostics");
Console.WriteLine("====================");
Console.WriteLine();

var diskService = new WindowsDiskDiscoveryService();

var volumeService =
    new WindowsVolumeDiscoveryService();

var partitionService =
    new WindowsPartitionDiscoveryService(
        volumeService);

var disks = await diskService.DiscoverAsync();

Console.WriteLine($"Disques détectés : {disks.Count}");
Console.WriteLine();

foreach (var disk in disks)
{
    Console.WriteLine(
        $"DISQUE {disk.Number} — {disk.FriendlyName}");

    Console.WriteLine(
        $"  Bus       : {disk.BusType}");

    Console.WriteLine(
        $"  Taille    : {disk.SizeGigabytes} Go");

    Console.WriteLine(
        $"  Style     : {disk.PartitionStyle}");

    Console.WriteLine(
        $"  Santé     : {disk.HealthStatus}");

    IReadOnlyList<OpenDFIR.Investigation.Models.PartitionInfo>
        partitions =
            await partitionService.DiscoverAsync(
                disk.Number);

    Console.WriteLine(
        $"  Partitions: {partitions.Count}");

    foreach (var partition in partitions)
    {
        Console.WriteLine();
        Console.WriteLine(
            $"    Partition {partition.Number}");

        Console.WriteLine(
            $"      Taille      : {partition.SizeGigabytes} Go");

        Console.WriteLine(
            $"      Type        : {partition.Type}");

        Console.WriteLine(
            $"      Lettre      : {partition.DriveLetter}");

        Console.WriteLine(
            $"      Boot        : {partition.IsBoot}");

        Console.WriteLine(
            $"      Système     : {partition.IsSystem}");

        Console.WriteLine(
            $"      Cachée      : {partition.IsHidden}");

        if (partition.Volume is not null)
        {
            Console.WriteLine(
                $"      Label       : {partition.Volume.Label}");

            Console.WriteLine(
                $"      Fichier sys.: {partition.Volume.FileSystem}");

            Console.WriteLine(
                $"      Libre       : {partition.Volume.FreeGigabytes} Go");
        }
        else
        {
            Console.WriteLine(
                "      Volume      : non associé ou sans lettre");
        }
    }

    Console.WriteLine();
    Console.WriteLine(
        new string('-', 70));
    Console.WriteLine();
}
