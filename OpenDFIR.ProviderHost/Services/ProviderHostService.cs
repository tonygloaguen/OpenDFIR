using System.Diagnostics;
using OpenDFIR.Contracts.Models;
using OpenDFIR.Core.Interfaces;
using OpenDFIR.ProviderHost.Exceptions;
using OpenDFIR.ProviderHost.Models;

namespace OpenDFIR.ProviderHost.Services;

public sealed class ProviderHostService
{
    private readonly IProviderRunner _providerRunner;

    public ProviderHostService(
        IProviderRunner providerRunner)
    {
        _providerRunner = providerRunner;
    }

    public async Task<ProviderHostResult> RunAsync(
        ProviderRunRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        string platformKey = GetPlatformKey();

        if (!request.Provider.Platforms.Any(
                platform =>
                    string.Equals(
                        platform.ToString(),
                        platformKey,
                        StringComparison.OrdinalIgnoreCase)))
        {
            throw new ProviderHostException(
                $"Le provider {request.Provider.Id} " +
                $"n’est pas compatible avec {platformKey}.");
        }

        if (!request.Provider.EntryPoints.TryGetValue(
                platformKey,
                out string? relativeEntryPoint) ||
            string.IsNullOrWhiteSpace(relativeEntryPoint))
        {
            throw new ProviderHostException(
                $"Point d’entrée {platformKey} absent pour " +
                $"{request.Provider.Id}.");
        }

        string executablePath = Path.GetFullPath(
            Path.Combine(
                request.PortableRoot,
                relativeEntryPoint));

        if (!File.Exists(executablePath))
        {
            throw new ProviderHostException(
                $"Exécutable introuvable : {executablePath}");
        }

        var executableManifest =
            CreateExecutableManifest(
                request.Provider,
                platformKey,
                executablePath);

        using var timeoutSource =
            CreateTimeoutSource(
                request.Timeout,
                cancellationToken);

        Stopwatch stopwatch =
            Stopwatch.StartNew();

        try
        {
            ProviderExecutionResult execution =
                await _providerRunner.RunAsync(
                    executableManifest,
                    request.Arguments,
                    request.WorkingDirectory,
                    timeoutSource.Token);

            stopwatch.Stop();

            return new ProviderHostResult
            {
                ProviderId = request.Provider.Id,
                ExecutablePath = executablePath,
                Execution = execution,
                Duration = stopwatch.Elapsed
            };
        }
        catch (OperationCanceledException exception)
            when (
                request.Timeout.HasValue &&
                !cancellationToken.IsCancellationRequested)
        {
            throw new ProviderHostException(
                $"Le provider {request.Provider.Id} a dépassé " +
                $"le délai de {request.Timeout.Value}.",
                exception);
        }
        catch (ProviderHostException)
        {
            throw;
        }
        catch (Exception exception)
        {
            throw new ProviderHostException(
                $"Échec du provider {request.Provider.Id}.",
                exception);
        }
    }

    private static ProviderManifest CreateExecutableManifest(
        ProviderManifest source,
        string platformKey,
        string executablePath)
    {
        return new ProviderManifest
        {
            Id = source.Id,
            Name = source.Name,
            Version = source.Version,
            Category = source.Category,
            Platforms = source.Platforms,
            RequiresAdministrator =
                source.RequiresAdministrator,
            EntryPoints = new Dictionary<string, string>
            {
                [platformKey] = executablePath
            },
            InputTypes = source.InputTypes,
            OutputTypes = source.OutputTypes,
            Sha256 = source.Sha256
        };
    }

    private static CancellationTokenSource CreateTimeoutSource(
        TimeSpan? timeout,
        CancellationToken cancellationToken)
    {
        var source =
            CancellationTokenSource.CreateLinkedTokenSource(
                cancellationToken);

        if (timeout.HasValue)
        {
            if (timeout.Value <= TimeSpan.Zero)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(timeout),
                    "Le timeout doit être positif.");
            }

            source.CancelAfter(
                timeout.Value);
        }

        return source;
    }

    private static string GetPlatformKey()
    {
        if (OperatingSystem.IsWindows())
        {
            return "windows";
        }

        if (OperatingSystem.IsLinux())
        {
            return "linux";
        }

        throw new PlatformNotSupportedException(
            "Plateforme non prise en charge.");
    }
}
