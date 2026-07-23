using OpenDFIR.Contracts.Models;

namespace OpenDFIR.ProviderHost.Models;

public sealed class ProviderHostResult
{
    public required Guid ExecutionId { get; init; }

    public required string ProviderId { get; init; }

    public required string ExecutablePath { get; init; }

    public required string ExecutionDirectory { get; init; }

    public string? ProfileId { get; init; }

    public string? InputPath { get; init; }

    public IReadOnlyList<string> Arguments { get; init; } = [];

    public required ProviderExecutionResult Execution { get; init; }

    public required TimeSpan Duration { get; init; }

    public bool IsSuccess => Execution.IsSuccess;
}
