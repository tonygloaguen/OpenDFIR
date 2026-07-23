using OpenDFIR.Contracts.Models;
using OpenDFIR.Investigation.Models;

namespace OpenDFIR.ProviderHost.Models;

public sealed class ProviderRunRequest
{
    public required ProviderManifest Provider { get; init; }

    public required string PortableRoot { get; init; }

    public required string ExecutionsRoot { get; init; }

    public InvestigationContext? InvestigationContext { get; init; }

    public string? ProfileId { get; init; }

    public string? InputPath { get; init; }

    public IReadOnlyList<string> Arguments { get; init; } = [];

    public TimeSpan? Timeout { get; init; }

    public Dictionary<string, string> EnvironmentVariables { get; init; } = [];
}
