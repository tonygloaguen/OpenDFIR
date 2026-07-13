namespace OpenDFIR.App.ViewModels;

public sealed class ProviderItemViewModel
{
    public required string Name { get; init; }

    public required string Version { get; init; }

    public required string Category { get; init; }

    public required string Platforms { get; init; }

    public required string Privileges { get; init; }
}

