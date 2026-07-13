$ErrorActionPreference = "Stop"

Set-Location "E:\Forensic\Sources\OpenDFIR"
$Solution = (Resolve-Path ".\OpenDFIR.slnx").Path

Write-Host "=== OpenDFIR - Cloture Sprint 1 ===" -ForegroundColor Cyan

# 1. Contrats de signature
@'
namespace OpenDFIR.Contracts.Enums;

public enum SignatureValidationStatus
{
    NotApplicable,
    Valid,
    NotSigned,
    Invalid,
    Error
}
'@ | Set-Content ".\OpenDFIR.Contracts\Enums\SignatureValidationStatus.cs" -Encoding UTF8

@'
using OpenDFIR.Contracts.Enums;

namespace OpenDFIR.Contracts.Models;

public sealed class SignatureValidationResult
{
    public required SignatureValidationStatus Status { get; init; }

    public required string Details { get; init; }

    public bool IsValid => Status == SignatureValidationStatus.Valid;
}
'@ | Set-Content ".\OpenDFIR.Contracts\Models\SignatureValidationResult.cs" -Encoding UTF8

# 2. Signature interface
@'
using OpenDFIR.Contracts.Models;

namespace OpenDFIR.Core.Interfaces;

public interface ISignatureService
{
    Task<SignatureValidationResult> ValidateAsync(
        string filePath,
        CancellationToken cancellationToken = default);
}
'@ | Set-Content ".\OpenDFIR.Core\Interfaces\ISignatureService.cs" -Encoding UTF8

# 3. Résultat validation provider
@'
using OpenDFIR.Contracts.Enums;

namespace OpenDFIR.Contracts.Models;

public sealed class ProviderValidationResult
{
    public required ProviderManifest Provider { get; init; }

    public required string ExecutablePath { get; init; }

    public required ValidationState PlatformState { get; init; }

    public required ValidationState FileState { get; init; }

    public required ValidationState HashState { get; init; }

    public required ValidationState SignatureState { get; init; }

    public required ValidationState PrivilegeState { get; init; }

    public IReadOnlyList<string> Messages { get; init; } = [];

    public bool HasBlockingError =>
        PlatformState == ValidationState.Error ||
        FileState == ValidationState.Error ||
        HashState != ValidationState.Ok ||
        SignatureState == ValidationState.Error;

    public bool HasWarning =>
        SignatureState == ValidationState.Warning ||
        PrivilegeState == ValidationState.Warning;

    public bool IsReady => !HasBlockingError;

    public ValidationState OverallState =>
        HasBlockingError
            ? ValidationState.Error
            : HasWarning
                ? ValidationState.Warning
                : ValidationState.Ok;
}
'@ | Set-Content ".\OpenDFIR.Contracts\Models\ProviderValidationResult.cs" -Encoding UTF8

# 4. Service Authenticode Windows
@'
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text.Json;
using OpenDFIR.Contracts.Enums;
using OpenDFIR.Contracts.Models;
using OpenDFIR.Core.Interfaces;

namespace OpenDFIR.Infrastructure.Services;

