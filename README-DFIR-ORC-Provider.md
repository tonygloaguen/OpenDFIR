# DFIR-ORC — provider OpenDFIR

Cette évolution ajoute des profils de commande déclaratifs au manifeste des
providers. L'application ne construit pas une ligne de commande libre : elle
transmet uniquement l'identifiant du profil choisi au Provider Host.

Le provider `dfir-orc` contient deux profils :

- `inspect-keys` : appelle `/Keys` sans collecte ;
- `system-info` : sélectionne explicitement `OpenDFIRProbe` et produit une
  archive contenant `systeminfo.csv`.

Le binaire attendu est local et ne doit pas être ajouté au dépôt :

```text
E:\Forensic\Tools\DFIR-ORC\configured\DFIR-ORC-OpenDFIR.exe
```

SHA-256 attendu :

```text
A04E2CBE450B08AB5C4BFAEF225969CFA5356DD8503111B386E098EA3D7F81EE
```

Les deux fichiers XML ayant servi à produire ce binaire sont versionnés dans
`providers/dfir-orc/config`. Ils ne contiennent ni secret, ni outil tiers, ni
configuration de téléversement réseau.

## Installation du manifeste portable

Depuis la racine du dépôt :

```powershell
.\scripts\Initialize-PortableLayout.ps1 -PortableRoot E:\Forensic
```

Le script copie les manifestes versionnés vers la racine portable. Une absence
de signature Authenticode pour ce binaire DFIR-ORC produit un avertissement ; un
hash incorrect ou une signature invalide bloque l'installation.

## Validation

```powershell
dotnet build .\OpenDFIR.slnx

if ($LASTEXITCODE -eq 0) {
    dotnet test .\OpenDFIR.slnx --no-build
}

if ($LASTEXITCODE -eq 0) {
    $env:OPENDFIR_ROOT = "E:\Forensic"
    dotnet run --project .\OpenDFIR.App\OpenDFIR.App.csproj --no-build
}
```

Dans l'application, sélectionner `DFIR-ORC OpenDFIR`, puis commencer par le
profil `Inspecter la configuration`. Le profil `Collecter les informations
système` doit toujours être sélectionné explicitement.

Chaque exécution produit notamment :

- `context.json` ;
- `stdout.log` et `stderr.log` ;
- `execution.json`, avec le profil et les arguments résolus ;
- `artifacts.json`, avec le SHA-256 des sorties du provider ;
- les archives et rapports produits par DFIR-ORC.
