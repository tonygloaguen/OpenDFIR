using OpenDFIR.Investigation.Interfaces;
using OpenDFIR.Investigation.Models;

namespace OpenDFIR.Investigation.Windows;

public sealed class WindowsDiskDiscoveryService :
    IDiskDiscoveryService
{
    public Task<IReadOnlyList<PhysicalDisk>> DiscoverAsync(
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        throw new NotImplementedException(
            "La découverte CIM des disques sera implémentée à l’étape suivante.");
    }
}
