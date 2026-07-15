# Investigation Engine

## Vision

Le moteur d’investigation construit un contexte technique commun avant l’exécution des providers d’acquisition, de collecte ou d’analyse.

Il reste indépendant de Windows, de Linux, de l’interface graphique et des outils externes.

## InvestigationContext

`InvestigationContext` représente l’état courant d’une investigation.

Il contient notamment :

- un identifiant unique ;
- la date et l’heure de démarrage ;
- le nom de la machine ;
- le système d’exploitation ;
- l’utilisateur courant ;
- le nom de l’analyste ;
- le dossier de destination des preuves ;
- les disques physiques détectés ;
- des métadonnées extensibles.

Le contexte est partagé entre toutes les étapes du pipeline. Chaque étape peut l’enrichir sans dépendre directement des autres étapes.

## Pipeline

Le pipeline exécute une suite ordonnée d’étapes implémentant l’interface `IInvestigationStep`.

```text
CreateContext
  → DiscoverDisks
  → ReadPartitions
  → ReadVolumes
  → DetectBitLocker
  → ReadSmart
  → ExportContext
```

Chaque étape reçoit le même objet `InvestigationContext`.

Exemple :

```csharp
public interface IInvestigationStep
{
    string Name { get; }

    Task ExecuteAsync(
        InvestigationContext context,
        CancellationToken cancellationToken = default);
}
```

Le pipeline est responsable de l’ordre d’exécution et de la transmission du contexte.

Exemple :

```csharp
var context = new InvestigationContext();

var pipeline = new InvestigationPipeline();

pipeline.AddStep(new DiscoverDisksStep());
pipeline.AddStep(new ReadPartitionsStep());
pipeline.AddStep(new DetectBitLockerStep());

await pipeline.ExecuteAsync(context);
```

## Modèle PhysicalDisk

Le modèle `PhysicalDisk` représente un support physique découvert par OpenDFIR.

Il peut contenir :

- numéro du disque ;
- nom convivial ;
- modèle ;
- numéro de série ;
- type de bus ;
- taille en octets ;
- style de partition GPT ou MBR ;
- état de santé ;
- indicateur disque système ;
- indicateur disque de démarrage ;
- état lecture seule ;
- caractère amovible ;
- connexion USB ;
- présence de BitLocker ;
- liste des partitions.

Ce modèle ne contient aucun appel spécifique à Windows ou Linux.

## Séparation des responsabilités

```text
OpenDFIR.App
  → affiche les informations

OpenDFIR.Investigation
  → définit le contexte et le pipeline

OpenDFIR.Infrastructure
  → implémente la découverte Windows ou Linux

Providers
  → utilisent les informations produites par le pipeline
```

L’interface graphique ne doit pas interroger directement le système d’exploitation.

## Principes

- aucune dépendance directe à Avalonia ;
- aucune dépendance à Sherlock ou à un provider concret ;
- aucune commande système dans les modèles métier ;
- étapes exécutées dans un ordre explicite ;
- prise en charge de l’annulation ;
- contexte commun réutilisable ;
- services Windows et Linux interchangeables ;
- tests unitaires pour le pipeline et chaque étape ;
- aucune écriture sur un disque source pendant la découverte.

## Gestion des erreurs

Une évolution du pipeline devra permettre de conserver pour chaque étape :

- le nom de l’étape ;
- l’heure de début ;
- l’heure de fin ;
- la durée ;
- le statut ;
- le message d’erreur éventuel ;
- les données produites.

Une erreur critique pourra interrompre le pipeline. Une erreur non critique pourra être journalisée sans bloquer les étapes suivantes.

## Stratégie multiplateforme

Les modèles et le pipeline sont communs.

Les implémentations de découverte seront séparées :

```text
WindowsDiskDiscoveryService
LinuxDiskDiscoveryService
```

Elles implémenteront toutes les deux :

```text
IDiskDiscoveryService
```

L’application sélectionnera le service adapté à la plateforme courante.

## Évolutions prévues

- découverte réelle des disques sous Windows ;
- découverte réelle des disques sous Linux ;
- lecture des partitions ;
- lecture des volumes ;
- détection BitLocker ;
- collecte SMART ;
- identification source et destination ;
- vérification du mode lecture seule ;
- export du contexte en JSON ;
- journalisation du statut et de la durée de chaque étape ;
- intégration avec les providers d’acquisition.
