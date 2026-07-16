using OpenDFIR.Contracts.Enums;
using OpenDFIR.Infrastructure.Services;

namespace OpenDFIR.Tests.Core;

public sealed class JsonProviderCatalogTests
{
    [Fact]
    public async Task DiscoverAsync_LoadsValidProvider()
    {
        string temporaryDirectory =
            Path.Combine(
                Path.GetTempPath(),
                $"opendfir-{Guid.NewGuid():N}");

        Directory.CreateDirectory(temporaryDirectory);

        try
        {
            string providerDirectory =
                Path.Combine(
                    temporaryDirectory,
                    "test-provider");

            Directory.CreateDirectory(providerDirectory);

            string manifestPath =
                Path.Combine(
                    providerDirectory,
                    "provider.json");

            await File.WriteAllTextAsync(
                manifestPath,
                """
                {
                  "id": "test-provider",
                  "name": "Test Provider",
                  "version": "1.0.0",
                  "category": "analysis",
                  "platforms": ["windows", "linux"],
                  "requiresAdministrator": false,
                  "executionMode": "interactive",
                  "entryPoints": {
                    "windows": "tool.exe",
                    "linux": "tool"
                  },
                  "inputTypes": ["log"],
                  "outputTypes": ["json"],
                  "sha256": {}
                }
                """);

            var catalog = new JsonProviderCatalog();

            var result = await catalog.DiscoverAsync(
                temporaryDirectory);

            Assert.Empty(result.Errors);
            Assert.Single(result.Providers);

            var provider = result.Providers[0];

            Assert.Equal("test-provider", provider.Id);
            Assert.Equal("Test Provider", provider.Name);
            Assert.Equal(
                ProviderCategory.Analysis,
                provider.Category);

            Assert.Equal(
                ProviderExecutionMode.Interactive,
                provider.ExecutionMode);
        }
        finally
        {
            Directory.Delete(
                temporaryDirectory,
                recursive: true);
        }
    }
}

