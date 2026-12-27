# Hitachi / SMPC

Revue statique selon nettoyage-de-fichier.md, sans build, test ou benchmark. Aucun fichier racine ; fichiers puis sous-dossiers en ordre alphabétique. Routes SegaEmu/Saturn ; aucun changement de GenesisPlusGXCS.

## Ordre de travail

- [x] Examiner SMPC et ses routes.
  - [x] Créer `docs/project/chips/Controllers/Hitachi/SMPC.md` : plan des fichiers présents, réponses et corrections de la revue.
  - [x] Nommer les positions et champs de la réponse INTBACK.
    - [x] Modifier `src/RetroMediaLab.Chips/Controllers/Hitachi/SMPC/Constants/Smpc.Command.Constants.cs` : définir StatusOutputIndex = 0, ReservedOutputIndex = 8, CdStatusOutputIndex = 11, MasterNmiShift = 3 et SystemResetShift = 1.
    - [x] Modifier `src/RetroMediaLab.Chips/Controllers/Hitachi/SMPC/Services/Commands/Smpc.Command.Intback.cs` : employer ces cinq constantes dans IntbackStatus, sans changer le contenu des sorties.
  - [x] Documenter les 19 blocs/96 questions de `Constants/Smpc.Command.Constants.cs` dans ce rapport et corriger les défauts constatés dans le fichier et ses routes.
  - [x] Modifier `src/RetroMediaLab.Chips/Controllers/Hitachi/SMPC/Constants/Smpc.Constants.cs` : supprimer HardwareReference, MainClockFrequency et RtcClockFrequency sans lecteur ; conserver ChipName, RegisterCount et SmemLength effectivement utilisés.
  - [x] Documenter les 19 blocs/96 questions de `Constants/Smpc.Constants.cs` dans ce rapport et corriger les défauts constatés dans le fichier et ses routes.
  - [x] Modifier `src/RetroMediaLab.Chips/Controllers/Hitachi/SMPC/Constants/Smpc.Peripheral.Constants.cs` : supprimer PeripheralFirstStatus sans consommateur ; garder le statut construit par PeripheralContinueStatus et PeripheralFirstPacketMask.
  - [x] Documenter les 19 blocs/96 questions de `Constants/Smpc.Peripheral.Constants.cs` dans ce rapport et corriger les défauts constatés dans le fichier et ses routes.
  - [x] Documenter les 19 blocs/96 questions de `Constants/Smpc.Register.Constants.cs` dans ce rapport et corriger les défauts constatés dans le fichier et ses routes.
  - [x] Séparer les tables RTC des constantes scalaires.
    - [x] Créer `src/RetroMediaLab.Chips/Controllers/Hitachi/SMPC/Tables/Smpc.Rtc.Tables.cs` : déplacer les deux propriétés privées ReadOnlySpan RtcMonthDays et ColdResetRtc à namespace et valeurs identiques.
    - [x] Modifier `src/RetroMediaLab.Chips/Controllers/Hitachi/SMPC/Constants/Smpc.Rtc.Constants.cs` : retirer ces deux propriétés après transfert ; conserver les quatre constantes scalaires.
  - [x] Documenter les 19 blocs/96 questions de `Constants/Smpc.Rtc.Constants.cs` dans ce rapport et corriger les défauts constatés dans le fichier et ses routes.
  - [x] Reprendre la commande en attente après expiration INTBACK.
    - [x] Modifier `src/RetroMediaLab.Chips/Controllers/Hitachi/SMPC/Services/Timing/Smpc.Timing.cs` : réarmer le latch éligible à l’entrée et après annulation temporelle ; borner chaque intervalle au timeout INTBACK ; poursuivre avec le budget restant sans le débiter sur la nouvelle commande.
    - [x] Modifier `docs/project/chips/Controllers/Hitachi/SMPC.md` : consigner le blocage de la commande en attente et les frontières temporelles corrigées, sans test ni gain mesuré.
  - [x] Documenter les 19 blocs/96 questions de `Constants/Smpc.Timing.Constants.cs` dans ce rapport et corriger les défauts constatés dans le fichier et ses routes.
  - [x] Modifier `src/RetroMediaLab.Chips/Controllers/Hitachi/SMPC/Contracts/Smpc.Port.Data.cs` : rendre Offset internal, car seul le protocole de collecte et le contexte SMPC l’utilisent ; conserver Data et Size comme contrat du port externe.
  - [x] Documenter les 19 blocs/96 questions de `Contracts/Smpc.Port.Data.cs` dans ce rapport et corriger les défauts constatés dans le fichier et ses routes.
  - [x] Retirer les états sans lecture fonctionnelle et ranger la RTC.
    - [x] Déplacer `src/RetroMediaLab.Chips/Controllers/Hitachi/SMPC/Contracts/Smpc.Rtc.State.cs` vers `src/RetroMediaLab.Chips/Controllers/Hitachi/SMPC/State/Smpc.Rtc.State.cs` : retirer Valid, conserver Data et Microseconds internes, namespace identique.
    - [x] Modifier `src/RetroMediaLab.Chips/Controllers/Hitachi/SMPC/Contracts/Smpc.State.cs` : retirer Intback et IntbackInput0 sans lecteur fonctionnel, conserver IntbackPhase.
    - [x] Modifier `src/RetroMediaLab.Chips/Controllers/Hitachi/SMPC/Services/Smpc.cs`, `Services/Rtc/Smpc.Rtc.cs`, `Services/Control/Smpc.Control.Reset.cs`, `Services/Commands/Smpc.Command.Intback.cs` et `Services/Peripheral/Smpc.Peripheral.Intback.cs` sous le même dossier SMPC : retirer uniquement les affectations aux trois champs supprimés.
    - [x] Modifier `src/RetroMediaLab.Chips/Controllers/Hitachi/SMPC/Services/State/Smpc.Context.cs` : retirer les trois champs du flux en lecture/écriture et passer ContextVersion de 1 à 2, sans branche de migration.
    - [x] Modifier `docs/project/chips/Controllers/Hitachi/SMPC.md` : consigner les champs supprimés, la structure version 2 et le refus des contextes version 1.
  - [x] Documenter les 19 blocs/96 questions de `Contracts/Smpc.Rtc.State.cs` dans ce rapport et corriger les défauts constatés dans le fichier et ses routes.
  - [x] Déplacer `src/RetroMediaLab.Chips/Controllers/Hitachi/SMPC/Contracts/Smpc.State.cs` vers `src/RetroMediaLab.Chips/Controllers/Hitachi/SMPC/State/Smpc.State.cs` : rendre SmpcState internal, retirer les lignes vides superflues et conserver namespace, champs fonctionnels et accesseurs.
  - [x] Documenter les 19 blocs/96 questions de `Contracts/Smpc.State.cs` dans ce rapport et corriger les défauts constatés dans le fichier et ses routes.
  - [x] Documenter les 19 blocs/96 questions de `Enums/Smpc.Command.cs` dans ce rapport et corriger les défauts constatés dans le fichier et ses routes.
  - [x] Documenter les 19 blocs/96 questions de `Enums/Smpc.Intback.Phase.cs` dans ce rapport et corriger les défauts constatés dans le fichier et ses routes.
  - [x] Documenter les 19 blocs/96 questions de `Enums/Smpc.Peripheral.Mode.cs` dans ce rapport et corriger les défauts constatés dans le fichier et ses routes.
  - [x] Modifier `src/RetroMediaLab.Chips/Controllers/Hitachi/SMPC/Enums/Smpc.Region.cs` : préciser par commentaire que 5/6/A/D sont les anciens codes devenus réservés selon STN-31, sans modifier noms ni valeurs.
  - [x] Documenter les 19 blocs/96 questions de `Enums/Smpc.Region.cs` dans ce rapport et corriger les défauts constatés dans le fichier et ses routes.
  - [x] Documenter les 19 blocs/96 questions de `Interfaces/ISmpc.Bus.cs` dans ce rapport et corriger les défauts constatés dans le fichier et ses routes.
  - [x] Nommer les champs RTC de l’initialisation.
    - [x] Modifier `src/RetroMediaLab.Chips/Controllers/Hitachi/SMPC/Constants/Smpc.Rtc.Constants.cs` : définir les sept indices de champ RTC, BcdRadix = 10, BcdNibbleShift = 4 et YearsPerCentury = 100.
    - [x] Modifier `src/RetroMediaLab.Chips/Controllers/Hitachi/SMPC/Services/Smpc.cs` : utiliser ces constantes dans la construction et ToBcd, sans changer l’encodage ni la date fournie par la machine.
  - [x] Documenter les 19 blocs/96 questions de `Services/Smpc.cs` dans ce rapport et corriger les défauts constatés dans le fichier et ses routes.
  - [x] Documenter les 19 blocs/96 questions de `Services/Clock/Smpc.Clock.cs` dans ce rapport et corriger les défauts constatés dans le fichier et ses routes.
  - [x] Nommer les entrées de commande INTBACK.
    - [x] Modifier `src/RetroMediaLab.Chips/Controllers/Hitachi/SMPC/Constants/Smpc.Command.Constants.cs` : définir IntbackStatusInputIndex = 0, IntbackPeripheralInputIndex = 1 et IntbackStatusRequestMask = 1.
    - [x] Modifier `src/RetroMediaLab.Chips/Controllers/Hitachi/SMPC/Services/Commands/Smpc.Command.Execute.cs`, `Services/Commands/Smpc.Command.Intback.cs` et `Services/Timing/Smpc.Timing.cs` sous le même dossier SMPC : utiliser les indices et masque nommés, sans modifier la capture, les phases ou les délais.
  - [x] Modifier `src/RetroMediaLab.Chips/Controllers/Hitachi/SMPC/Services/Commands/Smpc.Command.Intback.cs` : appeler StartPendingCommand avant retour du cas INTBACK sans réponse, une fois CommandActive et StatusFlag retirés, pour réutiliser le budget restant sans IRQ ajoutée.
  - [x] Documenter les 19 blocs/96 questions de `Services/Commands/Smpc.Command.Execute.cs` dans ce rapport et corriger les défauts constatés dans le fichier et ses routes.
  - [x] Modifier `src/RetroMediaLab.Chips/Controllers/Hitachi/SMPC/Services/Commands/Smpc.Command.Intback.cs` : rendre EndIntback private, sans appelant extérieur à la puce ; retirer les lignes vides superflues.
  - [x] Documenter les 19 blocs/96 questions de `Services/Commands/Smpc.Command.Intback.cs` dans ce rapport et corriger les défauts constatés dans le fichier et ses routes.
  - [x] Documenter les 19 blocs/96 questions de `Services/Commands/Smpc.Command.Smem.cs` dans ce rapport et corriger les défauts constatés dans le fichier et ses routes.
  - [x] Séparer les contrôles sonores et le bouton reset.
    - [x] Créer `src/RetroMediaLab.Chips/Controllers/Hitachi/SMPC/Services/Control/Smpc.Control.Reset.Button.cs` : transférer SetResetButton, ResetButton, UpdateResetButton, EnableReset et DisableReset avec leurs corps inchangés.
    - [x] Créer `src/RetroMediaLab.Chips/Controllers/Hitachi/SMPC/Services/Control/Smpc.Control.Sound.cs` : transférer StartSound et StopSound avec leurs corps inchangés.
    - [x] Supprimer `src/RetroMediaLab.Chips/Controllers/Hitachi/SMPC/Services/Control/Smpc.Control.Processor.cs` après transfert des sept méthodes, sans changer namespace ni visibilité.
  - [x] Documenter les 19 blocs/96 questions de `Services/Control/Smpc.Control.Processor.cs` dans ce rapport et corriger les défauts constatés dans le fichier et ses routes.
  - [x] Documenter les 19 blocs/96 questions de `Services/Control/Smpc.Control.Region.cs` dans ce rapport et corriger les défauts constatés dans le fichier et ses routes.
  - [x] Documenter les 19 blocs/96 questions de `Services/Control/Smpc.Control.Reset.Button.cs` dans ce rapport et corriger les défauts constatés dans le fichier et ses routes.
  - [x] Modifier `src/RetroMediaLab.Chips/Controllers/Hitachi/SMPC/Services/Control/Smpc.Control.Reset.cs` : remplacer 0x10 par (byte)SmpcCommand.Intback dans SetupQuickLoad, sans modifier la réinitialisation.
  - [x] Documenter les 19 blocs/96 questions de `Services/Control/Smpc.Control.Reset.cs` dans ce rapport et corriger les défauts constatés dans le fichier et ses routes.
  - [x] Fusionner les deux commandes sonores presque identiques.
    - [x] Modifier `src/RetroMediaLab.Chips/Controllers/Hitachi/SMPC/Services/Control/Smpc.Control.Sound.cs` : remplacer StartSound/StopSound par SetSoundRunning(bool running), même mise à jour SoundReset puis même signal de bus.
    - [x] Modifier `src/RetroMediaLab.Chips/Controllers/Hitachi/SMPC/Services/Commands/Smpc.Command.Execute.cs` : appeler SetSoundRunning(true/false) pour SoundOn/SoundOff, sans changer l’échéance ou les autres effets.
  - [x] Documenter les 19 blocs/96 questions de `Services/Control/Smpc.Control.Sound.cs` dans ce rapport et corriger les défauts constatés dans le fichier et ses routes.
  - [x] Retirer le relais NMI sans traitement propre.
    - [x] Modifier `src/RetroMediaLab.Chips/Controllers/Hitachi/SMPC/Services/Commands/Smpc.Command.Execute.cs` : appeler _bus.RequestMasterNmi directement pour NmiRequest, même ordre et garde de génération.
    - [x] Supprimer `src/RetroMediaLab.Chips/Controllers/Hitachi/SMPC/Services/Interrupts/Smpc.Interrupt.cs` puis le dossier Interrupts vide, après retrait du seul appel à RequestNmi.
  - [x] Documenter les 19 blocs/96 questions de `Services/Interrupts/Smpc.Interrupt.cs` dans ce rapport et corriger les défauts constatés dans le fichier et ses routes.
  - [x] Nommer les positions du paquet et des ports directs.
    - [x] Modifier `src/RetroMediaLab.Chips/Controllers/Hitachi/SMPC/Constants/Smpc.Peripheral.Constants.cs` : définir PeripheralHeaderIndex = 0, PeripheralIdIndex = 1, PeripheralFirstDataIndex = 2, PeripheralSecondDataIndex = 3, Port1Index = 0 et Port2Index = 1.
    - [x] Modifier `src/RetroMediaLab.Chips/Controllers/Hitachi/SMPC/Services/Peripheral/Smpc.Peripheral.Direct.cs` : utiliser ces indices et Port1SelectBit comme base du masque de sélection, sans changer l’interprétation des pins.
  - [x] Documenter les 19 blocs/96 questions de `Services/Peripheral/Smpc.Peripheral.Direct.cs` dans ce rapport et corriger les défauts constatés dans le fichier et ses routes.
  - [x] Modifier `src/RetroMediaLab.Chips/Controllers/Hitachi/SMPC/Services/Peripheral/Smpc.Peripheral.Intback.cs` : employer Port1Index/Port2Index dans LatchPeripherals, valeurs et ordre conservés.
  - [x] Documenter les 19 blocs/96 questions de `Services/Peripheral/Smpc.Peripheral.Intback.cs` dans ce rapport et corriger les défauts constatés dans le fichier et ses routes.
  - [x] Documenter les 19 blocs/96 questions de `Services/Registers/Smpc.Register.Read.cs` dans ce rapport et corriger les défauts constatés dans le fichier et ses routes.
  - [x] Modifier `src/RetroMediaLab.Chips/Controllers/Hitachi/SMPC/Services/Registers/Smpc.Register.Write.cs` : employer Port1Index/Port2Index et StatusFlagSetMask pour les valeurs déjà nommées ; retirer la ligne vide superflue après la classe.
  - [x] Documenter les 19 blocs/96 questions de `Services/Registers/Smpc.Register.Write.cs` dans ce rapport et corriger les défauts constatés dans le fichier et ses routes.
  - [x] Nommer les positions et ajustements BCD de la progression RTC.
    - [x] Modifier `src/RetroMediaLab.Chips/Controllers/Hitachi/SMPC/Constants/Smpc.Rtc.Constants.cs` : définir les masques/ajustements BCD et les paramètres de retenue semaine/mois/année déjà présents dans l’algorithme.
    - [x] Modifier `src/RetroMediaLab.Chips/Controllers/Hitachi/SMPC/Services/Rtc/Smpc.Rtc.cs` : employer les indices RTC existants et ces constantes ; préserver comparaisons, retenues, casts unchecked et tables.
  - [x] Documenter les 19 blocs/96 questions de `Services/Rtc/Smpc.Rtc.cs` dans ce rapport et corriger les défauts constatés dans le fichier et ses routes.
  - [x] Ranger la version et valider la cohérence du contexte avant publication.
    - [x] Modifier `src/RetroMediaLab.Chips/Controllers/Hitachi/SMPC/Constants/Smpc.Constants.cs` : accueillir ContextVersion = 2 comme constante privée de format.
    - [x] Modifier `src/RetroMediaLab.Chips/Controllers/Hitachi/SMPC/Services/State/Smpc.Context.cs` : retirer la déclaration locale de version ; rejeter temps négatifs/sentinelles impossibles et combinaisons incohérentes d’attente, phase et commande active avant _state = state ; garder le flux version 2 identique.
  - [x] Documenter les 19 blocs/96 questions de `Services/State/Smpc.Context.cs` dans ce rapport et corriger les défauts constatés dans le fichier et ses routes.
  - [x] Modifier `src/RetroMediaLab.Chips/Controllers/Hitachi/SMPC/Services/Timing/Smpc.Timing.cs` : employer StatusFlagSetMask à l’armement de SetTiming, même valeur et même ordre.
  - [x] Documenter les 19 blocs/96 questions de `Services/Timing/Smpc.Timing.cs` dans ce rapport et corriger les défauts constatés dans le fichier et ses routes.
  - [x] Documenter les 19 blocs/96 questions de `Tables/Smpc.Rtc.Tables.cs` dans ce rapport et corriger les défauts constatés dans le fichier et ses routes.
  - [x] Modifier `docs/project/chips/Controllers/Hitachi/SMPC.md` : consigner la couverture finale des sources présentes, les suppressions documentées et les limites de validation, puis clôturer le point SMPC.

- [x] Après SMPC, mettre l’audit des puces en pause et réaliser la ligne Dreamcast demandée « Refonte chip ».
  - [x] Modifier `artifacts/Tests_Machines/Sega/Dreamcast/Benchmarks/Dreamcast.Fps.Reference.cs` : campagne RefonteChip, noms de ligne et métadonnées dédiés, compteur natif actuel, ratio lu sur la machine et option officielle ×8 ; conserver le protocole 10 s + 30 s et la libération finally.
  - [x] Modifier `src/RetroMediaLab.Chips/Audio/Yamaha/AICA/Modules/SoundGenerator/Contracts/Aica.Sound.Generator.FixedPoint.cs` : porter readonly sur la propriété Fp à getter unique, conserver le calcul du masque ; corriger l’erreur CS8664 rencontrée au build.
  - [x] Modifier `artifacts/Tests_Machines/Sega/Dreamcast/Benchmarks/Dreamcast.Fps.Reference.cs` : pointer les deux firmwares désormais nommés dans Dreamcast/Firmware, mêmes SHA-256 que les anciens dc_boot.bin/dc_flash.bin.
  - [x] Modifier `src/RetroMediaLab.Chips/Common/Dynarec/Runtime/Memory/Dynarec.Guest.Lifetime.cs` : déclarer IDisposable sur GuestMemory qui possède déjà Dispose, afin de satisfaire les frontends propriétaires sans changer la libération.
  - [x] Modifier `src/RetroMediaLab.Chips/Controllers/Fujitsu/MCE/Services/Memory/WordRam/Mce.Word.Ram.Switch.cs` : passer _wordRam2M.AsSpan() au Cast modifiable, sans changer l’entrelacement.
  - [x] Modifier `src/RetroMediaLab.Chips/Controllers/Adaptec/AIC010/Services/Aic010.cs` : ajouter les deux alias locaux de ses modules Ecc/Sequencer déplacés, sans exposer leurs types.
  - [x] Créer/remplacer les binaires du banc courant dans `artifacts/Tests_Machines/Sega/Dreamcast/Current/{Debug,DebugOptimized,Release}` à partir des sources actuelles ; consigner les journaux de build dans `Results`.
  - [x] Créer les métadonnées de scène courante `artifacts/Tests_Machines/Sega/Dreamcast/States/Dreamcast.MortalKombatGold.RefonteChip.Reference.json` après vérification de la compatibilité et de la capture ; préserver les références historiques.
  - [x] Modifier `docs/project/emulations/Tests.Machines.FPS.Reference.md` : ajouter la ligne « Refonte chip » au tableau Dreamcast et renseigner toutes ses cases selon le protocole existant, un résultat dès sa mesure ; construire le banc dans `artifacts/Tests_Machines/Sega/Dreamcast/Current` pour les configurations exigées par ce tableau.
  - [x] Modifier les six fichiers `artifacts/Tests_Machines/Sega/Dreamcast/Results/Dreamcast.RefonteChip.<configuration>.<mode>.json` : consigner le contrôle visuel des captures finales ; distinguer protocole mesuré et validation du rendu, puis consigner le bilan dans ce rapport sans ajouter de commentaire au tableau FPS.


## Fichier : Constants/Smpc.Command.Constants.cs

### Bloc 1 — Responsabilité et emplacement

- **Le fichier représente-t-il une responsabilité clairement définie ?** Oui : positions et bits des commandes et réponses SMPC.

- **Appartient-il à la machine, à une puce, à un module intégré ou à un service commun ?** À la puce SMPC.

- **Contient-il des comportements propres à d’autres machines qui devraient être séparés ?** Non.

- **Respecte-t-il les API publiques et le sens des dépendances ?** Constantes privées de la classe propriétaire ; la machine passe par son API.

### Bloc 2 — Utilité réelle

- **Le fichier et ses méthodes sont-ils effectivement utilisés ?** Tous les symboles sont utilisés dans timing, INTBACK, registres ou bouton reset.

- **Existe-t-il une ancienne implémentation, un chemin abandonné ou une fonctionnalité dupliquée ?** Pas de définition concurrente trouvée pour ces champs.

- **Certains paramètres, champs, résultats ou calculs ne servent-ils plus ?** Aucun symbole inutilisé dans ce fichier après recherche.

- **Les variantes et conditions de compilation ont-elles encore un consommateur ?** Pas de condition de compilation.

### Bloc 3 — Découpage et nommage

- **Le nom décrit-il précisément le contenu ?** Oui.

- **Les méthodes regroupées travaillent-elles sur la même responsabilité ?** Réponse de commande et protocole de continuation/reset associés.

- **Certains fichiers fragmentent-ils artificiellement une seule opération ?** Pas de fichier par constante ajouté.

- **Les namespaces, noms de types et visibilité correspondent-ils à leur propriétaire ?** Constantes privées dans la classe partielle Smpc, donc non importables par la machine.

- **Les fichiers sont-ils rangés dans les dossiers correspondant à leur responsabilité ?** Constants convient.

- **Les textes et valeurs en brut sont-ils isolés dans des ressources ou des constantes ?** Correction : indices de sorties 0/8/11 et shifts NMI/reset 3/1 nommés, usages IntbackStatus adaptés.

- **Les traductions sont-elles existantes pour tous les textes visibles par l’utilisateur ainsi que pour les messages d’erreur et de log ?** Aucun texte visible.

### Bloc 4 — Parcours complet des appels

- **Qui appelle cette méthode, combien de fois et pour quelle quantité de travail ?** Timing publie la commande ; IntbackStatus assemble les sorties ; WriteByte interprète break/continue ; UpdateResetButton utilise le seuil.

- **Traverse-t-on des wrappers, interfaces, delegates ou conversions successifs sans nécessité ?** Constantes intégrées aux expressions, pas d’appel indirect ajouté.

- **Une opération est-elle envoyée au mauvais composant, puis reroutée ?** Non.

- **Plusieurs chemins réalisent-ils la même opération différemment ?** Les usages partagent les mêmes positions et masques.

- **Les callbacks provoquent-ils des retours ou des appels réentrants inattendus ?** Les constantes n’exécutent aucun callback ; les effets sont portés par les consommateurs.

### Bloc 5 — Méthodes et traitements

- **Les préconditions et effets sont-ils clairement identifiables ?** Positions et masques rendent explicites les champs de sortie.

- **Plusieurs méthodes ne font-elles que transmettre les mêmes arguments ?** Aucune méthode.

- **Peut-on fusionner un enchaînement toujours exécuté ensemble ?** IntbackStatus réalise déjà l’assemblage groupé.

- **À l’inverse, un traitement fréquent embarque-t-il des cas rares qui devraient être isolés ?** Pas de cas rare introduit.

- **Les valeurs retournées évitent-elles de refaire une recherche ou un calcul ?** Pas de recherche exécutée pour une constante.

### Bloc 6 — Boucles et progression

- **Chaque boucle produit-elle une progression utile ?** Aucune boucle ici ; la copie SMEM est bornée à quatre octets dans le consommateur.

- **Recommence-t-elle un parcours déjà effectué ?** Pas de parcours ajouté.

- **Contient-elle des recherches imbriquées, scans complets ou recalculs évitables ?** Pas de scan.

- **Les bornes, sorties, reprises et compteurs sont-ils corrects ?** Commande publiée dans la dernière sortie 31 ; autres indices dans Output de 32 octets.

- **Une liste est-elle reparcourue pour retrouver une information déjà disponible ?** Pas de liste.

### Bloc 7 — Fréquence et regroupement du travail

- **Le traitement est-il exécuté par instruction, accès mémoire, échantillon, ligne ou image ?** Valeurs utilisées aux commandes, accès de registre et VBlank du bouton reset.

- **Cette granularité est-elle nécessaire ?** Oui.

- **Peut-on préparer une fois puis traiter plusieurs éléments ?** Aucun travail exécuté par la définition.

- **Les initialisations, acquisitions et validations stables peuvent-elles vivre pendant tout le lot ?** Constantes compilées, sans initialisation par commande.

- **Les frontières de lot préservent-elles les interactions matérielles attendues ?** Break et continue restent des transitions de protocole.

### Bloc 8 — Calculs et états redondants

- **Recalcule-t-on une valeur dont les entrées n’ont pas changé ?** Aucun calcul de valeur constante à l’exécution.

- **Relit-on plusieurs fois les mêmes registres, propriétés ou configurations ?** Pas de lecture externe.

- **Maintient-on plusieurs copies d’une information sans nécessité ?** Masques de même valeur mais de champs distincts gardent leurs noms sémantiques.

- **Les recalculs et notifications sont-ils déclenchés uniquement par les changements pertinents ?** Notifications dans les consommateurs, pas ici.

- **Les états dérivés sont-ils invalidés précisément ?** Aucun état dérivé.

### Bloc 9 — Accès mémoire et bus

- **La RAM ordinaire emprunte-t-elle un chemin direct approprié ?** Les sorties sont dans la RAM privée du SMPC.

- **Les accès aux registres matériels conservent-ils leurs effets ?** Break/continue et reset restent interprétés par les services de la puce.

- **Les traductions d’adresse, masques, miroirs, alignements et tailles sont-ils corrects ?** Indices et shifts inchangés par le nommage.

- **Les lectures ou écritures sont-elles répétées, fractionnées ou converties inutilement ?** Pas de copie ajoutée.

- **Les transferts contigus peuvent-ils utiliser les opérations par blocs existantes ?** Copie RTC/SMEM conserve son organisation.

### Bloc 10 — Copies, conversions et allocations

- **Existe-t-il des copies de buffers ou d’état évitables ?** Aucune copie.

- **Les conversions de types, formats ou boutismes sont-elles répétées ?** Constantes de types adaptés.

- **Des tableaux, listes, delegates ou objets sont-ils créés dans les chemins fréquents ?** Aucune allocation.

- **Les capacités et buffers sont-ils réutilisés correctement ?** Pas de buffer créé.

- **Un résultat peut-il être écrit directement dans sa destination finale ?** IntbackStatus écrit directement dans Output.

### Bloc 11 — Caches et réutilisation

- **Les clés représentent-elles toutes les conditions nécessaires, sans variations artificielles ?** Pas de cache.

- **Recherche-t-on les données ou traductions existantes avant de les reconstruire ?** Les mêmes symboles sont partagés par les consommateurs de la puce.

- **Des entrées identiques ou des régions recouvrantes dupliquent-elles le stockage ?** Pas de table supplémentaire.

- **Les invalidations sont-elles trop larges ou trop fréquentes ?** Pas d’invalidation.

- **Les évictions provoquent-elles un cycle de reconstruction du travail encore utile ?** Pas d’éviction.

- **Les index correspondent-ils aux éléments réellement disponibles ?** Indices correspondent au bloc de sortie de 32 octets.

### Bloc 12 — Files, FIFO et saturation

- **Capacités, occupation, producteurs et consommateurs sont-ils cohérents ?** Les constantes ne définissent pas une FIFO.

- **Une saturation entraîne-t-elle une perte silencieuse, un écrasement ou une boucle ?** Pas de saturation introduite.

- **Les données consommées sont-elles retirées exactement une fois ?** Break/continue restent des bits de protocole, pas des données consommées ici.

- **Les données en attente conservent-elles leur ordre et leur durée de vie ?** Pas de stockage en attente.

- **Les traitements reprennent-ils correctement après saturation, annulation ou interruption ?** Annulation gérée par EndIntback et reset.

### Bloc 13 — Temps émulé et ordonnancement

- **Les cycles sont-ils comptés une seule fois, sans oubli ni double débit ?** Aucun débit temporel ici.

- **Les reliquats et dépassements sont-ils conservés correctement ?** Pas de reliquat local.

- **Recalcule-t-on inutilement les prochaines échéances ?** Aucune échéance calculée.

- **Des barrières logicielles imposent-elles des sorties ou attentes évitables ?** Pas d’attente.

- **Les événements sont-ils délivrés au bon moment et dans le bon ordre ?** ResetDebounceFrames est consommé par les notifications VBlank, pas confondu avec des cycles CPU.

- **La taille d’un bloc est-elle artificiellement confondue avec un quantum indivisible ?** Pas de quantum imposé.

### Bloc 14 — Synchronisation et propriété

- **Chaque état mutable appartient-il à la bonne instance ?** Valeurs immuables.

- **Les puces restent-elles sur le thread machine dans le mode retenu ?** Consommateurs sur le parcours machine.

- **Y a-t-il des verrous, opérations atomiques ou attentes inutiles sur des données exclusivement locales ?** Aucun verrou.

- **Des ressources sont-elles acquises et libérées à répétition sans changement de propriétaire ?** Aucune ressource.

- **Les échanges entre threads ont-ils une publication et une consommation clairement définies ?** Pas de publication interthread.

### Bloc 15 — Dépendances et possibilités de traitement groupé

- **Quelles opérations dépendent réellement du résultat précédent ?** Assemblage des sorties dépend de l’état courant, pas d’une recherche de constante.

- **Quelles opérations indépendantes sont inutilement sérialisées ?** Aucune sérialisation indépendante.

- **Peut-on regrouper ou vectoriser certains calculs sans changer leurs résultats ?** Pas de SIMD applicable aux définitions.

- **Peut-on différer une publication jusqu’à sa consommation effective ?** Les effets des consommateurs restent au même moment.

- **Les changements préservent-ils les arrondis, saturations, débordements et effets matériels ?** Nommage seul : mêmes indices, bits et shifts ; aucun gain de vitesse annoncé.

### Bloc 16 — Contrats des helpers et du dynarec

- **Les lectures, écritures et effets déclarés correspondent-ils au traitement réel ?** Aucun effet déclaré par les constantes.

- **Des effets trop larges détruisent-ils inutilement les valeurs conservées ?** Aucun effet destructeur.

- **Les continuations et sorties reprennent-elles au bon endroit, sans refaire un effet déjà appliqué ?** Les continuations utilisent toujours les mêmes masques.

- **Les changements de contexte provoquent-ils des sorties nécessaires ou artificielles ?** Pas de contexte natif.

- **Des replis interprétés subsistent-ils pour compenser une limite logicielle évitable ?** Pas de dynarec lié à ces valeurs.

### Bloc 17 — Cycle de vie et ressources

- **Initialisation, reset, restauration et arrêt rétablissent-ils des états cohérents ?** Pas d’état de cycle de vie.

- **Les abonnements, handles, mappings et buffers sont-ils libérés exactement une fois ?** Aucune ressource.

- **Des caches sont-ils vidés alors que leur contenu reste valide ?** Pas de cache vidé.

- **Un reset partiel détruit-il inutilement des ressources coûteuses ?** Aucune allocation.

- **Une ancienne référence peut-elle survivre à une reconfiguration ?** Pas de référence externe.

### Bloc 18 — Erreurs et diagnostics

- **Les exceptions sont-elles utilisées comme contrôle de flux fréquent ?** Pas d’exception.

- **Les erreurs sont-elles avalées, transformées en succès ou masquées par un repli ?** Pas de repli.

- **Les journaux construisent-ils des chaînes ou parcourent-ils des données dans le chemin courant ?** Aucun journal.

- **Les contrôles identiques sont-ils répétés à plusieurs couches sans changement intermédiaire ?** Bornes vérifiées par correspondance des indices et dimensions de sortie.

- **Les validations nécessaires sont-elles placées au bon niveau ?** Définitions propres à la puce, pas à SaturnSmpcBus.

### Bloc 19 — Cohérence après réorganisation

- **Tous les appelants, namespaces, références et projets suivent-ils les déplacements ?** IntbackStatus adapté aux cinq noms ajoutés.

- **Les anciens chemins et doublons sont-ils effectivement retirés ?** Valeurs brutes ciblées retirées de cette réponse.

- **Les contrats publics restent-ils cohérents et limités au nécessaire ?** Constantes privées, aucune nouvelle API.

- **La documentation décrit-elle le fonctionnement conservé ?** Correction et routes documentées ; aucun test ou build exécuté.

## Fichier : Constants/Smpc.Constants.cs

### Bloc 1 — Responsabilité et emplacement

- **Le fichier représente-t-il une responsabilité clairement définie ?** Oui : identification de diagnostic et dimensions communes du SMPC.

- **Appartient-il à la machine, à une puce, à un module intégré ou à un service commun ?** À la puce SMPC.

- **Contient-il des comportements propres à d’autres machines qui devraient être séparés ?** Non.

- **Respecte-t-il les API publiques et le sens des dépendances ?** Valeurs internes, sans dépendance de machine.

### Bloc 2 — Utilité réelle

- **Le fichier et ses méthodes sont-ils effectivement utilisés ?** ChipName sert aux erreurs de contexte ; RegisterCount et SmemLength dimensionnent l’état et ses copies.

- **Existe-t-il une ancienne implémentation, un chemin abandonné ou une fonctionnalité dupliquée ?** Trois métadonnées sans lecteur supprimées.

- **Certains paramètres, champs, résultats ou calculs ne servent-ils plus ?** HardwareReference, MainClockFrequency et RtcClockFrequency retirées : aucune utilisation dans les routes examinées.

- **Les variantes et conditions de compilation ont-elles encore un consommateur ?** Pas de condition de compilation.

### Bloc 3 — Découpage et nommage

- **Le nom décrit-il précisément le contenu ?** Oui.

- **Les méthodes regroupées travaillent-elles sur la même responsabilité ?** Identification et dimensions de base du composant.

- **Certains fichiers fragmentent-ils artificiellement une seule opération ?** Pas de fichier supplémentaire créé pour trois valeurs.

- **Les namespaces, noms de types et visibilité correspondent-ils à leur propriétaire ?** Visibilité interne nécessaire aux types d’état associés ; aucune valeur publique.

- **Les fichiers sont-ils rangés dans les dossiers correspondant à leur responsabilité ?** Constants convient.

- **Les textes et valeurs en brut sont-ils isolés dans des ressources ou des constantes ?** Valeurs conservées isolées ici.

- **Les traductions sont-elles existantes pour tous les textes visibles par l’utilisateur ainsi que pour les messages d’erreur et de log ?** ChipName est invariant ; ChipException transmet un code de diagnostic commun.

### Bloc 4 — Parcours complet des appels

- **Qui appelle cette méthode, combien de fois et pour quelle quantité de travail ?** SmpcState alloue ses tableaux ; INTBACK/SetSmem utilisent la longueur ; contexte utilise le nom d’erreur.

- **Traverse-t-on des wrappers, interfaces, delegates ou conversions successifs sans nécessité ?** Aucun appel indirect pour utiliser une constante.

- **Une opération est-elle envoyée au mauvais composant, puis reroutée ?** Non.

- **Plusieurs chemins réalisent-ils la même opération différemment ?** Une seule définition des tailles conservées.

- **Les callbacks provoquent-ils des retours ou des appels réentrants inattendus ?** Aucun callback dans les définitions.

### Bloc 5 — Méthodes et traitements

- **Les préconditions et effets sont-ils clairement identifiables ?** Dimensions explicites et constantes.

- **Plusieurs méthodes ne font-elles que transmettre les mêmes arguments ?** Aucune méthode.

- **Peut-on fusionner un enchaînement toujours exécuté ensemble ?** Pas de traitement à fusionner.

- **À l’inverse, un traitement fréquent embarque-t-il des cas rares qui devraient être isolés ?** Pas de cas rare.

- **Les valeurs retournées évitent-elles de refaire une recherche ou un calcul ?** Pas de recherche exécutée.

### Bloc 6 — Boucles et progression

- **Chaque boucle produit-elle une progression utile ?** Aucune boucle ici ; copies SMEM bornées par SmemLength.

- **Recommence-t-elle un parcours déjà effectué ?** Pas de parcours ajouté.

- **Contient-elle des recherches imbriquées, scans complets ou recalculs évitables ?** Pas de scan.

- **Les bornes, sorties, reprises et compteurs sont-ils corrects ?** RegisterCount = 64 couvre les registres jusqu’à l’index 63 ; SMEM = 4.

- **Une liste est-elle reparcourue pour retrouver une information déjà disponible ?** Pas de liste.

### Bloc 7 — Fréquence et regroupement du travail

- **Le traitement est-il exécuté par instruction, accès mémoire, échantillon, ligne ou image ?** Dimensions utilisées à la création et aux opérations SMEM.

- **Cette granularité est-elle nécessaire ?** Oui.

- **Peut-on préparer une fois puis traiter plusieurs éléments ?** Aucune initialisation par accès.

- **Les initialisations, acquisitions et validations stables peuvent-elles vivre pendant tout le lot ?** Valeurs immuables.

- **Les frontières de lot préservent-elles les interactions matérielles attendues ?** Les quatre octets SMEM restent identiques.

### Bloc 8 — Calculs et états redondants

- **Recalcule-t-on une valeur dont les entrées n’ont pas changé ?** Pas de recalcul.

- **Relit-on plusieurs fois les mêmes registres, propriétés ou configurations ?** Pas de lecture externe.

- **Maintient-on plusieurs copies d’une information sans nécessité ?** Métadonnées inutilisées retirées plutôt que conservées comme faux réglages d’horloge.

- **Les recalculs et notifications sont-ils déclenchés uniquement par les changements pertinents ?** Aucune notification.

- **Les états dérivés sont-ils invalidés précisément ?** Aucun état dérivé.

### Bloc 9 — Accès mémoire et bus

- **La RAM ordinaire emprunte-t-elle un chemin direct approprié ?** Les tailles servent aux tableaux directs du contrôleur.

- **Les accès aux registres matériels conservent-ils leurs effets ?** Aucun effet de registre par les définitions.

- **Les traductions d’adresse, masques, miroirs, alignements et tailles sont-ils corrects ?** Dimensions cohérentes avec les plages des accesseurs.

- **Les lectures ou écritures sont-elles répétées, fractionnées ou converties inutilement ?** Pas de copie ajoutée.

- **Les transferts contigus peuvent-ils utiliser les opérations par blocs existantes ?** Opérations de bloc dans les consommateurs.

### Bloc 10 — Copies, conversions et allocations

- **Existe-t-il des copies de buffers ou d’état évitables ?** Aucune copie.

- **Les conversions de types, formats ou boutismes sont-elles répétées ?** Aucune conversion.

- **Des tableaux, listes, delegates ou objets sont-ils créés dans les chemins fréquents ?** Aucune allocation par la définition.

- **Les capacités et buffers sont-ils réutilisés correctement ?** Tableaux alloués par l’état, dimensions inchangées.

- **Un résultat peut-il être écrit directement dans sa destination finale ?** Pas de destination temporaire.

### Bloc 11 — Caches et réutilisation

- **Les clés représentent-elles toutes les conditions nécessaires, sans variations artificielles ?** Pas de cache.

- **Recherche-t-on les données ou traductions existantes avant de les reconstruire ?** Constantes partagées entre état et services.

- **Des entrées identiques ou des régions recouvrantes dupliquent-elles le stockage ?** Pas de table supplémentaire.

- **Les invalidations sont-elles trop larges ou trop fréquentes ?** Pas d’invalidation.

- **Les évictions provoquent-elles un cycle de reconstruction du travail encore utile ?** Pas d’éviction.

- **Les index correspondent-ils aux éléments réellement disponibles ?** 64 registres et quatre octets SMEM correspondant aux consommateurs.

### Bloc 12 — Files, FIFO et saturation

- **Capacités, occupation, producteurs et consommateurs sont-ils cohérents ?** Pas de FIFO.

- **Une saturation entraîne-t-elle une perte silencieuse, un écrasement ou une boucle ?** Pas de saturation introduite.

- **Les données consommées sont-elles retirées exactement une fois ?** Sans consommation.

- **Les données en attente conservent-elles leur ordre et leur durée de vie ?** Pas de donnée en attente ici.

- **Les traitements reprennent-ils correctement après saturation, annulation ou interruption ?** Sans objet.

### Bloc 13 — Temps émulé et ordonnancement

- **Les cycles sont-ils comptés une seule fois, sans oubli ni double débit ?** Les fréquences supprimées n’alimentaient aucun calcul temporel.

- **Les reliquats et dépassements sont-ils conservés correctement ?** Aucun reliquat local.

- **Recalcule-t-on inutilement les prochaines échéances ?** Aucune échéance.

- **Des barrières logicielles imposent-elles des sorties ou attentes évitables ?** Pas d’attente.

- **Les événements sont-ils délivrés au bon moment et dans le bon ordre ?** L’exécution reste pilotée en microsecondes par les services existants.

- **La taille d’un bloc est-elle artificiellement confondue avec un quantum indivisible ?** Pas de quantum imposé.

### Bloc 14 — Synchronisation et propriété

- **Chaque état mutable appartient-il à la bonne instance ?** Valeurs immuables.

- **Les puces restent-elles sur le thread machine dans le mode retenu ?** Consommateurs sous responsabilité du propriétaire de la puce.

- **Y a-t-il des verrous, opérations atomiques ou attentes inutiles sur des données exclusivement locales ?** Aucun verrou.

- **Des ressources sont-elles acquises et libérées à répétition sans changement de propriétaire ?** Aucune ressource.

- **Les échanges entre threads ont-ils une publication et une consommation clairement définies ?** Pas de publication interthread.

### Bloc 15 — Dépendances et possibilités de traitement groupé

- **Quelles opérations dépendent réellement du résultat précédent ?** Les tableaux dépendent des dimensions constantes.

- **Quelles opérations indépendantes sont inutilement sérialisées ?** Aucune opération indépendante bloquée.

- **Peut-on regrouper ou vectoriser certains calculs sans changer leurs résultats ?** Pas de SIMD applicable aux définitions.

- **Peut-on différer une publication jusqu’à sa consommation effective ?** Pas de publication.

- **Les changements préservent-ils les arrondis, saturations, débordements et effets matériels ?** Suppressions sans effet exécuté ; aucun gain de vitesse annoncé.

### Bloc 16 — Contrats des helpers et du dynarec

- **Les lectures, écritures et effets déclarés correspondent-ils au traitement réel ?** Aucun effet de helper ou code natif.

- **Des effets trop larges détruisent-ils inutilement les valeurs conservées ?** Aucun état détruit.

- **Les continuations et sorties reprennent-elles au bon endroit, sans refaire un effet déjà appliqué ?** Pas de continuation.

- **Les changements de contexte provoquent-ils des sorties nécessaires ou artificielles ?** Pas de contexte natif.

- **Des replis interprétés subsistent-ils pour compenser une limite logicielle évitable ?** Pas de dynarec lié à ces valeurs.

### Bloc 17 — Cycle de vie et ressources

- **Initialisation, reset, restauration et arrêt rétablissent-ils des états cohérents ?** Valeurs sans cycle de vie.

- **Les abonnements, handles, mappings et buffers sont-ils libérés exactement une fois ?** Aucune ressource.

- **Des caches sont-ils vidés alors que leur contenu reste valide ?** Pas de cache vidé.

- **Un reset partiel détruit-il inutilement des ressources coûteuses ?** Aucune allocation.

- **Une ancienne référence peut-elle survivre à une reconfiguration ?** Pas de référence externe.

### Bloc 18 — Erreurs et diagnostics

- **Les exceptions sont-elles utilisées comme contrôle de flux fréquent ?** Pas d’exception.

- **Les erreurs sont-elles avalées, transformées en succès ou masquées par un repli ?** Pas de repli.

- **Les journaux construisent-ils des chaînes ou parcourent-ils des données dans le chemin courant ?** Pas de journal construit ; nom invariant seulement pour diagnostic.

- **Les contrôles identiques sont-ils répétés à plusieurs couches sans changement intermédiaire ?** Dimensions vérifiées avec leurs plages de consommateurs.

- **Les validations nécessaires sont-elles placées au bon niveau ?** Valeurs propres à la puce, pas aux boards Saturn.

### Bloc 19 — Cohérence après réorganisation

- **Tous les appelants, namespaces, références et projets suivent-ils les déplacements ?** Aucun lecteur des trois symboles retirés trouvé dans les sources et tests examinés.

- **Les anciens chemins et doublons sont-ils effectivement retirés ?** Déclarations inutilisées supprimées.

- **Les contrats publics restent-ils cohérents et limités au nécessaire ?** Constantes restantes internes, aucune API publique ajoutée.

- **La documentation décrit-elle le fonctionnement conservé ?** Suppressions et tailles conservées décrites ; aucun test ou build exécuté.

## Fichier : Constants/Smpc.Peripheral.Constants.cs

### Bloc 1 — Responsabilité et emplacement

- **Le fichier représente-t-il une responsabilité clairement définie ?** Oui : dimensions et bits des échanges périphériques.

- **Appartient-il à la machine, à une puce, à un module intégré ou à un service commun ?** À SMPC.

- **Contient-il des comportements propres à d’autres machines qui devraient être séparés ?** Non.

- **Respecte-t-il les API publiques et le sens des dépendances ?** Constantes privées ou internes aux types d’état associés ; pas de puce concrète appelée.

### Bloc 2 — Utilité réelle

- **Le fichier et ses méthodes sont-ils effectivement utilisés ?** Tous les symboles conservés ont un usage dans état, contexte, ports directs ou INTBACK.

- **Existe-t-il une ancienne implémentation, un chemin abandonné ou une fonctionnalité dupliquée ?** PeripheralFirstStatus était un ancien statut composé sans lecteur : supprimé.

- **Certains paramètres, champs, résultats ou calculs ne servent-ils plus ?** Aucun autre symbole inutilisé trouvé dans ce fichier.

- **Les variantes et conditions de compilation ont-elles encore un consommateur ?** Pas de condition de compilation.

### Bloc 3 — Découpage et nommage

- **Le nom décrit-il précisément le contenu ?** Oui.

- **Les méthodes regroupées travaillent-elles sur la même responsabilité ?** Les valeurs décrivent le protocole périphérique.

- **Certains fichiers fragmentent-ils artificiellement une seule opération ?** Pas de fichier par masque ajouté.

- **Les namespaces, noms de types et visibilité correspondent-ils à leur propriétaire ?** Valeurs internes limitées aux dimensions utilisées par l’état ; protocole privé.

- **Les fichiers sont-ils rangés dans les dossiers correspondant à leur responsabilité ?** Constants convient.

- **Les textes et valeurs en brut sont-ils isolés dans des ressources ou des constantes ?** Valeurs nommées ; statut de premier paquet composé par ses bits existants.

- **Les traductions sont-elles existantes pour tous les textes visibles par l’utilisateur ainsi que pour les messages d’erreur et de log ?** Aucun texte.

### Bloc 4 — Parcours complet des appels

- **Qui appelle cette méthode, combien de fois et pour quelle quantité de travail ?** Ports directs aux accès registre ; INTBACK par paquet ; dimensions à création/restauration.

- **Traverse-t-on des wrappers, interfaces, delegates ou conversions successifs sans nécessité ?** Pas d’appel pour obtenir une constante.

- **Une opération est-elle envoyée au mauvais composant, puis reroutée ?** La machine construit les données de périphérique ; SMPC les reçoit par son bus.

- **Plusieurs chemins réalisent-ils la même opération différemment ?** Le même masque de pins sert aux lectures/écritures directes.

- **Les callbacks provoquent-ils des retours ou des appels réentrants inattendus ?** Les constantes ne déclenchent pas de callback ; le bus collecte les ports.

### Bloc 5 — Méthodes et traitements

- **Les préconditions et effets sont-ils clairement identifiables ?** Modes et tailles explicites.

- **Plusieurs méthodes ne font-elles que transmettre les mêmes arguments ?** Aucune méthode.

- **Peut-on fusionner un enchaînement toujours exécuté ensemble ?** Les bits de statut sont déjà combinés dans IntbackPeripheral.

- **À l’inverse, un traitement fréquent embarque-t-il des cas rares qui devraient être isolés ?** Pas de cas rare introduit.

- **Les valeurs retournées évitent-elles de refaire une recherche ou un calcul ?** Pas de lookup.

### Bloc 6 — Boucles et progression

- **Chaque boucle produit-elle une progression utile ?** Aucune boucle ici ; CopyPeripheral progresse par nombre copié.

- **Recommence-t-elle un parcours déjà effectué ?** Pas de parcours ajouté.

- **Contient-elle des recherches imbriquées, scans complets ou recalculs évitables ?** Pas de scan.

- **Les bornes, sorties, reprises et compteurs sont-ils corrects ?** 15 et 255 octets tiennent dans 256 ; copie limitée au span de sortie disponible.

- **Une liste est-elle reparcourue pour retrouver une information déjà disponible ?** Pas de liste.

### Bloc 7 — Fréquence et regroupement du travail

- **Le traitement est-il exécuté par instruction, accès mémoire, échantillon, ligne ou image ?** Aux accès de port et paquets INTBACK.

- **Cette granularité est-elle nécessaire ?** Oui.

- **Peut-on préparer une fois puis traiter plusieurs éléments ?** Copie groupée par span dans les consommateurs.

- **Les initialisations, acquisitions et validations stables peuvent-elles vivre pendant tout le lot ?** Buffers de port alloués une fois.

- **Les frontières de lot préservent-elles les interactions matérielles attendues ?** Les continuations conservent l’offset du paquet.

### Bloc 8 — Calculs et états redondants

- **Recalcule-t-on une valeur dont les entrées n’ont pas changé ?** Pas de recalcul de constante.

- **Relit-on plusieurs fois les mêmes registres, propriétés ou configurations ?** Aucune lecture externe.

- **Maintient-on plusieurs copies d’une information sans nécessité ?** Masques de valeur identique gardent des noms différents quand leur champ diffère.

- **Les recalculs et notifications sont-ils déclenchés uniquement par les changements pertinents ?** Statuts publiés par les consommateurs.

- **Les états dérivés sont-ils invalidés précisément ?** Pas d’état dérivé ici.

### Bloc 9 — Accès mémoire et bus

- **La RAM ordinaire emprunte-t-elle un chemin direct approprié ?** Dimensions pour buffers directs.

- **Les accès aux registres matériels conservent-ils leurs effets ?** Pins, direction et latch restent combinés par UpdateDirectPort.

- **Les traductions d’adresse, masques, miroirs, alignements et tailles sont-ils corrects ?** Deux ports, pins sur sept bits, modes sur deux bits.

- **Les lectures ou écritures sont-elles répétées, fractionnées ou converties inutilement ?** Aucune copie ajoutée.

- **Les transferts contigus peuvent-ils utiliser les opérations par blocs existantes ?** CopyTo utilisé pour les données périphériques.

### Bloc 10 — Copies, conversions et allocations

- **Existe-t-il des copies de buffers ou d’état évitables ?** Aucune copie par les définitions.

- **Les conversions de types, formats ou boutismes sont-elles répétées ?** Décalage de nibble nommé.

- **Des tableaux, listes, delegates ou objets sont-ils créés dans les chemins fréquents ?** Aucune allocation par une constante.

- **Les capacités et buffers sont-ils réutilisés correctement ?** Buffers existants réutilisés.

- **Un résultat peut-il être écrit directement dans sa destination finale ?** INTBACK écrit dans Output.

### Bloc 11 — Caches et réutilisation

- **Les clés représentent-elles toutes les conditions nécessaires, sans variations artificielles ?** Pas de cache.

- **Recherche-t-on les données ou traductions existantes avant de les reconstruire ?** Les mêmes symboles sont utilisés dans les chemins concernés.

- **Des entrées identiques ou des régions recouvrantes dupliquent-elles le stockage ?** PeripheralFirstStatus redondant sans lecteur retiré.

- **Les invalidations sont-elles trop larges ou trop fréquentes ?** Pas d’invalidation.

- **Les évictions provoquent-elles un cycle de reconstruction du travail encore utile ?** Pas d’éviction.

- **Les index correspondent-ils aux éléments réellement disponibles ?** Deux ports correspondent aux deux slots d’état.

### Bloc 12 — Files, FIFO et saturation

- **Capacités, occupation, producteurs et consommateurs sont-ils cohérents ?** Buffer de 256 par port ; modes bornés à 15/255 ; sortie de 32 octets.

- **Une saturation entraîne-t-elle une perte silencieuse, un écrasement ou une boucle ?** Copie limitée à l’espace restant, pas d’écrasement.

- **Les données consommées sont-elles retirées exactement une fois ?** Offset avancé du nombre réellement copié.

- **Les données en attente conservent-elles leur ordre et leur durée de vie ?** Port 1 avant port 2 et continuation conservée.

- **Les traitements reprennent-ils correctement après saturation, annulation ou interruption ?** EndIntback/reset annulent le protocole ; constantes inchangées.

### Bloc 13 — Temps émulé et ordonnancement

- **Les cycles sont-ils comptés une seule fois, sans oubli ni double débit ?** Aucun cycle débité.

- **Les reliquats et dépassements sont-ils conservés correctement ?** Pas de reliquat local.

- **Recalcule-t-on inutilement les prochaines échéances ?** Aucune échéance calculée ici.

- **Des barrières logicielles imposent-elles des sorties ou attentes évitables ?** Pas d’attente.

- **Les événements sont-ils délivrés au bon moment et dans le bon ordre ?** Collecte et continuation restent ordonnancées par les services.

- **La taille d’un bloc est-elle artificiellement confondue avec un quantum indivisible ?** Pas de quantum imposé.

### Bloc 14 — Synchronisation et propriété

- **Chaque état mutable appartient-il à la bonne instance ?** Valeurs immuables.

- **Les puces restent-elles sur le thread machine dans le mode retenu ?** Consommateurs sous le parcours machine.

- **Y a-t-il des verrous, opérations atomiques ou attentes inutiles sur des données exclusivement locales ?** Aucun verrou.

- **Des ressources sont-elles acquises et libérées à répétition sans changement de propriétaire ?** Aucune ressource.

- **Les échanges entre threads ont-ils une publication et une consommation clairement définies ?** Pas de publication interthread.

### Bloc 15 — Dépendances et possibilités de traitement groupé

- **Quelles opérations dépendent réellement du résultat précédent ?** Résultat direct dépend des latches et données ; paquet dépend des offsets.

- **Quelles opérations indépendantes sont inutilement sérialisées ?** Aucune sérialisation indépendante dans les définitions.

- **Peut-on regrouper ou vectoriser certains calculs sans changer leurs résultats ?** Copies de bloc déjà présentes.

- **Peut-on différer une publication jusqu’à sa consommation effective ?** Statut publié par le service, pas la définition.

- **Les changements préservent-ils les arrondis, saturations, débordements et effets matériels ?** Suppression d’un symbole sans lecteur seulement ; aucun gain de vitesse annoncé.

### Bloc 16 — Contrats des helpers et du dynarec

- **Les lectures, écritures et effets déclarés correspondent-ils au traitement réel ?** Pas d’effet de helper.

- **Des effets trop larges détruisent-ils inutilement les valeurs conservées ?** Pas d’état détruit.

- **Les continuations et sorties reprennent-elles au bon endroit, sans refaire un effet déjà appliqué ?** Les mêmes bits de continuation sont conservés.

- **Les changements de contexte provoquent-ils des sorties nécessaires ou artificielles ?** Pas de contexte natif.

- **Des replis interprétés subsistent-ils pour compenser une limite logicielle évitable ?** Pas de dynarec lié à ces valeurs.

### Bloc 17 — Cycle de vie et ressources

- **Initialisation, reset, restauration et arrêt rétablissent-ils des états cohérents ?** Pas d’état de cycle de vie.

- **Les abonnements, handles, mappings et buffers sont-ils libérés exactement une fois ?** Aucune ressource.

- **Des caches sont-ils vidés alors que leur contenu reste valide ?** Pas de cache vidé.

- **Un reset partiel détruit-il inutilement des ressources coûteuses ?** Aucune allocation.

- **Une ancienne référence peut-elle survivre à une reconfiguration ?** Pas de référence externe.

### Bloc 18 — Erreurs et diagnostics

- **Les exceptions sont-elles utilisées comme contrôle de flux fréquent ?** Pas d’exception.

- **Les erreurs sont-elles avalées, transformées en succès ou masquées par un repli ?** Pas de repli.

- **Les journaux construisent-ils des chaînes ou parcourent-ils des données dans le chemin courant ?** Aucun journal.

- **Les contrôles identiques sont-ils répétés à plusieurs couches sans changement intermédiaire ?** Capacité et longueurs cohérentes avec les consommateurs.

- **Les validations nécessaires sont-elles placées au bon niveau ?** Valeurs de protocole dans la puce ; périphériques construits par la machine.

### Bloc 19 — Cohérence après réorganisation

- **Tous les appelants, namespaces, références et projets suivent-ils les déplacements ?** Aucun appelant de PeripheralFirstStatus à adapter.

- **Les anciens chemins et doublons sont-ils effectivement retirés ?** Déclaration sans lecteur supprimée.

- **Les contrats publics restent-ils cohérents et limités au nécessaire ?** Constantes non publiques.

- **La documentation décrit-elle le fonctionnement conservé ?** Dimensions et routes décrites ; aucun test ou build exécuté.

## Fichier : Constants/Smpc.Register.Constants.cs

### Bloc 1 — Responsabilité et emplacement

- **Le fichier représente-t-il une responsabilité clairement définie ?** Oui : adresses, index et bits des registres SMPC.

- **Appartient-il à la machine, à une puce, à un module intégré ou à un service commun ?** À la puce SMPC.

- **Contient-il des comportements propres à d’autres machines qui devraient être séparés ?** Non.

- **Respecte-t-il les API publiques et le sens des dépendances ?** Constantes privées ; index internes partagés avec l’état seulement.

### Bloc 2 — Utilité réelle

- **Le fichier et ses méthodes sont-ils effectivement utilisés ?** Tous les symboles sont utilisés dans registres, état ou contexte.

- **Existe-t-il une ancienne implémentation, un chemin abandonné ou une fonctionnalité dupliquée ?** Pas d’ancien mapping concurrent trouvé.

- **Certains paramètres, champs, résultats ou calculs ne servent-ils plus ?** Aucune constante sans lecteur trouvée.

- **Les variantes et conditions de compilation ont-elles encore un consommateur ?** Pas de condition de compilation.

### Bloc 3 — Découpage et nommage

- **Le nom décrit-il précisément le contenu ?** Oui.

- **Les méthodes regroupées travaillent-elles sur la même responsabilité ?** Une cartographie de registres.

- **Certains fichiers fragmentent-ils artificiellement une seule opération ?** Pas de fichier par registre créé.

- **Les namespaces, noms de types et visibilité correspondent-ils à leur propriétaire ?** Classe partielle propriétaire ; visibilité non publique.

- **Les fichiers sont-ils rangés dans les dossiers correspondant à leur responsabilité ?** Constants convient.

- **Les textes et valeurs en brut sont-ils isolés dans des ressources ou des constantes ?** Adresses et masques isolés dans ce fichier.

- **Les traductions sont-elles existantes pour tous les textes visibles par l’utilisateur ainsi que pour les messages d’erreur et de log ?** Aucun texte.

### Bloc 4 — Parcours complet des appels

- **Qui appelle cette méthode, combien de fois et pour quelle quantité de travail ?** ReadByte/WriteByte utilisent les adresses ; SmpcState et contexte utilisent les index.

- **Traverse-t-on des wrappers, interfaces, delegates ou conversions successifs sans nécessité ?** Décodage direct, sans banque globale de registres.

- **Une opération est-elle envoyée au mauvais composant, puis reroutée ?** Routes CPU/DMA Saturn appellent l’API publique de la puce.

- **Plusieurs chemins réalisent-ils la même opération différemment ?** Même masque et décalage pour lecture et écriture.

- **Les callbacks provoquent-ils des retours ou des appels réentrants inattendus ?** Pas de callback dans les définitions.

### Bloc 5 — Méthodes et traitements

- **Les préconditions et effets sont-ils clairement identifiables ?** Adresses d’octets impairs et index de tableaux explicitement séparés.

- **Plusieurs méthodes ne font-elles que transmettre les mêmes arguments ?** Aucune méthode.

- **Peut-on fusionner un enchaînement toujours exécuté ensemble ?** Pas de traitement à fusionner.

- **À l’inverse, un traitement fréquent embarque-t-il des cas rares qui devraient être isolés ?** Pas de cas rare introduit.

- **Les valeurs retournées évitent-elles de refaire une recherche ou un calcul ?** Pas de recherche exécutée.

### Bloc 6 — Boucles et progression

- **Chaque boucle produit-elle une progression utile ?** Aucune boucle.

- **Recommence-t-elle un parcours déjà effectué ?** Pas de parcours ajouté.

- **Contient-elle des recherches imbriquées, scans complets ou recalculs évitables ?** Pas de scan.

- **Les bornes, sorties, reprises et compteurs sont-ils corrects ?** Masque 0x7f puis adresse >> 1 donne 0..63 ; sortie 16..47 ; statut 48/49 ; ports 58..63.

- **Une liste est-elle reparcourue pour retrouver une information déjà disponible ?** Pas de liste.

### Bloc 7 — Fréquence et regroupement du travail

- **Le traitement est-il exécuté par instruction, accès mémoire, échantillon, ligne ou image ?** Par accès de registre.

- **Cette granularité est-elle nécessaire ?** Oui.

- **Peut-on préparer une fois puis traiter plusieurs éléments ?** Aucun travail exécuté par une définition.

- **Les initialisations, acquisitions et validations stables peuvent-elles vivre pendant tout le lot ?** Valeurs immuables.

- **Les frontières de lot préservent-elles les interactions matérielles attendues ?** Effets de port conservés dans les services.

### Bloc 8 — Calculs et états redondants

- **Recalcule-t-on une valeur dont les entrées n’ont pas changé ?** Pas de recalcul.

- **Relit-on plusieurs fois les mêmes registres, propriétés ou configurations ?** Pas de lecture externe.

- **Maintient-on plusieurs copies d’une information sans nécessité ?** Adresse et index sont deux représentations nécessaires, pas deux stocks de registres.

- **Les recalculs et notifications sont-ils déclenchés uniquement par les changements pertinents ?** Notifications dans les services.

- **Les états dérivés sont-ils invalidés précisément ?** Pas d’état dérivé.

### Bloc 9 — Accès mémoire et bus

- **La RAM ordinaire emprunte-t-elle un chemin direct approprié ?** Mapping vers le tableau direct de 64 octets.

- **Les accès aux registres matériels conservent-ils leurs effets ?** Lecture des ports actualise les pins ; écriture applique direction et sélection.

- **Les traductions d’adresse, masques, miroirs, alignements et tailles sont-ils corrects ?** Plages et décalage cohérents avec les accesseurs de SmpcState.

- **Les lectures ou écritures sont-elles répétées, fractionnées ou converties inutilement ?** Pas de copie ajoutée.

- **Les transferts contigus peuvent-ils utiliser les opérations par blocs existantes ?** Pas de transfert par blocs à ajouter au port.

### Bloc 10 — Copies, conversions et allocations

- **Existe-t-il des copies de buffers ou d’état évitables ?** Aucune copie.

- **Les conversions de types, formats ou boutismes sont-elles répétées ?** Conversion adresse vers index nommée.

- **Des tableaux, listes, delegates ou objets sont-ils créés dans les chemins fréquents ?** Aucune allocation.

- **Les capacités et buffers sont-ils réutilisés correctement ?** Tableau existant.

- **Un résultat peut-il être écrit directement dans sa destination finale ?** Accès aux slots finaux.

### Bloc 11 — Caches et réutilisation

- **Les clés représentent-elles toutes les conditions nécessaires, sans variations artificielles ?** Pas de cache.

- **Recherche-t-on les données ou traductions existantes avant de les reconstruire ?** Les mêmes définitions sont réutilisées.

- **Des entrées identiques ou des régions recouvrantes dupliquent-elles le stockage ?** Pas de seconde table de mapping.

- **Les invalidations sont-elles trop larges ou trop fréquentes ?** Pas d’invalidation.

- **Les évictions provoquent-elles un cycle de reconstruction du travail encore utile ?** Pas d’éviction.

- **Les index correspondent-ils aux éléments réellement disponibles ?** Index maximal 63 dans RegisterCount 64.

### Bloc 12 — Files, FIFO et saturation

- **Capacités, occupation, producteurs et consommateurs sont-ils cohérents ?** Pas de FIFO.

- **Une saturation entraîne-t-elle une perte silencieuse, un écrasement ou une boucle ?** Pas de saturation introduite.

- **Les données consommées sont-elles retirées exactement une fois ?** Sans consommation.

- **Les données en attente conservent-elles leur ordre et leur durée de vie ?** Pas de données en attente ici.

- **Les traitements reprennent-ils correctement après saturation, annulation ou interruption ?** Sans objet.

### Bloc 13 — Temps émulé et ordonnancement

- **Les cycles sont-ils comptés une seule fois, sans oubli ni double débit ?** Pas de cycle débité.

- **Les reliquats et dépassements sont-ils conservés correctement ?** Pas de reliquat local.

- **Recalcule-t-on inutilement les prochaines échéances ?** Pas d’échéance.

- **Des barrières logicielles imposent-elles des sorties ou attentes évitables ?** Pas d’attente.

- **Les événements sont-ils délivrés au bon moment et dans le bon ordre ?** Les effets restent au moment de l’accès de port.

- **La taille d’un bloc est-elle artificiellement confondue avec un quantum indivisible ?** Pas de quantum imposé.

### Bloc 14 — Synchronisation et propriété

- **Chaque état mutable appartient-il à la bonne instance ?** Valeurs immuables.

- **Les puces restent-elles sur le thread machine dans le mode retenu ?** Accès sous le parcours machine.

- **Y a-t-il des verrous, opérations atomiques ou attentes inutiles sur des données exclusivement locales ?** Aucun verrou.

- **Des ressources sont-elles acquises et libérées à répétition sans changement de propriétaire ?** Aucune ressource.

- **Les échanges entre threads ont-ils une publication et une consommation clairement définies ?** Pas de publication interthread.

### Bloc 15 — Dépendances et possibilités de traitement groupé

- **Quelles opérations dépendent réellement du résultat précédent ?** Masquage puis parité puis index.

- **Quelles opérations indépendantes sont inutilement sérialisées ?** Aucune opération indépendante bloquée.

- **Peut-on regrouper ou vectoriser certains calculs sans changer leurs résultats ?** Pas de SIMD applicable aux définitions.

- **Peut-on différer une publication jusqu’à sa consommation effective ?** Effets publiés par les services de registre.

- **Les changements préservent-ils les arrondis, saturations, débordements et effets matériels ?** Aucun changement des adresses ou accès pendant cette revue.

### Bloc 16 — Contrats des helpers et du dynarec

- **Les lectures, écritures et effets déclarés correspondent-ils au traitement réel ?** Pas d’effet de helper.

- **Des effets trop larges détruisent-ils inutilement les valeurs conservées ?** Pas d’état détruit.

- **Les continuations et sorties reprennent-elles au bon endroit, sans refaire un effet déjà appliqué ?** Les accès de registre restent exécutés une fois.

- **Les changements de contexte provoquent-ils des sorties nécessaires ou artificielles ?** Pas de contexte natif.

- **Des replis interprétés subsistent-ils pour compenser une limite logicielle évitable ?** Pas de dynarec lié à ces valeurs.

### Bloc 17 — Cycle de vie et ressources

- **Initialisation, reset, restauration et arrêt rétablissent-ils des états cohérents ?** Pas d’état de cycle de vie.

- **Les abonnements, handles, mappings et buffers sont-ils libérés exactement une fois ?** Aucune ressource.

- **Des caches sont-ils vidés alors que leur contenu reste valide ?** Pas de cache vidé.

- **Un reset partiel détruit-il inutilement des ressources coûteuses ?** Aucune allocation.

- **Une ancienne référence peut-elle survivre à une reconfiguration ?** Pas de référence externe.

### Bloc 18 — Erreurs et diagnostics

- **Les exceptions sont-elles utilisées comme contrôle de flux fréquent ?** Pas d’exception.

- **Les erreurs sont-elles avalées, transformées en succès ou masquées par un repli ?** Pas de repli.

- **Les journaux construisent-ils des chaînes ou parcourent-ils des données dans le chemin courant ?** Aucun journal.

- **Les contrôles identiques sont-ils répétés à plusieurs couches sans changement intermédiaire ?** Bornes vérifiées par correspondance tableau/plages.

- **Les validations nécessaires sont-elles placées au bon niveau ?** Cartographie interne au contrôleur ; base d’adresse machine dans Saturn.

### Bloc 19 — Cohérence après réorganisation

- **Tous les appelants, namespaces, références et projets suivent-ils les déplacements ?** Aucun déplacement effectué.

- **Les anciens chemins et doublons sont-ils effectivement retirés ?** Pas de doublon créé.

- **Les contrats publics restent-ils cohérents et limités au nécessaire ?** Constantes privées/internes, aucune API publique ajoutée.

- **La documentation décrit-elle le fonctionnement conservé ?** Mapping conservé décrit ; aucun test ou build exécuté.

## Fichier : Constants/Smpc.Rtc.Constants.cs

### Bloc 1 — Responsabilité et emplacement

- **Le fichier représente-t-il une responsabilité clairement définie ?** Oui : dimensions et bornes scalaires RTC.

- **Appartient-il à la machine, à une puce, à un module intégré ou à un service commun ?** À SMPC.

- **Contient-il des comportements propres à d’autres machines qui devraient être séparés ?** Non.

- **Respecte-t-il les API publiques et le sens des dépendances ?** Constantes privées ou internes à l’état RTC.

### Bloc 2 — Utilité réelle

- **Le fichier et ses méthodes sont-ils effectivement utilisés ?** RtcDataLength dimensionne données et entrées ; unité temporelle et bornes servent à la progression RTC.

- **Existe-t-il une ancienne implémentation, un chemin abandonné ou une fonctionnalité dupliquée ?** Tables déplacées, pas dupliquées.

- **Certains paramètres, champs, résultats ou calculs ne servent-ils plus ?** Les constantes scalaires sont utilisées ; les indices et bases BCD ajoutés lors de la revue du constructeur nomment ses valeurs existantes.

- **Les variantes et conditions de compilation ont-elles encore un consommateur ?** Pas de condition de compilation.

### Bloc 3 — Découpage et nommage

- **Le nom décrit-il précisément le contenu ?** Oui après séparation des tables.

- **Les méthodes regroupées travaillent-elles sur la même responsabilité ?** Valeurs scalaires de la RTC.

- **Certains fichiers fragmentent-ils artificiellement une seule opération ?** Les deux tables sont regroupées dans un seul fichier, pas séparées artificiellement.

- **Les namespaces, noms de types et visibilité correspondent-ils à leur propriétaire ?** Namespace et classe partielle conservés ; propriétés de tables privées.

- **Les fichiers sont-ils rangés dans les dossiers correspondant à leur responsabilité ?** Correction : tables dans Tables/Smpc.Rtc.Tables.cs ; constantes scalaires ici.

- **Les textes et valeurs en brut sont-ils isolés dans des ressources ou des constantes ?** Valeurs nommées ; tables déplacées sans modifier leurs octets ; indices RTC et bases BCD nommés pour l’initialisation.

- **Les traductions sont-elles existantes pour tous les textes visibles par l’utilisateur ainsi que pour les messages d’erreur et de log ?** Aucun texte.

### Bloc 4 — Parcours complet des appels

- **Qui appelle cette méthode, combien de fois et pour quelle quantité de travail ?** Construction, SetTime, INTBACK, contexte et timing utilisent ces dimensions et bornes.

- **Traverse-t-on des wrappers, interfaces, delegates ou conversions successifs sans nécessité ?** Pas d’appel indirect pour les constantes.

- **Une opération est-elle envoyée au mauvais composant, puis reroutée ?** La machine fournit le temps initial ; la puce conserve et avance ses données.

- **Plusieurs chemins réalisent-ils la même opération différemment ?** Même longueur de sept octets pour RTC et commande SetTime.

- **Les callbacks provoquent-ils des retours ou des appels réentrants inattendus ?** Aucun callback dans les définitions.

### Bloc 5 — Méthodes et traitements

- **Les préconditions et effets sont-ils clairement identifiables ?** Longueur sept, microsecondes/seconde et bornes BCD explicites.

- **Plusieurs méthodes ne font-elles que transmettre les mêmes arguments ?** Aucune méthode.

- **Peut-on fusionner un enchaînement toujours exécuté ensemble ?** Pas de traitement à fusionner.

- **À l’inverse, un traitement fréquent embarque-t-il des cas rares qui devraient être isolés ?** Pas de cas rare introduit.

- **Les valeurs retournées évitent-elles de refaire une recherche ou un calcul ?** Pas de lookup pour les scalaires.

### Bloc 6 — Boucles et progression

- **Chaque boucle produit-elle une progression utile ?** Aucune boucle ici ; AdvanceRtc progresse par secondes.

- **Recommence-t-elle un parcours déjà effectué ?** Pas de parcours ajouté.

- **Contient-elle des recherches imbriquées, scans complets ou recalculs évitables ?** Pas de scan.

- **Les bornes, sorties, reprises et compteurs sont-ils corrects ?** Sept octets RTC correspondent aux champs écrits et copiés ; 0x59 et 0x23 sont des bornes BCD.

- **Une liste est-elle reparcourue pour retrouver une information déjà disponible ?** La table des mois n’est plus dans ce fichier.

### Bloc 7 — Fréquence et regroupement du travail

- **Le traitement est-il exécuté par instruction, accès mémoire, échantillon, ligne ou image ?** Constantes consommées lors de copie ou progression temporelle.

- **Cette granularité est-elle nécessaire ?** Oui.

- **Peut-on préparer une fois puis traiter plusieurs éléments ?** Aucune initialisation par accès.

- **Les initialisations, acquisitions et validations stables peuvent-elles vivre pendant tout le lot ?** Valeurs immuables.

- **Les frontières de lot préservent-elles les interactions matérielles attendues ?** Progression RTC inchangée par le déplacement.

### Bloc 8 — Calculs et états redondants

- **Recalcule-t-on une valeur dont les entrées n’ont pas changé ?** Pas de recalcul.

- **Relit-on plusieurs fois les mêmes registres, propriétés ou configurations ?** Pas de lecture externe.

- **Maintient-on plusieurs copies d’une information sans nécessité ?** Tables retirées de l’ancien emplacement.

- **Les recalculs et notifications sont-ils déclenchés uniquement par les changements pertinents ?** Notifications dans les services, pas ici.

- **Les états dérivés sont-ils invalidés précisément ?** Pas d’état dérivé.

### Bloc 9 — Accès mémoire et bus

- **La RAM ordinaire emprunte-t-elle un chemin direct approprié ?** Dimensions pour le tableau RTC.

- **Les accès aux registres matériels conservent-ils leurs effets ?** SetTime et INTBACK gardent leurs effets.

- **Les traductions d’adresse, masques, miroirs, alignements et tailles sont-ils corrects ?** Bornes comparées aux octets BCD sans conversion de calendrier hôte.

- **Les lectures ou écritures sont-elles répétées, fractionnées ou converties inutilement ?** Aucune copie ajoutée.

- **Les transferts contigus peuvent-ils utiliser les opérations par blocs existantes ?** Copie groupée des sept octets dans les consommateurs.

### Bloc 10 — Copies, conversions et allocations

- **Existe-t-il des copies de buffers ou d’état évitables ?** Aucune copie par les définitions.

- **Les conversions de types, formats ou boutismes sont-elles répétées ?** BCD conservé, pas de changement de format.

- **Des tableaux, listes, delegates ou objets sont-ils créés dans les chemins fréquents ?** Aucune allocation de tas par les constantes.

- **Les capacités et buffers sont-ils réutilisés correctement ?** Tableau RTC réutilisé.

- **Un résultat peut-il être écrit directement dans sa destination finale ?** Pas de destination temporaire.

### Bloc 11 — Caches et réutilisation

- **Les clés représentent-elles toutes les conditions nécessaires, sans variations artificielles ?** Pas de cache.

- **Recherche-t-on les données ou traductions existantes avant de les reconstruire ?** Les mêmes dimensions sont partagées.

- **Des entrées identiques ou des régions recouvrantes dupliquent-elles le stockage ?** Pas de seconde copie des tables après déplacement.

- **Les invalidations sont-elles trop larges ou trop fréquentes ?** Pas d’invalidation.

- **Les évictions provoquent-elles un cycle de reconstruction du travail encore utile ?** Pas d’éviction.

- **Les index correspondent-ils aux éléments réellement disponibles ?** Sept champs RTC, indices 0..6.

### Bloc 12 — Files, FIFO et saturation

- **Capacités, occupation, producteurs et consommateurs sont-ils cohérents ?** Pas de FIFO.

- **Une saturation entraîne-t-elle une perte silencieuse, un écrasement ou une boucle ?** Pas de saturation introduite.

- **Les données consommées sont-elles retirées exactement une fois ?** Pas de consommation de file.

- **Les données en attente conservent-elles leur ordre et leur durée de vie ?** Reste de microsecondes conservé dans l’état, pas dans les constantes.

- **Les traitements reprennent-ils correctement après saturation, annulation ou interruption ?** Sans effet sur annulation.

### Bloc 13 — Temps émulé et ordonnancement

- **Les cycles sont-ils comptés une seule fois, sans oubli ni double débit ?** MicrosecondsPerSecond définit l’unité de progression, pas un débit ajouté.

- **Les reliquats et dépassements sont-ils conservés correctement ?** Le reliquat reste dans SmpcRtcState.Microseconds.

- **Recalcule-t-on inutilement les prochaines échéances ?** Pas d’échéance calculée ici.

- **Des barrières logicielles imposent-elles des sorties ou attentes évitables ?** Pas d’attente.

- **Les événements sont-ils délivrés au bon moment et dans le bon ordre ?** Les secondes sont avancées par le timing existant.

- **La taille d’un bloc est-elle artificiellement confondue avec un quantum indivisible ?** Pas de quantum d’exécution imposé.

### Bloc 14 — Synchronisation et propriété

- **Chaque état mutable appartient-il à la bonne instance ?** Valeurs immuables.

- **Les puces restent-elles sur le thread machine dans le mode retenu ?** RTC sous le parcours machine.

- **Y a-t-il des verrous, opérations atomiques ou attentes inutiles sur des données exclusivement locales ?** Aucun verrou.

- **Des ressources sont-elles acquises et libérées à répétition sans changement de propriétaire ?** Aucune ressource.

- **Les échanges entre threads ont-ils une publication et une consommation clairement définies ?** Pas de publication interthread.

### Bloc 15 — Dépendances et possibilités de traitement groupé

- **Quelles opérations dépendent réellement du résultat précédent ?** Les retenues BCD dépendent des bornes conservées.

- **Quelles opérations indépendantes sont inutilement sérialisées ?** Pas de sérialisation indépendante.

- **Peut-on regrouper ou vectoriser certains calculs sans changer leurs résultats ?** Pas de SIMD applicable aux définitions.

- **Peut-on différer une publication jusqu’à sa consommation effective ?** Pas de publication.

- **Les changements préservent-ils les arrondis, saturations, débordements et effets matériels ?** Déplacement seul des tables ; constantes et octets inchangés.

### Bloc 16 — Contrats des helpers et du dynarec

- **Les lectures, écritures et effets déclarés correspondent-ils au traitement réel ?** Aucun effet de helper.

- **Des effets trop larges détruisent-ils inutilement les valeurs conservées ?** Pas d’état détruit.

- **Les continuations et sorties reprennent-elles au bon endroit, sans refaire un effet déjà appliqué ?** Pas de continuation modifiée.

- **Les changements de contexte provoquent-ils des sorties nécessaires ou artificielles ?** Pas de contexte natif.

- **Des replis interprétés subsistent-ils pour compenser une limite logicielle évitable ?** Pas de dynarec lié à ces valeurs.

### Bloc 17 — Cycle de vie et ressources

- **Initialisation, reset, restauration et arrêt rétablissent-ils des états cohérents ?** Constantes sans cycle de vie ; état RTC possède ses données.

- **Les abonnements, handles, mappings et buffers sont-ils libérés exactement une fois ?** Aucune ressource.

- **Des caches sont-ils vidés alors que leur contenu reste valide ?** Pas de cache vidé.

- **Un reset partiel détruit-il inutilement des ressources coûteuses ?** Aucune allocation.

- **Une ancienne référence peut-elle survivre à une reconfiguration ?** Pas de référence externe.

### Bloc 18 — Erreurs et diagnostics

- **Les exceptions sont-elles utilisées comme contrôle de flux fréquent ?** Pas d’exception.

- **Les erreurs sont-elles avalées, transformées en succès ou masquées par un repli ?** Pas de repli.

- **Les journaux construisent-ils des chaînes ou parcourent-ils des données dans le chemin courant ?** Aucun journal.

- **Les contrôles identiques sont-ils répétés à plusieurs couches sans changement intermédiaire ?** Dimensions vérifiées avec les consommateurs ; algorithme RTC conservé.

- **Les validations nécessaires sont-elles placées au bon niveau ?** Constantes du composant, pas de configuration de machine déplacée ici.

### Bloc 19 — Cohérence après réorganisation

- **Tous les appelants, namespaces, références et projets suivent-ils les déplacements ?** Classe partielle et noms inchangés : les consommateurs résolvent les mêmes propriétés privées.

- **Les anciens chemins et doublons sont-ils effectivement retirés ?** Anciennes propriétés retirées du fichier Constants.

- **Les contrats publics restent-ils cohérents et limités au nécessaire ?** Aucune nouvelle API publique.

- **La documentation décrit-elle le fonctionnement conservé ?** Tables déplacées à l’identique, audit détaillé prévu à leur place alphabétique ; aucun test ou build exécuté.

## Correction de reprise après timeout INTBACK

QueueCommand conserve une commande dans le latch pendant une transaction INTBACK. EndIntback désarme la transaction, mais ne lançait pas ce latch ; le chemin inactif de Execute avançait alors seulement l’horloge et la RTC. Une commande en attente pouvait rester bloquée après timeout ou interruption explicite sans nouvelle écriture de commande.

Execute appelle désormais StartPendingCommand à son entrée et après une annulation temporelle. Chaque intervalle actif INTBACK est borné au temps restant avant son timeout. L’ancienne transaction est terminée avant le réarmement ; son intervalle écoulé n’est jamais soustrait au timing de la nouvelle commande. Le reste du budget est poursuivi dans la boucle. À égalité exacte avec la fin du budget, la commande suivante est armée sans être exécutée prématurément. Les commandes ordinaires, le latch unique et les gardes de génération de reset restent en place.

Vérification statique des chemins attente de continuation, attente VBlank, commande active, expiration au bord du budget et interruption avant Execute. Aucun test, build ou benchmark exécuté ; aucun gain de vitesse annoncé.

## Fichier : Constants/Smpc.Timing.Constants.cs

### Bloc 1 — Responsabilité et emplacement

- **Le fichier représente-t-il une responsabilité clairement définie ?** Oui : durées et bornes du protocole de commande.

- **Appartient-il à la machine, à une puce, à un module intégré ou à un service commun ?** À SMPC.

- **Contient-il des comportements propres à d’autres machines qui devraient être séparés ?** Non.

- **Respecte-t-il les API publiques et le sens des dépendances ?** Valeurs privées de la classe propriétaire.

### Bloc 2 — Utilité réelle

- **Le fichier et ses méthodes sont-ils effectivement utilisés ?** Toutes les constantes ont des usages dans CommandDuration, SetTiming ou AdvanceTime.

- **Existe-t-il une ancienne implémentation, un chemin abandonné ou une fonctionnalité dupliquée ?** Pas de chemin mort identifié.

- **Certains paramètres, champs, résultats ou calculs ne servent-ils plus ?** Chaque valeur règle un délai, une limite ou le bit de désactivation d’anticipation.

- **Les variantes et conditions de compilation ont-elles encore un consommateur ?** Pas de compilation conditionnelle.

### Bloc 3 — Découpage et nommage

- **Le nom décrit-il précisément le contenu ?** Oui.

- **Les méthodes regroupées travaillent-elles sur la même responsabilité ?** Durées de commande et collecte périphérique associée.

- **Certains fichiers fragmentent-ils artificiellement une seule opération ?** Pas de fichier par durée ajouté.

- **Les namespaces, noms de types et visibilité correspondent-ils à leur propriétaire ?** Constantes privées.

- **Les fichiers sont-ils rangés dans les dossiers correspondant à leur responsabilité ?** Constants convient.

- **Les textes et valeurs en brut sont-ils isolés dans des ressources ou des constantes ?** Durées en microsecondes et bit d’option nommés.

- **Les traductions sont-elles existantes pour tous les textes visibles par l’utilisateur ainsi que pour les messages d’erreur et de log ?** Aucun texte.

### Bloc 4 — Parcours complet des appels

- **Qui appelle cette méthode, combien de fois et pour quelle quantité de travail ?** QueueCommand arme le lead ; Execute publie la commande puis sa durée restante ; INTBACK utilise timeout et anticipation.

- **Traverse-t-on des wrappers, interfaces, delegates ou conversions successifs sans nécessité ?** Pas d’appel indirect pour les constantes.

- **Une opération est-elle envoyée au mauvais composant, puis reroutée ?** Machine fournit le temps et VBlank, la puce applique ses durées.

- **Plusieurs chemins réalisent-ils la même opération différemment ?** CommandDuration centralise les variantes.

- **Les callbacks provoquent-ils des retours ou des appels réentrants inattendus ?** Les callbacks de fin sont dans les services et protégés par génération de reset.

### Bloc 5 — Méthodes et traitements

- **Les préconditions et effets sont-ils clairement identifiables ?** Lead de 23 microsecondes puis durée totale selon commande ; limite INTBACK distincte.

- **Plusieurs méthodes ne font-elles que transmettre les mêmes arguments ?** Aucune méthode ici.

- **Peut-on fusionner un enchaînement toujours exécuté ensemble ?** Les durées sont déjà centralisées.

- **À l’inverse, un traitement fréquent embarque-t-il des cas rares qui devraient être isolés ?** Commande système longue distincte des commandes ordinaires.

- **Les valeurs retournées évitent-elles de refaire une recherche ou un calcul ?** CommandDuration retourne la durée nécessaire sans recherche de table externe.

### Bloc 6 — Boucles et progression

- **Chaque boucle produit-elle une progression utile ?** Aucune boucle ici ; Execute avance par échéance.

- **Recommence-t-elle un parcours déjà effectué ?** Pas de parcours ajouté.

- **Contient-elle des recherches imbriquées, scans complets ou recalculs évitables ?** Pas de scan.

- **Les bornes, sorties, reprises et compteurs sont-ils corrects ?** Durées totales toutes supérieures au lead ; délai restant strictement positif.

- **Une liste est-elle reparcourue pour retrouver une information déjà disponible ?** Pas de liste.

### Bloc 7 — Fréquence et regroupement du travail

- **Le traitement est-il exécuté par instruction, accès mémoire, échantillon, ligne ou image ?** Constantes utilisées à l’armement et aux bornes d’événement.

- **Cette granularité est-elle nécessaire ?** Oui.

- **Peut-on préparer une fois puis traiter plusieurs éléments ?** Chaque durée représente un intervalle complet.

- **Les initialisations, acquisitions et validations stables peuvent-elles vivre pendant tout le lot ?** Aucune initialisation par accès.

- **Les frontières de lot préservent-elles les interactions matérielles attendues ?** Timeout indépendant de la continuation et des VBlank.

### Bloc 8 — Calculs et états redondants

- **Recalcule-t-on une valeur dont les entrées n’ont pas changé ?** Pas de recalcul de constante.

- **Relit-on plusieurs fois les mêmes registres, propriétés ou configurations ?** Pas de lecture externe.

- **Maintient-on plusieurs copies d’une information sans nécessité ?** Durée totale et phase de publication ont des rôles différents.

- **Les recalculs et notifications sont-ils déclenchés uniquement par les changements pertinents ?** Notifications par les consommateurs à leur échéance.

- **Les états dérivés sont-ils invalidés précisément ?** Pas d’état dérivé ici.

### Bloc 9 — Accès mémoire et bus

- **La RAM ordinaire emprunte-t-elle un chemin direct approprié ?** Pas d’accès payload.

- **Les accès aux registres matériels conservent-ils leurs effets ?** Publication de la commande et StatusFlag restent des effets du service.

- **Les traductions d’adresse, masques, miroirs, alignements et tailles sont-ils corrects ?** Valeurs int compatibles avec microseconds et décompte INTBACK.

- **Les lectures ou écritures sont-elles répétées, fractionnées ou converties inutilement ?** Pas de copie.

- **Les transferts contigus peuvent-ils utiliser les opérations par blocs existantes ?** Pas de transfert par blocs à ajouter.

### Bloc 10 — Copies, conversions et allocations

- **Existe-t-il des copies de buffers ou d’état évitables ?** Aucune copie.

- **Les conversions de types, formats ou boutismes sont-elles répétées ?** Unités entières, sans flottant.

- **Des tableaux, listes, delegates ou objets sont-ils créés dans les chemins fréquents ?** Aucune allocation par une définition.

- **Les capacités et buffers sont-ils réutilisés correctement ?** États existants réutilisés.

- **Un résultat peut-il être écrit directement dans sa destination finale ?** Décomptes installés directement.

### Bloc 11 — Caches et réutilisation

- **Les clés représentent-elles toutes les conditions nécessaires, sans variations artificielles ?** Pas de cache.

- **Recherche-t-on les données ou traductions existantes avant de les reconstruire ?** Durées communes réutilisées.

- **Des entrées identiques ou des régions recouvrantes dupliquent-elles le stockage ?** Pas de table supplémentaire.

- **Les invalidations sont-elles trop larges ou trop fréquentes ?** Pas d’invalidation.

- **Les évictions provoquent-elles un cycle de reconstruction du travail encore utile ?** Pas d’éviction.

- **Les index correspondent-ils aux éléments réellement disponibles ?** Pas d’index mémoire.

### Bloc 12 — Files, FIFO et saturation

- **Capacités, occupation, producteurs et consommateurs sont-ils cohérents ?** Un latch de commande en attente ; transaction INTBACK peut retenir son lancement.

- **Une saturation entraîne-t-elle une perte silencieuse, un écrasement ou une boucle ?** La dernière commande du latch remplace la précédente selon le mécanisme existant.

- **Les données consommées sont-elles retirées exactement une fois ?** Correction liée : le latch est repris après timeout ou rupture, sans rejouer le budget de l’ancienne commande.

- **Les données en attente conservent-elles leur ordre et leur durée de vie ?** Ordre commande active puis latch conservé.

- **Les traitements reprennent-ils correctement après saturation, annulation ou interruption ?** Execute réarme désormais le latch éligible à l’entrée et après expiration INTBACK.

### Bloc 13 — Temps émulé et ordonnancement

- **Les cycles sont-ils comptés une seule fois, sans oubli ni double débit ?** Une durée est débitée par Execute, pas par les constantes.

- **Les reliquats et dépassements sont-ils conservés correctement ?** Le budget restant passe à la commande suivante après expiration.

- **Recalcule-t-on inutilement les prochaines échéances ?** Échéances calculées aux transitions.

- **Des barrières logicielles imposent-elles des sorties ou attentes évitables ?** Pas d’attente active.

- **Les événements sont-ils délivrés au bon moment et dans le bon ordre ?** Lead avant fin ; timeout borne maintenant chaque intervalle INTBACK.

- **La taille d’un bloc est-elle artificiellement confondue avec un quantum indivisible ?** Durée maximale INTBACK n’est pas un quantum indivisible.

### Bloc 14 — Synchronisation et propriété

- **Chaque état mutable appartient-il à la bonne instance ?** Valeurs immuables.

- **Les puces restent-elles sur le thread machine dans le mode retenu ?** Consommateurs sous le parcours machine.

- **Y a-t-il des verrous, opérations atomiques ou attentes inutiles sur des données exclusivement locales ?** Aucun verrou.

- **Des ressources sont-elles acquises et libérées à répétition sans changement de propriétaire ?** Aucune ressource.

- **Les échanges entre threads ont-ils une publication et une consommation clairement définies ?** Pas de publication interthread.

### Bloc 15 — Dépendances et possibilités de traitement groupé

- **Quelles opérations dépendent réellement du résultat précédent ?** Le solde de commande dépend de la publication du lead.

- **Quelles opérations indépendantes sont inutilement sérialisées ?** Pas d’opération indépendante bloquée par les définitions.

- **Peut-on regrouper ou vectoriser certains calculs sans changer leurs résultats ?** Pas de SIMD applicable.

- **Peut-on différer une publication jusqu’à sa consommation effective ?** Effets de fin à l’échéance.

- **Les changements préservent-ils les arrondis, saturations, débordements et effets matériels ?** Valeurs conservées ; correction uniquement de progression/reprise au timeout.

### Bloc 16 — Contrats des helpers et du dynarec

- **Les lectures, écritures et effets déclarés correspondent-ils au traitement réel ?** Pas d’effet de helper ici.

- **Des effets trop larges détruisent-ils inutilement les valeurs conservées ?** Aucun état détruit par les définitions.

- **Les continuations et sorties reprennent-elles au bon endroit, sans refaire un effet déjà appliqué ?** Correction du consommateur : temps écoulé de l’ancienne transaction non soustrait à la commande réarmée.

- **Les changements de contexte provoquent-ils des sorties nécessaires ou artificielles ?** Pas de contexte natif.

- **Des replis interprétés subsistent-ils pour compenser une limite logicielle évitable ?** Pas de dynarec lié à ces valeurs.

### Bloc 17 — Cycle de vie et ressources

- **Initialisation, reset, restauration et arrêt rétablissent-ils des états cohérents ?** Constantes sans cycle de vie ; reset annule commande et latch.

- **Les abonnements, handles, mappings et buffers sont-ils libérés exactement une fois ?** Aucune ressource.

- **Des caches sont-ils vidés alors que leur contenu reste valide ?** Pas de cache vidé.

- **Un reset partiel détruit-il inutilement des ressources coûteuses ?** Aucune allocation.

- **Une ancienne référence peut-elle survivre à une reconfiguration ?** Pas de référence externe.

### Bloc 18 — Erreurs et diagnostics

- **Les exceptions sont-elles utilisées comme contrôle de flux fréquent ?** Pas d’exception.

- **Les erreurs sont-elles avalées, transformées en succès ou masquées par un repli ?** Timeout n’abandonne plus silencieusement le latch dans le chemin inactif.

- **Les journaux construisent-ils des chaînes ou parcourent-ils des données dans le chemin courant ?** Aucun journal.

- **Les contrôles identiques sont-ils répétés à plusieurs couches sans changement intermédiaire ?** Bornes vérifiées dans Execute et restauration ; valeurs historiques conservées, pas présentées comme remesurées matériellement.

- **Les validations nécessaires sont-elles placées au bon niveau ?** Temps fourni par machine, protocole de commande dans la puce.

### Bloc 19 — Cohérence après réorganisation

- **Tous les appelants, namespaces, références et projets suivent-ils les déplacements ?** Execute adapté, mêmes constantes et signatures.

- **Les anciens chemins et doublons sont-ils effectivement retirés ?** Pas de deuxième scheduler ajouté.

- **Les contrats publics restent-ils cohérents et limités au nécessaire ?** Constantes privées.

- **La documentation décrit-elle le fonctionnement conservé ?** Correction de reprise consignée ; aucun test, build ou gain mesuré.

## Fichier : Contracts/Smpc.Port.Data.cs

### Bloc 1 — Responsabilité et emplacement

- **Le fichier représente-t-il une responsabilité clairement définie ?** Oui : données échangées pour un port périphérique.

- **Appartient-il à la machine, à une puce, à un module intégré ou à un service commun ?** Contrat du SMPC utilisé par son bus matériel.

- **Contient-il des comportements propres à d’autres machines qui devraient être séparés ?** La construction des périphériques reste dans SaturnPeripheral.

- **Respecte-t-il les API publiques et le sens des dépendances ?** Data et Size sont des données de raccordement ; curseur interne désormais non public.

### Bloc 2 — Utilité réelle

- **Le fichier et ses méthodes sont-ils effectivement utilisés ?** SaturnPeripheral, SaturnSmpcBus, état SMPC et tests utilisent ce type.

- **Existe-t-il une ancienne implémentation, un chemin abandonné ou une fonctionnalité dupliquée ?** Pas de contrat concurrent pour ce port.

- **Certains paramètres, champs, résultats ou calculs ne servent-ils plus ?** Offset ne sert qu’à la collecte et au contexte internes ; visibilité corrigée.

- **Les variantes et conditions de compilation ont-elles encore un consommateur ?** Pas de condition de compilation.

### Bloc 3 — Découpage et nommage

- **Le nom décrit-il précisément le contenu ?** Oui.

- **Les méthodes regroupées travaillent-elles sur la même responsabilité ?** Contenu, taille et progression du port.

- **Certains fichiers fragmentent-ils artificiellement une seule opération ?** Pas de séparation en plusieurs petits types ajoutée.

- **Les namespaces, noms de types et visibilité correspondent-ils à leur propriétaire ?** Type public pour le raccordement ; Offset internal pour ne pas exposer le curseur de la puce.

- **Les fichiers sont-ils rangés dans les dossiers correspondant à leur responsabilité ?** Contracts convient au port externe ; copies capturées possédées par l’état de la puce.

- **Les textes et valeurs en brut sont-ils isolés dans des ressources ou des constantes ?** Capacité nommée dans les constantes.

- **Les traductions sont-elles existantes pour tous les textes visibles par l’utilisateur ainsi que pour les messages d’erreur et de log ?** Aucun texte.

### Bloc 4 — Parcours complet des appels

- **Qui appelle cette méthode, combien de fois et pour quelle quantité de travail ?** Machine remplit Data/Size ; bus copie vers les ports capturés ; INTBACK avance Offset.

- **Traverse-t-on des wrappers, interfaces, delegates ou conversions successifs sans nécessité ?** Un buffer source et une capture de transaction, pas une chaîne de wrappers.

- **Une opération est-elle envoyée au mauvais composant, puis reroutée ?** Non : construction du périphérique dans la machine, transfert dans la puce.

- **Plusieurs chemins réalisent-ils la même opération différemment ?** Accès direct utilise le port fourni ; INTBACK utilise sa capture stable.

- **Les callbacks provoquent-ils des retours ou des appels réentrants inattendus ?** Le contrat n’appelle aucun callback.

### Bloc 5 — Méthodes et traitements

- **Les préconditions et effets sont-ils clairement identifiables ?** Data fixe de 256 octets ; Size décrit le contenu ; Offset décrit la consommation interne.

- **Plusieurs méthodes ne font-elles que transmettre les mêmes arguments ?** Aucune méthode.

- **Peut-on fusionner un enchaînement toujours exécuté ensemble ?** Pas de traitement à fusionner.

- **À l’inverse, un traitement fréquent embarque-t-il des cas rares qui devraient être isolés ?** Pas de cas rare.

- **Les valeurs retournées évitent-elles de refaire une recherche ou un calcul ?** Offset évite de rescanner ce qui a déjà été copié.

### Bloc 6 — Boucles et progression

- **Chaque boucle produit-elle une progression utile ?** Aucune boucle ici.

- **Recommence-t-elle un parcours déjà effectué ?** Pas de parcours ajouté.

- **Contient-elle des recherches imbriquées, scans complets ou recalculs évitables ?** Pas de scan.

- **Les bornes, sorties, reprises et compteurs sont-ils corrects ?** LatchPeripheral borne Size à 15/255 ; contexte valide 0 <= Offset <= Size <= 256.

- **Une liste est-elle reparcourue pour retrouver une information déjà disponible ?** Pas de liste.

### Bloc 7 — Fréquence et regroupement du travail

- **Le traitement est-il exécuté par instruction, accès mémoire, échantillon, ligne ou image ?** Allocation à création du port ; réutilisation aux collectes et continuations.

- **Cette granularité est-elle nécessaire ?** Oui.

- **Peut-on préparer une fois puis traiter plusieurs éléments ?** Données copiées par blocs vers les sorties.

- **Les initialisations, acquisitions et validations stables peuvent-elles vivre pendant tout le lot ?** Le buffer est conservé pendant la vie du port.

- **Les frontières de lot préservent-elles les interactions matérielles attendues ?** Capture stable entre continuations INTBACK.

### Bloc 8 — Calculs et états redondants

- **Recalcule-t-on une valeur dont les entrées n’ont pas changé ?** Offset conserve la progression utile.

- **Relit-on plusieurs fois les mêmes registres, propriétés ou configurations ?** Size lu par les consommateurs sans calcul de longueur de paquet à chaque octet.

- **Maintient-on plusieurs copies d’une information sans nécessité ?** Source externe et capture interne ont des durées différentes.

- **Les recalculs et notifications sont-ils déclenchés uniquement par les changements pertinents ?** Pas de notification par ce type.

- **Les états dérivés sont-ils invalidés précisément ?** Offset réinitialisé à chaque nouvelle capture.

### Bloc 9 — Accès mémoire et bus

- **La RAM ordinaire emprunte-t-elle un chemin direct approprié ?** Tableau direct de données.

- **Les accès aux registres matériels conservent-ils leurs effets ?** Le service direct interprète les pins ; le contrat ne simule pas les registres.

- **Les traductions d’adresse, masques, miroirs, alignements et tailles sont-ils corrects ?** Capacité fixe 256 ; copie limitée au span de destination.

- **Les lectures ou écritures sont-elles répétées, fractionnées ou converties inutilement ?** Capture nécessaire pour stabilité de transaction ; pas de copie supplémentaire ajoutée.

- **Les transferts contigus peuvent-ils utiliser les opérations par blocs existantes ?** CopyTo utilisé par les consommateurs.

### Bloc 10 — Copies, conversions et allocations

- **Existe-t-il des copies de buffers ou d’état évitables ?** Un tableau par port, pas par paquet.

- **Les conversions de types, formats ou boutismes sont-elles répétées ?** Pas de conversion du payload.

- **Des tableaux, listes, delegates ou objets sont-ils créés dans les chemins fréquents ?** Allocation uniquement à création.

- **Les capacités et buffers sont-ils réutilisés correctement ?** Data readonly conserve la référence du tableau, pas une réallocation par collecte.

- **Un résultat peut-il être écrit directement dans sa destination finale ?** Le bus écrit dans la capture finale.

### Bloc 11 — Caches et réutilisation

- **Les clés représentent-elles toutes les conditions nécessaires, sans variations artificielles ?** Pas de cache.

- **Recherche-t-on les données ou traductions existantes avant de les reconstruire ?** Capture réutilisée par les continuations.

- **Des entrées identiques ou des régions recouvrantes dupliquent-elles le stockage ?** Pas de duplication inutile : source modifiable et capture figée distinctes.

- **Les invalidations sont-elles trop larges ou trop fréquentes ?** Nouvelle collecte remplace la capture et remet Offset à zéro.

- **Les évictions provoquent-elles un cycle de reconstruction du travail encore utile ?** Pas d’éviction.

- **Les index correspondent-ils aux éléments réellement disponibles ?** Offset borne le prochain segment à copier.

### Bloc 12 — Files, FIFO et saturation

- **Capacités, occupation, producteurs et consommateurs sont-ils cohérents ?** 256 octets ; modes limités à 15/255 ; sortie de 32 octets par paquet.

- **Une saturation entraîne-t-elle une perte silencieuse, un écrasement ou une boucle ?** Copies bornées ; pas d’écrasement de la sortie.

- **Les données consommées sont-elles retirées exactement une fois ?** Offset avance du nombre copié une fois.

- **Les données en attente conservent-elles leur ordre et leur durée de vie ?** Ordre des octets conservé.

- **Les traitements reprennent-ils correctement après saturation, annulation ou interruption ?** Rupture/reset quittent INTBACK ; nouvelle collecte réinitialise la progression.

### Bloc 13 — Temps émulé et ordonnancement

- **Les cycles sont-ils comptés une seule fois, sans oubli ni double débit ?** Pas de débit de temps ici.

- **Les reliquats et dépassements sont-ils conservés correctement ?** Pas de reliquat local.

- **Recalcule-t-on inutilement les prochaines échéances ?** Aucune échéance.

- **Des barrières logicielles imposent-elles des sorties ou attentes évitables ?** Pas d’attente.

- **Les événements sont-ils délivrés au bon moment et dans le bon ordre ?** Collecte et continuations ordonnancées par le service.

- **La taille d’un bloc est-elle artificiellement confondue avec un quantum indivisible ?** Pas de quantum imposé.

### Bloc 14 — Synchronisation et propriété

- **Chaque état mutable appartient-il à la bonne instance ?** Chaque instance possède son tableau ; machine et capture interne ont des instances distinctes.

- **Les puces restent-elles sur le thread machine dans le mode retenu ?** Parcours machine ; aucun thread créé.

- **Y a-t-il des verrous, opérations atomiques ou attentes inutiles sur des données exclusivement locales ?** Aucun verrou ajouté.

- **Des ressources sont-elles acquises et libérées à répétition sans changement de propriétaire ?** Tableau géré appartenant au port.

- **Les échanges entre threads ont-ils une publication et une consommation clairement définies ?** Pas de publication interthread implicite.

### Bloc 15 — Dépendances et possibilités de traitement groupé

- **Quelles opérations dépendent réellement du résultat précédent ?** Copie dépend de Size/Offset et de la place restante.

- **Quelles opérations indépendantes sont inutilement sérialisées ?** Pas de travail indépendant bloqué.

- **Peut-on regrouper ou vectoriser certains calculs sans changer leurs résultats ?** Opérations de bloc existantes.

- **Peut-on différer une publication jusqu’à sa consommation effective ?** Pas de publication directe.

- **Les changements préservent-ils les arrondis, saturations, débordements et effets matériels ?** Changer la visibilité du curseur ne change ni contenu ni progression.

### Bloc 16 — Contrats des helpers et du dynarec

- **Les lectures, écritures et effets déclarés correspondent-ils au traitement réel ?** Contrat de données sans effet de helper.

- **Des effets trop larges détruisent-ils inutilement les valeurs conservées ?** Offset n’est plus une modification autorisée depuis la machine.

- **Les continuations et sorties reprennent-elles au bon endroit, sans refaire un effet déjà appliqué ?** Continuation suit son curseur sans rejouer les octets.

- **Les changements de contexte provoquent-ils des sorties nécessaires ou artificielles ?** Pas de contexte natif.

- **Des replis interprétés subsistent-ils pour compenser une limite logicielle évitable ?** Pas de dynarec lié au contrat.

### Bloc 17 — Cycle de vie et ressources

- **Initialisation, reset, restauration et arrêt rétablissent-ils des états cohérents ?** Création initialise les champs ; collecte réinitialise Offset ; contexte restaure la capture.

- **Les abonnements, handles, mappings et buffers sont-ils libérés exactement une fois ?** Aucun handle.

- **Des caches sont-ils vidés alors que leur contenu reste valide ?** Pas de cache vidé.

- **Un reset partiel détruit-il inutilement des ressources coûteuses ?** Tableau conservé.

- **Une ancienne référence peut-elle survivre à une reconfiguration ?** Pas de référence vers une autre puce.

### Bloc 18 — Erreurs et diagnostics

- **Les exceptions sont-elles utilisées comme contrôle de flux fréquent ?** Pas d’exception dans le type.

- **Les erreurs sont-elles avalées, transformées en succès ou masquées par un repli ?** Contexte invalide rejeté avant publication de l’état ; collecte borne la longueur du bus.

- **Les journaux construisent-ils des chaînes ou parcourent-ils des données dans le chemin courant ?** Aucun journal.

- **Les contrôles identiques sont-ils répétés à plusieurs couches sans changement intermédiaire ?** Size source est borné par SaturnSmpcBus ; capture validée dans la puce.

- **Les validations nécessaires sont-elles placées au bon niveau ?** Données externes dans le contrat, progression réservée au propriétaire.

### Bloc 19 — Cohérence après réorganisation

- **Tous les appelants, namespaces, références et projets suivent-ils les déplacements ?** Aucun appelant externe d’Offset trouvé ; Data et Size conservés.

- **Les anciens chemins et doublons sont-ils effectivement retirés ?** Ancienne exposition publique du curseur retirée.

- **Les contrats publics restent-ils cohérents et limités au nécessaire ?** API limitée aux données utiles au raccordement.

- **La documentation décrit-elle le fonctionnement conservé ?** Encapsulation et durées des deux ports décrites ; aucun test ou build exécuté.

## Retrait des états non consommés

Rtc.Valid, Intback et IntbackInput0 n’avaient aucune lecture fonctionnelle : seules leur capture/restauration et leurs affectations les maintenaient. L’indication d’initialisation RTC reste Ste, publiée par INTBACK ; la progression de transaction reste IntbackPhase. Les trois champs et leurs affectations sont retirés. L’état RTC est rangé dans State, avec ses données et son reliquat temporel internes.

Le flux de contexte retire aussi ces trois champs et porte désormais la version 2. Capture et restauration gardent le même ordre pour tous les champs conservés. Le contrôle de version existant refuse les anciens contextes version 1 avant modification de l’état courant ; aucune migration ni compatibilité historique ajoutée. Aucun test ou build exécuté ; aucun gain mesuré annoncé.

## Fichier : Contracts/Smpc.Rtc.State.cs → State/Smpc.Rtc.State.cs

### Bloc 1 — Responsabilité et emplacement

- **Le fichier représente-t-il une responsabilité clairement définie ?** Oui : état RTC, octets de calendrier et reliquat de microsecondes.

- **Appartient-il à la machine, à une puce, à un module intégré ou à un service commun ?** À SMPC, pas un contrat externe.

- **Contient-il des comportements propres à d’autres machines qui devraient être séparés ?** Non.

- **Respecte-t-il les API publiques et le sens des dépendances ?** Type interne, aucune dépendance vers la machine.

### Bloc 2 — Utilité réelle

- **Le fichier et ses méthodes sont-ils effectivement utilisés ?** Construction, SetTime, progression et contexte utilisent Data/Microseconds.

- **Existe-t-il une ancienne implémentation, un chemin abandonné ou une fonctionnalité dupliquée ?** Valid sans lecture fonctionnelle supprimé ; Ste reste l’indication publiée d’initialisation.

- **Certains paramètres, champs, résultats ou calculs ne servent-ils plus ?** Seuls données et reliquat nécessaires restent.

- **Les variantes et conditions de compilation ont-elles encore un consommateur ?** Pas de condition de compilation.

### Bloc 3 — Découpage et nommage

- **Le nom décrit-il précisément le contenu ?** Oui.

- **Les méthodes regroupées travaillent-elles sur la même responsabilité ?** Deux éléments d’un même état RTC.

- **Certains fichiers fragmentent-ils artificiellement une seule opération ?** Pas de fragmentation supplémentaire.

- **Les namespaces, noms de types et visibilité correspondent-ils à leur propriétaire ?** Type et champs internes, namespace propriétaire conservé.

- **Les fichiers sont-ils rangés dans les dossiers correspondant à leur responsabilité ?** Déplacé de Contracts vers State/Smpc.Rtc.State.cs.

- **Les textes et valeurs en brut sont-ils isolés dans des ressources ou des constantes ?** Longueur nommée ; octets de tables dans Tables.

- **Les traductions sont-elles existantes pour tous les textes visibles par l’utilisateur ainsi que pour les messages d’erreur et de log ?** Aucun texte.

### Bloc 4 — Parcours complet des appels

- **Qui appelle cette méthode, combien de fois et pour quelle quantité de travail ?** SmpcState possède l’instance ; timing fait avancer ; INTBACK copie ; contexte sauvegarde/restaure.

- **Traverse-t-on des wrappers, interfaces, delegates ou conversions successifs sans nécessité ?** Accès direct, aucun wrapper.

- **Une opération est-elle envoyée au mauvais composant, puis reroutée ?** Non.

- **Plusieurs chemins réalisent-ils la même opération différemment ?** Une seule RTC par instance de puce.

- **Les callbacks provoquent-ils des retours ou des appels réentrants inattendus ?** Aucun callback dans l’état.

### Bloc 5 — Méthodes et traitements

- **Les préconditions et effets sont-ils clairement identifiables ?** Data contient sept octets ; Microseconds le reste inférieur à une seconde.

- **Plusieurs méthodes ne font-elles que transmettre les mêmes arguments ?** Aucune méthode.

- **Peut-on fusionner un enchaînement toujours exécuté ensemble ?** Pas de traitement à fusionner.

- **À l’inverse, un traitement fréquent embarque-t-il des cas rares qui devraient être isolés ?** Pas de cas rare.

- **Les valeurs retournées évitent-elles de refaire une recherche ou un calcul ?** Le reliquat évite de perdre les fractions entre appels.

### Bloc 6 — Boucles et progression

- **Chaque boucle produit-elle une progression utile ?** Aucune boucle ici.

- **Recommence-t-elle un parcours déjà effectué ?** Pas de parcours ajouté.

- **Contient-elle des recherches imbriquées, scans complets ou recalculs évitables ?** Pas de scan.

- **Les bornes, sorties, reprises et compteurs sont-ils corrects ?** Taille sept, restauration du reliquat bornée avant publication.

- **Une liste est-elle reparcourue pour retrouver une information déjà disponible ?** Pas de liste.

### Bloc 7 — Fréquence et regroupement du travail

- **Le traitement est-il exécuté par instruction, accès mémoire, échantillon, ligne ou image ?** Allocation à création du SMPC ou restauration d’un nouvel état.

- **Cette granularité est-elle nécessaire ?** Oui.

- **Peut-on préparer une fois puis traiter plusieurs éléments ?** Données copiées par bloc pour SetTime/INTBACK.

- **Les initialisations, acquisitions et validations stables peuvent-elles vivre pendant tout le lot ?** Tableau réutilisé pendant l’exécution.

- **Les frontières de lot préservent-elles les interactions matérielles attendues ?** SetTime réinitialise le reliquat.

### Bloc 8 — Calculs et états redondants

- **Recalcule-t-on une valeur dont les entrées n’ont pas changé ?** Pas de recalcul du calendrier à partir du temps hôte.

- **Relit-on plusieurs fois les mêmes registres, propriétés ou configurations ?** Reliquat conservé.

- **Maintient-on plusieurs copies d’une information sans nécessité ?** Valid supprimé ; Ste seul porte l’indication d’initialisation réellement consommée.

- **Les recalculs et notifications sont-ils déclenchés uniquement par les changements pertinents ?** Pas de notification par ce type.

- **Les états dérivés sont-ils invalidés précisément ?** ColdReset/SetTime mettent les états sources à jour.

### Bloc 9 — Accès mémoire et bus

- **La RAM ordinaire emprunte-t-elle un chemin direct approprié ?** Tableau direct.

- **Les accès aux registres matériels conservent-ils leurs effets ?** Les effets SetTime/INTBACK restent dans les services.

- **Les traductions d’adresse, masques, miroirs, alignements et tailles sont-ils corrects ?** Sept champs BCD conservés.

- **Les lectures ou écritures sont-elles répétées, fractionnées ou converties inutilement ?** Pas de copie ajoutée par le déplacement.

- **Les transferts contigus peuvent-ils utiliser les opérations par blocs existantes ?** Copies de bloc existantes.

### Bloc 10 — Copies, conversions et allocations

- **Existe-t-il des copies de buffers ou d’état évitables ?** Aucune copie supplémentaire.

- **Les conversions de types, formats ou boutismes sont-elles répétées ?** Format BCD inchangé.

- **Des tableaux, listes, delegates ou objets sont-ils créés dans les chemins fréquents ?** Un tableau de sept octets par état.

- **Les capacités et buffers sont-ils réutilisés correctement ?** Data readonly conserve sa référence.

- **Un résultat peut-il être écrit directement dans sa destination finale ?** Les services écrivent dans le tableau final.

### Bloc 11 — Caches et réutilisation

- **Les clés représentent-elles toutes les conditions nécessaires, sans variations artificielles ?** Pas de cache.

- **Recherche-t-on les données ou traductions existantes avant de les reconstruire ?** Calendrier courant conservé.

- **Des entrées identiques ou des régions recouvrantes dupliquent-elles le stockage ?** Indicateur redondant sans lecteur retiré.

- **Les invalidations sont-elles trop larges ou trop fréquentes ?** Pas d’invalidation.

- **Les évictions provoquent-elles un cycle de reconstruction du travail encore utile ?** Pas d’éviction.

- **Les index correspondent-ils aux éléments réellement disponibles ?** Indices 0..6.

### Bloc 12 — Files, FIFO et saturation

- **Capacités, occupation, producteurs et consommateurs sont-ils cohérents ?** Pas de FIFO.

- **Une saturation entraîne-t-elle une perte silencieuse, un écrasement ou une boucle ?** Pas de saturation.

- **Les données consommées sont-elles retirées exactement une fois ?** Pas de consommation de file.

- **Les données en attente conservent-elles leur ordre et leur durée de vie ?** Reliquat temporel conservé.

- **Les traitements reprennent-ils correctement après saturation, annulation ou interruption ?** SetTime et ColdReset remettent le reliquat à zéro.

### Bloc 13 — Temps émulé et ordonnancement

- **Les cycles sont-ils comptés une seule fois, sans oubli ni double débit ?** Microseconds représente le reliquat, pas un second débit de cycles.

- **Les reliquats et dépassements sont-ils conservés correctement ?** AdvanceRtc retranche les secondes entières.

- **Recalcule-t-on inutilement les prochaines échéances ?** Aucune échéance calculée ici.

- **Des barrières logicielles imposent-elles des sorties ou attentes évitables ?** Pas d’attente.

- **Les événements sont-ils délivrés au bon moment et dans le bon ordre ?** Progression dictée par Execute, pas par l’horloge murale après initialisation.

- **La taille d’un bloc est-elle artificiellement confondue avec un quantum indivisible ?** Pas de quantum imposé.

### Bloc 14 — Synchronisation et propriété

- **Chaque état mutable appartient-il à la bonne instance ?** État possédé par l’instance SMPC.

- **Les puces restent-elles sur le thread machine dans le mode retenu ?** Parcours machine.

- **Y a-t-il des verrous, opérations atomiques ou attentes inutiles sur des données exclusivement locales ?** Aucun verrou.

- **Des ressources sont-elles acquises et libérées à répétition sans changement de propriétaire ?** Tableau géré appartenant à la puce.

- **Les échanges entre threads ont-ils une publication et une consommation clairement définies ?** Pas de publication interthread.

### Bloc 15 — Dépendances et possibilités de traitement groupé

- **Quelles opérations dépendent réellement du résultat précédent ?** Retenues de calendrier dans le service RTC.

- **Quelles opérations indépendantes sont inutilement sérialisées ?** Pas de travail indépendant bloqué.

- **Peut-on regrouper ou vectoriser certains calculs sans changer leurs résultats ?** Copie groupée des sept octets.

- **Peut-on différer une publication jusqu’à sa consommation effective ?** Pas de publication directe.

- **Les changements préservent-ils les arrondis, saturations, débordements et effets matériels ?** Retrait de Valid n’affecte aucune décision ni sortie.

### Bloc 16 — Contrats des helpers et du dynarec

- **Les lectures, écritures et effets déclarés correspondent-ils au traitement réel ?** État passif.

- **Des effets trop larges détruisent-ils inutilement les valeurs conservées ?** Aucun champ fonctionnel retiré.

- **Les continuations et sorties reprennent-elles au bon endroit, sans refaire un effet déjà appliqué ?** Restauration remplace l’état seulement après lecture/validation.

- **Les changements de contexte provoquent-ils des sorties nécessaires ou artificielles ?** Pas de contexte natif.

- **Des replis interprétés subsistent-ils pour compenser une limite logicielle évitable ?** Pas de dynarec lié à cet état.

### Bloc 17 — Cycle de vie et ressources

- **Initialisation, reset, restauration et arrêt rétablissent-ils des états cohérents ?** Construction, SetTime et ColdReset initialisent les données selon leurs rôles.

- **Les abonnements, handles, mappings et buffers sont-ils libérés exactement une fois ?** Aucun handle.

- **Des caches sont-ils vidés alors que leur contenu reste valide ?** Pas de cache vidé.

- **Un reset partiel détruit-il inutilement des ressources coûteuses ?** Tableau conservé lors des resets.

- **Une ancienne référence peut-elle survivre à une reconfiguration ?** Pas de référence externe.

### Bloc 18 — Erreurs et diagnostics

- **Les exceptions sont-elles utilisées comme contrôle de flux fréquent ?** Pas d’exception dans le type.

- **Les erreurs sont-elles avalées, transformées en succès ou masquées par un repli ?** Contexte version 1 désormais refusé explicitement ; version 2 contrôle le reliquat avant publication.

- **Les journaux construisent-ils des chaînes ou parcourent-ils des données dans le chemin courant ?** Aucun journal.

- **Les contrôles identiques sont-ils répétés à plusieurs couches sans changement intermédiaire ?** Validation de flux dans RestoreContext ; logique du calendrier dans son service.

- **Les validations nécessaires sont-elles placées au bon niveau ?** État privé au composant, pas exposé à la machine.

### Bloc 19 — Cohérence après réorganisation

- **Tous les appelants, namespaces, références et projets suivent-ils les déplacements ?** Namespace identique, références de type conservées ; usages de Valid retirés.

- **Les anciens chemins et doublons sont-ils effectivement retirés ?** Ancien fichier Contracts supprimé après déplacement.

- **Les contrats publics restent-ils cohérents et limités au nécessaire ?** Type interne.

- **La documentation décrit-elle le fonctionnement conservé ?** Déplacement et contexte version 2 décrits ; aucun test ou build exécuté.

## Fichier : Contracts/Smpc.State.cs → State/Smpc.State.cs

### Bloc 1 — Responsabilité et emplacement

- **Le fichier représente-t-il une responsabilité clairement définie ?** Oui : état fonctionnel privé du SMPC.

- **Appartient-il à la machine, à une puce, à un module intégré ou à un service commun ?** À la puce, pas un contrat externe.

- **Contient-il des comportements propres à d’autres machines qui devraient être séparés ?** Non.

- **Respecte-t-il les API publiques et le sens des dépendances ?** Type rendu internal ; seul le propriétaire et ses services l’utilisent.

### Bloc 2 — Utilité réelle

- **Le fichier et ses méthodes sont-ils effectivement utilisés ?** Smpc possède l’état ; services lisent ses champs ; restauration construit une nouvelle instance.

- **Existe-t-il une ancienne implémentation, un chemin abandonné ou une fonctionnalité dupliquée ?** Intback et IntbackInput0 sans lecture fonctionnelle supprimés avec leurs écritures de contexte.

- **Certains paramètres, champs, résultats ou calculs ne servent-ils plus ?** Tous les champs conservés ont un usage hors état/contexte dans les services.

- **Les variantes et conditions de compilation ont-elles encore un consommateur ?** Pas de condition de compilation.

### Bloc 3 — Découpage et nommage

- **Le nom décrit-il précisément le contenu ?** Oui.

- **Les méthodes regroupées travaillent-elles sur la même responsabilité ?** Registres, commandes, capture des ports et RTC appartiennent au même propriétaire.

- **Certains fichiers fragmentent-ils artificiellement une seule opération ?** Sous-état RTC déjà séparé ; pas de fragmentation artificielle supplémentaire.

- **Les namespaces, noms de types et visibilité correspondent-ils à leur propriétaire ?** SmpcState devient internal ; champs restent internes, instance conservée dans un champ privé de Smpc.

- **Les fichiers sont-ils rangés dans les dossiers correspondant à leur responsabilité ?** Déplacé de Contracts vers State/Smpc.State.cs.

- **Les textes et valeurs en brut sont-ils isolés dans des ressources ou des constantes ?** Dimensions et index nommés ; sentinelles temporelles -1 conservées.

- **Les traductions sont-elles existantes pour tous les textes visibles par l’utilisateur ainsi que pour les messages d’erreur et de log ?** Aucun texte.

### Bloc 4 — Parcours complet des appels

- **Qui appelle cette méthode, combien de fois et pour quelle quantité de travail ?** Smpc crée l’état ; services le modifient ; contexte capture/restaure.

- **Traverse-t-on des wrappers, interfaces, delegates ou conversions successifs sans nécessité ?** Accesseurs indexent les mêmes registres, sans banque globale ni copie.

- **Une opération est-elle envoyée au mauvais composant, puis reroutée ?** Non.

- **Plusieurs chemins réalisent-ils la même opération différemment ?** Registres exposés par spans/accès scalaires dans le même tableau.

- **Les callbacks provoquent-ils des retours ou des appels réentrants inattendus ?** Le type ne déclenche aucun callback ; publication via les services.

### Bloc 5 — Méthodes et traitements

- **Les préconditions et effets sont-ils clairement identifiables ?** Tableaux de dimensions fixes, phases et curseurs explicites.

- **Plusieurs méthodes ne font-elles que transmettre les mêmes arguments ?** Accesseurs de registre expriment des vues, pas des reroutages.

- **Peut-on fusionner un enchaînement toujours exécuté ensemble ?** Accesseurs partagés évitent les index dispersés.

- **À l’inverse, un traitement fréquent embarque-t-il des cas rares qui devraient être isolés ?** Pas de traitement rare dans ce type.

- **Les valeurs retournées évitent-elles de refaire une recherche ou un calcul ?** Spans évitent de recopier la zone de sortie ou les directions.

### Bloc 6 — Boucles et progression

- **Chaque boucle produit-elle une progression utile ?** Aucune boucle.

- **Recommence-t-elle un parcours déjà effectué ?** Pas de parcours ajouté.

- **Contient-elle des recherches imbriquées, scans complets ou recalculs évitables ?** Pas de scan.

- **Les bornes, sorties, reprises et compteurs sont-ils corrects ?** RegisterCount couvre les plages d’accesseurs ; deux ports et sept entrées de commande.

- **Une liste est-elle reparcourue pour retrouver une information déjà disponible ?** Pas de liste.

### Bloc 7 — Fréquence et regroupement du travail

- **Le traitement est-il exécuté par instruction, accès mémoire, échantillon, ligne ou image ?** Création à construction/restauration ; réutilisation pendant l’exécution.

- **Cette granularité est-elle nécessaire ?** Oui.

- **Peut-on préparer une fois puis traiter plusieurs éléments ?** Les zones de registres sont des vues contiguës.

- **Les initialisations, acquisitions et validations stables peuvent-elles vivre pendant tout le lot ?** Tableaux gardés pendant la vie de l’état.

- **Les frontières de lot préservent-elles les interactions matérielles attendues ?** CommandInputs capture les entrées pour la commande, distinctes des registres ensuite modifiables.

### Bloc 8 — Calculs et états redondants

- **Recalcule-t-on une valeur dont les entrées n’ont pas changé ?** Les positions de collecte et la cadence vidéo sont conservées pour anticipation utile.

- **Relit-on plusieurs fois les mêmes registres, propriétés ou configurations ?** Pas de lecture externe.

- **Maintient-on plusieurs copies d’une information sans nécessité ?** États Intback/IntbackInput0 retirés ; phase active reste IntbackPhase.

- **Les recalculs et notifications sont-ils déclenchés uniquement par les changements pertinents ?** Pas de notification dans ce type.

- **Les états dérivés sont-ils invalidés précisément ?** Reset et collecte réinitialisent leurs champs dérivés.

### Bloc 9 — Accès mémoire et bus

- **La RAM ordinaire emprunte-t-elle un chemin direct approprié ?** Tableaux directs.

- **Les accès aux registres matériels conservent-ils leurs effets ?** Accesseurs Command/Status/StatusFlag partagent le tableau des registres.

- **Les traductions d’adresse, masques, miroirs, alignements et tailles sont-ils corrects ?** Index constants bornés ; spans sur régions contiguës.

- **Les lectures ou écritures sont-elles répétées, fractionnées ou converties inutilement ?** Pas de duplication du bloc de registres.

- **Les transferts contigus peuvent-ils utiliser les opérations par blocs existantes ?** Services utilisent déjà CopyTo pour captures et sorties.

### Bloc 10 — Copies, conversions et allocations

- **Existe-t-il des copies de buffers ou d’état évitables ?** Spans sans copie.

- **Les conversions de types, formats ou boutismes sont-elles répétées ?** Pas de conversion du payload.

- **Des tableaux, listes, delegates ou objets sont-ils créés dans les chemins fréquents ?** Allocations seulement à construction/restauration de l’état.

- **Les capacités et buffers sont-ils réutilisés correctement ?** Tableaux réutilisés.

- **Un résultat peut-il être écrit directement dans sa destination finale ?** Registres et sorties écrits dans leurs zones finales.

### Bloc 11 — Caches et réutilisation

- **Les clés représentent-elles toutes les conditions nécessaires, sans variations artificielles ?** Pas de cache média.

- **Recherche-t-on les données ou traductions existantes avant de les reconstruire ?** Capture des entrées/ports réutilisée par les continuations.

- **Des entrées identiques ou des régions recouvrantes dupliquent-elles le stockage ?** Source externe et capture interne ont des durées différentes.

- **Les invalidations sont-elles trop larges ou trop fréquentes ?** Reset retire les captures et connaissances de collecte concernées.

- **Les évictions provoquent-elles un cycle de reconstruction du travail encore utile ?** Pas d’éviction.

- **Les index correspondent-ils aux éléments réellement disponibles ?** Offsets des ports validés en restauration et initialisés à la collecte.

### Bloc 12 — Files, FIFO et saturation

- **Capacités, occupation, producteurs et consommateurs sont-ils cohérents ?** Un latch pending ; deux captures de ports ; phases INTBACK explicites.

- **Une saturation entraîne-t-elle une perte silencieuse, un écrasement ou une boucle ?** Latch unique conserve son remplacement selon le protocole existant.

- **Les données consommées sont-elles retirées exactement une fois ?** Données copiées une fois par segment puis offset avancé.

- **Les données en attente conservent-elles leur ordre et leur durée de vie ?** Capture stable entre continuations.

- **Les traitements reprennent-ils correctement après saturation, annulation ou interruption ?** Correction temporelle précédente réarme le latch après timeout ; reset efface le latch.

### Bloc 13 — Temps émulé et ordonnancement

- **Les cycles sont-ils comptés une seule fois, sans oubli ni double débit ?** Décompte de commande et temps RTC ont des unités et rôles distincts.

- **Les reliquats et dépassements sont-ils conservés correctement ?** RTC conserve son reliquat ; elapsed sert aux échéances vidéo.

- **Recalcule-t-on inutilement les prochaines échéances ?** Les informations de collecte sont recalculées aux événements pertinents.

- **Des barrières logicielles imposent-elles des sorties ou attentes évitables ?** Pas d’attente.

- **Les événements sont-ils délivrés au bon moment et dans le bon ordre ?** Phases et timings restaurés avant reprise.

- **La taille d’un bloc est-elle artificiellement confondue avec un quantum indivisible ?** Les tableaux ne définissent pas un quantum temporel.

### Bloc 14 — Synchronisation et propriété

- **Chaque état mutable appartient-il à la bonne instance ?** État distinct par instance de puce.

- **Les puces restent-elles sur le thread machine dans le mode retenu ?** Sous le parcours machine.

- **Y a-t-il des verrous, opérations atomiques ou attentes inutiles sur des données exclusivement locales ?** Aucun verrou.

- **Des ressources sont-elles acquises et libérées à répétition sans changement de propriétaire ?** Tableaux gérés, aucun handle externe.

- **Les échanges entre threads ont-ils une publication et une consommation clairement définies ?** Restauration lit dans un nouvel état puis publie sous responsabilité du propriétaire.

### Bloc 15 — Dépendances et possibilités de traitement groupé

- **Quelles opérations dépendent réellement du résultat précédent ?** Étapes de commande dépendent des phases et entrées capturées.

- **Quelles opérations indépendantes sont inutilement sérialisées ?** Pas de travail indépendant bloqué par ce type.

- **Peut-on regrouper ou vectoriser certains calculs sans changer leurs résultats ?** Vues contiguës permettent les copies groupées existantes.

- **Peut-on différer une publication jusqu’à sa consommation effective ?** État restauré publié après validation, pas champ par champ dans l’état courant.

- **Les changements préservent-ils les arrondis, saturations, débordements et effets matériels ?** Retrait des champs sans lecteur n’altère aucune décision ; format de contexte passe à 2.

### Bloc 16 — Contrats des helpers et du dynarec

- **Les lectures, écritures et effets déclarés correspondent-ils au traitement réel ?** État passif, sans effets externes.

- **Des effets trop larges détruisent-ils inutilement les valeurs conservées ?** Seuls les champs sans lecture fonctionnelle ont été retirés.

- **Les continuations et sorties reprennent-elles au bon endroit, sans refaire un effet déjà appliqué ?** Continuations gardent timings, offsets et entrées capturées.

- **Les changements de contexte provoquent-ils des sorties nécessaires ou artificielles ?** Pas de contexte natif.

- **Des replis interprétés subsistent-ils pour compenser une limite logicielle évitable ?** Pas de dynarec lié à cet état.

### Bloc 17 — Cycle de vie et ressources

- **Initialisation, reset, restauration et arrêt rétablissent-ils des états cohérents ?** Construction initialise ; reset conserve ou remet à zéro selon chaque service ; restauration remplace après lecture complète.

- **Les abonnements, handles, mappings et buffers sont-ils libérés exactement une fois ?** Aucun handle.

- **Des caches sont-ils vidés alors que leur contenu reste valide ?** Les captures de protocole sont réinitialisées, pas les ressources externes.

- **Un reset partiel détruit-il inutilement des ressources coûteuses ?** Tableaux gardés lors des resets ; nouvel état seulement pour restauration.

- **Une ancienne référence peut-elle survivre à une reconfiguration ?** Aucune référence de média ou autre puce dans l’état.

### Bloc 18 — Erreurs et diagnostics

- **Les exceptions sont-elles utilisées comme contrôle de flux fréquent ?** Pas d’exception dans le type.

- **Les erreurs sont-elles avalées, transformées en succès ou masquées par un repli ?** Contexte invalide rejeté avant publication ; ancienne version désormais refusée par le contrôle existant.

- **Les journaux construisent-ils des chaînes ou parcourent-ils des données dans le chemin courant ?** Aucun journal.

- **Les contrôles identiques sont-ils répétés à plusieurs couches sans changement intermédiaire ?** Validation du flux dans RestoreContext ; invariants de progression dans les services.

- **Les validations nécessaires sont-elles placées au bon niveau ?** État interne à la puce, pas contrat de machine.

### Bloc 19 — Cohérence après réorganisation

- **Tous les appelants, namespaces, références et projets suivent-ils les déplacements ?** Seuls Smpc et son contexte nomment ce type ; namespace conservé.

- **Les anciens chemins et doublons sont-ils effectivement retirés ?** Ancien fichier Contracts retiré.

- **Les contrats publics restent-ils cohérents et limités au nécessaire ?** Exposition publique inutile supprimée.

- **La documentation décrit-elle le fonctionnement conservé ?** Rangement, encapsulation et contexte version 2 décrits ; aucun test ou build exécuté.

## Fichier : Enums/Smpc.Command.cs

### Bloc 1 — Responsabilité et emplacement

- **Le fichier représente-t-il une responsabilité clairement définie ?** Oui : codes des commandes SMPC.

- **Appartient-il à la machine, à une puce, à un module intégré ou à un service commun ?** À la puce SMPC.

- **Contient-il des comportements propres à d’autres machines qui devraient être séparés ?** Non.

- **Respecte-t-il les API publiques et le sens des dépendances ?** Enum de codes matériels utilisable avec le port public ; aucune dépendance vers Saturn.

### Bloc 2 — Utilité réelle

- **Le fichier et ses méthodes sont-ils effectivement utilisés ?** ExecuteCommand, QueueCommand, CommandDuration et tests utilisent ces codes.

- **Existe-t-il une ancienne implémentation, un chemin abandonné ou une fonctionnalité dupliquée ?** Pas de jeu de commandes concurrent.

- **Certains paramètres, champs, résultats ou calculs ne servent-ils plus ?** Les 16 valeurs ont un traitement dans le dispatch.

- **Les variantes et conditions de compilation ont-elles encore un consommateur ?** Pas de condition de compilation.

### Bloc 3 — Découpage et nommage

- **Le nom décrit-il précisément le contenu ?** Oui.

- **Les méthodes regroupées travaillent-elles sur la même responsabilité ?** Un jeu de codes de commande.

- **Certains fichiers fragmentent-ils artificiellement une seule opération ?** Un enum unique suffit.

- **Les namespaces, noms de types et visibilité correspondent-ils à leur propriétaire ?** Type byte public pour les codes du port, sans exposer l’état interne.

- **Les fichiers sont-ils rangés dans les dossiers correspondant à leur responsabilité ?** Enums convient.

- **Les textes et valeurs en brut sont-ils isolés dans des ressources ou des constantes ?** Codes explicites ; aucun texte utilisateur.

- **Les traductions sont-elles existantes pour tous les textes visibles par l’utilisateur ainsi que pour les messages d’erreur et de log ?** Identifiants techniques, pas de traduction requise.

### Bloc 4 — Parcours complet des appels

- **Qui appelle cette méthode, combien de fois et pour quelle quantité de travail ?** Port WriteByte, queue puis dispatch ; timing classe les durées.

- **Traverse-t-on des wrappers, interfaces, delegates ou conversions successifs sans nécessité ?** Comparaisons directes d’octets, aucun wrapper.

- **Une opération est-elle envoyée au mauvais composant, puis reroutée ?** Les effets passent par ISmpcBus et la board.

- **Plusieurs chemins réalisent-ils la même opération différemment ?** Les variantes utilisent un seul enum.

- **Les callbacks provoquent-ils des retours ou des appels réentrants inattendus ?** Le type ne déclenche aucun callback.

### Bloc 5 — Méthodes et traitements

- **Les préconditions et effets sont-ils clairement identifiables ?** Valeurs explicites, sans méthode.

- **Plusieurs méthodes ne font-elles que transmettre les mêmes arguments ?** Pas de transmission de paramètres.

- **Peut-on fusionner un enchaînement toujours exécuté ensemble ?** Pas de traitement à fusionner.

- **À l’inverse, un traitement fréquent embarque-t-il des cas rares qui devraient être isolés ?** Pas de cas rare introduit.

- **Les valeurs retournées évitent-elles de refaire une recherche ou un calcul ?** Switch direct, pas de recherche de nom.

### Bloc 6 — Boucles et progression

- **Chaque boucle produit-elle une progression utile ?** Aucune boucle.

- **Recommence-t-elle un parcours déjà effectué ?** Pas de parcours ajouté.

- **Contient-elle des recherches imbriquées, scans complets ou recalculs évitables ?** Pas de scan.

- **Les bornes, sorties, reprises et compteurs sont-ils corrects ?** Codes byte distincts, pas d’index de tableau dérivé de leur ordinal.

- **Une liste est-elle reparcourue pour retrouver une information déjà disponible ?** Aucune liste.

### Bloc 7 — Fréquence et regroupement du travail

- **Le traitement est-il exécuté par instruction, accès mémoire, échantillon, ligne ou image ?** À l’armement et au dispatch de commande.

- **Cette granularité est-elle nécessaire ?** Oui.

- **Peut-on préparer une fois puis traiter plusieurs éléments ?** Aucun travail exécuté par la définition.

- **Les initialisations, acquisitions et validations stables peuvent-elles vivre pendant tout le lot ?** Valeurs immuables.

- **Les frontières de lot préservent-elles les interactions matérielles attendues ?** Publication et fin restent deux événements du service.

### Bloc 8 — Calculs et états redondants

- **Recalcule-t-on une valeur dont les entrées n’ont pas changé ?** Aucun recalcul.

- **Relit-on plusieurs fois les mêmes registres, propriétés ou configurations ?** Pas de lecture externe.

- **Maintient-on plusieurs copies d’une information sans nécessité ?** Un seul enum de commande.

- **Les recalculs et notifications sont-ils déclenchés uniquement par les changements pertinents ?** Notifications dans les services.

- **Les états dérivés sont-ils invalidés précisément ?** Pas d’état dérivé.

### Bloc 9 — Accès mémoire et bus

- **La RAM ordinaire emprunte-t-elle un chemin direct approprié ?** Pas d’accès payload.

- **Les accès aux registres matériels conservent-ils leurs effets ?** Les effets appartiennent au dispatch, pas à l’enum.

- **Les traductions d’adresse, masques, miroirs, alignements et tailles sont-ils corrects ?** Codes concordants avec le [manuel SMPC, tableau 2.1–2.3](https://www.infochunk.com/saturn/segahtml_en/hard/smpc/hon/p02_10.htm).

- **Les lectures ou écritures sont-elles répétées, fractionnées ou converties inutilement ?** Pas de conversion numérique de données.

- **Les transferts contigus peuvent-ils utiliser les opérations par blocs existantes ?** Pas de transfert par blocs à ajouter.

### Bloc 10 — Copies, conversions et allocations

- **Existe-t-il des copies de buffers ou d’état évitables ?** Aucune copie.

- **Les conversions de types, formats ou boutismes sont-elles répétées ?** Conversion byte/enum de même représentation.

- **Des tableaux, listes, delegates ou objets sont-ils créés dans les chemins fréquents ?** Aucune allocation de tas pour les comparaisons.

- **Les capacités et buffers sont-ils réutilisés correctement ?** Pas de buffer.

- **Un résultat peut-il être écrit directement dans sa destination finale ?** Code conservé directement dans l’état.

### Bloc 11 — Caches et réutilisation

- **Les clés représentent-elles toutes les conditions nécessaires, sans variations artificielles ?** Pas de cache.

- **Recherche-t-on les données ou traductions existantes avant de les reconstruire ?** Les mêmes codes sont réutilisés.

- **Des entrées identiques ou des régions recouvrantes dupliquent-elles le stockage ?** Pas de table supplémentaire.

- **Les invalidations sont-elles trop larges ou trop fréquentes ?** Pas d’invalidation.

- **Les évictions provoquent-elles un cycle de reconstruction du travail encore utile ?** Pas d’éviction.

- **Les index correspondent-ils aux éléments réellement disponibles ?** Codes explicites, pas index implicites.

### Bloc 12 — Files, FIFO et saturation

- **Capacités, occupation, producteurs et consommateurs sont-ils cohérents ?** Le latch et la commande active stockent un octet de ce domaine.

- **Une saturation entraîne-t-elle une perte silencieuse, un écrasement ou une boucle ?** L’enum n’ajoute aucune file ni saturation.

- **Les données consommées sont-elles retirées exactement une fois ?** Consommation gérée par QueueCommand/ExecuteCommand.

- **Les données en attente conservent-elles leur ordre et leur durée de vie ?** Ordre active puis pending conservé.

- **Les traitements reprennent-ils correctement après saturation, annulation ou interruption ?** Reset annule le latch ; reprise après timeout corrigée dans le service.

### Bloc 13 — Temps émulé et ordonnancement

- **Les cycles sont-ils comptés une seule fois, sans oubli ni double débit ?** Pas de cycle débité par le type.

- **Les reliquats et dépassements sont-ils conservés correctement ?** Pas de reliquat local.

- **Recalcule-t-on inutilement les prochaines échéances ?** Durées choisies par CommandDuration.

- **Des barrières logicielles imposent-elles des sorties ou attentes évitables ?** Pas d’attente.

- **Les événements sont-ils délivrés au bon moment et dans le bon ordre ?** Les effets restent à la fin de commande.

- **La taille d’un bloc est-elle artificiellement confondue avec un quantum indivisible ?** Pas de quantum imposé.

### Bloc 14 — Synchronisation et propriété

- **Chaque état mutable appartient-il à la bonne instance ?** Valeurs immuables.

- **Les puces restent-elles sur le thread machine dans le mode retenu ?** Consommateurs sous le parcours machine.

- **Y a-t-il des verrous, opérations atomiques ou attentes inutiles sur des données exclusivement locales ?** Aucun verrou.

- **Des ressources sont-elles acquises et libérées à répétition sans changement de propriétaire ?** Aucune ressource.

- **Les échanges entre threads ont-ils une publication et une consommation clairement définies ?** Pas de publication interthread.

### Bloc 15 — Dépendances et possibilités de traitement groupé

- **Quelles opérations dépendent réellement du résultat précédent ?** Le code détermine le traitement et sa durée.

- **Quelles opérations indépendantes sont inutilement sérialisées ?** Aucune opération indépendante bloquée.

- **Peut-on regrouper ou vectoriser certains calculs sans changer leurs résultats ?** Pas de SIMD applicable.

- **Peut-on différer une publication jusqu’à sa consommation effective ?** Effets publiés par les services.

- **Les changements préservent-ils les arrondis, saturations, débordements et effets matériels ?** Aucune valeur modifiée.

### Bloc 16 — Contrats des helpers et du dynarec

- **Les lectures, écritures et effets déclarés correspondent-ils au traitement réel ?** Enum sans effet de helper.

- **Des effets trop larges détruisent-ils inutilement les valeurs conservées ?** Pas d’état détruit.

- **Les continuations et sorties reprennent-elles au bon endroit, sans refaire un effet déjà appliqué ?** La commande est traitée par son handler, pas rejouée par le type.

- **Les changements de contexte provoquent-ils des sorties nécessaires ou artificielles ?** Pas de contexte natif.

- **Des replis interprétés subsistent-ils pour compenser une limite logicielle évitable ?** Pas de dynarec lié à cet enum.

### Bloc 17 — Cycle de vie et ressources

- **Initialisation, reset, restauration et arrêt rétablissent-ils des états cohérents ?** Valeurs sans cycle de vie ; code actif et pending capturés par le contexte.

- **Les abonnements, handles, mappings et buffers sont-ils libérés exactement une fois ?** Aucune ressource.

- **Des caches sont-ils vidés alors que leur contenu reste valide ?** Pas de cache vidé.

- **Un reset partiel détruit-il inutilement des ressources coûteuses ?** Aucune allocation.

- **Une ancienne référence peut-elle survivre à une reconfiguration ?** Pas de référence externe.

### Bloc 18 — Erreurs et diagnostics

- **Les exceptions sont-elles utilisées comme contrôle de flux fréquent ?** Pas d’exception.

- **Les erreurs sont-elles avalées, transformées en succès ou masquées par un repli ?** Codes inconnus restent traités par le comportement existant du dispatch, sans nouveau repli ajouté.

- **Les journaux construisent-ils des chaînes ou parcourent-ils des données dans le chemin courant ?** Aucun journal.

- **Les contrôles identiques sont-ils répétés à plusieurs couches sans changement intermédiaire ?** Codes vérifiés avec le manuel ; comportement conservé.

- **Les validations nécessaires sont-elles placées au bon niveau ?** Définition matérielle dans la puce.

### Bloc 19 — Cohérence après réorganisation

- **Tous les appelants, namespaces, références et projets suivent-ils les déplacements ?** Aucun déplacement effectué.

- **Les anciens chemins et doublons sont-ils effectivement retirés ?** Pas de doublon créé.

- **Les contrats publics restent-ils cohérents et limités au nécessaire ?** Enum de codes publics, état non exposé.

- **La documentation décrit-elle le fonctionnement conservé ?** Codes et dispatch documentés ; aucun test ou build exécuté.

## Fichier : Enums/Smpc.Intback.Phase.cs

### Bloc 1 — Responsabilité et emplacement

- **Le fichier représente-t-il une responsabilité clairement définie ?** Oui : phases logicielles de transaction INTBACK.

- **Appartient-il à la machine, à une puce, à un module intégré ou à un service commun ?** À SMPC.

- **Contient-il des comportements propres à d’autres machines qui devraient être séparés ?** Non.

- **Respecte-t-il les API publiques et le sens des dépendances ?** Enum interne, aucune exposition au raccordement machine.

### Bloc 2 — Utilité réelle

- **Le fichier et ses méthodes sont-ils effectivement utilisés ?** QueueCommand, Intback, timing, registres, reset et contexte utilisent ces phases.

- **Existe-t-il une ancienne implémentation, un chemin abandonné ou une fonctionnalité dupliquée ?** Pas de protocole de phase concurrent.

- **Certains paramètres, champs, résultats ou calculs ne servent-ils plus ?** Les cinq phases ont un usage effectif.

- **Les variantes et conditions de compilation ont-elles encore un consommateur ?** Pas de condition de compilation.

### Bloc 3 — Découpage et nommage

- **Le nom décrit-il précisément le contenu ?** Oui.

- **Les méthodes regroupées travaillent-elles sur la même responsabilité ?** Une progression de transaction.

- **Certains fichiers fragmentent-ils artificiellement une seule opération ?** Un enum unique suffit.

- **Les namespaces, noms de types et visibilité correspondent-ils à leur propriétaire ?** Type byte internal, réservé à l’état de la puce.

- **Les fichiers sont-ils rangés dans les dossiers correspondant à leur responsabilité ?** Enums convient.

- **Les textes et valeurs en brut sont-ils isolés dans des ressources ou des constantes ?** Noms explicites ; aucun texte utilisateur.

- **Les traductions sont-elles existantes pour tous les textes visibles par l’utilisateur ainsi que pour les messages d’erreur et de log ?** Identifiants internes, sans traduction.

### Bloc 4 — Parcours complet des appels

- **Qui appelle cette méthode, combien de fois et pour quelle quantité de travail ?** QueueCommand choisit l’entrée ; services passent par attente, collecte et continuation.

- **Traverse-t-on des wrappers, interfaces, delegates ou conversions successifs sans nécessité ?** Comparaisons directes, pas de wrapper.

- **Une opération est-elle envoyée au mauvais composant, puis reroutée ?** La machine fournit VBlank, sans choisir ces phases.

- **Plusieurs chemins réalisent-ils la même opération différemment ?** Même enum pour progression et restauration.

- **Les callbacks provoquent-ils des retours ou des appels réentrants inattendus ?** Aucun callback exécuté par le type.

### Bloc 5 — Méthodes et traitements

- **Les préconditions et effets sont-ils clairement identifiables ?** Phases distinctes, sans méthode.

- **Plusieurs méthodes ne font-elles que transmettre les mêmes arguments ?** Pas de transmission.

- **Peut-on fusionner un enchaînement toujours exécuté ensemble ?** Pas de traitement à fusionner.

- **À l’inverse, un traitement fréquent embarque-t-il des cas rares qui devraient être isolés ?** Pas de cas rare introduit.

- **Les valeurs retournées évitent-elles de refaire une recherche ou un calcul ?** Switch et comparaisons directs.

### Bloc 6 — Boucles et progression

- **Chaque boucle produit-elle une progression utile ?** Aucune boucle.

- **Recommence-t-elle un parcours déjà effectué ?** Pas de parcours ajouté.

- **Contient-elle des recherches imbriquées, scans complets ou recalculs évitables ?** Pas de scan.

- **Les bornes, sorties, reprises et compteurs sont-ils corrects ?** Valeurs 0..4 ; contexte rejette les valeurs supérieures à la dernière phase.

- **Une liste est-elle reparcourue pour retrouver une information déjà disponible ?** Pas de liste.

### Bloc 7 — Fréquence et regroupement du travail

- **Le traitement est-il exécuté par instruction, accès mémoire, échantillon, ligne ou image ?** À chaque transition INTBACK.

- **Cette granularité est-elle nécessaire ?** Oui.

- **Peut-on préparer une fois puis traiter plusieurs éléments ?** Aucun travail exécuté par la définition.

- **Les initialisations, acquisitions et validations stables peuvent-elles vivre pendant tout le lot ?** Valeurs immuables.

- **Les frontières de lot préservent-elles les interactions matérielles attendues ?** Les attentes gardent leurs points de reprise distincts.

### Bloc 8 — Calculs et états redondants

- **Recalcule-t-on une valeur dont les entrées n’ont pas changé ?** Pas de recalcul.

- **Relit-on plusieurs fois les mêmes registres, propriétés ou configurations ?** Pas de lecture externe.

- **Maintient-on plusieurs copies d’une information sans nécessité ?** IntbackPhase reste l’état fonctionnel après retrait du drapeau Intback inutilisé.

- **Les recalculs et notifications sont-ils déclenchés uniquement par les changements pertinents ?** Notifications dans les services.

- **Les états dérivés sont-ils invalidés précisément ?** Reset et EndIntback remettent Idle.

### Bloc 9 — Accès mémoire et bus

- **La RAM ordinaire emprunte-t-elle un chemin direct approprié ?** Pas d’accès payload.

- **Les accès aux registres matériels conservent-ils leurs effets ?** Phases conditionnent les effets des services.

- **Les traductions d’adresse, masques, miroirs, alignements et tailles sont-ils corrects ?** Ordinal byte utilisé dans le contexte, sans changement de valeurs.

- **Les lectures ou écritures sont-elles répétées, fractionnées ou converties inutilement ?** Pas de conversion du payload.

- **Les transferts contigus peuvent-ils utiliser les opérations par blocs existantes ?** Pas de transfert par blocs à ajouter.

### Bloc 10 — Copies, conversions et allocations

- **Existe-t-il des copies de buffers ou d’état évitables ?** Aucune copie.

- **Les conversions de types, formats ou boutismes sont-elles répétées ?** Conversion byte/enum de même représentation.

- **Des tableaux, listes, delegates ou objets sont-ils créés dans les chemins fréquents ?** Aucune allocation de tas.

- **Les capacités et buffers sont-ils réutilisés correctement ?** Pas de buffer.

- **Un résultat peut-il être écrit directement dans sa destination finale ?** Phase stockée directement dans l’état.

### Bloc 11 — Caches et réutilisation

- **Les clés représentent-elles toutes les conditions nécessaires, sans variations artificielles ?** Pas de cache.

- **Recherche-t-on les données ou traductions existantes avant de les reconstruire ?** Les mêmes phases sont réutilisées.

- **Des entrées identiques ou des régions recouvrantes dupliquent-elles le stockage ?** Pas de table supplémentaire.

- **Les invalidations sont-elles trop larges ou trop fréquentes ?** Pas d’invalidation.

- **Les évictions provoquent-elles un cycle de reconstruction du travail encore utile ?** Pas d’éviction.

- **Les index correspondent-ils aux éléments réellement disponibles ?** Valeurs bornées en restauration.

### Bloc 12 — Files, FIFO et saturation

- **Capacités, occupation, producteurs et consommateurs sont-ils cohérents ?** Phases distinguent attente et transfert ; ne constituent pas une FIFO.

- **Une saturation entraîne-t-elle une perte silencieuse, un écrasement ou une boucle ?** Pas de saturation introduite.

- **Les données consommées sont-elles retirées exactement une fois ?** Progression gérée par les services.

- **Les données en attente conservent-elles leur ordre et leur durée de vie ?** Ordre statut, continuation, VBlank puis transfert conservé selon les paramètres.

- **Les traitements reprennent-ils correctement après saturation, annulation ou interruption ?** Rupture/timeout/reset reviennent à Idle ; latch réarmé par Execute.

### Bloc 13 — Temps émulé et ordonnancement

- **Les cycles sont-ils comptés une seule fois, sans oubli ni double débit ?** Pas de cycle débité par le type.

- **Les reliquats et dépassements sont-ils conservés correctement ?** Pas de reliquat local.

- **Recalcule-t-on inutilement les prochaines échéances ?** Timing dépend de la phase courante.

- **Des barrières logicielles imposent-elles des sorties ou attentes évitables ?** Pas d’attente de thread dans le type.

- **Les événements sont-ils délivrés au bon moment et dans le bon ordre ?** Les phases séparent les événements observables.

- **La taille d’un bloc est-elle artificiellement confondue avec un quantum indivisible ?** Pas de quantum imposé.

### Bloc 14 — Synchronisation et propriété

- **Chaque état mutable appartient-il à la bonne instance ?** Valeurs immuables.

- **Les puces restent-elles sur le thread machine dans le mode retenu ?** État propriétaire sous le parcours machine.

- **Y a-t-il des verrous, opérations atomiques ou attentes inutiles sur des données exclusivement locales ?** Aucun verrou.

- **Des ressources sont-elles acquises et libérées à répétition sans changement de propriétaire ?** Aucune ressource.

- **Les échanges entre threads ont-ils une publication et une consommation clairement définies ?** Pas de publication interthread.

### Bloc 15 — Dépendances et possibilités de traitement groupé

- **Quelles opérations dépendent réellement du résultat précédent ?** Phase suivante dépend de la commande et de la continuation.

- **Quelles opérations indépendantes sont inutilement sérialisées ?** Pas d’opération indépendante bloquée.

- **Peut-on regrouper ou vectoriser certains calculs sans changer leurs résultats ?** Pas de SIMD applicable.

- **Peut-on différer une publication jusqu’à sa consommation effective ?** Effets publiés par les services.

- **Les changements préservent-ils les arrondis, saturations, débordements et effets matériels ?** Aucune valeur modifiée.

### Bloc 16 — Contrats des helpers et du dynarec

- **Les lectures, écritures et effets déclarés correspondent-ils au traitement réel ?** Enum sans effet de helper.

- **Des effets trop larges détruisent-ils inutilement les valeurs conservées ?** Pas d’état détruit.

- **Les continuations et sorties reprennent-elles au bon endroit, sans refaire un effet déjà appliqué ?** Le service reprend la phase active sans rejouer la préparation.

- **Les changements de contexte provoquent-ils des sorties nécessaires ou artificielles ?** Pas de contexte natif.

- **Des replis interprétés subsistent-ils pour compenser une limite logicielle évitable ?** Pas de dynarec lié à cet enum.

### Bloc 17 — Cycle de vie et ressources

- **Initialisation, reset, restauration et arrêt rétablissent-ils des états cohérents ?** Idle à l’initialisation/reset ; phase sauvegardée pour reprise.

- **Les abonnements, handles, mappings et buffers sont-ils libérés exactement une fois ?** Aucune ressource.

- **Des caches sont-ils vidés alors que leur contenu reste valide ?** Pas de cache vidé.

- **Un reset partiel détruit-il inutilement des ressources coûteuses ?** Aucune allocation.

- **Une ancienne référence peut-elle survivre à une reconfiguration ?** Pas de référence externe.

### Bloc 18 — Erreurs et diagnostics

- **Les exceptions sont-elles utilisées comme contrôle de flux fréquent ?** Pas d’exception.

- **Les erreurs sont-elles avalées, transformées en succès ou masquées par un repli ?** Valeur de phase hors domaine rejetée en restauration.

- **Les journaux construisent-ils des chaînes ou parcourent-ils des données dans le chemin courant ?** Aucun journal.

- **Les contrôles identiques sont-ils répétés à plusieurs couches sans changement intermédiaire ?** Validation de flux dans RestoreContext ; transitions dans les services.

- **Les validations nécessaires sont-elles placées au bon niveau ?** État interne à la puce.

### Bloc 19 — Cohérence après réorganisation

- **Tous les appelants, namespaces, références et projets suivent-ils les déplacements ?** Aucun déplacement effectué.

- **Les anciens chemins et doublons sont-ils effectivement retirés ?** Pas de doublon créé.

- **Les contrats publics restent-ils cohérents et limités au nécessaire ?** Type interne conservé.

- **La documentation décrit-elle le fonctionnement conservé ?** Phases et usages documentés ; aucun test ou build exécuté.

## Fichier : Enums/Smpc.Peripheral.Mode.cs

### Bloc 1 — Responsabilité et emplacement

- **Le fichier représente-t-il une responsabilité clairement définie ?** Oui : codage des modes de longueur périphérique INTBACK.

- **Appartient-il à la machine, à une puce, à un module intégré ou à un service commun ?** À SMPC.

- **Contient-il des comportements propres à d’autres machines qui devraient être séparés ?** Non.

- **Respecte-t-il les API publiques et le sens des dépendances ?** Type interne, non choisi directement par une machine concrète.

### Bloc 2 — Utilité réelle

- **Le fichier et ses méthodes sont-ils effectivement utilisés ?** LatchPeripheral utilise Bytes15/Bytes255 ; Reserved/Disabled sont les deux autres valeurs décodées par le cas sans collecte.

- **Existe-t-il une ancienne implémentation, un chemin abandonné ou une fonctionnalité dupliquée ?** Pas de chemin concurrent.

- **Certains paramètres, champs, résultats ou calculs ne servent-ils plus ?** Les quatre valeurs décrivent le domaine complet du champ de deux bits.

- **Les variantes et conditions de compilation ont-elles encore un consommateur ?** Pas de condition de compilation.

### Bloc 3 — Découpage et nommage

- **Le nom décrit-il précisément le contenu ?** Oui.

- **Les méthodes regroupées travaillent-elles sur la même responsabilité ?** Un champ de mode de port.

- **Certains fichiers fragmentent-ils artificiellement une seule opération ?** Un enum unique suffit.

- **Les namespaces, noms de types et visibilité correspondent-ils à leur propriétaire ?** Type byte internal.

- **Les fichiers sont-ils rangés dans les dossiers correspondant à leur responsabilité ?** Enums convient.

- **Les textes et valeurs en brut sont-ils isolés dans des ressources ou des constantes ?** Noms de modes, sans texte utilisateur.

- **Les traductions sont-elles existantes pour tous les textes visibles par l’utilisateur ainsi que pour les messages d’erreur et de log ?** Identifiants internes, sans traduction.

### Bloc 4 — Parcours complet des appels

- **Qui appelle cette méthode, combien de fois et pour quelle quantité de travail ?** QueueCommand capture les bits ; LatchPeripherals sépare les deux modes ; LatchPeripheral fixe la limite.

- **Traverse-t-on des wrappers, interfaces, delegates ou conversions successifs sans nécessité ?** Décodage direct, pas de wrapper.

- **Une opération est-elle envoyée au mauvais composant, puis reroutée ?** La machine fournit des octets de port ; le mode reste interprété par SMPC.

- **Plusieurs chemins réalisent-ils la même opération différemment ?** Même enum pour les deux ports.

- **Les callbacks provoquent-ils des retours ou des appels réentrants inattendus ?** Aucun callback exécuté par le type.

### Bloc 5 — Méthodes et traitements

- **Les préconditions et effets sont-ils clairement identifiables ?** Valeurs 0/1 pour 15/255 ; 2/3 sans collecte dans le service existant.

- **Plusieurs méthodes ne font-elles que transmettre les mêmes arguments ?** Pas de méthode.

- **Peut-on fusionner un enchaînement toujours exécuté ensemble ?** Pas de traitement à fusionner.

- **À l’inverse, un traitement fréquent embarque-t-il des cas rares qui devraient être isolés ?** Cas réservé/désactivé exclu avant lecture de port.

- **Les valeurs retournées évitent-elles de refaire une recherche ou un calcul ?** Switch direct pour la limite.

### Bloc 6 — Boucles et progression

- **Chaque boucle produit-elle une progression utile ?** Aucune boucle.

- **Recommence-t-elle un parcours déjà effectué ?** Pas de parcours ajouté.

- **Contient-elle des recherches imbriquées, scans complets ou recalculs évitables ?** Pas de scan.

- **Les bornes, sorties, reprises et compteurs sont-ils corrects ?** Masque de deux bits borne la conversion à 0..3.

- **Une liste est-elle reparcourue pour retrouver une information déjà disponible ?** Pas de liste.

### Bloc 7 — Fréquence et regroupement du travail

- **Le traitement est-il exécuté par instruction, accès mémoire, échantillon, ligne ou image ?** À chaque collecte de port.

- **Cette granularité est-elle nécessaire ?** Oui.

- **Peut-on préparer une fois puis traiter plusieurs éléments ?** Aucun travail exécuté par la définition.

- **Les initialisations, acquisitions et validations stables peuvent-elles vivre pendant tout le lot ?** Valeurs immuables.

- **Les frontières de lot préservent-elles les interactions matérielles attendues ?** Modes capturés pour la transaction, pas relus à chaque continuation.

### Bloc 8 — Calculs et états redondants

- **Recalcule-t-on une valeur dont les entrées n’ont pas changé ?** Pas de recalcul.

- **Relit-on plusieurs fois les mêmes registres, propriétés ou configurations ?** Pas de lecture externe.

- **Maintient-on plusieurs copies d’une information sans nécessité ?** Un même type pour les deux ports.

- **Les recalculs et notifications sont-ils déclenchés uniquement par les changements pertinents ?** Notifications dans les services.

- **Les états dérivés sont-ils invalidés précisément ?** Nouvelle commande remplace les modes capturés.

### Bloc 9 — Accès mémoire et bus

- **La RAM ordinaire emprunte-t-elle un chemin direct approprié ?** Pas d’accès payload.

- **Les accès aux registres matériels conservent-ils leurs effets ?** Mode zéro n’est pas assimilé à un port absent : il autorise 15 octets.

- **Les traductions d’adresse, masques, miroirs, alignements et tailles sont-ils corrects ?** 0..3 concorde avec le masque et les limites 15/255/0.

- **Les lectures ou écritures sont-elles répétées, fractionnées ou converties inutilement ?** Pas de conversion du payload.

- **Les transferts contigus peuvent-ils utiliser les opérations par blocs existantes ?** Copies de bloc dans les services.

### Bloc 10 — Copies, conversions et allocations

- **Existe-t-il des copies de buffers ou d’état évitables ?** Aucune copie.

- **Les conversions de types, formats ou boutismes sont-elles répétées ?** Conversion entière de deux bits.

- **Des tableaux, listes, delegates ou objets sont-ils créés dans les chemins fréquents ?** Aucune allocation de tas.

- **Les capacités et buffers sont-ils réutilisés correctement ?** Buffers existants.

- **Un résultat peut-il être écrit directement dans sa destination finale ?** Limite utilisée directement.

### Bloc 11 — Caches et réutilisation

- **Les clés représentent-elles toutes les conditions nécessaires, sans variations artificielles ?** Pas de cache.

- **Recherche-t-on les données ou traductions existantes avant de les reconstruire ?** Les mêmes modes sont réutilisés.

- **Des entrées identiques ou des régions recouvrantes dupliquent-elles le stockage ?** Pas de table supplémentaire.

- **Les invalidations sont-elles trop larges ou trop fréquentes ?** Pas d’invalidation.

- **Les évictions provoquent-elles un cycle de reconstruction du travail encore utile ?** Pas d’éviction.

- **Les index correspondent-ils aux éléments réellement disponibles ?** Champ borné par le masque.

### Bloc 12 — Files, FIFO et saturation

- **Capacités, occupation, producteurs et consommateurs sont-ils cohérents ?** Limites 15/255 dans un buffer de 256.

- **Une saturation entraîne-t-elle une perte silencieuse, un écrasement ou une boucle ?** Mode sans collecte donne Size zéro, pas d’écrasement.

- **Les données consommées sont-elles retirées exactement une fois ?** Offsets avancés par le consommateur.

- **Les données en attente conservent-elles leur ordre et leur durée de vie ?** Ordre des ports inchangé.

- **Les traitements reprennent-ils correctement après saturation, annulation ou interruption ?** Rupture/reset annulent la transaction.

### Bloc 13 — Temps émulé et ordonnancement

- **Les cycles sont-ils comptés une seule fois, sans oubli ni double débit ?** Pas de cycle débité par le type.

- **Les reliquats et dépassements sont-ils conservés correctement ?** Pas de reliquat local.

- **Recalcule-t-on inutilement les prochaines échéances ?** Timing reste dans le protocole INTBACK.

- **Des barrières logicielles imposent-elles des sorties ou attentes évitables ?** Pas d’attente.

- **Les événements sont-ils délivrés au bon moment et dans le bon ordre ?** Collecte selon phase et mode capturé.

- **La taille d’un bloc est-elle artificiellement confondue avec un quantum indivisible ?** Pas de quantum imposé.

### Bloc 14 — Synchronisation et propriété

- **Chaque état mutable appartient-il à la bonne instance ?** Valeurs immuables.

- **Les puces restent-elles sur le thread machine dans le mode retenu ?** Consommateurs sous le parcours machine.

- **Y a-t-il des verrous, opérations atomiques ou attentes inutiles sur des données exclusivement locales ?** Aucun verrou.

- **Des ressources sont-elles acquises et libérées à répétition sans changement de propriétaire ?** Aucune ressource.

- **Les échanges entre threads ont-ils une publication et une consommation clairement définies ?** Pas de publication interthread.

### Bloc 15 — Dépendances et possibilités de traitement groupé

- **Quelles opérations dépendent réellement du résultat précédent ?** Limite dépend du mode capturé.

- **Quelles opérations indépendantes sont inutilement sérialisées ?** Pas d’opération indépendante bloquée.

- **Peut-on regrouper ou vectoriser certains calculs sans changer leurs résultats ?** Pas de SIMD applicable.

- **Peut-on différer une publication jusqu’à sa consommation effective ?** Effets de collecte dans les services.

- **Les changements préservent-ils les arrondis, saturations, débordements et effets matériels ?** Aucune valeur modifiée.

### Bloc 16 — Contrats des helpers et du dynarec

- **Les lectures, écritures et effets déclarés correspondent-ils au traitement réel ?** Enum sans effet de helper.

- **Des effets trop larges détruisent-ils inutilement les valeurs conservées ?** Pas d’état détruit.

- **Les continuations et sorties reprennent-elles au bon endroit, sans refaire un effet déjà appliqué ?** Les continuations conservent leurs captures.

- **Les changements de contexte provoquent-ils des sorties nécessaires ou artificielles ?** Pas de contexte natif.

- **Des replis interprétés subsistent-ils pour compenser une limite logicielle évitable ?** Pas de dynarec lié à cet enum.

### Bloc 17 — Cycle de vie et ressources

- **Initialisation, reset, restauration et arrêt rétablissent-ils des états cohérents ?** Mode initial capturé à la commande ; sauvegardé dans l’état sous forme de bits.

- **Les abonnements, handles, mappings et buffers sont-ils libérés exactement une fois ?** Aucune ressource.

- **Des caches sont-ils vidés alors que leur contenu reste valide ?** Pas de cache vidé.

- **Un reset partiel détruit-il inutilement des ressources coûteuses ?** Aucune allocation.

- **Une ancienne référence peut-elle survivre à une reconfiguration ?** Pas de référence externe.

### Bloc 18 — Erreurs et diagnostics

- **Les exceptions sont-elles utilisées comme contrôle de flux fréquent ?** Pas d’exception.

- **Les erreurs sont-elles avalées, transformées en succès ou masquées par un repli ?** Cas réservé n’invente pas de longueur de données ; comportement sans collecte conservé.

- **Les journaux construisent-ils des chaînes ou parcourent-ils des données dans le chemin courant ?** Aucun journal.

- **Les contrôles identiques sont-ils répétés à plusieurs couches sans changement intermédiaire ?** Masquage à l’extraction ; limite dans LatchPeripheral.

- **Les validations nécessaires sont-elles placées au bon niveau ?** Champ propre au protocole SMPC.

### Bloc 19 — Cohérence après réorganisation

- **Tous les appelants, namespaces, références et projets suivent-ils les déplacements ?** Aucun déplacement effectué.

- **Les anciens chemins et doublons sont-ils effectivement retirés ?** Pas de doublon créé.

- **Les contrats publics restent-ils cohérents et limités au nécessaire ?** Type interne conservé.

- **La documentation décrit-elle le fonctionnement conservé ?** Domaine complet et usages décrits ; aucun test ou build exécuté.

## Fichier : Enums/Smpc.Region.cs

### Bloc 1 — Responsabilité et emplacement

- **Le fichier représente-t-il une responsabilité clairement définie ?** Oui : codes de région et sentinelle logicielle de détection.

- **Appartient-il à la machine, à une puce, à un module intégré ou à un service commun ?** Contrat de configuration du SMPC.

- **Contient-il des comportements propres à d’autres machines qui devraient être séparés ?** La résolution AutoDetect appartient à Saturn.Machine, pas à l’enum.

- **Respecte-t-il les API publiques et le sens des dépendances ?** Type public de région, sans accès à l’état interne.

### Bloc 2 — Utilité réelle

- **Le fichier et ses méthodes sont-ils effectivement utilisés ?** Managed.Core choisit les options ; Saturn résout AutoDetect ; SetRegion et INTBACK utilisent le résultat.

- **Existe-t-il une ancienne implémentation, un chemin abandonné ou une fonctionnalité dupliquée ?** Pas de jeu de codes concurrent.

- **Certains paramètres, champs, résultats ou calculs ne servent-ils plus ?** Noms historiques conservés, statut réservé désormais explicite.

- **Les variantes et conditions de compilation ont-elles encore un consommateur ?** Pas de condition de compilation.

### Bloc 3 — Découpage et nommage

- **Le nom décrit-il précisément le contenu ?** Oui, avec distinction documentée des anciens codes.

- **Les méthodes regroupées travaillent-elles sur la même responsabilité ?** Un domaine de codes de région.

- **Certains fichiers fragmentent-ils artificiellement une seule opération ?** Un enum unique suffit.

- **Les namespaces, noms de types et visibilité correspondent-ils à leur propriétaire ?** Byte public nécessaire aux constructeurs/options et SetRegion.

- **Les fichiers sont-ils rangés dans les dossiers correspondant à leur responsabilité ?** Enums convient.

- **Les textes et valeurs en brut sont-ils isolés dans des ressources ou des constantes ?** Codes explicites ; AutoDetect = 0 est une convention logicielle.

- **Les traductions sont-elles existantes pour tous les textes visibles par l’utilisateur ainsi que pour les messages d’erreur et de log ?** Identifiants techniques, pas de texte visible à traduire ici.

### Bloc 4 — Parcours complet des appels

- **Qui appelle cette méthode, combien de fois et pour quelle quantité de travail ?** Option utilisateur puis résolution machine à partir du média ; SetRegion ; INTBACK publie l’octet.

- **Traverse-t-on des wrappers, interfaces, delegates ou conversions successifs sans nécessité ?** Pas de wrapper de calcul ajouté.

- **Une opération est-elle envoyée au mauvais composant, puis reroutée ?** La puce ne lit pas le disque pour détecter sa région.

- **Plusieurs chemins réalisent-ils la même opération différemment ?** Une seule définition des codes.

- **Les callbacks provoquent-ils des retours ou des appels réentrants inattendus ?** Aucun callback exécuté par le type.

### Bloc 5 — Méthodes et traitements

- **Les préconditions et effets sont-ils clairement identifiables ?** Valeurs explicites, sans méthode.

- **Plusieurs méthodes ne font-elles que transmettre les mêmes arguments ?** Pas de transmission de paramètres.

- **Peut-on fusionner un enchaînement toujours exécuté ensemble ?** Détection et publication ont des propriétaires distincts.

- **À l’inverse, un traitement fréquent embarque-t-il des cas rares qui devraient être isolés ?** Anciens codes réservés identifiés sans nouvelle politique de conversion.

- **Les valeurs retournées évitent-elles de refaire une recherche ou un calcul ?** L’octet de région est utilisé directement.

### Bloc 6 — Boucles et progression

- **Chaque boucle produit-elle une progression utile ?** Aucune boucle.

- **Recommence-t-elle un parcours déjà effectué ?** Pas de parcours ajouté.

- **Contient-elle des recherches imbriquées, scans complets ou recalculs évitables ?** Pas de scan.

- **Les bornes, sorties, reprises et compteurs sont-ils corrects ?** Codes byte distincts ; aucun tableau indexé par ordinal.

- **Une liste est-elle reparcourue pour retrouver une information déjà disponible ?** Pas de liste.

### Bloc 7 — Fréquence et regroupement du travail

- **Le traitement est-il exécuté par instruction, accès mémoire, échantillon, ligne ou image ?** À la configuration et au changement de région.

- **Cette granularité est-elle nécessaire ?** Oui.

- **Peut-on préparer une fois puis traiter plusieurs éléments ?** Aucun travail exécuté par la définition.

- **Les initialisations, acquisitions et validations stables peuvent-elles vivre pendant tout le lot ?** Valeurs immuables.

- **Les frontières de lot préservent-elles les interactions matérielles attendues ?** Région publiée à la réponse INTBACK.

### Bloc 8 — Calculs et états redondants

- **Recalcule-t-on une valeur dont les entrées n’ont pas changé ?** Pas de recalcul.

- **Relit-on plusieurs fois les mêmes registres, propriétés ou configurations ?** Pas de lecture externe.

- **Maintient-on plusieurs copies d’une information sans nécessité ?** Un seul enum ; aucune table parallèle ajoutée.

- **Les recalculs et notifications sont-ils déclenchés uniquement par les changements pertinents ?** Détection seulement dans le parcours machine.

- **Les états dérivés sont-ils invalidés précisément ?** Pas d’état dérivé ici.

### Bloc 9 — Accès mémoire et bus

- **La RAM ordinaire emprunte-t-elle un chemin direct approprié ?** Pas d’accès payload.

- **Les accès aux registres matériels conservent-ils leurs effets ?** INTBACK restitue la région choisie, sans interpréter un format de média.

- **Les traductions d’adresse, masques, miroirs, alignements et tailles sont-ils corrects ?** Le [bulletin Sega STN-31](https://www.infochunk.com/saturn/segahtml_en/info/hon/stn31.htm) conserve 1/2/4/C et classe 5/6/A/D comme réservés ; commentaires ajoutés aux quatre noms historiques.

- **Les lectures ou écritures sont-elles répétées, fractionnées ou converties inutilement ?** Pas de conversion du payload.

- **Les transferts contigus peuvent-ils utiliser les opérations par blocs existantes ?** Pas de transfert par blocs à ajouter.

### Bloc 10 — Copies, conversions et allocations

- **Existe-t-il des copies de buffers ou d’état évitables ?** Aucune copie.

- **Les conversions de types, formats ou boutismes sont-elles répétées ?** Conversion byte/enum de même représentation.

- **Des tableaux, listes, delegates ou objets sont-ils créés dans les chemins fréquents ?** Aucune allocation de tas.

- **Les capacités et buffers sont-ils réutilisés correctement ?** Pas de buffer.

- **Un résultat peut-il être écrit directement dans sa destination finale ?** Code écrit directement dans l’état.

### Bloc 11 — Caches et réutilisation

- **Les clés représentent-elles toutes les conditions nécessaires, sans variations artificielles ?** Pas de cache.

- **Recherche-t-on les données ou traductions existantes avant de les reconstruire ?** Les mêmes codes sont partagés entre option et publication.

- **Des entrées identiques ou des régions recouvrantes dupliquent-elles le stockage ?** Pas de table supplémentaire.

- **Les invalidations sont-elles trop larges ou trop fréquentes ?** Pas d’invalidation.

- **Les évictions provoquent-elles un cycle de reconstruction du travail encore utile ?** Pas d’éviction.

- **Les index correspondent-ils aux éléments réellement disponibles ?** Codes explicites, non index de tableau.

### Bloc 12 — Files, FIFO et saturation

- **Capacités, occupation, producteurs et consommateurs sont-ils cohérents ?** Pas de FIFO.

- **Une saturation entraîne-t-elle une perte silencieuse, un écrasement ou une boucle ?** Pas de saturation.

- **Les données consommées sont-elles retirées exactement une fois ?** Pas de consommation de file.

- **Les données en attente conservent-elles leur ordre et leur durée de vie ?** Région courante conservée dans l’état.

- **Les traitements reprennent-ils correctement après saturation, annulation ou interruption ?** Reset de protocole ne constitue pas une détection de région.

### Bloc 13 — Temps émulé et ordonnancement

- **Les cycles sont-ils comptés une seule fois, sans oubli ni double débit ?** Pas de cycle débité.

- **Les reliquats et dépassements sont-ils conservés correctement ?** Pas de reliquat local.

- **Recalcule-t-on inutilement les prochaines échéances ?** Aucune échéance calculée ici.

- **Des barrières logicielles imposent-elles des sorties ou attentes évitables ?** Pas d’attente.

- **Les événements sont-ils délivrés au bon moment et dans le bon ordre ?** Publication au moment de la réponse, comme avant.

- **La taille d’un bloc est-elle artificiellement confondue avec un quantum indivisible ?** Pas de quantum imposé.

### Bloc 14 — Synchronisation et propriété

- **Chaque état mutable appartient-il à la bonne instance ?** Valeurs immuables.

- **Les puces restent-elles sur le thread machine dans le mode retenu ?** Configuration appliquée par le propriétaire de la machine.

- **Y a-t-il des verrous, opérations atomiques ou attentes inutiles sur des données exclusivement locales ?** Aucun verrou.

- **Des ressources sont-elles acquises et libérées à répétition sans changement de propriétaire ?** Aucune ressource.

- **Les échanges entre threads ont-ils une publication et une consommation clairement définies ?** Pas de publication interthread.

### Bloc 15 — Dépendances et possibilités de traitement groupé

- **Quelles opérations dépendent réellement du résultat précédent ?** AutoDetect dépend du média ou de la valeur par défaut machine.

- **Quelles opérations indépendantes sont inutilement sérialisées ?** Pas d’opération indépendante bloquée.

- **Peut-on regrouper ou vectoriser certains calculs sans changer leurs résultats ?** Pas de SIMD applicable.

- **Peut-on différer une publication jusqu’à sa consommation effective ?** Région nécessaire à la réponse INTBACK.

- **Les changements préservent-ils les arrondis, saturations, débordements et effets matériels ?** Aucun nom ni code changé ; commentaires seulement.

### Bloc 16 — Contrats des helpers et du dynarec

- **Les lectures, écritures et effets déclarés correspondent-ils au traitement réel ?** Enum sans effet de helper.

- **Des effets trop larges détruisent-ils inutilement les valeurs conservées ?** Pas d’état détruit.

- **Les continuations et sorties reprennent-elles au bon endroit, sans refaire un effet déjà appliqué ?** Pas de continuation modifiée.

- **Les changements de contexte provoquent-ils des sorties nécessaires ou artificielles ?** Pas de contexte natif.

- **Des replis interprétés subsistent-ils pour compenser une limite logicielle évitable ?** Pas de dynarec lié à cet enum.

### Bloc 17 — Cycle de vie et ressources

- **Initialisation, reset, restauration et arrêt rétablissent-ils des états cohérents ?** Région initiale fournie au constructeur puis modifiable par SetRegion ; sauvegardée au contexte.

- **Les abonnements, handles, mappings et buffers sont-ils libérés exactement une fois ?** Aucune ressource.

- **Des caches sont-ils vidés alors que leur contenu reste valide ?** Pas de cache vidé.

- **Un reset partiel détruit-il inutilement des ressources coûteuses ?** Aucune allocation.

- **Une ancienne référence peut-elle survivre à une reconfiguration ?** Pas de référence de média dans le type.

### Bloc 18 — Erreurs et diagnostics

- **Les exceptions sont-elles utilisées comme contrôle de flux fréquent ?** Pas d’exception.

- **Les erreurs sont-elles avalées, transformées en succès ou masquées par un repli ?** Aucune remappage silencieux des anciens codes ajouté.

- **Les journaux construisent-ils des chaînes ou parcourent-ils des données dans le chemin courant ?** Aucun journal.

- **Les contrôles identiques sont-ils répétés à plusieurs couches sans changement intermédiaire ?** Statut historique clarifié ; choix et résolution restent dans la machine.

- **Les validations nécessaires sont-elles placées au bon niveau ?** Données de média interprétées hors de la puce.

### Bloc 19 — Cohérence après réorganisation

- **Tous les appelants, namespaces, références et projets suivent-ils les déplacements ?** Noms et valeurs publics conservés.

- **Les anciens chemins et doublons sont-ils effectivement retirés ?** Pas de doublon créé.

- **Les contrats publics restent-ils cohérents et limités au nécessaire ?** Contrat public limité au code de région.

- **La documentation décrit-elle le fonctionnement conservé ?** Codes réservés explicités avec source ; aucun test ou build exécuté.

## Fichier : Interfaces/ISmpc.Bus.cs

### Bloc 1 — Responsabilité et emplacement

- **Le fichier représente-t-il une responsabilité clairement définie ?** Oui : raccordements matériels et échanges de ports du SMPC.

- **Appartient-il à la machine, à une puce, à un module intégré ou à un service commun ?** Contrat public de la puce, implémenté par la machine.

- **Contient-il des comportements propres à d’autres machines qui devraient être séparés ?** Aucune politique Saturn concrète dans l’interface.

- **Respecte-t-il les API publiques et le sens des dépendances ?** Oui : Chips dépend du contrat ; SaturnSmpcBus relie les autres composants.

### Bloc 2 — Utilité réelle

- **Le fichier et ses méthodes sont-ils effectivement utilisés ?** Tous les membres sont utilisés par les commandes, les ports ou la collecte.

- **Existe-t-il une ancienne implémentation, un chemin abandonné ou une fonctionnalité dupliquée ?** Implémentation machine et bus de test, pas de chemin abandonné.

- **Certains paramètres, champs, résultats ou calculs ne servent-ils plus ?** Aucun membre sans consommateur trouvé.

- **Les variantes et conditions de compilation ont-elles encore un consommateur ?** Pas de condition de compilation.

### Bloc 3 — Découpage et nommage

- **Le nom décrit-il précisément le contenu ?** Oui.

- **Les méthodes regroupées travaillent-elles sur la même responsabilité ?** Signaux et ports du même composant.

- **Certains fichiers fragmentent-ils artificiellement une seule opération ?** Une interface de raccordement suffit.

- **Les namespaces, noms de types et visibilité correspondent-ils à leur propriétaire ?** Interface publique dans le namespace du propriétaire.

- **Les fichiers sont-ils rangés dans les dossiers correspondant à leur responsabilité ?** Interfaces convient.

- **Les textes et valeurs en brut sont-ils isolés dans des ressources ou des constantes ?** Pas de valeur brute dans le contrat.

- **Les traductions sont-elles existantes pour tous les textes visibles par l’utilisateur ainsi que pour les messages d’erreur et de log ?** Aucun texte.

### Bloc 4 — Parcours complet des appels

- **Qui appelle cette méthode, combien de fois et pour quelle quantité de travail ?** Commandes de gestion, NMI, IRQ et collecte appellent le bus à leurs transitions.

- **Traverse-t-on des wrappers, interfaces, delegates ou conversions successifs sans nécessité ?** Une interface puis les callbacks de la board ; séparation des propriétaires, pas de banque de registres globale.

- **Une opération est-elle envoyée au mauvais composant, puis reroutée ?** La machine réalise les routes, SMPC ne possède aucune autre puce.

- **Plusieurs chemins réalisent-ils la même opération différemment ?** Même bus pour commandes et périphériques ; pas de second raccordement concurrent.

- **Les callbacks provoquent-ils des retours ou des appels réentrants inattendus ?** Reset système est différé par la board ; IRQ peut réentrer dans Reset dans les tests, gardes de génération présentes dans les commandes.

### Bloc 5 — Méthodes et traitements

- **Les préconditions et effets sont-ils clairement identifiables ?** Signaux explicites ; lecture dans un span avec longueur retournée.

- **Plusieurs méthodes ne font-elles que transmettre les mêmes arguments ?** Les méthodes du contrat représentent des échanges réels.

- **Peut-on fusionner un enchaînement toujours exécuté ensemble ?** Ne pas fusionner des signaux matériels indépendants.

- **À l’inverse, un traitement fréquent embarque-t-il des cas rares qui devraient être isolés ?** Collecte et accès direct restent distincts : capture stable ou lecture instantanée.

- **Les valeurs retournées évitent-elles de refaire une recherche ou un calcul ?** Longueur retournée évite de rescanner le paquet.

### Bloc 6 — Boucles et progression

- **Chaque boucle produit-elle une progression utile ?** Aucune boucle dans le contrat.

- **Recommence-t-elle un parcours déjà effectué ?** Pas de parcours ajouté.

- **Contient-elle des recherches imbriquées, scans complets ou recalculs évitables ?** Pas de scan.

- **Les bornes, sorties, reprises et compteurs sont-ils corrects ?** ReadPeripheralPort borne la copie à source, destination et longueur ; port fourni par les deux appels internes valides.

- **Une liste est-elle reparcourue pour retrouver une information déjà disponible ?** Pas de liste.

### Bloc 7 — Fréquence et regroupement du travail

- **Le traitement est-il exécuté par instruction, accès mémoire, échantillon, ligne ou image ?** Transitions de commande ou collecte, pas appel par instruction émulée.

- **Cette granularité est-elle nécessaire ?** Oui.

- **Peut-on préparer une fois puis traiter plusieurs éléments ?** ReadPeripheralPort copie déjà un bloc.

- **Les initialisations, acquisitions et validations stables peuvent-elles vivre pendant tout le lot ?** Raccordement installé une fois ; ports source réutilisés.

- **Les frontières de lot préservent-elles les interactions matérielles attendues ?** Capture INTBACK avant continuation ; accès direct relit les ports source.

### Bloc 8 — Calculs et états redondants

- **Recalcule-t-on une valeur dont les entrées n’ont pas changé ?** Pas de calcul dupliqué dans le contrat.

- **Relit-on plusieurs fois les mêmes registres, propriétés ou configurations ?** Les propriétés donnent le port source courant.

- **Maintient-on plusieurs copies d’une information sans nécessité ?** Source et capture ont des durées différentes.

- **Les recalculs et notifications sont-ils déclenchés uniquement par les changements pertinents ?** CompletePeripheralCollection notifie une collecte réalisée, pas chaque octet.

- **Les états dérivés sont-ils invalidés précisément ?** Reset remet la capture, pas les périphériques externes possédés par la machine.

### Bloc 9 — Accès mémoire et bus

- **La RAM ordinaire emprunte-t-elle un chemin direct approprié ?** Données source via contrat, RAM capturée locale.

- **Les accès aux registres matériels conservent-ils leurs effets ?** Les signaux CPU/CD/clock/reset restent distincts.

- **Les traductions d’adresse, masques, miroirs, alignements et tailles sont-ils corrects ?** Deux ports ; span borné ; aucune adresse machine dans l’interface.

- **Les lectures ou écritures sont-elles répétées, fractionnées ou converties inutilement ?** Une copie de capture nécessaire au protocole.

- **Les transferts contigus peuvent-ils utiliser les opérations par blocs existantes ?** CopyTo dans SaturnSmpcBus.

### Bloc 10 — Copies, conversions et allocations

- **Existe-t-il des copies de buffers ou d’état évitables ?** Aucune copie ajoutée par l’interface.

- **Les conversions de types, formats ou boutismes sont-elles répétées ?** Pas de conversion du payload.

- **Des tableaux, listes, delegates ou objets sont-ils créés dans les chemins fréquents ?** Pas d’objet créé par appel de contrat ; delegates installés à construction de la board.

- **Les capacités et buffers sont-ils réutilisés correctement ?** Ports et captures réutilisés.

- **Un résultat peut-il être écrit directement dans sa destination finale ?** La collecte écrit directement dans le span fourni.

### Bloc 11 — Caches et réutilisation

- **Les clés représentent-elles toutes les conditions nécessaires, sans variations artificielles ?** Pas de cache.

- **Recherche-t-on les données ou traductions existantes avant de les reconstruire ?** Les mêmes raccordements sont réutilisés.

- **Des entrées identiques ou des régions recouvrantes dupliquent-elles le stockage ?** Pas de table supplémentaire.

- **Les invalidations sont-elles trop larges ou trop fréquentes ?** Pas d’invalidation locale.

- **Les évictions provoquent-elles un cycle de reconstruction du travail encore utile ?** Pas d’éviction.

- **Les index correspondent-ils aux éléments réellement disponibles ?** Deux ports fournis explicitement.

### Bloc 12 — Files, FIFO et saturation

- **Capacités, occupation, producteurs et consommateurs sont-ils cohérents ?** Le bus ne crée pas de file.

- **Une saturation entraîne-t-elle une perte silencieuse, un écrasement ou une boucle ?** Longueur copiée bornée ; pas d’écrasement de destination.

- **Les données consommées sont-elles retirées exactement une fois ?** Flush du port source après copie ; capture consommée ensuite par offsets.

- **Les données en attente conservent-elles leur ordre et leur durée de vie ?** La capture stabilise l’ordre entre paquets.

- **Les traitements reprennent-ils correctement après saturation, annulation ou interruption ?** Fin/rupture/reset du protocole ne détruit pas les ports empruntés.

### Bloc 13 — Temps émulé et ordonnancement

- **Les cycles sont-ils comptés une seule fois, sans oubli ni double débit ?** La machine fournit le temps ; le bus ne calibre pas les cycles.

- **Les reliquats et dépassements sont-ils conservés correctement ?** Pas de reliquat local.

- **Recalcule-t-on inutilement les prochaines échéances ?** Changement de timing appliqué par la machine.

- **Des barrières logicielles imposent-elles des sorties ou attentes évitables ?** Aucune attente de thread dans le contrat.

- **Les événements sont-ils délivrés au bon moment et dans le bon ordre ?** Les signaux sont émis à leur transition de commande.

- **La taille d’un bloc est-elle artificiellement confondue avec un quantum indivisible ?** Pas de quantum imposé.

### Bloc 14 — Synchronisation et propriété

- **Chaque état mutable appartient-il à la bonne instance ?** SMPC emprunte le bus ; machine possède ses composants.

- **Les puces restent-elles sur le thread machine dans le mode retenu ?** Raccordement sous le parcours machine.

- **Y a-t-il des verrous, opérations atomiques ou attentes inutiles sur des données exclusivement locales ?** Aucun verrou.

- **Des ressources sont-elles acquises et libérées à répétition sans changement de propriétaire ?** Le contrat ne détruit pas les ressources empruntées.

- **Les échanges entre threads ont-ils une publication et une consommation clairement définies ?** Pas de thread ou publication implicite ajouté.

### Bloc 15 — Dépendances et possibilités de traitement groupé

- **Quelles opérations dépendent réellement du résultat précédent ?** Collecte copie avant flush ; clock change avant NMI dans le service.

- **Quelles opérations indépendantes sont inutilement sérialisées ?** Signaux indépendants conservés séparés.

- **Peut-on regrouper ou vectoriser certains calculs sans changer leurs résultats ?** Copie groupée par span.

- **Peut-on différer une publication jusqu’à sa consommation effective ?** IRQ/NMI doivent être visibles à leur transition.

- **Les changements préservent-ils les arrondis, saturations, débordements et effets matériels ?** Aucun comportement changé pendant cette revue.

### Bloc 16 — Contrats des helpers et du dynarec

- **Les lectures, écritures et effets déclarés correspondent-ils au traitement réel ?** Membres déclarés correspondent aux effets des routes Saturn examinées.

- **Des effets trop larges détruisent-ils inutilement les valeurs conservées ?** Aucune invalidation de contexte natif déclarée artificiellement.

- **Les continuations et sorties reprennent-elles au bon endroit, sans refaire un effet déjà appliqué ?** Gardes de génération évitent une continuation de commande après reset synchrone.

- **Les changements de contexte provoquent-ils des sorties nécessaires ou artificielles ?** Pas de contexte natif.

- **Des replis interprétés subsistent-ils pour compenser une limite logicielle évitable ?** Pas de dynarec lié au bus.

### Bloc 17 — Cycle de vie et ressources

- **Initialisation, reset, restauration et arrêt rétablissent-ils des états cohérents ?** Bus installé à construction ; ports possédés par SaturnPeripheral.

- **Les abonnements, handles, mappings et buffers sont-ils libérés exactement une fois ?** Aucun abonnement global ou handle créé par l’interface.

- **Des caches sont-ils vidés alors que leur contenu reste valide ?** Pas de cache vidé.

- **Un reset partiel détruit-il inutilement des ressources coûteuses ?** Raccordements réutilisés.

- **Une ancienne référence peut-elle survivre à une reconfiguration ?** Aucune référence à une autre puce dans l’implémentation SMPC.

### Bloc 18 — Erreurs et diagnostics

- **Les exceptions sont-elles utilisées comme contrôle de flux fréquent ?** Pas d’exception comme contrôle normal dans le contrat.

- **Les erreurs sont-elles avalées, transformées en succès ou masquées par un repli ?** Pas de fallback de machine ajouté.

- **Les journaux construisent-ils des chaînes ou parcourent-ils des données dans le chemin courant ?** Aucun journal.

- **Les contrôles identiques sont-ils répétés à plusieurs couches sans changement intermédiaire ?** Longueur source bornée par le bus puis mode limité par SMPC : capacités distinctes.

- **Les validations nécessaires sont-elles placées au bon niveau ?** Routes dans la machine ; protocole dans la puce.

### Bloc 19 — Cohérence après réorganisation

- **Tous les appelants, namespaces, références et projets suivent-ils les déplacements ?** Aucun déplacement effectué.

- **Les anciens chemins et doublons sont-ils effectivement retirés ?** Pas de doublon créé.

- **Les contrats publics restent-ils cohérents et limités au nécessaire ?** Contrat public limité aux signaux et ports utilisés.

- **La documentation décrit-elle le fonctionnement conservé ?** Propriétaires et routes décrits ; aucun test ou build exécuté.

## Fichier : Services/Smpc.cs

### Bloc 1 — Responsabilité et emplacement

- **Le fichier représente-t-il une responsabilité clairement définie ?** Oui : construire le SMPC et posséder son bus et son état.

- **Appartient-il à la machine, à une puce, à un module intégré ou à un service commun ?** À la puce SMPC.

- **Contient-il des comportements propres à d’autres machines qui devraient être séparés ?** Choix du temps hôte et de la région effectués par Saturn.Machine, pas ici.

- **Respecte-t-il les API publiques et le sens des dépendances ?** Bus abstrait emprunté ; état interne non exposé.

### Bloc 2 — Utilité réelle

- **Le fichier et ses méthodes sont-ils effectivement utilisés ?** Saturn.Machine et le bus de test construisent Smpc.

- **Existe-t-il une ancienne implémentation, un chemin abandonné ou une fonctionnalité dupliquée ?** Pas de chemin mort.

- **Certains paramètres, champs, résultats ou calculs ne servent-ils plus ?** Bus, état, attente INTBACK, entrée de continuation et génération de reset sont consommés.

- **Les variantes et conditions de compilation ont-elles encore un consommateur ?** Pas de condition de compilation.

### Bloc 3 — Découpage et nommage

- **Le nom décrit-il précisément le contenu ?** Oui.

- **Les méthodes regroupées travaillent-elles sur la même responsabilité ?** Construction et propriété de l’instance.

- **Certains fichiers fragmentent-ils artificiellement une seule opération ?** Initialisation RTC courte dans le constructeur ; aucun service d’horloge hôte ajouté.

- **Les namespaces, noms de types et visibilité correspondent-ils à leur propriétaire ?** Classe publique, champs privés ; type d’état interne.

- **Les fichiers sont-ils rangés dans les dossiers correspondant à leur responsabilité ?** Services/Smpc.cs est le point d’entrée propriétaire.

- **Les textes et valeurs en brut sont-ils isolés dans des ressources ou des constantes ?** Correction : indices des sept champs et bases BCD nommés dans les constantes RTC.

- **Les traductions sont-elles existantes pour tous les textes visibles par l’utilisateur ainsi que pour les messages d’erreur et de log ?** Aucun texte.

### Bloc 4 — Parcours complet des appels

- **Qui appelle cette méthode, combien de fois et pour quelle quantité de travail ?** Une construction par machine ; services utilisent ensuite le même état.

- **Traverse-t-on des wrappers, interfaces, delegates ou conversions successifs sans nécessité ?** Bus installé une fois, pas de wrapper de création.

- **Une opération est-elle envoyée au mauvais composant, puis reroutée ?** La machine calcule initialTime ; SMPC l’encode sans lire DateTime.Now.

- **Plusieurs chemins réalisent-ils la même opération différemment ?** Une seule conversion de la date initiale.

- **Les callbacks provoquent-ils des retours ou des appels réentrants inattendus ?** Pas de callback pendant la construction.

### Bloc 5 — Méthodes et traitements

- **Les préconditions et effets sont-ils clairement identifiables ?** Bus non nul exigé ; région et calendrier initialisés avant retour.

- **Plusieurs méthodes ne font-elles que transmettre les mêmes arguments ?** ToBcd effectue la conversion, pas une simple transmission.

- **Peut-on fusionner un enchaînement toujours exécuté ensemble ?** Pas d’enchaînement récurrent à fusionner.

- **À l’inverse, un traitement fréquent embarque-t-il des cas rares qui devraient être isolés ?** Cas hôte/film/temps configuré déjà choisi par la machine.

- **Les valeurs retournées évitent-elles de refaire une recherche ou un calcul ?** Conversion par champ, sans relecture du temps.

### Bloc 6 — Boucles et progression

- **Chaque boucle produit-elle une progression utile ?** Aucune boucle.

- **Recommence-t-elle un parcours déjà effectué ?** Pas de parcours ajouté.

- **Contient-elle des recherches imbriquées, scans complets ou recalculs évitables ?** Pas de scan.

- **Les bornes, sorties, reprises et compteurs sont-ils corrects ?** DateTime borne les champs ; année divisée en siècle et année de 0 à 99 ; indices 0..6.

- **Une liste est-elle reparcourue pour retrouver une information déjà disponible ?** Pas de liste.

### Bloc 7 — Fréquence et regroupement du travail

- **Le traitement est-il exécuté par instruction, accès mémoire, échantillon, ligne ou image ?** Une fois à construction.

- **Cette granularité est-elle nécessaire ?** Oui.

- **Peut-on préparer une fois puis traiter plusieurs éléments ?** Sept champs préparés ensemble.

- **Les initialisations, acquisitions et validations stables peuvent-elles vivre pendant tout le lot ?** Bus et état gardés pendant la vie du composant.

- **Les frontières de lot préservent-elles les interactions matérielles attendues ?** La RTC avance ensuite selon le temps émulé.

### Bloc 8 — Calculs et états redondants

- **Recalcule-t-on une valeur dont les entrées n’ont pas changé ?** Aucune conversion de temps hôte répétée par Execute.

- **Relit-on plusieurs fois les mêmes registres, propriétés ou configurations ?** initialTime est une valeur capturée par la machine.

- **Maintient-on plusieurs copies d’une information sans nécessité ?** Ste porte l’indication fonctionnelle ; ancien Rtc.Valid supprimé.

- **Les recalculs et notifications sont-ils déclenchés uniquement par les changements pertinents ?** Aucune notification de construction.

- **Les états dérivés sont-ils invalidés précisément ?** Reset/ColdReset ont leurs règles propres.

### Bloc 9 — Accès mémoire et bus

- **La RAM ordinaire emprunte-t-elle un chemin direct approprié ?** Initialisation directe du tableau RTC.

- **Les accès aux registres matériels conservent-ils leurs effets ?** Pas d’effet de registre externe pendant construction.

- **Les traductions d’adresse, masques, miroirs, alignements et tailles sont-ils corrects ?** Encodage BCD et paquet semaine/mois inchangés.

- **Les lectures ou écritures sont-elles répétées, fractionnées ou converties inutilement ?** Pas de copie de tableau.

- **Les transferts contigus peuvent-ils utiliser les opérations par blocs existantes ?** Spans sur le tableau final.

### Bloc 10 — Copies, conversions et allocations

- **Existe-t-il des copies de buffers ou d’état évitables ?** Aucune copie d’état.

- **Les conversions de types, formats ou boutismes sont-elles répétées ?** Conversion BCD une fois par champ.

- **Des tableaux, listes, delegates ou objets sont-ils créés dans les chemins fréquents ?** État et tableaux créés une fois ; aucune allocation par accès ultérieur ici.

- **Les capacités et buffers sont-ils réutilisés correctement ?** Les services réutilisent l’état.

- **Un résultat peut-il être écrit directement dans sa destination finale ?** Oui, écriture directe dans Data.

### Bloc 11 — Caches et réutilisation

- **Les clés représentent-elles toutes les conditions nécessaires, sans variations artificielles ?** Pas de cache.

- **Recherche-t-on les données ou traductions existantes avant de les reconstruire ?** Les mêmes état et bus sont réutilisés.

- **Des entrées identiques ou des régions recouvrantes dupliquent-elles le stockage ?** Pas de stockage du temps hôte en doublon.

- **Les invalidations sont-elles trop larges ou trop fréquentes ?** Pas d’invalidation.

- **Les évictions provoquent-elles un cycle de reconstruction du travail encore utile ?** Pas d’éviction.

- **Les index correspondent-ils aux éléments réellement disponibles ?** Indices nommés correspondant à RtcDataLength sept.

### Bloc 12 — Files, FIFO et saturation

- **Capacités, occupation, producteurs et consommateurs sont-ils cohérents ?** Latch pending et captures de ports sont possédés par l’état.

- **Une saturation entraîne-t-elle une perte silencieuse, un écrasement ou une boucle ?** Pas de file créée par le constructeur.

- **Les données consommées sont-elles retirées exactement une fois ?** Consommation gérée par les services.

- **Les données en attente conservent-elles leur ordre et leur durée de vie ?** État initial inactif.

- **Les traitements reprennent-ils correctement après saturation, annulation ou interruption ?** Reset annule les commandes et captures suivant le protocole.

### Bloc 13 — Temps émulé et ordonnancement

- **Les cycles sont-ils comptés une seule fois, sans oubli ni double débit ?** Pas de cycle débité à construction.

- **Les reliquats et dépassements sont-ils conservés correctement ?** Reliquat RTC initial zéro.

- **Recalcule-t-on inutilement les prochaines échéances ?** Pas d’échéance installée par ce constructeur.

- **Des barrières logicielles imposent-elles des sorties ou attentes évitables ?** Pas d’attente.

- **Les événements sont-ils délivrés au bon moment et dans le bon ordre ?** Initialisation avant les premiers accès de la machine.

- **La taille d’un bloc est-elle artificiellement confondue avec un quantum indivisible ?** Pas de quantum imposé.

### Bloc 14 — Synchronisation et propriété

- **Chaque état mutable appartient-il à la bonne instance ?** État distinct par instance ; bus emprunté.

- **Les puces restent-elles sur le thread machine dans le mode retenu ?** La machine possède l’exécution.

- **Y a-t-il des verrous, opérations atomiques ou attentes inutiles sur des données exclusivement locales ?** Aucun verrou.

- **Des ressources sont-elles acquises et libérées à répétition sans changement de propriétaire ?** Le bus et les périphériques externes ne sont pas détruits par SMPC.

- **Les échanges entre threads ont-ils une publication et une consommation clairement définies ?** Pas de worker ni de publication interthread.

### Bloc 15 — Dépendances et possibilités de traitement groupé

- **Quelles opérations dépendent réellement du résultat précédent ?** Bus valide avant usage ; calendrier avant publication d’instance.

- **Quelles opérations indépendantes sont inutilement sérialisées ?** Aucune opération indépendante bloquée.

- **Peut-on regrouper ou vectoriser certains calculs sans changer leurs résultats ?** Pas de SIMD utile pour sept champs.

- **Peut-on différer une publication jusqu’à sa consommation effective ?** Instance retournée après initialisation.

- **Les changements préservent-ils les arrondis, saturations, débordements et effets matériels ?** Nommage seul des indices/bases ; mêmes valeurs et mêmes opérations.

### Bloc 16 — Contrats des helpers et du dynarec

- **Les lectures, écritures et effets déclarés correspondent-ils au traitement réel ?** Construction sans effet de commande ni signal externe.

- **Des effets trop larges détruisent-ils inutilement les valeurs conservées ?** Aucun état emprunté modifié.

- **Les continuations et sorties reprennent-elles au bon endroit, sans refaire un effet déjà appliqué ?** Pas de continuation pendant construction.

- **Les changements de contexte provoquent-ils des sorties nécessaires ou artificielles ?** Pas de contexte natif.

- **Des replis interprétés subsistent-ils pour compenser une limite logicielle évitable ?** Pas de dynarec lié à ce point d’entrée.

### Bloc 17 — Cycle de vie et ressources

- **Initialisation, reset, restauration et arrêt rétablissent-ils des états cohérents ?** Construction initialise ; reset conserve la RTC ; ColdReset installe sa base dédiée.

- **Les abonnements, handles, mappings et buffers sont-ils libérés exactement une fois ?** Aucun handle externe possédé.

- **Des caches sont-ils vidés alors que leur contenu reste valide ?** Pas de cache vidé ici.

- **Un reset partiel détruit-il inutilement des ressources coûteuses ?** État géré conservé, remplacé seulement lors de restauration.

- **Une ancienne référence peut-elle survivre à une reconfiguration ?** Bus reste le raccordement de cette instance.

### Bloc 18 — Erreurs et diagnostics

- **Les exceptions sont-elles utilisées comme contrôle de flux fréquent ?** ArgumentNullException pour contrat de construction invalide.

- **Les erreurs sont-elles avalées, transformées en succès ou masquées par un repli ?** Aucun repli de région ou de date ajouté.

- **Les journaux construisent-ils des chaînes ou parcourent-ils des données dans le chemin courant ?** Aucun journal.

- **Les contrôles identiques sont-ils répétés à plusieurs couches sans changement intermédiaire ?** DateTime valide fourni par la machine ; encodage local.

- **Les validations nécessaires sont-elles placées au bon niveau ?** Choix de la source du temps hors de la puce.

### Bloc 19 — Cohérence après réorganisation

- **Tous les appelants, namespaces, références et projets suivent-ils les déplacements ?** Constantes et usages du constructeur adaptés ensemble.

- **Les anciens chemins et doublons sont-ils effectivement retirés ?** Valeurs numériques ciblées retirées du constructeur.

- **Les contrats publics restent-ils cohérents et limités au nécessaire ?** API constructeur inchangée, état privé.

- **La documentation décrit-elle le fonctionnement conservé ?** Initialisation et propriétaires décrits ; aucun test ou build exécuté.

## Fichier : Services/Clock/Smpc.Clock.cs

### Bloc 1 — Responsabilité et emplacement

- **Le fichier représente-t-il une responsabilité clairement définie ?** Oui : état et signaux du changement de dot clock.

- **Appartient-il à la machine, à une puce, à un module intégré ou à un service commun ?** À SMPC ; application des fréquences et resets aux composants dans la machine.

- **Contient-il des comportements propres à d’autres machines qui devraient être séparés ?** Non.

- **Respecte-t-il les API publiques et le sens des dépendances ?** SMPC appelle ISmpcBus, pas les puces vidéo/son concrètes.

### Bloc 2 — Utilité réelle

- **Le fichier et ses méthodes sont-ils effectivement utilisés ?** Dispatch de commandes et BIOS HLE Saturn utilisent les deux entrées publiques.

- **Existe-t-il une ancienne implémentation, un chemin abandonné ou une fonctionnalité dupliquée ?** Pas de chemin mort.

- **Certains paramètres, champs, résultats ou calculs ne servent-ils plus ?** Le booléen distingue les deux modes ; les champs modifiés sont publiés dans le statut.

- **Les variantes et conditions de compilation ont-elles encore un consommateur ?** Pas de condition de compilation.

### Bloc 3 — Découpage et nommage

- **Le nom décrit-il précisément le contenu ?** Oui.

- **Les méthodes regroupées travaillent-elles sur la même responsabilité ?** Les deux commandes partagent ChangeClock.

- **Certains fichiers fragmentent-ils artificiellement une seule opération ?** Deux entrées nommées pour deux commandes publiques, un seul traitement booléen commun.

- **Les namespaces, noms de types et visibilité correspondent-ils à leur propriétaire ?** Entrées publiques utilisées par le BIOS ; mécanisme privé.

- **Les fichiers sont-ils rangés dans les dossiers correspondant à leur responsabilité ?** Services/Clock convient.

- **Les textes et valeurs en brut sont-ils isolés dans des ressources ou des constantes ?** Valeurs booléennes et bits d’état ; pas de fréquence arbitraire dans le service.

- **Les traductions sont-elles existantes pour tous les textes visibles par l’utilisateur ainsi que pour les messages d’erreur et de log ?** Aucun texte.

### Bloc 4 — Parcours complet des appels

- **Qui appelle cette méthode, combien de fois et pour quelle quantité de travail ?** Une fois à la fin de commande ou via le BIOS HLE ; bus applique le montage Saturn.

- **Traverse-t-on des wrappers, interfaces, delegates ou conversions successifs sans nécessité ?** Wrappers publics donnent les deux noms de commande ; corps commun évite la duplication.

- **Une opération est-elle envoyée au mauvais composant, puis reroutée ?** Machine réinitialise vidéo/SCU/SCSP et modifie son timing.

- **Plusieurs chemins réalisent-ils la même opération différemment ?** Commandes natives et BIOS HLE passent par la même API SMPC.

- **Les callbacks provoquent-ils des retours ou des appels réentrants inattendus ?** Bus Saturn ne réinitialise pas SMPC dans RequestClockChange ; NMI vient ensuite.

### Bloc 5 — Méthodes et traitements

- **Les préconditions et effets sont-ils clairement identifiables ?** État de slave, son et dot select mis à jour avant signal machine puis NMI.

- **Plusieurs méthodes ne font-elles que transmettre les mêmes arguments ?** Les entrées publiques sélectionnent un mode utilisé par leurs appelants.

- **Peut-on fusionner un enchaînement toujours exécuté ensemble ?** Corps commun déjà fusionné.

- **À l’inverse, un traitement fréquent embarque-t-il des cas rares qui devraient être isolés ?** Pas de cas rare.

- **Les valeurs retournées évitent-elles de refaire une recherche ou un calcul ?** Pas de recherche répétée.

### Bloc 6 — Boucles et progression

- **Chaque boucle produit-elle une progression utile ?** Aucune boucle dans la puce.

- **Recommence-t-elle un parcours déjà effectué ?** Pas de parcours ajouté.

- **Contient-elle des recherches imbriquées, scans complets ou recalculs évitables ?** Pas de scan.

- **Les bornes, sorties, reprises et compteurs sont-ils corrects ?** Booléen converti en 0/1 pour DotSelect.

- **Une liste est-elle reparcourue pour retrouver une information déjà disponible ?** Pas de liste.

### Bloc 7 — Fréquence et regroupement du travail

- **Le traitement est-il exécuté par instruction, accès mémoire, échantillon, ligne ou image ?** À chaque changement demandé.

- **Cette granularité est-elle nécessaire ?** Oui.

- **Peut-on préparer une fois puis traiter plusieurs éléments ?** Une opération commune pour les deux modes.

- **Les initialisations, acquisitions et validations stables peuvent-elles vivre pendant tout le lot ?** Bus installé une fois.

- **Les frontières de lot préservent-elles les interactions matérielles attendues ?** Timing machine appliqué avant NMI.

### Bloc 8 — Calculs et états redondants

- **Recalcule-t-on une valeur dont les entrées n’ont pas changé ?** Pas de recalcul cyclique.

- **Relit-on plusieurs fois les mêmes registres, propriétés ou configurations ?** Pas de lecture externe.

- **Maintient-on plusieurs copies d’une information sans nécessité ?** DotSelect conserve le mode nécessaire à INTBACK.

- **Les recalculs et notifications sont-ils déclenchés uniquement par les changements pertinents ?** Signaux émis sur la demande ; pas d’optimisation supprimant un changement identique et ses resets.

- **Les états dérivés sont-ils invalidés précisément ?** Aucun cache local.

### Bloc 9 — Accès mémoire et bus

- **La RAM ordinaire emprunte-t-elle un chemin direct approprié ?** Pas d’accès payload.

- **Les accès aux registres matériels conservent-ils leurs effets ?** État observable et signaux conservés.

- **Les traductions d’adresse, masques, miroirs, alignements et tailles sont-ils corrects ?** Choix 320/352 explicite ; fréquence dépend de la machine.

- **Les lectures ou écritures sont-elles répétées, fractionnées ou converties inutilement ?** Pas de lecture/écriture média.

- **Les transferts contigus peuvent-ils utiliser les opérations par blocs existantes ?** Pas de transfert par blocs.

### Bloc 10 — Copies, conversions et allocations

- **Existe-t-il des copies de buffers ou d’état évitables ?** Aucune copie.

- **Les conversions de types, formats ou boutismes sont-elles répétées ?** Conversion bool vers byte seulement.

- **Des tableaux, listes, delegates ou objets sont-ils créés dans les chemins fréquents ?** Aucune allocation de tas par le service.

- **Les capacités et buffers sont-ils réutilisés correctement ?** Pas de buffer.

- **Un résultat peut-il être écrit directement dans sa destination finale ?** État écrit directement.

### Bloc 11 — Caches et réutilisation

- **Les clés représentent-elles toutes les conditions nécessaires, sans variations artificielles ?** Pas de cache.

- **Recherche-t-on les données ou traductions existantes avant de les reconstruire ?** Les mêmes raccordements sont réutilisés.

- **Des entrées identiques ou des régions recouvrantes dupliquent-elles le stockage ?** Pas de seconde politique de fréquence dans Chips.

- **Les invalidations sont-elles trop larges ou trop fréquentes ?** Pas d’invalidation locale.

- **Les évictions provoquent-elles un cycle de reconstruction du travail encore utile ?** Pas d’éviction.

- **Les index correspondent-ils aux éléments réellement disponibles ?** Pas d’index mémoire.

### Bloc 12 — Files, FIFO et saturation

- **Capacités, occupation, producteurs et consommateurs sont-ils cohérents ?** Pas de FIFO.

- **Une saturation entraîne-t-elle une perte silencieuse, un écrasement ou une boucle ?** Pas de saturation.

- **Les données consommées sont-elles retirées exactement une fois ?** Pas de donnée consommée.

- **Les données en attente conservent-elles leur ordre et leur durée de vie ?** Ordre signal clock puis NMI conservé.

- **Les traitements reprennent-ils correctement après saturation, annulation ou interruption ?** Reset de commande reste sous responsabilité du service de contrôle.

### Bloc 13 — Temps émulé et ordonnancement

- **Les cycles sont-ils comptés une seule fois, sans oubli ni double débit ?** La commande complète son délai avant l’appel ; BIOS HLE possède son propre parcours.

- **Les reliquats et dépassements sont-ils conservés correctement ?** Pas de reliquat local.

- **Recalcule-t-on inutilement les prochaines échéances ?** Timing recalculé dans la machine.

- **Des barrières logicielles imposent-elles des sorties ou attentes évitables ?** Pas d’attente de thread dans le service.

- **Les événements sont-ils délivrés au bon moment et dans le bon ordre ?** Changement de timing avant NMI.

- **La taille d’un bloc est-elle artificiellement confondue avec un quantum indivisible ?** Pas de quantum imposé.

### Bloc 14 — Synchronisation et propriété

- **Chaque état mutable appartient-il à la bonne instance ?** État de puce d’instance ; machine possède ses autres composants.

- **Les puces restent-elles sur le thread machine dans le mode retenu ?** Parcours machine.

- **Y a-t-il des verrous, opérations atomiques ou attentes inutiles sur des données exclusivement locales ?** Aucun verrou.

- **Des ressources sont-elles acquises et libérées à répétition sans changement de propriétaire ?** Aucune ressource externe acquise.

- **Les échanges entre threads ont-ils une publication et une consommation clairement définies ?** Pas de worker ni de publication interthread.

### Bloc 15 — Dépendances et possibilités de traitement groupé

- **Quelles opérations dépendent réellement du résultat précédent ?** Mise à jour des indicateurs avant le bus ; bus avant NMI.

- **Quelles opérations indépendantes sont inutilement sérialisées ?** Les resets du montage sont une séquence de la machine.

- **Peut-on regrouper ou vectoriser certains calculs sans changer leurs résultats ?** Pas de SIMD applicable.

- **Peut-on différer une publication jusqu’à sa consommation effective ?** État et signaux doivent être visibles à cette transition.

- **Les changements préservent-ils les arrondis, saturations, débordements et effets matériels ?** Aucun ordre ni signal changé.

### Bloc 16 — Contrats des helpers et du dynarec

- **Les lectures, écritures et effets déclarés correspondent-ils au traitement réel ?** Effets explicites sur les indicateurs et signaux matériels.

- **Des effets trop larges détruisent-ils inutilement les valeurs conservées ?** Pas d’invalidation native ajoutée.

- **Les continuations et sorties reprennent-elles au bon endroit, sans refaire un effet déjà appliqué ?** Même effet commun, exécuté une fois par appel.

- **Les changements de contexte provoquent-ils des sorties nécessaires ou artificielles ?** Pas de contexte natif.

- **Des replis interprétés subsistent-ils pour compenser une limite logicielle évitable ?** Pas de dynarec lié à ce service.

### Bloc 17 — Cycle de vie et ressources

- **Initialisation, reset, restauration et arrêt rétablissent-ils des états cohérents ?** DotSelect sauvegardé ; reset/quick load ont leurs points d’entrée séparés.

- **Les abonnements, handles, mappings et buffers sont-ils libérés exactement une fois ?** Aucun handle.

- **Des caches sont-ils vidés alors que leur contenu reste valide ?** Pas de cache vidé ici.

- **Un reset partiel détruit-il inutilement des ressources coûteuses ?** Aucune allocation.

- **Une ancienne référence peut-elle survivre à une reconfiguration ?** Le bus emprunté reste celui de l’instance.

### Bloc 18 — Erreurs et diagnostics

- **Les exceptions sont-elles utilisées comme contrôle de flux fréquent ?** Pas d’exception comme contrôle normal.

- **Les erreurs sont-elles avalées, transformées en succès ou masquées par un repli ?** Aucun fallback de fréquence dans SMPC.

- **Les journaux construisent-ils des chaînes ou parcourent-ils des données dans le chemin courant ?** Aucun journal.

- **Les contrôles identiques sont-ils répétés à plusieurs couches sans changement intermédiaire ?** Mode booléen borné ; choix de région/fréquences dans Saturn.Machine.

- **Les validations nécessaires sont-elles placées au bon niveau ?** Politique de timing du montage hors de Chips.

### Bloc 19 — Cohérence après réorganisation

- **Tous les appelants, namespaces, références et projets suivent-ils les déplacements ?** Aucun déplacement effectué.

- **Les anciens chemins et doublons sont-ils effectivement retirés ?** Pas de doublon créé.

- **Les contrats publics restent-ils cohérents et limités au nécessaire ?** Deux entrées publiques nécessaires au BIOS HLE, corps privé.

- **La documentation décrit-elle le fonctionnement conservé ?** Routes commandes/BIOS et propriétaires décrits ; aucun test ou build exécuté.

## Fichier : Services/Commands/Smpc.Command.Execute.cs

### Bloc 1 — Responsabilité et emplacement

- **Le fichier représente-t-il une responsabilité clairement définie ?** Oui : latch, préparation et dispatch des commandes SMPC.

- **Appartient-il à la machine, à une puce, à un module intégré ou à un service commun ?** À la puce.

- **Contient-il des comportements propres à d’autres machines qui devraient être séparés ?** Non.

- **Respecte-t-il les API publiques et le sens des dépendances ?** Effets externes via ISmpcBus, pas de puce concrète.

### Bloc 2 — Utilité réelle

- **Le fichier et ses méthodes sont-ils effectivement utilisés ?** WriteByte et StartPendingCommand appellent QueueCommand ; timing appelle ExecuteCommand.

- **Existe-t-il une ancienne implémentation, un chemin abandonné ou une fonctionnalité dupliquée ?** Pas de chemin mort.

- **Certains paramètres, champs, résultats ou calculs ne servent-ils plus ?** Code actif, publication, capture et latch ont chacun leur rôle.

- **Les variantes et conditions de compilation ont-elles encore un consommateur ?** Pas de condition de compilation.

### Bloc 3 — Découpage et nommage

- **Le nom décrit-il précisément le contenu ?** Oui.

- **Les méthodes regroupées travaillent-elles sur la même responsabilité ?** Les trois méthodes gèrent une seule chaîne de commandes.

- **Certains fichiers fragmentent-ils artificiellement une seule opération ?** Latch et dispatch regroupés ; effets spécialisés dans leurs services.

- **Les namespaces, noms de types et visibilité correspondent-ils à leur propriétaire ?** Méthodes privées.

- **Les fichiers sont-ils rangés dans les dossiers correspondant à leur responsabilité ?** Services/Commands convient.

- **Les textes et valeurs en brut sont-ils isolés dans des ressources ou des constantes ?** Correction : entrées INTBACK et masque de demande de statut nommés.

- **Les traductions sont-elles existantes pour tous les textes visibles par l’utilisateur ainsi que pour les messages d’erreur et de log ?** Aucun texte.

### Bloc 4 — Parcours complet des appels

- **Qui appelle cette méthode, combien de fois et pour quelle quantité de travail ?** Un QueueCommand par écriture ; ExecuteCommand à échéance ; pending au terme d’une commande ou transaction.

- **Traverse-t-on des wrappers, interfaces, delegates ou conversions successifs sans nécessité ?** Dispatch direct puis bus, séparation de propriétaires.

- **Une opération est-elle envoyée au mauvais composant, puis reroutée ?** La machine réalise les routes CPU/CD/clock/reset.

- **Plusieurs chemins réalisent-ils la même opération différemment ?** Un corps de préparation commun ; switch des effets.

- **Les callbacks provoquent-ils des retours ou des appels réentrants inattendus ?** Génération capturée avant effet puis comparée : reset synchrone empêche de poursuivre une ancienne commande.

### Bloc 5 — Méthodes et traitements

- **Les préconditions et effets sont-ils clairement identifiables ?** Busy/INTBACK non idle stocke seulement le dernier code pending ; sinon capture de sept entrées et armement.

- **Plusieurs méthodes ne font-elles que transmettre les mêmes arguments ?** Pas de simple transmission.

- **Peut-on fusionner un enchaînement toujours exécuté ensemble ?** Préparation commune déjà réunie.

- **À l’inverse, un traitement fréquent embarque-t-il des cas rares qui devraient être isolés ?** INTBACK reçoit son état initial distinct.

- **Les valeurs retournées évitent-elles de refaire une recherche ou un calcul ?** Capture conservée plutôt que relecture des entrées pendant l’exécution.

### Bloc 6 — Boucles et progression

- **Chaque boucle produit-elle une progression utile ?** Pas de boucle locale ; le timing consomme le budget par commandes.

- **Recommence-t-elle un parcours déjà effectué ?** Pas de scan.

- **Contient-elle des recherches imbriquées, scans complets ou recalculs évitables ?** Pas de recherche imbriquée.

- **Les bornes, sorties, reprises et compteurs sont-ils corrects ?** Capture de sept octets dans le tableau prévu ; champs INTBACK bornés par masques.

- **Une liste est-elle reparcourue pour retrouver une information déjà disponible ?** Pas de liste.

### Bloc 7 — Fréquence et regroupement du travail

- **Le traitement est-il exécuté par instruction, accès mémoire, échantillon, ligne ou image ?** Par commande, pas par instruction CPU.

- **Cette granularité est-elle nécessaire ?** Oui.

- **Peut-on préparer une fois puis traiter plusieurs éléments ?** Entrées capturées en bloc.

- **Les initialisations, acquisitions et validations stables peuvent-elles vivre pendant tout le lot ?** Capture et code actif restent jusqu’à fin.

- **Les frontières de lot préservent-elles les interactions matérielles attendues ?** Une commande pending ne remplace pas l’effet déjà actif.

### Bloc 8 — Calculs et états redondants

- **Recalcule-t-on une valeur dont les entrées n’ont pas changé ?** Pas de redécodage par tick.

- **Relit-on plusieurs fois les mêmes registres, propriétés ou configurations ?** Entrées lues depuis leur capture.

- **Maintient-on plusieurs copies d’une information sans nécessité ?** Code de registre, code actif et pending correspondent à des moments différents.

- **Les recalculs et notifications sont-ils déclenchés uniquement par les changements pertinents ?** Effets seulement à l’échéance.

- **Les états dérivés sont-ils invalidés précisément ?** Reset annule active/pending ; génération bloque les suites périmées.

### Bloc 9 — Accès mémoire et bus

- **La RAM ordinaire emprunte-t-elle un chemin direct approprié ?** Copie directe du petit bloc d’entrées.

- **Les accès aux registres matériels conservent-ils leurs effets ?** StatusFlag et commande publiée restent sous le service de timing.

- **Les traductions d’adresse, masques, miroirs, alignements et tailles sont-ils corrects ?** Indices INTBACK nommés, codes byte.

- **Les lectures ou écritures sont-elles répétées, fractionnées ou converties inutilement ?** Une capture à l’armement.

- **Les transferts contigus peuvent-ils utiliser les opérations par blocs existantes ?** CopyTo existant.

### Bloc 10 — Copies, conversions et allocations

- **Existe-t-il des copies de buffers ou d’état évitables ?** Capture nécessaire pour isoler les paramètres de la commande.

- **Les conversions de types, formats ou boutismes sont-elles répétées ?** Conversion byte/enum de même représentation.

- **Des tableaux, listes, delegates ou objets sont-ils créés dans les chemins fréquents ?** Aucune allocation de tas par commande.

- **Les capacités et buffers sont-ils réutilisés correctement ?** Tableaux réutilisés.

- **Un résultat peut-il être écrit directement dans sa destination finale ?** Capture écrite dans CommandInputs.

### Bloc 11 — Caches et réutilisation

- **Les clés représentent-elles toutes les conditions nécessaires, sans variations artificielles ?** Pas de cache.

- **Recherche-t-on les données ou traductions existantes avant de les reconstruire ?** Les entrées capturées sont réutilisées.

- **Des entrées identiques ou des régions recouvrantes dupliquent-elles le stockage ?** Pas de table supplémentaire.

- **Les invalidations sont-elles trop larges ou trop fréquentes ?** Fin/reset retire l’activation, pas le tableau.

- **Les évictions provoquent-elles un cycle de reconstruction du travail encore utile ?** Pas d’éviction.

- **Les index correspondent-ils aux éléments réellement disponibles ?** Indices dans les sept entrées.

### Bloc 12 — Files, FIFO et saturation

- **Capacités, occupation, producteurs et consommateurs sont-ils cohérents ?** Un latch pending, pas une file illimitée.

- **Une saturation entraîne-t-elle une perte silencieuse, un écrasement ou une boucle ?** Une nouvelle écriture remplace le code pending selon le comportement existant.

- **Les données consommées sont-elles retirées exactement une fois ?** Le bit HasPendingCommand est retiré avant réarmement.

- **Les données en attente conservent-elles leur ordre et leur durée de vie ?** Active avant pending ; paramètres capturés au démarrage effectif, comportement conservé.

- **Les traitements reprennent-ils correctement après saturation, annulation ou interruption ?** Correction liée : INTBACK sans réponse réarme aussi le latch avant retour, sans attendre la consommation du budget restant.

### Bloc 13 — Temps émulé et ordonnancement

- **Les cycles sont-ils comptés une seule fois, sans oubli ni double débit ?** SetTiming arme le lead ; ExecuteCommand arrive à la fin.

- **Les reliquats et dépassements sont-ils conservés correctement ?** Budget restant conservé par le scheduler.

- **Recalcule-t-on inutilement les prochaines échéances ?** Une durée par armement.

- **Des barrières logicielles imposent-elles des sorties ou attentes évitables ?** Pas d’attente.

- **Les événements sont-ils délivrés au bon moment et dans le bon ordre ?** Effet avant désactivation et prochain latch ; reset prime par génération.

- **La taille d’un bloc est-elle artificiellement confondue avec un quantum indivisible ?** Commande non traitée comme bloc hôte indivisible.

### Bloc 14 — Synchronisation et propriété

- **Chaque état mutable appartient-il à la bonne instance ?** État d’instance.

- **Les puces restent-elles sur le thread machine dans le mode retenu ?** Appels sur le parcours machine.

- **Y a-t-il des verrous, opérations atomiques ou attentes inutiles sur des données exclusivement locales ?** Aucun verrou.

- **Des ressources sont-elles acquises et libérées à répétition sans changement de propriétaire ?** Bus emprunté.

- **Les échanges entre threads ont-ils une publication et une consommation clairement définies ?** Pas de worker ni de publication interthread.

### Bloc 15 — Dépendances et possibilités de traitement groupé

- **Quelles opérations dépendent réellement du résultat précédent ?** Capture avant exécution ; effet avant fin ; fin avant prochain latch.

- **Quelles opérations indépendantes sont inutilement sérialisées ?** Aucune sérialisation indépendante inutile.

- **Peut-on regrouper ou vectoriser certains calculs sans changer leurs résultats ?** Copie groupée des entrées.

- **Peut-on différer une publication jusqu’à sa consommation effective ?** Les effets doivent être visibles à l’échéance.

- **Les changements préservent-ils les arrondis, saturations, débordements et effets matériels ?** Codes, capture et latch conservés ; corrections de reprise sans nouvelle IRQ.

### Bloc 16 — Contrats des helpers et du dynarec

- **Les lectures, écritures et effets déclarés correspondent-ils au traitement réel ?** Switch correspond aux effets déclarés ; INTBACK garde son protocole spécialisé.

- **Des effets trop larges détruisent-ils inutilement les valeurs conservées ?** Reset ne laisse pas une ancienne commande réarmer du travail.

- **Les continuations et sorties reprennent-elles au bon endroit, sans refaire un effet déjà appliqué ?** Pending démarre une fois après retrait de son bit ; aucun effet actif rejoué.

- **Les changements de contexte provoquent-ils des sorties nécessaires ou artificielles ?** Pas de contexte natif.

- **Des replis interprétés subsistent-ils pour compenser une limite logicielle évitable ?** Pas de dynarec lié à ce contrôleur.

### Bloc 17 — Cycle de vie et ressources

- **Initialisation, reset, restauration et arrêt rétablissent-ils des états cohérents ?** Reset efface active/pending ; contexte conserve la progression utile.

- **Les abonnements, handles, mappings et buffers sont-ils libérés exactement une fois ?** Aucun handle.

- **Des caches sont-ils vidés alors que leur contenu reste valide ?** Pas de cache vidé.

- **Un reset partiel détruit-il inutilement des ressources coûteuses ?** Tableaux conservés.

- **Une ancienne référence peut-elle survivre à une reconfiguration ?** Pas de référence de média.

### Bloc 18 — Erreurs et diagnostics

- **Les exceptions sont-elles utilisées comme contrôle de flux fréquent ?** Pas d’exception comme contrôle normal.

- **Les erreurs sont-elles avalées, transformées en succès ou masquées par un repli ?** Aucune commande en attente abandonnée par la branche INTBACK sans réponse après correction.

- **Les journaux construisent-ils des chaînes ou parcourent-ils des données dans le chemin courant ?** Aucun journal.

- **Les contrôles identiques sont-ils répétés à plusieurs couches sans changement intermédiaire ?** Bus non nul à construction ; conditions de reprise dans StartPendingCommand.

- **Les validations nécessaires sont-elles placées au bon niveau ?** Protocole dans la puce, montage dans la machine.

### Bloc 19 — Cohérence après réorganisation

- **Tous les appelants, namespaces, références et projets suivent-ils les déplacements ?** Consommateurs des indices adaptés ; branche de fin INTBACK corrigée.

- **Les anciens chemins et doublons sont-ils effectivement retirés ?** Pas de second latch ou scheduler ajouté.

- **Les contrats publics restent-ils cohérents et limités au nécessaire ?** Helpers privés.

- **La documentation décrit-elle le fonctionnement conservé ?** Reprise INTBACK sans réponse, latch et génération décrits ; aucun test ou build exécuté.

## Fichier : Services/Commands/Smpc.Command.Intback.cs

### Bloc 1 — Responsabilité et emplacement

- **Le fichier représente-t-il une responsabilité clairement définie ?** Oui : réponse de statut et progression de transaction INTBACK.

- **Appartient-il à la machine, à une puce, à un module intégré ou à un service commun ?** À SMPC.

- **Contient-il des comportements propres à d’autres machines qui devraient être séparés ?** Non.

- **Respecte-t-il les API publiques et le sens des dépendances ?** Signaux via ISmpcBus ; mécanisme de fin désormais privé.

### Bloc 2 — Utilité réelle

- **Le fichier et ses méthodes sont-ils effectivement utilisés ?** Dispatch, registres de continuation et timing utilisent ces méthodes.

- **Existe-t-il une ancienne implémentation, un chemin abandonné ou une fonctionnalité dupliquée ?** Pas de chemin mort.

- **Certains paramètres, champs, résultats ou calculs ne servent-ils plus ?** Champs actifs servent aux réponses et continuations ; deux anciens drapeaux inutiles déjà retirés.

- **Les variantes et conditions de compilation ont-elles encore un consommateur ?** Pas de condition de compilation.

### Bloc 3 — Découpage et nommage

- **Le nom décrit-il précisément le contenu ?** Oui.

- **Les méthodes regroupées travaillent-elles sur la même responsabilité ?** Réponse, continuation et interruption du même protocole.

- **Certains fichiers fragmentent-ils artificiellement une seule opération ?** Méthodes réunies, collecte périphérique spécialisée dans son service.

- **Les namespaces, noms de types et visibilité correspondent-ils à leur propriétaire ?** Correction : EndIntback privée, aucun appel extérieur ; autres méthodes privées.

- **Les fichiers sont-ils rangés dans les dossiers correspondant à leur responsabilité ?** Services/Commands convient.

- **Les textes et valeurs en brut sont-ils isolés dans des ressources ou des constantes ?** Indices et décalages de statut nommés ; entrées INTBACK nommées.

- **Les traductions sont-elles existantes pour tous les textes visibles par l’utilisateur ainsi que pour les messages d’erreur et de log ?** Aucun texte.

### Bloc 4 — Parcours complet des appels

- **Qui appelle cette méthode, combien de fois et pour quelle quantité de travail ?** Dispatch à échéance, Continue après écriture d’entrée, End sur break ou timeout.

- **Traverse-t-on des wrappers, interfaces, delegates ou conversions successifs sans nécessité ?** Accès directs aux sorties ; bus pour IRQ.

- **Une opération est-elle envoyée au mauvais composant, puis reroutée ?** Aucun accès concret à une autre puce.

- **Plusieurs chemins réalisent-ils la même opération différemment ?** Statut et paquets périphériques convergent vers publication de fin et IRQ.

- **Les callbacks provoquent-ils des retours ou des appels réentrants inattendus ?** Génération comparée après IRQ : reset synchrone empêche de démarrer un ancien latch.

### Bloc 5 — Méthodes et traitements

- **Les préconditions et effets sont-ils clairement identifiables ?** Réponse selon phase ; état mis à jour avant notification ; continuation seulement WaitingForContinue.

- **Plusieurs méthodes ne font-elles que transmettre les mêmes arguments ?** Pas de simple transmission.

- **Peut-on fusionner un enchaînement toujours exécuté ensemble ?** La publication commune suit les deux réponses ; cas sans réponse garde l’absence d’IRQ.

- **À l’inverse, un traitement fréquent embarque-t-il des cas rares qui devraient être isolés ?** Cas sans réponse isolé avant notification.

- **Les valeurs retournées évitent-elles de refaire une recherche ou un calcul ?** Phases et captures conservées pour éviter de refaire la collecte.

### Bloc 6 — Boucles et progression

- **Chaque boucle produit-elle une progression utile ?** Copie SMEM de quatre octets bornée.

- **Recommence-t-elle un parcours déjà effectué ?** Pas de scan.

- **Contient-elle des recherches imbriquées, scans complets ou recalculs évitables ?** Pas de recherche imbriquée.

- **Les bornes, sorties, reprises et compteurs sont-ils corrects ?** Zones de sortie et RTC bornées ; progression de phase explicite.

- **Une liste est-elle reparcourue pour retrouver une information déjà disponible ?** Pas de liste.

### Bloc 7 — Fréquence et regroupement du travail

- **Le traitement est-il exécuté par instruction, accès mémoire, échantillon, ligne ou image ?** Une réponse par étape INTBACK.

- **Cette granularité est-elle nécessaire ?** Oui.

- **Peut-on préparer une fois puis traiter plusieurs éléments ?** RTC copiée en bloc ; SMEM courte copie.

- **Les initialisations, acquisitions et validations stables peuvent-elles vivre pendant tout le lot ?** Captures de ports conservées entre paquets.

- **Les frontières de lot préservent-elles les interactions matérielles attendues ?** Premier transfert attend son événement vidéo ; suivants continuent la capture.

### Bloc 8 — Calculs et états redondants

- **Recalcule-t-on une valeur dont les entrées n’ont pas changé ?** Pas de relecture de temps hôte.

- **Relit-on plusieurs fois les mêmes registres, propriétés ou configurations ?** Span de sortie capturé pour le statut.

- **Maintient-on plusieurs copies d’une information sans nécessité ?** IntbackPhase seul état fonctionnel après suppression du drapeau Intback inutilisé.

- **Les recalculs et notifications sont-ils déclenchés uniquement par les changements pertinents ?** IRQ une fois par réponse produite.

- **Les états dérivés sont-ils invalidés précisément ?** EndIntback retire phase active et attente ; reset retire aussi les captures.

### Bloc 9 — Accès mémoire et bus

- **La RAM ordinaire emprunte-t-elle un chemin direct approprié ?** Écriture directe dans Output.

- **Les accès aux registres matériels conservent-ils leurs effets ?** StatusFlag reflète attente ou fin ; pas d’IRQ pour absence de réponse.

- **Les traductions d’adresse, masques, miroirs, alignements et tailles sont-ils corrects ?** Indices, masques et shifts nommés, valeurs conservées.

- **Les lectures ou écritures sont-elles répétées, fractionnées ou converties inutilement ?** Copies nécessaires à la réponse, pas de tableau intermédiaire.

- **Les transferts contigus peuvent-ils utiliser les opérations par blocs existantes ?** RTC utilise CopyTo.

### Bloc 10 — Copies, conversions et allocations

- **Existe-t-il des copies de buffers ou d’état évitables ?** Aucune copie de tout l’état.

- **Les conversions de types, formats ou boutismes sont-elles répétées ?** Assemblage binaire du statut, pas de conversion textuelle.

- **Des tableaux, listes, delegates ou objets sont-ils créés dans les chemins fréquents ?** Aucune allocation de tas par réponse.

- **Les capacités et buffers sont-ils réutilisés correctement ?** Output et captures réutilisés.

- **Un résultat peut-il être écrit directement dans sa destination finale ?** Oui, destinations finales.

### Bloc 11 — Caches et réutilisation

- **Les clés représentent-elles toutes les conditions nécessaires, sans variations artificielles ?** Capture par transaction.

- **Recherche-t-on les données ou traductions existantes avant de les reconstruire ?** Les continuations réutilisent les ports capturés.

- **Des entrées identiques ou des régions recouvrantes dupliquent-elles le stockage ?** Pas de deuxième capture tant que la transaction continue.

- **Les invalidations sont-elles trop larges ou trop fréquentes ?** Nouvelle commande réinitialise le latch périphérique.

- **Les évictions provoquent-elles un cycle de reconstruction du travail encore utile ?** Pas d’éviction.

- **Les index correspondent-ils aux éléments réellement disponibles ?** Offsets gérés par CopyPeripheral.

### Bloc 12 — Files, FIFO et saturation

- **Capacités, occupation, producteurs et consommateurs sont-ils cohérents ?** Une réponse présentée à la fois ; attente de continuation si nécessaire.

- **Une saturation entraîne-t-elle une perte silencieuse, un écrasement ou une boucle ?** Pas de queue de réponses sans borne.

- **Les données consommées sont-elles retirées exactement une fois ?** Paquet consommé via l’offset du service périphérique.

- **Les données en attente conservent-elles leur ordre et leur durée de vie ?** Ordre statut puis périphériques conservé.

- **Les traitements reprennent-ils correctement après saturation, annulation ou interruption ?** Correction : cas sans réponse appelle StartPendingCommand ; timeout/break repris par le scheduler corrigé.

### Bloc 13 — Temps émulé et ordonnancement

- **Les cycles sont-ils comptés une seule fois, sans oubli ni double débit ?** Execute programme et consomme les durées ; cette méthode publie l’étape atteinte.

- **Les reliquats et dépassements sont-ils conservés correctement ?** Budget restant conservé pour le latch suivant.

- **Recalcule-t-on inutilement les prochaines échéances ?** Continue réarme le timing pour la prochaine réponse.

- **Des barrières logicielles imposent-elles des sorties ou attentes évitables ?** Pas d’attente de thread.

- **Les événements sont-ils délivrés au bon moment et dans le bon ordre ?** État de fin avant IRQ ; génération avant reprise pending.

- **La taille d’un bloc est-elle artificiellement confondue avec un quantum indivisible ?** Transaction divisible en étapes.

### Bloc 14 — Synchronisation et propriété

- **Chaque état mutable appartient-il à la bonne instance ?** État d’instance.

- **Les puces restent-elles sur le thread machine dans le mode retenu ?** Parcours machine.

- **Y a-t-il des verrous, opérations atomiques ou attentes inutiles sur des données exclusivement locales ?** Aucun verrou.

- **Des ressources sont-elles acquises et libérées à répétition sans changement de propriétaire ?** Bus emprunté.

- **Les échanges entre threads ont-ils une publication et une consommation clairement définies ?** Pas de publication interthread.

### Bloc 15 — Dépendances et possibilités de traitement groupé

- **Quelles opérations dépendent réellement du résultat précédent ?** Statut avant notification ; phase avant continuation.

- **Quelles opérations indépendantes sont inutilement sérialisées ?** Pas d’opération indépendante bloquée.

- **Peut-on regrouper ou vectoriser certains calculs sans changer leurs résultats ?** Copies de bloc existantes.

- **Peut-on différer une publication jusqu’à sa consommation effective ?** IRQ et statut doivent être visibles ensemble.

- **Les changements préservent-ils les arrondis, saturations, débordements et effets matériels ?** Aucune IRQ ajoutée au cas sans réponse ; seules sa reprise et l’encapsulation changent.

### Bloc 16 — Contrats des helpers et du dynarec

- **Les lectures, écritures et effets déclarés correspondent-ils au traitement réel ?** Réponse, signal IRQ et transitions de protocole explicites.

- **Des effets trop larges détruisent-ils inutilement les valeurs conservées ?** Reset en callback ne laisse pas de suite périmée.

- **Les continuations et sorties reprennent-elles au bon endroit, sans refaire un effet déjà appliqué ?** Paquets suivants reprennent les offsets ; pas de seconde capture injustifiée.

- **Les changements de contexte provoquent-ils des sorties nécessaires ou artificielles ?** Pas de contexte natif.

- **Des replis interprétés subsistent-ils pour compenser une limite logicielle évitable ?** Pas de dynarec lié à ce protocole.

### Bloc 17 — Cycle de vie et ressources

- **Initialisation, reset, restauration et arrêt rétablissent-ils des états cohérents ?** Reset/EndIntback retirent les états actifs ; contexte conserve la reprise utile.

- **Les abonnements, handles, mappings et buffers sont-ils libérés exactement une fois ?** Aucun handle.

- **Des caches sont-ils vidés alors que leur contenu reste valide ?** Les captures vivent jusqu’à la fin de protocole ou remplacement.

- **Un reset partiel détruit-il inutilement des ressources coûteuses ?** RAM conservées.

- **Une ancienne référence peut-elle survivre à une reconfiguration ?** Pas de référence média.

### Bloc 18 — Erreurs et diagnostics

- **Les exceptions sont-elles utilisées comme contrôle de flux fréquent ?** Pas d’exception comme contrôle normal.

- **Les erreurs sont-elles avalées, transformées en succès ou masquées par un repli ?** Aucune réponse fictive produite pour la branche sans réponse.

- **Les journaux construisent-ils des chaînes ou parcourent-ils des données dans le chemin courant ?** Aucun journal.

- **Les contrôles identiques sont-ils répétés à plusieurs couches sans changement intermédiaire ?** Phase vérifiée avant continuation ; capacités contrôlées dans la collecte.

- **Les validations nécessaires sont-elles placées au bon niveau ?** Protocole propre à la puce.

### Bloc 19 — Cohérence après réorganisation

- **Tous les appelants, namespaces, références et projets suivent-ils les déplacements ?** Aucun appel extérieur d’EndIntback à adapter ; consommateurs des constantes mis à jour.

- **Les anciens chemins et doublons sont-ils effectivement retirés ?** Exposition publique inutile retirée.

- **Les contrats publics restent-ils cohérents et limités au nécessaire ?** Helpers privés.

- **La documentation décrit-elle le fonctionnement conservé ?** Reprise sans réponse et gardes de génération documentées ; aucun test ou build exécuté.

## Fichier : Services/Commands/Smpc.Command.Smem.cs

### Bloc 1 — Responsabilité et emplacement

- **Le fichier représente-t-il une responsabilité clairement définie ?** Oui : appliquer la commande SETSMEM.

- **Appartient-il à la machine, à une puce, à un module intégré ou à un service commun ?** À SMPC.

- **Contient-il des comportements propres à d’autres machines qui devraient être séparés ?** Non.

- **Respecte-t-il les API publiques et le sens des dépendances ?** Écriture de mémoire interne, aucune dépendance externe.

### Bloc 2 — Utilité réelle

- **Le fichier et ses méthodes sont-ils effectivement utilisés ?** ExecuteCommand appelle SetSmem.

- **Existe-t-il une ancienne implémentation, un chemin abandonné ou une fonctionnalité dupliquée ?** Pas de chemin mort.

- **Certains paramètres, champs, résultats ou calculs ne servent-ils plus ?** Boucle et longueur utilisées.

- **Les variantes et conditions de compilation ont-elles encore un consommateur ?** Pas de condition de compilation.

### Bloc 3 — Découpage et nommage

- **Le nom décrit-il précisément le contenu ?** Oui.

- **Les méthodes regroupées travaillent-elles sur la même responsabilité ?** Une opération de commande clairement nommée.

- **Certains fichiers fragmentent-ils artificiellement une seule opération ?** Séparation du dispatch et de l’effet SMEM conservée ; pas de nouvelle abstraction.

- **Les namespaces, noms de types et visibilité correspondent-ils à leur propriétaire ?** Méthode privée.

- **Les fichiers sont-ils rangés dans les dossiers correspondant à leur responsabilité ?** Services/Commands convient.

- **Les textes et valeurs en brut sont-ils isolés dans des ressources ou des constantes ?** SmemLength nomme les quatre octets.

- **Les traductions sont-elles existantes pour tous les textes visibles par l’utilisateur ainsi que pour les messages d’erreur et de log ?** Aucun texte.

### Bloc 4 — Parcours complet des appels

- **Qui appelle cette méthode, combien de fois et pour quelle quantité de travail ?** Un appel à la fin de SETSMEM.

- **Traverse-t-on des wrappers, interfaces, delegates ou conversions successifs sans nécessité ?** Écriture directe, pas de wrapper de stockage.

- **Une opération est-elle envoyée au mauvais composant, puis reroutée ?** Non.

- **Plusieurs chemins réalisent-ils la même opération différemment ?** Un seul chemin SETSMEM ; INTBACK lit ensuite cette mémoire.

- **Les callbacks provoquent-ils des retours ou des appels réentrants inattendus ?** Aucun callback.

### Bloc 5 — Méthodes et traitements

- **Les préconditions et effets sont-ils clairement identifiables ?** Paramètres capturés avant attente ; quatre octets appliqués à échéance.

- **Plusieurs méthodes ne font-elles que transmettre les mêmes arguments ?** Pas de simple transmission.

- **Peut-on fusionner un enchaînement toujours exécuté ensemble ?** Pas d’enchaînement toujours commun avec la lecture INTBACK.

- **À l’inverse, un traitement fréquent embarque-t-il des cas rares qui devraient être isolés ?** Pas de cas rare.

- **Les valeurs retournées évitent-elles de refaire une recherche ou un calcul ?** Pas de recherche répétée.

### Bloc 6 — Boucles et progression

- **Chaque boucle produit-elle une progression utile ?** Chaque tour copie un des quatre octets.

- **Recommence-t-elle un parcours déjà effectué ?** Non.

- **Contient-elle des recherches imbriquées, scans complets ou recalculs évitables ?** Pas de scan.

- **Les bornes, sorties, reprises et compteurs sont-ils corrects ?** Commande capturée sur sept octets, destination de quatre ; borne SmemLength.

- **Une liste est-elle reparcourue pour retrouver une information déjà disponible ?** Pas de liste.

### Bloc 7 — Fréquence et regroupement du travail

- **Le traitement est-il exécuté par instruction, accès mémoire, échantillon, ligne ou image ?** Une copie courte par commande.

- **Cette granularité est-elle nécessaire ?** Oui.

- **Peut-on préparer une fois puis traiter plusieurs éléments ?** Quatre octets traités ensemble à l’échéance.

- **Les initialisations, acquisitions et validations stables peuvent-elles vivre pendant tout le lot ?** Tableaux réutilisés.

- **Les frontières de lot préservent-elles les interactions matérielles attendues ?** Pas d’écriture partielle exposée entre deux événements.

### Bloc 8 — Calculs et états redondants

- **Recalcule-t-on une valeur dont les entrées n’ont pas changé ?** Pas de recalcul.

- **Relit-on plusieurs fois les mêmes registres, propriétés ou configurations ?** Chaque entrée lue une fois.

- **Maintient-on plusieurs copies d’une information sans nécessité ?** Capture et SMEM active ont des durées différentes.

- **Les recalculs et notifications sont-ils déclenchés uniquement par les changements pertinents ?** Aucune notification locale.

- **Les états dérivés sont-ils invalidés précisément ?** ColdReset efface SMEM ; reset ordinaire la conserve.

### Bloc 9 — Accès mémoire et bus

- **La RAM ordinaire emprunte-t-elle un chemin direct approprié ?** Tableaux directs.

- **Les accès aux registres matériels conservent-ils leurs effets ?** Effet SETSMEM au terme de la commande.

- **Les traductions d’adresse, masques, miroirs, alignements et tailles sont-ils corrects ?** Indices 0..3 dans les deux tableaux.

- **Les lectures ou écritures sont-elles répétées, fractionnées ou converties inutilement ?** Copie nécessaire pour conserver SMEM après réutilisation des paramètres.

- **Les transferts contigus peuvent-ils utiliser les opérations par blocs existantes ?** Boucle fixe de quatre octets conservée ; aucune substitution présentée comme gain sans mesure.

### Bloc 10 — Copies, conversions et allocations

- **Existe-t-il des copies de buffers ou d’état évitables ?** Une copie nécessaire de quatre octets.

- **Les conversions de types, formats ou boutismes sont-elles répétées ?** Aucune conversion.

- **Des tableaux, listes, delegates ou objets sont-ils créés dans les chemins fréquents ?** Aucune allocation de tas.

- **Les capacités et buffers sont-ils réutilisés correctement ?** Tableaux réutilisés.

- **Un résultat peut-il être écrit directement dans sa destination finale ?** Écriture directe dans SMEM.

### Bloc 11 — Caches et réutilisation

- **Les clés représentent-elles toutes les conditions nécessaires, sans variations artificielles ?** Pas de cache.

- **Recherche-t-on les données ou traductions existantes avant de les reconstruire ?** SMEM active réutilisée par INTBACK.

- **Des entrées identiques ou des régions recouvrantes dupliquent-elles le stockage ?** Pas de table supplémentaire.

- **Les invalidations sont-elles trop larges ou trop fréquentes ?** ColdReset remet la mémoire, pas d’invalidation périodique.

- **Les évictions provoquent-elles un cycle de reconstruction du travail encore utile ?** Pas d’éviction.

- **Les index correspondent-ils aux éléments réellement disponibles ?** Indices bornés.

### Bloc 12 — Files, FIFO et saturation

- **Capacités, occupation, producteurs et consommateurs sont-ils cohérents ?** Pas de FIFO.

- **Une saturation entraîne-t-elle une perte silencieuse, un écrasement ou une boucle ?** Pas de saturation.

- **Les données consommées sont-elles retirées exactement une fois ?** Une application par commande.

- **Les données en attente conservent-elles leur ordre et leur durée de vie ?** Ordre des quatre octets conservé.

- **Les traitements reprennent-ils correctement après saturation, annulation ou interruption ?** Reset avant échéance annule la commande ; données précédentes restent jusqu’à nouvelle application ou ColdReset.

### Bloc 13 — Temps émulé et ordonnancement

- **Les cycles sont-ils comptés une seule fois, sans oubli ni double débit ?** Aucun cycle débité ici.

- **Les reliquats et dépassements sont-ils conservés correctement ?** Pas de reliquat local.

- **Recalcule-t-on inutilement les prochaines échéances ?** Timing SETSMEM géré par le scheduler.

- **Des barrières logicielles imposent-elles des sorties ou attentes évitables ?** Pas d’attente.

- **Les événements sont-ils délivrés au bon moment et dans le bon ordre ?** Copie à la fin, pas à l’écriture CPU des paramètres.

- **La taille d’un bloc est-elle artificiellement confondue avec un quantum indivisible ?** Pas de quantum imposé.

### Bloc 14 — Synchronisation et propriété

- **Chaque état mutable appartient-il à la bonne instance ?** SMEM d’instance.

- **Les puces restent-elles sur le thread machine dans le mode retenu ?** Parcours machine.

- **Y a-t-il des verrous, opérations atomiques ou attentes inutiles sur des données exclusivement locales ?** Aucun verrou.

- **Des ressources sont-elles acquises et libérées à répétition sans changement de propriétaire ?** Aucune ressource externe.

- **Les échanges entre threads ont-ils une publication et une consommation clairement définies ?** Pas de publication interthread.

### Bloc 15 — Dépendances et possibilités de traitement groupé

- **Quelles opérations dépendent réellement du résultat précédent ?** Application dépend des paramètres capturés.

- **Quelles opérations indépendantes sont inutilement sérialisées ?** Pas de travail indépendant bloqué.

- **Peut-on regrouper ou vectoriser certains calculs sans changer leurs résultats ?** Pas de SIMD ajouté pour quatre octets sans besoin.

- **Peut-on différer une publication jusqu’à sa consommation effective ?** Mémoire publiée à la fin de commande.

- **Les changements préservent-ils les arrondis, saturations, débordements et effets matériels ?** Aucun algorithme changé.

### Bloc 16 — Contrats des helpers et du dynarec

- **Les lectures, écritures et effets déclarés correspondent-ils au traitement réel ?** Effet limité à SMEM.

- **Des effets trop larges détruisent-ils inutilement les valeurs conservées ?** Ne détruit pas les paramètres ou autre état.

- **Les continuations et sorties reprennent-elles au bon endroit, sans refaire un effet déjà appliqué ?** Une copie par commande ; reprise du latch dans le dispatch.

- **Les changements de contexte provoquent-ils des sorties nécessaires ou artificielles ?** Pas de contexte natif.

- **Des replis interprétés subsistent-ils pour compenser une limite logicielle évitable ?** Pas de dynarec lié à cette commande.

### Bloc 17 — Cycle de vie et ressources

- **Initialisation, reset, restauration et arrêt rétablissent-ils des états cohérents ?** SMEM initialisée à zéro, conservée par reset ordinaire et sauvegardée au contexte.

- **Les abonnements, handles, mappings et buffers sont-ils libérés exactement une fois ?** Aucun handle.

- **Des caches sont-ils vidés alors que leur contenu reste valide ?** Pas de cache vidé.

- **Un reset partiel détruit-il inutilement des ressources coûteuses ?** Tableau conservé.

- **Une ancienne référence peut-elle survivre à une reconfiguration ?** Pas de référence externe.

### Bloc 18 — Erreurs et diagnostics

- **Les exceptions sont-elles utilisées comme contrôle de flux fréquent ?** Pas d’exception comme contrôle normal.

- **Les erreurs sont-elles avalées, transformées en succès ou masquées par un repli ?** Pas de repli.

- **Les journaux construisent-ils des chaînes ou parcourent-ils des données dans le chemin courant ?** Aucun journal.

- **Les contrôles identiques sont-ils répétés à plusieurs couches sans changement intermédiaire ?** Dimensions constantes cohérentes.

- **Les validations nécessaires sont-elles placées au bon niveau ?** Mémoire interne sous responsabilité SMPC.

### Bloc 19 — Cohérence après réorganisation

- **Tous les appelants, namespaces, références et projets suivent-ils les déplacements ?** Aucun déplacement effectué.

- **Les anciens chemins et doublons sont-ils effectivement retirés ?** Pas de doublon créé.

- **Les contrats publics restent-ils cohérents et limités au nécessaire ?** Méthode privée.

- **La documentation décrit-elle le fonctionnement conservé ?** Effet différé et conservation SMEM décrits ; aucun test ou build exécuté.

## Fichier : Services/Control/Smpc.Control.Processor.cs — supprimé

Le fichier mélangeait le processeur sonore et le bouton reset. Le contrôle sonore est dans Smpc.Control.Sound.cs, avec SetSoundRunning(bool) appelé par les deux branches du dispatch ; les cinq méthodes du bouton restent inchangées dans Smpc.Control.Reset.Button.cs. Namespace propriétaire conservé, aucun accès extérieur au mécanisme sonore. Les questions complètes figurent pour les deux fichiers présents à leur place alphabétique. Aucun test ou build exécuté.

## Fichier : Services/Control/Smpc.Control.Region.cs

### Bloc 1 — Responsabilité et emplacement

- **Le fichier représente-t-il une responsabilité clairement définie ?** Oui : consulter et appliquer la région courante.

- **Appartient-il à la machine, à une puce, à un module intégré ou à un service commun ?** À SMPC.

- **Contient-il des comportements propres à d’autres machines qui devraient être séparés ?** La détection AutoDetect reste dans Saturn.Machine.

- **Respecte-t-il les API publiques et le sens des dépendances ?** API publique de configuration, état privé.

### Bloc 2 — Utilité réelle

- **Le fichier et ses méthodes sont-ils effectivement utilisés ?** Construction/options et détection Saturn utilisent SetRegion ; INTBACK et machine lisent RegionId.

- **Existe-t-il une ancienne implémentation, un chemin abandonné ou une fonctionnalité dupliquée ?** Pas de chemin mort.

- **Certains paramètres, champs, résultats ou calculs ne servent-ils plus ?** Paramètre et propriété utilisés.

- **Les variantes et conditions de compilation ont-elles encore un consommateur ?** Pas de condition de compilation.

### Bloc 3 — Découpage et nommage

- **Le nom décrit-il précisément le contenu ?** Oui.

- **Les méthodes regroupées travaillent-elles sur la même responsabilité ?** Lecture et écriture de la même configuration.

- **Certains fichiers fragmentent-ils artificiellement une seule opération ?** Deux accesseurs courts réunis, sans couche supplémentaire.

- **Les namespaces, noms de types et visibilité correspondent-ils à leur propriétaire ?** Méthodes publiques nécessaires au raccordement ; champ interne non exposé.

- **Les fichiers sont-ils rangés dans les dossiers correspondant à leur responsabilité ?** Services/Control convient.

- **Les textes et valeurs en brut sont-ils isolés dans des ressources ou des constantes ?** Enum de codes, pas de valeur brute.

- **Les traductions sont-elles existantes pour tous les textes visibles par l’utilisateur ainsi que pour les messages d’erreur et de log ?** Aucun texte.

### Bloc 4 — Parcours complet des appels

- **Qui appelle cette méthode, combien de fois et pour quelle quantité de travail ?** Saturn résout la région depuis option/média puis appelle SetRegion.

- **Traverse-t-on des wrappers, interfaces, delegates ou conversions successifs sans nécessité ?** Accès direct au champ, sans wrapper de stockage.

- **Une opération est-elle envoyée au mauvais composant, puis reroutée ?** La puce ne lit aucun média pour détecter la région.

- **Plusieurs chemins réalisent-ils la même opération différemment ?** Un seul chemin d’application.

- **Les callbacks provoquent-ils des retours ou des appels réentrants inattendus ?** Aucun callback.

### Bloc 5 — Méthodes et traitements

- **Les préconditions et effets sont-ils clairement identifiables ?** Région fournie par le propriétaire ; restitution de l’octet courant.

- **Plusieurs méthodes ne font-elles que transmettre les mêmes arguments ?** Ces méthodes sont l’API de l’état, pas un reroutage entre services.

- **Peut-on fusionner un enchaînement toujours exécuté ensemble ?** Accesseurs déjà réunis.

- **À l’inverse, un traitement fréquent embarque-t-il des cas rares qui devraient être isolés ?** Pas de cas rare.

- **Les valeurs retournées évitent-elles de refaire une recherche ou un calcul ?** Lecture directe, pas de recherche.

### Bloc 6 — Boucles et progression

- **Chaque boucle produit-elle une progression utile ?** Aucune boucle.

- **Recommence-t-elle un parcours déjà effectué ?** Non.

- **Contient-elle des recherches imbriquées, scans complets ou recalculs évitables ?** Pas de scan.

- **Les bornes, sorties, reprises et compteurs sont-ils corrects ?** Valeur représentée par byte ; anciens codes conservés et documentés dans l’enum.

- **Une liste est-elle reparcourue pour retrouver une information déjà disponible ?** Pas de liste.

### Bloc 7 — Fréquence et regroupement du travail

- **Le traitement est-il exécuté par instruction, accès mémoire, échantillon, ligne ou image ?** À configuration/détection ; lecture au besoin.

- **Cette granularité est-elle nécessaire ?** Oui.

- **Peut-on préparer une fois puis traiter plusieurs éléments ?** Aucun travail par instruction.

- **Les initialisations, acquisitions et validations stables peuvent-elles vivre pendant tout le lot ?** État conservé.

- **Les frontières de lot préservent-elles les interactions matérielles attendues ?** INTBACK publie la région courante.

### Bloc 8 — Calculs et états redondants

- **Recalcule-t-on une valeur dont les entrées n’ont pas changé ?** Pas de recalcul.

- **Relit-on plusieurs fois les mêmes registres, propriétés ou configurations ?** Une lecture/écriture directe.

- **Maintient-on plusieurs copies d’une information sans nécessité ?** Pas de copie parallèle.

- **Les recalculs et notifications sont-ils déclenchés uniquement par les changements pertinents ?** Pas de notification inutile.

- **Les états dérivés sont-ils invalidés précisément ?** Pas de cache dérivé.

### Bloc 9 — Accès mémoire et bus

- **La RAM ordinaire emprunte-t-elle un chemin direct approprié ?** Accès direct au champ.

- **Les accès aux registres matériels conservent-ils leurs effets ?** Pas d’effet de registre indépendant du choix de région.

- **Les traductions d’adresse, masques, miroirs, alignements et tailles sont-ils corrects ?** Code conservé tel que fourni ; aucune conversion de région ajoutée.

- **Les lectures ou écritures sont-elles répétées, fractionnées ou converties inutilement ?** Pas de copie.

- **Les transferts contigus peuvent-ils utiliser les opérations par blocs existantes ?** Pas de transfert par blocs.

### Bloc 10 — Copies, conversions et allocations

- **Existe-t-il des copies de buffers ou d’état évitables ?** Aucune copie.

- **Les conversions de types, formats ou boutismes sont-elles répétées ?** Conversion enum/byte seulement au consommateur.

- **Des tableaux, listes, delegates ou objets sont-ils créés dans les chemins fréquents ?** Aucune allocation de tas.

- **Les capacités et buffers sont-ils réutilisés correctement ?** Pas de buffer.

- **Un résultat peut-il être écrit directement dans sa destination finale ?** Écriture directe.

### Bloc 11 — Caches et réutilisation

- **Les clés représentent-elles toutes les conditions nécessaires, sans variations artificielles ?** Pas de cache.

- **Recherche-t-on les données ou traductions existantes avant de les reconstruire ?** État courant réutilisé.

- **Des entrées identiques ou des régions recouvrantes dupliquent-elles le stockage ?** Pas de table supplémentaire.

- **Les invalidations sont-elles trop larges ou trop fréquentes ?** Pas d’invalidation.

- **Les évictions provoquent-elles un cycle de reconstruction du travail encore utile ?** Pas d’éviction.

- **Les index correspondent-ils aux éléments réellement disponibles ?** Pas d’index mémoire.

### Bloc 12 — Files, FIFO et saturation

- **Capacités, occupation, producteurs et consommateurs sont-ils cohérents ?** Pas de FIFO.

- **Une saturation entraîne-t-elle une perte silencieuse, un écrasement ou une boucle ?** Pas de saturation.

- **Les données consommées sont-elles retirées exactement une fois ?** Pas de donnée consommée.

- **Les données en attente conservent-elles leur ordre et leur durée de vie ?** Région courante conservée.

- **Les traitements reprennent-ils correctement après saturation, annulation ou interruption ?** Reset du protocole ne modifie pas la région choisie.

### Bloc 13 — Temps émulé et ordonnancement

- **Les cycles sont-ils comptés une seule fois, sans oubli ni double débit ?** Pas de cycle débité.

- **Les reliquats et dépassements sont-ils conservés correctement ?** Pas de reliquat local.

- **Recalcule-t-on inutilement les prochaines échéances ?** Aucune échéance.

- **Des barrières logicielles imposent-elles des sorties ou attentes évitables ?** Pas d’attente.

- **Les événements sont-ils délivrés au bon moment et dans le bon ordre ?** Région effective pour la prochaine réponse.

- **La taille d’un bloc est-elle artificiellement confondue avec un quantum indivisible ?** Pas de quantum imposé.

### Bloc 14 — Synchronisation et propriété

- **Chaque état mutable appartient-il à la bonne instance ?** État d’instance.

- **Les puces restent-elles sur le thread machine dans le mode retenu ?** Application par le propriétaire machine.

- **Y a-t-il des verrous, opérations atomiques ou attentes inutiles sur des données exclusivement locales ?** Aucun verrou.

- **Des ressources sont-elles acquises et libérées à répétition sans changement de propriétaire ?** Aucune ressource.

- **Les échanges entre threads ont-ils une publication et une consommation clairement définies ?** Pas de publication interthread.

### Bloc 15 — Dépendances et possibilités de traitement groupé

- **Quelles opérations dépendent réellement du résultat précédent ?** Choix/résolution avant SetRegion.

- **Quelles opérations indépendantes sont inutilement sérialisées ?** Pas de travail indépendant bloqué.

- **Peut-on regrouper ou vectoriser certains calculs sans changer leurs résultats ?** Pas de SIMD applicable.

- **Peut-on différer une publication jusqu’à sa consommation effective ?** Pas de signal externe.

- **Les changements préservent-ils les arrondis, saturations, débordements et effets matériels ?** Aucun comportement changé.

### Bloc 16 — Contrats des helpers et du dynarec

- **Les lectures, écritures et effets déclarés correspondent-ils au traitement réel ?** Effet limité au code de région.

- **Des effets trop larges détruisent-ils inutilement les valeurs conservées ?** Pas d’état détruit.

- **Les continuations et sorties reprennent-elles au bon endroit, sans refaire un effet déjà appliqué ?** Pas de continuation modifiée.

- **Les changements de contexte provoquent-ils des sorties nécessaires ou artificielles ?** Pas de contexte natif.

- **Des replis interprétés subsistent-ils pour compenser une limite logicielle évitable ?** Pas de dynarec lié à cet accès.

### Bloc 17 — Cycle de vie et ressources

- **Initialisation, reset, restauration et arrêt rétablissent-ils des états cohérents ?** Région initiale au constructeur, sauvegardée au contexte et conservée au reset.

- **Les abonnements, handles, mappings et buffers sont-ils libérés exactement une fois ?** Aucun handle.

- **Des caches sont-ils vidés alors que leur contenu reste valide ?** Pas de cache vidé.

- **Un reset partiel détruit-il inutilement des ressources coûteuses ?** Aucune allocation.

- **Une ancienne référence peut-elle survivre à une reconfiguration ?** Pas de référence média.

### Bloc 18 — Erreurs et diagnostics

- **Les exceptions sont-elles utilisées comme contrôle de flux fréquent ?** Pas d’exception comme contrôle normal.

- **Les erreurs sont-elles avalées, transformées en succès ou masquées par un repli ?** Aucune valeur de secours ni conversion silencieuse ajoutée.

- **Les journaux construisent-ils des chaînes ou parcourent-ils des données dans le chemin courant ?** Aucun journal.

- **Les contrôles identiques sont-ils répétés à plusieurs couches sans changement intermédiaire ?** Résolution AutoDetect dans la machine ; accesseur sans politique de média.

- **Les validations nécessaires sont-elles placées au bon niveau ?** Configuration matérielle dans la puce, identification du média hors de Chips.

### Bloc 19 — Cohérence après réorganisation

- **Tous les appelants, namespaces, références et projets suivent-ils les déplacements ?** Aucun déplacement effectué.

- **Les anciens chemins et doublons sont-ils effectivement retirés ?** Pas de doublon créé.

- **Les contrats publics restent-ils cohérents et limités au nécessaire ?** API publique courte nécessaire au propriétaire.

- **La documentation décrit-elle le fonctionnement conservé ?** Région et responsabilités décrites ; aucun test ou build exécuté.

## Fichier : Services/Control/Smpc.Control.Reset.Button.cs

### Bloc 1 — Responsabilité et emplacement

- **Le fichier représente-t-il une responsabilité clairement définie ?** Oui : état du bouton reset, anti-rebond et autorisation de son NMI.

- **Appartient-il à la machine, à une puce, à un module intégré ou à un service commun ?** À SMPC.

- **Contient-il des comportements propres à d’autres machines qui devraient être séparés ?** Non.

- **Respecte-t-il les API publiques et le sens des dépendances ?** La machine fournit l’appui/VBlank ; le signal sort par ISmpcBus.

### Bloc 2 — Utilité réelle

- **Le fichier et ses méthodes sont-ils effectivement utilisés ?** Saturn.Machine appelle ResetButton ; timing appelle UpdateResetButton ; commandes activent/désactivent reset.

- **Existe-t-il une ancienne implémentation, un chemin abandonné ou une fonctionnalité dupliquée ?** Pas de chemin mort.

- **Certains paramètres, champs, résultats ou calculs ne servent-ils plus ?** Compteur, mode impulsion et NMI envoyé ont chacun un usage.

- **Les variantes et conditions de compilation ont-elles encore un consommateur ?** Pas de condition de compilation.

### Bloc 3 — Découpage et nommage

- **Le nom décrit-il précisément le contenu ?** Oui après séparation de l’ancien fichier Processor.

- **Les méthodes regroupées travaillent-elles sur la même responsabilité ?** Toutes les méthodes concernent le même bouton et son autorisation.

- **Certains fichiers fragmentent-ils artificiellement une seule opération ?** Le bouton complet reste dans un fichier, pas une méthode par fichier.

- **Les namespaces, noms de types et visibilité correspondent-ils à leur propriétaire ?** API publique d’appui ; traitement/autorisation privés.

- **Les fichiers sont-ils rangés dans les dossiers correspondant à leur responsabilité ?** Services/Control convient.

- **Les textes et valeurs en brut sont-ils isolés dans des ressources ou des constantes ?** ResetDebounceFrames nomme le seuil ; indicateurs 0/1 explicites.

- **Les traductions sont-elles existantes pour tous les textes visibles par l’utilisateur ainsi que pour les messages d’erreur et de log ?** Aucun texte.

### Bloc 4 — Parcours complet des appels

- **Qui appelle cette méthode, combien de fois et pour quelle quantité de travail ?** Appui par API ; une mise à jour par VBlankIn ; une autorisation par commande.

- **Traverse-t-on des wrappers, interfaces, delegates ou conversions successifs sans nécessité ?** Pas de wrapper de composant ; ResetButton adapte une impulsion à l’entrée maintenue.

- **Une opération est-elle envoyée au mauvais composant, puis reroutée ?** La machine relie le NMI au processeur maître.

- **Plusieurs chemins réalisent-ils la même opération différemment ?** Appui maintenu et impulsion partagent SetResetButton/UpdateResetButton.

- **Les callbacks provoquent-ils des retours ou des appels réentrants inattendus ?** Le drapeau NMI envoyé est posé avant callback ; reset synchrone remet ses états.

### Bloc 5 — Méthodes et traitements

- **Les préconditions et effets sont-ils clairement identifiables ?** Appui stocké ; relâchement réarme l’anti-rebond ; NMI si seuil et reset autorisé.

- **Plusieurs méthodes ne font-elles que transmettre les mêmes arguments ?** ResetButton ajoute la sémantique impulsion, pas une simple transmission.

- **Peut-on fusionner un enchaînement toujours exécuté ensemble ?** Traitement commun déjà réuni.

- **À l’inverse, un traitement fréquent embarque-t-il des cas rares qui devraient être isolés ?** Cas relâché sort immédiatement.

- **Les valeurs retournées évitent-elles de refaire une recherche ou un calcul ?** Compteur conservé au lieu de mesurer à nouveau le temps depuis l’hôte.

### Bloc 6 — Boucles et progression

- **Chaque boucle produit-elle une progression utile ?** Pas de boucle ; incrément au plus une fois par VBlank.

- **Recommence-t-elle un parcours déjà effectué ?** Non.

- **Contient-elle des recherches imbriquées, scans complets ou recalculs évitables ?** Pas de scan.

- **Les bornes, sorties, reprises et compteurs sont-ils corrects ?** Compteur sature au seuil ; NMI envoyé bloque les répétitions pendant maintien.

- **Une liste est-elle reparcourue pour retrouver une information déjà disponible ?** Pas de liste.

### Bloc 7 — Fréquence et regroupement du travail

- **Le traitement est-il exécuté par instruction, accès mémoire, échantillon, ligne ou image ?** Par appui et par VBlankIn.

- **Cette granularité est-elle nécessaire ?** Oui, seuil exprimé en événements vidéo.

- **Peut-on préparer une fois puis traiter plusieurs éléments ?** Aucun travail par tick CPU.

- **Les initialisations, acquisitions et validations stables peuvent-elles vivre pendant tout le lot ?** Compteur et autorisation conservés.

- **Les frontières de lot préservent-elles les interactions matérielles attendues ?** Un seul NMI par appui stable ; nouvelle séquence après relâchement.

### Bloc 8 — Calculs et états redondants

- **Recalcule-t-on une valeur dont les entrées n’ont pas changé ?** Pas de recalcul.

- **Relit-on plusieurs fois les mêmes registres, propriétés ou configurations ?** État local uniquement.

- **Maintient-on plusieurs copies d’une information sans nécessité ?** Compteur anti-rebond et drapeau NMI évitent des effets répétés, rôles distincts.

- **Les recalculs et notifications sont-ils déclenchés uniquement par les changements pertinents ?** NMI seulement au seuil autorisé.

- **Les états dérivés sont-ils invalidés précisément ?** Relâchement retire compteur et drapeau ; reset les réinitialise.

### Bloc 9 — Accès mémoire et bus

- **La RAM ordinaire emprunte-t-elle un chemin direct approprié ?** Pas de copie DATA.

- **Les accès aux registres matériels conservent-ils leurs effets ?** Bouton reste visible dans INTBACK même si son NMI est désactivé.

- **Les traductions d’adresse, masques, miroirs, alignements et tailles sont-ils corrects ?** Compteur byte borné au seuil trois.

- **Les lectures ou écritures sont-elles répétées, fractionnées ou converties inutilement ?** Pas de lecture/écriture média.

- **Les transferts contigus peuvent-ils utiliser les opérations par blocs existantes ?** Pas de transfert par blocs.

### Bloc 10 — Copies, conversions et allocations

- **Existe-t-il des copies de buffers ou d’état évitables ?** Aucune copie.

- **Les conversions de types, formats ou boutismes sont-elles répétées ?** Conversion bool vers byte pour le signal stocké.

- **Des tableaux, listes, delegates ou objets sont-ils créés dans les chemins fréquents ?** Aucune allocation de tas.

- **Les capacités et buffers sont-ils réutilisés correctement ?** État réutilisé.

- **Un résultat peut-il être écrit directement dans sa destination finale ?** Champs écrits directement.

### Bloc 11 — Caches et réutilisation

- **Les clés représentent-elles toutes les conditions nécessaires, sans variations artificielles ?** Pas de cache.

- **Recherche-t-on les données ou traductions existantes avant de les reconstruire ?** État de maintien réutilisé.

- **Des entrées identiques ou des régions recouvrantes dupliquent-elles le stockage ?** Pas de table supplémentaire.

- **Les invalidations sont-elles trop larges ou trop fréquentes ?** Réarmement au relâchement.

- **Les évictions provoquent-elles un cycle de reconstruction du travail encore utile ?** Pas d’éviction.

- **Les index correspondent-ils aux éléments réellement disponibles ?** Pas d’index mémoire.

### Bloc 12 — Files, FIFO et saturation

- **Capacités, occupation, producteurs et consommateurs sont-ils cohérents ?** Un état de bouton, pas une file d’appuis.

- **Une saturation entraîne-t-elle une perte silencieuse, un écrasement ou une boucle ?** Maintien ne répète pas le NMI.

- **Les données consommées sont-elles retirées exactement une fois ?** Un NMI par séquence de maintien autorisée.

- **Les données en attente conservent-elles leur ordre et leur durée de vie ?** Appui impulsion est retiré après seuil.

- **Les traitements reprennent-ils correctement après saturation, annulation ou interruption ?** Reset/relâchement permettent une nouvelle séquence.

### Bloc 13 — Temps émulé et ordonnancement

- **Les cycles sont-ils comptés une seule fois, sans oubli ni double débit ?** Pas de cycle débité ici.

- **Les reliquats et dépassements sont-ils conservés correctement ?** Seuil basé sur VBlank, pas sur une durée hôte perdue.

- **Recalcule-t-on inutilement les prochaines échéances ?** Aucune échéance calculée par tick.

- **Des barrières logicielles imposent-elles des sorties ou attentes évitables ?** Pas d’attente.

- **Les événements sont-ils délivrés au bon moment et dans le bon ordre ?** NMI à la mise à jour de seuil, après pose du drapeau.

- **La taille d’un bloc est-elle artificiellement confondue avec un quantum indivisible ?** Pas de quantum imposé.

### Bloc 14 — Synchronisation et propriété

- **Chaque état mutable appartient-il à la bonne instance ?** État d’instance.

- **Les puces restent-elles sur le thread machine dans le mode retenu ?** Appels sous le parcours machine.

- **Y a-t-il des verrous, opérations atomiques ou attentes inutiles sur des données exclusivement locales ?** Aucun verrou.

- **Des ressources sont-elles acquises et libérées à répétition sans changement de propriétaire ?** Aucune ressource externe.

- **Les échanges entre threads ont-ils une publication et une consommation clairement définies ?** Pas de publication interthread.

### Bloc 15 — Dépendances et possibilités de traitement groupé

- **Quelles opérations dépendent réellement du résultat précédent ?** Seuil et autorisation avant NMI ; drapeau avant callback.

- **Quelles opérations indépendantes sont inutilement sérialisées ?** Pas de travail indépendant bloqué.

- **Peut-on regrouper ou vectoriser certains calculs sans changer leurs résultats ?** Pas de SIMD applicable.

- **Peut-on différer une publication jusqu’à sa consommation effective ?** Le signal doit être publié à la transition.

- **Les changements préservent-ils les arrondis, saturations, débordements et effets matériels ?** Corps transférés sans modification d’algorithme.

### Bloc 16 — Contrats des helpers et du dynarec

- **Les lectures, écritures et effets déclarés correspondent-ils au traitement réel ?** Effets explicites sur bouton, compteur, autorisation et NMI.

- **Des effets trop larges détruisent-ils inutilement les valeurs conservées ?** Désactiver reset ne masque pas la commande NMIREQ séparée.

- **Les continuations et sorties reprennent-elles au bon endroit, sans refaire un effet déjà appliqué ?** Drapeau évite de rejouer le NMI à chaque VBlank.

- **Les changements de contexte provoquent-ils des sorties nécessaires ou artificielles ?** Pas de contexte natif.

- **Des replis interprétés subsistent-ils pour compenser une limite logicielle évitable ?** Pas de dynarec lié à cette logique.

### Bloc 17 — Cycle de vie et ressources

- **Initialisation, reset, restauration et arrêt rétablissent-ils des états cohérents ?** Reset réinitialise les champs ; contexte conserve une séquence en cours.

- **Les abonnements, handles, mappings et buffers sont-ils libérés exactement une fois ?** Aucun handle.

- **Des caches sont-ils vidés alors que leur contenu reste valide ?** Pas de cache vidé.

- **Un reset partiel détruit-il inutilement des ressources coûteuses ?** Aucune allocation.

- **Une ancienne référence peut-elle survivre à une reconfiguration ?** Bus emprunté, pas d’autre puce possédée.

### Bloc 18 — Erreurs et diagnostics

- **Les exceptions sont-elles utilisées comme contrôle de flux fréquent ?** Pas d’exception comme contrôle normal.

- **Les erreurs sont-elles avalées, transformées en succès ou masquées par un repli ?** Bouton désactivé garde son état visible ; aucun signal de secours inventé.

- **Les journaux construisent-ils des chaînes ou parcourent-ils des données dans le chemin courant ?** Aucun journal.

- **Les contrôles identiques sont-ils répétés à plusieurs couches sans changement intermédiaire ?** Seuil dans UpdateResetButton ; entrée d’appui à l’API.

- **Les validations nécessaires sont-elles placées au bon niveau ?** Anti-rebond dans la puce, événement vidéo fourni par la machine.

### Bloc 19 — Cohérence après réorganisation

- **Tous les appelants, namespaces, références et projets suivent-ils les déplacements ?** Sept méthodes de l’ancien fichier réparties ; celles du bouton gardent leurs noms et visibilité.

- **Les anciens chemins et doublons sont-ils effectivement retirés ?** Ancien fichier Processor supprimé.

- **Les contrats publics restent-ils cohérents et limités au nécessaire ?** API d’appui inchangée, mécanisme privé.

- **La documentation décrit-elle le fonctionnement conservé ?** Corps comparés avant suppression ; tests existants consultés sans exécution.

## Fichier : Services/Control/Smpc.Control.Reset.cs

### Bloc 1 — Responsabilité et emplacement

- **Le fichier représente-t-il une responsabilité clairement définie ?** Oui : reset de protocole, reset RTC/SMEM et préparation de chargement rapide.

- **Appartient-il à la machine, à une puce, à un module intégré ou à un service commun ?** À SMPC.

- **Contient-il des comportements propres à d’autres machines qui devraient être séparés ?** Le chemin de démarrage rapide est demandé par Saturn.Machine, sans lecture de média ici.

- **Respecte-t-il les API publiques et le sens des dépendances ?** API de la puce ; aucun composant externe directement réinitialisé.

### Bloc 2 — Utilité réelle

- **Le fichier et ses méthodes sont-ils effectivement utilisés ?** Machine appelle Reset et SetupQuickLoad ; ColdReset utilisé par les tests et API de reset complet.

- **Existe-t-il une ancienne implémentation, un chemin abandonné ou une fonctionnalité dupliquée ?** Pas de chemin mort.

- **Certains paramètres, champs, résultats ou calculs ne servent-ils plus ?** Tous les champs réinitialisés appartiennent au protocole ; génération invalide les continuations.

- **Les variantes et conditions de compilation ont-elles encore un consommateur ?** Pas de condition de compilation.

### Bloc 3 — Découpage et nommage

- **Le nom décrit-il précisément le contenu ?** Oui.

- **Les méthodes regroupées travaillent-elles sur la même responsabilité ?** Variantes de réinitialisation du même composant.

- **Certains fichiers fragmentent-ils artificiellement une seule opération ?** ColdReset partage Reset après traitement RTC/SMEM ; pas de duplication du reset commun.

- **Les namespaces, noms de types et visibilité correspondent-ils à leur propriétaire ?** Méthodes publiques nécessaires au propriétaire, état privé.

- **Les fichiers sont-ils rangés dans les dossiers correspondant à leur responsabilité ?** Services/Control convient.

- **Les textes et valeurs en brut sont-ils isolés dans des ressources ou des constantes ?** Correction : code de commande de quick load remplacé par l’enum nommé.

- **Les traductions sont-elles existantes pour tous les textes visibles par l’utilisateur ainsi que pour les messages d’erreur et de log ?** Aucun texte.

### Bloc 4 — Parcours complet des appels

- **Qui appelle cette méthode, combien de fois et pour quelle quantité de travail ?** Reset à l’extinction/redémarrage du montage ; quick load à l’amorçage ; ColdReset explicite.

- **Traverse-t-on des wrappers, interfaces, delegates ou conversions successifs sans nécessité ?** Opérations directes sur l’état.

- **Une opération est-elle envoyée au mauvais composant, puis reroutée ?** La machine gère les autres composants, pas ce reset local.

- **Plusieurs chemins réalisent-ils la même opération différemment ?** ColdReset ajoute son traitement puis appelle Reset.

- **Les callbacks provoquent-ils des retours ou des appels réentrants inattendus ?** Aucun callback dans le reset local.

### Bloc 5 — Méthodes et traitements

- **Les préconditions et effets sont-ils clairement identifiables ?** Reset annule commandes/captures et désactive le bouton ; ColdReset remet RTC/SMEM ; quick load prépare son état réduit.

- **Plusieurs méthodes ne font-elles que transmettre les mêmes arguments ?** Reset partagé évite la duplication.

- **Peut-on fusionner un enchaînement toujours exécuté ensemble ?** Déjà regroupé sans effacer RTC/SMEM lors d’un reset ordinaire.

- **À l’inverse, un traitement fréquent embarque-t-il des cas rares qui devraient être isolés ?** ColdReset distinct pour conserver les données dans le cas courant.

- **Les valeurs retournées évitent-elles de refaire une recherche ou un calcul ?** Pas de recherche répétée.

### Bloc 6 — Boucles et progression

- **Chaque boucle produit-elle une progression utile ?** Array.Clear sur tableaux fixes.

- **Recommence-t-elle un parcours déjà effectué ?** Non.

- **Contient-elle des recherches imbriquées, scans complets ou recalculs évitables ?** Pas de scan externe.

- **Les bornes, sorties, reprises et compteurs sont-ils corrects ?** Deux captures de port remises à zéro ; taille constante des tableaux.

- **Une liste est-elle reparcourue pour retrouver une information déjà disponible ?** Pas de liste.

### Bloc 7 — Fréquence et regroupement du travail

- **Le traitement est-il exécuté par instruction, accès mémoire, échantillon, ligne ou image ?** Une fois par reset demandé.

- **Cette granularité est-elle nécessaire ?** Oui.

- **Peut-on préparer une fois puis traiter plusieurs éléments ?** Remises à zéro par blocs.

- **Les initialisations, acquisitions et validations stables peuvent-elles vivre pendant tout le lot ?** Tableaux conservés.

- **Les frontières de lot préservent-elles les interactions matérielles attendues ?** Reset ordinaire et froid gardent leurs frontières de persistance.

### Bloc 8 — Calculs et états redondants

- **Recalcule-t-on une valeur dont les entrées n’ont pas changé ?** Pas de recalcul.

- **Relit-on plusieurs fois les mêmes registres, propriétés ou configurations ?** Pas de lecture externe.

- **Maintient-on plusieurs copies d’une information sans nécessité ?** Champs dérivés remis à zéro ; constantes/configuration persistante conservées.

- **Les recalculs et notifications sont-ils déclenchés uniquement par les changements pertinents ?** Génération changée pour bloquer les anciennes suites de callback.

- **Les états dérivés sont-ils invalidés précisément ?** Connaissance de collecte et attentes invalidées précisément au reset.

### Bloc 9 — Accès mémoire et bus

- **La RAM ordinaire emprunte-t-elle un chemin direct approprié ?** Tableaux directs.

- **Les accès aux registres matériels conservent-ils leurs effets ?** Reset annule active/pending et StatusFlag via Registers.

- **Les traductions d’adresse, masques, miroirs, alignements et tailles sont-ils corrects ?** Spans/tailles constants ; octets RTC froids conservés.

- **Les lectures ou écritures sont-elles répétées, fractionnées ou converties inutilement ?** Effacement nécessaire de la capture, pas du port source externe.

- **Les transferts contigus peuvent-ils utiliser les opérations par blocs existantes ?** Array.Clear et CopyTo existants.

### Bloc 10 — Copies, conversions et allocations

- **Existe-t-il des copies de buffers ou d’état évitables ?** Aucune copie globale d’état.

- **Les conversions de types, formats ou boutismes sont-elles répétées ?** Copie courte de la table RTC froide.

- **Des tableaux, listes, delegates ou objets sont-ils créés dans les chemins fréquents ?** Aucune allocation de tas par reset.

- **Les capacités et buffers sont-ils réutilisés correctement ?** Tous les tableaux réutilisés.

- **Un résultat peut-il être écrit directement dans sa destination finale ?** Réinitialisation dans les destinations finales.

### Bloc 11 — Caches et réutilisation

- **Les clés représentent-elles toutes les conditions nécessaires, sans variations artificielles ?** Pas de cache média.

- **Recherche-t-on les données ou traductions existantes avant de les reconstruire ?** État RTC/SMEM conservé au reset ordinaire.

- **Des entrées identiques ou des régions recouvrantes dupliquent-elles le stockage ?** Pas de table supplémentaire.

- **Les invalidations sont-elles trop larges ou trop fréquentes ?** Collecte anticipée invalidée par LastVBlankIn/VideoPeriod/CollectionKnown.

- **Les évictions provoquent-elles un cycle de reconstruction du travail encore utile ?** Pas d’éviction.

- **Les index correspondent-ils aux éléments réellement disponibles ?** Offsets et tailles des captures remis à zéro.

### Bloc 12 — Files, FIFO et saturation

- **Capacités, occupation, producteurs et consommateurs sont-ils cohérents ?** Commandes actives et latch annulés.

- **Une saturation entraîne-t-elle une perte silencieuse, un écrasement ou une boucle ?** Aucune commande ancienne relancée après reset.

- **Les données consommées sont-elles retirées exactement une fois ?** Génération et drapeaux retirent les suites anciennes.

- **Les données en attente conservent-elles leur ordre et leur durée de vie ?** Captures vidées, source externe conservée.

- **Les traitements reprennent-ils correctement après saturation, annulation ou interruption ?** Nouvelle commande repart avec de nouveaux paramètres.

### Bloc 13 — Temps émulé et ordonnancement

- **Les cycles sont-ils comptés une seule fois, sans oubli ni double débit ?** Pas de cycle débité par le reset local.

- **Les reliquats et dépassements sont-ils conservés correctement ?** Reliquat RTC conservé en Reset, remis à zéro en ColdReset.

- **Recalcule-t-on inutilement les prochaines échéances ?** Timing/attentes de commande retirés.

- **Des barrières logicielles imposent-elles des sorties ou attentes évitables ?** Pas d’attente.

- **Les événements sont-ils délivrés au bon moment et dans le bon ordre ?** Reset prime sur continuation par génération.

- **La taille d’un bloc est-elle artificiellement confondue avec un quantum indivisible ?** Pas de quantum imposé.

### Bloc 14 — Synchronisation et propriété

- **Chaque état mutable appartient-il à la bonne instance ?** État d’instance.

- **Les puces restent-elles sur le thread machine dans le mode retenu ?** Reset sous responsabilité machine.

- **Y a-t-il des verrous, opérations atomiques ou attentes inutiles sur des données exclusivement locales ?** Aucun verrou.

- **Des ressources sont-elles acquises et libérées à répétition sans changement de propriétaire ?** Les ports empruntés de la machine ne sont pas détruits ni effacés.

- **Les échanges entre threads ont-ils une publication et une consommation clairement définies ?** Pas de publication interthread.

### Bloc 15 — Dépendances et possibilités de traitement groupé

- **Quelles opérations dépendent réellement du résultat précédent ?** ColdReset prépare les données persistantes avant reset commun.

- **Quelles opérations indépendantes sont inutilement sérialisées ?** Pas de travail indépendant bloqué.

- **Peut-on regrouper ou vectoriser certains calculs sans changer leurs résultats ?** Opérations de bloc déjà utilisées.

- **Peut-on différer une publication jusqu’à sa consommation effective ?** Génération doit changer avant poursuite d’anciens callbacks.

- **Les changements préservent-ils les arrondis, saturations, débordements et effets matériels ?** Nommage seul du code quick load ; reset conservé.

### Bloc 16 — Contrats des helpers et du dynarec

- **Les lectures, écritures et effets déclarés correspondent-ils au traitement réel ?** Effets explicites selon reset ordinaire/froid/quick load.

- **Des effets trop larges détruisent-ils inutilement les valeurs conservées ?** Pas de destruction de RTC/SMEM dans le reset ordinaire.

- **Les continuations et sorties reprennent-elles au bon endroit, sans refaire un effet déjà appliqué ?** Génération empêche l’ancienne commande de réarmer du travail.

- **Les changements de contexte provoquent-ils des sorties nécessaires ou artificielles ?** Pas de contexte natif.

- **Des replis interprétés subsistent-ils pour compenser une limite logicielle évitable ?** Pas de dynarec lié à ce reset.

### Bloc 17 — Cycle de vie et ressources

- **Initialisation, reset, restauration et arrêt rétablissent-ils des états cohérents ?** Reset remet le protocole ; ColdReset réinitialise aussi la base RTC/SMEM.

- **Les abonnements, handles, mappings et buffers sont-ils libérés exactement une fois ?** Aucun handle.

- **Des caches sont-ils vidés alors que leur contenu reste valide ?** Pas de cache externe vidé.

- **Un reset partiel détruit-il inutilement des ressources coûteuses ?** Tableaux non réalloués.

- **Une ancienne référence peut-elle survivre à une reconfiguration ?** Aucune référence de média conservée ici.

### Bloc 18 — Erreurs et diagnostics

- **Les exceptions sont-elles utilisées comme contrôle de flux fréquent ?** Pas d’exception comme contrôle normal.

- **Les erreurs sont-elles avalées, transformées en succès ou masquées par un repli ?** Aucun reset machine caché : opération locale demandée explicitement.

- **Les journaux construisent-ils des chaînes ou parcourent-ils des données dans le chemin courant ?** Aucun journal.

- **Les contrôles identiques sont-ils répétés à plusieurs couches sans changement intermédiaire ?** États de protocole réinitialisés par leur propriétaire.

- **Les validations nécessaires sont-elles placées au bon niveau ?** Persistance choisie dans les trois API existantes.

### Bloc 19 — Cohérence après réorganisation

- **Tous les appelants, namespaces, références et projets suivent-ils les déplacements ?** Code nommé et consommateur adaptés.

- **Les anciens chemins et doublons sont-ils effectivement retirés ?** Aucun doublon ajouté.

- **Les contrats publics restent-ils cohérents et limités au nécessaire ?** API publique inchangée.

- **La documentation décrit-elle le fonctionnement conservé ?** Différences de reset documentées ; aucun test ou build exécuté.

## Fichier : Services/Control/Smpc.Control.Sound.cs

### Bloc 1 — Responsabilité et emplacement

- **Le fichier représente-t-il une responsabilité clairement définie ?** Oui : état et signal du processeur sonore.

- **Appartient-il à la machine, à une puce, à un module intégré ou à un service commun ?** À SMPC.

- **Contient-il des comportements propres à d’autres machines qui devraient être séparés ?** Non.

- **Respecte-t-il les API publiques et le sens des dépendances ?** Signal via ISmpcBus, raccordé par la machine au processeur sonore.

### Bloc 2 — Utilité réelle

- **Le fichier et ses méthodes sont-ils effectivement utilisés ?** SoundOn/SoundOff appellent SetSoundRunning.

- **Existe-t-il une ancienne implémentation, un chemin abandonné ou une fonctionnalité dupliquée ?** Deux corps presque identiques fusionnés.

- **Certains paramètres, champs, résultats ou calculs ne servent-ils plus ?** Le booléen contrôle le statut et le signal.

- **Les variantes et conditions de compilation ont-elles encore un consommateur ?** Pas de condition de compilation.

### Bloc 3 — Découpage et nommage

- **Le nom décrit-il précisément le contenu ?** Oui après séparation du bouton reset.

- **Les méthodes regroupées travaillent-elles sur la même responsabilité ?** Une seule responsabilité sonore.

- **Certains fichiers fragmentent-ils artificiellement une seule opération ?** Un traitement commun remplace les deux variantes.

- **Les namespaces, noms de types et visibilité correspondent-ils à leur propriétaire ?** Helper privé.

- **Les fichiers sont-ils rangés dans les dossiers correspondant à leur responsabilité ?** Services/Control convient.

- **Les textes et valeurs en brut sont-ils isolés dans des ressources ou des constantes ?** Indicateur 0/1 issu du booléen ; pas de valeur d’horloge brute.

- **Les traductions sont-elles existantes pour tous les textes visibles par l’utilisateur ainsi que pour les messages d’erreur et de log ?** Aucun texte.

### Bloc 4 — Parcours complet des appels

- **Qui appelle cette méthode, combien de fois et pour quelle quantité de travail ?** Une fois à la fin de SoundOn/SoundOff.

- **Traverse-t-on des wrappers, interfaces, delegates ou conversions successifs sans nécessité ?** Le helper ajoute l’état observable avant le signal : pas un wrapper vide.

- **Une opération est-elle envoyée au mauvais composant, puis reroutée ?** La machine réalise la route vers le processeur sonore.

- **Plusieurs chemins réalisent-ils la même opération différemment ?** Deux commandes utilisent le même corps avec true/false.

- **Les callbacks provoquent-ils des retours ou des appels réentrants inattendus ?** État mis à jour avant callback ; dispatch protège sa continuation par génération de reset.

### Bloc 5 — Méthodes et traitements

- **Les préconditions et effets sont-ils clairement identifiables ?** SoundReset reflète running, puis le bus reçoit ce même état.

- **Plusieurs méthodes ne font-elles que transmettre les mêmes arguments ?** Traitement local réel avant transmission.

- **Peut-on fusionner un enchaînement toujours exécuté ensemble ?** Correction : StartSound/StopSound fusionnés en SetSoundRunning(bool).

- **À l’inverse, un traitement fréquent embarque-t-il des cas rares qui devraient être isolés ?** Pas de cas rare.

- **Les valeurs retournées évitent-elles de refaire une recherche ou un calcul ?** Aucune recherche répétée.

### Bloc 6 — Boucles et progression

- **Chaque boucle produit-elle une progression utile ?** Aucune boucle.

- **Recommence-t-elle un parcours déjà effectué ?** Non.

- **Contient-elle des recherches imbriquées, scans complets ou recalculs évitables ?** Pas de scan.

- **Les bornes, sorties, reprises et compteurs sont-ils corrects ?** Booléen converti en 0/1, pas d’index mémoire.

- **Une liste est-elle reparcourue pour retrouver une information déjà disponible ?** Pas de liste.

### Bloc 7 — Fréquence et regroupement du travail

- **Le traitement est-il exécuté par instruction, accès mémoire, échantillon, ligne ou image ?** Une fois par commande sonore.

- **Cette granularité est-elle nécessaire ?** Oui.

- **Peut-on préparer une fois puis traiter plusieurs éléments ?** Une opération par transition demandée.

- **Les initialisations, acquisitions et validations stables peuvent-elles vivre pendant tout le lot ?** Bus installé une fois.

- **Les frontières de lot préservent-elles les interactions matérielles attendues ?** Signal envoyé même si la même commande est répétée, comportement conservé.

### Bloc 8 — Calculs et états redondants

- **Recalcule-t-on une valeur dont les entrées n’ont pas changé ?** Pas de recalcul.

- **Relit-on plusieurs fois les mêmes registres, propriétés ou configurations ?** Pas de lecture externe.

- **Maintient-on plusieurs copies d’une information sans nécessité ?** SoundReset sert à INTBACK ; signal du bus pilote le composant externe, rôles distincts.

- **Les recalculs et notifications sont-ils déclenchés uniquement par les changements pertinents ?** Publication à la commande, pas par tick.

- **Les états dérivés sont-ils invalidés précisément ?** Reset remet son statut selon le protocole.

### Bloc 9 — Accès mémoire et bus

- **La RAM ordinaire emprunte-t-elle un chemin direct approprié ?** Pas de copie DATA.

- **Les accès aux registres matériels conservent-ils leurs effets ?** Statut local avant signal externe.

- **Les traductions d’adresse, masques, miroirs, alignements et tailles sont-ils corrects ?** Même état true/false que les deux branches initiales.

- **Les lectures ou écritures sont-elles répétées, fractionnées ou converties inutilement ?** Pas d’accès média.

- **Les transferts contigus peuvent-ils utiliser les opérations par blocs existantes ?** Pas de transfert par blocs.

### Bloc 10 — Copies, conversions et allocations

- **Existe-t-il des copies de buffers ou d’état évitables ?** Aucune copie.

- **Les conversions de types, formats ou boutismes sont-elles répétées ?** Conversion bool vers byte seulement.

- **Des tableaux, listes, delegates ou objets sont-ils créés dans les chemins fréquents ?** Aucune allocation de tas par commande.

- **Les capacités et buffers sont-ils réutilisés correctement ?** Pas de buffer.

- **Un résultat peut-il être écrit directement dans sa destination finale ?** Statut écrit directement.

### Bloc 11 — Caches et réutilisation

- **Les clés représentent-elles toutes les conditions nécessaires, sans variations artificielles ?** Pas de cache.

- **Recherche-t-on les données ou traductions existantes avant de les reconstruire ?** Même raccordement réutilisé.

- **Des entrées identiques ou des régions recouvrantes dupliquent-elles le stockage ?** Pas de table supplémentaire.

- **Les invalidations sont-elles trop larges ou trop fréquentes ?** Pas d’invalidation.

- **Les évictions provoquent-elles un cycle de reconstruction du travail encore utile ?** Pas d’éviction.

- **Les index correspondent-ils aux éléments réellement disponibles ?** Pas d’index mémoire.

### Bloc 12 — Files, FIFO et saturation

- **Capacités, occupation, producteurs et consommateurs sont-ils cohérents ?** Pas de FIFO.

- **Une saturation entraîne-t-elle une perte silencieuse, un écrasement ou une boucle ?** Pas de saturation.

- **Les données consommées sont-elles retirées exactement une fois ?** Une transition par commande.

- **Les données en attente conservent-elles leur ordre et leur durée de vie ?** Ordre état puis bus conservé.

- **Les traitements reprennent-ils correctement après saturation, annulation ou interruption ?** Reset annule les commandes dans leur propriétaire ; pas de tâche sonore créée ici.

### Bloc 13 — Temps émulé et ordonnancement

- **Les cycles sont-ils comptés une seule fois, sans oubli ni double débit ?** Commande termine son délai avant cet appel.

- **Les reliquats et dépassements sont-ils conservés correctement ?** Pas de reliquat local.

- **Recalcule-t-on inutilement les prochaines échéances ?** Aucune échéance calculée ici.

- **Des barrières logicielles imposent-elles des sorties ou attentes évitables ?** Pas d’attente.

- **Les événements sont-ils délivrés au bon moment et dans le bon ordre ?** Signal à la fin de commande.

- **La taille d’un bloc est-elle artificiellement confondue avec un quantum indivisible ?** Pas de quantum imposé.

### Bloc 14 — Synchronisation et propriété

- **Chaque état mutable appartient-il à la bonne instance ?** Statut d’instance ; composant sonore possédé par la machine.

- **Les puces restent-elles sur le thread machine dans le mode retenu ?** Parcours machine.

- **Y a-t-il des verrous, opérations atomiques ou attentes inutiles sur des données exclusivement locales ?** Aucun verrou.

- **Des ressources sont-elles acquises et libérées à répétition sans changement de propriétaire ?** Aucune ressource externe acquise.

- **Les échanges entre threads ont-ils une publication et une consommation clairement définies ?** Pas de worker ni de publication interthread.

### Bloc 15 — Dépendances et possibilités de traitement groupé

- **Quelles opérations dépendent réellement du résultat précédent ?** État avant signal.

- **Quelles opérations indépendantes sont inutilement sérialisées ?** Pas de travail indépendant bloqué.

- **Peut-on regrouper ou vectoriser certains calculs sans changer leurs résultats ?** Pas de SIMD applicable.

- **Peut-on différer une publication jusqu’à sa consommation effective ?** Le statut doit être visible au callback.

- **Les changements préservent-ils les arrondis, saturations, débordements et effets matériels ?** Fusion conserve les deux valeurs et l’ordre ; aucun gain de vitesse annoncé.

### Bloc 16 — Contrats des helpers et du dynarec

- **Les lectures, écritures et effets déclarés correspondent-ils au traitement réel ?** Effet sur statut et signal sonore.

- **Des effets trop larges détruisent-ils inutilement les valeurs conservées ?** Pas de réinitialisation de composant concret dans Chips.

- **Les continuations et sorties reprennent-elles au bon endroit, sans refaire un effet déjà appliqué ?** La commande est appliquée une fois à son échéance.

- **Les changements de contexte provoquent-ils des sorties nécessaires ou artificielles ?** Pas de contexte natif.

- **Des replis interprétés subsistent-ils pour compenser une limite logicielle évitable ?** Pas de dynarec lié à ce contrôle.

### Bloc 17 — Cycle de vie et ressources

- **Initialisation, reset, restauration et arrêt rétablissent-ils des états cohérents ?** Statut initial/reset conservé ; contexte sauvegarde SoundReset.

- **Les abonnements, handles, mappings et buffers sont-ils libérés exactement une fois ?** Aucun handle.

- **Des caches sont-ils vidés alors que leur contenu reste valide ?** Pas de cache vidé.

- **Un reset partiel détruit-il inutilement des ressources coûteuses ?** Aucune allocation.

- **Une ancienne référence peut-elle survivre à une reconfiguration ?** Bus emprunté, pas de référence concrète au processeur sonore.

### Bloc 18 — Erreurs et diagnostics

- **Les exceptions sont-elles utilisées comme contrôle de flux fréquent ?** Pas d’exception comme contrôle normal.

- **Les erreurs sont-elles avalées, transformées en succès ou masquées par un repli ?** Pas de repli ni commande ignorée ajoutée.

- **Les journaux construisent-ils des chaînes ou parcourent-ils des données dans le chemin courant ?** Aucun journal.

- **Les contrôles identiques sont-ils répétés à plusieurs couches sans changement intermédiaire ?** Booléen fourni par le dispatch.

- **Les validations nécessaires sont-elles placées au bon niveau ?** Signal dans la puce, exécution sonore dans la machine.

### Bloc 19 — Cohérence après réorganisation

- **Tous les appelants, namespaces, références et projets suivent-ils les déplacements ?** Deux branches du dispatch adaptées à SetSoundRunning.

- **Les anciens chemins et doublons sont-ils effectivement retirés ?** Anciennes méthodes StartSound/StopSound retirées ; fichier Processor déjà supprimé.

- **Les contrats publics restent-ils cohérents et limités au nécessaire ?** Helper privé, API externe inchangée.

- **La documentation décrit-elle le fonctionnement conservé ?** Fusion et séparation documentées ; aucun test ou build exécuté.

## Fichier : Services/Interrupts/Smpc.Interrupt.cs — supprimé

RequestNmi transmettait uniquement au bus RequestMasterNmi, sans état, validation ou effet supplémentaire. Le seul appel du dispatch utilise directement ce même signal ; ordre, durée de commande et garde de génération conservés. Le helper, son fichier et le dossier devenu vide sont retirés. Aucun gain mesuré annoncé ; aucun test ou build exécuté.

## Fichier : Services/Peripheral/Smpc.Peripheral.Direct.cs

### Bloc 1 — Responsabilité et emplacement

- **Le fichier représente-t-il une responsabilité clairement définie ?** Oui : état des pins des ports directs et validation du latch externe.

- **Appartient-il à la machine, à une puce, à un module intégré ou à un service commun ?** À SMPC.

- **Contient-il des comportements propres à d’autres machines qui devraient être séparés ?** Non.

- **Respecte-t-il les API publiques et le sens des dépendances ?** Ports fournis par ISmpcBus ; machine assemble les périphériques.

### Bloc 2 — Utilité réelle

- **Le fichier et ses méthodes sont-ils effectivement utilisés ?** ReadByte/WriteByte et machine vidéo utilisent ces traitements.

- **Existe-t-il une ancienne implémentation, un chemin abandonné ou une fonctionnalité dupliquée ?** Pas de chemin mort.

- **Certains paramètres, champs, résultats ou calculs ne servent-ils plus ?** Sélection, direction, latch et octets de port servent aux pins.

- **Les variantes et conditions de compilation ont-elles encore un consommateur ?** Pas de condition de compilation.

### Bloc 3 — Découpage et nommage

- **Le nom décrit-il précisément le contenu ?** Oui.

- **Les méthodes regroupées travaillent-elles sur la même responsabilité ?** Deux vues du même état matériel des ports.

- **Certains fichiers fragmentent-ils artificiellement une seule opération ?** Corps commun pour les deux ports.

- **Les namespaces, noms de types et visibilité correspondent-ils à leur propriétaire ?** Propriété publique de signal ; calcul de port privé.

- **Les fichiers sont-ils rangés dans les dossiers correspondant à leur responsabilité ?** Services/Peripheral convient.

- **Les textes et valeurs en brut sont-ils isolés dans des ressources ou des constantes ?** Correction : positions de paquet/ports nommées ; masques existants réutilisés.

- **Les traductions sont-elles existantes pour tous les textes visibles par l’utilisateur ainsi que pour les messages d’erreur et de log ?** Aucun texte.

### Bloc 4 — Parcours complet des appels

- **Qui appelle cette méthode, combien de fois et pour quelle quantité de travail ?** Actualisation aux lectures/écritures concernées ; ExternalLatchEnable aux événements vidéo.

- **Traverse-t-on des wrappers, interfaces, delegates ou conversions successifs sans nécessité ?** Accès source direct, pas de capture ni conversion intermédiaire.

- **Une opération est-elle envoyée au mauvais composant, puis reroutée ?** Machine fournit le port et applique le latch vidéo.

- **Plusieurs chemins réalisent-ils la même opération différemment ?** Deux ports via le même helper.

- **Les callbacks provoquent-ils des retours ou des appels réentrants inattendus ?** Pas de callback de contrôle dans le calcul.

### Bloc 5 — Méthodes et traitements

- **Les préconditions et effets sont-ils clairement identifiables ?** Choix port, sélection directe, direction/latch puis combinaison des pins.

- **Plusieurs méthodes ne font-elles que transmettre les mêmes arguments ?** Pas de simple transmission.

- **Peut-on fusionner un enchaînement toujours exécuté ensemble ?** Le calcul est déjà commun aux ports.

- **À l’inverse, un traitement fréquent embarque-t-il des cas rares qui devraient être isolés ?** Branches de protocole TH/3-wire distinctes.

- **Les valeurs retournées évitent-elles de refaire une recherche ou un calcul ?** Pins écrits directement dans le registre final.

### Bloc 6 — Boucles et progression

- **Chaque boucle produit-elle une progression utile ?** Aucune boucle.

- **Recommence-t-elle un parcours déjà effectué ?** Non.

- **Contient-elle des recherches imbriquées, scans complets ou recalculs évitables ?** Pas de scan.

- **Les bornes, sorties, reprises et compteurs sont-ils corrects ?** Index fourni par les deux adresses valides ; tableau de port fixe de 256 octets.

- **Une liste est-elle reparcourue pour retrouver une information déjà disponible ?** Pas de liste.

### Bloc 7 — Fréquence et regroupement du travail

- **Le traitement est-il exécuté par instruction, accès mémoire, échantillon, ligne ou image ?** Par accès de registre concerné.

- **Cette granularité est-elle nécessaire ?** Oui, entrée périphérique courante doit être visible.

- **Peut-on préparer une fois puis traiter plusieurs éléments ?** Calcul court, sans collecte INTBACK.

- **Les initialisations, acquisitions et validations stables peuvent-elles vivre pendant tout le lot ?** Source conservée par la machine.

- **Les frontières de lot préservent-elles les interactions matérielles attendues ?** Accès direct n’utilise pas une capture ancienne.

### Bloc 8 — Calculs et états redondants

- **Recalcule-t-on une valeur dont les entrées n’ont pas changé ?** Recalcul aux accès nécessaires, car les entrées peuvent changer.

- **Relit-on plusieurs fois les mêmes registres, propriétés ou configurations ?** Span source obtenu une fois.

- **Maintient-on plusieurs copies d’une information sans nécessité ?** Latch CPU et pins externes distincts.

- **Les recalculs et notifications sont-ils déclenchés uniquement par les changements pertinents ?** Registre effectif mis à jour à l’accès.

- **Les états dérivés sont-ils invalidés précisément ?** Changement de direction/sélection réévalue les pins.

### Bloc 9 — Accès mémoire et bus

- **La RAM ordinaire emprunte-t-elle un chemin direct approprié ?** Accès direct aux tableaux.

- **Les accès aux registres matériels conservent-ils leurs effets ?** Les bits de sortie viennent du latch ; les entrées des pins ; masque sept bits final.

- **Les traductions d’adresse, masques, miroirs, alignements et tailles sont-ils corrects ?** Indices nommés, mêmes valeurs ; TH effectif dépend de sélection et direction.

- **Les lectures ou écritures sont-elles répétées, fractionnées ou converties inutilement ?** Pas de copie.

- **Les transferts contigus peuvent-ils utiliser les opérations par blocs existantes ?** Pas de transfert par blocs à ajouter.

### Bloc 10 — Copies, conversions et allocations

- **Existe-t-il des copies de buffers ou d’état évitables ?** Aucune copie.

- **Les conversions de types, formats ou boutismes sont-elles répétées ?** Extraction de nibbles par shifts/masques.

- **Des tableaux, listes, delegates ou objets sont-ils créés dans les chemins fréquents ?** Aucune allocation de tas.

- **Les capacités et buffers sont-ils réutilisés correctement ?** Buffer source réutilisé.

- **Un résultat peut-il être écrit directement dans sa destination finale ?** Pins écrits dans PortDataRegisters.

### Bloc 11 — Caches et réutilisation

- **Les clés représentent-elles toutes les conditions nécessaires, sans variations artificielles ?** Pas de cache.

- **Recherche-t-on les données ou traductions existantes avant de les reconstruire ?** Les données source actuelles sont relues.

- **Des entrées identiques ou des régions recouvrantes dupliquent-elles le stockage ?** Pas de capture supplémentaire.

- **Les invalidations sont-elles trop larges ou trop fréquentes ?** Pas d’invalidation de cache.

- **Les évictions provoquent-elles un cycle de reconstruction du travail encore utile ?** Pas d’éviction.

- **Les index correspondent-ils aux éléments réellement disponibles ?** Indices 0..3 dans le tableau fixe ; Size ne borne pas les pins directs, notamment le pistolet dont la taille INTBACK est un octet.

### Bloc 12 — Files, FIFO et saturation

- **Capacités, occupation, producteurs et consommateurs sont-ils cohérents ?** Pas de FIFO.

- **Une saturation entraîne-t-elle une perte silencieuse, un écrasement ou une boucle ?** Pas de saturation.

- **Les données consommées sont-elles retirées exactement une fois ?** Pas de donnée consommée par lecture directe.

- **Les données en attente conservent-elles leur ordre et leur durée de vie ?** Pins source restent disponibles.

- **Les traitements reprennent-ils correctement après saturation, annulation ou interruption ?** Reset remet latches/directions ; source externe reste possédée par la machine.

### Bloc 13 — Temps émulé et ordonnancement

- **Les cycles sont-ils comptés une seule fois, sans oubli ni double débit ?** Aucun cycle débité ici.

- **Les reliquats et dépassements sont-ils conservés correctement ?** Pas de reliquat local.

- **Recalcule-t-on inutilement les prochaines échéances ?** Aucune échéance.

- **Des barrières logicielles imposent-elles des sorties ou attentes évitables ?** Pas d’attente.

- **Les événements sont-ils délivrés au bon moment et dans le bon ordre ?** Entrées courantes et sortie CPU combinées au moment de l’accès.

- **La taille d’un bloc est-elle artificiellement confondue avec un quantum indivisible ?** Pas de quantum imposé.

### Bloc 14 — Synchronisation et propriété

- **Chaque état mutable appartient-il à la bonne instance ?** Latches et registres d’instance ; source empruntée.

- **Les puces restent-elles sur le thread machine dans le mode retenu ?** Parcours machine.

- **Y a-t-il des verrous, opérations atomiques ou attentes inutiles sur des données exclusivement locales ?** Aucun verrou.

- **Des ressources sont-elles acquises et libérées à répétition sans changement de propriétaire ?** Aucune ressource externe acquise.

- **Les échanges entre threads ont-ils une publication et une consommation clairement définies ?** Pas de publication interthread.

### Bloc 15 — Dépendances et possibilités de traitement groupé

- **Quelles opérations dépendent réellement du résultat précédent ?** Sélection/direction avant calcul des pins ; pins avant écriture du registre.

- **Quelles opérations indépendantes sont inutilement sérialisées ?** Pas de travail indépendant bloqué.

- **Peut-on regrouper ou vectoriser certains calculs sans changer leurs résultats ?** Pas de SIMD utile.

- **Peut-on différer une publication jusqu’à sa consommation effective ?** Résultat immédiatement visible au port.

- **Les changements préservent-ils les arrondis, saturations, débordements et effets matériels ?** Nommage seul des indices ; protocoles et valeurs conservés.

### Bloc 16 — Contrats des helpers et du dynarec

- **Les lectures, écritures et effets déclarés correspondent-ils au traitement réel ?** Effet de lecture/écriture des pins explicite.

- **Des effets trop larges détruisent-ils inutilement les valeurs conservées ?** Aucune modification du port source.

- **Les continuations et sorties reprennent-elles au bon endroit, sans refaire un effet déjà appliqué ?** Aucune collecte rejouée lors d’une lecture directe.

- **Les changements de contexte provoquent-ils des sorties nécessaires ou artificielles ?** Pas de contexte natif.

- **Des replis interprétés subsistent-ils pour compenser une limite logicielle évitable ?** Pas de dynarec lié à ce calcul.

### Bloc 17 — Cycle de vie et ressources

- **Initialisation, reset, restauration et arrêt rétablissent-ils des états cohérents ?** Reset retire les latches et directions internes ; source externe conservée.

- **Les abonnements, handles, mappings et buffers sont-ils libérés exactement une fois ?** Aucun handle.

- **Des caches sont-ils vidés alors que leur contenu reste valide ?** Pas de cache vidé.

- **Un reset partiel détruit-il inutilement des ressources coûteuses ?** Tableaux réutilisés.

- **Une ancienne référence peut-elle survivre à une reconfiguration ?** Bus emprunté reste celui de l’instance.

### Bloc 18 — Erreurs et diagnostics

- **Les exceptions sont-elles utilisées comme contrôle de flux fréquent ?** Pas d’exception comme contrôle normal.

- **Les erreurs sont-elles avalées, transformées en succès ou masquées par un repli ?** Valeur par défaut d’identification existante conservée ; aucune nouvelle approximation ajoutée.

- **Les journaux construisent-ils des chaînes ou parcourent-ils des données dans le chemin courant ?** Aucun journal.

- **Les contrôles identiques sont-ils répétés à plusieurs couches sans changement intermédiaire ?** Index interne borné par les adresses de port ; paquet fixe fourni par le contrat.

- **Les validations nécessaires sont-elles placées au bon niveau ?** Interprétation des pins dans la puce, construction du périphérique dans la machine.

### Bloc 19 — Cohérence après réorganisation

- **Tous les appelants, namespaces, références et projets suivent-ils les déplacements ?** Constantes et usages adaptés ensemble.

- **Les anciens chemins et doublons sont-ils effectivement retirés ?** Indices bruts ciblés retirés.

- **Les contrats publics restent-ils cohérents et limités au nécessaire ?** API publique de latch inchangée.

- **La documentation décrit-elle le fonctionnement conservé ?** Modes directs et distinction Size/pins décrits ; tests existants consultés sans exécution.

## Fichier : Services/Peripheral/Smpc.Peripheral.Intback.cs

### Bloc 1 — Responsabilité et emplacement

- **Le fichier représente-t-il une responsabilité clairement définie ?** Oui : capturer puis présenter les données périphériques INTBACK.

- **Appartient-il à la machine, à une puce, à un module intégré ou à un service commun ?** À SMPC.

- **Contient-il des comportements propres à d’autres machines qui devraient être séparés ?** Non.

- **Respecte-t-il les API publiques et le sens des dépendances ?** Bus abstrait pour la collecte ; machine fournit les paquets.

### Bloc 2 — Utilité réelle

- **Le fichier et ses méthodes sont-ils effectivement utilisés ?** Timing collecte ; Intback appelle IntbackPeripheral ; copie utilisée pour les deux ports.

- **Existe-t-il une ancienne implémentation, un chemin abandonné ou une fonctionnalité dupliquée ?** Pas de chemin mort.

- **Certains paramètres, champs, résultats ou calculs ne servent-ils plus ?** Offsets, tailles, modes et durée de collecte sont consommés.

- **Les variantes et conditions de compilation ont-elles encore un consommateur ?** Pas de condition de compilation.

### Bloc 3 — Découpage et nommage

- **Le nom décrit-il précisément le contenu ?** Oui.

- **Les méthodes regroupées travaillent-elles sur la même responsabilité ?** Capture et drainage du même protocole.

- **Certains fichiers fragmentent-ils artificiellement une seule opération ?** Helper commun de capture et copie pour les deux ports.

- **Les namespaces, noms de types et visibilité correspondent-ils à leur propriétaire ?** Méthodes privées.

- **Les fichiers sont-ils rangés dans les dossiers correspondant à leur responsabilité ?** Services/Peripheral convient.

- **Les textes et valeurs en brut sont-ils isolés dans des ressources ou des constantes ?** Indices de ports nommés ; modes, tailles et statuts déjà nommés.

- **Les traductions sont-elles existantes pour tous les textes visibles par l’utilisateur ainsi que pour les messages d’erreur et de log ?** Aucun texte.

### Bloc 4 — Parcours complet des appels

- **Qui appelle cette méthode, combien de fois et pour quelle quantité de travail ?** Une capture par transaction ; une copie par paquet de réponse.

- **Traverse-t-on des wrappers, interfaces, delegates ou conversions successifs sans nécessité ?** Le bus copie directement dans la capture ; pas de parseur de média.

- **Une opération est-elle envoyée au mauvais composant, puis reroutée ?** Non.

- **Plusieurs chemins réalisent-ils la même opération différemment ?** Deux ports via les mêmes helpers.

- **Les callbacks provoquent-ils des retours ou des appels réentrants inattendus ?** CompletePeripheralCollection notifie après les deux lectures ; route machine marque le frame comme lu.

### Bloc 5 — Méthodes et traitements

- **Les préconditions et effets sont-ils clairement identifiables ?** Capture bornée selon le mode ; copie bornée selon l’espace de sortie.

- **Plusieurs méthodes ne font-elles que transmettre les mêmes arguments ?** Les helpers réalisent capture, bornage et progression.

- **Peut-on fusionner un enchaînement toujours exécuté ensemble ?** Traitement commun déjà partagé entre ports.

- **À l’inverse, un traitement fréquent embarque-t-il des cas rares qui devraient être isolés ?** Mode sans collecte sort avant l’appel bus.

- **Les valeurs retournées évitent-elles de refaire une recherche ou un calcul ?** Nombre copié retourne l’offset pour placer le deuxième port sans recherche.

### Bloc 6 — Boucles et progression

- **Chaque boucle produit-elle une progression utile ?** Pas de boucle octet par octet ajoutée.

- **Recommence-t-elle un parcours déjà effectué ?** Pas de nouvelle lecture du bus à chaque continuation.

- **Contient-elle des recherches imbriquées, scans complets ou recalculs évitables ?** Pas de scan.

- **Les bornes, sorties, reprises et compteurs sont-ils corrects ?** count = min(reste port, espace sortie) ; offset avance du nombre copié.

- **Une liste est-elle reparcourue pour retrouver une information déjà disponible ?** Capture n’est pas reparcourue pour retrouver le prochain octet.

### Bloc 7 — Fréquence et regroupement du travail

- **Le traitement est-il exécuté par instruction, accès mémoire, échantillon, ligne ou image ?** Une collecte puis réponses par blocs de 32 octets.

- **Cette granularité est-elle nécessaire ?** Oui.

- **Peut-on préparer une fois puis traiter plusieurs éléments ?** CopyTo utilise les spans contigus.

- **Les initialisations, acquisitions et validations stables peuvent-elles vivre pendant tout le lot ?** Captures conservées pendant la transaction.

- **Les frontières de lot préservent-elles les interactions matérielles attendues ?** Les continuations drainent les mêmes données, pas de nouvel état hôte mélangé.

### Bloc 8 — Calculs et états redondants

- **Recalcule-t-on une valeur dont les entrées n’ont pas changé ?** Modes capturés par commande.

- **Relit-on plusieurs fois les mêmes registres, propriétés ou configurations ?** Sortie et champs locaux, aucun fournisseur relu pour les copies.

- **Maintient-on plusieurs copies d’une information sans nécessité ?** Source et capture ont des durées différentes.

- **Les recalculs et notifications sont-ils déclenchés uniquement par les changements pertinents ?** CollectionKnown établi à la fin de la transaction pour son anticipation suivante.

- **Les états dérivés sont-ils invalidés précisément ?** Nouvelle collecte remet offsets ; reset retire la connaissance temporelle.

### Bloc 9 — Accès mémoire et bus

- **La RAM ordinaire emprunte-t-elle un chemin direct approprié ?** Copie directe vers les captures puis Output.

- **Les accès aux registres matériels conservent-ils leurs effets ?** Statut conserve premier paquet, restant, bouton reset et modes.

- **Les traductions d’adresse, masques, miroirs, alignements et tailles sont-ils corrects ?** 15/255 octets au plus dans 256 ; sortie bornée à 32.

- **Les lectures ou écritures sont-elles répétées, fractionnées ou converties inutilement ?** Deux copies nécessaires de domaines différents, pas une copie de tampon en plus.

- **Les transferts contigus peuvent-ils utiliser les opérations par blocs existantes ?** CopyTo existant.

### Bloc 10 — Copies, conversions et allocations

- **Existe-t-il des copies de buffers ou d’état évitables ?** Pas de tableau temporaire.

- **Les conversions de types, formats ou boutismes sont-elles répétées ?** Aucune conversion du payload.

- **Des tableaux, listes, delegates ou objets sont-ils créés dans les chemins fréquents ?** Aucune allocation de tas par collecte dans la puce.

- **Les capacités et buffers sont-ils réutilisés correctement ?** Captures et Output réutilisés.

- **Un résultat peut-il être écrit directement dans sa destination finale ?** Bus et copie écrivent dans leurs destinations finales.

### Bloc 11 — Caches et réutilisation

- **Les clés représentent-elles toutes les conditions nécessaires, sans variations artificielles ?** Capture liée à la transaction et aux modes.

- **Recherche-t-on les données ou traductions existantes avant de les reconstruire ?** Continuations réutilisent les captures.

- **Des entrées identiques ou des régions recouvrantes dupliquent-elles le stockage ?** Pas de duplication de capture par réponse.

- **Les invalidations sont-elles trop larges ou trop fréquentes ?** Nouvelle transaction recapture ; reset annule.

- **Les évictions provoquent-elles un cycle de reconstruction du travail encore utile ?** Pas d’éviction.

- **Les index correspondent-ils aux éléments réellement disponibles ?** Offset/Size bornés à la capture et en restauration.

### Bloc 12 — Files, FIFO et saturation

- **Capacités, occupation, producteurs et consommateurs sont-ils cohérents ?** Deux captures, drainées port 1 puis port 2.

- **Une saturation entraîne-t-elle une perte silencieuse, un écrasement ou une boucle ?** Saturation de sortie provoque attente de continuation, pas perte de données.

- **Les données consommées sont-elles retirées exactement une fois ?** Offset avancé exactement du nombre copié.

- **Les données en attente conservent-elles leur ordre et leur durée de vie ?** Ordre intégral conservé entre réponses.

- **Les traitements reprennent-ils correctement après saturation, annulation ou interruption ?** Break/timeout/reset quittent la transaction ; nouveau latch repris par le scheduler corrigé.

### Bloc 13 — Temps émulé et ordonnancement

- **Les cycles sont-ils comptés une seule fois, sans oubli ni double débit ?** Pas de cycle débité ici.

- **Les reliquats et dépassements sont-ils conservés correctement ?** ElapsedMicroseconds sert à mesurer la durée émulée de collecte.

- **Recalcule-t-on inutilement les prochaines échéances ?** CollectionDuration utilisée par l’anticipation existante.

- **Des barrières logicielles imposent-elles des sorties ou attentes évitables ?** Pas d’attente de thread.

- **Les événements sont-ils délivrés au bon moment et dans le bon ordre ?** Capture à l’événement prévu ; réponses après timing de commande.

- **La taille d’un bloc est-elle artificiellement confondue avec un quantum indivisible ?** Un paquet ne rend pas la transaction entière indivisible.

### Bloc 14 — Synchronisation et propriété

- **Chaque état mutable appartient-il à la bonne instance ?** Captures d’instance ; source possédée par la machine.

- **Les puces restent-elles sur le thread machine dans le mode retenu ?** Parcours machine.

- **Y a-t-il des verrous, opérations atomiques ou attentes inutiles sur des données exclusivement locales ?** Aucun verrou.

- **Des ressources sont-elles acquises et libérées à répétition sans changement de propriétaire ?** Aucun média ou handle possédé.

- **Les échanges entre threads ont-ils une publication et une consommation clairement définies ?** Pas de publication interthread.

### Bloc 15 — Dépendances et possibilités de traitement groupé

- **Quelles opérations dépendent réellement du résultat précédent ?** Capture avant drainage ; port 1 avant port 2 ; statut après copie.

- **Quelles opérations indépendantes sont inutilement sérialisées ?** Les deux ports sont lus une fois, sans sérialisation additionnelle.

- **Peut-on regrouper ou vectoriser certains calculs sans changer leurs résultats ?** Copies groupées existantes.

- **Peut-on différer une publication jusqu’à sa consommation effective ?** Statut et contenu doivent être prêts avant IRQ du service de commande.

- **Les changements préservent-ils les arrondis, saturations, débordements et effets matériels ?** Indices nommés seulement ; ordre, modes et statuts conservés.

### Bloc 16 — Contrats des helpers et du dynarec

- **Les lectures, écritures et effets déclarés correspondent-ils au traitement réel ?** Effets de capture, offset et statut explicites.

- **Des effets trop larges détruisent-ils inutilement les valeurs conservées ?** Pas d’invalidation native ajoutée.

- **Les continuations et sorties reprennent-elles au bon endroit, sans refaire un effet déjà appliqué ?** Continuation reprend l’offset, sans recapture.

- **Les changements de contexte provoquent-ils des sorties nécessaires ou artificielles ?** Pas de contexte natif.

- **Des replis interprétés subsistent-ils pour compenser une limite logicielle évitable ?** Pas de dynarec lié à ce protocole.

### Bloc 17 — Cycle de vie et ressources

- **Initialisation, reset, restauration et arrêt rétablissent-ils des états cohérents ?** Nouvelle collecte réinitialise ; contexte conserve un paquet partiel ; reset efface les captures.

- **Les abonnements, handles, mappings et buffers sont-ils libérés exactement une fois ?** Aucun handle.

- **Des caches sont-ils vidés alors que leur contenu reste valide ?** Capture périmée remplacée à la transaction suivante.

- **Un reset partiel détruit-il inutilement des ressources coûteuses ?** Tableaux conservés.

- **Une ancienne référence peut-elle survivre à une reconfiguration ?** Aucune référence vers des puces externes.

### Bloc 18 — Erreurs et diagnostics

- **Les exceptions sont-elles utilisées comme contrôle de flux fréquent ?** Longueur bus bornée sans exception de contrôle.

- **Les erreurs sont-elles avalées, transformées en succès ou masquées par un repli ?** Aucune réponse hors capacité ; mode réservé conserve son comportement sans collecte.

- **Les journaux construisent-ils des chaînes ou parcourent-ils des données dans le chemin courant ?** Aucun journal.

- **Les contrôles identiques sont-ils répétés à plusieurs couches sans changement intermédiaire ?** Mode borne la demande ; longueur bus borne ce qui est copié.

- **Les validations nécessaires sont-elles placées au bon niveau ?** Protocole dans la puce, construction de données dans la machine.

### Bloc 19 — Cohérence après réorganisation

- **Tous les appelants, namespaces, références et projets suivent-ils les déplacements ?** Indices de ports adaptés.

- **Les anciens chemins et doublons sont-ils effectivement retirés ?** Pas de chemin de collecte concurrent ajouté.

- **Les contrats publics restent-ils cohérents et limités au nécessaire ?** Helpers privés.

- **La documentation décrit-elle le fonctionnement conservé ?** Capture et continuations décrites ; tests existants consultés sans exécution.

## Fichier : Services/Registers/Smpc.Register.Read.cs

### Bloc 1 — Responsabilité et emplacement

- **Le fichier représente-t-il une responsabilité clairement définie ?** Oui : lecture des registres SMPC.

- **Appartient-il à la machine, à une puce, à un module intégré ou à un service commun ?** À la puce.

- **Contient-il des comportements propres à d’autres machines qui devraient être séparés ?** Non.

- **Respecte-t-il les API publiques et le sens des dépendances ?** Entrées publiques raccordées par les bus CPU/DMA Saturn.

### Bloc 2 — Utilité réelle

- **Le fichier et ses méthodes sont-ils effectivement utilisés ?** ReadByte/Word/Long sont raccordés aux largeurs d’accès mémoire.

- **Existe-t-il une ancienne implémentation, un chemin abandonné ou une fonctionnalité dupliquée ?** Pas de chemin mort.

- **Certains paramètres, champs, résultats ou calculs ne servent-ils plus ?** Adresse et valeur des ports nécessaires.

- **Les variantes et conditions de compilation ont-elles encore un consommateur ?** Pas de condition de compilation.

### Bloc 3 — Découpage et nommage

- **Le nom décrit-il précisément le contenu ?** Oui.

- **Les méthodes regroupées travaillent-elles sur la même responsabilité ?** Lecture d’un même bloc de registres.

- **Certains fichiers fragmentent-ils artificiellement une seule opération ?** Les largeurs non gérées gardent leurs entrées de bus, sans faux découpage en octets.

- **Les namespaces, noms de types et visibilité correspondent-ils à leur propriétaire ?** Méthodes publiques du port.

- **Les fichiers sont-ils rangés dans les dossiers correspondant à leur responsabilité ?** Services/Registers convient.

- **Les textes et valeurs en brut sont-ils isolés dans des ressources ou des constantes ?** Adresses, masques et index nommés.

- **Les traductions sont-elles existantes pour tous les textes visibles par l’utilisateur ainsi que pour les messages d’erreur et de log ?** Aucun texte.

### Bloc 4 — Parcours complet des appels

- **Qui appelle cette méthode, combien de fois et pour quelle quantité de travail ?** Un appel par accès CPU/DMA ; actualisation des pins pour les deux ports.

- **Traverse-t-on des wrappers, interfaces, delegates ou conversions successifs sans nécessité ?** Mapping direct vers le tableau ; pas de banque générique.

- **Une opération est-elle envoyée au mauvais composant, puis reroutée ?** Base d’adresse décodée dans Saturn, offsets dans SMPC.

- **Plusieurs chemins réalisent-ils la même opération différemment ?** CPU et DMA utilisent les mêmes méthodes.

- **Les callbacks provoquent-ils des retours ou des appels réentrants inattendus ?** UpdateDirectPort ne déclenche pas de callback externe.

### Bloc 5 — Méthodes et traitements

- **Les préconditions et effets sont-ils clairement identifiables ?** Miroir 0x7f, adresses paires à zéro, ports actualisés avant lecture.

- **Plusieurs méthodes ne font-elles que transmettre les mêmes arguments ?** L’API réalise décodage et effets de port.

- **Peut-on fusionner un enchaînement toujours exécuté ensemble ?** Décodage des deux ports déjà commun.

- **À l’inverse, un traitement fréquent embarque-t-il des cas rares qui devraient être isolés ?** Chemin port isolé avant le switch courant.

- **Les valeurs retournées évitent-elles de refaire une recherche ou un calcul ?** Valeur retournée directement.

### Bloc 6 — Boucles et progression

- **Chaque boucle produit-elle une progression utile ?** Aucune boucle.

- **Recommence-t-elle un parcours déjà effectué ?** Non.

- **Contient-elle des recherches imbriquées, scans complets ou recalculs évitables ?** Pas de scan.

- **Les bornes, sorties, reprises et compteurs sont-ils corrects ?** Masquage puis décalage donne un index dans 64 octets.

- **Une liste est-elle reparcourue pour retrouver une information déjà disponible ?** Pas de liste.

### Bloc 7 — Fréquence et regroupement du travail

- **Le traitement est-il exécuté par instruction, accès mémoire, échantillon, ligne ou image ?** Par accès de registre.

- **Cette granularité est-elle nécessaire ?** Oui.

- **Peut-on préparer une fois puis traiter plusieurs éléments ?** Aucune reconstruction de sortie à la lecture.

- **Les initialisations, acquisitions et validations stables peuvent-elles vivre pendant tout le lot ?** Registres réutilisés.

- **Les frontières de lot préservent-elles les interactions matérielles attendues ?** Pins courantes visibles au moment de lecture.

### Bloc 8 — Calculs et états redondants

- **Recalcule-t-on une valeur dont les entrées n’ont pas changé ?** Pas de calcul récurrent hors accès.

- **Relit-on plusieurs fois les mêmes registres, propriétés ou configurations ?** Un seul chargement de registre.

- **Maintient-on plusieurs copies d’une information sans nécessité ?** Pas de copie parallèle.

- **Les recalculs et notifications sont-ils déclenchés uniquement par les changements pertinents ?** Actualisation des seuls ports concernés.

- **Les états dérivés sont-ils invalidés précisément ?** Pas de cache.

### Bloc 9 — Accès mémoire et bus

- **La RAM ordinaire emprunte-t-elle un chemin direct approprié ?** Tableau direct.

- **Les accès aux registres matériels conservent-ils leurs effets ?** Lecture PDR actualise entrées/sorties ; autres lectures n’exécutent pas de commande.

- **Les traductions d’adresse, masques, miroirs, alignements et tailles sont-ils corrects ?** Plages OREG/SR/SF/PDR conformes aux constantes et aux accesseurs.

- **Les lectures ou écritures sont-elles répétées, fractionnées ou converties inutilement ?** Une lecture, pas de copie.

- **Les transferts contigus peuvent-ils utiliser les opérations par blocs existantes ?** Pas de transfert par blocs à ajouter.

### Bloc 10 — Copies, conversions et allocations

- **Existe-t-il des copies de buffers ou d’état évitables ?** Aucune copie.

- **Les conversions de types, formats ou boutismes sont-elles répétées ?** Conversion d’adresse vers index seulement.

- **Des tableaux, listes, delegates ou objets sont-ils créés dans les chemins fréquents ?** Aucune allocation de tas.

- **Les capacités et buffers sont-ils réutilisés correctement ?** Tableau réutilisé.

- **Un résultat peut-il être écrit directement dans sa destination finale ?** Résultat direct.

### Bloc 11 — Caches et réutilisation

- **Les clés représentent-elles toutes les conditions nécessaires, sans variations artificielles ?** Pas de cache.

- **Recherche-t-on les données ou traductions existantes avant de les reconstruire ?** Sorties déjà préparées par les commandes.

- **Des entrées identiques ou des régions recouvrantes dupliquent-elles le stockage ?** Pas de table supplémentaire.

- **Les invalidations sont-elles trop larges ou trop fréquentes ?** Pas d’invalidation.

- **Les évictions provoquent-elles un cycle de reconstruction du travail encore utile ?** Pas d’éviction.

- **Les index correspondent-ils aux éléments réellement disponibles ?** Index borné par masque et plages.

### Bloc 12 — Files, FIFO et saturation

- **Capacités, occupation, producteurs et consommateurs sont-ils cohérents ?** Pas de consommation de FIFO par lecture.

- **Une saturation entraîne-t-elle une perte silencieuse, un écrasement ou une boucle ?** Pas de saturation.

- **Les données consommées sont-elles retirées exactement une fois ?** Lecture ne modifie pas les offsets de capture INTBACK.

- **Les données en attente conservent-elles leur ordre et leur durée de vie ?** Contenu de sortie conservé jusqu’à nouvelle réponse.

- **Les traitements reprennent-ils correctement après saturation, annulation ou interruption ?** Reset remet les registres.

### Bloc 13 — Temps émulé et ordonnancement

- **Les cycles sont-ils comptés une seule fois, sans oubli ni double débit ?** Aucun cycle débité ici.

- **Les reliquats et dépassements sont-ils conservés correctement ?** Pas de reliquat local.

- **Recalcule-t-on inutilement les prochaines échéances ?** Aucune échéance.

- **Des barrières logicielles imposent-elles des sorties ou attentes évitables ?** Pas d’attente.

- **Les événements sont-ils délivrés au bon moment et dans le bon ordre ?** Lecture des valeurs disponibles, pas d’exécution anticipée.

- **La taille d’un bloc est-elle artificiellement confondue avec un quantum indivisible ?** Pas de quantum imposé.

### Bloc 14 — Synchronisation et propriété

- **Chaque état mutable appartient-il à la bonne instance ?** Registres d’instance.

- **Les puces restent-elles sur le thread machine dans le mode retenu ?** Parcours machine.

- **Y a-t-il des verrous, opérations atomiques ou attentes inutiles sur des données exclusivement locales ?** Aucun verrou.

- **Des ressources sont-elles acquises et libérées à répétition sans changement de propriétaire ?** Aucune ressource externe.

- **Les échanges entre threads ont-ils une publication et une consommation clairement définies ?** Pas de publication interthread.

### Bloc 15 — Dépendances et possibilités de traitement groupé

- **Quelles opérations dépendent réellement du résultat précédent ?** Pins actualisées avant lecture PDR.

- **Quelles opérations indépendantes sont inutilement sérialisées ?** Pas de travail indépendant bloqué.

- **Peut-on regrouper ou vectoriser certains calculs sans changer leurs résultats ?** Pas de SIMD applicable.

- **Peut-on différer une publication jusqu’à sa consommation effective ?** Retour immédiat au bus.

- **Les changements préservent-ils les arrondis, saturations, débordements et effets matériels ?** Largeurs 16/32 sans données conservées ; aucun accès octet artificiel ajouté.

### Bloc 16 — Contrats des helpers et du dynarec

- **Les lectures, écritures et effets déclarés correspondent-ils au traitement réel ?** Lectures et effets de pins limités.

- **Des effets trop larges détruisent-ils inutilement les valeurs conservées ?** Aucun effacement de statut à la lecture.

- **Les continuations et sorties reprennent-elles au bon endroit, sans refaire un effet déjà appliqué ?** Pas d’effet de commande rejoué.

- **Les changements de contexte provoquent-ils des sorties nécessaires ou artificielles ?** Pas de contexte natif.

- **Des replis interprétés subsistent-ils pour compenser une limite logicielle évitable ?** Pas de dynarec lié à ce port.

### Bloc 17 — Cycle de vie et ressources

- **Initialisation, reset, restauration et arrêt rétablissent-ils des états cohérents ?** Registres initialisés/reset ; contexte sauvegarde le tableau.

- **Les abonnements, handles, mappings et buffers sont-ils libérés exactement une fois ?** Aucun handle.

- **Des caches sont-ils vidés alors que leur contenu reste valide ?** Pas de cache vidé.

- **Un reset partiel détruit-il inutilement des ressources coûteuses ?** Tableau conservé.

- **Une ancienne référence peut-elle survivre à une reconfiguration ?** Pas de référence externe gardée ici.

### Bloc 18 — Erreurs et diagnostics

- **Les exceptions sont-elles utilisées comme contrôle de flux fréquent ?** Pas d’exception comme contrôle normal.

- **Les erreurs sont-elles avalées, transformées en succès ou masquées par un repli ?** Accès non lus retourne zéro, comportement existant conservé.

- **Les journaux construisent-ils des chaînes ou parcourent-ils des données dans le chemin courant ?** Aucun journal.

- **Les contrôles identiques sont-ils répétés à plusieurs couches sans changement intermédiaire ?** Masque/parité/plages avant indexation.

- **Les validations nécessaires sont-elles placées au bon niveau ?** Port dans la puce, base mémoire dans la machine.

### Bloc 19 — Cohérence après réorganisation

- **Tous les appelants, namespaces, références et projets suivent-ils les déplacements ?** Aucun déplacement effectué.

- **Les anciens chemins et doublons sont-ils effectivement retirés ?** Pas de doublon créé.

- **Les contrats publics restent-ils cohérents et limités au nécessaire ?** API de bus conservée.

- **La documentation décrit-elle le fonctionnement conservé ?** Registres et largeurs décrits ; tests existants consultés sans exécution.

## Fichier : Services/Registers/Smpc.Register.Write.cs

### Bloc 1 — Responsabilité et emplacement

- **Le fichier représente-t-il une responsabilité clairement définie ?** Oui : écriture des registres et transitions associées.

- **Appartient-il à la machine, à une puce, à un module intégré ou à un service commun ?** À SMPC.

- **Contient-il des comportements propres à d’autres machines qui devraient être séparés ?** Non.

- **Respecte-t-il les API publiques et le sens des dépendances ?** Port public raccordé par la machine.

### Bloc 2 — Utilité réelle

- **Le fichier et ses méthodes sont-ils effectivement utilisés ?** WriteByte/Word/Long raccordés aux bus ; commandes/continuations déclenchées ici.

- **Existe-t-il une ancienne implémentation, un chemin abandonné ou une fonctionnalité dupliquée ?** Pas de chemin mort.

- **Certains paramètres, champs, résultats ou calculs ne servent-ils plus ?** Adresse, valeur et ancien bit de continuation utilisés.

- **Les variantes et conditions de compilation ont-elles encore un consommateur ?** Pas de condition de compilation.

### Bloc 3 — Découpage et nommage

- **Le nom décrit-il précisément le contenu ?** Oui.

- **Les méthodes regroupées travaillent-elles sur la même responsabilité ?** Décodage des écritures du même port.

- **Certains fichiers fragmentent-ils artificiellement une seule opération ?** Un switch commun, sans fichier par registre.

- **Les namespaces, noms de types et visibilité correspondent-ils à leur propriétaire ?** API publique de bus, état privé.

- **Les fichiers sont-ils rangés dans les dossiers correspondant à leur responsabilité ?** Services/Registers convient.

- **Les textes et valeurs en brut sont-ils isolés dans des ressources ou des constantes ?** Indices de ports et bit SF nommés ; masques existants conservés.

- **Les traductions sont-elles existantes pour tous les textes visibles par l’utilisateur ainsi que pour les messages d’erreur et de log ?** Aucun texte.

### Bloc 4 — Parcours complet des appels

- **Qui appelle cette méthode, combien de fois et pour quelle quantité de travail ?** Un appel par écriture CPU/DMA.

- **Traverse-t-on des wrappers, interfaces, delegates ou conversions successifs sans nécessité ?** Décodage direct, pas de banque globale.

- **Une opération est-elle envoyée au mauvais composant, puis reroutée ?** Base Saturn puis offset SMPC.

- **Plusieurs chemins réalisent-ils la même opération différemment ?** Largeurs 16/32 gardent leur comportement sans écriture.

- **Les callbacks provoquent-ils des retours ou des appels réentrants inattendus ?** Pas de callback direct ; les commandes seront exécutées à échéance.

### Bloc 5 — Méthodes et traitements

- **Les préconditions et effets sont-ils clairement identifiables ?** Parité/masque avant écriture ; permissions puis effets du registre.

- **Plusieurs méthodes ne font-elles que transmettre les mêmes arguments ?** Pas de wrapper vide.

- **Peut-on fusionner un enchaînement toujours exécuté ensemble ?** Le traitement du même port est déjà commun.

- **À l’inverse, un traitement fréquent embarque-t-il des cas rares qui devraient être isolés ?** IREG0 traite continuation/break ; PDR/direction réévaluent les pins.

- **Les valeurs retournées évitent-elles de refaire une recherche ou un calcul ?** XOR avec la dernière entrée détecte la transition de continuation sans recherche.

### Bloc 6 — Boucles et progression

- **Chaque boucle produit-elle une progression utile ?** Aucune boucle.

- **Recommence-t-elle un parcours déjà effectué ?** Non.

- **Contient-elle des recherches imbriquées, scans complets ou recalculs évitables ?** Pas de scan.

- **Les bornes, sorties, reprises et compteurs sont-ils corrects ?** Index borné par masque ; deux index de ports calculés par différence/décalage.

- **Une liste est-elle reparcourue pour retrouver une information déjà disponible ?** Pas de liste.

### Bloc 7 — Fréquence et regroupement du travail

- **Le traitement est-il exécuté par instruction, accès mémoire, échantillon, ligne ou image ?** Par accès de registre.

- **Cette granularité est-elle nécessaire ?** Oui.

- **Peut-on préparer une fois puis traiter plusieurs éléments ?** Aucune reconstruction de sortie.

- **Les initialisations, acquisitions et validations stables peuvent-elles vivre pendant tout le lot ?** Latches et registres réutilisés.

- **Les frontières de lot préservent-elles les interactions matérielles attendues ?** Transitions IREG0 appliquées une fois par écriture.

### Bloc 8 — Calculs et états redondants

- **Recalcule-t-on une valeur dont les entrées n’ont pas changé ?** Pas de recalcul hors accès.

- **Relit-on plusieurs fois les mêmes registres, propriétés ou configurations ?** Valeur locale masquée avant usage.

- **Maintient-on plusieurs copies d’une information sans nécessité ?** Latch CPU et registre effectif distincts pour direction/entrées.

- **Les recalculs et notifications sont-ils déclenchés uniquement par les changements pertinents ?** Pins recalculées sur PDR, DDR et IOSEL seulement.

- **Les états dérivés sont-ils invalidés précisément ?** Reset remet les latches et ancien bit.

### Bloc 9 — Accès mémoire et bus

- **La RAM ordinaire emprunte-t-elle un chemin direct approprié ?** Tableau direct pour registres écrits.

- **Les accès aux registres matériels conservent-ils leurs effets ?** SF ne peut être retiré par écriture zéro ; sorties/SR ne sont pas écrasés par le CPU.

- **Les traductions d’adresse, masques, miroirs, alignements et tailles sont-ils corrects ?** Masques de pins/selections et index bornés.

- **Les lectures ou écritures sont-elles répétées, fractionnées ou converties inutilement ?** Une écriture utile ; pas de copie.

- **Les transferts contigus peuvent-ils utiliser les opérations par blocs existantes ?** Pas de transfert par blocs à ajouter.

### Bloc 10 — Copies, conversions et allocations

- **Existe-t-il des copies de buffers ou d’état évitables ?** Aucune copie.

- **Les conversions de types, formats ou boutismes sont-elles répétées ?** Conversion d’adresse et masquage seulement.

- **Des tableaux, listes, delegates ou objets sont-ils créés dans les chemins fréquents ?** Aucune allocation de tas.

- **Les capacités et buffers sont-ils réutilisés correctement ?** État réutilisé.

- **Un résultat peut-il être écrit directement dans sa destination finale ?** Écriture finale directe.

### Bloc 11 — Caches et réutilisation

- **Les clés représentent-elles toutes les conditions nécessaires, sans variations artificielles ?** Pas de cache.

- **Recherche-t-on les données ou traductions existantes avant de les reconstruire ?** Les mêmes latches sont réutilisés.

- **Des entrées identiques ou des régions recouvrantes dupliquent-elles le stockage ?** Pas de table supplémentaire.

- **Les invalidations sont-elles trop larges ou trop fréquentes ?** Pas d’invalidation.

- **Les évictions provoquent-elles un cycle de reconstruction du travail encore utile ?** Pas d’éviction.

- **Les index correspondent-ils aux éléments réellement disponibles ?** Deux ports bornés.

### Bloc 12 — Files, FIFO et saturation

- **Capacités, occupation, producteurs et consommateurs sont-ils cohérents ?** Commandes envoyées au latch commun.

- **Une saturation entraîne-t-elle une perte silencieuse, un écrasement ou une boucle ?** Latch unique selon le mécanisme existant, pas de file sans borne.

- **Les données consommées sont-elles retirées exactement une fois ?** Continuation dépend du changement du bit, pas d’une répétition identique.

- **Les données en attente conservent-elles leur ordre et leur durée de vie ?** Ancienne entrée conservée après traitement.

- **Les traitements reprennent-ils correctement après saturation, annulation ou interruption ?** Break annule INTBACK ; scheduler réarme le pending éligible.

### Bloc 13 — Temps émulé et ordonnancement

- **Les cycles sont-ils comptés une seule fois, sans oubli ni double débit ?** Pas de cycle débité ici.

- **Les reliquats et dépassements sont-ils conservés correctement ?** Pas de reliquat local.

- **Recalcule-t-on inutilement les prochaines échéances ?** Queue/Continue arment leurs délais.

- **Des barrières logicielles imposent-elles des sorties ou attentes évitables ?** Pas d’attente.

- **Les événements sont-ils délivrés au bon moment et dans le bon ordre ?** Pas d’effet de commande anticipé à l’écriture.

- **La taille d’un bloc est-elle artificiellement confondue avec un quantum indivisible ?** Pas de quantum imposé.

### Bloc 14 — Synchronisation et propriété

- **Chaque état mutable appartient-il à la bonne instance ?** État d’instance.

- **Les puces restent-elles sur le thread machine dans le mode retenu ?** Parcours machine.

- **Y a-t-il des verrous, opérations atomiques ou attentes inutiles sur des données exclusivement locales ?** Aucun verrou.

- **Des ressources sont-elles acquises et libérées à répétition sans changement de propriétaire ?** Aucune ressource externe.

- **Les échanges entre threads ont-ils une publication et une consommation clairement définies ?** Pas de publication interthread.

### Bloc 15 — Dépendances et possibilités de traitement groupé

- **Quelles opérations dépendent réellement du résultat précédent ?** Masquage avant écriture ; latch avant calcul de pins.

- **Quelles opérations indépendantes sont inutilement sérialisées ?** Pas de travail indépendant bloqué.

- **Peut-on regrouper ou vectoriser certains calculs sans changer leurs résultats ?** Pas de SIMD applicable.

- **Peut-on différer une publication jusqu’à sa consommation effective ?** État visible dès l’accès, commandes à leur échéance.

- **Les changements préservent-ils les arrondis, saturations, débordements et effets matériels ?** Valeurs et priorité continuation/break conservées.

### Bloc 16 — Contrats des helpers et du dynarec

- **Les lectures, écritures et effets déclarés correspondent-ils au traitement réel ?** Effets de registre explicites.

- **Des effets trop larges détruisent-ils inutilement les valeurs conservées ?** Pas d’écriture des sorties en lecture seule.

- **Les continuations et sorties reprennent-elles au bon endroit, sans refaire un effet déjà appliqué ?** Une transition de continuation par changement du bit.

- **Les changements de contexte provoquent-ils des sorties nécessaires ou artificielles ?** Pas de contexte natif.

- **Des replis interprétés subsistent-ils pour compenser une limite logicielle évitable ?** Pas de dynarec lié à ce port.

### Bloc 17 — Cycle de vie et ressources

- **Initialisation, reset, restauration et arrêt rétablissent-ils des états cohérents ?** Reset réinitialise registres, latches et ancien bit ; contexte conserve la reprise.

- **Les abonnements, handles, mappings et buffers sont-ils libérés exactement une fois ?** Aucun handle.

- **Des caches sont-ils vidés alors que leur contenu reste valide ?** Pas de cache vidé.

- **Un reset partiel détruit-il inutilement des ressources coûteuses ?** Tableaux conservés.

- **Une ancienne référence peut-elle survivre à une reconfiguration ?** Pas de référence externe.

### Bloc 18 — Erreurs et diagnostics

- **Les exceptions sont-elles utilisées comme contrôle de flux fréquent ?** Pas d’exception comme contrôle normal.

- **Les erreurs sont-elles avalées, transformées en succès ou masquées par un repli ?** Écritures non prises en charge ignorées, sans succès de commande fabriqué.

- **Les journaux construisent-ils des chaînes ou parcourent-ils des données dans le chemin courant ?** Aucun journal.

- **Les contrôles identiques sont-ils répétés à plusieurs couches sans changement intermédiaire ?** Permissions et bornes dans le port propriétaire.

- **Les validations nécessaires sont-elles placées au bon niveau ?** Décodage de registre dans la puce.

### Bloc 19 — Cohérence après réorganisation

- **Tous les appelants, namespaces, références et projets suivent-ils les déplacements ?** Constantes existantes réutilisées.

- **Les anciens chemins et doublons sont-ils effectivement retirés ?** Valeurs brutes ciblées retirées.

- **Les contrats publics restent-ils cohérents et limités au nécessaire ?** API inchangée.

- **La documentation décrit-elle le fonctionnement conservé ?** Permissions, latches et continuation décrits ; tests existants consultés sans exécution.

## Fichier : Services/Rtc/Smpc.Rtc.cs

### Bloc 1 — Responsabilité et emplacement

- **Le fichier représente-t-il une responsabilité clairement définie ?** Oui : SETTIME et progression du calendrier RTC.

- **Appartient-il à la machine, à une puce, à un module intégré ou à un service commun ?** À SMPC.

- **Contient-il des comportements propres à d’autres machines qui devraient être séparés ?** Non.

- **Respecte-t-il les API publiques et le sens des dépendances ?** Temps initial fourni par la machine ; progression locale en temps émulé.

### Bloc 2 — Utilité réelle

- **Le fichier et ses méthodes sont-ils effectivement utilisés ?** Dispatch appelle SetTime ; timing appelle IncrementRtcTime.

- **Existe-t-il une ancienne implémentation, un chemin abandonné ou une fonctionnalité dupliquée ?** Pas de chemin mort.

- **Certains paramètres, champs, résultats ou calculs ne servent-ils plus ?** Données et retenues utilisées ; ancien Valid sans lecteur retiré.

- **Les variantes et conditions de compilation ont-elles encore un consommateur ?** Pas de condition de compilation.

### Bloc 3 — Découpage et nommage

- **Le nom décrit-il précisément le contenu ?** Oui.

- **Les méthodes regroupées travaillent-elles sur la même responsabilité ?** Deux opérations du même calendrier.

- **Certains fichiers fragmentent-ils artificiellement une seule opération ?** Progression regroupée, pas de fichier par retenue.

- **Les namespaces, noms de types et visibilité correspondent-ils à leur propriétaire ?** Méthodes privées.

- **Les fichiers sont-ils rangés dans les dossiers correspondant à leur responsabilité ?** Services/Rtc convient.

- **Les textes et valeurs en brut sont-ils isolés dans des ressources ou des constantes ?** Indices, masques et corrections BCD nommés ; tables dans Tables.

- **Les traductions sont-elles existantes pour tous les textes visibles par l’utilisateur ainsi que pour les messages d’erreur et de log ?** Aucun texte.

### Bloc 4 — Parcours complet des appels

- **Qui appelle cette méthode, combien de fois et pour quelle quantité de travail ?** SetTime à fin de commande ; progression une fois par seconde émulée entière.

- **Traverse-t-on des wrappers, interfaces, delegates ou conversions successifs sans nécessité ?** Accès directs aux octets, sans conversion DateTime par seconde.

- **Une opération est-elle envoyée au mauvais composant, puis reroutée ?** La puce ne consulte pas l’horloge murale après initialisation.

- **Plusieurs chemins réalisent-ils la même opération différemment ?** Un seul chemin de progression RTC.

- **Les callbacks provoquent-ils des retours ou des appels réentrants inattendus ?** Aucun callback.

### Bloc 5 — Méthodes et traitements

- **Les préconditions et effets sont-ils clairement identifiables ?** SETTIME remet le reliquat et copie la capture ; progression par retenues.

- **Plusieurs méthodes ne font-elles que transmettre les mêmes arguments ?** Pas de simple transmission.

- **Peut-on fusionner un enchaînement toujours exécuté ensemble ?** Retenues réunies et sorties précoces.

- **À l’inverse, un traitement fréquent embarque-t-il des cas rares qui devraient être isolés ?** Cas courant seconde sans retenue sort immédiatement.

- **Les valeurs retournées évitent-elles de refaire une recherche ou un calcul ?** Les octets BCD sont utilisés directement.

### Bloc 6 — Boucles et progression

- **Chaque boucle produit-elle une progression utile ?** Pas de boucle dans la progression d’une seconde.

- **Recommence-t-elle un parcours déjà effectué ?** Pas de parcours des jours écoulés pour une seconde.

- **Contient-elle des recherches imbriquées, scans complets ou recalculs évitables ?** Pas de scan.

- **Les bornes, sorties, reprises et compteurs sont-ils corrects ?** Mois masqué sur quatre bits, table de 16 entrées ; casts unchecked et octets inhabituels conservés.

- **Une liste est-elle reparcourue pour retrouver une information déjà disponible ?** Pas de liste.

### Bloc 7 — Fréquence et regroupement du travail

- **Le traitement est-il exécuté par instruction, accès mémoire, échantillon, ligne ou image ?** Une fois par seconde émulée ou SETTIME.

- **Cette granularité est-elle nécessaire ?** Oui.

- **Peut-on préparer une fois puis traiter plusieurs éléments ?** Une opération traite toute la cascade nécessaire.

- **Les initialisations, acquisitions et validations stables peuvent-elles vivre pendant tout le lot ?** RTC et tables réutilisées.

- **Les frontières de lot préservent-elles les interactions matérielles attendues ?** SETTIME s’applique à l’échéance, puis la suite du budget avance la nouvelle date.

### Bloc 8 — Calculs et états redondants

- **Recalcule-t-on une valeur dont les entrées n’ont pas changé ?** Pas de reconstruction du calendrier depuis le PC.

- **Relit-on plusieurs fois les mêmes registres, propriétés ou configurations ?** Span RTC obtenu une fois.

- **Maintient-on plusieurs copies d’une information sans nécessité ?** Ste seul indique l’initialisation publiée.

- **Les recalculs et notifications sont-ils déclenchés uniquement par les changements pertinents ?** Pas de notification inutile.

- **Les états dérivés sont-ils invalidés précisément ?** SetTime réinitialise le reliquat, reset ordinaire le conserve.

### Bloc 9 — Accès mémoire et bus

- **La RAM ordinaire emprunte-t-elle un chemin direct approprié ?** Tableau direct de sept octets.

- **Les accès aux registres matériels conservent-ils leurs effets ?** SETTIME et INTBACK gardent leurs effets.

- **Les traductions d’adresse, masques, miroirs, alignements et tailles sont-ils corrects ?** Ordre siècle/année/semaine-mois/jour/heure/minute/seconde nommé.

- **Les lectures ou écritures sont-elles répétées, fractionnées ou converties inutilement ?** Copie courte nécessaire de paramètres vers RTC.

- **Les transferts contigus peuvent-ils utiliser les opérations par blocs existantes ?** CopyTo existant.

### Bloc 10 — Copies, conversions et allocations

- **Existe-t-il des copies de buffers ou d’état évitables ?** Pas de copie globale d’état.

- **Les conversions de types, formats ou boutismes sont-elles répétées ?** BCD conservé, pas de conversion textuelle.

- **Des tableaux, listes, delegates ou objets sont-ils créés dans les chemins fréquents ?** Aucune allocation de tas par seconde.

- **Les capacités et buffers sont-ils réutilisés correctement ?** Tableau réutilisé.

- **Un résultat peut-il être écrit directement dans sa destination finale ?** Retenues écrites dans les octets finaux.

### Bloc 11 — Caches et réutilisation

- **Les clés représentent-elles toutes les conditions nécessaires, sans variations artificielles ?** Pas de cache.

- **Recherche-t-on les données ou traductions existantes avant de les reconstruire ?** Table des mois réutilisée.

- **Des entrées identiques ou des régions recouvrantes dupliquent-elles le stockage ?** Pas de table supplémentaire.

- **Les invalidations sont-elles trop larges ou trop fréquentes ?** Pas d’invalidation.

- **Les évictions provoquent-elles un cycle de reconstruction du travail encore utile ?** Pas d’éviction.

- **Les index correspondent-ils aux éléments réellement disponibles ?** Index mois borné à 0..15 ; aucune normalisation de date invalide inventée.

### Bloc 12 — Files, FIFO et saturation

- **Capacités, occupation, producteurs et consommateurs sont-ils cohérents ?** Pas de FIFO.

- **Une saturation entraîne-t-elle une perte silencieuse, un écrasement ou une boucle ?** Pas de saturation.

- **Les données consommées sont-elles retirées exactement une fois ?** Une progression par seconde entière du scheduler.

- **Les données en attente conservent-elles leur ordre et leur durée de vie ?** Reliquat conservé hors de ce fichier.

- **Les traitements reprennent-ils correctement après saturation, annulation ou interruption ?** Reset ordinaire ne perd pas les fractions ; ColdReset/SetTime les remettent à zéro.

### Bloc 13 — Temps émulé et ordonnancement

- **Les cycles sont-ils comptés une seule fois, sans oubli ni double débit ?** La progression ne débite pas une seconde fois les microsecondes.

- **Les reliquats et dépassements sont-ils conservés correctement ?** AdvanceRtc retranche les secondes entières.

- **Recalcule-t-on inutilement les prochaines échéances ?** Pas d’échéance calculée ici.

- **Des barrières logicielles imposent-elles des sorties ou attentes évitables ?** Pas d’attente.

- **Les événements sont-ils délivrés au bon moment et dans le bon ordre ?** SETTIME à fin de commande ; calendrier après consommation du temps émulé.

- **La taille d’un bloc est-elle artificiellement confondue avec un quantum indivisible ?** Une seconde n’est pas un quantum CPU imposé.

### Bloc 14 — Synchronisation et propriété

- **Chaque état mutable appartient-il à la bonne instance ?** RTC propre à chaque instance.

- **Les puces restent-elles sur le thread machine dans le mode retenu ?** Parcours machine.

- **Y a-t-il des verrous, opérations atomiques ou attentes inutiles sur des données exclusivement locales ?** Aucun verrou.

- **Des ressources sont-elles acquises et libérées à répétition sans changement de propriétaire ?** Aucune ressource externe.

- **Les échanges entre threads ont-ils une publication et une consommation clairement définies ?** Pas de publication interthread.

### Bloc 15 — Dépendances et possibilités de traitement groupé

- **Quelles opérations dépendent réellement du résultat précédent ?** Chaque retenue dépend du champ précédent.

- **Quelles opérations indépendantes sont inutilement sérialisées ?** Pas de travail indépendant bloqué.

- **Peut-on regrouper ou vectoriser certains calculs sans changer leurs résultats ?** Sortie précoce pour seconde/minute/heure courante ; pas de SIMD utile.

- **Peut-on différer une publication jusqu’à sa consommation effective ?** Pas de publication externe.

- **Les changements préservent-ils les arrondis, saturations, débordements et effets matériels ?** Nommage seul ; comparaisons, corrections et casts vérifiés dans le diff.

### Bloc 16 — Contrats des helpers et du dynarec

- **Les lectures, écritures et effets déclarés correspondent-ils au traitement réel ?** Effet calendrier et reliquat de SETTIME explicites.

- **Des effets trop larges détruisent-ils inutilement les valeurs conservées ?** Aucun champ fonctionnel retiré.

- **Les continuations et sorties reprennent-elles au bon endroit, sans refaire un effet déjà appliqué ?** Pas de relecture des entrées CPU après capture.

- **Les changements de contexte provoquent-ils des sorties nécessaires ou artificielles ?** Pas de contexte natif.

- **Des replis interprétés subsistent-ils pour compenser une limite logicielle évitable ?** Pas de dynarec lié à cette logique.

### Bloc 17 — Cycle de vie et ressources

- **Initialisation, reset, restauration et arrêt rétablissent-ils des états cohérents ?** Initialisation au constructeur ; ColdReset base dédiée ; SetTime capture ; contexte version 2 conserve données/reliquat.

- **Les abonnements, handles, mappings et buffers sont-ils libérés exactement une fois ?** Aucun handle.

- **Des caches sont-ils vidés alors que leur contenu reste valide ?** Pas de cache vidé.

- **Un reset partiel détruit-il inutilement des ressources coûteuses ?** Tableau conservé.

- **Une ancienne référence peut-elle survivre à une reconfiguration ?** Pas de référence externe.

### Bloc 18 — Erreurs et diagnostics

- **Les exceptions sont-elles utilisées comme contrôle de flux fréquent ?** Pas d’exception comme contrôle normal.

- **Les erreurs sont-elles avalées, transformées en succès ou masquées par un repli ?** Pas de fallback DateTime qui modifierait les retenues ou valeurs BCD inhabituelles.

- **Les journaux construisent-ils des chaînes ou parcourent-ils des données dans le chemin courant ?** Aucun journal.

- **Les contrôles identiques sont-ils répétés à plusieurs couches sans changement intermédiaire ?** Longueur fixe ; algorithme existant conservé pour dates invalides/limites non normalisées.

- **Les validations nécessaires sont-elles placées au bon niveau ?** Calendrier dans la puce, source du temps initial dans la machine.

### Bloc 19 — Cohérence après réorganisation

- **Tous les appelants, namespaces, références et projets suivent-ils les déplacements ?** Constantes et usages adaptés.

- **Les anciens chemins et doublons sont-ils effectivement retirés ?** Indices/masques bruts ciblés retirés.

- **Les contrats publics restent-ils cohérents et limités au nécessaire ?** Méthodes privées.

- **La documentation décrit-elle le fonctionnement conservé ?** Retenues et limites conservées décrites ; tests existants consultés sans exécution.

## Fichier : Services/State/Smpc.Context.cs

### Bloc 1 — Responsabilité et emplacement

- **Le fichier représente-t-il une responsabilité clairement définie ?** Oui : capturer et restaurer l’état SMPC.

- **Appartient-il à la machine, à une puce, à un module intégré ou à un service commun ?** À la puce.

- **Contient-il des comportements propres à d’autres machines qui devraient être séparés ?** Non.

- **Respecte-t-il les API publiques et le sens des dépendances ?** Streams empruntés au propriétaire ; aucun format de média machine lu.

### Bloc 2 — Utilité réelle

- **Le fichier et ses méthodes sont-ils effectivement utilisés ?** Contexte utilisé par le raccordement de sauvegarde et les tests existants.

- **Existe-t-il une ancienne implémentation, un chemin abandonné ou une fonctionnalité dupliquée ?** Pas de chemin mort.

- **Certains paramètres, champs, résultats ou calculs ne servent-ils plus ?** Champs sans usage fonctionnel retirés ; champs conservés servent à la reprise.

- **Les variantes et conditions de compilation ont-elles encore un consommateur ?** Pas de condition de compilation.

### Bloc 3 — Découpage et nommage

- **Le nom décrit-il précisément le contenu ?** Oui.

- **Les méthodes regroupées travaillent-elles sur la même responsabilité ?** Capture et restauration du même format.

- **Certains fichiers fragmentent-ils artificiellement une seule opération ?** Helpers de ports partagés, sans duplication de leur format.

- **Les namespaces, noms de types et visibilité correspondent-ils à leur propriétaire ?** Entrées publiques de contexte, helpers privés.

- **Les fichiers sont-ils rangés dans les dossiers correspondant à leur responsabilité ?** Services/State convient ; types d’état dans State.

- **Les textes et valeurs en brut sont-ils isolés dans des ressources ou des constantes ?** ContextVersion rangé dans les constantes ; valeurs de validation explicites.

- **Les traductions sont-elles existantes pour tous les textes visibles par l’utilisateur ainsi que pour les messages d’erreur et de log ?** Erreurs par ChipException/ChipError, pas de texte brut.

### Bloc 4 — Parcours complet des appels

- **Qui appelle cette méthode, combien de fois et pour quelle quantité de travail ?** Une capture/restauration par opération du propriétaire.

- **Traverse-t-on des wrappers, interfaces, delegates ou conversions successifs sans nécessité ?** BinaryReader/Writer directement ; pas de wrapper de stockage supplémentaire.

- **Une opération est-elle envoyée au mauvais composant, puis reroutée ?** Non.

- **Plusieurs chemins réalisent-ils la même opération différemment ?** Capture et lecture suivent le même ordre de champs.

- **Les callbacks provoquent-ils des retours ou des appels réentrants inattendus ?** Aucun callback pendant restauration.

### Bloc 5 — Méthodes et traitements

- **Les préconditions et effets sont-ils clairement identifiables ?** Version contrôlée avant état ; nouveau candidat lu et validé avant publication.

- **Plusieurs méthodes ne font-elles que transmettre les mêmes arguments ?** Helpers de ports réalisent un format réel.

- **Peut-on fusionner un enchaînement toujours exécuté ensemble ?** Deux ports utilisent les mêmes helpers.

- **À l’inverse, un traitement fréquent embarque-t-il des cas rares qui devraient être isolés ?** Cas de contexte invalide séparé avant _state = state.

- **Les valeurs retournées évitent-elles de refaire une recherche ou un calcul ?** État candidat évite une restauration partielle dans l’instance active.

### Bloc 6 — Boucles et progression

- **Chaque boucle produit-elle une progression utile ?** Lectures/écritures directes, pas de boucle de reconstruction inutile.

- **Recommence-t-elle un parcours déjà effectué ?** Non.

- **Contient-elle des recherches imbriquées, scans complets ou recalculs évitables ?** Pas de scan.

- **Les bornes, sorties, reprises et compteurs sont-ils corrects ?** ReadExactly sur tableaux fixes ; 0 <= Offset <= Size <= 256 ; délais/phase et temps contrôlés.

- **Une liste est-elle reparcourue pour retrouver une information déjà disponible ?** Pas de liste.

### Bloc 7 — Fréquence et regroupement du travail

- **Le traitement est-il exécuté par instruction, accès mémoire, échantillon, ligne ou image ?** Une fois par sauvegarde/restauration.

- **Cette granularité est-elle nécessaire ?** Oui.

- **Peut-on préparer une fois puis traiter plusieurs éléments ?** Tableaux transférés par blocs.

- **Les initialisations, acquisitions et validations stables peuvent-elles vivre pendant tout le lot ?** État d’exécution réutilisé après capture ; nouvel état à restauration pour transaction locale.

- **Les frontières de lot préservent-elles les interactions matérielles attendues ?** Publication seulement après lecture complète.

### Bloc 8 — Calculs et états redondants

- **Recalcule-t-on une valeur dont les entrées n’ont pas changé ?** Les états de reprise sont conservés sans les recalculer arbitrairement.

- **Relit-on plusieurs fois les mêmes registres, propriétés ou configurations ?** Pas de relecture de configuration externe.

- **Maintient-on plusieurs copies d’une information sans nécessité ?** Champs Intback/IntbackInput0/Rtc.Valid déjà supprimés.

- **Les recalculs et notifications sont-ils déclenchés uniquement par les changements pertinents ?** Pas de notification de matériel à la restauration.

- **Les états dérivés sont-ils invalidés précisément ?** Génération changée pour invalider une ancienne continuation synchrone.

### Bloc 9 — Accès mémoire et bus

- **La RAM ordinaire emprunte-t-elle un chemin direct approprié ?** Tableaux écrits/lus directement.

- **Les accès aux registres matériels conservent-ils leurs effets ?** Registres et latches restaurés sans rejouer leurs effets matériels.

- **Les traductions d’adresse, masques, miroirs, alignements et tailles sont-ils corrects ?** Ordre et tailles conservés dans le format version 2.

- **Les lectures ou écritures sont-elles répétées, fractionnées ou converties inutilement ?** Copie nécessaire du contexte, pas de copie additionnelle de tout l’état.

- **Les transferts contigus peuvent-ils utiliser les opérations par blocs existantes ?** BinaryWriter.Write et ReadExactly pour les blocs.

### Bloc 10 — Copies, conversions et allocations

- **Existe-t-il des copies de buffers ou d’état évitables ?** Pas de snapshot temporaire à capture.

- **Les conversions de types, formats ou boutismes sont-elles répétées ?** Primitives binaires, pas de format textuel.

- **Des tableaux, listes, delegates ou objets sont-ils créés dans les chemins fréquents ?** Nouvel état et tableaux à restauration, nécessaire pour validation avant remplacement.

- **Les capacités et buffers sont-ils réutilisés correctement ?** Aucune allocation par instruction ou tick ajoutée.

- **Un résultat peut-il être écrit directement dans sa destination finale ?** Lecture dans le candidat final.

### Bloc 11 — Caches et réutilisation

- **Les clés représentent-elles toutes les conditions nécessaires, sans variations artificielles ?** Pas de cache.

- **Recherche-t-on les données ou traductions existantes avant de les reconstruire ?** Les positions/captures valides sont restaurées pour éviter recapture.

- **Des entrées identiques ou des régions recouvrantes dupliquent-elles le stockage ?** Pas de table supplémentaire.

- **Les invalidations sont-elles trop larges ou trop fréquentes ?** Ancien état remplacé seulement après succès.

- **Les évictions provoquent-elles un cycle de reconstruction du travail encore utile ?** Pas d’éviction.

- **Les index correspondent-ils aux éléments réellement disponibles ?** Offsets et tailles contrôlés avant publication.

### Bloc 12 — Files, FIFO et saturation

- **Capacités, occupation, producteurs et consommateurs sont-ils cohérents ?** Latch pending et paquets partiels conservés.

- **Une saturation entraîne-t-elle une perte silencieuse, un écrasement ou une boucle ?** Contexte incohérent de port rejeté.

- **Les données consommées sont-elles retirées exactement une fois ?** Offsets repris sans rejouer les octets déjà fournis.

- **Les données en attente conservent-elles leur ordre et leur durée de vie ?** Ordre des captures et commandes conservé.

- **Les traitements reprennent-ils correctement après saturation, annulation ou interruption ?** Phases actives/restantes restaurées ; attente et commande active désormais vérifiées ensemble.

### Bloc 13 — Temps émulé et ordonnancement

- **Les cycles sont-ils comptés une seule fois, sans oubli ni double débit ?** Aucun cycle consommé par l’opération de contexte.

- **Les reliquats et dépassements sont-ils conservés correctement ?** Reliquat RTC, timing et horloges conservés.

- **Recalcule-t-on inutilement les prochaines échéances ?** Pas d’échéance recalculée par commodité.

- **Des barrières logicielles imposent-elles des sorties ou attentes évitables ?** Pas d’attente de thread dans le code.

- **Les événements sont-ils délivrés au bon moment et dans le bon ordre ?** Nouvelles validations rejettent temps négatifs et attente incompatible avant reprise.

- **La taille d’un bloc est-elle artificiellement confondue avec un quantum indivisible ?** Contexte ne transforme pas le prochain budget en quantum indivisible.

### Bloc 14 — Synchronisation et propriété

- **Chaque état mutable appartient-il à la bonne instance ?** Nouveau candidat privé à l’opération ; publication par le propriétaire de la puce.

- **Les puces restent-elles sur le thread machine dans le mode retenu ?** Appel sous responsabilité du propriétaire, sans exécution simultanée de la même instance.

- **Y a-t-il des verrous, opérations atomiques ou attentes inutiles sur des données exclusivement locales ?** Aucun verrou inutile ajouté.

- **Des ressources sont-elles acquises et libérées à répétition sans changement de propriétaire ?** Reader/writer empruntés, jamais fermés ici.

- **Les échanges entre threads ont-ils une publication et une consommation clairement définies ?** Pas de revendication de publication interthread ; remplacement sous exclusivité du propriétaire.

### Bloc 15 — Dépendances et possibilités de traitement groupé

- **Quelles opérations dépendent réellement du résultat précédent ?** Version puis lecture puis validation puis remplacement.

- **Quelles opérations indépendantes sont inutilement sérialisées ?** Pas de travail indépendant bloqué.

- **Peut-on regrouper ou vectoriser certains calculs sans changer leurs résultats ?** Opérations de bloc existantes.

- **Peut-on différer une publication jusqu’à sa consommation effective ?** Ne pas publier le candidat avant validation.

- **Les changements préservent-ils les arrondis, saturations, débordements et effets matériels ?** Format reste version 2 ; validation renforcée, aucun nouvel octet.

### Bloc 16 — Contrats des helpers et du dynarec

- **Les lectures, écritures et effets déclarés correspondent-ils au traitement réel ?** Capture sans effet ; restauration remplace les états de reprise.

- **Des effets trop larges détruisent-ils inutilement les valeurs conservées ?** Pas de replay des signaux du bus.

- **Les continuations et sorties reprennent-elles au bon endroit, sans refaire un effet déjà appliqué ?** Génération invalide la suite d’un ancien callback ; nouveaux événements reprennent le candidat.

- **Les changements de contexte provoquent-ils des sorties nécessaires ou artificielles ?** Pas de contexte natif.

- **Des replis interprétés subsistent-ils pour compenser une limite logicielle évitable ?** Pas de dynarec lié à ce format.

### Bloc 17 — Cycle de vie et ressources

- **Initialisation, reset, restauration et arrêt rétablissent-ils des états cohérents ?** État valide restauré entièrement ; invalide laisse l’état courant intact.

- **Les abonnements, handles, mappings et buffers sont-ils libérés exactement une fois ?** Streams restent au propriétaire ; tableaux gérés sans handle.

- **Des caches sont-ils vidés alors que leur contenu reste valide ?** Captures et connaissance de collecte restaurées, pas effacées inutilement.

- **Un reset partiel détruit-il inutilement des ressources coûteuses ?** Nouvel état seulement à restauration.

- **Une ancienne référence peut-elle survivre à une reconfiguration ?** Pas de référence de média ou puce concrète dans le flux.

### Bloc 18 — Erreurs et diagnostics

- **Les exceptions sont-elles utilisées comme contrôle de flux fréquent ?** Exceptions pour flux invalide/tronqué, pas contrôle normal.

- **Les erreurs sont-elles avalées, transformées en succès ou masquées par un repli ?** Version 1 refusée explicitement ; invalidité non masquée par un reset de secours.

- **Les journaux construisent-ils des chaînes ou parcourent-ils des données dans le chemin courant ?** Aucun journal.

- **Les contrôles identiques sont-ils répétés à plusieurs couches sans changement intermédiaire ?** Correction : cohérence temps/attente/phase/commande contrôlée avant publication.

- **Les validations nécessaires sont-elles placées au bon niveau ?** Validation du format dans la puce ; emplacement du fichier au propriétaire.

### Bloc 19 — Cohérence après réorganisation

- **Tous les appelants, namespaces, références et projets suivent-ils les déplacements ?** Types déplacés gardent leur namespace ; version déplacée garde son nom.

- **Les anciens chemins et doublons sont-ils effectivement retirés ?** Anciens champs et déclaration locale retirés.

- **Les contrats publics restent-ils cohérents et limités au nécessaire ?** API de streams inchangée.

- **La documentation décrit-elle le fonctionnement conservé ?** Format version 2 et contrôles décrits ; tests existants consultés sans exécution.

## Fichier : Services/Timing/Smpc.Timing.cs

### Bloc 1 — Responsabilité et emplacement

- **Le fichier représente-t-il une responsabilité clairement définie ?** Oui : avancer commandes, RTC et collecte INTBACK par échéances.

- **Appartient-il à la machine, à une puce, à un module intégré ou à un service commun ?** À SMPC ; machine fournit microsecondes et VBlank.

- **Contient-il des comportements propres à d’autres machines qui devraient être séparés ?** Non.

- **Respecte-t-il les API publiques et le sens des dépendances ?** Aucune fréquence hôte ou thread choisi par la puce.

### Bloc 2 — Utilité réelle

- **Le fichier et ses méthodes sont-ils effectivement utilisés ?** Saturn.Machine appelle Execute et les notifications vidéo ; commandes arment SetTiming.

- **Existe-t-il une ancienne implémentation, un chemin abandonné ou une fonctionnalité dupliquée ?** Pas de chemin mort.

- **Certains paramètres, champs, résultats ou calculs ne servent-ils plus ?** Délais, présences de capture et cadence apprise ont des usages.

- **Les variantes et conditions de compilation ont-elles encore un consommateur ?** Pas de condition de compilation.

### Bloc 3 — Découpage et nommage

- **Le nom décrit-il précisément le contenu ?** Oui.

- **Les méthodes regroupées travaillent-elles sur la même responsabilité ?** Ordonnancement des événements SMPC.

- **Certains fichiers fragmentent-ils artificiellement une seule opération ?** Helpers de progression temporelle/RTC et collecte ont des effets distincts.

- **Les namespaces, noms de types et visibilité correspondent-ils à leur propriétaire ?** API publique de temps/vidéo, mécanismes privés.

- **Les fichiers sont-ils rangés dans les dossiers correspondant à leur responsabilité ?** Services/Timing convient.

- **Les textes et valeurs en brut sont-ils isolés dans des ressources ou des constantes ?** Durées, indices et StatusFlagSetMask nommés.

- **Les traductions sont-elles existantes pour tous les textes visibles par l’utilisateur ainsi que pour les messages d’erreur et de log ?** Aucun texte.

### Bloc 4 — Parcours complet des appels

- **Qui appelle cette méthode, combien de fois et pour quelle quantité de travail ?** Execute par budget machine ; notifications aux événements vidéo.

- **Traverse-t-on des wrappers, interfaces, delegates ou conversions successifs sans nécessité ?** Chemin inactif direct ; pas de wrapper par tick.

- **Une opération est-elle envoyée au mauvais composant, puis reroutée ?** La machine calcule le budget, la puce le consomme.

- **Plusieurs chemins réalisent-ils la même opération différemment ?** Commandes et continuations partagent ce scheduler.

- **Les callbacks provoquent-ils des retours ou des appels réentrants inattendus ?** Les callbacks de commande peuvent reset ; les handlers gardent la génération ; collecte machine ne réentre pas dans Execute dans les routes examinées.

### Bloc 5 — Méthodes et traitements

- **Les préconditions et effets sont-ils clairement identifiables ?** Budget positif ; pending éligible réarmé ; intervalle limité par événement/timeout.

- **Plusieurs méthodes ne font-elles que transmettre les mêmes arguments ?** AdvanceTime modifie horloges et transaction, pas une simple transmission.

- **Peut-on fusionner un enchaînement toujours exécuté ensemble ?** Chemin inactif isolé pour limiter le travail courant.

- **À l’inverse, un traitement fréquent embarque-t-il des cas rares qui devraient être isolés ?** RTC seule en inactif ; collecte/commandes dans les chemins actifs.

- **Les valeurs retournées évitent-elles de refaire une recherche ou un calcul ?** Le temps disponible évite de perdre le reste du budget à un timeout.

### Bloc 6 — Boucles et progression

- **Chaque boucle produit-elle une progression utile ?** Chaque tour consomme du temps ou change de phase à une échéance déjà atteinte.

- **Recommence-t-elle un parcours déjà effectué ?** Pas de boucle par cycle.

- **Contient-elle des recherches imbriquées, scans complets ou recalculs évitables ?** Pas de scan externe.

- **Les bornes, sorties, reprises et compteurs sont-ils corrects ?** Timeout borné à 320000 ; délai de commande positif à armement ; durée totale supérieure au lead.

- **Une liste est-elle reparcourue pour retrouver une information déjà disponible ?** Pas de liste.

### Bloc 7 — Fréquence et regroupement du travail

- **Le traitement est-il exécuté par instruction, accès mémoire, échantillon, ligne ou image ?** Par budget reçu et frontière d’événement.

- **Cette granularité est-elle nécessaire ?** Oui.

- **Peut-on préparer une fois puis traiter plusieurs éléments ?** Un intervalle entier avance RTC/temps et décomptes.

- **Les initialisations, acquisitions et validations stables peuvent-elles vivre pendant tout le lot ?** Capture périphérique une fois ; cadence vidéo réutilisée.

- **Les frontières de lot préservent-elles les interactions matérielles attendues ?** Le budget restant passe à la commande suivante, pas à l’ancienne.

### Bloc 8 — Calculs et états redondants

- **Recalcule-t-on une valeur dont les entrées n’ont pas changé ?** Durée calculée à armement/publication ; pas à chaque microseconde.

- **Relit-on plusieurs fois les mêmes registres, propriétés ou configurations ?** Entrées de commande capturées réutilisées.

- **Maintient-on plusieurs copies d’une information sans nécessité ?** Horloge totale, reliquat RTC et compteur INTBACK ont des rôles différents.

- **Les recalculs et notifications sont-ils déclenchés uniquement par les changements pertinents ?** Notifications seulement aux étapes atteintes.

- **Les états dérivés sont-ils invalidés précisément ?** Reset retire la connaissance de collecte ; nouvelle collecte l’actualise.

### Bloc 9 — Accès mémoire et bus

- **La RAM ordinaire emprunte-t-elle un chemin direct approprié ?** Accès directs aux états et sorties.

- **Les accès aux registres matériels conservent-ils leurs effets ?** Code commande publié après lead, effet après durée totale.

- **Les traductions d’adresse, masques, miroirs, alignements et tailles sont-ils corrects ?** Index de sortie et durée nommés ; aucun accès payload média.

- **Les lectures ou écritures sont-elles répétées, fractionnées ou converties inutilement ?** Pas de copie dans le scheduler.

- **Les transferts contigus peuvent-ils utiliser les opérations par blocs existantes ?** Collecte utilise des copies de blocs dans son service.

### Bloc 10 — Copies, conversions et allocations

- **Existe-t-il des copies de buffers ou d’état évitables ?** Pas de snapshot temporaire.

- **Les conversions de types, formats ou boutismes sont-elles répétées ?** Calcul entier.

- **Des tableaux, listes, delegates ou objets sont-ils créés dans les chemins fréquents ?** Aucune allocation de tas par Execute.

- **Les capacités et buffers sont-ils réutilisés correctement ?** Tableaux et captures réutilisés.

- **Un résultat peut-il être écrit directement dans sa destination finale ?** Décomptes modifiés directement.

### Bloc 11 — Caches et réutilisation

- **Les clés représentent-elles toutes les conditions nécessaires, sans variations artificielles ?** Cadence/durée de collecte liées à l’instance et aux événements vidéo.

- **Recherche-t-on les données ou traductions existantes avant de les reconstruire ?** Apprentissage réutilisé si connu et option autorisée.

- **Des entrées identiques ou des régions recouvrantes dupliquent-elles le stockage ?** Pas de cache média.

- **Les invalidations sont-elles trop larges ou trop fréquentes ?** Reset annule l’anticipation ; SetTiming recalcule la cible pertinente.

- **Les évictions provoquent-elles un cycle de reconstruction du travail encore utile ?** Pas d’éviction.

- **Les index correspondent-ils aux éléments réellement disponibles ?** Pas d’index mémoire variable non borné.

### Bloc 12 — Files, FIFO et saturation

- **Capacités, occupation, producteurs et consommateurs sont-ils cohérents ?** Une commande active et un latch pending.

- **Une saturation entraîne-t-elle une perte silencieuse, un écrasement ou une boucle ?** Pas de file sans borne.

- **Les données consommées sont-elles retirées exactement une fois ?** Latch retiré avant réarmement ; paquets consommés par leurs offsets.

- **Les données en attente conservent-elles leur ordre et leur durée de vie ?** Commande courante puis pending.

- **Les traitements reprennent-ils correctement après saturation, annulation ou interruption ?** Correction : timeout/break et INTBACK sans réponse ne laissent plus le latch bloqué.

### Bloc 13 — Temps émulé et ordonnancement

- **Les cycles sont-ils comptés une seule fois, sans oubli ni double débit ?** Temps retiré une fois du budget ; RTC et commande reçoivent le même intervalle.

- **Les reliquats et dépassements sont-ils conservés correctement ?** Reste du budget et fractions RTC conservés.

- **Recalcule-t-on inutilement les prochaines échéances ?** Lead, fin, timeout et collecte sont les seules frontières nécessaires.

- **Des barrières logicielles imposent-elles des sorties ou attentes évitables ?** Pas d’attente active ni thread.

- **Les événements sont-ils délivrés au bon moment et dans le bon ordre ?** Timeout annule l’ancienne transaction avant réarmement ; aucun temps déjà écoulé soustrait à la nouvelle.

- **La taille d’un bloc est-elle artificiellement confondue avec un quantum indivisible ?** Un appel peut traverser plusieurs commandes, pas un quantum indivisible.

### Bloc 14 — Synchronisation et propriété

- **Chaque état mutable appartient-il à la bonne instance ?** Horloges et captures d’instance.

- **Les puces restent-elles sur le thread machine dans le mode retenu ?** Pilotage par la machine.

- **Y a-t-il des verrous, opérations atomiques ou attentes inutiles sur des données exclusivement locales ?** Aucun verrou.

- **Des ressources sont-elles acquises et libérées à répétition sans changement de propriétaire ?** Aucune ressource externe.

- **Les échanges entre threads ont-ils une publication et une consommation clairement définies ?** Pas de worker ni de publication interthread.

### Bloc 15 — Dépendances et possibilités de traitement groupé

- **Quelles opérations dépendent réellement du résultat précédent ?** Publication du lead avant effet ; collecte avant réponse ; fin avant latch.

- **Quelles opérations indépendantes sont inutilement sérialisées ?** Pas de travail indépendant bloqué.

- **Peut-on regrouper ou vectoriser certains calculs sans changer leurs résultats ?** Temps avancé par intervalle, pas de SIMD utile.

- **Peut-on différer une publication jusqu’à sa consommation effective ?** Les effets doivent être visibles aux frontières.

- **Les changements préservent-ils les arrondis, saturations, débordements et effets matériels ?** Durées conservées ; progression corrigée au timeout et reprise.

### Bloc 16 — Contrats des helpers et du dynarec

- **Les lectures, écritures et effets déclarés correspondent-ils au traitement réel ?** Budget consommé et effets temporels atteints.

- **Des effets trop larges détruisent-ils inutilement les valeurs conservées ?** Pas d’invalidation native ajoutée.

- **Les continuations et sorties reprennent-elles au bon endroit, sans refaire un effet déjà appliqué ?** Reprise après timeout utilise uniquement le budget restant ; pas de replay d’effet.

- **Les changements de contexte provoquent-ils des sorties nécessaires ou artificielles ?** Pas de contexte natif.

- **Des replis interprétés subsistent-ils pour compenser une limite logicielle évitable ?** Pas de dynarec lié à ce contrôleur.

### Bloc 17 — Cycle de vie et ressources

- **Initialisation, reset, restauration et arrêt rétablissent-ils des états cohérents ?** Reset annule active/pending et anticipations ; contexte version 2 reprend les états cohérents.

- **Les abonnements, handles, mappings et buffers sont-ils libérés exactement une fois ?** Aucun handle.

- **Des caches sont-ils vidés alors que leur contenu reste valide ?** Pas de cache média vidé.

- **Un reset partiel détruit-il inutilement des ressources coûteuses ?** Tableaux conservés.

- **Une ancienne référence peut-elle survivre à une reconfiguration ?** Aucune référence de média.

### Bloc 18 — Erreurs et diagnostics

- **Les exceptions sont-elles utilisées comme contrôle de flux fréquent ?** Budget non positif ignoré, comportement existant conservé.

- **Les erreurs sont-elles avalées, transformées en succès ou masquées par un repli ?** Timeout n’abandonne plus la commande en attente ; pas de repli d’exécution inventé.

- **Les journaux construisent-ils des chaînes ou parcourent-ils des données dans le chemin courant ?** Aucun journal.

- **Les contrôles identiques sont-ils répétés à plusieurs couches sans changement intermédiaire ?** Cohérence temporelle vérifiée avant restauration ; bornes dans l’avancement.

- **Les validations nécessaires sont-elles placées au bon niveau ?** Budgets machine hors de la puce, protocole SMPC ici.

### Bloc 19 — Cohérence après réorganisation

- **Tous les appelants, namespaces, références et projets suivent-ils les déplacements ?** Appels de constantes et latch adaptés.

- **Les anciens chemins et doublons sont-ils effectivement retirés ?** Pas de deuxième scheduler ajouté.

- **Les contrats publics restent-ils cohérents et limités au nécessaire ?** API de temps/vidéo inchangée.

- **La documentation décrit-elle le fonctionnement conservé ?** Corrections de reprise et frontières décrites ; aucun test ou build exécuté.

## Fichier : Tables/Smpc.Rtc.Tables.cs

### Bloc 1 — Responsabilité et emplacement

- **Le fichier représente-t-il une responsabilité clairement définie ?** Oui : données fixes du calendrier et du reset froid RTC.

- **Appartient-il à la machine, à une puce, à un module intégré ou à un service commun ?** À SMPC.

- **Contient-il des comportements propres à d’autres machines qui devraient être séparés ?** Non.

- **Respecte-t-il les API publiques et le sens des dépendances ?** Propriétés privées de la classe propriétaire.

### Bloc 2 — Utilité réelle

- **Le fichier et ses méthodes sont-ils effectivement utilisés ?** IncrementRtcTime utilise RtcMonthDays ; ColdReset utilise ColdResetRtc.

- **Existe-t-il une ancienne implémentation, un chemin abandonné ou une fonctionnalité dupliquée ?** Tables transférées, pas dupliquées.

- **Certains paramètres, champs, résultats ou calculs ne servent-ils plus ?** Les deux tables sont consommées.

- **Les variantes et conditions de compilation ont-elles encore un consommateur ?** Pas de condition de compilation.

### Bloc 3 — Découpage et nommage

- **Le nom décrit-il précisément le contenu ?** Oui.

- **Les méthodes regroupées travaillent-elles sur la même responsabilité ?** Deux données fixes du même calendrier.

- **Certains fichiers fragmentent-ils artificiellement une seule opération ?** Un seul fichier de tables, pas un fichier par tableau.

- **Les namespaces, noms de types et visibilité correspondent-ils à leur propriétaire ?** Propriétés privées, namespace inchangé.

- **Les fichiers sont-ils rangés dans les dossiers correspondant à leur responsabilité ?** Tables convient, anciennes propriétés retirées de Constants.

- **Les textes et valeurs en brut sont-ils isolés dans des ressources ou des constantes ?** Octets groupés dans les tables, pas dispersés dans les services.

- **Les traductions sont-elles existantes pour tous les textes visibles par l’utilisateur ainsi que pour les messages d’erreur et de log ?** Aucun texte.

### Bloc 4 — Parcours complet des appels

- **Qui appelle cette méthode, combien de fois et pour quelle quantité de travail ?** Table mois aux retenues de jour ; base froide lors de ColdReset.

- **Traverse-t-on des wrappers, interfaces, delegates ou conversions successifs sans nécessité ?** ReadOnlySpan direct, pas de wrapper de format.

- **Une opération est-elle envoyée au mauvais composant, puis reroutée ?** Non.

- **Plusieurs chemins réalisent-ils la même opération différemment ?** Une seule définition par table.

- **Les callbacks provoquent-ils des retours ou des appels réentrants inattendus ?** Aucun callback.

### Bloc 5 — Méthodes et traitements

- **Les préconditions et effets sont-ils clairement identifiables ?** 16 entrées mois pour l’index masqué ; sept octets pour la base RTC.

- **Plusieurs méthodes ne font-elles que transmettre les mêmes arguments ?** Pas de méthode de transmission.

- **Peut-on fusionner un enchaînement toujours exécuté ensemble ?** Pas de traitement à fusionner.

- **À l’inverse, un traitement fréquent embarque-t-il des cas rares qui devraient être isolés ?** Entrées inhabituelles conservées, aucune normalisation ajoutée.

- **Les valeurs retournées évitent-elles de refaire une recherche ou un calcul ?** Accès indexé, pas de recherche.

### Bloc 6 — Boucles et progression

- **Chaque boucle produit-elle une progression utile ?** Aucune boucle.

- **Recommence-t-elle un parcours déjà effectué ?** Non.

- **Contient-elle des recherches imbriquées, scans complets ou recalculs évitables ?** Pas de scan.

- **Les bornes, sorties, reprises et compteurs sont-ils corrects ?** Mois masqué sur 0..15 ; longueur RTC sept.

- **Une liste est-elle reparcourue pour retrouver une information déjà disponible ?** Pas de liste.

### Bloc 7 — Fréquence et regroupement du travail

- **Le traitement est-il exécuté par instruction, accès mémoire, échantillon, ligne ou image ?** Lecture d’une entrée au changement de jour ou copie au reset froid.

- **Cette granularité est-elle nécessaire ?** Oui.

- **Peut-on préparer une fois puis traiter plusieurs éléments ?** Tables préparées comme données constantes.

- **Les initialisations, acquisitions et validations stables peuvent-elles vivre pendant tout le lot ?** ReadOnlySpan de données fixes, pas de construction de liste par appel.

- **Les frontières de lot préservent-elles les interactions matérielles attendues ?** Retenues et reset restent dans leurs services.

### Bloc 8 — Calculs et états redondants

- **Recalcule-t-on une valeur dont les entrées n’ont pas changé ?** Pas de recalcul des jours du mois.

- **Relit-on plusieurs fois les mêmes registres, propriétés ou configurations ?** Donnée fixe réutilisée.

- **Maintient-on plusieurs copies d’une information sans nécessité ?** Pas de table supplémentaire.

- **Les recalculs et notifications sont-ils déclenchés uniquement par les changements pertinents ?** Pas de notification.

- **Les états dérivés sont-ils invalidés précisément ?** Pas d’état dérivé.

### Bloc 9 — Accès mémoire et bus

- **La RAM ordinaire emprunte-t-elle un chemin direct approprié ?** Lecture seule des données fixes ; copie froide vers la RAM RTC.

- **Les accès aux registres matériels conservent-ils leurs effets ?** Pas d’effet de registre par les tables.

- **Les traductions d’adresse, masques, miroirs, alignements et tailles sont-ils corrects ?** Dimensions et octets identiques à la version Git avant déplacement.

- **Les lectures ou écritures sont-elles répétées, fractionnées ou converties inutilement ?** Pas de copie à la consultation mensuelle.

- **Les transferts contigus peuvent-ils utiliser les opérations par blocs existantes ?** CopyTo pour le reset froid.

### Bloc 10 — Copies, conversions et allocations

- **Existe-t-il des copies de buffers ou d’état évitables ?** Aucune copie de table au lookup.

- **Les conversions de types, formats ou boutismes sont-elles répétées ?** BCD conservé.

- **Des tableaux, listes, delegates ou objets sont-ils créés dans les chemins fréquents ?** Aucun new tableau explicite par appel ; données constantes exposées par ReadOnlySpan.

- **Les capacités et buffers sont-ils réutilisés correctement ?** Données fixes réutilisées.

- **Un résultat peut-il être écrit directement dans sa destination finale ?** Reset copie dans la destination finale.

### Bloc 11 — Caches et réutilisation

- **Les clés représentent-elles toutes les conditions nécessaires, sans variations artificielles ?** Table de correspondance immuable, pas de cache dynamique.

- **Recherche-t-on les données ou traductions existantes avant de les reconstruire ?** Lecture directe.

- **Des entrées identiques ou des régions recouvrantes dupliquent-elles le stockage ?** Anciennes définitions supprimées.

- **Les invalidations sont-elles trop larges ou trop fréquentes ?** Aucune invalidation.

- **Les évictions provoquent-elles un cycle de reconstruction du travail encore utile ?** Pas d’éviction.

- **Les index correspondent-ils aux éléments réellement disponibles ?** 16 entrées couvrent tout nibble de mois.

### Bloc 12 — Files, FIFO et saturation

- **Capacités, occupation, producteurs et consommateurs sont-ils cohérents ?** Pas de FIFO.

- **Une saturation entraîne-t-elle une perte silencieuse, un écrasement ou une boucle ?** Pas de saturation.

- **Les données consommées sont-elles retirées exactement une fois ?** Pas de consommation de données fixes.

- **Les données en attente conservent-elles leur ordre et leur durée de vie ?** Durée de vie des données constantes.

- **Les traitements reprennent-ils correctement après saturation, annulation ou interruption ?** Reset n’altère pas les tables.

### Bloc 13 — Temps émulé et ordonnancement

- **Les cycles sont-ils comptés une seule fois, sans oubli ni double débit ?** Pas de cycle débité.

- **Les reliquats et dépassements sont-ils conservés correctement ?** Pas de reliquat local.

- **Recalcule-t-on inutilement les prochaines échéances ?** Aucune échéance.

- **Des barrières logicielles imposent-elles des sorties ou attentes évitables ?** Pas d’attente.

- **Les événements sont-ils délivrés au bon moment et dans le bon ordre ?** Données consommées aux mêmes étapes.

- **La taille d’un bloc est-elle artificiellement confondue avec un quantum indivisible ?** Pas de quantum imposé.

### Bloc 14 — Synchronisation et propriété

- **Chaque état mutable appartient-il à la bonne instance ?** Données immuables partageables, état RTC distinct par instance.

- **Les puces restent-elles sur le thread machine dans le mode retenu ?** Consommation sous le parcours machine.

- **Y a-t-il des verrous, opérations atomiques ou attentes inutiles sur des données exclusivement locales ?** Aucun verrou.

- **Des ressources sont-elles acquises et libérées à répétition sans changement de propriétaire ?** Aucune ressource externe.

- **Les échanges entre threads ont-ils une publication et une consommation clairement définies ?** Pas de publication mutable interthread.

### Bloc 15 — Dépendances et possibilités de traitement groupé

- **Quelles opérations dépendent réellement du résultat précédent ?** Retenue utilise l’entrée mois courante ; reset utilise la base dédiée.

- **Quelles opérations indépendantes sont inutilement sérialisées ?** Pas de travail indépendant bloqué.

- **Peut-on regrouper ou vectoriser certains calculs sans changer leurs résultats ?** Pas de SIMD utile pour le lookup.

- **Peut-on différer une publication jusqu’à sa consommation effective ?** Pas de publication externe.

- **Les changements préservent-ils les arrondis, saturations, débordements et effets matériels ?** Comparaison des deux séquences avec Git : octets inchangés.

### Bloc 16 — Contrats des helpers et du dynarec

- **Les lectures, écritures et effets déclarés correspondent-ils au traitement réel ?** Données sans effet de helper.

- **Des effets trop larges détruisent-ils inutilement les valeurs conservées ?** Pas d’état détruit.

- **Les continuations et sorties reprennent-elles au bon endroit, sans refaire un effet déjà appliqué ?** Pas de continuation modifiée.

- **Les changements de contexte provoquent-ils des sorties nécessaires ou artificielles ?** Pas de contexte natif.

- **Des replis interprétés subsistent-ils pour compenser une limite logicielle évitable ?** Pas de dynarec lié à ces tables.

### Bloc 17 — Cycle de vie et ressources

- **Initialisation, reset, restauration et arrêt rétablissent-ils des états cohérents ?** Données sans cycle de vie mutable.

- **Les abonnements, handles, mappings et buffers sont-ils libérés exactement une fois ?** Aucun handle.

- **Des caches sont-ils vidés alors que leur contenu reste valide ?** Pas de cache vidé.

- **Un reset partiel détruit-il inutilement des ressources coûteuses ?** Aucune ressource réinitialisée.

- **Une ancienne référence peut-elle survivre à une reconfiguration ?** Pas de référence externe.

### Bloc 18 — Erreurs et diagnostics

- **Les exceptions sont-elles utilisées comme contrôle de flux fréquent ?** Pas d’exception comme contrôle normal.

- **Les erreurs sont-elles avalées, transformées en succès ou masquées par un repli ?** Aucune correction arbitraire de dates non valides.

- **Les journaux construisent-ils des chaînes ou parcourent-ils des données dans le chemin courant ?** Aucun journal.

- **Les contrôles identiques sont-ils répétés à plusieurs couches sans changement intermédiaire ?** Index borné dans le service RTC.

- **Les validations nécessaires sont-elles placées au bon niveau ?** Tables propres au composant.

### Bloc 19 — Cohérence après réorganisation

- **Tous les appelants, namespaces, références et projets suivent-ils les déplacements ?** Même namespace et mêmes noms ; consommateurs inchangés.

- **Les anciens chemins et doublons sont-ils effectivement retirés ?** Anciennes propriétés retirées du fichier Constants.

- **Les contrats publics restent-ils cohérents et limités au nécessaire ?** Tables privées.

- **La documentation décrit-elle le fonctionnement conservé ?** Déplacement et comparaison statique d’octets décrits ; aucun test ou build exécuté.

## Bilan de la revue statique SMPC

Les 31 sources C# présentes sont couvertes chacune par les 19 blocs et 96 questions. Les fichiers Processor et Interrupt supprimés ont leur note ; les deux déplacements d’état correspondent aux chemins présents. Contrôle de couverture : aucune source manquante, aucun titre périmé, aucune section présente incomplète. Les références et les diffs ciblés ont été examinés ; `git diff --check` ne signale pas d’erreur sur la puce et son rapport.

Corrections effectives : reprise du latch après timeout ou INTBACK sans réponse, contrôle de cohérence avant publication du contexte, retrait de trois états non consommés et contexte version 2, encapsulation, séparation des responsabilités, retrait du relais NMI sans traitement, fusion des commandes sonores, rangement des tables et nommage des valeurs. Les octets des deux tables RTC ont été comparés à Git et sont identiques. Aucun gain mesuré annoncé ; aucun build, test ou benchmark de puce exécuté pendant cette revue.

À la demande de l’utilisateur, l’audit des puces s’arrête après SMPC. La suite alphabétique n’est pas commencée. Le travail suivant est la ligne complète Dreamcast « Refonte chip » dans le tableau FPS existant, avec résultats écrits un par un.

## Mesures Dreamcast — Refonte chip

Sources `2b2cb4b93e + worktree`, ratio SH-4 ×8 pour les deux moteurs ; même état initial, 10 s de chauffe et 30 s de mesure par case. Les trois builds du banc réussissent sans avertissement ni erreur dans `artifacts/Tests_Machines/Sega/Dreamcast/Current/{Debug,DebugOptimized,Release}`.

| Refonte chip | 2b2cb4b93e + worktree | 10.164 | 91.862 | 87.524 | 272.720 | 87.605 | 288.721 |

Les six résultats ont été inscrits au fur et à mesure. Les trois captures interpréteur ne montrent pas de déformation évidente des personnages. Les trois captures dynarec montrent des personnages déformés : leurs FPS restent des cadences diagnostiques, sans validation du rendu. SH-4 et ARM7 exécutent bien le natif dans ces trois cas ; le DSP est sélectionné natif mais reste arrêté dans cette scène. Les JSON de `Results/Dreamcast.RefonteChip.<configuration>.<mode>.json` consignent ces limites et référencent les captures finales de `ScreenShots`. Un passage par case ; aucune conclusion de gain attribuée à une puce et aucune validation fonctionnelle exhaustive. L’audit reste en pause après SMPC.

## Demande suivante — Dreamcast Refonte chip ×1

- [x] Réaliser les six mesures ×1, audit des puces maintenu en pause.
  - [x] Modifier `artifacts/Tests_Machines/Sega/Dreamcast/Benchmarks/Dreamcast.Fps.Reference.cs` : campagne RefonteChipRatio1, ratio officiel 1, métadonnées et captures séparées ; conserver le protocole et la campagne ×8.
  - [x] Modifier `docs/project/emulations/Tests.Machines.FPS.Reference.md` : ajouter la ligne Refonte chip ×1 sans écraser les résultats ×8.
  - [x] Remplacer les binaires du banc dans `artifacts/Tests_Machines/Sega/Dreamcast/Current/{Debug,DebugOptimized,Release}` et leurs journaux de build dans Results.
  - [x] Créer `artifacts/Tests_Machines/Sega/Dreamcast/States/Dreamcast.MortalKombatGold.RefonteChipRatio1.Reference.json` après préparation et contrôle visuel de la scène ×1.
  - [x] Modifier la ligne Refonte chip ×1, une case après chaque mesure, avec les six JSON et captures dans les dossiers Results et ScreenShots existants.
  - [x] Modifier les six JSON de résultats RefonteChipRatio1 : consigner le contrôle visuel ; ajouter le bilan des mesures dans ce rapport.

### Résultats ×1

| Refonte chip ×1 | 2b2cb4b93e + worktree | 1.986 | 24.982 | 20.759 | 80.048 | 20.993 | 81.566 |

Même état source, ratio officiel 1 vérifié dans les six résultats ; 10 s de chauffe et 30 s de mesure, un passage par case. Scène initiale préparée pour ×1 et mêmes empreintes initiales vérifiées dans chaque configuration. Les trois captures interpréteur ne montrent pas de déformation évidente ; les trois captures dynarec montrent toujours des personnages déformés. Le défaut persiste donc en ×1. Les cadences dynarec ne valident pas le rendu. Résultats et captures séparés sous le nom RefonteChipRatio1 ; ligne ×8 préservée. Aucun changement de ratio par défaut dans les sources de la machine ; seul le paramètre officiel du banc est ×1 pour cette campagne. Audit des puces maintenu en pause.

## Demande suivante — SF7000 puis Saturn

- [x] Tester le SF7000, puis la Saturn ; audit des puces maintenu en pause.
  - [x] Modifier `artifacts/Tests_Machines/Sega/SF7000/Benchmarks/Sf7000.Fps.Reference.cs` : campagne Refonte chip et résultats/captures dédiés, références historiques préservées, raccordement au code courant.
  - [x] Modifier `docs/project/emulations/Tests.Machines.FPS.Reference.md` : ajouter la ligne SF7000 Refonte chip.
  - [x] Créer `Environment.ApplicationData/Retro Media Lab/Emulation/Machines/sega/SF7000/Firmware/sf7000.rom` : télécharger le BIOS demandé et contrôler le SHA-256 de référence avant utilisation.
  - [x] Créer/remplacer les binaires SF7000 dans `artifacts/Tests_Machines/Sega/SF7000/Current/{Debug,DebugOptimized,Release}` et les journaux dans Results.
  - [x] Modifier la ligne SF7000 Refonte chip avec les six mesures, un résultat à la fois ; créer les JSON et captures dans Results et ScreenShots.
  - [x] Créer `artifacts/Tests_Machines/Sega/Saturn/Benchmarks/Saturn.Fps.Runner.cs` : entrée FPS et écriture PNG existantes ; sélectionner ce runner par FpsOnly dans le projet existant, préserver les autres bancs.
  - [x] Modifier le banc Saturn et son projet existants sous `artifacts/Tests_Machines/Sega/Saturn/Benchmarks` pour la campagne Refonte chip avec les API courantes, sans modifier l’émulateur pour le test.
  - [x] Modifier `docs/project/emulations/Tests.Machines.FPS.Reference.md` : ajouter la ligne Saturn Refonte chip.
  - [x] Modifier `artifacts/Tests_Machines/Sega/Saturn/Benchmarks/Saturn.Fps.Reference.cs` : voie diagnostique explicite pour mesurer malgré la divergence visuelle constatée, sans modifier la référence ni accepter cette image comme valide ; consigner les deux empreintes et ValidForReference=false.
  - [x] Modifier `artifacts/Tests_Machines/Sega/Saturn/Benchmarks/Saturn.Fps.Reference.cs` : observer le cœur M68000 via ses propriétaires actuels Mc68000/_processor/_core, hors intervalle chronométré.
  - [x] Créer/remplacer les binaires Saturn dans `artifacts/Tests_Machines/Sega/Saturn/Current/{Debug,DebugOptimized,Release}` et les journaux dans Results.
  - [x] Créer `artifacts/Tests_Machines/Sega/Saturn/Temporary/Saturn.RefonteChip.Debug.Replay.nettrace` : collecte CPU ciblée de 10 s du processus actuel pour identifier la lenteur constatée ; consigner les constats dans ce rapport.
  - [x] Supprimer cette trace et sa conversion temporaire après extraction du constat utile.
  - [x] Modifier ce rapport : consigner le raccordement des chemins mémoire rapides constaté dans SaturnCpuExternalBus, sans attribuer de gain non mesuré.
  - [x] Modifier la ligne Saturn Refonte chip avec les six mesures, un résultat à la fois ; créer les JSON et captures dans Results et ScreenShots.
  - [x] Modifier ce rapport : consigner les vérifications, limites et résultats des deux machines, puis laisser l’audit en pause.

### Diagnostic ciblé de lenteur Saturn Debug — rejeu

Collecte EventPipe CPU de 10 s sur le processus du banc Debug interpréteur pendant le rejeu, avant chauffe/mesure. Analyse limitée aux segments CPU_TIME du SampleProfiler (les threads natifs en attente ne sont pas normalisés comme du temps CPU). Environ 55,05 % des échantillons CPU se terminent dans Monitor.Enter_Slowpath : 27,05 % sous C68k.Execute pour le son, 25,82 % sous ExecuteSelected du SH-2 esclave, 2,10 % sous celui du maître. Ces pourcentages sont des échantillons sur cette fenêtre, pas des nombres d’appels ni une mesure exhaustive.

Le code confirme que C68k.Execute et Sh2.ExecuteSelected acquièrent _portableGate même en interpréteur ; la machine les appelle par tranches pendant ExecuteFrame. Cela localise un coût de synchronisation important dans cette fenêtre. La cause exacte du passage lent du verrou et son poids sur le temps complet restent à établir ; aucun verrou supprimé, aucun changement de l’émulateur pour masquer le coût. La trace intervient uniquement dans le rejeu, pas dans les 30 s de mesure. Le rendu Saturn très sombre diffère indépendamment de la capture historique ; les résultats de cette campagne sont diagnostiques.

### Lecture ciblée du raccordement mémoire Saturn

`SaturnCpuExternalBus` implémente ISh2Bus/ISh2UnhandledInstructionBus/ISh2ReadWaitBus. Il route les lectures par tableaux de delegates et ne fournit pas TryMapFetch ni ISh2NativeMappedBus. Dans Sh7095.Compilation.Mapping, GetNativeReadMap dépend explicitement de ce second contrat ; les branches de TryMapFetch appellent _external.TryMapFetch lorsque le cache interne ne peut pas fournir une ligne. Ces chemins ne disposent donc pas du mapping direct externe via cette board. Ce constat est structurel ; son coût global ne peut pas être chiffré sans comparaison ciblée. Le cache matériel interne reste présent. Aucun changement de la board, du SH-2 ou des verrous pendant les mesures.

### Bilan SF7000 et Saturn — Refonte chip

Sources `2b2cb4b93e + worktree`, trois builds par machine sous `artifacts/Tests_Machines/Sega/<machine>/Current/{Debug,DebugOptimized,Release}`, 10 s de chauffe et au moins 30 s de mesure, un passage par case ; résultats inscrits séparément dès chaque fin. Aucun fichier de l’émulateur ni des puces modifié pour ces deux campagnes. Les builds réussissent ; avertissement NU1900 concernant l’accès au catalogue de vulnérabilités NuGet, sans erreur de compilation.

SF7000 :

| Refonte chip | 2b2cb4b93e + worktree | 391.767 | 388.661 | 4701.190 | 2199.309 | 4693.273 | 2203.469 |

Restauration binaire exacte, entrées natives présentes dans les trois cas dynarec ; six captures finales examinées, sans différence évidente de disposition. Ces captures statiques ne valident pas la progression du jeu. BIOS 8 Kio téléchargé à la demande explicite, source https://raw.githubusercontent.com/Abdess/retrobios/main/bios/Sega/SF-7000/sf7000.rom ; destination ApplicationData/Retro Media Lab/Emulation/Machines/sega/SF7000/Firmware/sf7000.rom ; SHA-256 FAC1A4367C7FC67BDFAB2ECFB2C59E37283B564E04BFFCDB6717478A6C613AFA, identique à la référence historique.

Saturn :

| Refonte chip | 2b2cb4b93e + worktree | 3.998 | 0.123 | 40.455 | 0.334 | 43.322 | 0.336 |

Rejeu interprété de 2731 trames avant chaque cas. Le rejeu Debug est très lent ; le natif n’est activé qu’après le rejeu pour les cas dynarec. Image initiale 52076101F0455EF24C9C075BFCB82E50B12C07CFAE1F570D7FE1531D5CD8199C différente de l’ancienne EAEC753A1A42C75C7D0EFB27682AB97DC815C850280D1F374267F68CE51E1AB3 : image initiale très sombre, les captures finales interpréteur sont plus lumineuses. La référence historique n’a pas été modifiée ; le mode diagnostique explicite conserve ValidForReference=false et les deux empreintes. Trois derniers contextes natifs SH-2 maître/esclave et M68000 sonore non nuls, DSP SCU/SCSP nuls dans les snapshots ; il ne s’agit pas de compteurs cumulés. La dernière trame porte les intervalles dynarec à environ 32,4–32,9 s, durée réelle utilisée dans le calcul FPS. Les captures finales sont conservées sous ScreenShots/Saturn.Nights.RefonteChip.Final.<configuration>.<mode>.png. Les causes complètes du ralentissement natif et de la divergence graphique restent non établies ; la collecte ciblée et la lecture mémoire décrites plus haut ne constituent pas une correction ni une preuve exhaustive de cause.

Résultats JSON : Results/Sf7000.RefonteChip.<configuration>.<mode>.json et Results/Saturn.RefonteChip.<configuration>.<mode>.json. Aucun gain attribué à une puce à partir de ces FPS globaux ; aucune comparaison causale avant/après, aucune correction expérimentale conservée. L’audit des puces reste en pause.
