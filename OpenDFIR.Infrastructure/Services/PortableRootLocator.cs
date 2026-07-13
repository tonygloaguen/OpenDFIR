namespace OpenDFIR.Infrastructure.Services;

public sealed class PortableRootLocator
{
    private const string MarkerFileName = ".opendfir-root.json";

    public string FindRoot(string? startingDirectory = null)
    {
        string initialPath = startingDirectory
            ?? AppContext.BaseDirectory;

        DirectoryInfo? current = new(initialPath);

        while (current is not null)
        {
            string markerPath = Path.Combine(
                current.FullName,
                MarkerFileName);

            if (File.Exists(markerPath))
            {
                return current.FullName;
            }

            current = current.Parent;
        }

        throw new DirectoryNotFoundException(
            $"Racine OpenDFIR introuvable. " +
            $"Le fichier {MarkerFileName} est absent.");
    }
}

