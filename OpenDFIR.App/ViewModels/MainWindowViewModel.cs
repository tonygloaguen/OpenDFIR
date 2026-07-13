using System;
using System.Collections.ObjectModel;
using System.IO;
using System.Threading.Tasks;
using OpenDFIR.Infrastructure.Services;

namespace OpenDFIR.App.ViewModels;

public sealed class MainWindowViewModel : ViewModelBase
{
    private string _statusMessage = "ViewModel chargé";
    private string _portableRoot = string.Empty;

    public MainWindowViewModel()
    {
        _ = LoadProvidersAsync();
    }

    public ObservableCollection<ProviderItemViewModel> Providers { get; } = [];

    public ObservableCollection<string> DiscoveryErrors { get; } = [];

    public string StatusMessage
    {
        get => _statusMessage;
        private set
        {
            if (_statusMessage == value)
            {
                return;
            }

            _statusMessage = value;
            OnPropertyChanged();
        }
    }

    public string PortableRoot
    {
        get => _portableRoot;
        private set
        {
            if (_portableRoot == value)
            {
                return;
            }

            _portableRoot = value;
            OnPropertyChanged();
        }
    }

    private async Task LoadProvidersAsync()
    {
        string logPath = Path.Combine(
            Path.GetTempPath(),
            "opendfir-debug.log");

        try
        {
            await File.AppendAllTextAsync(
                logPath,
                $"[{DateTime.Now:O}] Démarrage LoadProvidersAsync{Environment.NewLine}");

            var rootLocator = new PortableRootLocator();

            PortableRoot = rootLocator.FindRoot();

            await File.AppendAllTextAsync(
                logPath,
                $"Root={PortableRoot}{Environment.NewLine}");

            string providersDirectory = Path.Combine(
                PortableRoot,
                "providers");

            await File.AppendAllTextAsync(
                logPath,
                $"ProvidersDirectory={providersDirectory}{Environment.NewLine}");

            await File.AppendAllTextAsync(
                logPath,
                $"ProvidersDirectoryExists={Directory.Exists(providersDirectory)}{Environment.NewLine}");

            string[] manifests = Directory.Exists(providersDirectory)
                ? Directory.GetFiles(
                    providersDirectory,
                    "provider.json",
                    SearchOption.AllDirectories)
                : [];

            await File.AppendAllTextAsync(
                logPath,
                $"ManifestCount={manifests.Length}{Environment.NewLine}");

            foreach (string manifest in manifests)
            {
                await File.AppendAllTextAsync(
                    logPath,
                    $"Manifest={manifest}{Environment.NewLine}");
            }

            var catalog = new JsonProviderCatalog();

            var result = await catalog.DiscoverAsync(
                providersDirectory);

            await File.AppendAllTextAsync(
                logPath,
                $"Providers={result.Providers.Count}; Errors={result.Errors.Count}{Environment.NewLine}");

            Providers.Clear();
            DiscoveryErrors.Clear();

            foreach (var provider in result.Providers)
            {
                Providers.Add(
                    new ProviderItemViewModel
                    {
                        Name = provider.Name,
                        Version = provider.Version,
                        Category = provider.Category.ToString(),
                        Platforms = string.Join(", ", provider.Platforms),
                        Privileges = provider.RequiresAdministrator
                            ? "Administrateur"
                            : "Standard"
                    });
            }

            foreach (string error in result.Errors)
            {
                DiscoveryErrors.Add(error);

                await File.AppendAllTextAsync(
                    logPath,
                    $"ERROR={error}{Environment.NewLine}");
            }

            StatusMessage =
                $"{Providers.Count} provider(s) détecté(s), " +
                $"{DiscoveryErrors.Count} erreur(s).";
        }
        catch (Exception exception)
        {
            StatusMessage =
                $"Erreur : {exception.Message}";

            DiscoveryErrors.Add(exception.ToString());

            await File.AppendAllTextAsync(
                logPath,
                $"EXCEPTION={exception}{Environment.NewLine}");
        }
    }
}