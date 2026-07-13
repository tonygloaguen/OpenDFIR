using System.Text.Json;
using System.Text.Json.Serialization;
using OpenDFIR.Core.Interfaces;
using OpenDFIR.Contracts.Models;

namespace OpenDFIR.Infrastructure.Services;

public sealed class JsonProviderCatalog : IProviderCatalog
{
    private readonly JsonSerializerOptions _serializerOptions =
        new()
        {
            PropertyNameCaseInsensitive = true,
            ReadCommentHandling = JsonCommentHandling.Skip,
            AllowTrailingCommas = true,
            Converters =
            {
                new JsonStringEnumConverter(
                    JsonNamingPolicy.CamelCase)
            }
        };

    public async Task<ProviderCatalogResult> DiscoverAsync(
        string providersDirectory,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(
            providersDirectory);

        if (!Directory.Exists(providersDirectory))
        {
            return new ProviderCatalogResult
            {
                Errors =
                [
                    $"Dossier providers absent : " +
                    providersDirectory
                ]
            };
        }

        List<ProviderManifest> providers = [];
        List<string> errors = [];

        IEnumerable<string> manifestFiles =
            Directory.EnumerateFiles(
                providersDirectory,
                "provider.json",
                SearchOption.AllDirectories);

        foreach (string manifestFile in manifestFiles)
        {
            cancellationToken.ThrowIfCancellationRequested();

            try
            {
                await using FileStream stream = File.OpenRead(
                    manifestFile);

                ProviderManifest? manifest =
                    await JsonSerializer.DeserializeAsync
                        <ProviderManifest>(
                            stream,
                            _serializerOptions,
                            cancellationToken);

                if (manifest is null)
                {
                    errors.Add(
                        $"{manifestFile} : manifeste vide.");

                    continue;
                }

                string? validationError =
                    ValidateManifest(manifest);

                if (validationError is not null)
                {
                    errors.Add(
                        $"{manifestFile} : {validationError}");

                    continue;
                }

                providers.Add(manifest);
            }
            catch (Exception exception)
            {
                errors.Add(
                    $"{manifestFile} : {exception.Message}");
            }
        }

        return new ProviderCatalogResult
        {
            Providers = providers
                .OrderBy(provider => provider.Category)
                .ThenBy(provider => provider.Name)
                .ToArray(),

            Errors = errors
        };
    }

    private static string? ValidateManifest(
        ProviderManifest manifest)
    {
        if (string.IsNullOrWhiteSpace(manifest.Id))
        {
            return "Identifiant absent.";
        }

        if (string.IsNullOrWhiteSpace(manifest.Name))
        {
            return "Nom absent.";
        }

        if (string.IsNullOrWhiteSpace(manifest.Version))
        {
            return "Version absente.";
        }

        if (manifest.Platforms.Count == 0)
        {
            return "Aucune plateforme déclarée.";
        }

        if (manifest.EntryPoints.Count == 0)
        {
            return "Aucun point d'entrée déclaré.";
        }

        return null;
    }
}

