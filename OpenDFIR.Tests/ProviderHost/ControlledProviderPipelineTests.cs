using System.Text.Json;
using OpenDFIR.Contracts.Enums;
using OpenDFIR.Contracts.Models;
using OpenDFIR.Infrastructure.Services;
using OpenDFIR.Investigation.Models;
using OpenDFIR.ProviderHost.Models;
using OpenDFIR.ProviderHost.Services;

namespace OpenDFIR.Tests.ProviderHost;

public sealed class ControlledProviderPipelineTests
{
    [Fact]
    public async Task RunAsync_ExecutesControlledProvider_EndToEnd()
    {
        string temporaryDirectory =
            CreateTemporaryDirectory();

        try
        {
            string providersRoot = Path.Combine(
                temporaryDirectory,
                "providers");

            string providerDirectory = Path.Combine(
                providersRoot,
                "controlled-test-provider");

            Directory.CreateDirectory(providerDirectory);

            string executableName =
                OperatingSystem.IsWindows()
                    ? "OpenDFIR.TestProvider.exe"
                    : "OpenDFIR.TestProvider";

            CopyProviderFiles(providerDirectory);

            string executablePath = Path.Combine(
                providerDirectory,
                executableName);

            EnsureExecutablePermission(executablePath);

            string platformKey = GetPlatformKey();

            var hashService = new Sha256HashService();

            string executableHash =
                await hashService.ComputeSha256Async(
                    executablePath);

            await WriteManifestAsync(
                providerDirectory,
                platformKey,
                executableName,
                executableHash);

            var catalog = new JsonProviderCatalog();

            var catalogResult =
                await catalog.DiscoverAsync(providersRoot);

            Assert.Empty(catalogResult.Errors);

            var provider = Assert.Single(
                catalogResult.Providers);

            Assert.Equal(
                "controlled-test-provider",
                provider.Id);

            var validationService =
                new ProviderValidationService(
                    new PlatformService(),
                    hashService,
                    new WindowsSignatureService());

            var validation =
                await validationService.ValidateAsync(
                    provider,
                    providerDirectory);

            Assert.True(
                validation.IsReady,
                string.Join(
                    Environment.NewLine,
                    validation.Messages));

            Assert.Equal(
                ValidationState.Ok,
                validation.PlatformState);

            Assert.Equal(
                ValidationState.Ok,
                validation.FileState);

            Assert.Equal(
                ValidationState.Ok,
                validation.HashState);

            var context = new InvestigationContext
            {
                ComputerName = "PIPELINE-TEST-PC",
                Investigator = "OpenDFIR integration test"
            };

            string executionsRoot = Path.Combine(
                temporaryDirectory,
                "executions");

            var host = new ProviderHostService(
                new ProcessProviderRunner());

            ProviderHostResult result =
                await host.RunAsync(
                    new ProviderRunRequest
                    {
                        Provider = provider,
                        PortableRoot = providerDirectory,
                        ExecutionsRoot = executionsRoot,
                        InvestigationContext = context,
                        Arguments =
                        [
                            "--mode",
                            "integration-test"
                        ],
                        EnvironmentVariables = new()
                        {
                            ["OPENDFIR_TEST_TOKEN"] =
                                "controlled-value"
                        },
                        Timeout = TimeSpan.FromSeconds(30)
                    });

            Assert.True(result.IsSuccess);
            Assert.Equal(0, result.Execution.ExitCode);

            Assert.Contains(
                "Controlled provider completed",
                result.Execution.StandardOutput);

            Assert.Contains(
                "Controlled diagnostic message",
                result.Execution.StandardError);

            StringComparison pathComparison =
                OperatingSystem.IsWindows()
                    ? StringComparison.OrdinalIgnoreCase
                    : StringComparison.Ordinal;

            Assert.StartsWith(
                Path.GetFullPath(executionsRoot) +
                Path.DirectorySeparatorChar,
                Path.GetFullPath(result.ExecutionDirectory),
                pathComparison);

            Assert.Equal(
                result.ExecutionId.ToString("N"),
                Path.GetFileName(result.ExecutionDirectory));

            string providerOutputPath = Path.Combine(
                result.ExecutionDirectory,
                "controlled-provider-output.json");

            Assert.True(File.Exists(providerOutputPath));

            using JsonDocument providerOutput =
                JsonDocument.Parse(
                    await File.ReadAllTextAsync(
                        providerOutputPath));

            JsonElement root =
                providerOutput.RootElement;

            Assert.Equal(
                provider.Id,
                root.GetProperty("providerId").GetString());

            Assert.Equal(
                result.ExecutionId.ToString("N"),
                root.GetProperty("executionId").GetString());

            Assert.Equal(
                result.ExecutionDirectory,
                root.GetProperty("outputDirectory").GetString());

            Assert.Equal(
                Path.Combine(
                    result.ExecutionDirectory,
                    "context.json"),
                root.GetProperty("contextPath").GetString());

            Assert.Equal(
                "PIPELINE-TEST-PC",
                root.GetProperty("contextComputerName")
                    .GetString());

            Assert.Equal(
                "controlled-value",
                root.GetProperty("testToken").GetString());

            string[] receivedArguments =
                root.GetProperty("arguments")
                    .EnumerateArray()
                    .Select(element => element.GetString()!)
                    .ToArray();

            Assert.Equal(
                ["--mode", "integration-test"],
                receivedArguments);

            string contextPath = Path.Combine(
                result.ExecutionDirectory,
                "context.json");

            string stdoutPath = Path.Combine(
                result.ExecutionDirectory,
                "stdout.log");

            string stderrPath = Path.Combine(
                result.ExecutionDirectory,
                "stderr.log");

            string executionRecordPath = Path.Combine(
                result.ExecutionDirectory,
                "execution.json");

            string artifactsPath = Path.Combine(
                result.ExecutionDirectory,
                "artifacts.json");

            Assert.True(File.Exists(contextPath));
            Assert.True(File.Exists(stdoutPath));
            Assert.True(File.Exists(stderrPath));
            Assert.True(File.Exists(executionRecordPath));
            Assert.True(File.Exists(artifactsPath));

            Artifact providerArtifact = Assert.Single(
                result.Execution.Artifacts,
                artifact =>
                    artifact.Metadata["relativePath"] ==
                    "controlled-provider-output.json");

            Assert.Equal("json", providerArtifact.Type);
            Assert.Equal(64, providerArtifact.Sha256.Length);

            Assert.Equal(
                result.Execution.StandardOutput,
                await File.ReadAllTextAsync(stdoutPath));

            Assert.Equal(
                result.Execution.StandardError,
                await File.ReadAllTextAsync(stderrPath));

            using JsonDocument executionRecord =
                JsonDocument.Parse(
                    await File.ReadAllTextAsync(
                        executionRecordPath));

            Assert.Equal(
                result.ExecutionId.ToString(),
                executionRecord.RootElement
                    .GetProperty("executionId")
                    .GetString());

            Assert.Equal(
                0,
                executionRecord.RootElement
                    .GetProperty("exitCode")
                    .GetInt32());

            Assert.True(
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

    private static void CopyProviderFiles(
        string destinationDirectory)
    {
        string sourceDirectory = Path.Combine(
            AppContext.BaseDirectory,
            "controlled-test-provider");

        Assert.True(
            Directory.Exists(sourceDirectory),
            $"Controlled provider build output not found: " +
            sourceDirectory);

        foreach (string sourcePath in
                 Directory.EnumerateFiles(sourceDirectory))
        {
            File.Copy(
                sourcePath,
                Path.Combine(
                    destinationDirectory,
                    Path.GetFileName(sourcePath)));
        }
    }

    private static async Task WriteManifestAsync(
        string providerDirectory,
        string platformKey,
        string executableName,
        string executableHash)
    {
        var manifest = new
        {
            Id = "controlled-test-provider",
            Name = "Controlled Test Provider",
            Version = "1.0.0",
            Category = "analysis",
            Platforms = new[] { platformKey },
            RequiresAdministrator = false,
            ExecutionMode = "commandLine",
            EntryPoints = new Dictionary<string, string>
            {
                [platformKey] = executableName
            },
            InputTypes = new[] { "investigation-context" },
            OutputTypes = new[] { "controlled-test-result" },
            Sha256 = new Dictionary<string, string>
            {
                [platformKey] = executableHash
            }
        };

        await File.WriteAllTextAsync(
            Path.Combine(providerDirectory, "provider.json"),
            JsonSerializer.Serialize(
                manifest,
                new JsonSerializerOptions
                {
                    WriteIndented = true,
                    PropertyNamingPolicy =
                        JsonNamingPolicy.CamelCase
                }));
    }

    private static void EnsureExecutablePermission(
        string executablePath)
    {
        if (OperatingSystem.IsWindows())
        {
            return;
        }

        UnixFileMode mode =
            File.GetUnixFileMode(executablePath);

        File.SetUnixFileMode(
            executablePath,
            mode |
            UnixFileMode.UserExecute |
            UnixFileMode.GroupExecute);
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

        throw new PlatformNotSupportedException();
    }

    private static string CreateTemporaryDirectory()
    {
        string path = Path.Combine(
            Path.GetTempPath(),
            $"opendfir-pipeline-{Guid.NewGuid():N}");

        Directory.CreateDirectory(path);

        return path;
    }
}
