namespace OpenDFIR.Contracts.Models;

public sealed class Artifact
{
    public required string Id { get; init; }

    public required string ProviderId { get; init; }

    public required string Type { get; init; }

    public required string FilePath { get; init; }

    public required string Sha256 { get; init; }

    public long SizeBytes { get; init; }

    public DateTimeOffset CreatedAt { get; init; }

    public Dictionary<string, string> Metadata { get; init; } = [];
}

