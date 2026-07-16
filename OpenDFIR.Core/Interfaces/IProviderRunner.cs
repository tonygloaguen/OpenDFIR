using OpenDFIR.Contracts.Models;

namespace OpenDFIR.Core.Interfaces;

public interface IProviderRunner
{
    Task<ProviderExecutionResult> RunAsync(
        ProviderManifest provider,
        IReadOnlyList<string> arguments,
        string workingDirectory,
        IReadOnlyDictionary<string, string>? environmentVariables = null,
        CancellationToken cancellationToken = default);
}
