namespace OpenDFIR.Contracts.Models;

public sealed class ProviderCatalogResult
{
    public IReadOnlyList<ProviderManifest> Providers { get; init; } = [];

    public IReadOnlyList<string> Errors { get; init; } = [];

    public bool IsSuccess => Errors.Count == 0;
}

