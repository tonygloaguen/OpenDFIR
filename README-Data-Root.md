# Destination des données OpenDFIR

OpenDFIR distingue désormais deux racines :

- la racine portable contient l'application, les manifestes et les outils ;
- la racine des données reçoit les résultats des investigations.

Par défaut, les deux racines sont identiques. Le bouton **Choisir…** permet de
sélectionner un autre disque ou dossier avant de lancer un provider.

Si `F:\OpenDFIR-Data` est sélectionné, OpenDFIR crée et utilise :

```text
F:\OpenDFIR-Data\executions
F:\OpenDFIR-Data\exports
```

La modification ne concerne que les nouvelles exécutions. Les workspaces déjà
créés ne sont ni déplacés ni supprimés.

## Configuration avant le lancement

La destination peut aussi être déclarée avec une variable d'environnement :

```powershell
$env:OPENDFIR_ROOT = "E:\Forensic"
$env:OPENDFIR_DATA_ROOT = "F:\OpenDFIR-Data"

dotnet run --project .\OpenDFIR.App\OpenDFIR.App.csproj
```

`OPENDFIR_DATA_ROOT` doit contenir un chemin absolu. Le choix effectué dans
l'interface s'applique à la session en cours et remplace la destination initiale.

Si la variable désigne un lecteur absent ou un dossier inaccessible, OpenDFIR
ne bloque pas son initialisation. Il utilise temporairement la racine portable,
affiche un avertissement et permet de choisir une autre destination dans
l'interface.

Le choix de la destination ne modifie pas la source de collecte. Par exemple,
le profil DFIR-ORC `collect-core-evtx` continue de collecter les journaux du
Windows actif et écrit son workspace sur la racine des données sélectionnée.
