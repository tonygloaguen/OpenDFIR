using System.Diagnostics;
using System.Security.Cryptography;
using System.Text.Json;
using System.Text.Json.Serialization;
using OpenDFIR.Contracts.Enums;
using OpenDFIR.Contracts.Models;
using OpenDFIR.Core.Interfaces;
using OpenDFIR.ProviderHost.Exceptions;
using OpenDFIR.ProviderHost.Models;

namespace OpenDFIR.ProviderHost.Services;

public sealed class ProviderHostService
{
    private readonly IProviderRunner _providerRunner;

    private readonly JsonSerializerOptions _jsonOptions =
        new()
        {
            WriteIndented = true,
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
            DefaultIgnoreCondition =
                JsonIgnoreCondition.WhenWritingNull,
            Converters =
            {
                new JsonStringEnumConverter(
                    JsonNamingPolicy.CamelCase)
            }
        };

    public ProviderHostService(IProviderRunner providerRunner)
    {
        _providerRunner = providerRunner;
    }

    public async Task<ProviderHostResult> RunAsync(
        ProviderRunRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        string platformKey = GetPlatformKey();

        ProviderExecutionProfile? profile =
            ResolveProfile(request);

        ValidateProvider(request.Provider, platformKey);

        string executablePath = Path.GetFullPath(
            Path.Combine(
                request.PortableRoot,
                request.Provider.EntryPoints[platformKey]));

        if (!File.Exists(executablePath))
        {
            throw new ProviderHostException(
                $"Exécutable introuvable : {executablePath}");
        }

        string? inputPath = ResolveInputPath(
            profile,
            request.InputPath);

        Guid executionId = Guid.NewGuid();

        string executionDirectory = Path.Combine(
            request.ExecutionsRoot,
            request.Provider.Id,
            executionId.ToString("N"));

        Directory.CreateDirectory(executionDirectory);

        Directory.CreateDirectory(
            Path.Combine(executionDirectory, "temp"));

        string resultsDirectory =
            Path.Combine(executionDirectory, "results");

        Directory.CreateDirectory(resultsDirectory);

        string contextPath =
            Path.Combine(executionDirectory, "context.json");

        if (request.InvestigationContext is not null)
        {
            await WriteJsonAsync(
                contextPath,
                request.InvestigationContext,
                cancellationToken);
        }

        Dictionary<string, string> environment =
            new(request.EnvironmentVariables,
                StringComparer.OrdinalIgnoreCase)
            {
                ["OPENDFIR_PROVIDER_ID"] =
                    request.Provider.Id,

                ["OPENDFIR_EXECUTION_ID"] =
                    executionId.ToString("N"),

                ["OPENDFIR_OUTPUT_DIR"] =
                    executionDirectory,

                ["OPENDFIR_RESULTS_DIR"] =
                    resultsDirectory,

                ["OPENDFIR_PORTABLE_ROOT"] =
                    Path.GetFullPath(request.PortableRoot),

                ["OPENDFIR_TOOL_DIR"] =
                    Path.GetDirectoryName(executablePath)
                    ?? request.PortableRoot,

                ["OPENDFIR_MAPS_DIR"] =
                    Path.Combine(
                        Path.GetDirectoryName(executablePath)
                        ?? request.PortableRoot,
                        "Maps"),

                ["OPENDFIR_INPUT_PATH"] =
                    inputPath ?? string.Empty,

                ["OPENDFIR_CONTEXT"] =
                    request.InvestigationContext is null
                        ? string.Empty
                        : contextPath
            };

        IReadOnlyList<string> expandedArguments =
            ExpandArguments(
                profile?.Arguments ?? request.Arguments,
                environment);

        ProviderManifest executableManifest =
            CreateExecutableManifest(
                request.Provider,
                platformKey,
                executablePath);

        TimeSpan? effectiveTimeout =
            request.Timeout ??
            (profile is null
                ? null
                : TimeSpan.FromSeconds(
                    profile.TimeoutSeconds));

        DateTimeOffset hostStartedAt = DateTimeOffset.Now;

        await PersistStartedAsync(
            executionId,
            request.Provider.Id,
            executablePath,
            executionDirectory,
            request.ProfileId,
            inputPath,
            expandedArguments,
            hostStartedAt,
            cancellationToken);

        using CancellationTokenSource timeoutSource =
            CreateTimeoutSource(
                effectiveTimeout,
                cancellationToken);

        Stopwatch stopwatch = Stopwatch.StartNew();

        try
        {
            ProviderExecutionResult rawExecution =
                await _providerRunner.RunAsync(
                    executableManifest,
                    expandedArguments,
                    executionDirectory,
                    environment,
                    timeoutSource.Token);

            IReadOnlyList<Artifact> artifacts =
                await CollectArtifactsAsync(
                    request.Provider.Id,
                    executionDirectory,
                    cancellationToken);

            var execution = new ProviderExecutionResult
            {
                ProviderId = rawExecution.ProviderId,
                StartedAt = rawExecution.StartedAt,
                CompletedAt = rawExecution.CompletedAt,
                ExitCode = rawExecution.ExitCode,
                StandardOutput = rawExecution.StandardOutput,
                StandardError = rawExecution.StandardError,
                Artifacts = artifacts
            };

            stopwatch.Stop();

            var result = new ProviderHostResult
            {
                ExecutionId = executionId,
                ProviderId = request.Provider.Id,
                ExecutablePath = executablePath,
                ExecutionDirectory = executionDirectory,
                ProfileId = request.ProfileId,
                InputPath = inputPath,
                Arguments = expandedArguments,
                Execution = execution,
                Duration = stopwatch.Elapsed
            };

            await PersistResultAsync(
                result,
                CancellationToken.None);

            return result;
        }
        catch (OperationCanceledException exception)
            when (
                effectiveTimeout.HasValue &&
                !cancellationToken.IsCancellationRequested)
        {
            stopwatch.Stop();

            await TryPersistFailureAsync(
                executionId,
                request.Provider.Id,
                executablePath,
                executionDirectory,
                request.ProfileId,
                inputPath,
                expandedArguments,
                hostStartedAt,
                stopwatch.Elapsed,
                "timedOut",
                exception);

            throw new ProviderHostException(
                $"Le provider {request.Provider.Id} a dépassé " +
                $"le délai de {effectiveTimeout.Value}.",
                exception);
        }
        catch (OperationCanceledException exception)
        {
            stopwatch.Stop();

            await TryPersistFailureAsync(
                executionId,
                request.Provider.Id,
                executablePath,
                executionDirectory,
                request.ProfileId,
                inputPath,
                expandedArguments,
                hostStartedAt,
                stopwatch.Elapsed,
                "cancelled",
                exception);

            throw new ProviderHostException(
                $"Le provider {request.Provider.Id} a été annulé.",
                exception);
        }
        catch (ProviderHostException exception)
        {
            stopwatch.Stop();

            await TryPersistFailureAsync(
                executionId,
                request.Provider.Id,
                executablePath,
                executionDirectory,
                request.ProfileId,
                inputPath,
                expandedArguments,
                hostStartedAt,
                stopwatch.Elapsed,
                "failed",
                exception);

            throw;
        }
        catch (Exception exception)
        {
            stopwatch.Stop();

            await TryPersistFailureAsync(
                executionId,
                request.Provider.Id,
                executablePath,
                executionDirectory,
                request.ProfileId,
                inputPath,
                expandedArguments,
                hostStartedAt,
                stopwatch.Elapsed,
                "failed",
                exception);

            throw new ProviderHostException(
                $"Échec du provider {request.Provider.Id}.",
                exception);
        }
    }

