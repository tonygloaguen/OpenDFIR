using OpenDFIR.Contracts.Enums;
using OpenDFIR.Contracts.Models;

namespace OpenDFIR.App.ViewModels;

public sealed class ProviderItemViewModel
{
    public required ProviderManifest Manifest { get; init; }

    public required string Name { get; init; }

    public required string Version { get; init; }

    public required string Category { get; init; }

    public required string Platforms { get; init; }

    public required string Privileges { get; init; }

    public required string ExecutionMode { get; init; }

    public required string LaunchHint { get; init; }

    public required string Availability { get; init; }

    public required string Integrity { get; init; }

    public required string Signature { get; init; }

    public required string Executable { get; init; }

    public required string Details { get; init; }

    public bool IsReady { get; init; }

    public bool CanLaunchInteractively =>
        IsReady &&
        Manifest.ExecutionMode ==
            ProviderExecutionMode.Interactive;

    public bool CanRunCommandLine =>
        IsReady &&
        Manifest.ExecutionMode ==
            ProviderExecutionMode.CommandLine &&
        Manifest.ExecutionProfiles.Count > 0;

    public bool CanRun =>
        CanLaunchInteractively || CanRunCommandLine;

    public bool HasExecutionProfiles =>
        Manifest.ExecutionProfiles.Count > 0;

    public static string StateToText(ValidationState state) =>
        state switch
        {
            ValidationState.Ok => "OK",
            ValidationState.Warning => "Avertissement",
            ValidationState.Error => "Erreur",
            ValidationState.NotApplicable => "N/A",
            _ => "Inconnu"
        };
}
