# OpenDFIR Provider Host

## Objectif

Le Provider Host constitue la couche d’exécution générique des outils externes intégrés à OpenDFIR.

Il ne contient aucune logique propre à Sherlock, DFIR-ORC, Zimmerman ou aux autres moteurs.

## Responsabilités

- vérifier la compatibilité avec la plateforme courante ;
- résoudre le point d’entrée du provider ;
- vérifier la présence de l’exécutable ;
- transmettre les arguments sans construire une chaîne de commande ;
- lancer le processus ;
- capturer `stdout` et `stderr` ;
- conserver le code retour ;
- mesurer la durée ;
- prendre en charge l’annulation ;
- appliquer un délai d’exécution configurable.

## Flux d’exécution

```text
ProviderRunRequest
  → ProviderHostService
  → IProviderRunner
  → processus externe
  → ProviderExecutionResult
  → ProviderHostResult
```

## Composants

### ProviderRunRequest

Décrit une demande d’exécution :

- provider ;
- racine portable ;
- dossier de travail ;
- arguments ;
- délai maximal ;
- variables d’environnement.

### ProviderHostService

Assure l’orchestration :

- contrôle de compatibilité ;
- résolution du chemin ;
- vérification de présence ;
- préparation de l’exécution ;
- gestion du timeout ;
- transformation des erreurs en `ProviderHostException`.

### ProcessProviderRunner

Exécute le processus externe :

- utilise `ProcessStartInfo` ;
- transmet les arguments via `ArgumentList` ;
- ne passe pas par un shell par défaut ;
- capture les sorties standard et d’erreur ;
- conserve les dates de début et de fin ;
- termine l’arborescence du processus en cas d’annulation.

### ProviderExecutionResult

Contient le résultat brut :

- identifiant du provider ;
- date de début ;
- date de fin ;
- code retour ;
- `stdout` ;
- `stderr` ;
- artefacts éventuels.

### ProviderHostResult

Ajoute les informations d’orchestration :

- chemin de l’exécutable ;
- durée ;
- résultat d’exécution ;
- statut de réussite.

## Sécurité

- aucun shell intermédiaire n’est utilisé par défaut ;
- les arguments sont transmis séparément ;
- les chemins sont normalisés ;
- un exécutable absent n’est jamais lancé ;
- un provider incompatible avec la plateforme est bloqué ;
- les sorties et erreurs sont conservées ;
- l’annulation peut arrêter l’arborescence du processus ;
- un timeout configurable peut interrompre un provider bloqué.

## Portabilité

Le Provider Host reste indépendant des outils tiers.

Chaque provider déclare dans son manifeste :

```json
{
  "entryPoints": {
    "windows": "tools/windows/example/tool.exe",
    "linux": "tools/linux/example/tool"
  }
}
```

Le chemin absolu est résolu à partir de la racine portable OpenDFIR.

## Variables d’environnement prévues

Les versions suivantes transmettront au provider :

```text
OPENDFIR_CONTEXT
OPENDFIR_OUTPUT_DIR
OPENDFIR_PROVIDER_ID
OPENDFIR_EXECUTION_ID
```

Ces variables permettront à un provider de connaître :

- le contexte d’investigation ;
- son dossier de sortie ;
- son identifiant ;
- l’identifiant unique de l’exécution.

## Journalisation prévue

Chaque exécution devra conserver :

- provider ;
- version ;
- exécutable ;
- arguments ;
- date de début ;
- date de fin ;
- durée ;
- code retour ;
- `stdout` ;
- `stderr` ;
- timeout éventuel ;
- statut final.

## Étapes suivantes

- transmission du contexte d’investigation ;
- variables d’environnement OpenDFIR ;
- dossier de sortie normalisé ;
- journal d’exécution persistant ;
- collecte automatique des artefacts générés ;
- première exécution réelle de Sherlock ;
- prise en charge des providers Linux.
