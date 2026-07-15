using OpenDFIR.Investigation.Windows;

var service = new WindowsDiskDiscoveryService();

var disks = await service.DiscoverAsync();

Console.WriteLine(
    $"Disques détectés : {disks.Count}");

Console.WriteLine();

foreach (var disk in disks)
{
    Console.WriteLine(
        $"Disque {disk.Number}");

    Console.WriteLine(
        $"  Nom            : {disk.FriendlyName}");

    Console.WriteLine(
        $"  Modèle         : {disk.Model}");

    Console.WriteLine(
        $"  Numéro série   : {disk.SerialNumber}");

    Console.WriteLine(
        $"  Bus            : {disk.BusType}");

    Console.WriteLine(
        $"  Taille         : {disk.SizeGigabytes} Go");

    Console.WriteLine(
        $"  Partition      : {disk.PartitionStyle}");

    Console.WriteLine(
        $"  Santé          : {disk.HealthStatus}");

    Console.WriteLine(
        $"  Système        : {disk.IsSystemDisk}");

    Console.WriteLine(
        $"  Démarrage      : {disk.IsBootDisk}");

    Console.WriteLine(
        $"  Lecture seule  : {disk.IsReadOnly}");

    Console.WriteLine(
        $"  Amovible       : {disk.IsRemovable}");

    Console.WriteLine();
}
