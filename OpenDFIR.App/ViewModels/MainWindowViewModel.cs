using System;
using System.Collections.ObjectModel;
using System.IO;
using System.Threading.Tasks;
using OpenDFIR.Infrastructure.Services;

namespace OpenDFIR.App.ViewModels;

public sealed class MainWindowViewModel : ViewModelBase
{
    private string _statusMessage =
        "Initialisation d'OpenDFIR...";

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
        try
        {
            var rootLocator = new PortableRootLocator();

            PortableRoot = rootLocator.FindRoot();

            string providersDirectory = Path.Combine(
                PortableRoot,
                "providers");

            var catalog = new JsonProviderCatalog();

            var result = await catalog.DiscoverAsync(
                providersDirectory);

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
                        Platforms = string.Join(
                            ", ",
                            provider.Platforms),
                        Privileges =
                            provider.RequiresAdministrator
                                ? "Administrateur"
                                : "Standard"
                    });
            }

            foreach (string error in result.Errors)
            {
                DiscoveryErrors.Add(error);
            }

            StatusMessage =
                $"{Providers.Count} provider(s) détecté(s), " +
                $"{DiscoveryErrors.Count} erreur(s).";
        }
        catch (Exception exception)
        {
            StatusMessage =
                $"Erreur d'initialisation : {exception.Message}";

            DiscoveryErrors.Add(exception.ToString());
        }
    }
}
