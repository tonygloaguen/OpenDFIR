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

            var runner = new FakeProviderRunner();
            var host = new ProviderHostService(runner);

            var request = new ProviderRunRequest
            {
                Provider = provider,
                PortableRoot = temporaryDirectory,
                WorkingDirectory = temporaryDirectory,
                Arguments = ["--test"]
            };

            ProviderHostResult result =
                await host.RunAsync(request);

            Assert.True(result.IsSuccess);
            Assert.Equal("test-provider", result.ProviderId);
            Assert.Equal(0, result.Execution.ExitCode);
            Assert.Equal(
                ["--test"],
                runner.ReceivedArguments);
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

            var host = new ProviderHostService(
                new FakeProviderRunner());

            var request = new ProviderRunRequest
            {
                Provider = provider,
                PortableRoot = temporaryDirectory,
                WorkingDirectory = temporaryDirectory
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
            EntryPoints = new Dictionary<string, string>
            {
                [platformKey] = executablePath
            }
        };
    }

    private static string CreateTemporaryDirectory()
    {
        string path = Path.Combine(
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

        string path = Path.Combine(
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
        { get; private set; } = [];

        public Task<ProviderExecutionResult> RunAsync(
            ProviderManifest provider,
            IReadOnlyList<string> arguments,
            string workingDirectory,
            CancellationToken cancellationToken = default)
        {
            ReceivedArguments = arguments.ToArray();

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
