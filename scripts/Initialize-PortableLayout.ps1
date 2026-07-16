[CmdletBinding()]
param(
    [Parameter(Mandatory)]
    [ValidateNotNullOrEmpty()]
    [string]$PortableRoot
)

$ErrorActionPreference = 'Stop'

$sourceRoot = [System.IO.Path]::GetFullPath(
    (Join-Path $PSScriptRoot '..'))

$resolvedPortableRoot = [System.IO.Path]::GetFullPath(
    $PortableRoot)

$directories = @(
    $resolvedPortableRoot
    (Join-Path $resolvedPortableRoot 'Tools')
    (Join-Path $resolvedPortableRoot 'providers')
    (Join-Path $resolvedPortableRoot 'executions')
    (Join-Path $resolvedPortableRoot 'exports')
)

foreach ($directory in $directories) {
    New-Item `
        -ItemType Directory `
        -Path $directory `
        -Force |
        Out-Null
}

$marker = [ordered]@{
    application = 'OpenDFIR'
    formatVersion = 1
    portableRoot = $true
    role = 'runtimeRoot'
}

$markerPath = Join-Path `
    $resolvedPortableRoot `
    '.opendfir-root.json'

$marker |
    ConvertTo-Json |
    Set-Content `
        -LiteralPath $markerPath `
        -Encoding utf8

$providerSource = Join-Path `
    $sourceRoot `
    'providers\sherlock-disk-imager\provider.json'

$providerDestinationDirectory = Join-Path `
    $resolvedPortableRoot `
    'providers\sherlock-disk-imager'

New-Item `
    -ItemType Directory `
    -Path $providerDestinationDirectory `
    -Force |
    Out-Null

Copy-Item `
    -LiteralPath $providerSource `
    -Destination (Join-Path `
        $providerDestinationDirectory `
        'provider.json') `
    -Force

$sherlockPath = Join-Path `
    $resolvedPortableRoot `
    'Tools\sherlock-disk-imager\sherlock-disk-imager.exe'

$expectedHash =
    '3EF75DB02B91A56D666E1291E72893194039AA63E6E89C79703D1F60AC70D498'

Write-Host "Racine portable : $resolvedPortableRoot"
Write-Host "Marqueur       : $markerPath"
Write-Host "Provider       : $providerDestinationDirectory"

if (-not (Test-Path -LiteralPath $sherlockPath -PathType Leaf)) {
    Write-Warning "Sherlock est absent : $sherlockPath"
    Write-Warning 'OpenDFIR démarrera normalement, mais le provider sera indisponible.'
    return
}

$actualHash = (Get-FileHash `
    -LiteralPath $sherlockPath `
    -Algorithm SHA256).Hash

if ($actualHash -ne $expectedHash) {
    throw "SHA-256 Sherlock non conforme. Attendu=$expectedHash; Réel=$actualHash"
}

$signature = Get-AuthenticodeSignature `
    -LiteralPath $sherlockPath

if ($signature.Status -ne 'Valid') {
    throw "Signature Sherlock non valide : $($signature.Status)"
}

Write-Host 'Sherlock : présence, SHA-256 et Authenticode validés.' `
    -ForegroundColor Green
