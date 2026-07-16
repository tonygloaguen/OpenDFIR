using System.Diagnostics;
using OpenDFIR.Contracts.Models;
using OpenDFIR.Core.Interfaces;

namespace OpenDFIR.ProviderHost.Services;

public sealed class ProcessProviderRunner : IProviderRunner
{
    public async Task<ProviderExecutionResult> RunAsync(
        ProviderManifest provider,
        IReadOnlyList<string> arguments,
        string workingDirectory,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(provider);
        ArgumentNullException.ThrowIfNull(arguments);
        ArgumentException.ThrowIfNullOrWhiteSpace(workingDirectory);

        string platformKey = GetPlatformKey();

        if (!provider.EntryPoints.TryGetValue(
                platformKey,
                out string? executablePath) ||
            string.IsNullOrWhiteSpace(executablePath))
        {
            throw new InvalidOperationException(
                $"Le provider {provider.Id} ne possède pas " +
                $"de point d’entrée pour {platformKey}.");
        }

        if (!Path.IsPathRooted(executablePath))
        {
            executablePath = Path.GetFullPath(
                Path.Combine(
                    workingDirectory,
                    executablePath));
        }

        if (!File.Exists(executablePath))
        {
            throw new FileNotFoundException(
                "L’exécutable du provider est introuvable.",
                executablePath);
        }

        Directory.CreateDirectory(workingDirectory);

        var startInfo = new ProcessStartInfo
        {
            FileName = executablePath,
            WorkingDirectory = workingDirectory,
            UseShellExecute = false,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            CreateNoWindow = true
        };

        foreach (string argument in arguments)
        {
            startInfo.ArgumentList.Add(argument);
        }

        DateTimeOffset startedAt =
            DateTimeOffset.Now;

        using Process process = new()
        {
            StartInfo = startInfo,
            EnableRaisingEvents = true
        };

        if (!process.Start())
        {
            throw new InvalidOperationException(
                $"Impossible de démarrer le provider {provider.Id}.");
        }

        Task<string> standardOutputTask =
            process.StandardOutput.ReadToEndAsync(
                cancellationToken);

        Task<string> standardErrorTask =
            process.StandardError.ReadToEndAsync(
                cancellationToken);

        try
        {
            await process.WaitForExitAsync(
                cancellationToken);
        }
        catch (OperationCanceledException)
        {
            TryKillProcessTree(process);
            throw;
        }

        string standardOutput =
            await standardOutputTask;

        string standardError =
            await standardErrorTask;

        DateTimeOffset completedAt =
            DateTimeOffset.Now;

        return new ProviderExecutionResult
        {
            ProviderId = provider.Id,
            StartedAt = startedAt,
            CompletedAt = completedAt,
            ExitCode = process.ExitCode,
            StandardOutput = standardOutput,
            StandardError = standardError
        };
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
            "OpenDFIR Provider Host prend actuellement " +
            "en charge Windows et Linux.");
    }

    private static void TryKillProcessTree(
        Process process)
    {
        try
        {
            if (!process.HasExited)
            {
                process.Kill(
                    entireProcessTree: true);
            }
        }
        catch
        {
            // L’annulation initiale reste l’erreur principale.
        }
    }
}
