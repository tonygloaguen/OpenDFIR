# Résilience des exécutions de providers

OpenDFIR crée désormais les fichiers de traçabilité avant de lancer le
processus tiers :

- `execution.json` avec l'état `running` ;
- `stdout.log` ;
- `stderr.log`.

Les sorties standard sont écrites progressivement dans les fichiers de log.
À la fin, `execution.json` passe à `completed`. Une erreur, un timeout ou une
annulation contrôlée produit respectivement un état `failed`, `timedOut` ou
`cancelled`.

L'interface affiche le temps écoulé pendant l'exécution. La sélection du
provider, du profil et de la destination est verrouillée jusqu'à la fin.

Le bouton **Annuler proprement** transmet un jeton d'annulation au Provider
Host. Le processus et ses descendants sont arrêtés, puis l'état d'exécution
est finalisé. La fermeture de la fenêtre est bloquée tant que le provider est
actif afin d'éviter une interruption sans métadonnées.

Un arrêt forcé du processus OpenDFIR reste détectable : le dernier
`execution.json` demeure dans l'état `running`, et les journaux déjà reçus
restent présents dans le workspace.
