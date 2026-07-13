namespace OpenDFIR.Contracts.Models;

public sealed class ProviderExecutionResult
{
    public required string ProviderId { get; init; }

    public required DateTimeOffset StartedAt { get; init; }

    public required DateTimeOffset CompletedAt { get; init; }

    public required int ExitCode { get; init; }

    public required string StandardOutput { get; init; }

    public required string StandardError { get; init; }

    public IReadOnlyList<Artifact> Artifacts { get; init; } = [];

    public bool IsSuccess => ExitCode == 0;
}

