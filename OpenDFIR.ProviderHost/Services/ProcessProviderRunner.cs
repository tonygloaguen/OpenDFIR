using System.Diagnostics;
using System.Text;
using OpenDFIR.Contracts.Models;
using OpenDFIR.Core.Interfaces;

namespace OpenDFIR.ProviderHost.Services;

public sealed class ProcessProviderRunner : IProviderRunner
{
    public async Task<ProviderExecutionResult> RunAsync(
        ProviderManifest provider,
        IReadOnlyList<string> arguments,
        string workingDirectory,
        IReadOnlyDictionary<string, string>? environmentVariables = null,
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
                $"Point d'entrée absent pour {platformKey}.");
        }

        if (!Path.IsPathRooted(executablePath))
        {
            executablePath = Path.GetFullPath(
                Path.Combine(workingDirectory, executablePath));
        }

        if (!File.Exists(executablePath))
        {
            throw new FileNotFoundException(
                "L'exécutable du provider est introuvable.",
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

        if (environmentVariables is not null)
        {
            foreach (var variable in environmentVariables)
            {
                startInfo.Environment[variable.Key] = variable.Value;
            }
        }

        DateTimeOffset startedAt = DateTimeOffset.Now;

        using Process process = new()
        {
            StartInfo = startInfo,
            EnableRaisingEvents = true
        };

        if (!process.Start())
        {
            throw new InvalidOperationException(
                $"Impossible de démarrer {provider.Id}.");
        }

        Task<string> stdoutTask = CaptureOutputAsync(
            process.StandardOutput,
            Path.Combine(workingDirectory, "stdout.log"));

        Task<string> stderrTask = CaptureOutputAsync(
            process.StandardError,
            Path.Combine(workingDirectory, "stderr.log"));

        try
        {
            await process.WaitForExitAsync(cancellationToken);
        }
        catch (OperationCanceledException)
        {
            TryKillProcessTree(process);
            await AwaitCaptureAfterCancellationAsync(
                stdoutTask,
                stderrTask);

            throw;
        }

        string stdout = await stdoutTask;
        string stderr = await stderrTask;

        return new ProviderExecutionResult
        {
            ProviderId = provider.Id,
            StartedAt = startedAt,
            CompletedAt = DateTimeOffset.Now,
            ExitCode = process.ExitCode,
            StandardOutput = stdout,
            StandardError = stderr
        };
    }

    private static async Task<string> CaptureOutputAsync(
        StreamReader reader,
        string logPath)
    {
        await using FileStream stream = new(
            logPath,
            FileMode.Create,
            FileAccess.Write,
            FileShare.Read,
            64 * 1024,
            useAsync: true);

        await using var writer = new StreamWriter(
            stream,
            new UTF8Encoding(encoderShouldEmitUTF8Identifier: false))
        {
            AutoFlush = true
        };

        var output = new StringBuilder();
        char[] buffer = new char[4096];

        while (true)
        {
            int count = await reader.ReadAsync(
                buffer.AsMemory(0, buffer.Length));

            if (count == 0)
            {
                break;
            }

            output.Append(buffer, 0, count);

            await writer.WriteAsync(
                buffer.AsMemory(0, count));
        }

        return output.ToString();
    }

    private static async Task AwaitCaptureAfterCancellationAsync(
        Task<string> stdoutTask,
        Task<string> stderrTask)
    {
        try
        {
            await Task.WhenAll(stdoutTask, stderrTask);
        }
        catch
        {
            // L'annulation du provider reste l'erreur principale.
        }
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
            "Seuls Windows et Linux sont pris en charge.");
    }

    private static void TryKillProcessTree(Process process)
    {
        try
        {
            if (!process.HasExited)
            {
                process.Kill(entireProcessTree: true);
            }
        }
        catch
        {
            // L'annulation reste l'erreur principale.
        }
    }
}
