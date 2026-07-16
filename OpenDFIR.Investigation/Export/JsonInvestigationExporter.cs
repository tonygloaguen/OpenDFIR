using System.Text.Json;
using System.Text.Json.Serialization;
using OpenDFIR.Investigation.Interfaces;
using OpenDFIR.Investigation.Models;

namespace OpenDFIR.Investigation.Export;

public sealed class JsonInvestigationExporter :
    IInvestigationExporter
{
    private readonly JsonSerializerOptions _options =
        new()
        {
            WriteIndented = true,
            PropertyNamingPolicy =
                JsonNamingPolicy.CamelCase,
            DefaultIgnoreCondition =
                JsonIgnoreCondition.WhenWritingNull,
            Converters =
            {
                new JsonStringEnumConverter(
                    JsonNamingPolicy.CamelCase)
            }
        };

    public async Task<string> ExportAsync(
        InvestigationContext context,
        string outputDirectory,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(context);

        ArgumentException.ThrowIfNullOrWhiteSpace(
            outputDirectory);

        Directory.CreateDirectory(outputDirectory);

        context.CompletedAt ??= DateTimeOffset.Now;

        string fileName =
            $"investigation-{context.Id:N}.json";

        string outputPath =
            Path.Combine(outputDirectory, fileName);

        await using FileStream stream = new(
            outputPath,
            FileMode.Create,
            FileAccess.Write,
            FileShare.None,
            bufferSize: 64 * 1024,
            useAsync: true);

        await JsonSerializer.SerializeAsync(
            stream,
            context,
            _options,
            cancellationToken);

        return outputPath;
    }
}