    private async Task PersistStartedAsync(
        Guid executionId,
        string providerId,
        string executablePath,
        string executionDirectory,
        string? profileId,
        string? inputPath,
        IReadOnlyList<string> arguments,
        DateTimeOffset startedAt,
        CancellationToken cancellationToken)
    {
        await File.WriteAllTextAsync(
            Path.Combine(executionDirectory, "stdout.log"),
            string.Empty,
            cancellationToken);

        await File.WriteAllTextAsync(
            Path.Combine(executionDirectory, "stderr.log"),
            string.Empty,
            cancellationToken);

        var executionRecord = new
        {
            ExecutionId = executionId,
            ProviderId = providerId,
            ExecutablePath = executablePath,
            ExecutionDirectory = executionDirectory,
            Status = "running",
            StartedAt = startedAt,
            ProfileId = profileId,
            InputPath = inputPath,
            Arguments = arguments
        };

        await WriteJsonAsync(
            Path.Combine(executionDirectory, "execution.json"),
            executionRecord,
            cancellationToken);
    }

    private async Task TryPersistFailureAsync(
        Guid executionId,
        string providerId,
        string executablePath,
        string executionDirectory,
        string? profileId,
        string? inputPath,
        IReadOnlyList<string> arguments,
        DateTimeOffset startedAt,
        TimeSpan duration,
        string status,
        Exception exception)
    {
        try
        {
            var executionRecord = new
            {
                ExecutionId = executionId,
                ProviderId = providerId,
                ExecutablePath = executablePath,
                ExecutionDirectory = executionDirectory,
                Duration = duration,
                IsSuccess = false,
                Status = status,
                StartedAt = startedAt,
                CompletedAt = DateTimeOffset.Now,
                ProfileId = profileId,
                InputPath = inputPath,
                Arguments = arguments,
                Error = exception.Message,
                ExceptionType = exception.GetType().FullName
            };

            await WriteJsonAsync(
                Path.Combine(executionDirectory, "execution.json"),
                executionRecord,
                CancellationToken.None);
        }
        catch
        {
            // L'erreur d'exécution initiale reste prioritaire.
        }
    }

