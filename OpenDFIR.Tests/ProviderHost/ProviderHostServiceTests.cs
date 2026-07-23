using System.Text.Json;
using OpenDFIR.Contracts.Enums;
using OpenDFIR.Contracts.Models;
using OpenDFIR.Core.Interfaces;
using OpenDFIR.ProviderHost.Exceptions;
using OpenDFIR.ProviderHost.Models;
using OpenDFIR.ProviderHost.Services;

namespace OpenDFIR.Tests.ProviderHost;

public sealed class ProviderHostServiceTests
{
    [Fact]
    public async Task RunAsync_ReturnsSuccessfulResult()
    {
        string temporaryDirectory =
            CreateTemporaryDirectory();

        try
        {
            string executablePath =
                CreateFakeExecutable(
                    temporaryDirectory);

            ProviderManifest provider =
                CreateProvider(executablePath);

            var runner =
                new FakeProviderRunner();

            var host =
                new ProviderHostService(runner);

            var request =
                new ProviderRunRequest
                {
                    Provider = provider,
                    PortableRoot = temporaryDirectory,
                    ExecutionsRoot = temporaryDirectory,
                    ProfileId = "test-profile"
                };

            ProviderHostResult result =
                await host.RunAsync(request);

            Assert.True(result.IsSuccess);

            Assert.Equal(
                "test-provider",
                result.ProviderId);

            Assert.Equal(
                "running",
                runner.ObservedStatusBeforeExecution);

            Assert.Equal(
                0,
                result.Execution.ExitCode);

            Assert.Equal("--test", runner.ReceivedArguments[0]);

            Assert.Equal(
                $"--output={result.ExecutionDirectory}",
                runner.ReceivedArguments[1]);

            Assert.Equal(
                "test-profile",
                result.ProfileId);

            Assert.Equal(
                "test-provider",
                runner.ReceivedEnvironmentVariables[
                    "OPENDFIR_PROVIDER_ID"]);

            Assert.False(
                string.IsNullOrWhiteSpace(
                    runner.ReceivedEnvironmentVariables[
                        "OPENDFIR_EXECUTION_ID"]));

            Assert.Equal(
                result.ExecutionDirectory,
                runner.ReceivedEnvironmentVariables[
                    "OPENDFIR_OUTPUT_DIR"]);

            Assert.True(
                Directory.Exists(
                    result.ExecutionDirectory));

            Assert.True(
                File.Exists(
                    Path.Combine(
                        result.ExecutionDirectory,
                        "stdout.log")));

            Assert.True(
                File.Exists(
                    Path.Combine(
                        result.ExecutionDirectory,
                        "stderr.log")));

            Assert.True(
                File.Exists(
                    Path.Combine(
                        result.ExecutionDirectory,
                        "execution.json")));

            Assert.True(
                File.Exists(
                    Path.Combine(
                        result.ExecutionDirectory,
                        "artifacts.json")));

            using JsonDocument executionRecord =
                JsonDocument.Parse(
                    await File.ReadAllTextAsync(
                        Path.Combine(
                            result.ExecutionDirectory,
                            "execution.json")));

            Assert.Equal(
                "completed",
                executionRecord.RootElement
                    .GetProperty("status")
                    .GetString());

            Artifact artifact = Assert.Single(
                result.Execution.Artifacts);

            Assert.Equal("csv", artifact.Type);
            Assert.Equal(
                "provider-output.csv",
                artifact.Metadata["relativePath"]);
            Assert.Equal(64, artifact.Sha256.Length);
        }
        finally
        {
            Directory.Delete(
                temporaryDirectory,
                recursive: true);
        }
    }

    [Fact]
    public async Task RunAsync_Throws_WhenExecutableIsMissing()
    {
        string temporaryDirectory =
            CreateTemporaryDirectory();

        try
        {
            ProviderManifest provider =
                CreateProvider("missing.exe");

            var host =
                new ProviderHostService(
                    new FakeProviderRunner());

            var request =
                new ProviderRunRequest
                {
                    Provider = provider,
                    PortableRoot = temporaryDirectory,
                    ExecutionsRoot = temporaryDirectory
                };

            await Assert.ThrowsAsync<ProviderHostException>(
                () => host.RunAsync(request));
        }
        finally
        {
            Directory.Delete(
                temporaryDirectory,
                recursive: true);
        }
    }

