using System;
using System.Collections.ObjectModel;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.Input;
using OpenDFIR.Contracts.Enums;
using OpenDFIR.Contracts.Models;
using OpenDFIR.Infrastructure.Services;
using OpenDFIR.Investigation.Models;
using OpenDFIR.ProviderHost.Models;
using OpenDFIR.ProviderHost.Services;

namespace OpenDFIR.App.ViewModels;

public sealed class MainWindowViewModel : ViewModelBase
{
    private readonly PlatformService _platformService = new();

    private string _statusMessage =
        "Initialisation d'OpenDFIR...";

    private string _portableRoot = string.Empty;
    private string _lastExecutionDirectory = string.Empty;
    private ProviderItemViewModel? _selectedProvider;
    private ProviderExecutionProfile? _selectedExecutionProfile;
    private bool _isProviderRunning;

    public MainWindowViewModel()
    {
        RunProviderCommand = new AsyncRelayCommand(
            RunSelectedProviderAsync,
            CanRunSelectedProvider);

        _ = LoadProvidersAsync();
    }

    public ObservableCollection<ProviderItemViewModel> Providers { get; } = [];

    public ObservableCollection<string> DiscoveryErrors { get; } = [];

    public IAsyncRelayCommand RunProviderCommand { get; }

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

    public string LastExecutionDirectory
    {
        get => _lastExecutionDirectory;
        private set
        {
            if (_lastExecutionDirectory == value)
            {
                return;
            }

            _lastExecutionDirectory = value;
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
            _selectedExecutionProfile =
                value?.Manifest.ExecutionProfiles.FirstOrDefault();

            OnPropertyChanged();
            OnPropertyChanged(nameof(SelectedExecutionProfile));
            OnPropertyChanged(nameof(RunButtonText));
            RunProviderCommand.NotifyCanExecuteChanged();
        }
    }

    public ProviderExecutionProfile? SelectedExecutionProfile
    {
        get => _selectedExecutionProfile;
        set
        {
            if (ReferenceEquals(
                    _selectedExecutionProfile,
                    value))
            {
                return;
            }

            _selectedExecutionProfile = value;
            OnPropertyChanged();
            RunProviderCommand.NotifyCanExecuteChanged();
        }
    }

    public string RunButtonText =>
        SelectedProvider?.Manifest.ExecutionMode ==
            ProviderExecutionMode.Interactive
            ? "Lancer l'application"
            : "Exécuter le profil";

    public bool IsProviderRunning
    {
        get => _isProviderRunning;
        private set
        {
            if (_isProviderRunning == value)
            {
                return;
            }

            _isProviderRunning = value;
            OnPropertyChanged();
            RunProviderCommand.NotifyCanExecuteChanged();
        }
    }

    private bool CanRunSelectedProvider()
    {
        if (IsProviderRunning ||
            SelectedProvider?.CanRun != true)
        {
            return false;
        }

        return SelectedProvider.Manifest.ExecutionMode ==
               ProviderExecutionMode.Interactive ||
               SelectedExecutionProfile is not null;
    }

    private async Task RunSelectedProviderAsync()
    {
        ProviderItemViewModel? selected =
            SelectedProvider;

        if (selected is null || !selected.CanRun)
        {
            return;
        }

        ProviderExecutionProfile? profile =
            selected.Manifest.ExecutionMode ==
                ProviderExecutionMode.CommandLine
                ? SelectedExecutionProfile
                : null;

        if (selected.Manifest.ExecutionMode ==
                ProviderExecutionMode.CommandLine &&
            profile is null)
        {
            return;
        }

        if (selected.Manifest.RequiresAdministrator &&
            !_platformService.IsAdministrator())
        {
            StatusMessage =
                "Ce provider exige des privilèges administrateur. " +
                "Relancez OpenDFIR en tant qu'administrateur.";

            return;
        }

        IsProviderRunning = true;
        LastExecutionDirectory = string.Empty;

        try
        {
            var context = new InvestigationContext
            {
                Investigator = Environment.UserName,
                EvidenceDirectory = Path.Combine(
                    PortableRoot,
                    "exports")
            };

            context.Metadata["launchMode"] =
                selected.Manifest.ExecutionMode.ToString();

            context.Metadata["providerId"] =
                selected.Manifest.Id;

            if (profile is not null)
            {
                context.Metadata["profileId"] = profile.Id;
            }

            string executionsRoot = Path.Combine(
                PortableRoot,
                "executions");

            var host = new ProviderHostService(
                new ProcessProviderRunner());

            StatusMessage = profile is null
                ? $"{selected.Name} est lancé. " +
                  "Fermez le provider pour finaliser le journal d'exécution."
                : $"Exécution de {selected.Name} — {profile.Name}...";

            ProviderHostResult result =
                await host.RunAsync(
                    new ProviderRunRequest
                    {
                        Provider = selected.Manifest,
                        PortableRoot = PortableRoot,
                        ExecutionsRoot = executionsRoot,
                        InvestigationContext = context,
                        ProfileId = profile?.Id
                    });

            LastExecutionDirectory =
                result.ExecutionDirectory;

            StatusMessage = result.IsSuccess
                ? $"{selected.Name} terminé avec succès."
                : $"{selected.Name} terminé avec le code " +
                  $"{result.Execution.ExitCode}.";
        }
        catch (Exception exception)
        {
            StatusMessage =
                $"Échec du lancement de {selected.Name} : " +
                exception.Message;

            DiscoveryErrors.Add(exception.ToString());
        }
        finally
        {
            IsProviderRunning = false;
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
            var result = await catalog.DiscoverAsync(
                providersDirectory);

            var validator = new ProviderValidationService(
                _platformService,
                new Sha256HashService(),
                new WindowsSignatureService());

            Providers.Clear();
            DiscoveryErrors.Clear();

            foreach (var provider in result.Providers)
            {
                var validation =
                    await validator.ValidateAsync(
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
                        Manifest = provider,
                        Name = provider.Name,
                        Version = provider.Version,
                        Category = provider.Category.ToString(),
                        Platforms = string.Join(
                            ", ",
                            provider.Platforms),
                        Privileges = provider.RequiresAdministrator
                            ? ProviderItemViewModel.StateToText(
                                validation.PrivilegeState)
                            : "Non requis",
                        ExecutionMode =
                            provider.ExecutionMode.ToString(),
                        LaunchHint = provider.ExecutionMode ==
                                     ProviderExecutionMode.Interactive
                            ? "Lancement interactif contrôlé. " +
                              "Aucune opération n'est démarrée automatiquement."
                            : provider.ExecutionProfiles.Count > 0
                                ? "Sélectionnez un profil explicite. " +
                                  "Les arguments sont déclarés dans le manifeste."
                                : "Ce provider nécessite un profil de commande " +
                                  "avant de pouvoir être exécuté.",
                        Availability = availability,
                        Integrity =
                            ProviderItemViewModel.StateToText(
                                validation.HashState),
                        Signature =
                            ProviderItemViewModel.StateToText(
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

            SelectedProvider =
                Providers.FirstOrDefault();

            int readyCount = Providers.Count(
                provider => provider.IsReady);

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
