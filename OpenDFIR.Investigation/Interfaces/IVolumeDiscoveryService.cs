using OpenDFIR.Investigation.Models;

namespace OpenDFIR.Investigation.Interfaces;

public interface IVolumeDiscoveryService
{
    Task<IReadOnlyList<VolumeInfo>> DiscoverAsync(
        CancellationToken cancellationToken = default);
}