    [Fact]
    public async Task RunAsync_RejectsFreeArgumentsWithProfile()
    {
        string temporaryDirectory =
            CreateTemporaryDirectory();

        try
        {
            string executablePath =
                CreateFakeExecutable(
                    temporaryDirectory);

            ProviderManifest provider =
                CreateProvider(executablePath);

            var host = new ProviderHostService(
                new FakeProviderRunner());

            var request = new ProviderRunRequest
            {
                Provider = provider,
                PortableRoot = temporaryDirectory,
                ExecutionsRoot = temporaryDirectory,
                ProfileId = "test-profile",
                Arguments = ["--unexpected"]
            };

            ProviderHostException exception =
                await Assert.ThrowsAsync<ProviderHostException>(
                    () => host.RunAsync(request));

            Assert.Contains(
                "arguments libres",
                exception.Message);
        }
        finally
        {
            Directory.Delete(
                temporaryDirectory,
                recursive: true);
        }
    }

    [Fact]
    public async Task RunAsync_ExpandsControlledInputAndPortablePaths()
    {
        string temporaryDirectory =
            CreateTemporaryDirectory();

        try
        {
            string toolDirectory = Path.Combine(
                temporaryDirectory,
                "tools",
                "evtx");

            Directory.CreateDirectory(toolDirectory);

            string executablePath =
                CreateFakeExecutable(toolDirectory);

            string inputPath = Path.Combine(
                temporaryDirectory,
                "Security.evtx");

            await File.WriteAllBytesAsync(
                inputPath,
                [0x45, 0x6C, 0x66, 0x46]);

            var runner = new FakeProviderRunner();
            var host = new ProviderHostService(runner);

            ProviderHostResult result =
                await host.RunAsync(
                    new ProviderRunRequest
                    {
                        Provider =
                            CreateInputProvider(executablePath),
                        PortableRoot = temporaryDirectory,
                        ExecutionsRoot = temporaryDirectory,
                        ProfileId = "file-csv",
                        InputPath = inputPath
                    });

            string resultsDirectory = Path.Combine(
                result.ExecutionDirectory,
                "results");

            Assert.Equal(
                Path.GetFullPath(inputPath),
                result.InputPath);

            Assert.Equal(
                [
                    "-f",
                    Path.GetFullPath(inputPath),
                    "--csv",
                    resultsDirectory,
                    "--maps",
                    Path.Combine(toolDirectory, "Maps")
                ],
                runner.ReceivedArguments);

            Assert.Equal(
                resultsDirectory,
                runner.ReceivedEnvironmentVariables[
                    "OPENDFIR_RESULTS_DIR"]);

            Assert.Equal(
                Path.GetFullPath(temporaryDirectory),
                runner.ReceivedEnvironmentVariables[
                    "OPENDFIR_PORTABLE_ROOT"]);

            Assert.Equal(
                toolDirectory,
                runner.ReceivedEnvironmentVariables[
                    "OPENDFIR_TOOL_DIR"]);

            Assert.Equal(
                Path.Combine(toolDirectory, "Maps"),
                runner.ReceivedEnvironmentVariables[
                    "OPENDFIR_MAPS_DIR"]);

            Assert.Equal(
                Path.GetFullPath(inputPath),
                runner.ReceivedEnvironmentVariables[
                    "OPENDFIR_INPUT_PATH"]);

            Assert.True(Directory.Exists(resultsDirectory));

            using JsonDocument executionRecord =
                JsonDocument.Parse(
                    await File.ReadAllTextAsync(
                        Path.Combine(
                            result.ExecutionDirectory,
                            "execution.json")));

            Assert.Equal(
                Path.GetFullPath(inputPath),
                executionRecord.RootElement
                    .GetProperty("inputPath")
                    .GetString());
        }
        finally
        {
            Directory.Delete(
                temporaryDirectory,
                recursive: true);
        }
    }

    [Fact]
    public async Task RunAsync_RejectsMissingRequiredInput()
    {
        string temporaryDirectory =
            CreateTemporaryDirectory();

        try
        {
            string executablePath =
                CreateFakeExecutable(temporaryDirectory);

            var host = new ProviderHostService(
                new FakeProviderRunner());

            ProviderHostException exception =
                await Assert.ThrowsAsync<ProviderHostException>(
                    () => host.RunAsync(
                        new ProviderRunRequest
                        {
                            Provider =
                                CreateInputProvider(executablePath),
                            PortableRoot = temporaryDirectory,
                            ExecutionsRoot = temporaryDirectory,
                            ProfileId = "file-csv"
                        }));

            Assert.Contains(
                "exige une source",
                exception.Message);
        }
        finally
        {
            Directory.Delete(
                temporaryDirectory,
                recursive: true);
        }
    }

