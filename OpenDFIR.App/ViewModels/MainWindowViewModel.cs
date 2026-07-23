using System;
using System.Collections.ObjectModel;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Avalonia.Threading;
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
    private readonly DispatcherTimer _executionTimer;

    private string _statusMessage =
        "Initialisation d'OpenDFIR...";

    private string _portableRoot = string.Empty;
    private string _dataRoot = string.Empty;
    private string _selectedInputPath = string.Empty;
    private string _lastExecutionDirectory = string.Empty;
    private ProviderItemViewModel? _selectedProvider;
    private ProviderExecutionProfile? _selectedExecutionProfile;
    private bool _isProviderRunning;
    private bool _isCancellationRequested;
    private string _executionElapsed = "00:00:00";
    private DateTimeOffset _executionStartedAt;
    private CancellationTokenSource? _providerCancellationSource;

    public MainWindowViewModel()
    {
        RunProviderCommand = new AsyncRelayCommand(
            RunSelectedProviderAsync,
            CanRunSelectedProvider);

        CancelProviderCommand = new RelayCommand(
            CancelProvider,
            CanCancelProvider);

        _executionTimer = new DispatcherTimer
        {
            Interval = TimeSpan.FromSeconds(1)
        };

        _executionTimer.Tick += (_, _) =>
        {
            TimeSpan elapsed =
                DateTimeOffset.Now - _executionStartedAt;

            ExecutionElapsed = elapsed.ToString(@"hh\:mm\:ss");
        };

        _ = LoadProvidersAsync();
    }

    public ObservableCollection<ProviderItemViewModel> Providers { get; } = [];

    public ObservableCollection<string> DiscoveryErrors { get; } = [];

    public IAsyncRelayCommand RunProviderCommand { get; }

    public IRelayCommand CancelProviderCommand { get; }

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
            OnPropertyChanged(nameof(CanSelectDataRoot));
        }
    }

    public string DataRoot
    {
        get => _dataRoot;
        private set
        {
            if (_dataRoot == value)
            {
                return;
            }

            _dataRoot = value;
            OnPropertyChanged();
            OnPropertyChanged(nameof(DataRootFreeSpace));
        }
    }

    public string DataRootFreeSpace
    {
        get
        {
            if (string.IsNullOrWhiteSpace(DataRoot))
            {
                return string.Empty;
            }

            try
            {
                string? pathRoot = Path.GetPathRoot(DataRoot);

                if (string.IsNullOrWhiteSpace(pathRoot))
                {
                    return string.Empty;
                }

                var drive = new DriveInfo(pathRoot);
                double freeGigabytes =
                    drive.AvailableFreeSpace /
                    1024d /
                    1024d /
                    1024d;

                return $"{freeGigabytes:N2} Go libres";
            }
            catch (Exception)
            {
                return string.Empty;
            }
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
            _selectedInputPath = string.Empty;

            OnPropertyChanged();
            OnPropertyChanged(nameof(SelectedExecutionProfile));
            NotifyInputSelectionChanged();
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
            _selectedInputPath = string.Empty;
            OnPropertyChanged();
            NotifyInputSelectionChanged();
            RunProviderCommand.NotifyCanExecuteChanged();
        }
    }

    public string SelectedInputPath
    {
        get => _selectedInputPath;
        private set
        {
            if (_selectedInputPath == value)
            {
                return;
            }

            _selectedInputPath = value;
            OnPropertyChanged();
            RunProviderCommand.NotifyCanExecuteChanged();
        }
    }

    public bool ProfileRequiresInput =>
        SelectedExecutionProfile is
        {
            InputMode: not ProviderInputMode.None
        };

    public bool CanSelectProviderInput =>
        !IsProviderRunning &&
        ProfileRequiresInput;

    public string InputSelectionButtonText =>
        SelectedExecutionProfile?.InputMode ==
            ProviderInputMode.File
            ? "Choisir un fichier…"
            : "Choisir un dossier…";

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
            OnPropertyChanged(nameof(CanSelectDataRoot));
            OnPropertyChanged(nameof(CanChangeExecutionSelection));
            OnPropertyChanged(nameof(CanSelectProviderInput));
            RunProviderCommand.NotifyCanExecuteChanged();
            CancelProviderCommand.NotifyCanExecuteChanged();
        }
    }

    public bool IsCancellationRequested
    {
        get => _isCancellationRequested;
        private set
        {
            if (_isCancellationRequested == value)
            {
                return;
            }

            _isCancellationRequested = value;
            OnPropertyChanged();
            CancelProviderCommand.NotifyCanExecuteChanged();
        }
    }

    public string ExecutionElapsed
    {
        get => _executionElapsed;
        private set
        {
            if (_executionElapsed == value)
            {
                return;
            }

            _executionElapsed = value;
            OnPropertyChanged();
        }
    }

    public bool CanSelectDataRoot =>
        !IsProviderRunning &&
        !string.IsNullOrWhiteSpace(PortableRoot);

    public bool CanChangeExecutionSelection =>
        !IsProviderRunning;

    public void ReportCloseBlocked()
    {
        StatusMessage =
            "Fermeture bloquée pendant l'exécution. Attendez la fin " +
            "ou utilisez « Annuler proprement ».";
    }

    private bool CanCancelProvider()
    {
        return IsProviderRunning &&
               !IsCancellationRequested;
    }

    private void CancelProvider()
    {
        if (!CanCancelProvider())
        {
            return;
        }

        IsCancellationRequested = true;
        StatusMessage =
            "Annulation demandée : arrêt du provider et " +
            "finalisation des journaux…";

        _providerCancellationSource?.Cancel();
    }

    public bool TrySetDataRoot(string? configuredRoot)
    {
        if (!CanSelectDataRoot)
        {
            StatusMessage =
                "La destination ne peut pas être modifiée " +
                "pendant une exécution.";

            return false;
        }

        try
        {
            var resolver = new DataRootResolver();
            string resolvedRoot = resolver.Resolve(
                PortableRoot,
                configuredRoot);

            EnsureDataDirectories(resolvedRoot);

            DataRoot = resolvedRoot;
            StatusMessage =
                $"Destination des données : {DataRoot}";

            return true;
        }
        catch (Exception exception)
        {
            ReportDataRootSelectionError(exception.Message);
            return false;
        }
    }

    public void ReportDataRootSelectionError(string message)
    {
        StatusMessage =
            $"Destination des données invalide : {message}";

        DiscoveryErrors.Add(StatusMessage);
    }

    public bool TrySetProviderInputPath(string? selectedPath)
    {
        if (!CanSelectProviderInput ||
            SelectedExecutionProfile is null)
        {
            StatusMessage =
                "La source ne peut pas être modifiée " +
                "pour le profil actuel.";

            return false;
        }

        try
        {
            string inputPath = Path.GetFullPath(
                selectedPath
                ?? throw new ArgumentException(
                    "Aucun chemin local n'a été sélectionné."));

            if (SelectedExecutionProfile.InputMode ==
                    ProviderInputMode.File)
            {
                if (!File.Exists(inputPath))
                {
                    throw new FileNotFoundException(
                        "Le fichier source est introuvable.",
                        inputPath);
                }

                if (SelectedExecutionProfile
                        .AllowedExtensions.Count > 0 &&
                    !SelectedExecutionProfile.AllowedExtensions.Any(
                        extension =>
                            string.Equals(
                                NormalizeExtension(extension),
                                Path.GetExtension(inputPath),
                                StringComparison.OrdinalIgnoreCase)))
                {
                    throw new InvalidDataException(
                        "Le fichier sélectionné n'a pas une " +
                        "extension autorisée.");
                }
            }
            else if (!Directory.Exists(inputPath))
            {
                throw new DirectoryNotFoundException(
                    $"Le dossier source est introuvable : {inputPath}");
            }

            SelectedInputPath = inputPath;
            StatusMessage = $"Source sélectionnée : {inputPath}";

            return true;
        }
        catch (Exception exception)
        {
            ReportProviderInputSelectionError(exception.Message);
            return false;
        }
    }

    public void ReportProviderInputSelectionError(string message)
    {
        StatusMessage =
            $"Source d'analyse invalide : {message}";

        DiscoveryErrors.Add(StatusMessage);
    }

    private bool CanRunSelectedProvider()
    {
        if (IsProviderRunning ||
            SelectedProvider?.CanRun != true)
        {
            return false;
        }

        if (SelectedProvider.Manifest.ExecutionMode ==
            ProviderExecutionMode.Interactive)
        {
            return true;
        }

        return SelectedExecutionProfile is not null &&
               (!ProfileRequiresInput ||
                !string.IsNullOrWhiteSpace(SelectedInputPath));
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
        IsCancellationRequested = false;
        LastExecutionDirectory = string.Empty;
        ExecutionElapsed = "00:00:00";
        _executionStartedAt = DateTimeOffset.Now;
        _executionTimer.Start();

        _providerCancellationSource =
            new CancellationTokenSource();

        try
        {
            var context = new InvestigationContext
            {
                Investigator = Environment.UserName,
                EvidenceDirectory = Path.Combine(
                    DataRoot,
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
                DataRoot,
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
                        ProfileId = profile?.Id,
                        InputPath = profile?.InputMode ==
                                    ProviderInputMode.None
                            ? null
                            : SelectedInputPath
                    },
                    _providerCancellationSource.Token);

            LastExecutionDirectory =
                result.ExecutionDirectory;

            StatusMessage = result.IsSuccess
                ? $"{selected.Name} terminé avec succès."
                : $"{selected.Name} terminé avec le code " +
                  $"{result.Execution.ExitCode}.";
        }
        catch (Exception exception)
        {
            if (IsCancellationRequested)
            {
                StatusMessage =
                    $"{selected.Name} annulé. Les journaux et " +
                    "l'état d'exécution ont été conservés.";
            }
            else
            {
                StatusMessage =
                    $"Échec du lancement de {selected.Name} : " +
                    exception.Message;

                DiscoveryErrors.Add(exception.ToString());
            }
        }
        finally
        {
            _executionTimer.Stop();
            _providerCancellationSource?.Dispose();
            _providerCancellationSource = null;
            IsProviderRunning = false;
            IsCancellationRequested = false;
        }
    }

    private async Task LoadProvidersAsync()
    {
        try
        {
            var rootLocator = new PortableRootLocator();
            PortableRoot = rootLocator.FindRoot();

            var dataRootResolver = new DataRootResolver();
            string? dataRootWarning = null;

            try
            {
                DataRoot = dataRootResolver.Resolve(
                    PortableRoot);

                EnsureDataDirectories(DataRoot);
            }
            catch (Exception exception)
            {
                DataRoot = dataRootResolver.Resolve(
                    PortableRoot,
                    configuredRoot: null);

                EnsureDataDirectories(DataRoot);

                dataRootWarning =
                    $"La destination configurée par " +
                    $"{DataRootResolver.EnvironmentVariableName} " +
                    $"est indisponible ({exception.Message}). " +
                    $"Repli sur {DataRoot}.";
            }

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

            if (dataRootWarning is not null)
            {
                DiscoveryErrors.Add(dataRootWarning);
            }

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
                $"{DiscoveryErrors.Count} avertissement(s) ou " +
                $"erreur(s)." +
                (dataRootWarning is null
                    ? string.Empty
                    : $" Destination de repli : {DataRoot}");
        }
        catch (Exception exception)
        {
            StatusMessage =
                $"Erreur d'initialisation : {exception.Message}";

            DiscoveryErrors.Add(exception.ToString());
        }
    }

    private static void EnsureDataDirectories(
        string dataRoot)
    {
        Directory.CreateDirectory(
            Path.Combine(dataRoot, "executions"));

        Directory.CreateDirectory(
            Path.Combine(dataRoot, "exports"));
    }

    private void NotifyInputSelectionChanged()
    {
        OnPropertyChanged(nameof(SelectedInputPath));
        OnPropertyChanged(nameof(ProfileRequiresInput));
        OnPropertyChanged(nameof(CanSelectProviderInput));
        OnPropertyChanged(nameof(InputSelectionButtonText));
    }

    private static string NormalizeExtension(string extension)
    {
        string trimmed = extension.Trim();

        if (trimmed.StartsWith("*.", StringComparison.Ordinal))
        {
            return trimmed[1..];
        }

        return trimmed.StartsWith(".", StringComparison.Ordinal)
            ? trimmed
            : $".{trimmed}";
    }
}
