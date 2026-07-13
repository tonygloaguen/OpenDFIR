using OpenDFIR.Contracts.Models;

namespace OpenDFIR.Core.Interfaces;

public interface IProviderCatalog
{
    Task<ProviderCatalogResult> DiscoverAsync(
        string providersDirectory,
        CancellationToken cancellationToken = default);
}

