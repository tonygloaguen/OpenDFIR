using System.Text.Json;
using OpenDFIR.Investigation.Export;
using OpenDFIR.Investigation.Models;

namespace OpenDFIR.Tests.Investigation;

public sealed class JsonInvestigationExporterTests
{
    [Fact]
    public async Task ExportAsync_CreatesJsonFile()
    {
        string outputDirectory = Path.Combine(
            Path.GetTempPath(),
            $"opendfir-{Guid.NewGuid():N}");

        try
        {
            var context = new InvestigationContext
            {
                ComputerName = "TEST-PC",
                Investigator = "Analyst"
            };

            context.PhysicalDisks.Add(
                new PhysicalDisk
                {
                    Number = 0,
                    FriendlyName = "Test Disk",
                    SizeBytes = 1_073_741_824
                });

            var exporter =
                new JsonInvestigationExporter();

            string outputPath =
                await exporter.ExportAsync(
                    context,
                    outputDirectory);

            Assert.True(File.Exists(outputPath));

            string json =
                await File.ReadAllTextAsync(outputPath);

            using JsonDocument document =
                JsonDocument.Parse(json);

            Assert.Equal(
                "TEST-PC",
                document.RootElement
                    .GetProperty("computerName")
                    .GetString());

            Assert.Single(
                document.RootElement
                    .GetProperty("physicalDisks")
                    .EnumerateArray());
        }
        finally
        {
            if (Directory.Exists(outputDirectory))
            {
                Directory.Delete(
                    outputDirectory,
                    recursive: true);
            }
        }
    }
}