    [Fact]
    public async Task RunAsync_RejectsDisallowedInputExtension()
    {
        string temporaryDirectory =
            CreateTemporaryDirectory();

        try
        {
            string executablePath =
                CreateFakeExecutable(temporaryDirectory);

            string inputPath = Path.Combine(
                temporaryDirectory,
                "not-an-event-log.txt");

            await File.WriteAllTextAsync(
                inputPath,
                "test");

            var host = new ProviderHostService(
                new FakeProviderRunner());

            ProviderHostException exception =
                await Assert.ThrowsAsync<ProviderHostException>(
                    () => host.RunAsync(
                        new ProviderRunRequest
                        {
                            Provider =
                                CreateInputProvider(executablePath),
                            PortableRoot = temporaryDirectory,
                            ExecutionsRoot = temporaryDirectory,
                            ProfileId = "file-csv",
                            InputPath = inputPath
                        }));

            Assert.Contains(
                "Extension de source non autorisée",
                exception.Message);
        }
        finally
        {
            Directory.Delete(
                temporaryDirectory,
                recursive: true);
        }
    }

    [Fact]
    public async Task RunAsync_PersistsFailedState_WhenRunnerFails()
    {
        string temporaryDirectory =
            CreateTemporaryDirectory();

        try
        {
            string executablePath =
                CreateFakeExecutable(temporaryDirectory);

            var host = new ProviderHostService(
                new ThrowingProviderRunner());

            await Assert.ThrowsAsync<ProviderHostException>(
                () => host.RunAsync(
                    new ProviderRunRequest
                    {
                        Provider = CreateProvider(executablePath),
                        PortableRoot = temporaryDirectory,
                        ExecutionsRoot = temporaryDirectory,
                        ProfileId = "test-profile"
                    }));

            string providerExecutionRoot = Path.Combine(
                temporaryDirectory,
                "test-provider");

            string executionDirectory = Assert.Single(
                Directory.GetDirectories(providerExecutionRoot));

            Assert.True(File.Exists(
                Path.Combine(executionDirectory, "stdout.log")));

            Assert.True(File.Exists(
                Path.Combine(executionDirectory, "stderr.log")));

            using JsonDocument executionRecord =
                JsonDocument.Parse(
                    await File.ReadAllTextAsync(
                        Path.Combine(
                            executionDirectory,
                            "execution.json")));

            Assert.Equal(
                "failed",
                executionRecord.RootElement
                    .GetProperty("status")
                    .GetString());

            Assert.False(
                executionRecord.RootElement
                    .GetProperty("isSuccess")
                    .GetBoolean());
        }
        finally
        {
            Directory.Delete(
                temporaryDirectory,
                recursive: true);
        }
    }

    [Fact]
    public async Task RunAsync_PersistsCancelledState_WhenCancelled()
    {
        string temporaryDirectory =
            CreateTemporaryDirectory();

        try
        {
            string executablePath =
                CreateFakeExecutable(temporaryDirectory);

            var runner = new CancellableProviderRunner();
            var host = new ProviderHostService(runner);

            using var cancellationSource =
                new CancellationTokenSource();

            Task<ProviderHostResult> runTask = host.RunAsync(
                new ProviderRunRequest
                {
                    Provider = CreateProvider(executablePath),
                    PortableRoot = temporaryDirectory,
                    ExecutionsRoot = temporaryDirectory,
                    ProfileId = "test-profile"
                },
                cancellationSource.Token);

            await runner.Started.Task.WaitAsync(
                TimeSpan.FromSeconds(5));

            cancellationSource.Cancel();

            await Assert.ThrowsAsync<ProviderHostException>(
                () => runTask);

            string executionDirectory = Assert.Single(
                Directory.GetDirectories(
                    Path.Combine(
                        temporaryDirectory,
                        "test-provider")));

            using JsonDocument executionRecord =
                JsonDocument.Parse(
                    await File.ReadAllTextAsync(
                        Path.Combine(
                            executionDirectory,
                            "execution.json")));

            Assert.Equal(
                "cancelled",
                executionRecord.RootElement
                    .GetProperty("status")
                    .GetString());
        }
        finally
        {
            Directory.Delete(
                temporaryDirectory,
                recursive: true);
        }
    }

    private static ProviderManifest CreateProvider(
        string executablePath)
    {
        string platformKey =
            OperatingSystem.IsWindows()
                ? "windows"
                : "linux";

        SupportedPlatform platform =
            OperatingSystem.IsWindows()
                ? SupportedPlatform.Windows
                : SupportedPlatform.Linux;

        return new ProviderManifest
        {
            Id = "test-provider",
            Name = "Test Provider",
            Version = "1.0.0",
            Category = ProviderCategory.Analysis,
            Platforms = [platform],
            EntryPoints =
                new Dictionary<string, string>
                {
                    [platformKey] = executablePath
                },
            ExecutionProfiles =
            [
                new ProviderExecutionProfile
                {
                    Id = "test-profile",
                    Name = "Test profile",
                    Arguments =
                    [
                        "--test",
                        "--output={OPENDFIR_OUTPUT_DIR}"
                    ],
                    TimeoutSeconds = 30
                }
            ]
        };
    }