public sealed class WindowsSignatureService : ISignatureService
{
    public async Task<SignatureValidationResult> ValidateAsync(
        string filePath,
        CancellationToken cancellationToken = default)
    {
        if (!RuntimeInformation.IsOSPlatform(OSPlatform.Windows))
        {
            return new SignatureValidationResult
            {
                Status = SignatureValidationStatus.NotApplicable,
                Details = "Signature Authenticode non applicable sur cette plateforme."
            };
        }

        string escapedPath = filePath.Replace("'", "''");

        string command =
            "$s = Get-AuthenticodeSignature -LiteralPath '" +
            escapedPath +
            "'; [pscustomobject]@{Status=$s.Status.ToString();" +
            "Subject=if($s.SignerCertificate){$s.SignerCertificate.Subject}else{''}} " +
            "| ConvertTo-Json -Compress";

        var startInfo = new ProcessStartInfo
        {
            FileName = "powershell.exe",
            Arguments =
                "-NoProfile -NonInteractive -ExecutionPolicy Bypass -Command \"" +
                command.Replace("\"", "\\\"") +
                "\"",
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
            CreateNoWindow = true
        };

        try
        {
            using Process process = Process.Start(startInfo)
                ?? throw new InvalidOperationException(
                    "Impossible de démarrer PowerShell.");

            string stdout = await process.StandardOutput.ReadToEndAsync(
                cancellationToken);

            string stderr = await process.StandardError.ReadToEndAsync(
                cancellationToken);

            await process.WaitForExitAsync(cancellationToken);

            if (process.ExitCode != 0)
            {
                return new SignatureValidationResult
                {
                    Status = SignatureValidationStatus.Error,
                    Details = string.IsNullOrWhiteSpace(stderr)
                        ? "Échec de la vérification Authenticode."
                        : stderr.Trim()
                };
            }

            using JsonDocument document = JsonDocument.Parse(stdout);

            string status = document.RootElement
                .GetProperty("Status")
                .GetString() ?? "UnknownError";

            string subject = document.RootElement
                .TryGetProperty("Subject", out JsonElement element)
                    ? element.GetString() ?? string.Empty
                    : string.Empty;

            SignatureValidationStatus mappedStatus = status switch
            {
                "Valid" => SignatureValidationStatus.Valid,
                "NotSigned" => SignatureValidationStatus.NotSigned,
                "HashMismatch" => SignatureValidationStatus.Invalid,
                "NotTrusted" => SignatureValidationStatus.Invalid,
                "PublisherMismatch" => SignatureValidationStatus.Invalid,
                _ => SignatureValidationStatus.Error
            };

            return new SignatureValidationResult
            {
                Status = mappedStatus,
                Details = string.IsNullOrWhiteSpace(subject)
                    ? $"Status={status}"
                    : $"Status={status}; Signataire={subject}"
            };
        }
        catch (Exception exception)
        {
            return new SignatureValidationResult
            {
                Status = SignatureValidationStatus.Error,
                Details = exception.Message
            };
        }
    }
}
'@ | Set-Content ".\OpenDFIR.Infrastructure\Services\WindowsSignatureService.cs" -Encoding UTF8

# 5. Validation provider
@'
using OpenDFIR.Contracts.Enums;
using OpenDFIR.Contracts.Models;
using OpenDFIR.Core.Interfaces;

namespace OpenDFIR.Infrastructure.Services;

public sealed class ProviderValidationService : IProviderValidationService
{
    private readonly IPlatformService _platformService;
    private readonly IHashService _hashService;
    private readonly ISignatureService _signatureService;

    public ProviderValidationService(
        IPlatformService platformService,
        IHashService hashService,
        ISignatureService signatureService)
    {
        _platformService = platformService;
        _hashService = hashService;
        _signatureService = signatureService;
    }

