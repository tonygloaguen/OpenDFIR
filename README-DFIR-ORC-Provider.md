# DFIR-ORC — provider OpenDFIR

Cette évolution ajoute des profils de commande déclaratifs au manifeste des
providers. L'application ne construit pas une ligne de commande libre : elle
transmet uniquement l'identifiant du profil choisi au Provider Host.

Le provider `dfir-orc` contient trois profils :

- `inspect-keys` : appelle `/Keys` sans collecte ;
- `system-info` : sélectionne explicitement `OpenDFIRProbe` et produit une
  archive contenant `systeminfo.csv` ;
- `collect-core-evtx` : sélectionne explicitement `OpenDFIREventLogs` et
  collecte au maximum six journaux Windows configurés.

Le binaire attendu est local et ne doit pas être ajouté au dépôt :

```text
E:\Forensic\Tools\DFIR-ORC\configured\DFIR-ORC-OpenDFIR-v2.exe
```

SHA-256 attendu :

```text
55FDEFBFF39D5B1A7A03260648BC36AACDA58D71FA7433DFCE24843BAA359C9A
```

Les trois fichiers XML ayant servi à produire ce binaire sont versionnés dans
`providers/dfir-orc/config-v2`. Ils ne contiennent ni secret, ni outil tiers, ni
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
profil `Inspecter la configuration`. Les profils de collecte doivent toujours
être sélectionnés explicitement. Les journaux EVTX peuvent contenir des données
personnelles ou sensibles et doivent être traités comme des éléments de preuve.

Chaque exécution produit notamment :

- `context.json` ;
- `stdout.log` et `stderr.log` ;
- `execution.json`, avec le profil et les arguments résolus ;
- `artifacts.json`, avec le SHA-256 des sorties du provider ;
- les archives et rapports produits par DFIR-ORC.
