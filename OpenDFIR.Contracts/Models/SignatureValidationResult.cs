using OpenDFIR.Contracts.Enums;

namespace OpenDFIR.Contracts.Models;

public sealed class SignatureValidationResult
{
    public required SignatureValidationStatus Status { get; init; }

    public required string Details { get; init; }

    public bool IsValid => Status == SignatureValidationStatus.Valid;
}