    public async Task<ProviderValidationResult> ValidateAsync(
        ProviderManifest provider,
        string portableRoot,
        CancellationToken cancellationToken = default)
    {
        List<string> messages = [];

        string platformKey =
            _platformService.CurrentPlatform == SupportedPlatform.Windows
                ? "windows"
                : "linux";

        ValidationState platformState =
            provider.Platforms.Contains(_platformService.CurrentPlatform)
                ? ValidationState.Ok
                : ValidationState.Error;

        if (platformState == ValidationState.Error)
        {
            messages.Add($"Plateforme non prise en charge : {platformKey}.");
        }

        provider.EntryPoints.TryGetValue(
            platformKey,
            out string? relativeEntryPoint);

        string executablePath = string.IsNullOrWhiteSpace(relativeEntryPoint)
            ? string.Empty
            : Path.GetFullPath(
                Path.Combine(portableRoot, relativeEntryPoint));

        ValidationState fileState =
            !string.IsNullOrWhiteSpace(executablePath) &&
            File.Exists(executablePath)
                ? ValidationState.Ok
                : ValidationState.Error;

        if (fileState == ValidationState.Error)
        {
            messages.Add($"Exécutable introuvable : {executablePath}");
        }

        ValidationState hashState = ValidationState.NotApplicable;

        if (fileState == ValidationState.Ok)
        {
            provider.Sha256.TryGetValue(
                platformKey,
                out string? expectedHash);

            if (string.IsNullOrWhiteSpace(expectedHash))
            {
                hashState = ValidationState.Error;
                messages.Add("Aucun SHA-256 attendu dans le manifeste.");
            }
            else
            {
                string actualHash =
                    await _hashService.ComputeSha256Async(
                        executablePath,
                        cancellationToken);

                hashState = string.Equals(
                    actualHash,
                    expectedHash,
                    StringComparison.OrdinalIgnoreCase)
                        ? ValidationState.Ok
                        : ValidationState.Error;

                messages.Add(hashState == ValidationState.Ok
                    ? $"SHA-256 conforme : {actualHash}"
                    : $"SHA-256 différent. Attendu={expectedHash}; Réel={actualHash}");
            }
        }

        ValidationState signatureState = ValidationState.NotApplicable;

        if (fileState == ValidationState.Ok)
        {
            SignatureValidationResult signature =
                await _signatureService.ValidateAsync(
                    executablePath,
                    cancellationToken);

            signatureState = signature.Status switch
            {
                SignatureValidationStatus.Valid => ValidationState.Ok,
                SignatureValidationStatus.NotSigned => ValidationState.Warning,
                SignatureValidationStatus.NotApplicable => ValidationState.NotApplicable,
                SignatureValidationStatus.Invalid => ValidationState.Error,
                SignatureValidationStatus.Error => ValidationState.Error,
                _ => ValidationState.Error
            };

            messages.Add(signature.Details);
        }

        ValidationState privilegeState =
            !provider.RequiresAdministrator
                ? ValidationState.NotApplicable
                : _platformService.IsAdministrator()
                    ? ValidationState.Ok
                    : ValidationState.Warning;

        messages.Add(privilegeState switch
        {
            ValidationState.Ok => "Privilèges administrateur disponibles.",
            ValidationState.Warning => "Élévation administrateur requise au lancement.",
            _ => "Privilèges administrateur non requis."
        });

        return new ProviderValidationResult
        {
            Provider = provider,
            ExecutablePath = executablePath,
            PlatformState = platformState,
            FileState = fileState,
            HashState = hashState,
            SignatureState = signatureState,
            PrivilegeState = privilegeState,
            Messages = messages
        };
    }
}
'@ | Set-Content ".\OpenDFIR.Infrastructure\Services\ProviderValidationService.cs" -Encoding UTF8

# 6. ProviderItemViewModel
@'
using OpenDFIR.Contracts.Enums;

namespace OpenDFIR.App.ViewModels;

public sealed class ProviderItemViewModel
{
    public required string Name { get; init; }

    public required string Version { get; init; }

    public required string Category { get; init; }

    public required string Platforms { get; init; }

    public required string Privileges { get; init; }

    public required string Availability { get; init; }

    public required string Integrity { get; init; }

    public required string Signature { get; init; }

    public required string Executable { get; init; }

    public required string Details { get; init; }

    public bool IsReady { get; init; }

    public static string StateToText(ValidationState state) =>
        state switch
        {
            ValidationState.Ok => "OK",
            ValidationState.Warning => "Avertissement",
            ValidationState.Error => "Erreur",
            ValidationState.NotApplicable => "N/A",
            _ => "Inconnu"
        };
}
'@ | Set-Content ".\OpenDFIR.App\ViewModels\ProviderItemViewModel.cs" -Encoding UTF8

# 7. MainWindowViewModel
@'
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
'@ | Set-Content ".\OpenDFIR.App\ViewModels\MainWindowViewModel.cs" -Encoding UTF8

