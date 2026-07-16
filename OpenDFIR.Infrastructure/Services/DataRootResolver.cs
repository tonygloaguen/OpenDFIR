namespace OpenDFIR.Infrastructure.Services;

public sealed class DataRootResolver
{
    public const string EnvironmentVariableName =
        "OPENDFIR_DATA_ROOT";

    public string Resolve(string portableRoot)
    {
        return Resolve(
            portableRoot,
            Environment.GetEnvironmentVariable(
                EnvironmentVariableName));
    }

    public string Resolve(
        string portableRoot,
        string? configuredRoot)
    {
        if (string.IsNullOrWhiteSpace(portableRoot))
        {
            throw new ArgumentException(
                "La racine portable OpenDFIR est obligatoire.",
                nameof(portableRoot));
        }

        if (string.IsNullOrWhiteSpace(configuredRoot))
        {
            return Path.GetFullPath(portableRoot);
        }

        if (!Path.IsPathRooted(configuredRoot))
        {
            throw new ArgumentException(
                $"La variable {EnvironmentVariableName} doit " +
                "contenir un chemin absolu.",
                nameof(configuredRoot));
        }

        return Path.GetFullPath(configuredRoot);
    }
}
