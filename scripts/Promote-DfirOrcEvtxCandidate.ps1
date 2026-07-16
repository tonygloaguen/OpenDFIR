[CmdletBinding()]
param(
    [Parameter(Mandatory)]
    [ValidateNotNullOrEmpty()]
    [string]$PortableRoot
)

$ErrorActionPreference = 'Stop'

$portableRootPath = [System.IO.Path]::GetFullPath(
    $PortableRoot)

$configuredRoot = Join-Path `
    $portableRootPath `
    'Tools\DFIR-ORC\configured'

$candidatePath = Join-Path `
    $configuredRoot `
    'DFIR-ORC-OpenDFIR-v2-candidate.exe'

$destinationPath = Join-Path `
    $configuredRoot `
    'DFIR-ORC-OpenDFIR-v2.exe'

$expectedHash =
    '55FDEFBFF39D5B1A7A03260648BC36AACDA58D71FA7433DFCE24843BAA359C9A'

if (-not (Test-Path -LiteralPath $candidatePath -PathType Leaf)) {
    throw "Candidat DFIR-ORC introuvable : $candidatePath"
}

$candidateHash = (Get-FileHash `
    -LiteralPath $candidatePath `
    -Algorithm SHA256).Hash

if ($candidateHash -ne $expectedHash) {
    throw "SHA-256 candidat non conforme : $candidateHash"
}

if (Test-Path -LiteralPath $destinationPath -PathType Leaf) {
    $existingHash = (Get-FileHash `
        -LiteralPath $destinationPath `
        -Algorithm SHA256).Hash

    if ($existingHash -ne $expectedHash) {
        throw "Un binaire v2 différent existe déjà : $destinationPath"
    }

    Write-Host 'DFIR-ORC v2 est déjà promu et conforme.' `
        -ForegroundColor Green

    return
}

Copy-Item `
    -LiteralPath $candidatePath `
    -Destination $destinationPath

$promotedHash = (Get-FileHash `
    -LiteralPath $destinationPath `
    -Algorithm SHA256).Hash

if ($promotedHash -ne $expectedHash) {
    throw "Échec de la vérification après copie : $promotedHash"
}

$signature = Get-AuthenticodeSignature `
    -LiteralPath $destinationPath

if ($signature.Status -eq 'NotSigned') {
    Write-Warning 'DFIR-ORC v2 est non signé, avec un SHA-256 conforme.'
}
elseif ($signature.Status -ne 'Valid') {
    throw "Signature DFIR-ORC v2 non valide : $($signature.Status)"
}

Write-Host 'DFIR-ORC v2 promu avec succès.' `
    -ForegroundColor Green

[PSCustomObject]@{
    FullName = $destinationPath
    SHA256 = $promotedHash
    SignatureStatus = $signature.Status
} | Format-List
