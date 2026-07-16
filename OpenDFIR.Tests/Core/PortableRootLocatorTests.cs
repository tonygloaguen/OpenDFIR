using OpenDFIR.Infrastructure.Services;

namespace OpenDFIR.Tests.Core;

public sealed class PortableRootLocatorTests
{
    [Fact]
    public void FindRoot_SkipsSourceMarker_AndReturnsRuntimeRoot()
    {
        string temporaryDirectory = Path.Combine(
            Path.GetTempPath(),
            $"opendfir-root-{Guid.NewGuid():N}");

        string sourceDirectory = Path.Combine(
            temporaryDirectory,
            "Sources",
            "OpenDFIR");

        string startDirectory = Path.Combine(
            sourceDirectory,
            "OpenDFIR.App",
            "bin");

        Directory.CreateDirectory(startDirectory);

        try
        {
            File.WriteAllText(
                Path.Combine(
                    temporaryDirectory,
                    ".opendfir-root.json"),
                """
                {
                  "application": "OpenDFIR",
                  "formatVersion": 1,
                  "portableRoot": true
                }
                """);

            File.WriteAllText(
                Path.Combine(
                    sourceDirectory,
                    ".opendfir-root.json"),
                """
                {
                  "application": "OpenDFIR",
                  "formatVersion": 1,
                  "portableRoot": false
                }
                """);

            var locator = new PortableRootLocator();

            string result = locator.FindRoot(
                startDirectory);

            Assert.Equal(
                Path.GetFullPath(temporaryDirectory),
                result);
        }
        finally
        {
            Directory.Delete(
                temporaryDirectory,
                recursive: true);
        }
    }
}
