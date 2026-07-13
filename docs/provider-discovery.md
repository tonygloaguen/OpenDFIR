# Découverte des providers

## Objectif

Le moteur recherche récursivement les fichiers :

```text
providers/**/provider.json
```

## Composants

### PortableRootLocator

Remonte l’arborescence jusqu’à trouver :

```text
.opendfir-root.json
```

### JsonProviderCatalog

- lit les `provider.json` ;
- désérialise le JSON ;
- valide les champs obligatoires ;
- retourne les providers valides ;
- retourne séparément les erreurs.

### MainWindowViewModel

- localise la racine ;
- appelle le catalogue ;
- expose les providers et erreurs à Avalonia.

## Résultat attendu

```text
1 provider(s) détecté(s), 0 erreur(s)
```

Puis :

```text
Sherlock Disk Imager | local | Acquisition | Windows | Administrateur
```

## Diagnostic

```powershell
Get-ChildItem .\providers -Filter provider.json -Recurse

Get-Content .\providers\sherlock-disk-imager\provider.json -Raw |
    ConvertFrom-Json |
    Format-List
```

Vérifier également que `MainWindow.axaml.cs` affecte bien :

```csharp
DataContext = new MainWindowViewModel();
```
