using OpenDFIR.Core.Models;

namespace OpenDFIR.Core.Interfaces;

public interface IProviderCatalog
{
    Task<IReadOnlyList<ProviderManifest>> DiscoverAsync(
        string providersDirectory,
        CancellationToken cancellationToken = default);
}