    private async Task PersistResultAsync(
        ProviderHostResult result,
        CancellationToken cancellationToken)
    {
        await File.WriteAllTextAsync(
            Path.Combine(
                result.ExecutionDirectory,
                "stdout.log"),
            result.Execution.StandardOutput,
            cancellationToken);

        await File.WriteAllTextAsync(
            Path.Combine(
                result.ExecutionDirectory,
                "stderr.log"),
            result.Execution.StandardError,
            cancellationToken);

        var executionRecord = new
        {
            result.ExecutionId,
            result.ProviderId,
            result.ExecutablePath,
            result.ExecutionDirectory,
            result.Duration,
            result.IsSuccess,
            result.Execution.StartedAt,
            result.Execution.CompletedAt,
            result.Execution.ExitCode,
            Status = "completed",
            result.ProfileId,
            result.InputPath,
            result.Arguments,
            ArtifactCount = result.Execution.Artifacts.Count
        };

        await WriteJsonAsync(
            Path.Combine(
                result.ExecutionDirectory,
                "execution.json"),
            executionRecord,
            cancellationToken);

        await WriteJsonAsync(
            Path.Combine(
                result.ExecutionDirectory,
                "artifacts.json"),
            result.Execution.Artifacts,
            cancellationToken);
    }

    private async Task WriteJsonAsync<T>(
        string path,
        T value,
        CancellationToken cancellationToken)
    {
        await using FileStream stream = new(
            path,
            FileMode.Create,
            FileAccess.Write,
            FileShare.None,
            64 * 1024,
            useAsync: true);

        await JsonSerializer.SerializeAsync(
            stream,
            value,
            _jsonOptions,
            cancellationToken);
    }

    private static void ValidateProvider(
        ProviderManifest provider,
        string platformKey)
    {
        bool platformSupported =
            provider.Platforms.Any(
                platform =>
                    string.Equals(
                        platform.ToString(),
                        platformKey,
                        StringComparison.OrdinalIgnoreCase));

        if (!platformSupported)
        {
            throw new ProviderHostException(
                $"Le provider {provider.Id} n'est pas " +
                $"compatible avec {platformKey}.");
        }

        if (!provider.EntryPoints.TryGetValue(
                platformKey,
                out string? entryPoint) ||
            string.IsNullOrWhiteSpace(entryPoint))
        {
            throw new ProviderHostException(
                $"Point d'entrée {platformKey} absent.");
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
            ExecutionMode = source.ExecutionMode,
            EntryPoints = new Dictionary<string, string>
            {
                [platformKey] = executablePath
            },
            InputTypes = source.InputTypes,
            OutputTypes = source.OutputTypes,
            ExecutionProfiles = source.ExecutionProfiles,
            Sha256 = source.Sha256
        };
    }

    private static IReadOnlyList<string> ExpandArguments(
        IReadOnlyList<string> arguments,
        IReadOnlyDictionary<string, string> environment)
    {
        return arguments
            .Select(argument =>
            {
                string expanded = argument;

                foreach (var variable in environment)
                {
                    expanded = expanded.Replace(
                        $"{{{variable.Key}}}",
                        variable.Value,
                        StringComparison.OrdinalIgnoreCase);
                }

                return expanded;
            })
            .ToArray();
    }

