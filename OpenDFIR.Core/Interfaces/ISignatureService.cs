using OpenDFIR.Contracts.Models;

namespace OpenDFIR.Core.Interfaces;

public interface ISignatureService
{
    Task<SignatureValidationResult> ValidateAsync(
        string filePath,
        CancellationToken cancellationToken = default);
}
