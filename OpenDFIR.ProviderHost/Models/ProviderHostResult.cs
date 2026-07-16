using OpenDFIR.Contracts.Models;

namespace OpenDFIR.ProviderHost.Models;

public sealed class ProviderHostResult
{
    public required string ProviderId { get; init; }

    public required string ExecutablePath { get; init; }

    public required ProviderExecutionResult Execution { get; init; }

    public required TimeSpan Duration { get; init; }

    public bool IsSuccess => Execution.IsSuccess;
}