    private static ProviderManifest CreateInputProvider(
        string executablePath)
    {
        string platformKey =
            OperatingSystem.IsWindows()
                ? "windows"
                : "linux";

        SupportedPlatform platform =
            OperatingSystem.IsWindows()
                ? SupportedPlatform.Windows
                : SupportedPlatform.Linux;

        return new ProviderManifest
        {
            Id = "input-provider",
            Name = "Input Provider",
            Version = "1.0.0",
            Category = ProviderCategory.Analysis,
            Platforms = [platform],
            EntryPoints =
                new Dictionary<string, string>
                {
                    [platformKey] = executablePath
                },
            ExecutionProfiles =
            [
                new ProviderExecutionProfile
                {
                    Id = "file-csv",
                    Name = "File to CSV",
                    InputMode = ProviderInputMode.File,
                    AllowedExtensions = [".evtx"],
                    Arguments =
                    [
                        "-f",
                        "{OPENDFIR_INPUT_PATH}",
                        "--csv",
                        "{OPENDFIR_RESULTS_DIR}",
                        "--maps",
                        "{OPENDFIR_MAPS_DIR}"
                    ],
                    TimeoutSeconds = 30
                }
            ]
        };
    }

    private static string CreateTemporaryDirectory()
    {
        string path =
            Path.Combine(
                Path.GetTempPath(),
                $"opendfir-host-{Guid.NewGuid():N}");

        Directory.CreateDirectory(path);

        return path;
    }

    private static string CreateFakeExecutable(
        string directory)
    {
        string extension =
            OperatingSystem.IsWindows()
                ? ".exe"
                : string.Empty;

        string path =
            Path.Combine(
                directory,
                $"fake-provider{extension}");

        File.WriteAllBytes(
            path,
            [0x00]);

        return path;
    }

    private sealed class FakeProviderRunner :
        IProviderRunner
    {
        public string? ObservedStatusBeforeExecution
        { get; private set; }

        public IReadOnlyList<string>
            ReceivedArguments
        { get; private set; } =
                [];

        public IReadOnlyDictionary<string, string>
            ReceivedEnvironmentVariables
        { get; private set; } =
                new Dictionary<string, string>();

        public Task<ProviderExecutionResult> RunAsync(
            ProviderManifest provider,
            IReadOnlyList<string> arguments,
            string workingDirectory,
            IReadOnlyDictionary<string, string>?
                environmentVariables = null,
            CancellationToken cancellationToken = default)
        {
            using JsonDocument executionRecord =
                JsonDocument.Parse(
                    File.ReadAllText(
                        Path.Combine(
                            workingDirectory,
                            "execution.json")));

            ObservedStatusBeforeExecution =
                executionRecord.RootElement
                    .GetProperty("status")
                    .GetString();

            File.WriteAllText(
                Path.Combine(
                    workingDirectory,
                    "provider-output.csv"),
                "name,value\ntest,1");

            ReceivedArguments =
                arguments.ToArray();

            ReceivedEnvironmentVariables =
                environmentVariables is null
                    ? new Dictionary<string, string>()
                    : new Dictionary<string, string>(
                        environmentVariables);

            DateTimeOffset now =
                DateTimeOffset.Now;

            return Task.FromResult(
                new ProviderExecutionResult
                {
                    ProviderId = provider.Id,
                    StartedAt = now,
                    CompletedAt = now,
                    ExitCode = 0,
                    StandardOutput = "OK",
                    StandardError = string.Empty
                });
        }
    }

    private sealed class ThrowingProviderRunner :
        IProviderRunner
    {
        public Task<ProviderExecutionResult> RunAsync(
            ProviderManifest provider,
            IReadOnlyList<string> arguments,
            string workingDirectory,
            IReadOnlyDictionary<string, string>?
                environmentVariables = null,
            CancellationToken cancellationToken = default)
        {
            throw new InvalidOperationException(
                "Controlled runner failure.");
        }
    }

    private sealed class CancellableProviderRunner :
        IProviderRunner
    {
        public TaskCompletionSource Started { get; } =
            new(TaskCreationOptions.RunContinuationsAsynchronously);

        public async Task<ProviderExecutionResult> RunAsync(
            ProviderManifest provider,
            IReadOnlyList<string> arguments,
            string workingDirectory,
            IReadOnlyDictionary<string, string>?
                environmentVariables = null,
            CancellationToken cancellationToken = default)
        {
            Started.TrySetResult();

            await Task.Delay(
                Timeout.InfiniteTimeSpan,
                cancellationToken);

            throw new InvalidOperationException(
                "Unreachable controlled cancellation path.");
        }
    }
}
