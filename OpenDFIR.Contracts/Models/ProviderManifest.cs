using OpenDFIR.Contracts.Enums;

namespace OpenDFIR.Contracts.Models;

public sealed class ProviderManifest
{
    public required string Id { get; init; }

    public required string Name { get; init; }

    public required string Version { get; init; }

    public required ProviderCategory Category { get; init; }

    public required IReadOnlyList<SupportedPlatform> Platforms { get; init; }

    public bool RequiresAdministrator { get; init; }

    public ProviderExecutionMode ExecutionMode { get; init; } =
        ProviderExecutionMode.CommandLine;

    public Dictionary<string, string> EntryPoints { get; init; } = [];

    public IReadOnlyList<string> InputTypes { get; init; } = [];

    public IReadOnlyList<string> OutputTypes { get; init; } = [];

    public IReadOnlyList<ProviderExecutionProfile> ExecutionProfiles
        { get; init; } = [];

    public Dictionary<string, string> Sha256 { get; init; } = [];
}

