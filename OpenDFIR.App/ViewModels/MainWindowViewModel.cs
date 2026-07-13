using System;
using System.Collections.ObjectModel;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using OpenDFIR.Infrastructure.Services;

namespace OpenDFIR.App.ViewModels;

public sealed class MainWindowViewModel : ViewModelBase
{
    private string _statusMessage = "Initialisation d'OpenDFIR...";
    private string _portableRoot = string.Empty;
    private ProviderItemViewModel? _selectedProvider;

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

    public ProviderItemViewModel? SelectedProvider
    {
        get => _selectedProvider;
        set
        {
            if (ReferenceEquals(_selectedProvider, value))
            {
                return;
            }

            _selectedProvider = value;
            OnPropertyChanged();
        }
    }

    private async Task LoadProvidersAsync()
    {
        try
        {
            var rootLocator = new PortableRootLocator();
            PortableRoot = rootLocator.FindRoot();

            string providersDirectory =
                Path.Combine(PortableRoot, "providers");

            var catalog = new JsonProviderCatalog();
            var result = await catalog.DiscoverAsync(providersDirectory);

            var validator = new ProviderValidationService(
                new PlatformService(),
                new Sha256HashService(),
                new WindowsSignatureService());

            Providers.Clear();
            DiscoveryErrors.Clear();

            foreach (var provider in result.Providers)
            {
                var validation = await validator.ValidateAsync(
                    provider,
                    PortableRoot);

                string availability = validation.IsReady
                    ? validation.HasWarning
                        ? "Prêt avec avertissement"
                        : "Prêt"
                    : "Indisponible";

                Providers.Add(
                    new ProviderItemViewModel
                    {
                        Name = provider.Name,
                        Version = provider.Version,
                        Category = provider.Category.ToString(),
                        Platforms = string.Join(", ", provider.Platforms),
                        Privileges = provider.RequiresAdministrator
                            ? ProviderItemViewModel.StateToText(
                                validation.PrivilegeState)
                            : "Non requis",
                        Availability = availability,
                        Integrity = ProviderItemViewModel.StateToText(
                            validation.HashState),
                        Signature = ProviderItemViewModel.StateToText(
                            validation.SignatureState),
                        Executable = validation.ExecutablePath,
                        Details = string.Join(
                            Environment.NewLine,
                            validation.Messages),
                        IsReady = validation.IsReady
                    });
            }

            foreach (string error in result.Errors)
            {
                DiscoveryErrors.Add(error);
            }

            SelectedProvider = Providers.FirstOrDefault();

            int readyCount = Providers.Count(provider => provider.IsReady);

            StatusMessage =
                $"{Providers.Count} provider(s) détecté(s), " +
                $"{readyCount} prêt(s), " +
                $"{DiscoveryErrors.Count} erreur(s) de découverte.";
        }
        catch (Exception exception)
        {
            StatusMessage =
                $"Erreur d'initialisation : {exception.Message}";

            DiscoveryErrors.Add(exception.ToString());
        }
    }
}
