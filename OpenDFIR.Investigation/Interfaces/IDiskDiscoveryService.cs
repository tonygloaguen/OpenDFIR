using OpenDFIR.Investigation.Models;

namespace OpenDFIR.Investigation.Interfaces;

public interface IDiskDiscoveryService
{
    Task<IReadOnlyList<PhysicalDisk>> DiscoverAsync(
        CancellationToken cancellationToken = default);
}
