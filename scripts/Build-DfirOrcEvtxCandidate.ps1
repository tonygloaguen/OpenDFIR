[CmdletBinding()]
param(
    [Parameter(Mandatory)]
    [ValidateNotNullOrEmpty()]
    [string]$PortableRoot,

    [switch]$Force
)

$ErrorActionPreference = 'Stop'

function Invoke-CapturedProcess {
    param(
        [Parameter(Mandatory)]
        [string]$FilePath,

        [Parameter(Mandatory)]
        [string[]]$ArgumentList,

        [Parameter(Mandatory)]
        [string]$WorkingDirectory,

        [Parameter(Mandatory)]
        [string]$StandardOutputPath,

        [Parameter(Mandatory)]
        [string]$StandardErrorPath
    )

    $startInfo = [System.Diagnostics.ProcessStartInfo]::new()
    $startInfo.FileName = $FilePath
    $startInfo.WorkingDirectory = $WorkingDirectory
    $startInfo.UseShellExecute = $false
    $startInfo.CreateNoWindow = $true
    $startInfo.RedirectStandardOutput = $true
    $startInfo.RedirectStandardError = $true

    foreach ($argument in $ArgumentList) {
        [void]$startInfo.ArgumentList.Add($argument)
    }

    $process = [System.Diagnostics.Process]::new()
    $process.StartInfo = $startInfo

    if (-not $process.Start()) {
        throw "Impossible de démarrer $FilePath"
    }

    $stdoutTask = $process.StandardOutput.ReadToEndAsync()
    $stderrTask = $process.StandardError.ReadToEndAsync()

    $process.WaitForExit()

    $stdout = $stdoutTask.GetAwaiter().GetResult()
    $stderr = $stderrTask.GetAwaiter().GetResult()

    [System.IO.File]::WriteAllText(
        $StandardOutputPath,
        $stdout,
        [System.Text.UTF8Encoding]::new($false))

    [System.IO.File]::WriteAllText(
        $StandardErrorPath,
        $stderr,
        [System.Text.UTF8Encoding]::new($false))

    $exitCode = $process.ExitCode
    $process.Dispose()

    [PSCustomObject]@{
        ExitCode = $exitCode
        StandardOutput = $stdout
        StandardError = $stderr
    }
}

$sourceRoot = [System.IO.Path]::GetFullPath(
    (Join-Path $PSScriptRoot '..'))

$portableRootPath = [System.IO.Path]::GetFullPath(
    $PortableRoot)

$orcRoot = Join-Path $portableRootPath 'Tools\DFIR-ORC'
$orcExe = Join-Path $orcRoot 'DFIR-ORC.exe'

$configRoot = Join-Path `
    $sourceRoot `
    'providers\dfir-orc\config-v2'

$embedConfig = Join-Path `
    $configRoot `
    'DFIR-ORC_embed.xml'

$configuredRoot = Join-Path $orcRoot 'configured'

$candidateExe = Join-Path `
    $configuredRoot `
    'DFIR-ORC-OpenDFIR-v2-candidate.exe'

$validationRoot = Join-Path `
    (Join-Path $portableRootPath 'Temp\OpenDFIR') `
    ('dfir-orc-evtx-candidate-' +
        (Get-Date -Format 'yyyyMMdd-HHmmss'))

$tempRoot = Join-Path $validationRoot 'temp'

New-Item -ItemType Directory -Path $configuredRoot -Force |
    Out-Null

New-Item -ItemType Directory -Path $tempRoot -Force |
    Out-Null

if (-not (Test-Path -LiteralPath $orcExe -PathType Leaf)) {
    throw "Binaire source DFIR-ORC introuvable : $orcExe"
}

$expectedSourceHash =
    'BC5D4243A806E002887C7702B7BE2BB66E406E8C0CFD33566916674998B82E0A'

$sourceHash = (Get-FileHash `
    -LiteralPath $orcExe `
    -Algorithm SHA256).Hash

if ($sourceHash -ne $expectedSourceHash) {
    throw "SHA-256 du binaire source inattendu : $sourceHash"
}

if ((Test-Path -LiteralPath $candidateExe) -and -not $Force) {
    throw "Le candidat existe déjà : $candidateExe. Utilisez -Force pour le remplacer."
}

$buildArguments = @(
    'ToolEmbed'
    "/embed=$embedConfig"
    "/out=$candidateExe"
)

if ($Force) {
    $buildArguments += '/force'
}

$buildStdout = Join-Path $validationRoot 'configure.stdout.log'
$buildStderr = Join-Path $validationRoot 'configure.stderr.log'

Write-Host 'Création du candidat DFIR-ORC EVTX...' `
    -ForegroundColor Cyan

$build = Invoke-CapturedProcess `
    -FilePath $orcExe `
    -ArgumentList $buildArguments `
    -WorkingDirectory $configRoot `
    -StandardOutputPath $buildStdout `
    -StandardErrorPath $buildStderr

if ($build.ExitCode -ne 0) {
    Write-Host $build.StandardOutput
    Write-Host $build.StandardError
    throw "ToolEmbed a échoué avec le code $($build.ExitCode)."
}

if (-not (Test-Path -LiteralPath $candidateExe -PathType Leaf)) {
    throw "Le binaire candidat n'a pas été créé."
}

$candidateHash = (Get-FileHash `
    -LiteralPath $candidateExe `
    -Algorithm SHA256).Hash

$signature = Get-AuthenticodeSignature `
    -LiteralPath $candidateExe

$keysStdout = Join-Path $validationRoot 'keys.stdout.log'
$keysStderr = Join-Path $validationRoot 'keys.stderr.log'

$keys = Invoke-CapturedProcess `
    -FilePath $candidateExe `
    -ArgumentList @(
        '/Keys'
        "/out=$validationRoot"
        "/TempDir=$tempRoot"
    ) `
    -WorkingDirectory $validationRoot `
    -StandardOutputPath $keysStdout `
    -StandardErrorPath $keysStderr

if ($keys.ExitCode -ne 0) {
    Write-Host $keys.StandardOutput
    Write-Host $keys.StandardError
    throw "/Keys a échoué avec le code $($keys.ExitCode)."
}

$requiredMarkers = @(
    '[ ] OpenDFIRProbe'
    '[ ] OpenDFIREventLogs'
    '[X] SystemInfo'
    '[X] CollectCoreEventLogs'
)

foreach ($marker in $requiredMarkers) {
    if (-not $keys.StandardOutput.Contains($marker)) {
        throw "Marqueur /Keys absent : $marker"
    }
}

Write-Host "`n=== Candidat validé sans collecte ===" `
    -ForegroundColor Green

[PSCustomObject]@{
    FullName = $candidateExe
    Length = (Get-Item -LiteralPath $candidateExe).Length
    Version = (Get-Item -LiteralPath $candidateExe).VersionInfo.FileVersion
    SHA256 = $candidateHash
    SignatureStatus = $signature.Status
    KeysExitCode = $keys.ExitCode
    ValidationDirectory = $validationRoot
} | Format-List

Write-Host "`n=== /Keys ===" -ForegroundColor Cyan
Write-Host $keys.StandardOutput

if (-not [string]::IsNullOrWhiteSpace($keys.StandardError)) {
    Write-Host "`n=== STDERR /Keys ===" -ForegroundColor Yellow
    Write-Host $keys.StandardError
}