    private static ProviderExecutionProfile? ResolveProfile(
        ProviderRunRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.ProfileId))
        {
            return null;
        }

        if (request.Arguments.Count > 0)
        {
            throw new ProviderHostException(
                "Un profil d'exécution ne peut pas être combiné " +
                "avec des arguments libres.");
        }

        ProviderExecutionProfile[] matches =
            request.Provider.ExecutionProfiles
                .Where(profile =>
                    string.Equals(
                        profile.Id,
                        request.ProfileId,
                        StringComparison.OrdinalIgnoreCase))
                .ToArray();

        if (matches.Length != 1)
        {
            throw new ProviderHostException(
                $"Profil {request.ProfileId} introuvable ou ambigu " +
                $"pour le provider {request.Provider.Id}.");
        }

        if (matches[0].TimeoutSeconds <= 0)
        {
            throw new ProviderHostException(
                $"Timeout invalide pour le profil {matches[0].Id}.");
        }

        return matches[0];
    }

    private static string? ResolveInputPath(
        ProviderExecutionProfile? profile,
        string? requestedInputPath)
    {
        ProviderInputMode inputMode =
            profile?.InputMode ?? ProviderInputMode.None;

        if (inputMode == ProviderInputMode.None)
        {
            if (!string.IsNullOrWhiteSpace(requestedInputPath))
            {
                throw new ProviderHostException(
                    "Le profil sélectionné n'accepte pas de source.");
            }

            return null;
        }

        if (string.IsNullOrWhiteSpace(requestedInputPath))
        {
            throw new ProviderHostException(
                $"Le profil {profile!.Id} exige une source " +
                $"{GetInputModeText(inputMode)}.");
        }

        string inputPath = Path.GetFullPath(
            requestedInputPath);

        if (inputMode == ProviderInputMode.File)
        {
            if (!File.Exists(inputPath))
            {
                throw new ProviderHostException(
                    $"Fichier source introuvable : {inputPath}");
            }

            if (profile!.AllowedExtensions.Count > 0 &&
                !profile.AllowedExtensions.Any(
                    extension =>
                        string.Equals(
                            NormalizeExtension(extension),
                            Path.GetExtension(inputPath),
                            StringComparison.OrdinalIgnoreCase)))
            {
                throw new ProviderHostException(
                    $"Extension de source non autorisée pour " +
                    $"{profile.Id} : {Path.GetExtension(inputPath)}");
            }
        }
        else if (!Directory.Exists(inputPath))
        {
            throw new ProviderHostException(
                $"Dossier source introuvable : {inputPath}");
        }

        return inputPath;
    }

    private static string NormalizeExtension(string extension)
    {
        string trimmed = extension.Trim();

        if (trimmed.StartsWith("*.", StringComparison.Ordinal))
        {
            return trimmed[1..];
        }

        return trimmed.StartsWith(".", StringComparison.Ordinal)
            ? trimmed
            : $".{trimmed}";
    }

    private static string GetInputModeText(
        ProviderInputMode inputMode) =>
        inputMode == ProviderInputMode.File
            ? "sous forme de fichier"
            : "sous forme de dossier";

    private static async Task<IReadOnlyList<Artifact>>
        CollectArtifactsAsync(
            string providerId,
            string executionDirectory,
            CancellationToken cancellationToken)
    {
        var artifacts = new List<Artifact>();

        foreach (string path in Directory.EnumerateFiles(
                     executionDirectory,
                     "*",
                     SearchOption.AllDirectories))
        {
            cancellationToken.ThrowIfCancellationRequested();

            string relativePath = Path.GetRelativePath(
                executionDirectory,
                path);

            if (string.Equals(
                    relativePath,
                    "context.json",
                    StringComparison.OrdinalIgnoreCase) ||
                string.Equals(
                    relativePath,
                    "stdout.log",
                    StringComparison.OrdinalIgnoreCase) ||
                string.Equals(
                    relativePath,
                    "stderr.log",
                    StringComparison.OrdinalIgnoreCase) ||
                string.Equals(
                    relativePath,
                    "execution.json",
                    StringComparison.OrdinalIgnoreCase) ||
                string.Equals(
                    relativePath,
                    "artifacts.json",
                    StringComparison.OrdinalIgnoreCase) ||
                relativePath.StartsWith(
                    $"temp{Path.DirectorySeparatorChar}",
                    StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            var file = new FileInfo(path);

            await using FileStream stream = new(
                path,
                FileMode.Open,
                FileAccess.Read,
                FileShare.Read,
                64 * 1024,
                useAsync: true);

            byte[] hash = await SHA256.HashDataAsync(
                stream,
                cancellationToken);

            artifacts.Add(
                new Artifact
                {
                    Id = Guid.NewGuid().ToString("N"),
                    ProviderId = providerId,
                    Type = GetArtifactType(file.Extension),
                    FilePath = path,
                    Sha256 = Convert.ToHexString(hash),
                    SizeBytes = file.Length,
                    CreatedAt = new DateTimeOffset(
                        file.CreationTimeUtc,
                        TimeSpan.Zero),
                    Metadata = new Dictionary<string, string>
                    {
                        ["relativePath"] = relativePath
                    }
                });
        }

        return artifacts;
    }

    private static string GetArtifactType(string extension) =>
        extension.ToLowerInvariant() switch
        {
            ".7z" or ".zip" => "archive",
            ".csv" => "csv",
            ".json" => "json",
            ".log" => "log",
            ".xml" => "xml",
            _ => "file"
        };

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

            source.CancelAfter(timeout.Value);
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
