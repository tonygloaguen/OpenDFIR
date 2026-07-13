$ErrorActionPreference = "Stop"

$Root = "E:\Forensic\Sources\OpenDFIR"
Set-Location $Root
$Solution = (Resolve-Path ".\OpenDFIR.slnx").Path

Write-Host "=== OpenDFIR - Finalisation Sprint 1 ===" -ForegroundColor Cyan

# 0. Junction de développement vers Sherlock (aucune copie du binaire)
$JunctionParent = ".\tools\windows"
$JunctionPath = Join-Path $JunctionParent "sherlock-disk-imager"
$SherlockSource = "E:\Forensic\Tools\sherlock-disk-imager"

New-Item -ItemType Directory -Force $JunctionParent | Out-Null

if (-not (Test-Path $JunctionPath)) {
    if (-not (Test-Path $SherlockSource)) {
        throw "Sherlock introuvable : $SherlockSource"
    }

    New-Item -ItemType Junction -Path $JunctionPath -Target $SherlockSource | Out-Null
    Write-Host "Junction créée : $JunctionPath -> $SherlockSource" -ForegroundColor Green
}

# 1. Contrats
New-Item -ItemType Directory -Force `
    ".\OpenDFIR.Contracts\Enums",
    ".\OpenDFIR.Contracts\Models",
    ".\OpenDFIR.Core\Interfaces",
    ".\OpenDFIR.Infrastructure\Services",
    ".\OpenDFIR.Tests\Core" | Out-Null

@'
namespace OpenDFIR.Contracts.Enums;

public enum ValidationState
{
    Ok,
    Warning,
    Error,
    NotApplicable
}
'@ | Set-Content ".\OpenDFIR.Contracts\Enums\ValidationState.cs" -Encoding UTF8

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

    public ValidationState OverallState
    {
        get
        {
            ValidationState[] states =
            [
                PlatformState,
                FileState,
                HashState,
                SignatureState,
                PrivilegeState
            ];

            if (states.Contains(ValidationState.Error))
            {
                return ValidationState.Error;
            }

            if (states.Contains(ValidationState.Warning))
            {
                return ValidationState.Warning;
            }

            return ValidationState.Ok;
        }
    }

    public bool IsReady => OverallState == ValidationState.Ok;
}
'@ | Set-Content ".\OpenDFIR.Contracts\Models\ProviderValidationResult.cs" -Encoding UTF8

# 2. Interfaces
@'
using OpenDFIR.Contracts.Models;

namespace OpenDFIR.Core.Interfaces;

public interface IProviderValidationService
{
    Task<ProviderValidationResult> ValidateAsync(
        ProviderManifest provider,
        string portableRoot,
        CancellationToken cancellationToken = default);
}
'@ | Set-Content ".\OpenDFIR.Core\Interfaces\IProviderValidationService.cs" -Encoding UTF8

@'
namespace OpenDFIR.Core.Interfaces;

public interface ISignatureService
{
    Task<(bool IsSupported, bool IsValid, string Details)> ValidateAsync(
        string filePath,
        CancellationToken cancellationToken = default);
}
'@ | Set-Content ".\OpenDFIR.Core\Interfaces\ISignatureService.cs" -Encoding UTF8

# 3. Services
@'
using System.Runtime.InteropServices;
using System.Security.Principal;
using OpenDFIR.Contracts.Enums;
using OpenDFIR.Core.Interfaces;

namespace OpenDFIR.Infrastructure.Services;

public sealed class PlatformService : IPlatformService
{
    public SupportedPlatform CurrentPlatform =>
        RuntimeInformation.IsOSPlatform(OSPlatform.Windows)
            ? SupportedPlatform.Windows
            : SupportedPlatform.Linux;

    public bool IsAdministrator()
    {
        if (RuntimeInformation.IsOSPlatform(OSPlatform.Windows))
        {
            using WindowsIdentity identity = WindowsIdentity.GetCurrent();
            var principal = new WindowsPrincipal(identity);

            return principal.IsInRole(
                WindowsBuiltInRole.Administrator);
        }

        return string.Equals(
            Environment.UserName,
            "root",
            StringComparison.Ordinal);
    }
}
'@ | Set-Content ".\OpenDFIR.Infrastructure\Services\PlatformService.cs" -Encoding UTF8

@'
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text.Json;
using OpenDFIR.Core.Interfaces;

namespace OpenDFIR.Infrastructure.Services;

public sealed class WindowsSignatureService : ISignatureService
{
    public async Task<(bool IsSupported, bool IsValid, string Details)> ValidateAsync(
        string filePath,
        CancellationToken cancellationToken = default)
    {
        if (!RuntimeInformation.IsOSPlatform(OSPlatform.Windows))
        {
            return (false, false, "Signature Authenticode non applicable.");
        }

        string escapedPath = filePath.Replace("'", "''");

        string command =
            "$s = Get-AuthenticodeSignature -LiteralPath '" +
            escapedPath +
            "'; [pscustomobject]@{Status=$s.Status.ToString();" +
            "Subject=$s.SignerCertificate.Subject} | ConvertTo-Json -Compress";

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
            return (
                true,
                false,
                string.IsNullOrWhiteSpace(stderr)
                    ? "Échec de la vérification Authenticode."
                    : stderr.Trim());
        }

        using JsonDocument document = JsonDocument.Parse(stdout);

        string status = document.RootElement
            .GetProperty("Status")
            .GetString() ?? "Unknown";

        string subject = document.RootElement
            .TryGetProperty("Subject", out JsonElement element)
                ? element.GetString() ?? string.Empty
                : string.Empty;

        return (
            true,
            string.Equals(status, "Valid", StringComparison.OrdinalIgnoreCase),
            $"Status={status}; Signataire={subject}");
    }
}
'@ | Set-Content ".\OpenDFIR.Infrastructure\Services\WindowsSignatureService.cs" -Encoding UTF8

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
            messages.Add(
                $"Plateforme non prise en charge : {platformKey}.");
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
            messages.Add(
                $"Exécutable introuvable : {executablePath}");
        }

        ValidationState hashState = ValidationState.NotApplicable;

        if (fileState == ValidationState.Ok)
        {
            provider.Sha256.TryGetValue(
                platformKey,
                out string? expectedHash);

            if (string.IsNullOrWhiteSpace(expectedHash))
            {
                hashState = ValidationState.Warning;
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

                if (hashState == ValidationState.Error)
                {
                    messages.Add(
                        $"SHA-256 différent. Attendu={expectedHash}; Réel={actualHash}");
                }
            }
        }

        ValidationState signatureState = ValidationState.NotApplicable;

        if (fileState == ValidationState.Ok)
        {
            var signature =
                await _signatureService.ValidateAsync(
                    executablePath,
                    cancellationToken);

            signatureState = !signature.IsSupported
                ? ValidationState.NotApplicable
                : signature.IsValid
                    ? ValidationState.Ok
                    : ValidationState.Warning;

            messages.Add(signature.Details);
        }

        ValidationState privilegeState =
            !provider.RequiresAdministrator
                ? ValidationState.NotApplicable
                : _platformService.IsAdministrator()
                    ? ValidationState.Ok
                    : ValidationState.Warning;

        if (privilegeState == ValidationState.Warning)
        {
            messages.Add(
                "Ce provider nécessite des privilèges administrateur.");
        }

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

# 4. ViewModel ligne provider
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

    public required string Status { get; init; }

    public required string Executable { get; init; }

    public required string HashStatus { get; init; }

    public required string SignatureStatus { get; init; }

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

# 5. ViewModel principal
@'
using System;
using System.Collections.ObjectModel;
using System.IO;
using System.Threading.Tasks;
using OpenDFIR.Infrastructure.Services;

namespace OpenDFIR.App.ViewModels;

public sealed class MainWindowViewModel : ViewModelBase
{
    private string _statusMessage = "Initialisation d'OpenDFIR...";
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

            string providersDirectory =
                Path.Combine(PortableRoot, "providers");

            var catalog = new JsonProviderCatalog();
            var result = await catalog.DiscoverAsync(
                providersDirectory);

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

                Providers.Add(
                    new ProviderItemViewModel
                    {
                        Name = provider.Name,
                        Version = provider.Version,
                        Category = provider.Category.ToString(),
                        Platforms = string.Join(", ", provider.Platforms),
                        Privileges = provider.RequiresAdministrator
                            ? "Administrateur"
                            : "Standard",
                        Status = validation.IsReady
                            ? "Prêt"
                            : ProviderItemViewModel.StateToText(
                                validation.OverallState),
                        Executable = validation.ExecutablePath,
                        HashStatus =
                            ProviderItemViewModel.StateToText(
                                validation.HashState),
                        SignatureStatus =
                            ProviderItemViewModel.StateToText(
                                validation.SignatureState),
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
'@ | Set-Content ".\OpenDFIR.App\ViewModels\MainWindowViewModel.cs" -Encoding UTF8

# 6. Interface - suppression diagnostic rouge et ajout colonnes Sprint 1
$XamlPath = ".\OpenDFIR.App\Views\MainWindow.axaml"
$Xaml = Get-Content $XamlPath -Raw

$Xaml = $Xaml -replace '(?s)\s*<TextBlock Text="\{Binding\}".*?/>', ''

$OldColumns = @'
                            <DataGridTextColumn
                                Header="Nom"
                                Binding="{Binding Name}"
                                Width="2*"/>

                            <DataGridTextColumn
                                Header="Version"
                                Binding="{Binding Version}"
                                Width="*"/>

                            <DataGridTextColumn
                                Header="Catégorie"
                                Binding="{Binding Category}"
                                Width="*"/>

                            <DataGridTextColumn
                                Header="Plateformes"
                                Binding="{Binding Platforms}"
                                Width="*"/>

                            <DataGridTextColumn
                                Header="Privilèges"
                                Binding="{Binding Privileges}"
                                Width="*"/>
'@

$NewColumns = @'
                            <DataGridTextColumn
                                Header="Nom"
                                Binding="{Binding Name}"
                                Width="2*"/>

                            <DataGridTextColumn
                                Header="État"
                                Binding="{Binding Status}"
                                Width="*"/>

                            <DataGridTextColumn
                                Header="SHA-256"
                                Binding="{Binding HashStatus}"
                                Width="*"/>

                            <DataGridTextColumn
                                Header="Signature"
                                Binding="{Binding SignatureStatus}"
                                Width="*"/>

                            <DataGridTextColumn
                                Header="Plateforme"
                                Binding="{Binding Platforms}"
                                Width="*"/>

                            <DataGridTextColumn
                                Header="Privilèges"
                                Binding="{Binding Privileges}"
                                Width="*"/>
'@

if ($Xaml.Contains($OldColumns)) {
    $Xaml = $Xaml.Replace($OldColumns, $NewColumns)
}
else {
    Write-Warning "Bloc de colonnes non remplacé automatiquement. Vérifiez MainWindow.axaml."
}

Set-Content $XamlPath $Xaml -Encoding UTF8

# 7. Tests
@'
using OpenDFIR.Contracts.Enums;
using OpenDFIR.Contracts.Models;
using OpenDFIR.Infrastructure.Services;

namespace OpenDFIR.Tests.Core;

public sealed class ProviderValidationServiceTests
{
    [Fact]
    public async Task ValidateAsync_ReturnsError_WhenExecutableIsMissing()
    {
        var provider = new ProviderManifest
        {
            Id = "missing",
            Name = "Missing",
            Version = "1.0",
            Category = ProviderCategory.Analysis,
            Platforms = [SupportedPlatform.Windows],
            EntryPoints = new Dictionary<string, string>
            {
                ["windows"] = "missing.exe"
            }
        };

        var service = new ProviderValidationService(
            new PlatformService(),
            new Sha256HashService(),
            new WindowsSignatureService());

        var result = await service.ValidateAsync(
            provider,
            Path.GetTempPath());

        Assert.Equal(
            ValidationState.Error,
            result.FileState);

        Assert.False(result.IsReady);
    }
}
'@ | Set-Content ".\OpenDFIR.Tests\Core\ProviderValidationServiceTests.cs" -Encoding UTF8

# 8. Documentation sprint
New-Item -ItemType Directory -Force ".\docs" | Out-Null

@'
# Sprint 1 — Discovery and provider validation

## Goal

Discover providers and determine whether they are ready to run.

## Validation steps

- manifest loaded;
- current platform supported;
- entry point resolved;
- executable present;
- SHA-256 compliant;
- Authenticode signature checked on Windows;
- administrator requirement checked.

## Expected Sherlock result

```text
Sherlock Disk Imager
Status: Ready
SHA-256: OK
Signature: OK
Platform: Windows
Privileges: Administrator
```

## Development layout

The project keeps external forensic binaries outside Git.

During development, the Sherlock tool folder is exposed through a local NTFS junction:

```text
tools/windows/sherlock-disk-imager
    -> E:\Forensic\Tools\sherlock-disk-imager
```

The binary must not be committed unless its license explicitly permits redistribution.
'@ | Set-Content ".\docs\sprint-01-provider-validation.md" -Encoding UTF8

# 9. Ignore external tool contents, keep folder structure/documentation
$GitIgnorePath = ".\.gitignore"
$GitIgnore = Get-Content $GitIgnorePath -Raw -ErrorAction SilentlyContinue

if ($GitIgnore -notmatch '(?m)^tools/\*\*$') {
    Add-Content $GitIgnorePath "`ntools/**`n!tools/README.md`n" -Encoding UTF8
}

@'
# External tools

This directory is intentionally excluded from Git.

OpenDFIR discovers and validates external forensic tools, but does not redistribute third-party binaries by default. Place or link tools here according to each provider manifest and the relevant software license.
'@ | Set-Content ".\tools\README.md" -Encoding UTF8

# 10. Format/build/test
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
Write-Host "SPRINT 1 TERMINE" -ForegroundColor Green
Write-Host "Lancez :" -ForegroundColor Cyan
Write-Host 'dotnet run --project ".\OpenDFIR.App\OpenDFIR.App.csproj"'
