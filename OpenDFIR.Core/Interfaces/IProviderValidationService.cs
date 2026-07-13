using OpenDFIR.Contracts.Models;

namespace OpenDFIR.Core.Interfaces;

public interface IProviderValidationService
{
    Task<ProviderValidationResult> ValidateAsync(
        ProviderManifest provider,
        string portableRoot,
        CancellationToken cancellationToken = default);
}
