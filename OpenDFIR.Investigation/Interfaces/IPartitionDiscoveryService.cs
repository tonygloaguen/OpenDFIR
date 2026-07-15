using OpenDFIR.Investigation.Models;

namespace OpenDFIR.Investigation.Interfaces;

public interface IPartitionDiscoveryService
{
    Task<IReadOnlyList<PartitionInfo>> DiscoverAsync(
        int diskNumber,
        CancellationToken cancellationToken = default);
}
