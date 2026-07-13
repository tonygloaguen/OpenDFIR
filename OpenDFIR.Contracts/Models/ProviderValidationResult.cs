using OpenDFIR.Contracts.Enums;

namespace OpenDFIR.Contracts.Models;

public sealed class ProviderValidationResult
{
    public required ProviderManifest Provider { get; init; }

    public required string ExecutablePath { get; init; }

    public required ValidationState PlatformState { get; init; }

    public required ValidationState FileState { get; init; }

    public required ValidationState HashState { get; init; }

    public required ValidationState SignatureState { get; init; }

    public required ValidationState PrivilegeState { get; init; }

    public IReadOnlyList<string> Messages { get; init; } = [];

    public bool HasBlockingError =>
        PlatformState == ValidationState.Error ||
        FileState == ValidationState.Error ||
        HashState != ValidationState.Ok ||
        SignatureState == ValidationState.Error;

    public bool HasWarning =>
        SignatureState == ValidationState.Warning ||
        PrivilegeState == ValidationState.Warning;

    public bool IsReady => !HasBlockingError;

    public ValidationState OverallState =>
        HasBlockingError
            ? ValidationState.Error
            : HasWarning
                ? ValidationState.Warning
                : ValidationState.Ok;
}
