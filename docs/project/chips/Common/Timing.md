# Common / Timing

## Travail demandé

- [x] Modifier les signatures utilisant ChipSchedulerCallback dans SH-4, Holly, les raccordements Dreamcast et les tests existants : utiliser directement `System.Func<int, int, int, nint, int>` avec les mêmes arguments et résultat, sans wrapper.
- [x] Supprimer `src/RetroMediaLab.Chips/Common/Timing/Chip.Scheduler.Callback.cs` après retrait des consommateurs.

## Fichier : Chip.Scheduler.Callback.cs

### Bloc 1 — Responsabilité et emplacement

**Le fichier représente-t-il une responsabilité clairement définie ?** Une déclaration de delegate, sans scheduler ni traitement.

**Appartient-il à la machine, à une puce, à un module intégré ou à un service commun ?** Ses consommateurs sont le scheduler SH-4, les contrats d’horloge/DMA Holly et leur raccordement Dreamcast. Ce fichier n’apporte pas un ordonnanceur commun aux autres machines.

### Bloc 2 — Utilité réelle

**Le fichier et ses méthodes sont-ils effectivement utilisés ?** Oui : Sh4Scheduler, Sh4DmaPort, IHollyClock et IHollyCpuDma transmettent cette signature. Les autres puces ne dépendent pas de ce type dans les sources examinées.

**Existe-t-il une ancienne implémentation, un chemin abandonné ou une fonctionnalité dupliquée ?** Le delegate est structurellement la signature standard `Func<int, int, int, nint, int>`. Utiliser cette dernière évite un type commun supplémentaire et des adapters entre deux nouveaux delegates de puce.

### Bloc 4 — Parcours complet des appels

**Traverse-t-on des wrappers, interfaces, delegates ou conversions successifs sans nécessité ?** Le remplacement doit changer uniquement le type nominal, conserver la référence du delegate dans Register/Bind et ne pas introduire de lambda d’adaptation.

## Décision

Supprimer ce fichier Common et utiliser le delegate standard. Aucun gain temporel annoncé pour ce changement de type ; mêmes paramètres tag/cycles/jitter/argument et retour int. Les responsabilités et algorithmes d’ordonnancement ne sont pas modifiés. Le fichier étant supprimé, arrêt du questionnaire conformément à la directive pour les fichiers supprimés. Aucun build, test ou benchmark.
