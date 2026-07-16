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
}
