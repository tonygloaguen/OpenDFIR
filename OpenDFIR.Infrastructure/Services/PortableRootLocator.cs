using System.Text.Json;

namespace OpenDFIR.Infrastructure.Services;

public sealed class PortableRootLocator
{
    private const string MarkerFileName =
        ".opendfir-root.json";

    private const string RootEnvironmentVariable =
        "OPENDFIR_ROOT";

    public string FindRoot(
        string? startingDirectory = null)
    {
        string? configuredRoot = startingDirectory is null
            ? Environment.GetEnvironmentVariable(
                RootEnvironmentVariable)
            : null;

        if (!string.IsNullOrWhiteSpace(configuredRoot))
        {
            string resolvedRoot = Path.GetFullPath(
                configuredRoot);

            string configuredMarker = Path.Combine(
                resolvedRoot,
                MarkerFileName);

            if (!File.Exists(configuredMarker) ||
                !IsPortableRoot(configuredMarker))
            {
                throw new DirectoryNotFoundException(
                    $"La variable {RootEnvironmentVariable} " +
                    $"ne désigne pas une racine OpenDFIR valide : " +
                    resolvedRoot);
            }

            return resolvedRoot;
        }

        string initialPath = startingDirectory
            ?? AppContext.BaseDirectory;

        DirectoryInfo? current = new(initialPath);

        while (current is not null)
        {
            string markerPath = Path.Combine(
                current.FullName,
                MarkerFileName);

            if (File.Exists(markerPath) &&
                IsPortableRoot(markerPath))
            {
                return current.FullName;
            }

            current = current.Parent;
        }

        throw new DirectoryNotFoundException(
            $"Racine OpenDFIR introuvable. " +
            $"Aucun fichier {MarkerFileName} actif " +
            $"n'a été trouvé.");
    }

    private static bool IsPortableRoot(
        string markerPath)
    {
        try
        {
            using FileStream stream =
                File.OpenRead(markerPath);

            using JsonDocument document =
                JsonDocument.Parse(stream);

            bool applicationMatches =
                document.RootElement.TryGetProperty(
                    "application",
                    out JsonElement application) &&
                application.ValueKind ==
                    JsonValueKind.String &&
                string.Equals(
                    application.GetString(),
                    "OpenDFIR",
                    StringComparison.Ordinal);

            bool isRuntimeRoot =
                document.RootElement.TryGetProperty(
                    "portableRoot",
                    out JsonElement portableRoot) &&
                portableRoot.ValueKind ==
                    JsonValueKind.True;

            return applicationMatches &&
                   isRuntimeRoot;
        }
        catch (JsonException exception)
        {
            throw new InvalidDataException(
                $"Marqueur OpenDFIR invalide : {markerPath}",
                exception);
        }
    }
}
