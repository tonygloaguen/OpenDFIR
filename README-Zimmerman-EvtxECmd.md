# Zimmerman EvtxECmd — provider OpenDFIR

Le provider `zimmerman-evtx` exécute localement `EvtxECmd.exe` sans shell et
sans téléchargement. Il accepte une source explicitement sélectionnée dans
l'interface :

- un fichier `.evtx` ;
- un dossier contenant des fichiers EVTX, analysé récursivement.

Quatre profils sont déclarés dans le manifeste :

- `file-csv` ;
- `directory-csv` ;
- `file-json-full` ;
- `directory-json-full`.

Chaque exécution utilise un workspace isolé :

```text
<data-root>\executions\zimmerman-evtx\<execution-id>\
├── context.json
├── execution.json
├── artifacts.json
├── stdout.log
├── stderr.log
├── temp\
└── results\
```

Les chemins de la source, du dossier `Maps`, du workspace et du dossier de
résultats sont transmis à `ProcessStartInfo.ArgumentList`. Aucune ligne de
commande libre n'est construite.

## Installation portable attendue

Le binaire tiers n'est pas versionné dans le dépôt. Le dossier complet doit
être présent sous la racine portable :

```text
Tools\Zimmerman\net9\EvtxeCmd\
├── EvtxECmd.exe
├── EvtxECmd.dll
├── EvtxECmd.runtimeconfig.json
└── Maps\
```

Le manifeste utilise uniquement ce chemin relatif :

```text
Tools/Zimmerman/net9/EvtxeCmd/EvtxECmd.exe
```

Version validée : `2026.5.0`.

SHA-256 attendu :

```text
DE169B2AC7F6B1E54A684E0CDDDA30223651937B75941B21EA53A98F5A2502EE
```

Signature Authenticode attendue : `Valid`, signataire `ZimTech LLC`.

## Installation du manifeste

Depuis la racine du dépôt :

```powershell
.\scripts\Initialize-PortableLayout.ps1 `
    -PortableRoot E:\Forensic
```

Le script copie le manifeste vers la racine portable et vérifie le binaire,
ses dépendances, son empreinte et sa signature.

## Validation fonctionnelle

Commencer avec le profil `Analyser un fichier EVTX vers CSV` et sélectionner
un fichier `.evtx` de test. Le bouton d'exécution reste désactivé tant qu'une
source locale valide n'a pas été sélectionnée.

La réussite attendue est :

- `status: completed` ;
- `exitCode: 0` ;
- `profileId: file-csv` ;
- `inputPath` égal au fichier sélectionné ;
- au moins un artefact CSV sous `results\`, avec son SHA-256.

Les journaux EVTX et leurs exports peuvent contenir des données personnelles
ou sensibles. Ils restent locaux dans la destination de données choisie.
