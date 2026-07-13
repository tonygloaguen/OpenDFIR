using OpenDFIR.Contracts.Enums;
using OpenDFIR.Contracts.Models;

namespace OpenDFIR.Tests.Core;

public sealed class ProviderValidationResultTests
{
    [Fact]
    public void IsReady_IsTrue_WhenOnlySignatureIsUnsigned()
    {
        var result = new ProviderValidationResult
        {
            Provider = CreateProvider(),
            ExecutablePath = "tool.exe",
            PlatformState = ValidationState.Ok,
            FileState = ValidationState.Ok,
            HashState = ValidationState.Ok,
            SignatureState = ValidationState.Warning,
            PrivilegeState = ValidationState.Ok
        };

        Assert.True(result.IsReady);
        Assert.True(result.HasWarning);
        Assert.Equal(ValidationState.Warning, result.OverallState);
    }

    [Fact]
    public void IsReady_IsFalse_WhenSignatureIsInvalid()
    {
        var result = new ProviderValidationResult
        {
            Provider = CreateProvider(),
            ExecutablePath = "tool.exe",
            PlatformState = ValidationState.Ok,
            FileState = ValidationState.Ok,
            HashState = ValidationState.Ok,
            SignatureState = ValidationState.Error,
            PrivilegeState = ValidationState.Ok
        };

        Assert.False(result.IsReady);
        Assert.True(result.HasBlockingError);
    }

    private static ProviderManifest CreateProvider() =>
        new()
        {
            Id = "test",
            Name = "Test",
            Version = "1.0",
            Category = ProviderCategory.Analysis,
            Platforms = [SupportedPlatform.Windows],
            EntryPoints = new Dictionary<string, string>
            {
                ["windows"] = "tool.exe"
            }
        };
}
