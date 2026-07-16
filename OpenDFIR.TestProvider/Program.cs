using System.Text.Json;

namespace OpenDFIR.TestProvider;

internal static class Program
{
    private static readonly JsonSerializerOptions JsonOptions =
        new()
        {
            WriteIndented = true,
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase
        };

    public static async Task<int> Main(string[] arguments)
    {
        try
        {
            string providerId =
                GetRequiredEnvironmentVariable(
                    "OPENDFIR_PROVIDER_ID");

            string executionId =
                GetRequiredEnvironmentVariable(
                    "OPENDFIR_EXECUTION_ID");

            string outputDirectory =
                GetRequiredEnvironmentVariable(
                    "OPENDFIR_OUTPUT_DIR");

            string contextPath =
                GetRequiredEnvironmentVariable(
                    "OPENDFIR_CONTEXT");

            if (!File.Exists(contextPath))
            {
                Console.Error.WriteLine(
                    $"Investigation context not found: {contextPath}");

                return 3;
            }

            await using FileStream contextStream =
                File.OpenRead(contextPath);

            using JsonDocument context =
                await JsonDocument.ParseAsync(contextStream);

            Directory.CreateDirectory(outputDirectory);

            string outputPath = Path.Combine(
                outputDirectory,
                "controlled-provider-output.json");

            var output = new
            {
                ProviderId = providerId,
                ExecutionId = executionId,
                OutputDirectory = outputDirectory,
                ContextPath = contextPath,
                ContextComputerName =
                    ReadOptionalString(
                        context.RootElement,
                        "computerName"),
                Arguments = arguments,
                TestToken =
                    Environment.GetEnvironmentVariable(
                        "OPENDFIR_TEST_TOKEN"),
                ProcessId = Environment.ProcessId
            };

            await using FileStream outputStream = new(
                outputPath,
                FileMode.Create,
                FileAccess.Write,
                FileShare.None,
                64 * 1024,
                useAsync: true);

            await JsonSerializer.SerializeAsync(
                outputStream,
                output,
                JsonOptions);

            Console.Out.WriteLine(
                $"Controlled provider completed: {providerId}");

            Console.Error.WriteLine(
                "Controlled diagnostic message.");

            return 0;
        }
        catch (InvalidOperationException exception)
        {
            Console.Error.WriteLine(exception.Message);

            return 2;
        }
        catch (Exception exception)
        {
            Console.Error.WriteLine(exception);

            return 1;
        }
    }

    private static string GetRequiredEnvironmentVariable(
        string name)
    {
        string? value =
            Environment.GetEnvironmentVariable(name);

        if (string.IsNullOrWhiteSpace(value))
        {
            throw new InvalidOperationException(
                $"Required environment variable is missing: {name}");
        }

        return value;
    }

    private static string? ReadOptionalString(
        JsonElement element,
        string propertyName)
    {
        return element.TryGetProperty(
                    propertyName,
                    out JsonElement property) &&
                property.ValueKind == JsonValueKind.String
            ? property.GetString()
            : null;
    }
}
