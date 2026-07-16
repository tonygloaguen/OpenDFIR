using OpenDFIR.Infrastructure.Services;

namespace OpenDFIR.Tests.Core;

public sealed class DataRootResolverTests
{
    [Fact]
    public void Resolve_UsesPortableRoot_WhenNoDataRootIsConfigured()
    {
        string portableRoot = Path.Combine(
            Path.GetTempPath(),
            "opendfir-portable");

        var resolver = new DataRootResolver();

        string result = resolver.Resolve(
            portableRoot,
            configuredRoot: null);

        Assert.Equal(
            Path.GetFullPath(portableRoot),
            result);
    }

    [Fact]
    public void Resolve_UsesExplicitAbsoluteDataRoot()
    {
        string portableRoot = Path.Combine(
            Path.GetTempPath(),
            "opendfir-portable");

        string dataRoot = Path.Combine(
            Path.GetTempPath(),
            "opendfir-data");

        var resolver = new DataRootResolver();

        string result = resolver.Resolve(
            portableRoot,
            dataRoot);

        Assert.Equal(
            Path.GetFullPath(dataRoot),
            result);
    }

    [Fact]
    public void Resolve_RejectsRelativeDataRoot()
    {
        var resolver = new DataRootResolver();

        ArgumentException exception = Assert.Throws<ArgumentException>(
            () => resolver.Resolve(
                Path.GetTempPath(),
                Path.Combine("relative", "data")));

        Assert.Contains(
            DataRootResolver.EnvironmentVariableName,
            exception.Message,
            StringComparison.Ordinal);
    }
}
