$ErrorActionPreference = "Stop"

$Root = "E:\Forensic\Sources\OpenDFIR"
Set-Location $Root

$Solution = (Resolve-Path ".\OpenDFIR.slnx").Path
$ContractsProject = ".\OpenDFIR.Contracts\OpenDFIR.Contracts.csproj"

Write-Host "=== Création de OpenDFIR.Contracts ===" -ForegroundColor Cyan

if (-not (Test-Path $ContractsProject)) {
    dotnet new classlib `
        -n OpenDFIR.Contracts `
        -f net10.0

    dotnet sln $Solution add $ContractsProject
}

Remove-Item `
    ".\OpenDFIR.Contracts\Class1.cs" `
    -ErrorAction SilentlyContinue

New-Item -ItemType Directory -Force `
    ".\OpenDFIR.Contracts\Models",
    ".\OpenDFIR.Contracts\Enums" |
    Out-Null

Write-Host "=== Déplacement des contrats ===" -ForegroundColor Cyan

$Moves = @{
    ".\OpenDFIR.Core\Models\ProviderManifest.cs" =
        ".\OpenDFIR.Contracts\Models\ProviderManifest.cs"

    ".\OpenDFIR.Core\Models\Artifact.cs" =
        ".\OpenDFIR.Contracts\Models\Artifact.cs"

    ".\OpenDFIR.Core\Models\ProviderExecutionResult.cs" =
        ".\OpenDFIR.Contracts\Models\ProviderExecutionResult.cs"

    ".\OpenDFIR.Core\Models\ProviderCatalogResult.cs" =
        ".\OpenDFIR.Contracts\Models\ProviderCatalogResult.cs"

    ".\OpenDFIR.Core\Enums\ProviderCategory.cs" =
        ".\OpenDFIR.Contracts\Enums\ProviderCategory.cs"

    ".\OpenDFIR.Core\Enums\SupportedPlatform.cs" =
        ".\OpenDFIR.Contracts\Enums\SupportedPlatform.cs"
}

foreach ($Source in $Moves.Keys) {
    $Destination = $Moves[$Source]

    if (Test-Path $Source) {
        Move-Item `
            -Path $Source `
            -Destination $Destination `
            -Force

        Write-Host "Déplacé : $Source"
    }
    elseif (Test-Path $Destination) {
        Write-Host "Déjà déplacé : $Destination"
    }
    else {
        throw "Fichier introuvable : $Source"
    }
}

Write-Host "=== Correction des namespaces ===" -ForegroundColor Cyan

Get-ChildItem `
    ".\OpenDFIR.Contracts" `
    -Filter "*.cs" `
    -Recurse |
ForEach-Object {
    $Content = Get-Content $_.FullName -Raw

    $Content = $Content.Replace(
        "OpenDFIR.Core.Models",
        "OpenDFIR.Contracts.Models"
    )

    $Content = $Content.Replace(
        "OpenDFIR.Core.Enums",
        "OpenDFIR.Contracts.Enums"
    )

    Set-Content `
        -Path $_.FullName `
        -Value $Content `
        -Encoding UTF8
}

Write-Host "=== Correction des références dans le code ===" -ForegroundColor Cyan

$ProjectsToUpdate = @(
    ".\OpenDFIR.Core",
    ".\OpenDFIR.Infrastructure",
    ".\OpenDFIR.App",
    ".\OpenDFIR.Tests"
)

foreach ($ProjectDirectory in $ProjectsToUpdate) {
    Get-ChildItem `
        $ProjectDirectory `
        -Filter "*.cs" `
        -Recurse |
    ForEach-Object {
        $Content = Get-Content $_.FullName -Raw

        $Content = $Content.Replace(
            "OpenDFIR.Core.Models",
            "OpenDFIR.Contracts.Models"
        )

        $Content = $Content.Replace(
            "OpenDFIR.Core.Enums",
            "OpenDFIR.Contracts.Enums"
        )

        Set-Content `
            -Path $_.FullName `
            -Value $Content `
            -Encoding UTF8
    }
}

Write-Host "=== Ajout des références de projets ===" -ForegroundColor Cyan

$References = @(
    @{
        Project = ".\OpenDFIR.Core\OpenDFIR.Core.csproj"
        Reference = $ContractsProject
    },
    @{
        Project = ".\OpenDFIR.Infrastructure\OpenDFIR.Infrastructure.csproj"
        Reference = $ContractsProject
    },
    @{
        Project = ".\OpenDFIR.App\OpenDFIR.App.csproj"
        Reference = $ContractsProject
    },
    @{
        Project = ".\OpenDFIR.Tests\OpenDFIR.Tests.csproj"
        Reference = $ContractsProject
    }
)

foreach ($Item in $References) {
    dotnet add $Item.Project reference $Item.Reference
}

Write-Host "=== Nettoyage des dossiers vides ===" -ForegroundColor Cyan

$OldFolders = @(
    ".\OpenDFIR.Core\Models",
    ".\OpenDFIR.Core\Enums"
)

foreach ($Folder in $OldFolders) {
    if (
        (Test-Path $Folder) -and
        -not (Get-ChildItem $Folder -Force)
    ) {
        Remove-Item $Folder -Force
    }
}

Write-Host "=== Formatage, compilation et tests ===" -ForegroundColor Cyan

dotnet format $Solution
dotnet build $Solution

if ($LASTEXITCODE -ne 0) {
    throw "La compilation a échoué."
}

dotnet test $Solution

if ($LASTEXITCODE -ne 0) {
    throw "Les tests ont échoué."
}

Write-Host ""
Write-Host "MIGRATION REUSSIE" -ForegroundColor Green
Write-Host "OpenDFIR.Contracts est opérationnel." -ForegroundColor Green
