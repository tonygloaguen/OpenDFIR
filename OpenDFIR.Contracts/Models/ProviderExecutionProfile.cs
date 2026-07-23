using OpenDFIR.Contracts.Enums;

namespace OpenDFIR.Contracts.Models;

public sealed class ProviderExecutionProfile
{
    public required string Id { get; init; }

    public required string Name { get; init; }

    public string Description { get; init; } = string.Empty;

    public ProviderInputMode InputMode { get; init; } =
        ProviderInputMode.None;

    public IReadOnlyList<string> AllowedExtensions
        { get; init; } = [];

    public IReadOnlyList<string> Arguments { get; init; } = [];

    public int TimeoutSeconds { get; init; } = 300;

    public IReadOnlyList<string> OutputPatterns { get; init; } = [];
}
