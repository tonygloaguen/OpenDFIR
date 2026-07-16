using OpenDFIR.Investigation.Export;
using OpenDFIR.Investigation.Models;
using OpenDFIR.Investigation.Windows;

Console.WriteLine("OpenDFIR Diagnostics");
Console.WriteLine("====================");
Console.WriteLine();

var context = new InvestigationContext
{
    Investigator = Environment.UserName,
    EvidenceDirectory = Path.Combine(
        Directory.GetCurrentDirectory(),
        "exports")
};

var diskService =
    new WindowsDiskDiscoveryService();

var volumeService =
    new WindowsVolumeDiscoveryService();

var partitionService =
    new WindowsPartitionDiscoveryService(
        volumeService);

var bitLockerService =
    new WindowsBitLockerDetectionService();

var disks =
    await diskService.DiscoverAsync();

foreach (PhysicalDisk disk in disks)
{
    IReadOnlyList<PartitionInfo> partitions =
        await partitionService.DiscoverAsync(
            disk.Number);

    foreach (PartitionInfo partition in partitions)
    {
        if (partition.Volume is not null)
        {
            partition.Volume.BitLocker =
                await bitLockerService.DetectAsync(
                    partition.Volume.DriveLetter);
        }

        disk.Partitions.Add(partition);
    }

    context.PhysicalDisks.Add(disk);
}

context.Metadata["diskCount"] =
    context.PhysicalDisks.Count;

context.Metadata["platform"] =
    "windows";

Console.WriteLine(
    $"Disques détectés : {context.PhysicalDisks.Count}");

foreach (PhysicalDisk disk in context.PhysicalDisks)
{
    Console.WriteLine();
    Console.WriteLine(
        $"DISQUE {disk.Number} — {disk.FriendlyName}");

    Console.WriteLine(
        $"  Bus        : {disk.BusType}");

    Console.WriteLine(
        $"  Taille     : {disk.SizeGigabytes} Go");

    Console.WriteLine(
        $"  Partitions : {disk.Partitions.Count}");

    foreach (PartitionInfo partition in disk.Partitions)
    {
        Console.WriteLine(
            $"    P{partition.Number} " +
            $"{partition.DriveLetter} " +
            $"{partition.SizeGigabytes} Go");

        if (partition.Volume?.BitLocker is not null)
        {
            Console.WriteLine(
                $"      BitLocker : " +
                $"{partition.Volume.BitLocker.IsEncrypted}");

            Console.WriteLine(
                $"      Chiffrement : " +
                $"{partition.Volume.BitLocker.EncryptionPercentage} %");
        }
    }
}

var exporter =
    new JsonInvestigationExporter();

string exportPath =
    await exporter.ExportAsync(
        context,
        context.EvidenceDirectory);

Console.WriteLine();
Console.WriteLine(
    $"Export JSON : {exportPath}");