# 8. Interface complète Sprint 1
@'
<Window
    xmlns="https://github.com/avaloniaui"
    xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml"
    xmlns:vm="using:OpenDFIR.App.ViewModels"
    x:Class="OpenDFIR.App.Views.MainWindow"
    x:DataType="vm:MainWindowViewModel"
    Title="OpenDFIR"
    Width="1200"
    Height="760"
    MinWidth="950"
    MinHeight="620"
    WindowStartupLocation="CenterScreen">

    <Grid RowDefinitions="Auto,Auto,*,Auto"
          Margin="24">

        <StackPanel Grid.Row="0"
                    Spacing="5"
                    Margin="0,0,0,20">

            <TextBlock Text="OpenDFIR"
                       FontSize="30"
                       FontWeight="Bold"/>

            <TextBlock Text="Orchestrateur portable DFIR Windows / Linux"
                       FontSize="15"
                       Opacity="0.7"/>

            <TextBlock Text="{Binding PortableRoot}"
                       FontFamily="Consolas"
                       FontSize="12"
                       Opacity="0.6"/>
        </StackPanel>

        <Border Grid.Row="1"
                Padding="14"
                Margin="0,0,0,18"
                CornerRadius="6"
                BorderThickness="1"
                BorderBrush="#808080">

            <TextBlock Text="{Binding StatusMessage}"
                       FontWeight="SemiBold"/>
        </Border>

        <Grid Grid.Row="2"
              ColumnDefinitions="2.2*,*"
              ColumnSpacing="18">

            <Grid Grid.Column="0"
                  RowDefinitions="2*,Auto"
                  RowSpacing="14">

                <Border Grid.Row="0"
                        Padding="16"
                        CornerRadius="6"
                        BorderThickness="1"
                        BorderBrush="#808080">

                    <Grid RowDefinitions="Auto,*">

                        <TextBlock Grid.Row="0"
                                   Text="Providers détectés"
                                   FontSize="20"
                                   FontWeight="SemiBold"
                                   Margin="0,0,0,14"/>

                        <DataGrid Grid.Row="1"
                                  ItemsSource="{Binding Providers}"
                                  SelectedItem="{Binding SelectedProvider}"
                                  AutoGenerateColumns="False"
                                  IsReadOnly="True"
                                  SelectionMode="Single"
                                  GridLinesVisibility="Horizontal">

                            <DataGrid.Columns>
                                <DataGridTextColumn Header="Nom"
                                                    Binding="{Binding Name}"
                                                    Width="2*"/>
                                <DataGridTextColumn Header="Disponibilité"
                                                    Binding="{Binding Availability}"
                                                    Width="1.5*"/>
                                <DataGridTextColumn Header="Intégrité"
                                                    Binding="{Binding Integrity}"
                                                    Width="*"/>
                                <DataGridTextColumn Header="Signature"
                                                    Binding="{Binding Signature}"
                                                    Width="*"/>
                                <DataGridTextColumn Header="Plateforme"
                                                    Binding="{Binding Platforms}"
                                                    Width="*"/>
                                <DataGridTextColumn Header="Privilèges"
                                                    Binding="{Binding Privileges}"
                                                    Width="*"/>
                            </DataGrid.Columns>
                        </DataGrid>
                    </Grid>
                </Border>

                <Border Grid.Row="1"
                        Padding="16"
                        CornerRadius="6"
                        BorderThickness="1"
                        BorderBrush="#808080">

                    <Grid ColumnDefinitions="Auto,*"
                          RowDefinitions="Auto,Auto,Auto,Auto"
                          ColumnSpacing="18"
                          RowSpacing="7">

                        <TextBlock Grid.Row="0"
                                   Grid.ColumnSpan="2"
                                   Text="Détails du provider"
                                   FontSize="18"
                                   FontWeight="SemiBold"
                                   Margin="0,0,0,6"/>

                        <TextBlock Grid.Row="1"
                                   Grid.Column="0"
                                   Text="Version"
                                   FontWeight="SemiBold"/>
                        <TextBlock Grid.Row="1"
                                   Grid.Column="1"
                                   Text="{Binding SelectedProvider.Version}"/>

                        <TextBlock Grid.Row="2"
                                   Grid.Column="0"
                                   Text="Exécutable"
                                   FontWeight="SemiBold"/>
                        <TextBlock Grid.Row="2"
                                   Grid.Column="1"
                                   Text="{Binding SelectedProvider.Executable}"
                                   FontFamily="Consolas"
                                   TextWrapping="Wrap"/>

                        <TextBlock Grid.Row="3"
                                   Grid.Column="0"
                                   Text="Validation"
                                   FontWeight="SemiBold"
                                   VerticalAlignment="Top"/>
                        <TextBlock Grid.Row="3"
                                   Grid.Column="1"
                                   Text="{Binding SelectedProvider.Details}"
                                   FontFamily="Consolas"
                                   TextWrapping="Wrap"/>
                    </Grid>
                </Border>
            </Grid>

            <Border Grid.Column="1"
                    Padding="16"
                    CornerRadius="6"
                    BorderThickness="1"
                    BorderBrush="#808080">

                <Grid RowDefinitions="Auto,*">

                    <TextBlock Grid.Row="0"
                               Text="Erreurs de découverte"
                               FontSize="20"
                               FontWeight="SemiBold"
                               Margin="0,0,0,14"/>

                    <ListBox Grid.Row="1"
                             ItemsSource="{Binding DiscoveryErrors}"/>
                </Grid>
            </Border>
        </Grid>

        <TextBlock Grid.Row="3"
                   Text="OpenDFIR — Sprint 1"
                   Margin="0,18,0,0"
                   HorizontalAlignment="Right"
                   Opacity="0.6"/>
    </Grid>
