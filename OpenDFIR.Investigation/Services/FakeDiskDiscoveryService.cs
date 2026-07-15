using OpenDFIR.Investigation.Interfaces;
using OpenDFIR.Investigation.Models;

namespace OpenDFIR.Investigation.Services;

public sealed class FakeDiskDiscoveryService : IDiskDiscoveryService
{
    public Task<IReadOnlyList<PhysicalDisk>> DiscoverAsync(
        CancellationToken cancellationToken = default)
    {
        IReadOnlyList<PhysicalDisk> disks = [];

        return Task.FromResult(disks);
    }
}
