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
