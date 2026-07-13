using OpenDFIR.Contracts.Enums;
using OpenDFIR.Contracts.Models;
using OpenDFIR.Infrastructure.Services;

namespace OpenDFIR.Tests.Core;

public sealed class ProviderValidationServiceTests
{
    [Fact]
    public async Task ValidateAsync_ReturnsError_WhenExecutableIsMissing()
    {
        var provider = new ProviderManifest
        {
            Id = "missing",
            Name = "Missing",
            Version = "1.0",
            Category = ProviderCategory.Analysis,
            Platforms = [SupportedPlatform.Windows],
            EntryPoints = new Dictionary<string, string>
            {
                ["windows"] = "missing.exe"
            }
        };

        var service = new ProviderValidationService(
            new PlatformService(),
            new Sha256HashService(),
            new WindowsSignatureService());

        var result = await service.ValidateAsync(
            provider,
            Path.GetTempPath());

        Assert.Equal(
            ValidationState.Error,
            result.FileState);

        Assert.False(result.IsReady);
    }
}
