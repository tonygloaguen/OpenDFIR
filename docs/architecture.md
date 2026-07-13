# Architecture logicielle

## Vision

OpenDFIR est un orchestrateur portable d’acquisition, de collecte, d’analyse et d’export DFIR.

## Composants

- `OpenDFIR.App` : interface Avalonia et ViewModels.
- `OpenDFIR.Contracts` : contrats d’échange.
- `OpenDFIR.Core` : interfaces et logique métier.
- `OpenDFIR.Infrastructure` : fichiers, processus, JSON, plateformes.
- `OpenDFIR.Tests` : tests automatisés.

## Flux de démarrage

```text
Démarrage
  → MainWindowViewModel
  → PortableRootLocator
  → JsonProviderCatalog
  → validation des manifests
  → affichage des providers et erreurs
```

## Cycle de vie d’un provider

```text
Découverte
  → validation
  → vérification plateforme
  → résolution du point d’entrée
  → contrôle SHA-256
  → exécution
  → collecte stdout/stderr/code retour
  → création des artefacts
  → export
```

## Sécurité

- distinction explicite source/destination ;
- aucune action destructive automatique ;
- journalisation de toutes les commandes ;
- contrôle d’intégrité avant exécution ;
- hash des artefacts produits ;
- élévation de privilèges visible.