</Window>
'@ | Set-Content ".\OpenDFIR.App\Views\MainWindow.axaml" -Encoding UTF8

# 9. Tests de signature simulés simples via résultat métier
@'
using OpenDFIR.Contracts.Enums;
using OpenDFIR.Contracts.Models;

namespace OpenDFIR.Tests.Core;

public sealed class ProviderValidationResultTests
{
    [Fact]
    public void IsReady_IsTrue_WhenOnlySignatureIsUnsigned()
    {
        var result = new ProviderValidationResult
        {
            Provider = CreateProvider(),
            ExecutablePath = "tool.exe",
            PlatformState = ValidationState.Ok,
            FileState = ValidationState.Ok,
            HashState = ValidationState.Ok,
            SignatureState = ValidationState.Warning,
            PrivilegeState = ValidationState.Ok
        };

        Assert.True(result.IsReady);
        Assert.True(result.HasWarning);
        Assert.Equal(ValidationState.Warning, result.OverallState);
    }

    [Fact]
    public void IsReady_IsFalse_WhenSignatureIsInvalid()
    {
        var result = new ProviderValidationResult
        {
            Provider = CreateProvider(),
            ExecutablePath = "tool.exe",
            PlatformState = ValidationState.Ok,
            FileState = ValidationState.Ok,
            HashState = ValidationState.Ok,
            SignatureState = ValidationState.Error,
            PrivilegeState = ValidationState.Ok
        };

        Assert.False(result.IsReady);
        Assert.True(result.HasBlockingError);
    }

    private static ProviderManifest CreateProvider() =>
        new()
        {
            Id = "test",
            Name = "Test",
            Version = "1.0",
            Category = ProviderCategory.Analysis,
            Platforms = [SupportedPlatform.Windows],
            EntryPoints = new Dictionary<string, string>
            {
                ["windows"] = "tool.exe"
            }
        };
}
'@ | Set-Content ".\OpenDFIR.Tests\Core\ProviderValidationResultTests.cs" -Encoding UTF8

# 10. Documentation Sprint 1
@'
# Sprint 1 — Provider discovery and validation

## Status

Completed.

## Delivered capabilities

- portable-root discovery;
- recursive `provider.json` discovery;
- manifest deserialization and business validation;
- current-platform validation;
- executable resolution;
- SHA-256 integrity validation;
- Windows Authenticode validation;
- unsigned versus invalid-signature distinction;
- administrator requirement reporting;
- provider details panel;
- automated tests.

## Readiness rules

A provider is ready when:

- the current platform is supported;
- the executable exists;
- its SHA-256 matches the manifest;
- its digital signature is not invalid.

An unsigned executable is reported as a warning but remains usable when its SHA-256 is compliant.

## Sherlock expected result

```text
Availability: Ready or Ready with warning
Integrity: OK
Signature: OK or Warning
Platform: Windows
Privileges: OK or elevation required
```

## Security rationale

SHA-256 is a blocking integrity requirement. A missing or mismatched expected hash prevents readiness. An invalid Authenticode signature is blocking. A genuinely unsigned executable is non-blocking but visible.
'@ | Set-Content ".\docs\sprint-01-provider-validation.md" -Encoding UTF8

# 11. Build/tests
dotnet format $Solution
dotnet build $Solution

if ($LASTEXITCODE -ne 0) {
    throw "Compilation en échec."
}

dotnet test $Solution

if ($LASTEXITCODE -ne 0) {
    throw "Tests en échec."
}

Write-Host ""
Write-Host "SPRINT 1 CLOTURE AVEC SUCCES" -ForegroundColor Green
Write-Host 'Lancez : dotnet run --project ".\OpenDFIR.App\OpenDFIR.App.csproj"' -ForegroundColor Cyan
