# OpenDFIR

**Portable Digital Forensics Orchestrator**

> One interface. Multiple forensic engines.

OpenDFIR orchestre des outils DFIR sous Windows et Linux. Il ne remplace pas les moteurs spécialisés : il les découvre, les valide, les exécute, centralise leurs résultats et les exporte dans des formats ouverts.

## Objectifs

- fonctionnement portable depuis un support externe ;
- compatibilité Windows/Linux ;
- providers déclaratifs via `provider.json` ;
- vérification SHA-256 des outils ;
- journalisation complète ;
- centralisation des artefacts ;
- exports JSON, CSV, Markdown et HTML.

## Architecture

```text
OpenDFIR.App
OpenDFIR.Contracts
OpenDFIR.Core
OpenDFIR.Infrastructure
OpenDFIR.Tests
```

## État actuel

- [x] Solution .NET 10
- [x] Interface Avalonia
- [x] Contrats séparés
- [x] Tests initiaux
- [x] Catalogue JSON des providers
- [ ] Affichage du premier provider
- [ ] Validation d’intégrité
- [ ] Journal centralisé
- [ ] Intégration Sherlock
- [ ] Publication autonome Windows/Linux

## Compilation

```powershell
dotnet build .\OpenDFIR.slnx
dotnet test .\OpenDFIR.slnx
dotnet run --project .\OpenDFIR.App\OpenDFIR.App.csproj
```

## Principes

1. Le cœur ne dépend d’aucun provider.
2. Aucun chemin absolu n’est codé en dur.
3. Toute exécution est journalisée.
4. Toute sortie est hashée et exportable.
5. Aucune écriture silencieuse n’est réalisée sur une source.
