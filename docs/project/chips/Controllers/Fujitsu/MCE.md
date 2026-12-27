# Fujitsu / MCE

Revue statique, sans build, test ni benchmark. Aucun fichier racine au départ. Les routes de machine concernées sont celles de SegaEmu ; aucune modification de GenesisPlusGXCS.

## Ordre de travail

- [x] Examiner MCE et ses routes dans l’ordre des fichiers puis des sous-dossiers.
  - [x] Préciser le nom du fichier de constantes du contexte graphique.
    - [x] Renommer `src/RetroMediaLab.Chips/Controllers/Fujitsu/MCE/Constants/Mce.Context.Constants.cs` en `Constants/Mce.Graphics.Context.Constants.cs` sans modifier les constantes, leur visibilité ou le format de SaveContext/LoadContext.
  - [x] Retirer le texte d’erreur brut des accès au contexte graphique.
    - [x] Modifier `Services/State/Mce.Graphics.Context.Capture.cs` et `Services/State/Mce.Graphics.Context.Restore.cs` : utiliser ChipException/ChipError.BufferTooSmall avec composant Mce, paramètre state et longueur fournie ; réutiliser la clé déjà présente dans les 30 fichiers Errors.resx.
    - [x] Supprimer `Constants/Mce.Diagnostics.cs` après retrait de ses deux références, sans ajouter de nouveau texte ni modifier les 28 octets du contexte.
  - [x] Documenter les 19 blocs/96 questions de `Constants/Mce.Context.Constants.cs` et corriger les défauts constatés dans ce fichier et ses routes.
  - [x] Documenter les 19 blocs/96 questions de `Constants/Mce.Diagnostics.cs` et corriger les défauts constatés dans ce fichier et ses routes.
  - [x] Ranger les tables graphiques avec leurs données.
    - [x] Déplacer `Services/Tables/Mce.Pixel.Priority.Table.cs` vers `Tables/Mce.Pixel.Priority.Table.cs` et remplacer son décalage littéral 8 par PreviousPixelTableShift, de même valeur.
    - [x] Déplacer `Services/Tables/Mce.Stamp.Cell.Table.cs` vers `Tables/Mce.Stamp.Cell.Table.cs`, sans modifier le contenu.
    - [x] Déplacer `Services/Tables/Mce.Stamp.Pixel.Table.cs` vers `Tables/Mce.Stamp.Pixel.Table.cs`, sans modifier le contenu.
  - [x] Unifier les valeurs du layout de priorité dans son consommateur graphique.
    - [x] Modifier `Services/Graphics/Mce.Graphics.Render.cs` : remplacer dans l’index PixelPriorityTable les littéraux du registre, des décalages et du masque par PriorityRegister, PriorityRegisterShift, PriorityMask, PriorityTableShift et PreviousPixelTableShift ; conserver les opérateurs et valeurs effectives.
  - [x] Documenter les 19 blocs/96 questions de `Constants/Mce.Graphics.Constants.cs` et corriger les défauts constatés dans ce fichier et ses routes.
  - [x] Séparer les domaines mémoire/graphiques et utiliser leurs valeurs nommées.
    - [x] Modifier `Constants/Mce.Memory.Constants.cs` et `Constants/Mce.Graphics.Constants.cs` : ajouter WordRamByteMask dérivé, nommer WordRamBank0/WordRamBank1 et définir SmallMapDotMask/LargeMapDotMask pour les coordonnées graphiques ; actualiser dans ce rapport les deux comptes de constantes graphiques devenus inexacts.
    - [x] Modifier `Services/Graphics/Mce.Graphics.Start.cs` et `Services/Graphics/Mce.Graphics.Render.cs` : utiliser les masques de coordonnées graphiques et les constantes existantes de taille/masque/ordre des octets Word RAM, à valeurs identiques.
    - [x] Modifier `Services/Dma/Mce.Dma.Program.Ram.cs` et `Services/Dma/Mce.Dma.Word.Ram.cs` : utiliser les constantes de fenêtre CDC, de registre d’adresse, de masque programme et de sélection de banque, sans changer les boucles ni les types de calcul.
    - [x] Modifier `Services/Memory/WordRam/Mce.Word.Ram.Switch.cs` : employer WordRamBank0/WordRamBank1 pour sélectionner les deux vues, sans changer l’entrelacement ni le mapping.
    - [x] Modifier `Services/Memory/Cell/Mce.Cell.Ram.Read.cs` et `Services/Memory/Cell/Mce.Cell.Ram.Write.cs` : utiliser WordRamBank0/WordRamBank1 et WordRamByteOrderXor sans changer les méthodes.
    - [x] Modifier `Services/Memory/Dot/Mce.Dot.Ram.Write.cs` : suivre le renommage privé des deux constantes de banque.
    - [x] Déplacer `Services/Tables/Mce.Cell.Address.Table.cs` vers `Tables/Mce.Cell.Address.Table.cs` sans changer la génération ; retirer ensuite le dossier Services/Tables devenu vide.
  - [x] Documenter les 19 blocs/96 questions de `Constants/Mce.Memory.Constants.cs` et corriger les défauts constatés dans ce fichier et ses routes.
  - [x] Documenter les 19 blocs/96 questions de `Constants/Mce.Register.Constants.cs` et corriger les défauts constatés dans ce fichier et ses routes.
  - [x] Ranger l’état graphique privé selon son rôle réel.
    - [x] Déplacer `Contracts/Mce.Graphics.State.cs` vers `State/Mce.Graphics.State.cs`, sans modifier les champs, la classe privée, le namespace ou ses accesseurs de vues RAM.
  - [x] Documenter les 19 blocs/96 questions de `Contracts/Mce.Graphics.State.cs` et corriger les défauts constatés dans ce fichier et ses routes.
  - [x] Ranger l’état vivant général selon son rôle réel.
    - [x] Déplacer `Contracts/Mce.State.cs` vers `State/Mce.State.cs` sans modifier les tableaux, propriétés, allocations ou signatures ; retirer le dossier Contracts devenu vide.
  - [x] Documenter les 19 blocs/96 questions de `Contracts/Mce.State.cs` et corriger les défauts constatés dans ce fichier et ses routes.
  - [x] Documenter les 19 blocs/96 questions de `Enums/Mce.Memory.Mapping.cs` et corriger les défauts constatés dans ce fichier et ses routes.
  - [x] Documenter les 19 blocs/96 questions de `Enums/Mce.Revision.cs` et corriger les défauts constatés dans ce fichier et ses routes.
  - [x] Limiter le port de fader à la consigne effectivement écrite.
    - [x] Modifier `src/RetroMediaLab.Chips/Controllers/Fujitsu/MCE/Interfaces/IMce.Bus.cs` : remplacer DriveFader par SetDriveFader(ushort value).
    - [x] Modifier `src/RetroMediaLab.Chips/Controllers/Fujitsu/MCE/Services/Registers/Mce.Sub.Register.Write.Word.cs` : envoyer les trois consignes existantes au port SetDriveFader, sans changer les formules.
    - [x] Modifier `src/RetroMediaLab.Emulation.Sega/Emulators/SegaEmu/Machines/MegaCd/Hardware/Scd.Mce.Bus.cs` : appliquer la consigne au même élément du fader CDD, sans exposer son tableau au MCE.
    - [x] Modifier `tests/RetroMediaLab.Chips.Tests/Shared/Controllers/MegaCd.Chip.Bus.cs` : implémenter SetDriveFader et conserver DriveFader comme observation du double existant.
  - [x] Documenter les 19 blocs/96 questions de `Interfaces/IMce.Bus.cs` et corriger les défauts constatés dans ce fichier et ses routes.
  - [x] Ranger les références d’instance du MCE avec son état.
    - [x] Modifier `src/RetroMediaLab.Chips/Controllers/Fujitsu/MCE/Services/Mce.cs` et `State/Mce.State.cs` : déplacer uniquement les champs readonly _bus, _graphicsState et _wordRam dans State ; ajouter son import Common.Memory.
  - [x] Documenter les 19 blocs/96 questions de `Services/Mce.cs` et corriger les défauts constatés dans ce fichier et ses routes.
  - [x] Réunir l’initialisation graphique dans son point d’entrée.
    - [x] Modifier `src/RetroMediaLab.Chips/Controllers/Fujitsu/MCE/Services/Control/Mce.Control.Initialize.cs` et `Mce.Control.Reset.cs` : transférer le corps de ClearState dans Initialize et supprimer le relais privé devenu inutile, sans changer les neuf affectations.
  - [x] Documenter les 19 blocs/96 questions de `Services/Control/Mce.Control.Initialize.cs` et corriger les défauts constatés dans ce fichier et ses routes.
  - [x] Séparer les registres de l’initialisation RAM.
    - [x] Modifier `src/RetroMediaLab.Chips/Controllers/Fujitsu/MCE/Services/Control/Mce.Control.Registers.cs` et `Mce.Control.Initialize.cs` : déplacer InitializeMemory avec ses trois Array.Clear, sans changer ses appels ni fusionner les deux API ; préciser dans ce rapport les deux responsabilités d’initialisation conservées.
  - [x] Documenter les 19 blocs/96 questions de `Services/Control/Mce.Control.Registers.cs` et corriger les défauts constatés dans ce fichier et ses routes.
  - [x] Retirer le relais de reset graphique sans autre consommateur.
    - [x] Modifier `src/RetroMediaLab.Chips/Controllers/Fujitsu/MCE/Services/Control/Mce.Control.Reset.cs` : mettre l’unique affectation Cycles = 0 directement dans Reset et supprimer ResetGraphics, sans toucher les autres champs.
  - [x] Documenter les 19 blocs/96 questions de `Services/Control/Mce.Control.Reset.cs` et corriger les défauts constatés dans ce fichier et ses routes.
  - [x] Réutiliser les vues mémoire durant le DMA programme.
    - [x] Modifier `src/RetroMediaLab.Chips/Controllers/Fujitsu/MCE/Services/Dma/Mce.Dma.Program.Ram.cs` : récupérer la vue CDC une fois après les compteurs si des mots restent, préparer la vue ushort de destination une fois et indexer cette vue avec dst_index >> 1 ; conserver assemblage big-endian, masques, nombre de mots et mises à jour des compteurs.
  - [x] Documenter les 19 blocs/96 questions de `Services/Dma/Mce.Dma.Program.Ram.cs` et corriger les défauts constatés dans ce fichier et ses routes.
  - [x] Documenter les 19 blocs/96 questions de `Services/Dma/Mce.Dma.Word.Ram.cs` et corriger les défauts constatés dans ce fichier et ses routes.
  - [x] Préparer les paramètres invariants du rendu de ligne.
    - [x] Modifier `src/RetroMediaLab.Chips/Controllers/Fujitsu/MCE/Constants/Mce.Register.Constants.cs` : nommer GraphicsControlRegister avec la valeur existante 0x58 >> 1.
    - [x] Modifier `src/RetroMediaLab.Chips/Controllers/Fujitsu/MCE/Constants/Mce.Graphics.Constants.cs` : nommer les masques de coordonnées, index de stamp, transformation et index des tables déjà utilisés par RenderLine, sans changer leurs valeurs.
    - [x] Modifier `src/RetroMediaLab.Chips/Controllers/Fujitsu/MCE/Services/Graphics/Mce.Graphics.Render.cs` : lire le contrôle une fois par ligne ; après l’avancement de trace, retourner pour une largeur nulle puis capturer MapPointer et la base de priorité hors boucle ; utiliser les constantes et calculer une seule fois l’adresse du pixel destination, en conservant l’ordre des accès RAM.
  - [x] Distinguer les deux décalages de huit bits du rendu.
    - [x] Modifier `src/RetroMediaLab.Chips/Controllers/Fujitsu/MCE/Constants/Mce.Graphics.Constants.cs` et `Services/Graphics/Mce.Graphics.Render.cs` : définir GraphicsCoordinateFractionBits = 8 pour les coordonnées, indépendamment de StampAddressShift = 8 pour l’adresse de stamp ; appliquer aussi PixelMask/HighPixelMask à l’octet final.
  - [x] Documenter les 19 blocs/96 questions de `Services/Graphics/Mce.Graphics.Render.cs` et corriger les défauts constatés dans ce fichier et ses routes.
  - [x] Corriger et clarifier le démarrage graphique.
    - [x] Modifier `src/RetroMediaLab.Chips/Controllers/Fujitsu/MCE/Constants/Mce.Register.Constants.cs` et `Constants/Mce.Graphics.Constants.cs` : nommer les registres, modes, masques, décalages et coûts déjà employés par Start.
    - [x] Modifier `src/RetroMediaLab.Chips/Controllers/Fujitsu/MCE/Services/Graphics/Mce.Graphics.Start.cs` : réunir Start et StartGraphics ; lire largeur et décalage une fois ; rétablir les parenthèses de la formule C de gfx_start pour CyclesPerLine ; conserver les quatre modes et les autres effets.
    - [x] Modifier `src/RetroMediaLab.Chips/Controllers/Fujitsu/MCE/Services/Registers/Mce.Sub.Register.Write.Word.cs` : appeler Start au déclenchement graphique, sans changer l’écriture du registre ni le cycle fourni.
    - [x] Modifier `docs/project/chips/Controllers/Fujitsu/MCE.md` : consigner la formule corrigée et la source https://github.com/ekeeke/Genesis-Plus-GX/blob/master/core/cd_hw/gfx.c ; préciser que le fork GenesisPlusGXCS n’a pas été modifié.
  - [x] Documenter les 19 blocs/96 questions de `Services/Graphics/Mce.Graphics.Start.cs` et corriger les défauts constatés dans ce fichier et ses routes.
  - [x] Réunir la mise à jour graphique et ses compteurs communs.
    - [x] Modifier `src/RetroMediaLab.Chips/Controllers/Fujitsu/MCE/Constants/Mce.Register.Constants.cs` et `Constants/Mce.Graphics.Constants.cs` : nommer registre hauteur, masque IRQ, attribution Word RAM, polling graphique, interruption et avance de ligne existants.
    - [x] Modifier `src/RetroMediaLab.Chips/Controllers/Fujitsu/MCE/Services/Graphics/Mce.Graphics.Update.cs` : fusionner UpdateGraphics dans Update ; calculer une seule fois les lignes retenues et les compteurs ; conserver les callbacks de fin avant RenderLine ; lire la largeur une fois après ces callbacks.
    - [x] Modifier `src/RetroMediaLab.Chips/Controllers/Fujitsu/MCE/Services/Registers/Mce.Sub.Register.Write.Byte.cs` et `Mce.Sub.Register.Write.Word.cs` : remplacer les appels privés UpdateGraphics par Update aux mêmes cycles et aux mêmes emplacements.
  - [x] Documenter les 19 blocs/96 questions de `Services/Graphics/Mce.Graphics.Update.cs` et corriger les défauts constatés dans ce fichier et ses routes.
  - [x] Limiter l’acquittement MCE à son effet matériel.
    - [x] Créer `src/RetroMediaLab.Chips/Controllers/Fujitsu/MCE/Constants/Mce.Interrupt.Constants.cs` : constantes privées MainCpuInterruptLevel = 2, MainCpuInterruptRequestMask = 1 et InterruptPriorityShift = 1.
    - [x] Modifier `src/RetroMediaLab.Chips/Controllers/Fujitsu/MCE/Services/Interrupts/Mce.Interrupt.Acknowledge.cs` : retourner void, retirer la sentinelle -1 inutilisée et utiliser ResetRegister, InterruptMaskRegister et les constantes d’interruption ; conserver l’ordre des effets.
    - [x] Modifier `tests/RetroMediaLab.Chips.Tests/Controllers/Fujitsu/MCE/Mce.State.Tables.Tests.cs` : remplacer l’assertion du résultat logiciel supprimé par l’appel void, conserver le contrôle PendingInterrupts et vérifier la ligne IRQ republiée à zéro ; ne pas exécuter le test.
  - [x] Documenter les 19 blocs/96 questions de `Services/Interrupts/Mce.Interrupt.Acknowledge.cs` et corriger les défauts constatés dans ce fichier et ses routes.
  - [x] Documenter les 19 blocs/96 questions de `Constants/Mce.Interrupt.Constants.cs` créé pendant l’acquittement et vérifier ses consommateurs.
  - [x] Partager les lectures cellule entre les deux banques.
    - [x] Modifier `src/RetroMediaLab.Chips/Controllers/Fujitsu/MCE/Constants/Mce.Memory.Constants.cs` : définir CellTableAddressShift = 2 pour le décodage existant des adresses cellule.
    - [x] Modifier `src/RetroMediaLab.Chips/Controllers/Fujitsu/MCE/Services/Memory/Cell/Mce.Cell.Ram.Read.cs` : conserver les quatre API publiques, remplacer les quatre méthodes privées par ReadCellByte/ReadCellWord paramétrées par banque et conserver masques, table et ordre d’octets.
  - [x] Documenter les 19 blocs/96 questions de `Services/Memory/Cell/Mce.Cell.Ram.Read.cs` et corriger les défauts constatés dans ce fichier et ses routes.
  - [x] Partager les écritures cellule entre les deux banques.
    - [x] Modifier `src/RetroMediaLab.Chips/Controllers/Fujitsu/MCE/Services/Memory/Cell/Mce.Cell.Ram.Write.cs` : conserver les quatre API publiques et remplacer les quatre méthodes privées par WriteCellByte/WriteCellWord paramétrées par banque ; utiliser CellTableAddressShift, conserver les lanes et les troncatures byte/ushort.
  - [x] Documenter les 19 blocs/96 questions de `Services/Memory/Cell/Mce.Cell.Ram.Write.cs` et corriger les défauts constatés dans ce fichier et ses routes.
  - [x] Partager les lectures pixel entre les deux banques.
    - [x] Modifier `src/RetroMediaLab.Chips/Controllers/Fujitsu/MCE/Constants/Mce.Graphics.Constants.cs` : définir PackedPixelLaneMask = 1u pour la parité des pixels empaquetés.
    - [x] Modifier `src/RetroMediaLab.Chips/Controllers/Fujitsu/MCE/Services/Memory/Dot/Mce.Dot.Ram.Read.cs` : garder les quatre entrées publiques, partager ReadDotByte/ReadDotWord avec banque constante et lire directement la Span de la banque courante ; conserver le décodage et les deux nibbles du résultat word.
  - [x] Documenter les 19 blocs/96 questions de `Services/Memory/Dot/Mce.Dot.Ram.Read.cs` et corriger les défauts constatés dans ce fichier et ses routes.
  - [x] Unifier le masque de parité pixel dans l’écriture.
    - [x] Modifier `src/RetroMediaLab.Chips/Controllers/Fujitsu/MCE/Services/Memory/Dot/Mce.Dot.Ram.Write.cs` : utiliser PackedPixelLaneMask dans WriteDotByte, sans changer l’assemblage des nibbles ni l’application de la priorité.
  - [x] Documenter les 19 blocs/96 questions de `Services/Memory/Dot/Mce.Dot.Ram.Write.cs` et corriger les défauts constatés dans ce fichier et ses routes.
  - [x] Regrouper les écritures RAM programme et leur seuil de protection.
    - [x] Modifier `src/RetroMediaLab.Chips/Controllers/Fujitsu/MCE/Constants/Mce.Memory.Constants.cs` : définir ProgramRamProtectionShift = 9 et ProgramRamByteOrderXor = 1u.
    - [x] Renommer `src/RetroMediaLab.Chips/Controllers/Fujitsu/MCE/Services/Memory/ProgramRam/Mce.Program.Ram.Write.Byte.cs` en `Mce.Program.Ram.Write.cs` : y réunir WriteProgramByte/WriteProgramWord avec leurs masques et troncatures, puis supprimer `Mce.Program.Ram.Write.Word.cs` ; exposer ProgramWriteProtectionLength calculé par la puce pour ses deux écritures et le mapping natif.
    - [x] Modifier `src/RetroMediaLab.Emulation.Sega/Emulators/SegaEmu/Machines/MegaCd/Hardware/Scd.Native.Memory.cs` : utiliser _mce.ProgramWriteProtectionLength dans NativeWriteProtection au lieu de décoder directement le registre.
  - [x] Documenter les 19 blocs/96 questions de `Services/Memory/ProgramRam/Mce.Program.Ram.Write.Byte.cs` et corriger les défauts constatés dans ce fichier et ses routes.
  - [x] Documenter les 19 blocs/96 questions de `Services/Memory/ProgramRam/Mce.Program.Ram.Write.Word.cs` et corriger les défauts constatés dans ce fichier et ses routes.
  - [x] Permuter les vues Word RAM avec des spans préparées une fois.
    - [x] Modifier `src/RetroMediaLab.Chips/Controllers/Fujitsu/MCE/Constants/Mce.Memory.Constants.cs` : nommer WordRam1MMode = 4, WordRamInterleaveWidth = 2 et renommer WordRamInterleavedWords en WordRamInterleavedPairs avec la même valeur dérivée de deux ushort.
    - [x] Modifier `src/RetroMediaLab.Chips/Controllers/Fujitsu/MCE/Services/Memory/WordRam/Mce.Word.Ram.Switch.cs` : préparer les trois Span<ushort> par MemoryMarshal.Cast, indexer les paires dans le même ordre de copie, conserver les deux commandes de mapping de chaque branche.
  - [x] Documenter les 19 blocs/96 questions de `Services/Memory/WordRam/Mce.Word.Ram.Switch.cs` et corriger les défauts constatés dans ce fichier et ses routes.
  - [x] Actualiser les comptes de constantes après les corrections des consommateurs.
    - [x] Modifier `docs/project/chips/Controllers/Fujitsu/MCE.md` : remplacer les anciens comptes des sections Constants par les comptes actuels 66 graphiques, 32 mémoire et 32 registres, tous avec consommateurs ; conserver les réponses et leur ordre.
  - [x] Nommer le décodage des lectures byte du bus principal.
    - [x] Modifier `src/RetroMediaLab.Chips/Controllers/Fujitsu/MCE/Constants/Mce.Register.Constants.cs` : définir masque d’adresse principal, borne de lecture, plage de communication, décalages de registre/polling, adresses dérivées des registres existants et masques de lecture mémoire/CDC.
    - [x] Modifier `src/RetroMediaLab.Chips/Controllers/Fujitsu/MCE/Services/Registers/Mce.Main.Register.Read.Byte.cs` : utiliser ces constantes et retirer les casts imbriqués ; conserver les mêmes conditions, appels SynchronizeSubCpu/DetectMainPolling et accès open bus avec l’adresse d’origine.
  - [x] Documenter les 19 blocs/96 questions de `Services/Registers/Mce.Main.Register.Read.Byte.cs` et corriger les défauts constatés dans ce fichier et ses routes.
  - [x] Garder les constats de consommation indépendants des ajouts suivants.
    - [x] Modifier `docs/project/chips/Controllers/Fujitsu/MCE.md` : remplacer les comptes numériques devenus transitoires des réponses Constants par le constat que toutes les constantes actuelles ont des consommateurs ; conserver les valeurs de taille et les limites matérielles utiles.
  - [x] Replacer le handshake du port hôte CDC dans son propriétaire MCE.
    - [x] Créer `src/RetroMediaLab.Chips/Controllers/Fujitsu/MCE/Constants/Mce.Cdc.Constants.cs` : constantes privées des accès main/sub 0x42/0x43, acceptation 0x47, fin 0x80 et data-ready 0x40/0xbf.
    - [x] Créer `src/RetroMediaLab.Chips/Controllers/Fujitsu/MCE/Services/Registers/Mce.Cdc.Host.Read.cs` : ReadCdcHost privé possède la lecture du latch et les bits MCE ; garder l’affectation du nouveau mot avant l’avancement CDC.
    - [x] Modifier `src/RetroMediaLab.Chips/Controllers/Fujitsu/MCE/Interfaces/IMce.Bus.cs` : remplacer ReadCdcHost(byte) par PeekCdcTransferWord et AdvanceCdcTransferWord.
    - [x] Modifier `src/RetroMediaLab.Emulation.Sega/Emulators/SegaEmu/Machines/MegaCd/Hardware/Scd.Mce.Bus.cs` : raccorder ces deux ports aux API publiques de LC8951, sans décoder les registres MCE.
    - [x] Modifier `src/RetroMediaLab.Chips/Controllers/Fujitsu/MCE/Services/Registers/Mce.Main.Register.Read.Word.cs`, `Mce.Main.Register.Write.Word.cs`, `Mce.Sub.Register.Read.Word.cs` et `Mce.Sub.Register.Write.Word.cs` : appeler ReadCdcHost interne avec les accès nommés ; conserver les synchronisations existantes.
    - [x] Modifier `src/RetroMediaLab.Emulation.Sega/Emulators/SegaEmu/Machines/MegaCd/Hardware/Scd.Cdc.Binding.cs` : retirer cdc_host_r et ReadCdcHost devenus inutiles après transfert du traitement dans MCE.
    - [x] Modifier `src/RetroMediaLab.Emulation.Sega/Emulators/SegaEmu/Constants/MegaCd.Cdc.Constants.cs` : retirer seulement DataReadyClear et HostAccessMask, désormais privés au MCE et sans autre consommateur machine.
    - [x] Modifier `src/RetroMediaLab.Emulation.Sega/Emulators/SegaEmu/Machines/ThirtyTwoX/Buses/ThirtyTwoX.Board.Chip.Wiring.cs` : retirer le relais privé cdc_host_r sans appelant.
    - [x] Modifier `src/RetroMediaLab.Emulation.Sega/Emulators/SegaEmu/Machines/MegaDrive/Buses/MegaDriveII.Board.Chip.Wiring.cs` : retirer le relais privé cdc_host_r sans appelant.
    - [x] Modifier `src/RetroMediaLab.Emulation.Sega/Emulators/SegaEmu/Machines/MegaDrive/Buses/MegaDrive.Board.Chip.Wiring.cs` : retirer le relais privé cdc_host_r sans appelant.
    - [x] Modifier `src/RetroMediaLab.Emulation.Sega/Emulators/SegaEmu/Machines/MegaCd/Buses/MegaCdThirtyTwoX.Board.Chip.Wiring.cs` : retirer le relais privé cdc_host_r sans appelant.
    - [x] Modifier `src/RetroMediaLab.Emulation.Sega/Emulators/SegaEmu/Machines/MegaCd/Buses/MegaCdII.Board.Chip.Wiring.cs` : retirer le relais privé cdc_host_r sans appelant.
    - [x] Modifier `src/RetroMediaLab.Emulation.Sega/Emulators/SegaEmu/Machines/MegaCd/Buses/MegaCd.Board.Chip.Wiring.cs` : retirer le relais privé cdc_host_r sans appelant.
    - [x] Modifier `src/RetroMediaLab.Emulation.Sega/Emulators/SegaEmu/Machines/Pico/Buses/Pico.Board.Chip.Wiring.cs` : retirer le relais privé cdc_host_r sans appelant.
    - [x] Modifier `tests/RetroMediaLab.Chips.Tests/Shared/Controllers/MegaCd.Chip.Bus.cs` : implémenter les deux nouveaux ports à la place du stub ReadCdcHost.
    - [x] Modifier `tests/RetroMediaLab.LocalEmulationTests/Emulation/SegaEmu/Scd.Cdc.Binding.Tests.cs` : passer les deux lectures de latch par Controller.ReadMainWord(0x08), conserver les données, compteurs, flags et IRQ attendus ; aucun test exécuté.
    - [x] Modifier `docs/project/chips/Controllers/Fujitsu/MCE.md` : actualiser les descriptions du bus après déplacement du handshake ; consigner l’ordre latch puis Advance et la suppression des relais sans appelants.
  - [x] Clarifier les lectures word du port principal sans changer leurs effets.
    - [x] Créer `src/RetroMediaLab.Chips/Controllers/Fujitsu/MCE/Constants/Mce.Timer.Constants.cs` : constantes privées TimerCyclesPerTick = 384 * 4 et StopwatchCounterMask = 0xfff.
    - [x] Modifier `src/RetroMediaLab.Chips/Controllers/Fujitsu/MCE/Constants/Mce.Register.Constants.cs` : nommer MainMemoryWordReadMask = 0xffc7, RegisterByteBits = 8 et RegisterWordPollingMask = 3u.
    - [x] Modifier `src/RetroMediaLab.Chips/Controllers/Fujitsu/MCE/Services/Registers/Mce.Main.Register.Read.Word.cs` : utiliser les registres et constantes nommés, conserver le test data-ready avant synchronisation, le calcul uint du stopwatch et l’adresse d’origine pour l’open bus.
  - [x] Distinguer les deux usages de l’adresse 0x06 sur les ports principal et secondaire.
    - [x] Modifier `src/RetroMediaLab.Chips/Controllers/Fujitsu/MCE/Constants/Mce.Register.Constants.cs` et `Services/Registers/Mce.Main.Register.Read.Word.cs` : définir MainBootLatchAddress = 0x06 et l’utiliser pour le port BootLatch, sans le décrire comme le registre CDC du port secondaire.
  - [x] Documenter les 19 blocs/96 questions de `Services/Registers/Mce.Main.Register.Read.Word.cs` et corriger les défauts constatés dans ce fichier et ses routes.
  - [x] Documenter les 19 blocs/96 questions de `Constants/Mce.Cdc.Constants.cs` créé pour le port hôte et vérifier ses consommateurs.
  - [x] Employer l’unité de timer commune dans ses consommateurs liés.
    - [x] Modifier `src/RetroMediaLab.Chips/Controllers/Fujitsu/MCE/Services/Registers/Mce.Sub.Register.Read.Word.cs` : remplacer seulement (384 * 4) et 4095 par TimerCyclesPerTick et StopwatchCounterMask, en gardant la division int.
    - [x] Modifier `src/RetroMediaLab.Chips/Controllers/Fujitsu/MCE/Services/Registers/Mce.Sub.Register.Write.Byte.cs` et `Mce.Sub.Register.Write.Word.cs` : employer TimerCyclesPerTick pour les mêmes produits et divisions, sans changer l’ordre ni les types.
    - [x] Modifier `src/RetroMediaLab.Chips/Controllers/Fujitsu/MCE/Services/Timers/Mce.Stopwatch.cs` et `Mce.Timer.Advance.cs` : employer TimerCyclesPerTick et StopwatchCounterMask là où leurs valeurs étaient répétées, sans modifier la logique de progression.
  - [x] Documenter les 19 blocs/96 questions de `Constants/Mce.Timer.Constants.cs` créé pour les horloges et vérifier ses consommateurs.
  - [x] Documenter les 19 blocs/96 questions de `Services/Registers/Mce.Cdc.Host.Read.cs` créé pour replacer le handshake dans MCE et vérifier ses routes.
  - [x] Partager les transitions de contrôle principal sans confondre les largeurs.
    - [x] Modifier `src/RetroMediaLab.Chips/Controllers/Fujitsu/MCE/Constants/Mce.Register.Constants.cs` : nommer les bits de contrôle CPU, les états STOP/WAIT utilisés par le bus existant, les adresses de contrôle et les masques de communication/index.
    - [x] Modifier `src/RetroMediaLab.Chips/Controllers/Fujitsu/MCE/Constants/Mce.Memory.Constants.cs` : nommer les bits DMNA/RET et les masques d’écriture banque/protection byte et word.
    - [x] Modifier `src/RetroMediaLab.Chips/Controllers/Fujitsu/MCE/Constants/Mce.Interrupt.Constants.cs` : nommer le bit pending IRQ principale, sa position word et le masque de synchronisation polling byte existants.
    - [x] Créer `src/RetroMediaLab.Chips/Controllers/Fujitsu/MCE/Services/Registers/Mce.Main.Register.Write.Control.cs` : helpers privés WriteMainCpuControl et WriteMainMemoryControl ; ce dernier reçoit le masque d’écriture pour garder les champs distincts des accès byte/word, avec les callbacks dans le même ordre.
    - [x] Modifier `src/RetroMediaLab.Chips/Controllers/Fujitsu/MCE/Services/Registers/Mce.Main.Register.Write.Byte.cs` : appeler les deux helpers ; garder les effets IRQ byte, les flags, le décodage de communication et les écritures unused à leur place.
    - [x] Modifier `src/RetroMediaLab.Chips/Controllers/Fujitsu/MCE/Services/Registers/Mce.Main.Register.Write.Word.cs` : appeler les mêmes helpers avec le masque word ; garder l’IRQ après contrôle CPU, BootLatch, le latch CDC et la lane particulière des flags.
    - [x] Modifier `docs/project/chips/Controllers/Fujitsu/MCE.md` : actualiser le constat des constantes IRQ et noter que le décodage de communication conserve celui de la source mem68k.c, sans corriger un alias sur une supposition.
  - [x] Documenter les 19 blocs/96 questions de `Services/Registers/Mce.Main.Register.Write.Byte.cs` et corriger les défauts constatés dans ce fichier et ses routes.
  - [x] Documenter les 19 blocs/96 questions de `Services/Registers/Mce.Main.Register.Write.Control.cs` créé pour les transitions communes et vérifier les deux largeurs.
  - [x] Documenter les 19 blocs/96 questions de `Services/Registers/Mce.Main.Register.Write.Word.cs` et corriger les défauts constatés dans ce fichier et ses routes.
  - [x] Corriger le nommage CDD/font et le décodage byte secondaire.
    - [x] Modifier `src/RetroMediaLab.Chips/Controllers/Fujitsu/MCE/Constants/Mce.Register.Constants.cs` : renommer les anciens Font 0x40..0x4a en CddStatus4/CddCommand0..4, nommer les vrais registres FontColor 0x4c et FontPattern 0x4e ainsi que le décodage secondaire existant.
    - [x] Modifier `src/RetroMediaLab.Chips/Controllers/Fujitsu/MCE/Services/Control/Mce.Control.Registers.cs` : suivre les noms CDD corrigés dans ResetPeripheralRegisters, sans changer une adresse ni une valeur.
    - [x] Modifier `src/RetroMediaLab.Chips/Controllers/Fujitsu/MCE/Constants/Mce.Memory.Constants.cs` : nommer PcmByteAddressShift = 1 pour le câblage PCM existant.
    - [x] Créer `src/RetroMediaLab.Chips/Controllers/Fujitsu/MCE/Constants/Mce.Font.Constants.cs` : nommer plage de sortie, sélection de groupe, sélection de couleur et nombre de pixels par byte.
    - [x] Modifier `src/RetroMediaLab.Chips/Controllers/Fujitsu/MCE/Services/Registers/Mce.Sub.Register.Read.Byte.cs` : employer les constantes et calculer seulement les deux pixels de la lane retournée ; conserver PCM/open bus, polling et miroir subcode.
    - [x] Modifier `docs/project/chips/Controllers/Fujitsu/MCE.md` : préciser les rôles CDD des constantes corrigées et le calcul des seuls pixels retournés, sans gain de temps chiffré.
  - [x] Replacer l’auto-incrément du sélecteur CDC dans MCE.
    - [x] Créer `src/RetroMediaLab.Chips/Controllers/Fujitsu/MCE/Services/Registers/Mce.Cdc.Register.Access.cs` : helpers privés de lecture/écriture utilisant le sélecteur MCE puis AdvanceCdcRegisterAddress après le callback, avec zéro maintenu et le masque fourni par le bus.
    - [x] Modifier `src/RetroMediaLab.Chips/Controllers/Fujitsu/MCE/Interfaces/IMce.Bus.cs` : transmettre explicitement byte address à ReadCdcRegister et WriteCdcRegister.
    - [x] Modifier `src/RetroMediaLab.Emulation.Sega/Emulators/SegaEmu/Machines/MegaCd/Hardware/Scd.Mce.Bus.cs` : raccorder directement ces adresses aux API ReadRegister/WriteRegister de LC8951.
    - [x] Modifier `src/RetroMediaLab.Chips/Controllers/Fujitsu/MCE/Services/Registers/Mce.Sub.Register.Read.Byte.cs`, `Mce.Sub.Register.Read.Word.cs`, `Mce.Sub.Register.Write.Byte.cs` et `Mce.Sub.Register.Write.Word.cs` : appeler les helpers MCE aux mêmes ports et conserver la largeur de données.
    - [x] Modifier `src/RetroMediaLab.Emulation.Sega/Emulators/SegaEmu/Machines/MegaCd/Hardware/Scd.Cdc.Binding.cs` : retirer cdc_reg_r, cdc_reg_w et AdvanceCdcAddress après transfert complet de leur logique MCE.
    - [x] Modifier `tests/RetroMediaLab.Chips.Tests/Shared/Controllers/MegaCd.Chip.Bus.cs` : adapter les deux stubs aux arguments d’adresse explicites ; aucun test exécuté.
    - [x] Modifier `docs/project/chips/Controllers/Fujitsu/MCE.md` : actualiser le contrat bus et préciser que l’incrément observe la valeur du sélecteur après le callback CDC.
  - [x] Documenter les 19 blocs/96 questions de `Services/Registers/Mce.Sub.Register.Read.Byte.cs` et corriger les défauts constatés dans ce fichier et ses routes.
  - [x] Documenter les 19 blocs/96 questions de `Constants/Mce.Font.Constants.cs` créé pour la lecture de police et vérifier ses consommateurs.
  - [x] Documenter les 19 blocs/96 questions de `Services/Registers/Mce.Cdc.Register.Access.cs` créé pour l’auto-incrément et vérifier ses routes.
  - [x] Clarifier le décodage word secondaire avec ses effets propres.
    - [x] Modifier `src/RetroMediaLab.Chips/Controllers/Fujitsu/MCE/Constants/Mce.Register.Constants.cs` et `Constants/Mce.Font.Constants.cs` : définir SubMemoryWordReadMask = 0xff1f et la dernière adresse de sortie font word 0x56 dérivée de la plage byte.
    - [x] Modifier `src/RetroMediaLab.Chips/Controllers/Fujitsu/MCE/Services/Registers/Mce.Sub.Register.Read.Word.cs` : utiliser les constantes et les quatre pixels utiles ; conserver l’arithmétique int du stopwatch, les ports CDC, la synchronisation communication et le miroir subcode.
    - [x] Modifier `docs/project/chips/Controllers/Fujitsu/MCE.md` : actualiser les consommateurs des constantes font pour les lectures byte/word sans conserver un compte devenu transitoire.
  - [x] Documenter les 19 blocs/96 questions de `Services/Registers/Mce.Sub.Register.Read.Word.cs` et corriger les défauts constatés dans ce fichier et ses routes.
  - [x] Partager les transitions secondaires tout en conservant les largeurs d’entrée.
    - [x] Modifier `src/RetroMediaLab.Chips/Controllers/Fujitsu/MCE/Constants/Mce.Register.Constants.cs` : nommer les adresses et plages de décodage secondaire, le timer, le reset périphérique et le masque byte de données existants.
    - [x] Modifier `src/RetroMediaLab.Chips/Controllers/Fujitsu/MCE/Constants/Mce.Memory.Constants.cs` et `Constants/Mce.Cdc.Constants.cs` : nommer les masques de mode/propriété Word RAM et le sélecteur de destination CDC existants.
    - [x] Modifier `src/RetroMediaLab.Chips/Controllers/Fujitsu/MCE/Constants/Mce.Interrupt.Constants.cs` : nommer le miroir d’activation IRQ et le masque d’effacement de l’IRQ graphique existants.
    - [x] Créer `src/RetroMediaLab.Chips/Controllers/Fujitsu/MCE/Services/Registers/Mce.Sub.Register.Write.Control.cs` : helpers privés WriteSubMemoryControl, RestartSubCdcDma, WriteSubTimer et WriteSubInterruptMask ; conserver les lectures d’état après callbacks et les ordres mapping/registre/DMA.
    - [x] Modifier `src/RetroMediaLab.Chips/Controllers/Fujitsu/MCE/Services/Registers/Mce.Sub.Register.Write.Byte.cs` : utiliser les helpers et le décodage nommé, conserver les ports réservés, la réplication vers word et les lanes PCM.
    - [x] Modifier `src/RetroMediaLab.Chips/Controllers/Fujitsu/MCE/Services/Registers/Mce.Sub.Register.Write.Word.cs` : remplacer seulement les blocs mémoire, CDC, timer et IRQ par les appels communs avec la normalisation word existante ; retirer l’import Common.Memory inutilisé.
    - [x] Modifier `docs/project/chips/Controllers/Fujitsu/MCE.md` : consigner les différences de normalisation byte/word et actualiser les consommateurs des constantes CDC.
  - [x] Rendre le port fader indépendant du montage machine.
    - [x] Modifier `src/RetroMediaLab.Chips/Controllers/Fujitsu/MCE/Interfaces/IMce.Bus.cs` et `Services/Registers/Mce.Sub.Register.Write.Word.cs` : transmettre la valeur brute par WriteDriveFader(uint), sans HardwareType.
    - [x] Créer `src/RetroMediaLab.Emulation.Sega/Emulators/SegaEmu/Machines/MegaCd/Hardware/Scd.Audio.Fader.cs` et `Hardware/Constants/Scd.Audio.Fader.Constants.cs`, puis modifier `Hardware/Scd.Mce.Bus.cs` : conserver les trois conversions côté machine.
    - [x] Modifier `tests/RetroMediaLab.Chips.Tests/Shared/Controllers/MegaCd.Chip.Bus.cs` et le présent rapport : suivre le nouveau contrat et retirer le stockage factice inutilisé.
  - [x] Documenter les 19 blocs/96 questions de `Services/Registers/Mce.Sub.Register.Write.Byte.cs` et corriger les défauts constatés dans ce fichier et ses routes.
  - [x] Documenter les 19 blocs/96 questions de `Services/Registers/Mce.Sub.Register.Write.Control.cs` créé pour les transitions communes et vérifier ses deux appelants.
  - [x] Clarifier le décodage word sans modifier ses effets.
    - [x] Modifier `src/RetroMediaLab.Chips/Controllers/Fujitsu/MCE/Constants/Mce.Register.Constants.cs` : nommer le masque de polling word et le bit de contrôle CDD.
    - [x] Modifier `src/RetroMediaLab.Chips/Controllers/Fujitsu/MCE/Services/Registers/Mce.Sub.Register.Write.Word.cs` : réutiliser les index/adresses nommés, retirer les casts imbriqués et garder l’arithmétique unchecked et l’ordre des callbacks.
  - [x] Documenter les 19 blocs/96 questions de `Services/Registers/Mce.Sub.Register.Write.Word.cs` et corriger les défauts constatés dans ce fichier et ses routes.
  - [x] Documenter les 19 blocs/96 questions de `Services/State/Mce.Graphics.Context.Capture.cs` et corriger les défauts constatés dans ce fichier et ses routes.
  - [x] Documenter les 19 blocs/96 questions de `Services/State/Mce.Graphics.Context.Restore.cs` et corriger les défauts constatés dans ce fichier et ses routes.
  - [x] Nommer les paramètres du calcul d’adresses de cellules.
    - [x] Modifier `src/RetroMediaLab.Chips/Controllers/Fujitsu/MCE/Constants/Mce.Memory.Constants.cs` : définir masques et shifts des quatre dispositions de cellules.
    - [x] Modifier `src/RetroMediaLab.Chips/Controllers/Fujitsu/MCE/Tables/Mce.Cell.Address.Table.cs` : employer ces constantes sans changer les boucles ni les formules.
  - [x] Documenter les 19 blocs/96 questions de `Services/Tables/Mce.Cell.Address.Table.cs` et corriger les défauts constatés dans ce fichier et ses routes.
  - [x] Documenter les 19 blocs/96 questions de `Services/Tables/Mce.Pixel.Priority.Table.cs` et corriger les défauts constatés dans ce fichier et ses routes.
  - [x] Nommer les paramètres de transformation des cellules de stamp.
    - [x] Modifier `src/RetroMediaLab.Chips/Controllers/Fujitsu/MCE/Constants/Mce.Graphics.Constants.cs` : définir bits de transformation, masques et shifts des cellules.
    - [x] Modifier `src/RetroMediaLab.Chips/Controllers/Fujitsu/MCE/Tables/Mce.Stamp.Cell.Table.cs` : employer ces noms en conservant les transformations et leur ordre.
  - [x] Documenter les 19 blocs/96 questions de `Services/Tables/Mce.Stamp.Cell.Table.cs` et corriger les défauts constatés dans ce fichier et ses routes.
  - [x] Nommer les paramètres de transformation des pixels de stamp.
    - [x] Modifier `src/RetroMediaLab.Chips/Controllers/Fujitsu/MCE/Constants/Mce.Graphics.Constants.cs` : définir dimensions et shifts de pixel.
    - [x] Modifier `src/RetroMediaLab.Chips/Controllers/Fujitsu/MCE/Tables/Mce.Stamp.Pixel.Table.cs` : employer ces constantes et les bits de transformation communs, sans changer l’algorithme.
  - [x] Documenter les 19 blocs/96 questions de `Services/Tables/Mce.Stamp.Pixel.Table.cs` et corriger les défauts constatés dans ce fichier et ses routes.
  - [x] Modifier `src/RetroMediaLab.Chips/Controllers/Fujitsu/MCE/Services/Timers/Mce.Stopwatch.cs` : employer StopwatchRegister et retirer les casts imbriqués en conservant le delta uint, le compteur 12 bits et le reliquat de fin de trame.
  - [x] Documenter les 19 blocs/96 questions de `Services/Timers/Mce.Stopwatch.cs` et corriger les défauts constatés dans ce fichier et ses routes.
  - [x] Clarifier le traitement d’échéance du timer.
    - [x] Modifier `src/RetroMediaLab.Chips/Controllers/Fujitsu/MCE/Constants/Mce.Interrupt.Constants.cs` : définir le masque d’interruption du timer.
    - [x] Modifier `src/RetroMediaLab.Chips/Controllers/Fujitsu/MCE/Services/Timers/Mce.Timer.Advance.cs` : employer les index et masques nommés, conserver le débit, le rechargement unique et l’ordre de publication IRQ.
  - [x] Documenter les 19 blocs/96 questions de `Services/Timers/Mce.Timer.Advance.cs` et corriger les défauts constatés dans ce fichier et ses routes.

  - [x] Modifier `docs/project/chips/Controllers/Fujitsu/MCE.md` : consigner la couverture des 49 fichiers vivants, les contrats raccordés et les limites de validation statique, puis clôturer le point MCE.

## Fichier : Constants/Mce.Context.Constants.cs → Constants/Mce.Graphics.Context.Constants.cs

### Bloc 1 — Responsabilité et emplacement

- **Le fichier représente-t-il une responsabilité clairement définie ?** Oui : disposition binaire des registres du contexte graphique.

- **Appartient-il à la machine, à une puce, à un module intégré ou à un service commun ?** Constantes privées de la partie graphique du MCE, plus sa taille de contexte publique.

- **Contient-il des comportements propres à d’autres machines qui devraient être séparés ?** Aucune adresse de machine ni taille de contexte d’une autre puce.

- **Respecte-t-il les API publiques et le sens des dépendances ?** Même type Mce ; la machine utilise SaveContext/LoadContext, pas les offsets privés.

### Bloc 2 — Utilité réelle

- **Le fichier et ses méthodes sont-ils effectivement utilisés ?** Capture et restauration graphiques utilisent les douze constantes ; SegaEmu.ScD compose sa taille et ses tranches avec Mce.ContextSize.

- **Existe-t-il une ancienne implémentation, un chemin abandonné ou une fonctionnalité dupliquée ?** Pas de second format graphique parallèle.

- **Certains paramètres, champs, résultats ou calculs ne servent-ils plus ?** Taille, neuf offsets et deux masques sont tous utilisés.

- **Les variantes et conditions de compilation ont-elles encore un consommateur ?** Aucune variante.

### Bloc 3 — Découpage et nommage

- **Le nom décrit-il précisément le contenu ?** Corrigé : Mce.Graphics.Context.Constants.cs précise que les 28 octets concernent les registres graphiques.

- **Les méthodes regroupées travaillent-elles sur la même responsabilité ?** Constantes du même bloc de contexte.

- **Certains fichiers fragmentent-ils artificiellement une seule opération ?** Un fichier de layout ; pas de fichier par champ.

- **Les namespaces, noms de types et visibilité correspondent-ils à leur propriétaire ?** Mce partiel dans son namespace existant ; offsets/masques privés.

- **Les fichiers sont-ils rangés dans les dossiers correspondant à leur responsabilité ?** Constants de la puce propriétaire.

- **Les textes et valeurs en brut sont-ils isolés dans des ressources ou des constantes ?** Les douze valeurs sont isolées ; aucune nouvelle valeur ajoutée.

- **Les traductions sont-elles existantes pour tous les textes visibles par l’utilisateur ainsi que pour les messages d’erreur et de log ?** Message anglais brut des deux consommateurs retiré : ChipError.BufferTooSmall possède sa description dans les 30 fichiers de langues.

### Bloc 4 — Parcours complet des appels

- **Qui appelle cette méthode, combien de fois et pour quelle quantité de travail ?** SaveContext et LoadContext graphiques à chaque capture/restauration ; Scd sauvegarde séparément les registres généraux et RAM du MCE.

- **Traverse-t-on des wrappers, interfaces, delegates ou conversions successifs sans nécessité ?** Constantes de compilation ; pas de helper ou appel indirect par champ.

- **Une opération est-elle envoyée au mauvais composant, puis reroutée ?** La machine assemble ses contextes ; Mce traite son propre bloc graphique.

- **Plusieurs chemins réalisent-ils la même opération différemment ?** Capture/restauration utilisent le même layout ; pas de taille dupliquée dans un autre code de puce.

- **Les callbacks provoquent-ils des retours ou des appels réentrants inattendus ?** Aucun callback dans les constantes.

### Bloc 5 — Méthodes et traitements

- **Les préconditions et effets sont-ils clairement identifiables ?** Taille minimale de 28 octets avant le premier accès.

- **Plusieurs méthodes ne font-elles que transmettre les mêmes arguments ?** Aucune méthode dans ce fichier.

- **Peut-on fusionner un enchaînement toujours exécuté ensemble ?** Layout déjà partagé par lecture et écriture.

- **À l’inverse, un traitement fréquent embarque-t-il des cas rares qui devraient être isolés ?** Pas de chemin fréquent ajouté.

- **Les valeurs retournées évitent-elles de refaire une recherche ou un calcul ?** Taille disponible au consommateur sans calcul de somme répété.

### Bloc 6 — Boucles et progression

- **Chaque boucle produit-elle une progression utile ?** Aucune boucle.

- **Recommence-t-elle un parcours déjà effectué ?** Aucun parcours.

- **Contient-elle des recherches imbriquées, scans complets ou recalculs évitables ?** Aucune recherche.

- **Les bornes, sorties, reprises et compteurs sont-ils corrects ?** Champs aux offsets 0,4,8,12,13,14,16,20,24 ; dernier uint finit à 28, sans recouvrement.

- **Une liste est-elle reparcourue pour retrouver une information déjà disponible ?** Aucune liste.

### Bloc 7 — Fréquence et regroupement du travail

- **Le traitement est-il exécuté par instruction, accès mémoire, échantillon, ligne ou image ?** Utilisation lors des captures/restaurations, pas dans la boucle graphique.

- **Cette granularité est-elle nécessaire ?** Aucun travail dynamique pour consulter ces constantes.

- **Peut-on préparer une fois puis traiter plusieurs éléments ?** Capture/restauration traitent ce bloc contigu existant.

- **Les initialisations, acquisitions et validations stables peuvent-elles vivre pendant tout le lot ?** Aucune initialisation dynamique.

- **Les frontières de lot préservent-elles les interactions matérielles attendues ?** Aucun point de synchronisation déplacé ; la route Scd ferme son worker avant sérialisation.

### Bloc 8 — Calculs et états redondants

- **Recalcule-t-on une valeur dont les entrées n’ont pas changé ?** Pas de calcul dupliqué de layout à l’exécution.

- **Relit-on plusieurs fois les mêmes registres, propriétés ou configurations ?** Aucun registre relu par une constante.

- **Maintient-on plusieurs copies d’une information sans nécessité ?** Un layout pour les deux sens ; texte diagnostic indépendant supprimé après raccordement commun.

- **Les recalculs et notifications sont-ils déclenchés uniquement par les changements pertinents ?** Aucune notification.

- **Les états dérivés sont-ils invalidés précisément ?** Aucun cache.

### Bloc 9 — Accès mémoire et bus

- **La RAM ordinaire emprunte-t-elle un chemin direct approprié ?** Accès au span de contexte par BinaryPrimitives ; pas de banque de registres pour sérialiser ces champs.

- **Les accès aux registres matériels conservent-ils leurs effets ?** Les contextes graphiques ne déclenchent pas une lecture de bus d’une autre puce.

- **Les traductions d’adresse, masques, miroirs, alignements et tailles sont-ils corrects ?** Offsets en octets, pointeurs stockés comme offsets de RAM, pas comme adresses hôte.

- **Les lectures ou écritures sont-elles répétées, fractionnées ou converties inutilement ?** Endian little explicite dans les consommateurs, sans conversion ajoutée.

- **Les transferts contigus peuvent-ils utiliser les opérations par blocs existantes ?** Bloc existant de 28 octets conservé ; pas de copie intermédiaire ajoutée.

### Bloc 10 — Copies, conversions et allocations

- **Existe-t-il des copies de buffers ou d’état évitables ?** Aucune copie dans les constantes.

- **Les conversions de types, formats ou boutismes sont-elles répétées ?** Conversions mot/octet des offsets de pointeurs inchangées.

- **Des tableaux, listes, delegates ou objets sont-ils créés dans les chemins fréquents ?** Aucune allocation de layout ; ChipException allouée seulement en cas de tampon trop court.

- **Les capacités et buffers sont-ils réutilisés correctement ?** Span fourni par l’appelant réutilisé.

- **Un résultat peut-il être écrit directement dans sa destination finale ?** Capture écrit directement dans le span fourni.

### Bloc 11 — Caches et réutilisation

- **Les clés représentent-elles toutes les conditions nécessaires, sans variations artificielles ?** Pas de cache.

- **Recherche-t-on les données ou traductions existantes avant de les reconstruire ?** Pas de reconstruction.

- **Des entrées identiques ou des régions recouvrantes dupliquent-elles le stockage ?** Aucun état stocké dans ces constantes.

- **Les invalidations sont-elles trop larges ou trop fréquentes ?** Aucune invalidation.

- **Les évictions provoquent-elles un cycle de reconstruction du travail encore utile ?** Aucune éviction.

- **Les index correspondent-ils aux éléments réellement disponibles ?** Offsets bornés dans le bloc de 28 octets.

### Bloc 12 — Files, FIFO et saturation

- **Capacités, occupation, producteurs et consommateurs sont-ils cohérents ?** Pas de file.

- **Une saturation entraîne-t-elle une perte silencieuse, un écrasement ou une boucle ?** Pas de saturation locale.

- **Les données consommées sont-elles retirées exactement une fois ?** Aucune consommation ici.

- **Les données en attente conservent-elles leur ordre et leur durée de vie ?** Aucune donnée en attente dans le layout.

- **Les traitements reprennent-ils correctement après saturation, annulation ou interruption ?** Reprise après chargement reste dans le moteur graphique.

### Bloc 13 — Temps émulé et ordonnancement

- **Les cycles sont-ils comptés une seule fois, sans oubli ni double débit ?** Aucun cycle débité dans les constantes.

- **Les reliquats et dépassements sont-ils conservés correctement ?** Cycles et CyclesPerLine sérialisés sans recalcul.

- **Recalcule-t-on inutilement les prochaines échéances ?** Aucune échéance calculée ici.

- **Des barrières logicielles imposent-elles des sorties ou attentes évitables ?** Aucune attente dans ces déclarations.

- **Les événements sont-ils délivrés au bon moment et dans le bon ordre ?** Pas d’événement émis par les constantes.

- **La taille d’un bloc est-elle artificiellement confondue avec un quantum indivisible ?** Taille du contexte sans rapport avec un quantum d’exécution.

### Bloc 14 — Synchronisation et propriété

- **Chaque état mutable appartient-il à la bonne instance ?** Constantes immuables partageables ; état graphique propre à l’instance.

- **Les puces restent-elles sur le thread machine dans le mode retenu ?** Aucun thread créé ni sélectionné.

- **Y a-t-il des verrous, opérations atomiques ou attentes inutiles sur des données exclusivement locales ?** Aucun verrou.

- **Des ressources sont-elles acquises et libérées à répétition sans changement de propriétaire ?** Aucune ressource détenue par le layout.

- **Les échanges entre threads ont-ils une publication et une consommation clairement définies ?** La machine sérialise ses accès au contexte ; aucune publication interthread ajoutée.

### Bloc 15 — Dépendances et possibilités de traitement groupé

- **Quelles opérations dépendent réellement du résultat précédent ?** Offsets liés aux largeurs des neuf champs sérialisés.

- **Quelles opérations indépendantes sont inutilement sérialisées ?** Aucune sérialisation indépendante de travail.

- **Peut-on regrouper ou vectoriser certains calculs sans changer leurs résultats ?** Pas de calcul dynamique à vectoriser ici.

- **Peut-on différer une publication jusqu’à sa consommation effective ?** Aucune publication.

- **Les changements préservent-ils les arrondis, saturations, débordements et effets matériels ?** Valeurs, endianness et masques de pointeurs conservés ; aucun changement de format.

### Bloc 16 — Contrats des helpers et du dynarec

- **Les lectures, écritures et effets déclarés correspondent-ils au traitement réel ?** Aucun helper avec effets dans le fichier.

- **Des effets trop larges détruisent-ils inutilement les valeurs conservées ?** Pas de reset de RAM ou de registre par une constante.

- **Les continuations et sorties reprennent-elles au bon endroit, sans refaire un effet déjà appliqué ?** Aucune continuation native.

- **Les changements de contexte provoquent-ils des sorties nécessaires ou artificielles ?** Pas de contexte de compilation native dans ce layout de puce.

- **Des replis interprétés subsistent-ils pour compenser une limite logicielle évitable ?** Aucun repli dynarec.

### Bloc 17 — Cycle de vie et ressources

- **Initialisation, reset, restauration et arrêt rétablissent-ils des états cohérents ?** Même initialisation et même restauration ; la machine conserve sa capture séparée des RAM/registres généraux.

- **Les abonnements, handles, mappings et buffers sont-ils libérés exactement une fois ?** Aucune ressource à libérer dans les constantes.

- **Des caches sont-ils vidés alors que leur contenu reste valide ?** Aucun cache vidé.

- **Un reset partiel détruit-il inutilement des ressources coûteuses ?** Aucune ressource recréée par un changement de nom.

- **Une ancienne référence peut-elle survivre à une reconfiguration ?** Pointeurs reconstruits depuis leurs offsets ; pas de référence hôte sérialisée.

### Bloc 18 — Erreurs et diagnostics

- **Les exceptions sont-elles utilisées comme contrôle de flux fréquent ?** Tampon trop court rejeté avant les accès ; aucun usage de l’exception en boucle graphique normale.

- **Les erreurs sont-elles avalées, transformées en succès ou masquées par un repli ?** Pas de chargement partiel causé par une longueur inférieure à 28.

- **Les journaux construisent-ils des chaînes ou parcourent-ils des données dans le chemin courant ?** Aucun journal dans le fichier.

- **Les contrôles identiques sont-ils répétés à plusieurs couches sans changement intermédiaire ?** Même garde de longueur au propriétaire ; aucun contrôle supplémentaire dans les constantes.

- **Les validations nécessaires sont-elles placées au bon niveau ?** Diagnostic normalisé BufferTooSmall remplace le texte brut ; masque de pointeur reste dans LoadContext, sans nouvelle validation de mode ajoutée.

### Bloc 19 — Cohérence après réorganisation

- **Tous les appelants, namespaces, références et projets suivent-ils les déplacements ?** Renommage de fichier sans changement de namespace, signatures ou valeurs ; deux consommateurs raccordés au diagnostic commun.

- **Les anciens chemins et doublons sont-ils effectivement retirés ?** Ancien nom de fichier et MceDiagnostics retirés.

- **Les contrats publics restent-ils cohérents et limités au nécessaire ?** ContextSize/SaveContext/LoadContext conservés. Sur tampon court, exception normalisée ChipException/BufferTooSmall à la place de l’ancien ArgumentException à message anglais.

- **La documentation décrit-elle le fonctionnement conservé ?** Layout de 28 octets conservé ; ressources existantes réutilisées, aucun build/test ni gain de vitesse annoncé.

## Fichier : Constants/Mce.Diagnostics.cs — supprimé

### Bloc 1 — Responsabilité et emplacement

- **Le fichier représente-t-il une responsabilité clairement définie ?** Une unique chaîne anglaise pour le tampon de contexte graphique trop court.

### Bloc 2 — Utilité réelle

- **Le fichier et ses méthodes sont-ils effectivement utilisés ?** Ses deux consommateurs utilisent désormais ChipError.BufferTooSmall. La chaîne et la classe devenues inutiles sont supprimées ; aucune référence à MceDiagnostics ne subsiste dans src/tests. Questions arrêtées pour le fichier supprimé, conformément à la directive.

### Traductions et limites

La clé Error.Description.Chip.BufferTooSmall est présente dans les 30 fichiers Errors.resx courants ; aucune traduction nouvelle à produire. Aucun test, build ou benchmark exécuté.

## Fichier : Constants/Mce.Graphics.Constants.cs

### Bloc 1 — Responsabilité et emplacement

- **Le fichier représente-t-il une responsabilité clairement définie ?** Oui : tailles, masques et layout des tables graphiques et des pixels empaquetés.

- **Appartient-il à la machine, à une puce, à un module intégré ou à un service commun ?** Constantes privées du MCE.

- **Contient-il des comportements propres à d’autres machines qui devraient être séparés ?** Aucun choix de machine ni de backend hôte.

- **Respecte-t-il les API publiques et le sens des dépendances ?** Même type Mce ; aucune constante privée importée par la machine.

### Bloc 2 — Utilité réelle

- **Le fichier et ses méthodes sont-ils effectivement utilisés ?** Génération des trois tables, rendu graphique et écritures Dot RAM utilisent les constantes graphiques ; toutes les constantes actuelles ont des consommateurs.

- **Existe-t-il une ancienne implémentation, un chemin abandonné ou une fonctionnalité dupliquée ?** Un même layout de priorité pour génération, rendu et écriture Dot ; littéraux équivalents raccordés aux constantes existantes.

- **Certains paramètres, champs, résultats ou calculs ne servent-ils plus ?** Seize constantes utilisées ; aucun champ supprimé.

- **Les variantes et conditions de compilation ont-elles encore un consommateur ?** Aucune variante.

### Bloc 3 — Découpage et nommage

- **Le nom décrit-il précisément le contenu ?** Oui : constantes graphiques du MCE.

- **Les méthodes regroupées travaillent-elles sur la même responsabilité ?** Tailles de tables, encodage de pixels et sélection de priorité du même composant.

- **Certains fichiers fragmentent-ils artificiellement une seule opération ?** Un fichier de constantes, pas de fichier par mode ou masque.

- **Les namespaces, noms de types et visibilité correspondent-ils à leur propriétaire ?** Mce partiel ; constantes privées.

- **Les fichiers sont-ils rangés dans les dossiers correspondant à leur responsabilité ?** Constantes conservées ici ; tables graphiques déplacées de Services/Tables vers Tables.

- **Les textes et valeurs en brut sont-ils isolés dans des ressources ou des constantes ?** Décalage d’index de génération et champs de priorité du rendu utilisent maintenant les constantes déjà définies.

- **Les traductions sont-elles existantes pour tous les textes visibles par l’utilisateur ainsi que pour les messages d’erreur et de log ?** Aucun texte visible.

### Bloc 4 — Parcours complet des appels

- **Qui appelle cette méthode, combien de fois et pour quelle quantité de travail ?** Tables initialisées une fois ; RenderLine et WriteDotByte/Word consomment les index et masques.

- **Traverse-t-on des wrappers, interfaces, delegates ou conversions successifs sans nécessité ?** Tables privées indexées directement, pas de delegate commun par pixel.

- **Une opération est-elle envoyée au mauvais composant, puis reroutée ?** Aucun transit vers une autre puce.

- **Plusieurs chemins réalisent-ils la même opération différemment ?** Même priorité et même disposition priorité/ancien octet/nouvel octet dans les trois chemins.

- **Les callbacks provoquent-ils des retours ou des appels réentrants inattendus ?** Aucun callback dans les constantes ni les fabriques de tables.

### Bloc 5 — Méthodes et traitements

- **Les préconditions et effets sont-ils clairement identifiables ?** Valeurs compile-time ; index de priorité à 18 bits.

- **Plusieurs méthodes ne font-elles que transmettre les mêmes arguments ?** Aucune méthode dans le fichier de constantes.

- **Peut-on fusionner un enchaînement toujours exécuté ensemble ?** Aucune opération graphique fusionnée artificiellement.

- **À l’inverse, un traitement fréquent embarque-t-il des cas rares qui devraient être isolés ?** Préparation des tables hors traitement par pixel.

- **Les valeurs retournées évitent-elles de refaire une recherche ou un calcul ?** Valeurs constantes substituées à la compilation.

### Bloc 6 — Boucles et progression

- **Chaque boucle produit-elle une progression utile ?** Aucune boucle dans les constantes ; génération de priorité bornée à 256 fois 256 couples et quatre modes.

- **Recommence-t-elle un parcours déjà effectué ?** Rendu consulte les tables existantes, sans les reconstruire.

- **Contient-elle des recherches imbriquées, scans complets ou recalculs évitables ?** Aucune recherche dans les tables au moment du rendu.

- **Les bornes, sorties, reprises et compteurs sont-ils corrects ?** Index de priorité maximal 0x3ffff pour 262144 entrées ; tables de cellules/pixels de tampon respectivement 256 et 512 entrées.

- **Une liste est-elle reparcourue pour retrouver une information déjà disponible ?** Aucune liste à reparcourir.

### Bloc 7 — Fréquence et regroupement du travail

- **Le traitement est-il exécuté par instruction, accès mémoire, échantillon, ligne ou image ?** Constantes consommées lors de la préparation et des accès par pixel.

- **Cette granularité est-elle nécessaire ?** Pas de travail dynamique pour consulter une constante.

- **Peut-on préparer une fois puis traiter plusieurs éléments ?** Les combinaisons de priorité et transformations sont déjà précalculées.

- **Les initialisations, acquisitions et validations stables peuvent-elles vivre pendant tout le lot ?** Tables static readonly partagées après initialisation ; aucun nouveau cache ajouté.

- **Les frontières de lot préservent-elles les interactions matérielles attendues ?** Aucun événement ou quantum déplacé par les corrections.

### Bloc 8 — Calculs et états redondants

- **Recalcule-t-on une valeur dont les entrées n’ont pas changé ?** Les constantes ne recalculent pas de layout à l’exécution.

- **Relit-on plusieurs fois les mêmes registres, propriétés ou configurations ?** Indexation directe des tables.

- **Maintient-on plusieurs copies d’une information sans nécessité ?** Les mêmes valeurs de priorité ne sont plus répétées en brut dans le rendu.

- **Les recalculs et notifications sont-ils déclenchés uniquement par les changements pertinents ?** Pas de notification.

- **Les états dérivés sont-ils invalidés précisément ?** Tables indépendantes des registres courants ; pas d’invalidation lors d’une écriture de registre.

### Bloc 9 — Accès mémoire et bus

- **La RAM ordinaire emprunte-t-elle un chemin direct approprié ?** Accès RAM du rendu et Dot conservés ; constantes seulement dans ce fichier.

- **Les accès aux registres matériels conservent-ils leurs effets ?** Les registres de priorité restent lus au même endroit dans les consommateurs.

- **Les traductions d’adresse, masques, miroirs, alignements et tailles sont-ils corrects ?** Pixel sur quatre bits, octet empaqueté sur huit ; priorité sur deux bits, puis ancien octet puis nouvel octet.

- **Les lectures ou écritures sont-elles répétées, fractionnées ou converties inutilement ?** Pas de conversion de boutisme ajoutée.

- **Les transferts contigus peuvent-ils utiliser les opérations par blocs existantes ?** Pas de copie de pixels ajoutée pour utiliser ces valeurs.

### Bloc 10 — Copies, conversions et allocations

- **Existe-t-il des copies de buffers ou d’état évitables ?** Aucune copie dans les constantes ; tables existantes conservées.

- **Les conversions de types, formats ou boutismes sont-elles répétées ?** Remplacements par constantes de mêmes valeurs, opérateurs du rendu conservés.

- **Des tableaux, listes, delegates ou objets sont-ils créés dans les chemins fréquents ?** Tables allouées une fois, pas par pixel ni par instance ; aucune allocation ajoutée par les corrections.

- **Les capacités et buffers sont-ils réutilisés correctement ?** Tables réutilisées.

- **Un résultat peut-il être écrit directement dans sa destination finale ?** Résultat de priorité écrit directement dans le même octet de RAM.

### Bloc 11 — Caches et réutilisation

- **Les clés représentent-elles toutes les conditions nécessaires, sans variations artificielles ?** Clé de priorité contient le mode et les deux octets concernés.

- **Recherche-t-on les données ou traductions existantes avant de les reconstruire ?** Tables déjà préparées, pas de reconstruction par commande.

- **Des entrées identiques ou des régions recouvrantes dupliquent-elles le stockage ?** Pas de table supplémentaire pour le rendu ou Dot.

- **Les invalidations sont-elles trop larges ou trop fréquentes ?** Aucune invalidation nécessaire pour une table de toutes les combinaisons.

- **Les évictions provoquent-elles un cycle de reconstruction du travail encore utile ?** Pas d’éviction.

- **Les index correspondent-ils aux éléments réellement disponibles ?** Domaines d’index de priorité 0..262143, cellule 0..255 et pixel 0..511.

### Bloc 12 — Files, FIFO et saturation

- **Capacités, occupation, producteurs et consommateurs sont-ils cohérents ?** Pas de file.

- **Une saturation entraîne-t-elle une perte silencieuse, un écrasement ou une boucle ?** Pas de saturation locale.

- **Les données consommées sont-elles retirées exactement une fois ?** Aucune consommation ici.

- **Les données en attente conservent-elles leur ordre et leur durée de vie ?** Aucune donnée en attente dans les constantes.

- **Les traitements reprennent-ils correctement après saturation, annulation ou interruption ?** Aucune reprise.

### Bloc 13 — Temps émulé et ordonnancement

- **Les cycles sont-ils comptés une seule fois, sans oubli ni double débit ?** Aucun cycle débité dans les constantes.

- **Les reliquats et dépassements sont-ils conservés correctement ?** Aucun reliquat.

- **Recalcule-t-on inutilement les prochaines échéances ?** Aucune échéance calculée ici.

- **Des barrières logicielles imposent-elles des sorties ou attentes évitables ?** Aucune attente.

- **Les événements sont-ils délivrés au bon moment et dans le bon ordre ?** Aucun événement émis par les fabriques de tables.

- **La taille d’un bloc est-elle artificiellement confondue avec un quantum indivisible ?** Taille de table sans lien avec un quantum machine.

### Bloc 14 — Synchronisation et propriété

- **Chaque état mutable appartient-il à la bonne instance ?** Constantes immuables ; tables privées seulement lues après création dans les usages examinés.

- **Les puces restent-elles sur le thread machine dans le mode retenu ?** Aucun thread choisi ou créé.

- **Y a-t-il des verrous, opérations atomiques ou attentes inutiles sur des données exclusivement locales ?** Pas de verrou par pixel pour ces données constantes.

- **Des ressources sont-elles acquises et libérées à répétition sans changement de propriétaire ?** Pas d’acquisition de table par appel.

- **Les échanges entre threads ont-ils une publication et une consommation clairement définies ?** Initialisation statique CLR ; fabriques indépendantes les unes des autres, sans dépendance d’ordre ajoutée par le déplacement.

### Bloc 15 — Dépendances et possibilités de traitement groupé

- **Quelles opérations dépendent réellement du résultat précédent ?** Sortie de priorité dépend du mode, de l’ancien octet et du nouvel octet.

- **Quelles opérations indépendantes sont inutilement sérialisées ?** Aucun worker ou verrou ajouté.

- **Peut-on regrouper ou vectoriser certains calculs sans changer leurs résultats ?** Aucun calcul de rendu vectorisé sans analyse du protocole ; génération existante conservée.

- **Peut-on différer une publication jusqu’à sa consommation effective ?** Chaque résultat de pixel reste publié dans sa RAM au même point.

- **Les changements préservent-ils les arrondis, saturations, débordements et effets matériels ?** Valeurs effectives identiques : priorité 0..3, décalages 16/8 et masque 3 ; aucun algorithme changé.

### Bloc 16 — Contrats des helpers et du dynarec

- **Les lectures, écritures et effets déclarés correspondent-ils au traitement réel ?** Aucun helper avec effets dans le fichier de constantes.

- **Des effets trop larges détruisent-ils inutilement les valeurs conservées ?** Pas de remise à zéro de RAM ni de sortie matérielle.

- **Les continuations et sorties reprennent-elles au bon endroit, sans refaire un effet déjà appliqué ?** Aucune continuation native.

- **Les changements de contexte provoquent-ils des sorties nécessaires ou artificielles ?** Aucun contexte natif.

- **Des replis interprétés subsistent-ils pour compenser une limite logicielle évitable ?** Pas de repli dynarec.

### Bloc 17 — Cycle de vie et ressources

- **Initialisation, reset, restauration et arrêt rétablissent-ils des états cohérents ?** Tables initialisées une fois ; aucun reset de table dans les usages examinés.

- **Les abonnements, handles, mappings et buffers sont-ils libérés exactement une fois ?** Données gérées sans handle/thread ; aucun nouveau propriétaire de ressource.

- **Des caches sont-ils vidés alors que leur contenu reste valide ?** Tables encore valides conservées.

- **Un reset partiel détruit-il inutilement des ressources coûteuses ?** Reset de puce ne réalloue pas ces tables.

- **Une ancienne référence peut-elle survivre à une reconfiguration ?** Pas de référence de machine dans les tables.

### Bloc 18 — Erreurs et diagnostics

- **Les exceptions sont-elles utilisées comme contrôle de flux fréquent ?** Aucune exception fréquente dans les constantes.

- **Les erreurs sont-elles avalées, transformées en succès ou masquées par un repli ?** Aucun repli ajouté.

- **Les journaux construisent-ils des chaînes ou parcourent-ils des données dans le chemin courant ?** Aucun journal.

- **Les contrôles identiques sont-ils répétés à plusieurs couches sans changement intermédiaire ?** Pas de contrôle de taille répété par pixel ajouté.

- **Les validations nécessaires sont-elles placées au bon niveau ?** Dimensions et masques définissent les domaines des index ; aucun nouvel accès externe à valider.

### Bloc 19 — Cohérence après réorganisation

- **Tous les appelants, namespaces, références et projets suivent-ils les déplacements ?** Namespaces et noms de membres inchangés après déplacement des trois tables.

- **Les anciens chemins et doublons sont-ils effectivement retirés ?** Anciens fichiers Services/Tables correspondants retirés ; table d’adressage cellule vérifiée avec les constantes mémoire puis regroupée dans Tables.

- **Les contrats publics restent-ils cohérents et limités au nécessaire ?** Constantes et tables restent privées au MCE.

- **La documentation décrit-elle le fonctionnement conservé ?** Tables rangées et constantes partagées par leurs consommateurs ; aucune modification des valeurs, aucun build/test ni gain de vitesse annoncé.

## Fichier : Constants/Mce.Memory.Constants.cs

### Bloc 1 — Responsabilité et emplacement

- **Le fichier représente-t-il une responsabilité clairement définie ?** Oui : capacités d’adressage, masques et vues mémoire du MCE.

- **Appartient-il à la machine, à une puce, à un module intégré ou à un service commun ?** Constantes privées de la puce ; allocation et raccordement des mémoires dans les fichiers d’état et de machine associés.

- **Contient-il des comportements propres à d’autres machines qui devraient être séparés ?** Aucune adresse de machine hôte ni de format de média.

- **Respecte-t-il les API publiques et le sens des dépendances ?** Les routages périphériques passent par IMceBus ; aucune référence à une puce concrète dans les constantes.

### Bloc 2 — Utilité réelle

- **Le fichier et ses méthodes sont-ils effectivement utilisés ?** Vingt-sept constantes utilisées par DMA, RAM programme/Word RAM, vues Cell/Dot et registres de sous-bus.

- **Existe-t-il une ancienne implémentation, un chemin abandonné ou une fonctionnalité dupliquée ?** Masques de coordonnées graphiques séparés des masques RAM programme, même quand les valeurs numériques coïncident.

- **Certains paramètres, champs, résultats ou calculs ne servent-ils plus ?** Toutes les constantes actuelles ont un consommateur ; DotBank0/1 renommées WordRamBank0/1 selon leur rôle réel.

- **Les variantes et conditions de compilation ont-elles encore un consommateur ?** Aucune variante.

### Bloc 3 — Découpage et nommage

- **Le nom décrit-il précisément le contenu ?** Oui : constantes mémoire du MCE.

- **Les méthodes regroupées travaillent-elles sur la même responsabilité ?** Tailles, fenêtres, voies et banques du même adressage.

- **Certains fichiers fragmentent-ils artificiellement une seule opération ?** Groupes cohérents conservés ; pas de fichier par masque.

- **Les namespaces, noms de types et visibilité correspondent-ils à leur propriétaire ?** Mce partiel et membres privés.

- **Les fichiers sont-ils rangés dans les dossiers correspondant à leur responsabilité ?** Constants de la puce ; table d’adressage cellule déplacée dans Tables.

- **Les textes et valeurs en brut sont-ils isolés dans des ressources ou des constantes ?** Littéraux de fenêtre CDC, registre DMA, taille/masque Word RAM, banques et ordre d’octets remplacés par leurs constantes dans les routes concernées.

- **Les traductions sont-elles existantes pour tous les textes visibles par l’utilisateur ainsi que pour les messages d’erreur et de log ?** Aucun texte visible.

### Bloc 4 — Parcours complet des appels

- **Qui appelle cette méthode, combien de fois et pour quelle quantité de travail ?** Services RAM/DMA et registres de sous-bus utilisent les masques ; RenderLine utilise la taille et l’ordre des octets Word RAM.

- **Traverse-t-on des wrappers, interfaces, delegates ou conversions successifs sans nécessité ?** Accès aux tableaux/spans et vues existants, pas de banque de delegates générique ajoutée.

- **Une opération est-elle envoyée au mauvais composant, puis reroutée ?** La constante ne lit pas le média ; la machine fournit les raccordements périphériques.

- **Plusieurs chemins réalisent-ils la même opération différemment ?** Modes 1M/2M et vues Cell/Dot partagent les mêmes capacités mais conservent leurs traductions spécifiques.

- **Les callbacks provoquent-ils des retours ou des appels réentrants inattendus ?** Aucun callback dans les constantes ou la fabrique de table cellule.

### Bloc 5 — Méthodes et traitements

- **Les préconditions et effets sont-ils clairement identifiables ?** Valeurs compile-time ; masques dérivés des capacités et des tailles de fenêtre.

- **Plusieurs méthodes ne font-elles que transmettre les mêmes arguments ?** Aucune méthode dans le fichier.

- **Peut-on fusionner un enchaînement toujours exécuté ensemble ?** Pas de fusion des lectures/écritures à effets lors du remplacement de valeurs.

- **À l’inverse, un traitement fréquent embarque-t-il des cas rares qui devraient être isolés ?** Pas de chemin lent ajouté.

- **Les valeurs retournées évitent-elles de refaire une recherche ou un calcul ?** Masques dérivés préparés par le compilateur, pas à chaque accès.

### Bloc 6 — Boucles et progression

- **Chaque boucle produit-elle une progression utile ?** Aucune boucle dans les constantes ; table cellule bornée à 32768 entrées.

- **Recommence-t-elle un parcours déjà effectué ?** Pas de parcours ajouté par les constantes.

- **Contient-elle des recherches imbriquées, scans complets ou recalculs évitables ?** Indexation de table cellule plutôt que calcul de disposition répété.

- **Les bornes, sorties, reprises et compteurs sont-ils corrects ?** Indice cellule masqué à 0x7fff ; voies forment un offset dans la banque 128 Kio ; conversion 1M/2M traite 65536 paires de mots couvrant 256 Kio.

- **Une liste est-elle reparcourue pour retrouver une information déjà disponible ?** Aucune liste.

### Bloc 7 — Fréquence et regroupement du travail

- **Le traitement est-il exécuté par instruction, accès mémoire, échantillon, ligne ou image ?** Masques utilisés par accès mémoire ; conversion Word RAM au changement de disposition, pas par consultation de constante.

- **Cette granularité est-elle nécessaire ?** Granularité des accès et mappings conservée.

- **Peut-on préparer une fois puis traiter plusieurs éléments ?** DMA Word RAM conserve ses copies par plages jusqu’aux frontières source/destination.

- **Les initialisations, acquisitions et validations stables peuvent-elles vivre pendant tout le lot ?** Fenêtres et tables conservées, aucune acquisition par octet ajoutée.

- **Les frontières de lot préservent-elles les interactions matérielles attendues ?** Les callbacks de mapping restent aux mêmes points de la conversion de disposition.

### Bloc 8 — Calculs et états redondants

- **Recalcule-t-on une valeur dont les entrées n’ont pas changé ?** Program/Word RAM et fenêtre CDC possèdent leurs propres masques, sans recalcul dynamique.

- **Relit-on plusieurs fois les mêmes registres, propriétés ou configurations ?** Masques constants réutilisés ; calculs DMA et registres inchangés.

- **Maintient-on plusieurs copies d’une information sans nécessité ?** Couplage erroné de nom entre ProgramRamByteMask et coordonnées graphiques retiré.

- **Les recalculs et notifications sont-ils déclenchés uniquement par les changements pertinents ?** Pas de notification par constante.

- **Les états dérivés sont-ils invalidés précisément ?** Pas de cache dérivé dans le fichier.

### Bloc 9 — Accès mémoire et bus

- **La RAM ordinaire emprunte-t-elle un chemin direct approprié ?** Accès directs aux RAM et vues mémoire existantes.

- **Les accès aux registres matériels conservent-ils leurs effets ?** Pointeurs et effets de registre DMA restent dans leurs propriétaires ; pas de contournement ajouté.

- **Les traductions d’adresse, masques, miroirs, alignements et tailles sont-ils corrects ?** RAM programme 0x80000 octets, Word RAM 0x40000, banque 0x20000, fenêtre CDC 0x4000 ; masques de mots alignés conservés.

- **Les lectures ou écritures sont-elles répétées, fractionnées ou converties inutilement ?** Même ordre des octets et mêmes conversions, valeurs de constantes identiques aux anciens littéraux.

- **Les transferts contigus peuvent-ils utiliser les opérations par blocs existantes ?** DMA Word RAM garde son traitement par spans ; aucune copie supplémentaire pour le renommage.

### Bloc 10 — Copies, conversions et allocations

- **Existe-t-il des copies de buffers ou d’état évitables ?** Aucune copie dans le fichier ; conversion de disposition Word RAM et transferts existants conservés.

- **Les conversions de types, formats ou boutismes sont-elles répétées ?** Masque programme casté explicitement en int au même endroit que l’ancien littéral int, pour ne pas élargir le calcul.

- **Des tableaux, listes, delegates ou objets sont-ils créés dans les chemins fréquents ?** Aucune allocation de constante ; table cellule créée une fois.

- **Les capacités et buffers sont-ils réutilisés correctement ?** RAM et table réutilisées.

- **Un résultat peut-il être écrit directement dans sa destination finale ?** Les routes modifiées écrivent toujours les mêmes destinations, sans buffer intermédiaire.

### Bloc 11 — Caches et réutilisation

- **Les clés représentent-elles toutes les conditions nécessaires, sans variations artificielles ?** Pas de cache de données dans les constantes.

- **Recherche-t-on les données ou traductions existantes avant de les reconstruire ?** Table CellAddressTable partagée par lecture et écriture cellule.

- **Des entrées identiques ou des régions recouvrantes dupliquent-elles le stockage ?** Pas de table supplémentaire par banque.

- **Les invalidations sont-elles trop larges ou trop fréquentes ?** Aucune invalidation ajoutée.

- **Les évictions provoquent-elles un cycle de reconstruction du travail encore utile ?** Pas d’éviction.

- **Les index correspondent-ils aux éléments réellement disponibles ?** Dernière adresse mot alignée laisse son second octet dans chaque fenêtre.

### Bloc 12 — Files, FIFO et saturation

- **Capacités, occupation, producteurs et consommateurs sont-ils cohérents ?** Pas de file.

- **Une saturation entraîne-t-elle une perte silencieuse, un écrasement ou une boucle ?** Pas de saturation locale.

- **Les données consommées sont-elles retirées exactement une fois ?** Aucune consommation ici.

- **Les données en attente conservent-elles leur ordre et leur durée de vie ?** Aucune donnée en attente dans les constantes.

- **Les traitements reprennent-ils correctement après saturation, annulation ou interruption ?** Reconfiguration mémoire reste dans les services et leur mapping.

### Bloc 13 — Temps émulé et ordonnancement

- **Les cycles sont-ils comptés une seule fois, sans oubli ni double débit ?** Aucun cycle débité dans les constantes.

- **Les reliquats et dépassements sont-ils conservés correctement ?** Aucun reliquat modifié.

- **Recalcule-t-on inutilement les prochaines échéances ?** Aucune échéance calculée ici.

- **Des barrières logicielles imposent-elles des sorties ou attentes évitables ?** Aucune attente ajoutée.

- **Les événements sont-ils délivrés au bon moment et dans le bon ordre ?** Callbacks de mapping et comptage DMA aux mêmes points.

- **La taille d’un bloc est-elle artificiellement confondue avec un quantum indivisible ?** Capacité mémoire sans lien avec un quantum machine imposé.

### Bloc 14 — Synchronisation et propriété

- **Chaque état mutable appartient-il à la bonne instance ?** Constantes immuables partageables ; RAM et mappings propres à chaque Mce.

- **Les puces restent-elles sur le thread machine dans le mode retenu ?** Aucun thread choisi ou créé.

- **Y a-t-il des verrous, opérations atomiques ou attentes inutiles sur des données exclusivement locales ?** Aucun verrou ajouté aux accès.

- **Des ressources sont-elles acquises et libérées à répétition sans changement de propriétaire ?** Pas d’acquisition de ressource par masque.

- **Les échanges entre threads ont-ils une publication et une consommation clairement définies ?** Politique de threads et exclusivité restent dans la machine ; aucun partage nouveau introduit.

### Bloc 15 — Dépendances et possibilités de traitement groupé

- **Quelles opérations dépendent réellement du résultat précédent ?** Adresse et masque déterminent la voie et la banque ; conversion de disposition dépend des données sources existantes.

- **Quelles opérations indépendantes sont inutilement sérialisées ?** Aucune opération indépendante artificiellement sérialisée.

- **Peut-on regrouper ou vectoriser certains calculs sans changer leurs résultats ?** Aucun nouvel algorithme vectorisé ; reverse/copy de plages DMA existant conservé.

- **Peut-on différer une publication jusqu’à sa consommation effective ?** Publication du mapping non différée par les remplacements.

- **Les changements préservent-ils les arrondis, saturations, débordements et effets matériels ?** Valeurs et types de calcul conservés, notamment le masque int du début de DMA programme.

### Bloc 16 — Contrats des helpers et du dynarec

- **Les lectures, écritures et effets déclarés correspondent-ils au traitement réel ?** Pas de helper avec effets dans le fichier.

- **Des effets trop larges détruisent-ils inutilement les valeurs conservées ?** Aucun reset ou changement de mapping par une constante.

- **Les continuations et sorties reprennent-elles au bon endroit, sans refaire un effet déjà appliqué ?** Aucune continuation native.

- **Les changements de contexte provoquent-ils des sorties nécessaires ou artificielles ?** Aucun contexte natif.

- **Des replis interprétés subsistent-ils pour compenser une limite logicielle évitable ?** Pas de repli dynarec.

### Bloc 17 — Cycle de vie et ressources

- **Initialisation, reset, restauration et arrêt rétablissent-ils des états cohérents ?** Capacités et masques stables ; initialisation et reset dans leurs services.

- **Les abonnements, handles, mappings et buffers sont-ils libérés exactement une fois ?** Pas de handle/thread détenu par les constantes.

- **Des caches sont-ils vidés alors que leur contenu reste valide ?** Table cellule encore valide conservée.

- **Un reset partiel détruit-il inutilement des ressources coûteuses ?** Pas de buffer recréé par les changements de nom.

- **Une ancienne référence peut-elle survivre à une reconfiguration ?** Pas d’adresse hôte ni de référence de machine dans ces valeurs.

### Bloc 18 — Erreurs et diagnostics

- **Les exceptions sont-elles utilisées comme contrôle de flux fréquent ?** Aucune exception fréquente dans les constantes.

- **Les erreurs sont-elles avalées, transformées en succès ou masquées par un repli ?** Aucun repli ou borne arbitraire ajouté.

- **Les journaux construisent-ils des chaînes ou parcourent-ils des données dans le chemin courant ?** Aucun journal.

- **Les contrôles identiques sont-ils répétés à plusieurs couches sans changement intermédiaire ?** Masques appliqués aux mêmes accès qu’avant, pas de garde répétée supplémentaire.

- **Les validations nécessaires sont-elles placées au bon niveau ?** Tailles de span et bornes physiques des routes conservées ; constantes ne remplacent pas le contrat du fournisseur de RAM.

### Bloc 19 — Cohérence après réorganisation

- **Tous les appelants, namespaces, références et projets suivent-ils les déplacements ?** Usages des banques et de l’ordre des octets actualisés ; aucun DotBank0/1 restant.

- **Les anciens chemins et doublons sont-ils effectivement retirés ?** Table cellule racine créée par déplacement ; ancien dossier Services/Tables retiré après son dernier fichier.

- **Les contrats publics restent-ils cohérents et limités au nécessaire ?** Constantes privées ; ports et signatures publics inchangés.

- **La documentation décrit-elle le fonctionnement conservé ?** Domaines de masques clarifiés et littéraux raccordés aux constantes ; aucun build/test ni gain de vitesse annoncé.

## Fichier : Constants/Mce.Register.Constants.cs

### Bloc 1 — Responsabilité et emplacement

- **Le fichier représente-t-il une responsabilité clairement définie ?** Oui : indices de registres, valeurs de reset et sélection de priorité.

- **Appartient-il à la machine, à une puce, à un module intégré ou à un service commun ?** Constantes privées du MCE.

- **Contient-il des comportements propres à d’autres machines qui devraient être séparés ?** Aucun choix de machine ni de moteur hôte.

- **Respecte-t-il les API publiques et le sens des dépendances ?** Les consommateurs extérieurs utilisent les ports ; aucune constante privée exportée.

### Bloc 2 — Utilité réelle

- **Le fichier et ses méthodes sont-ils effectivement utilisés ?** Vingt-quatre constantes consommées par l’état de registres, les resets, les DMA et la priorité de pixels.

- **Existe-t-il une ancienne implémentation, un chemin abandonné ou une fonctionnalité dupliquée ?** Une source nommée des valeurs de reset et du registre de priorité ; pas de table de banque parallèle.

- **Certains paramètres, champs, résultats ou calculs ne servent-ils plus ?** Toutes les constantes actuelles ont un consommateur.

- **Les variantes et conditions de compilation ont-elles encore un consommateur ?** Aucune variante.

### Bloc 3 — Découpage et nommage

- **Le nom décrit-il précisément le contenu ?** Oui : constantes de registres.

- **Les méthodes regroupées travaillent-elles sur la même responsabilité ?** Indices et valeurs du même ensemble de registres.

- **Certains fichiers fragmentent-ils artificiellement une seule opération ?** Un fichier de constantes, pas de fichier par registre.

- **Les namespaces, noms de types et visibilité correspondent-ils à leur propriétaire ?** Mce partiel, membres privés.

- **Les fichiers sont-ils rangés dans les dossiers correspondant à leur responsabilité ?** Constants de la puce propriétaire.

- **Les textes et valeurs en brut sont-ils isolés dans des ressources ou des constantes ?** Adresses converties en indices de mots ; valeurs de reset isolées.

- **Les traductions sont-elles existantes pour tous les textes visibles par l’utilisateur ainsi que pour les messages d’erreur et de log ?** Aucun texte visible.

### Bloc 4 — Parcours complet des appels

- **Qui appelle cette méthode, combien de fois et pour quelle quantité de travail ?** Allocation de _registers, opérations ResetMemoryControl/ResetSubRegisters/ResetPeripheralRegisters, DMA et écritures de priorité utilisent ces valeurs.

- **Traverse-t-on des wrappers, interfaces, delegates ou conversions successifs sans nécessité ?** Constantes de compilation, pas d’appel indirect ajouté.

- **Une opération est-elle envoyée au mauvais composant, puis reroutée ?** Pas de routage vers une autre puce dans ces déclarations.

- **Plusieurs chemins réalisent-ils la même opération différemment ?** Rendu et Dot utilisent PriorityRegister/Shift ; reset et DMA emploient le même TransferAddressRegister.

- **Les callbacks provoquent-ils des retours ou des appels réentrants inattendus ?** Aucun callback dans les constantes.

### Bloc 5 — Méthodes et traitements

- **Les préconditions et effets sont-ils clairement identifiables ?** Indices de mots et valeurs byte/ushort explicitement typés.

- **Plusieurs méthodes ne font-elles que transmettre les mêmes arguments ?** Aucune méthode.

- **Peut-on fusionner un enchaînement toujours exécuté ensemble ?** Aucun traitement à fusionner dans ces déclarations.

- **À l’inverse, un traitement fréquent embarque-t-il des cas rares qui devraient être isolés ?** Pas de chemin dynamique ajouté.

- **Les valeurs retournées évitent-elles de refaire une recherche ou un calcul ?** Conversions d’adresses en indices calculées à la compilation.

### Bloc 6 — Boucles et progression

- **Chaque boucle produit-elle une progression utile ?** Aucune boucle.

- **Recommence-t-elle un parcours déjà effectué ?** Aucun parcours.

- **Contient-elle des recherches imbriquées, scans complets ou recalculs évitables ?** Aucune recherche.

- **Les bornes, sorties, reprises et compteurs sont-ils corrects ?** Indices nommés de 0 à 0x4a/2, dans le tableau de 0x100 mots ; plage effacée à partir de SubRegisterStart=0x30/2.

- **Une liste est-elle reparcourue pour retrouver une information déjà disponible ?** Aucune liste.

### Bloc 7 — Fréquence et regroupement du travail

- **Le traitement est-il exécuté par instruction, accès mémoire, échantillon, ligne ou image ?** Utilisation à l’initialisation, au reset ou aux accès concernés.

- **Cette granularité est-elle nécessaire ?** Pas de travail par lecture de constante.

- **Peut-on préparer une fois puis traiter plusieurs éléments ?** Reset de plage utilise déjà AsSpan(...).Clear ; aucun balayage supplémentaire ajouté.

- **Les initialisations, acquisitions et validations stables peuvent-elles vivre pendant tout le lot ?** Valeurs stables partagées entre tous les consommateurs de la puce.

- **Les frontières de lot préservent-elles les interactions matérielles attendues ?** Points de publication et effets de registre inchangés.

### Bloc 8 — Calculs et états redondants

- **Recalcule-t-on une valeur dont les entrées n’ont pas changé ?** Pas de recalcul des indices.

- **Relit-on plusieurs fois les mêmes registres, propriétés ou configurations ?** Aucun registre relu dans une constante.

- **Maintient-on plusieurs copies d’une information sans nécessité ?** PriorityRegister référence MemoryControlRegister, pas une adresse indépendante dupliquée.

- **Les recalculs et notifications sont-ils déclenchés uniquement par les changements pertinents ?** Aucune notification.

- **Les états dérivés sont-ils invalidés précisément ?** Aucun cache.

### Bloc 9 — Accès mémoire et bus

- **La RAM ordinaire emprunte-t-elle un chemin direct approprié ?** Registres stockés dans leur tableau existant ; pas de banque générique ajoutée.

- **Les accès aux registres matériels conservent-ils leurs effets ?** Constantes n’exécutant aucun effet ; resets et accès restent dans leurs services.

- **Les traductions d’adresse, masques, miroirs, alignements et tailles sont-ils corrects ?** Indices issus des adresses divisées par deux ; valeurs de mots et d’octet conservées.

- **Les lectures ou écritures sont-elles répétées, fractionnées ou converties inutilement ?** Aucune conversion de boutisme ajoutée.

- **Les transferts contigus peuvent-ils utiliser les opérations par blocs existantes ?** Effacement de plage conservé, pas de copie intermédiaire.

### Bloc 10 — Copies, conversions et allocations

- **Existe-t-il des copies de buffers ou d’état évitables ?** Aucune copie.

- **Les conversions de types, formats ou boutismes sont-elles répétées ?** Indices int, valeurs ushort/byte selon leur registre.

- **Des tableaux, listes, delegates ou objets sont-ils créés dans les chemins fréquents ?** Aucune allocation de constante.

- **Les capacités et buffers sont-ils réutilisés correctement ?** Tableau de registres réutilisé.

- **Un résultat peut-il être écrit directement dans sa destination finale ?** Valeurs de reset écrites directement dans les registres.

### Bloc 11 — Caches et réutilisation

- **Les clés représentent-elles toutes les conditions nécessaires, sans variations artificielles ?** Pas de cache.

- **Recherche-t-on les données ou traductions existantes avant de les reconstruire ?** Pas de reconstruction.

- **Des entrées identiques ou des régions recouvrantes dupliquent-elles le stockage ?** Pas de stockage mutable dans ces déclarations.

- **Les invalidations sont-elles trop larges ou trop fréquentes ?** Aucune invalidation.

- **Les évictions provoquent-elles un cycle de reconstruction du travail encore utile ?** Pas d’éviction.

- **Les index correspondent-ils aux éléments réellement disponibles ?** Indices nommés dans la capacité existante de 256 mots.

### Bloc 12 — Files, FIFO et saturation

- **Capacités, occupation, producteurs et consommateurs sont-ils cohérents ?** Pas de file.

- **Une saturation entraîne-t-elle une perte silencieuse, un écrasement ou une boucle ?** Pas de saturation locale.

- **Les données consommées sont-elles retirées exactement une fois ?** Aucune consommation ici.

- **Les données en attente conservent-elles leur ordre et leur durée de vie ?** Aucune donnée en attente.

- **Les traitements reprennent-ils correctement après saturation, annulation ou interruption ?** Aucune reprise dans les constantes.

### Bloc 13 — Temps émulé et ordonnancement

- **Les cycles sont-ils comptés une seule fois, sans oubli ni double débit ?** Aucun cycle débité dans les constantes.

- **Les reliquats et dépassements sont-ils conservés correctement ?** Stopwatch conserve le cycle courant fourni par la machine dans son service, sans calcul dans ce fichier.

- **Recalcule-t-on inutilement les prochaines échéances ?** Aucune échéance calculée ici.

- **Des barrières logicielles imposent-elles des sorties ou attentes évitables ?** Aucune attente.

- **Les événements sont-ils délivrés au bon moment et dans le bon ordre ?** Effets de reset et de contrôle aux mêmes points.

- **La taille d’un bloc est-elle artificiellement confondue avec un quantum indivisible ?** Taille du tableau sans lien avec un quantum machine.

### Bloc 14 — Synchronisation et propriété

- **Chaque état mutable appartient-il à la bonne instance ?** Constantes immuables partageables, pas d’état de registre global.

- **Les puces restent-elles sur le thread machine dans le mode retenu ?** Aucun thread choisi ou créé.

- **Y a-t-il des verrous, opérations atomiques ou attentes inutiles sur des données exclusivement locales ?** Aucun verrou.

- **Des ressources sont-elles acquises et libérées à répétition sans changement de propriétaire ?** Aucune ressource détenue par les constantes.

- **Les échanges entre threads ont-ils une publication et une consommation clairement définies ?** Aucune publication interthread ajoutée.

### Bloc 15 — Dépendances et possibilités de traitement groupé

- **Quelles opérations dépendent réellement du résultat précédent ?** La sélection de priorité dépend du registre MemoryControl, avec décalage 3.

- **Quelles opérations indépendantes sont inutilement sérialisées ?** Aucune sérialisation indépendante de travail.

- **Peut-on regrouper ou vectoriser certains calculs sans changer leurs résultats ?** Pas de calcul dynamique à vectoriser ici.

- **Peut-on différer une publication jusqu’à sa consommation effective ?** Aucune publication.

- **Les changements préservent-ils les arrondis, saturations, débordements et effets matériels ?** Valeurs et types existants conservés, sans réduction de la taille sérialisée des registres.

### Bloc 16 — Contrats des helpers et du dynarec

- **Les lectures, écritures et effets déclarés correspondent-ils au traitement réel ?** Aucun helper avec effets dans le fichier.

- **Des effets trop larges détruisent-ils inutilement les valeurs conservées ?** Pas de reset large déclenché par une déclaration.

- **Les continuations et sorties reprennent-elles au bon endroit, sans refaire un effet déjà appliqué ?** Aucune continuation native.

- **Les changements de contexte provoquent-ils des sorties nécessaires ou artificielles ?** Aucun contexte natif.

- **Des replis interprétés subsistent-ils pour compenser une limite logicielle évitable ?** Pas de repli dynarec.

### Bloc 17 — Cycle de vie et ressources

- **Initialisation, reset, restauration et arrêt rétablissent-ils des états cohérents ?** Valeurs de reset utilisées par les services dédiés ; aucune initialisation cachée dans les constantes.

- **Les abonnements, handles, mappings et buffers sont-ils libérés exactement une fois ?** Aucune ressource à libérer.

- **Des caches sont-ils vidés alors que leur contenu reste valide ?** Aucun cache vidé.

- **Un reset partiel détruit-il inutilement des ressources coûteuses ?** Aucune réallocation au reset introduite.

- **Une ancienne référence peut-elle survivre à une reconfiguration ?** Aucune référence de ressource.

### Bloc 18 — Erreurs et diagnostics

- **Les exceptions sont-elles utilisées comme contrôle de flux fréquent ?** Aucune exception.

- **Les erreurs sont-elles avalées, transformées en succès ou masquées par un repli ?** Aucun repli.

- **Les journaux construisent-ils des chaînes ou parcourent-ils des données dans le chemin courant ?** Aucun journal.

- **Les contrôles identiques sont-ils répétés à plusieurs couches sans changement intermédiaire ?** Aucun contrôle dynamique répété.

- **Les validations nécessaires sont-elles placées au bon niveau ?** Indices constants bornés ; décodage des adresses dans les services propriétaires.

### Bloc 19 — Cohérence après réorganisation

- **Tous les appelants, namespaces, références et projets suivent-ils les déplacements ?** Consommateurs de reset, priorité et DMA suivis ; aucune référence à modifier pour ce fichier.

- **Les anciens chemins et doublons sont-ils effectivement retirés ?** Aucun doublon ajouté.

- **Les contrats publics restent-ils cohérents et limités au nécessaire ?** Constantes privées ; ports et contexte publics inchangés.

- **La documentation décrit-elle le fonctionnement conservé ?** Fichier conservé sans correction ; aucun build/test ni gain de vitesse annoncé.

## Fichier : Contracts/Mce.Graphics.State.cs → State/Mce.Graphics.State.cs

### Bloc 1 — Responsabilité et emplacement

- **Le fichier représente-t-il une responsabilité clairement définie ?** Oui : état mutable privé du moteur graphique du MCE.

- **Appartient-il à la machine, à une puce, à un module intégré ou à un service commun ?** État interne de la puce, pas contrat public de sauvegarde.

- **Contient-il des comportements propres à d’autres machines qui devraient être séparés ?** Aucun état de machine ni de lecteur.

- **Respecte-t-il les API publiques et le sens des dépendances ?** Classe privée imbriquée dans Mce ; aucune possibilité de l’instancier depuis une autre puce ou une machine.

### Bloc 2 — Utilité réelle

- **Le fichier et ses méthodes sont-ils effectivement utilisés ?** Start/Render/Update, ClearState et SaveContext/LoadContext utilisent ses champs et vues.

- **Existe-t-il une ancienne implémentation, un chemin abandonné ou une fonctionnalité dupliquée ?** Un seul état graphique ; pas de copie parallèle créée.

- **Certains paramètres, champs, résultats ou calculs ne servent-ils plus ?** Neuf valeurs graphiques et la référence RAM sont utilisées ; les vues de pointeurs sont dérivées des offsets.

- **Les variantes et conditions de compilation ont-elles encore un consommateur ?** Aucune variante.

### Bloc 3 — Découpage et nommage

- **Le nom décrit-il précisément le contenu ?** Oui : état graphique du MCE.

- **Les méthodes regroupées travaillent-elles sur la même responsabilité ?** Champs et accesseurs des mêmes vues RAM.

- **Certains fichiers fragmentent-ils artificiellement une seule opération ?** Un fichier pour le conteneur privé, sans objet supplémentaire créé par le déplacement.

- **Les namespaces, noms de types et visibilité correspondent-ils à leur propriétaire ?** Classe toujours privée et namespace du Mce partiel conservé.

- **Les fichiers sont-ils rangés dans les dossiers correspondant à leur responsabilité ?** Correction : déplacé de Contracts vers State/Mce.Graphics.State.cs.

- **Les textes et valeurs en brut sont-ils isolés dans des ressources ou des constantes ?** Tailles et masques dans les fichiers de constantes ; champs initialement à zéro.

- **Les traductions sont-elles existantes pour tous les textes visibles par l’utilisateur ainsi que pour les messages d’erreur et de log ?** Aucun texte visible.

### Bloc 4 — Parcours complet des appels

- **Qui appelle cette méthode, combien de fois et pour quelle quantité de travail ?** Constructeur Mce crée l’état une fois ; opérations graphiques l’emploient ; capture/restauration traitent ses valeurs.

- **Traverse-t-on des wrappers, interfaces, delegates ou conversions successifs sans nécessité ?** Accès aux champs du conteneur privé ; vues ArrayPointer dérivées de sa RAM empruntée.

- **Une opération est-elle envoyée au mauvais composant, puis reroutée ?** Pas de communication directe avec une autre puce.

- **Plusieurs chemins réalisent-ils la même opération différemment ?** Même état pour les opérations et le contexte graphique.

- **Les callbacks provoquent-ils des retours ou des appels réentrants inattendus ?** Aucun callback dans les champs ou les vues.

### Bloc 5 — Méthodes et traitements

- **Les préconditions et effets sont-ils clairement identifiables ?** TracePointer/MapPointer convertissent entre offset de mots et vue de la RAM ; setter conserve l’offset.

- **Plusieurs méthodes ne font-elles que transmettre les mêmes arguments ?** Pas de chaîne de wrappers de service dans ce conteneur.

- **Peut-on fusionner un enchaînement toujours exécuté ensemble ?** Vues dérivées à partir des mêmes offsets ; aucune nouvelle opération composite.

- **À l’inverse, un traitement fréquent embarque-t-il des cas rares qui devraient être isolés ?** Aucun traitement de contexte déplacé dans le rendu.

- **Les valeurs retournées évitent-elles de refaire une recherche ou un calcul ?** Offsets conservés au lieu d’une recherche de position dans la RAM.

### Bloc 6 — Boucles et progression

- **Chaque boucle produit-elle une progression utile ?** Aucune boucle dans le fichier.

- **Recommence-t-elle un parcours déjà effectué ?** Aucun parcours de RAM pour créer une vue.

- **Contient-elle des recherches imbriquées, scans complets ou recalculs évitables ?** Aucune recherche.

- **Les bornes, sorties, reprises et compteurs sont-ils corrects ?** Référence RAM de taille fixe du parent ; pointeurs construits depuis les offsets et domaine du moteur graphique.

- **Une liste est-elle reparcourue pour retrouver une information déjà disponible ?** Aucune liste.

### Bloc 7 — Fréquence et regroupement du travail

- **Le traitement est-il exécuté par instruction, accès mémoire, échantillon, ligne ou image ?** Champs utilisés au lancement, par ligne/pixel selon leur rôle et lors de la sérialisation.

- **Cette granularité est-elle nécessaire ?** Phase et pointeurs conservés entre appels.

- **Peut-on préparer une fois puis traiter plusieurs éléments ?** Aucun lot imposé par ce conteneur.

- **Les initialisations, acquisitions et validations stables peuvent-elles vivre pendant tout le lot ?** La référence de RAM reste stable ; aucun nouvel état par ligne.

- **Les frontières de lot préservent-elles les interactions matérielles attendues ?** Aucun point de publication ou cycle déplacé.

### Bloc 8 — Calculs et états redondants

- **Recalcule-t-on une valeur dont les entrées n’ont pas changé ?** Vues dérivées des offsets existants ; aucune table ou donnée de RAM reconstruite.

- **Relit-on plusieurs fois les mêmes registres, propriétés ou configurations ?** Champs propres à l’instance.

- **Maintient-on plusieurs copies d’une information sans nécessité ?** Les offsets sont la seule position conservée ; les vues n’ajoutent pas de seconde source d’état.

- **Les recalculs et notifications sont-ils déclenchés uniquement par les changements pertinents ?** Aucune notification.

- **Les états dérivés sont-ils invalidés précisément ?** Pas de cache dérivé persistant ajouté.

### Bloc 9 — Accès mémoire et bus

- **La RAM ordinaire emprunte-t-elle un chemin direct approprié ?** Vues directes sur la même RAM ; aucun clone de données.

- **Les accès aux registres matériels conservent-ils leurs effets ?** Pas de lecture de registre d’une autre puce.

- **Les traductions d’adresse, masques, miroirs, alignements et tailles sont-ils corrects ?** Offsets exprimés en mots ; sauvegarde convertit en octets puis restaure avec ses masques existants.

- **Les lectures ou écritures sont-elles répétées, fractionnées ou converties inutilement ?** Pas de conversion de boutisme ajoutée par le déplacement.

- **Les transferts contigus peuvent-ils utiliser les opérations par blocs existantes ?** Vues par ref struct, sans copie de la RAM.

### Bloc 10 — Copies, conversions et allocations

- **Existe-t-il des copies de buffers ou d’état évitables ?** Aucune copie de RAM ni du conteneur lors des accès.

- **Les conversions de types, formats ou boutismes sont-elles répétées ?** Casts et différences ArrayPointer conservés.

- **Des tableaux, listes, delegates ou objets sont-ils créés dans les chemins fréquents ?** Un objet MceGraphicsState par puce ; ArrayPointer est un ref struct, pas une allocation de vue sur le tas.

- **Les capacités et buffers sont-ils réutilisés correctement ?** Référence de RAM réutilisée.

- **Un résultat peut-il être écrit directement dans sa destination finale ?** État écrit directement dans les champs du même objet.

### Bloc 11 — Caches et réutilisation

- **Les clés représentent-elles toutes les conditions nécessaires, sans variations artificielles ?** Pas de cache de données.

- **Recherche-t-on les données ou traductions existantes avant de les reconstruire ?** Les vues retrouvent la base RAM conservée, sans reconstruire de contenu.

- **Des entrées identiques ou des régions recouvrantes dupliquent-elles le stockage ?** Pas de duplication du tableau RAM.

- **Les invalidations sont-elles trop larges ou trop fréquentes ?** Aucune invalidation de données ajoutée.

- **Les évictions provoquent-elles un cycle de reconstruction du travail encore utile ?** Pas d’éviction.

- **Les index correspondent-ils aux éléments réellement disponibles ?** Pointeurs relatifs à la même référence RAM.

### Bloc 12 — Files, FIFO et saturation

- **Capacités, occupation, producteurs et consommateurs sont-ils cohérents ?** Pas de file.

- **Une saturation entraîne-t-elle une perte silencieuse, un écrasement ou une boucle ?** Pas de saturation locale.

- **Les données consommées sont-elles retirées exactement une fois ?** Les mouvements des pointeurs restent dans les opérations graphiques.

- **Les données en attente conservent-elles leur ordre et leur durée de vie ?** Offsets gardés entre les appels.

- **Les traitements reprennent-ils correctement après saturation, annulation ou interruption ?** ClearState remet les valeurs graphiques à zéro ; reset graphique existant arrête les cycles sans libérer la RAM.

### Bloc 13 — Temps émulé et ordonnancement

- **Les cycles sont-ils comptés une seule fois, sans oubli ni double débit ?** Cycles/CyclesPerLine sont stockés ; ce fichier ne débite pas de cycle par lui-même.

- **Les reliquats et dépassements sont-ils conservés correctement ?** Compteurs et positions conservés entre les avances.

- **Recalcule-t-on inutilement les prochaines échéances ?** Aucune échéance calculée ici.

- **Des barrières logicielles imposent-elles des sorties ou attentes évitables ?** Aucune attente.

- **Les événements sont-ils délivrés au bon moment et dans le bon ordre ?** L’ordre des mutations reste dans Start/Render/Update.

- **La taille d’un bloc est-elle artificiellement confondue avec un quantum indivisible ?** Aucun quantum imposé.

### Bloc 14 — Synchronisation et propriété

- **Chaque état mutable appartient-il à la bonne instance ?** État privé propre à chaque Mce ; référence RAM empruntée à son parent.

- **Les puces restent-elles sur le thread machine dans le mode retenu ?** Aucun thread choisi ou créé.

- **Y a-t-il des verrous, opérations atomiques ou attentes inutiles sur des données exclusivement locales ?** Aucun verrou ajouté aux vues.

- **Des ressources sont-elles acquises et libérées à répétition sans changement de propriétaire ?** Aucune ressource externe acquise par accesseur.

- **Les échanges entre threads ont-ils une publication et une consommation clairement définies ?** Pas de publication interthread ajoutée ; l’ordonnancement reste chez le propriétaire de la puce.

### Bloc 15 — Dépendances et possibilités de traitement groupé

- **Quelles opérations dépendent réellement du résultat précédent ?** Rendu suivant dépend des pointeurs, positions et paramètres déjà conservés.

- **Quelles opérations indépendantes sont inutilement sérialisées ?** Aucune opération indépendante artificiellement sérialisée.

- **Peut-on regrouper ou vectoriser certains calculs sans changer leurs résultats ?** Pas de calcul par lot à vectoriser dans les déclarations.

- **Peut-on différer une publication jusqu’à sa consommation effective ?** Vues et champs restent disponibles au point de leur consommation.

- **Les changements préservent-ils les arrondis, saturations, débordements et effets matériels ?** Types, offsets et conversions inchangés.

### Bloc 16 — Contrats des helpers et du dynarec

- **Les lectures, écritures et effets déclarés correspondent-ils au traitement réel ?** Getters créent les vues ; setters modifient seulement leur offset correspondant.

- **Des effets trop larges détruisent-ils inutilement les valeurs conservées ?** Pas de destruction de RAM ou d’autre composant par un setter.

- **Les continuations et sorties reprennent-elles au bon endroit, sans refaire un effet déjà appliqué ?** Pas de continuation native.

- **Les changements de contexte provoquent-ils des sorties nécessaires ou artificielles ?** Pas de contexte natif dans ce conteneur.

- **Des replis interprétés subsistent-ils pour compenser une limite logicielle évitable ?** Pas de repli dynarec.

### Bloc 17 — Cycle de vie et ressources

- **Initialisation, reset, restauration et arrêt rétablissent-ils des états cohérents ?** Constructeur conserve la RAM ; valeurs initiales à zéro ; ClearState et contexte graphique traitent les neuf valeurs sans changer le backing RAM.

- **Les abonnements, handles, mappings et buffers sont-ils libérés exactement une fois ?** Aucun handle/thread ; RAM non libérée par ce conteneur privé.

- **Des caches sont-ils vidés alors que leur contenu reste valide ?** Aucun cache coûteux vidé.

- **Un reset partiel détruit-il inutilement des ressources coûteuses ?** Reset ne reconstruit pas l’objet de RAM.

- **Une ancienne référence peut-elle survivre à une reconfiguration ?** Référence readonly ; les offsets sérialisés ne sont pas des pointeurs hôte susceptibles de devenir périmés.

### Bloc 18 — Erreurs et diagnostics

- **Les exceptions sont-elles utilisées comme contrôle de flux fréquent ?** Aucune exception de boucle ajoutée.

- **Les erreurs sont-elles avalées, transformées en succès ou masquées par un repli ?** Aucun repli ajouté.

- **Les journaux construisent-ils des chaînes ou parcourent-ils des données dans le chemin courant ?** Aucun journal.

- **Les contrôles identiques sont-ils répétés à plusieurs couches sans changement intermédiaire ?** Pas de nouvelle validation répétée dans chaque accesseur.

- **Les validations nécessaires sont-elles placées au bon niveau ?** Vues manipulées uniquement dans la puce propriétaire ; contrôles de contexte dans les méthodes dédiées.

### Bloc 19 — Cohérence après réorganisation

- **Tous les appelants, namespaces, références et projets suivent-ils les déplacements ?** Même type privé et même namespace après déplacement ; aucune référence de consommateur à changer.

- **Les anciens chemins et doublons sont-ils effectivement retirés ?** Ancien fichier Contracts retiré.

- **Les contrats publics restent-ils cohérents et limités au nécessaire ?** Les membres public du type privé ne constituent pas une API accessible hors du Mce propriétaire.

- **La documentation décrit-elle le fonctionnement conservé ?** État rangé sans changement de contenu ; aucun build/test ni gain de vitesse annoncé.

## Fichier : Contracts/Mce.State.cs → State/Mce.State.cs

### Bloc 1 — Responsabilité et emplacement

- **Le fichier représente-t-il une responsabilité clairement définie ?** Oui : état vivant général du MCE et fenêtres de mémoire exposées par son API.

- **Appartient-il à la machine, à une puce, à un module intégré ou à un service commun ?** État de la puce, pas contrat de snapshot ; les deux représentations Word RAM servent à son adressage 1M/2M.

- **Contient-il des comportements propres à d’autres machines qui devraient être séparés ?** Aucun choix de machine dans les déclarations.

- **Respecte-t-il les API publiques et le sens des dépendances ?** Champs de stockage privés ; la machine passe par les propriétés publiques de Mce pour ses raccordements, mappings et contextes.

### Bloc 2 — Utilité réelle

- **Le fichier et ses méthodes sont-ils effectivement utilisés ?** Tous les tableaux et propriétés sont utilisés : CPU/mapping, CDC, interruptions, timer et sérialisation SegaEmu.

- **Existe-t-il une ancienne implémentation, un chemin abandonné ou une fonctionnalité dupliquée ?** Word RAM 1M et 2M sont deux représentations entretenues par SwitchWordRam, pas deux contrôleurs concurrents.

- **Certains paramètres, champs, résultats ou calculs ne servent-ils plus ?** ElapsedCycles est utilisé dans les écritures du timer et relié à cd_cycles ; aucun membre mort trouvé.

- **Les variantes et conditions de compilation ont-elles encore un consommateur ?** Aucune variante.

### Bloc 3 — Découpage et nommage

- **Le nom décrit-il précisément le contenu ?** Oui : état du MCE.

- **Les méthodes regroupées travaillent-elles sur la même responsabilité ?** Registres, RAM et compteurs appartenant à la même instance.

- **Certains fichiers fragmentent-ils artificiellement une seule opération ?** Un fichier général et un état graphique distinct, sans fichier par propriété.

- **Les namespaces, noms de types et visibilité correspondent-ils à leur propriétaire ?** Mce partiel dans son namespace existant ; signatures et visibilités conservées.

- **Les fichiers sont-ils rangés dans les dossiers correspondant à leur responsabilité ?** Correction : déplacé de Contracts vers State/Mce.State.cs.

- **Les textes et valeurs en brut sont-ils isolés dans des ressources ou des constantes ?** Capacités dans les fichiers de constantes, aucune valeur nouvelle.

- **Les traductions sont-elles existantes pour tous les textes visibles par l’utilisateur ainsi que pour les messages d’erreur et de log ?** Aucun texte visible.

### Bloc 4 — Parcours complet des appels

- **Qui appelle cette méthode, combien de fois et pour quelle quantité de travail ?** SegaEmu.ScD relie les RAM aux vues CPU et les compteurs à son avance ; CDC raccorde ses états ; contexte copie/restaure les valeurs puis reconstruit les mappings.

- **Traverse-t-on des wrappers, interfaces, delegates ou conversions successifs sans nécessité ?** Les propriétés retournent le stockage existant ; pas de copie d’état dans un wrapper de banque.

- **Une opération est-elle envoyée au mauvais composant, puis reroutée ?** Aucun appel à une autre puce dans ces déclarations.

- **Plusieurs chemins réalisent-ils la même opération différemment ?** La machine utilise les mêmes données que les méthodes du MCE, sans ombre de registres supplémentaire.

- **Les callbacks provoquent-ils des retours ou des appels réentrants inattendus ?** Aucun callback dans les getters/setters de stockage ; effets de câblage observés dans les méthodes de machine concernées.

### Bloc 5 — Méthodes et traitements

- **Les préconditions et effets sont-ils clairement identifiables ?** Tableaux conservés par référence ; WordRam fournit les deux vues créées au constructeur ; compteurs modifiables par le propriétaire du montage.

- **Plusieurs méthodes ne font-elles que transmettre les mêmes arguments ?** Aucune méthode dans ce fichier.

- **Peut-on fusionner un enchaînement toujours exécuté ensemble ?** Les vues et leur stockage restent réunis dans la même puce.

- **À l’inverse, un traitement fréquent embarque-t-il des cas rares qui devraient être isolés ?** Aucun chemin lent ajouté.

- **Les valeurs retournées évitent-elles de refaire une recherche ou un calcul ?** Getters renvoient les tableaux existants, pas des clones.

### Bloc 6 — Boucles et progression

- **Chaque boucle produit-elle une progression utile ?** Aucune boucle dans les déclarations.

- **Recommence-t-elle un parcours déjà effectué ?** Aucun parcours pour lire une propriété.

- **Contient-elle des recherches imbriquées, scans complets ou recalculs évitables ?** Aucune recherche.

- **Les bornes, sorties, reprises et compteurs sont-ils corrects ?** Tailles de tableaux depuis RegisterCount et capacités RAM ; les deux vues 1M découpent le tableau correspondant en moitiés.

- **Une liste est-elle reparcourue pour retrouver une information déjà disponible ?** Aucune liste.

### Bloc 7 — Fréquence et regroupement du travail

- **Le traitement est-il exécuté par instruction, accès mémoire, échantillon, ligne ou image ?** État consulté aux accès CPU, DMA, changements de mapping et captures/restaurations.

- **Cette granularité est-elle nécessaire ?** Les mêmes références sont conservées sur plusieurs commandes.

- **Peut-on préparer une fois puis traiter plusieurs éléments ?** Les copies de contexte et les conversions de disposition sont faites dans les méthodes dédiées, pas par propriété.

- **Les initialisations, acquisitions et validations stables peuvent-elles vivre pendant tout le lot ?** Tableaux alloués une fois par instance ; vues initialisées une fois.

- **Les frontières de lot préservent-elles les interactions matérielles attendues ?** Aucun cycle ou point de publication déplacé.

### Bloc 8 — Calculs et états redondants

- **Recalcule-t-on une valeur dont les entrées n’ont pas changé ?** Capacités constantes, pas de recalcul dynamique.

- **Relit-on plusieurs fois les mêmes registres, propriétés ou configurations ?** Getters de stockage sans relecture d’un registre physique.

- **Maintient-on plusieurs copies d’une information sans nécessité ?** cd_cycles est un alias de ElapsedCycles ; les champs machine ne créent pas un second compteur.

- **Les recalculs et notifications sont-ils déclenchés uniquement par les changements pertinents ?** Aucune notification dans ces déclarations.

- **Les états dérivés sont-ils invalidés précisément ?** Tableaux de données non invalidés par un getter.

### Bloc 9 — Accès mémoire et bus

- **La RAM ordinaire emprunte-t-elle un chemin direct approprié ?** RAM directement exposée aux mappings existants ; aucune banque générique ajoutée.

- **Les accès aux registres matériels conservent-ils leurs effets ?** Les opérations CPU sur les registres gardent leurs méthodes dédiées ; les raccordements et contextes utilisent l’état de la même instance.

- **Les traductions d’adresse, masques, miroirs, alignements et tailles sont-ils corrects ?** Program RAM, représentations Word RAM et vues bancaires restent distinctes.

- **Les lectures ou écritures sont-elles répétées, fractionnées ou converties inutilement ?** Aucune conversion de boutisme ajoutée.

- **Les transferts contigus peuvent-ils utiliser les opérations par blocs existantes ?** Vues ne recopiant pas les données ; copies de contexte et conversion 1M/2M restent explicites dans leurs consommateurs.

### Bloc 10 — Copies, conversions et allocations

- **Existe-t-il des copies de buffers ou d’état évitables ?** Aucun clone par getter ; la machine emprunte les mêmes tableaux.

- **Les conversions de types, formats ou boutismes sont-elles répétées ?** Types Register16, byte, Memory<byte>, int et uint conservés.

- **Des tableaux, listes, delegates ou objets sont-ils créés dans les chemins fréquents ?** Quatre tableaux de stockage par instance ; pas d’allocation à chaque accès de propriété.

- **Les capacités et buffers sont-ils réutilisés correctement ?** Tableaux et vues réutilisés.

- **Un résultat peut-il être écrit directement dans sa destination finale ?** Registres et données modifiés dans leur stockage existant.

### Bloc 11 — Caches et réutilisation

- **Les clés représentent-elles toutes les conditions nécessaires, sans variations artificielles ?** Pas de cache commun supplémentaire.

- **Recherche-t-on les données ou traductions existantes avant de les reconstruire ?** Vues WordRam sur le stockage existant ; aucune reconstruction à chaque getter.

- **Des entrées identiques ou des régions recouvrantes dupliquent-elles le stockage ?** BytePageMap reçoit les mêmes pages, pas une copie de payload.

- **Les invalidations sont-elles trop larges ou trop fréquentes ?** Changements de banque traités par les méthodes de mapping.

- **Les évictions provoquent-elles un cycle de reconstruction du travail encore utile ?** Pas d’éviction.

- **Les index correspondent-ils aux éléments réellement disponibles ?** Indices et masques dans les méthodes de mémoire et registres.

### Bloc 12 — Files, FIFO et saturation

- **Capacités, occupation, producteurs et consommateurs sont-ils cohérents ?** Pas de file dans cet état.

- **Une saturation entraîne-t-elle une perte silencieuse, un écrasement ou une boucle ?** Pas de capacité extensible ajoutée.

- **Les données consommées sont-elles retirées exactement une fois ?** Aucune consommation ici.

- **Les données en attente conservent-elles leur ordre et leur durée de vie ?** Interruptions en attente et demande DMNA conservées entre les avances.

- **Les traitements reprennent-ils correctement après saturation, annulation ou interruption ?** Les resets et mises à jour restent dans les services dédiés.

### Bloc 13 — Temps émulé et ordonnancement

- **Les cycles sont-ils comptés une seule fois, sans oubli ni double débit ?** ElapsedCycles, Stopwatch et Timer sont conservés sans débit supplémentaire dans les propriétés.

- **Les reliquats et dépassements sont-ils conservés correctement ?** État de temps émulé partagé avec la machine ; pas de compteur de temps hôte créé.

- **Recalcule-t-on inutilement les prochaines échéances ?** Aucune échéance calculée ici.

- **Des barrières logicielles imposent-elles des sorties ou attentes évitables ?** Aucune attente.

- **Les événements sont-ils délivrés au bon moment et dans le bon ordre ?** L’ordre des mutations reste dans les méthodes d’exécution, de registres et de machine.

- **La taille d’un bloc est-elle artificiellement confondue avec un quantum indivisible ?** Aucun quantum imposé.

### Bloc 14 — Synchronisation et propriété

- **Chaque état mutable appartient-il à la bonne instance ?** Chaque Mce possède son état ; les aliases SegaEmu empruntent cette instance.

- **Les puces restent-elles sur le thread machine dans le mode retenu ?** Aucun thread choisi ou créé.

- **Y a-t-il des verrous, opérations atomiques ou attentes inutiles sur des données exclusivement locales ?** Aucun verrou dans les déclarations ; elles n’ajoutent pas de garantie de concurrence.

- **Des ressources sont-elles acquises et libérées à répétition sans changement de propriétaire ?** Pas d’acquisition de ressource par getter.

- **Les échanges entre threads ont-ils une publication et une consommation clairement définies ?** Capture/restauration ScD ferme le worker avant ses accès ; aucune nouvelle publication interthread introduite.

### Bloc 15 — Dépendances et possibilités de traitement groupé

- **Quelles opérations dépendent réellement du résultat précédent ?** Timer dépend de l’horloge et des écritures de registre ; mapping dépend du mode et du propriétaire de banque.

- **Quelles opérations indépendantes sont inutilement sérialisées ?** Aucun worker ou verrou ajouté pour ces déclarations.

- **Peut-on regrouper ou vectoriser certains calculs sans changer leurs résultats ?** Pas de calcul par lot à vectoriser dans ce fichier.

- **Peut-on différer une publication jusqu’à sa consommation effective ?** État directement accessible au propriétaire de la puce.

- **Les changements préservent-ils les arrondis, saturations, débordements et effets matériels ?** Types, tailles, valeurs initiales et ordre des opérations des consommateurs conservés.

### Bloc 16 — Contrats des helpers et du dynarec

- **Les lectures, écritures et effets déclarés correspondent-ils au traitement réel ?** Getters de stockage sans effet de bus ; effets des registres dans leurs services et raccordements.

- **Des effets trop larges détruisent-ils inutilement les valeurs conservées ?** Aucun reset ou effacement provoqué par la lecture d’une propriété.

- **Les continuations et sorties reprennent-elles au bon endroit, sans refaire un effet déjà appliqué ?** Aucune continuation native.

- **Les changements de contexte provoquent-ils des sorties nécessaires ou artificielles ?** Aucun contexte natif dans ce conteneur.

- **Des replis interprétés subsistent-ils pour compenser une limite logicielle évitable ?** Pas de repli dynarec.

### Bloc 17 — Cycle de vie et ressources

- **Initialisation, reset, restauration et arrêt rétablissent-ils des états cohérents ?** Construction des tableaux conservée ; méthodes InitializeMemory, ClearHardwareRegisters et resets conservent leurs effets distincts.

- **Les abonnements, handles, mappings et buffers sont-ils libérés exactement une fois ?** Données gérées sans handle/thread ; aucune nouvelle durée de vie de ressource.

- **Des caches sont-ils vidés alors que leur contenu reste valide ?** Pas de cache valide vidé par le déplacement.

- **Un reset partiel détruit-il inutilement des ressources coûteuses ?** Pas de nouveau tableau au reset introduit.

- **Une ancienne référence peut-elle survivre à une reconfiguration ?** Références de stockage readonly et identité des vues conservées.

### Bloc 18 — Erreurs et diagnostics

- **Les exceptions sont-elles utilisées comme contrôle de flux fréquent ?** Aucune exception fréquente dans les propriétés.

- **Les erreurs sont-elles avalées, transformées en succès ou masquées par un repli ?** Aucun compteur remplacé par une valeur de repli.

- **Les journaux construisent-ils des chaînes ou parcourent-ils des données dans le chemin courant ?** Aucun journal.

- **Les contrôles identiques sont-ils répétés à plusieurs couches sans changement intermédiaire ?** Pas de contrôle de taille répété par propriété.

- **Les validations nécessaires sont-elles placées au bon niveau ?** Les opérations mémoire et de contexte portent leurs validations ; aucune nouvelle validation dans les déclarations.

### Bloc 19 — Cohérence après réorganisation

- **Tous les appelants, namespaces, références et projets suivent-ils les déplacements ?** Namespace du type partiel inchangé ; propriétés et aliases SegaEmu conservés.

- **Les anciens chemins et doublons sont-ils effectivement retirés ?** Ancien fichier et dossier Contracts vide retirés.

- **Les contrats publics restent-ils cohérents et limités au nécessaire ?** API existante de Mce conservée, aucun type de module privé rendu public.

- **La documentation décrit-elle le fonctionnement conservé ?** État rangé ; utilisation de tous les membres suivie, aucun build/test ni gain de vitesse annoncé.

## Fichier : Enums/Mce.Memory.Mapping.cs

### Bloc 1 — Responsabilité et emplacement

- **Le fichier représente-t-il une responsabilité clairement définie ?** Oui : commandes de changement de décodage mémoire du MCE.

- **Appartient-il à la machine, à une puce, à un module intégré ou à un service commun ?** Contrat public de la puce MCE, consommé par le raccordement machine.

- **Contient-il des comportements propres à d’autres machines qui devraient être séparés ?** Aucune adresse de machine dans cette énumération ; les pages concrètes restent dans Scd.Mce.Memory.Mapping.cs.

- **Respecte-t-il les API publiques et le sens des dépendances ?** Oui : MCE émet le contrat via IMceBus ; SegaEmu applique les routes.

### Bloc 2 — Utilité réelle

- **Le fichier et ses méthodes sont-ils effectivement utilisés ?** Oui : les 18 membres ont des émissions dans MCE et des branches dans le raccordement SegaEmu.

- **Existe-t-il une ancienne implémentation, un chemin abandonné ou une fonctionnalité dupliquée ?** Aucun membre abandonné trouvé ; MainWordRam2MAddress et MainWordRam2MDirect modifient des éléments différents.

- **Certains paramètres, champs, résultats ou calculs ne servent-ils plus ?** Non : les 18 commandes sont consommées.

- **Les variantes et conditions de compilation ont-elles encore un consommateur ?** Aucune condition de compilation ; commandes partagées par les révisions.

### Bloc 3 — Découpage et nommage

- **Le nom décrit-il précisément le contenu ?** Oui : MceMemoryMapping désigne les changements de mapping.

- **Les méthodes regroupées travaillent-elles sur la même responsabilité ?** Aucune méthode ; une seule famille de commandes.

- **Certains fichiers fragmentent-ils artificiellement une seule opération ?** Non : une énumération commune aux producteurs et au consommateur.

- **Les namespaces, noms de types et visibilité correspondent-ils à leur propriétaire ?** Oui : namespace MCE, type public nécessaire à IMceBus.

- **Les fichiers sont-ils rangés dans les dossiers correspondant à leur responsabilité ?** Oui : Enums.

- **Les textes et valeurs en brut sont-ils isolés dans des ressources ou des constantes ?** Les valeurs sont les membres de l’énumération ; aucune chaîne brute.

- **Les traductions sont-elles existantes pour tous les textes visibles par l’utilisateur ainsi que pour les messages d’erreur et de log ?** Aucun texte destiné à l’utilisateur, erreur ou log.

### Bloc 4 — Parcours complet des appels

- **Qui appelle cette méthode, combien de fois et pour quelle quantité de travail ?** Les écritures des registres principal/secondaire et SwitchWordRam émettent les commandes lors des transitions mémoire.

- **Traverse-t-on des wrappers, interfaces, delegates ou conversions successifs sans nécessité ?** Un appel IMceBus puis le switch de raccordement ; pas de conversion ni recherche de nom.

- **Une opération est-elle envoyée au mauvais composant, puis reroutée ?** Non : la puce annonce le décodage, la machine modifie ses cartes.

- **Plusieurs chemins réalisent-ils la même opération différemment ?** Les écritures byte/word produisent les mêmes commandes pour les transitions correspondantes ; elles restent des points d’entrée de largeurs distinctes.

- **Les callbacks provoquent-ils des retours ou des appels réentrants inattendus ?** Le switch examiné modifie les cartes et leurs delegates, sans rappel du MCE.

### Bloc 5 — Méthodes et traitements

- **Les préconditions et effets sont-ils clairement identifiables ?** Oui : chaque membre désigne un changement précis de vue ou de droits d’accès.

- **Plusieurs méthodes ne font-elles que transmettre les mêmes arguments ?** Aucune méthode dans le fichier.

- **Peut-on fusionner un enchaînement toujours exécuté ensemble ?** Les commandes de banque, cellule et accès direct ont des effets distincts ; aucune fusion de ce contrat.

- **À l’inverse, un traitement fréquent embarque-t-il des cas rares qui devraient être isolés ?** Pas de chemin de traitement dans l’énumération.

- **Les valeurs retournées évitent-elles de refaire une recherche ou un calcul ?** Aucune valeur de retour.

### Bloc 6 — Boucles et progression

- **Chaque boucle produit-elle une progression utile ?** L’énumération ne boucle pas ; les boucles du consommateur mettent à jour les pages concernées.

- **Recommence-t-elle un parcours déjà effectué ?** Les commandes de base et de handlers n’effectuent pas la même mise à jour.

- **Contient-elle des recherches imbriquées, scans complets ou recalculs évitables ?** Aucune recherche imbriquée ; switch puis petites plages de pages.

- **Les bornes, sorties, reprises et compteurs sont-ils corrects ?** Les plages examinées correspondent aux fenêtres principales, secondaires et aux banques de 64 Kio.

- **Une liste est-elle reparcourue pour retrouver une information déjà disponible ?** Aucune liste parcourue.

### Bloc 7 — Fréquence et regroupement du travail

- **Le traitement est-il exécuté par instruction, accès mémoire, échantillon, ligne ou image ?** À la reconfiguration mémoire ; pas à chaque accès RAM.

- **Cette granularité est-elle nécessaire ?** Oui : le mapping est préparé avant les accès suivants.

- **Peut-on préparer une fois puis traiter plusieurs éléments ?** Oui : chaque commande modifie une plage de pages en une transition.

- **Les initialisations, acquisitions et validations stables peuvent-elles vivre pendant tout le lot ?** Les delegates du consommateur sont déjà conservés dans des champs.

- **Les frontières de lot préservent-elles les interactions matérielles attendues ?** L’ordre des commandes demeure celui des écritures de registres ; aucune réorganisation.

### Bloc 8 — Calculs et états redondants

- **Recalcule-t-on une valeur dont les entrées n’ont pas changé ?** Aucun calcul dans l’énumération.

- **Relit-on plusieurs fois les mêmes registres, propriétés ou configurations ?** Aucune lecture de registre dans ce fichier.

- **Maintient-on plusieurs copies d’une information sans nécessité ?** MainWordRamBank0 et SubWordRamBank0 ciblent des cartes différentes, sans doublon de commande.

- **Les recalculs et notifications sont-ils déclenchés uniquement par les changements pertinents ?** Les émissions sont dans les chemins de changement de contrôle mémoire.

- **Les états dérivés sont-ils invalidés précisément ?** Les commandes changent la carte active ; aucun cache propre à l’énumération.

### Bloc 9 — Accès mémoire et bus

- **La RAM ordinaire emprunte-t-elle un chemin direct approprié ?** Oui : les branches Direct retirent les handlers des accès ordinaires.

- **Les accès aux registres matériels conservent-ils leurs effets ?** Les commandes portent sur la cartographie RAM ; elles ne remplacent pas les méthodes de registres.

- **Les traductions d’adresse, masques, miroirs, alignements et tailles sont-ils corrects ?** Les adresses concrètes restent dans le switch SegaEmu ; les vues de banques et la fenêtre 2M ont des commandes distinctes.

- **Les lectures ou écritures sont-elles répétées, fractionnées ou converties inutilement ?** Aucun accès aux données RAM pour décoder une commande.

- **Les transferts contigus peuvent-ils utiliser les opérations par blocs existantes ?** Les commandes actualisent les pages ; elles ne transfèrent pas le contenu RAM.

### Bloc 10 — Copies, conversions et allocations

- **Existe-t-il des copies de buffers ou d’état évitables ?** Aucune copie de données dans ce contrat ou son dispatch.

- **Les conversions de types, formats ou boutismes sont-elles répétées ?** Aucune conversion de boutisme pour les commandes.

- **Des tableaux, listes, delegates ou objets sont-ils créés dans les chemins fréquents ?** Une valeur enum transmise par valeur, sans objet ou delegate créé par ce fichier.

- **Les capacités et buffers sont-ils réutilisés correctement ?** Les cartes et delegates du raccordement sont réutilisés.

- **Un résultat peut-il être écrit directement dans sa destination finale ?** Les branches écrivent directement les bases et handlers des cartes finales.

### Bloc 11 — Caches et réutilisation

- **Les clés représentent-elles toutes les conditions nécessaires, sans variations artificielles ?** Aucune clé de cache.

- **Recherche-t-on les données ou traductions existantes avant de les reconstruire ?** Les routes et vues existent avant la commande.

- **Des entrées identiques ou des régions recouvrantes dupliquent-elles le stockage ?** Aucun stockage d’entrée dans ce fichier.

- **Les invalidations sont-elles trop larges ou trop fréquentes ?** Aucune invalidation de cache propre à l’énumération.

- **Les évictions provoquent-elles un cycle de reconstruction du travail encore utile ?** Aucune éviction.

- **Les index correspondent-ils aux éléments réellement disponibles ?** Les 18 membres correspondent aux 18 branches du consommateur examiné.

### Bloc 12 — Files, FIFO et saturation

- **Capacités, occupation, producteurs et consommateurs sont-ils cohérents ?** Pas de file ni FIFO.

- **Une saturation entraîne-t-elle une perte silencieuse, un écrasement ou une boucle ?** Pas de saturation.

- **Les données consommées sont-elles retirées exactement une fois ?** Les commandes sont appliquées synchroniquement, sans dequeue.

- **Les données en attente conservent-elles leur ordre et leur durée de vie ?** L’ordre est celui des appels IMceBus successifs.

- **Les traitements reprennent-ils correctement après saturation, annulation ou interruption ?** Pas de reprise de file.

### Bloc 13 — Temps émulé et ordonnancement

- **Les cycles sont-ils comptés une seule fois, sans oubli ni double débit ?** Aucun débit de cycle dans ce fichier ou le switch de mapping.

- **Les reliquats et dépassements sont-ils conservés correctement ?** Aucun reliquat dans ce contrat.

- **Recalcule-t-on inutilement les prochaines échéances ?** Aucun calcul d’échéance.

- **Des barrières logicielles imposent-elles des sorties ou attentes évitables ?** Aucune attente ajoutée par le dispatch ; SubWordRamWait installe les handlers représentant l’accès matériel indisponible.

- **Les événements sont-ils délivrés au bon moment et dans le bon ordre ?** Les producteurs appliquent les commandes dans leur transition de registre ; ordre conservé.

- **La taille d’un bloc est-elle artificiellement confondue avec un quantum indivisible ?** Aucun quantum.

### Bloc 14 — Synchronisation et propriété

- **Chaque état mutable appartient-il à la bonne instance ?** L’énumération est immuable ; les cartes modifiées appartiennent à la machine.

- **Les puces restent-elles sur le thread machine dans le mode retenu ?** Aucun thread créé ni sélectionné par ce contrat.

- **Y a-t-il des verrous, opérations atomiques ou attentes inutiles sur des données exclusivement locales ?** Aucun verrou ou atomique.

- **Des ressources sont-elles acquises et libérées à répétition sans changement de propriétaire ?** Aucune acquisition de ressource.

- **Les échanges entre threads ont-ils une publication et une consommation clairement définies ?** Pas de publication interthread organisée par cette énumération.

### Bloc 15 — Dépendances et possibilités de traitement groupé

- **Quelles opérations dépendent réellement du résultat précédent ?** La modification des vues et des droits doit précéder les accès utilisant le nouveau mode.

- **Quelles opérations indépendantes sont inutilement sérialisées ?** Les cartes de bus restent distinctes ; aucune sérialisation ajoutée par ce fichier.

- **Peut-on regrouper ou vectoriser certains calculs sans changer leurs résultats ?** Les mises à jour sont déjà des boucles sur les pages ; pas de calcul vectorisable ici.

- **Peut-on différer une publication jusqu’à sa consommation effective ?** Différer le mapping laisserait les accès suivants sur l’ancienne route.

- **Les changements préservent-ils les arrondis, saturations, débordements et effets matériels ?** Aucun calcul numérique modifié ni effet supprimé.

### Bloc 16 — Contrats des helpers et du dynarec

- **Les lectures, écritures et effets déclarés correspondent-ils au traitement réel ?** Les noms des commandes correspondent aux bases ou handlers modifiés par leurs branches.

- **Des effets trop larges détruisent-ils inutilement les valeurs conservées ?** Pas de déclaration d’effet dynarec dans ce contrat.

- **Les continuations et sorties reprennent-elles au bon endroit, sans refaire un effet déjà appliqué ?** Aucune continuation.

- **Les changements de contexte provoquent-ils des sorties nécessaires ou artificielles ?** Aucun changement de contexte natif déclenché par cette énumération.

- **Des replis interprétés subsistent-ils pour compenser une limite logicielle évitable ?** Aucun repli interprété.

### Bloc 17 — Cycle de vie et ressources

- **Initialisation, reset, restauration et arrêt rétablissent-ils des états cohérents ?** Aucune ressource détenue par le type enum ; reset/restauration relèvent des producteurs et du raccordement.

- **Les abonnements, handles, mappings et buffers sont-ils libérés exactement une fois ?** Aucun handle, abonnement ou buffer possédé.

- **Des caches sont-ils vidés alors que leur contenu reste valide ?** Aucun cache vidé.

- **Un reset partiel détruit-il inutilement des ressources coûteuses ?** Aucune destruction.

- **Une ancienne référence peut-elle survivre à une reconfiguration ?** Les commandes ne conservent aucune référence ; les cartes pointent sur les vues de la machine.

### Bloc 18 — Erreurs et diagnostics

- **Les exceptions sont-elles utilisées comme contrôle de flux fréquent ?** Aucune exception dans le dispatch examiné.

- **Les erreurs sont-elles avalées, transformées en succès ou masquées par un repli ?** Le switch n’a pas de branche default : les 18 valeurs déclarées sont couvertes, aucune valeur externe n’est produite par MCE.

- **Les journaux construisent-ils des chaînes ou parcourent-ils des données dans le chemin courant ?** Aucune chaîne construite.

- **Les contrôles identiques sont-ils répétés à plusieurs couches sans changement intermédiaire ?** Aucun contrôle répété dans l’énumération.

- **Les validations nécessaires sont-elles placées au bon niveau ?** Le contrat fermé est produit par le MCE ; pas d’entrée fichier ou utilisateur à valider ici.

### Bloc 19 — Cohérence après réorganisation

- **Tous les appelants, namespaces, références et projets suivent-ils les déplacements ?** Aucun déplacement ni renommage nécessaire ; namespace et références conservés.

- **Les anciens chemins et doublons sont-ils effectivement retirés ?** Aucun ancien fichier créé.

- **Les contrats publics restent-ils cohérents et limités au nécessaire ?** Les 18 commandes ont des effets et consommateurs distincts.

- **La documentation décrit-elle le fonctionnement conservé ?** Ce rapport décrit le contrat conservé ; aucune accélération mesurée revendiquée.

## Fichier : Enums/Mce.Revision.cs

### Bloc 1 — Responsabilité et emplacement

- **Le fichier représente-t-il une responsabilité clairement définie ?** Oui : identification des trois révisions MCE exposées par la puce.

- **Appartient-il à la machine, à une puce, à un module intégré ou à un service commun ?** Contrat de la puce ; le choix de montage appartient à SegaEmu.

- **Contient-il des comportements propres à d’autres machines qui devraient être séparés ?** Aucun nom de machine ni assemblage dans l’énumération.

- **Respecte-t-il les API publiques et le sens des dépendances ?** Oui : SegaEmu fournit MceRevision au constructeur Mce.

### Bloc 2 — Utilité réelle

- **Le fichier et ses méthodes sont-ils effectivement utilisés ?** Oui : les trois valeurs figurent dans MegaCdHardwareRevisions et sont acceptées par le constructeur.

- **Existe-t-il une ancienne implémentation, un chemin abandonné ou une fonctionnalité dupliquée ?** Pas de variante abandonnée dans le catalogue examiné.

- **Certains paramètres, champs, résultats ou calculs ne servent-ils plus ?** La propriété Revision conserve l’identité ; aucun traitement interne ne branche actuellement dessus. Elle n’apporte donc aucune spécialisation de vitesse.

- **Les variantes et conditions de compilation ont-elles encore un consommateur ?** Les trois sélections ont des entrées de configuration ; aucune compilation conditionnelle.

### Bloc 3 — Découpage et nommage

- **Le nom décrit-il précisément le contenu ?** Oui : MceRevision.

- **Les méthodes regroupées travaillent-elles sur la même responsabilité ?** Aucune méthode, seulement les identifiants de révision.

- **Certains fichiers fragmentent-ils artificiellement une seule opération ?** Non.

- **Les namespaces, noms de types et visibilité correspondent-ils à leur propriétaire ?** Namespace MCE et visibilité publique nécessaires au constructeur.

- **Les fichiers sont-ils rangés dans les dossiers correspondant à leur responsabilité ?** Oui : Enums.

- **Les textes et valeurs en brut sont-ils isolés dans des ressources ou des constantes ?** Valeurs byte 1, 2 et 3 nommées ; aucune chaîne.

- **Les traductions sont-elles existantes pour tous les textes visibles par l’utilisateur ainsi que pour les messages d’erreur et de log ?** Aucun texte visible produit par ce fichier.

### Bloc 4 — Parcours complet des appels

- **Qui appelle cette méthode, combien de fois et pour quelle quantité de travail ?** Managed.Core.Options résout le montage ; la configuration transmet la révision à Scd, puis au constructeur Mce.

- **Traverse-t-on des wrappers, interfaces, delegates ou conversions successifs sans nécessité ?** Transmission d’une valeur byte ; pas de wrapper alloué pour cette valeur.

- **Une opération est-elle envoyée au mauvais composant, puis reroutée ?** Non : le catalogue machine choisit, la puce conserve son identité.

- **Plusieurs chemins réalisent-ils la même opération différemment ?** Les boards transmettent le même contrat au composant CD ; aucune nouvelle route introduite.

- **Les callbacks provoquent-ils des retours ou des appels réentrants inattendus ?** Aucun callback dans cette énumération.

### Bloc 5 — Méthodes et traitements

- **Les préconditions et effets sont-ils clairement identifiables ?** Le constructeur accepte uniquement Mce1, Mce2 ou Mce3.

- **Plusieurs méthodes ne font-elles que transmettre les mêmes arguments ?** Aucune méthode ici.

- **Peut-on fusionner un enchaînement toujours exécuté ensemble ?** Pas d’enchaînement à fusionner.

- **À l’inverse, un traitement fréquent embarque-t-il des cas rares qui devraient être isolés ?** Pas de cas rare exécuté dans le chemin courant.

- **Les valeurs retournées évitent-elles de refaire une recherche ou un calcul ?** Aucune recherche retournée.

### Bloc 6 — Boucles et progression

- **Chaque boucle produit-elle une progression utile ?** Aucune boucle.

- **Recommence-t-elle un parcours déjà effectué ?** Aucun parcours.

- **Contient-elle des recherches imbriquées, scans complets ou recalculs évitables ?** Aucune recherche.

- **Les bornes, sorties, reprises et compteurs sont-ils corrects ?** Domaine explicite 1..3, contrôlé par le constructeur.

- **Une liste est-elle reparcourue pour retrouver une information déjà disponible ?** Aucune liste dans ce fichier.

### Bloc 7 — Fréquence et regroupement du travail

- **Le traitement est-il exécuté par instruction, accès mémoire, échantillon, ligne ou image ?** À la configuration et à la construction, pas par instruction.

- **Cette granularité est-elle nécessaire ?** Oui.

- **Peut-on préparer une fois puis traiter plusieurs éléments ?** Une valeur conservée pour toute l’instance.

- **Les initialisations, acquisitions et validations stables peuvent-elles vivre pendant tout le lot ?** Le contrôle est déjà effectué une fois au constructeur.

- **Les frontières de lot préservent-elles les interactions matérielles attendues ?** Aucun lot matériel piloté ici.

### Bloc 8 — Calculs et états redondants

- **Recalcule-t-on une valeur dont les entrées n’ont pas changé ?** Aucun calcul.

- **Relit-on plusieurs fois les mêmes registres, propriétés ou configurations ?** La révision est stockée une fois.

- **Maintient-on plusieurs copies d’une information sans nécessité ?** Le catalogue et l’instance ont des rôles différents : sélection et identité.

- **Les recalculs et notifications sont-ils déclenchés uniquement par les changements pertinents ?** Aucune notification.

- **Les états dérivés sont-ils invalidés précisément ?** Aucun état dérivé.

### Bloc 9 — Accès mémoire et bus

- **La RAM ordinaire emprunte-t-elle un chemin direct approprié ?** Sans accès RAM.

- **Les accès aux registres matériels conservent-ils leurs effets ?** Sans accès registre.

- **Les traductions d’adresse, masques, miroirs, alignements et tailles sont-ils corrects ?** Aucune adresse, taille de bus ou miroir.

- **Les lectures ou écritures sont-elles répétées, fractionnées ou converties inutilement ?** Aucune lecture de données.

- **Les transferts contigus peuvent-ils utiliser les opérations par blocs existantes ?** Aucun transfert.

### Bloc 10 — Copies, conversions et allocations

- **Existe-t-il des copies de buffers ou d’état évitables ?** Aucune copie de buffer.

- **Les conversions de types, formats ou boutismes sont-elles répétées ?** Valeur byte transmise sans conversion de format.

- **Des tableaux, listes, delegates ou objets sont-ils créés dans les chemins fréquents ?** Aucune allocation de ce type valeur.

- **Les capacités et buffers sont-ils réutilisés correctement ?** Aucun buffer.

- **Un résultat peut-il être écrit directement dans sa destination finale ?** Aucune destination de transfert.

### Bloc 11 — Caches et réutilisation

- **Les clés représentent-elles toutes les conditions nécessaires, sans variations artificielles ?** Pas de clé de cache.

- **Recherche-t-on les données ou traductions existantes avant de les reconstruire ?** Pas de reconstruction.

- **Des entrées identiques ou des régions recouvrantes dupliquent-elles le stockage ?** Pas de stockage dupliqué de données matérielles.

- **Les invalidations sont-elles trop larges ou trop fréquentes ?** Pas d’invalidation.

- **Les évictions provoquent-elles un cycle de reconstruction du travail encore utile ?** Pas d’éviction.

- **Les index correspondent-ils aux éléments réellement disponibles ?** Les trois valeurs ont des entrées de catalogue et sont acceptées par le constructeur.

### Bloc 12 — Files, FIFO et saturation

- **Capacités, occupation, producteurs et consommateurs sont-ils cohérents ?** Pas de file.

- **Une saturation entraîne-t-elle une perte silencieuse, un écrasement ou une boucle ?** Pas de saturation.

- **Les données consommées sont-elles retirées exactement une fois ?** Pas de consommation en file.

- **Les données en attente conservent-elles leur ordre et leur durée de vie ?** Aucun objet en attente.

- **Les traitements reprennent-ils correctement après saturation, annulation ou interruption ?** Pas de reprise.

### Bloc 13 — Temps émulé et ordonnancement

- **Les cycles sont-ils comptés une seule fois, sans oubli ni double débit ?** Aucun comptage de cycles.

- **Les reliquats et dépassements sont-ils conservés correctement ?** Aucun reliquat.

- **Recalcule-t-on inutilement les prochaines échéances ?** Aucune échéance.

- **Des barrières logicielles imposent-elles des sorties ou attentes évitables ?** Aucune barrière.

- **Les événements sont-ils délivrés au bon moment et dans le bon ordre ?** Aucun événement.

- **La taille d’un bloc est-elle artificiellement confondue avec un quantum indivisible ?** Aucun quantum.

### Bloc 14 — Synchronisation et propriété

- **Chaque état mutable appartient-il à la bonne instance ?** La propriété Revision est en lecture seule et propre à l’instance.

- **Les puces restent-elles sur le thread machine dans le mode retenu ?** Aucun thread choisi ou créé.

- **Y a-t-il des verrous, opérations atomiques ou attentes inutiles sur des données exclusivement locales ?** Aucune synchronisation.

- **Des ressources sont-elles acquises et libérées à répétition sans changement de propriétaire ?** Aucune ressource acquise.

- **Les échanges entre threads ont-ils une publication et une consommation clairement définies ?** Aucun échange entre threads.

### Bloc 15 — Dépendances et possibilités de traitement groupé

- **Quelles opérations dépendent réellement du résultat précédent ?** La configuration choisit la révision avant la construction.

- **Quelles opérations indépendantes sont inutilement sérialisées ?** Aucun traitement indépendant sérialisé.

- **Peut-on regrouper ou vectoriser certains calculs sans changer leurs résultats ?** Aucun calcul à vectoriser.

- **Peut-on différer une publication jusqu’à sa consommation effective ?** L’identité doit être connue dès la construction.

- **Les changements préservent-ils les arrondis, saturations, débordements et effets matériels ?** Valeurs et comportement conservés.

### Bloc 16 — Contrats des helpers et du dynarec

- **Les lectures, écritures et effets déclarés correspondent-ils au traitement réel ?** Aucun helper natif ni effet dynarec.

- **Des effets trop larges détruisent-ils inutilement les valeurs conservées ?** Aucune invalidation de valeurs.

- **Les continuations et sorties reprennent-elles au bon endroit, sans refaire un effet déjà appliqué ?** Aucune continuation.

- **Les changements de contexte provoquent-ils des sorties nécessaires ou artificielles ?** Aucun contexte natif.

- **Des replis interprétés subsistent-ils pour compenser une limite logicielle évitable ?** Aucun repli.

### Bloc 17 — Cycle de vie et ressources

- **Initialisation, reset, restauration et arrêt rétablissent-ils des états cohérents ?** La révision est fixée au constructeur et ne change pas au reset.

- **Les abonnements, handles, mappings et buffers sont-ils libérés exactement une fois ?** Aucune ressource détenue par l’énumération.

- **Des caches sont-ils vidés alors que leur contenu reste valide ?** Aucun cache.

- **Un reset partiel détruit-il inutilement des ressources coûteuses ?** Aucune destruction.

- **Une ancienne référence peut-elle survivre à une reconfiguration ?** Pas de référence mutable ni reconfiguration de cette valeur.

### Bloc 18 — Erreurs et diagnostics

- **Les exceptions sont-elles utilisées comme contrôle de flux fréquent ?** Le constructeur rejette les valeurs inconnues par ArgumentOutOfRangeException, uniquement à la construction.

- **Les erreurs sont-elles avalées, transformées en succès ou masquées par un repli ?** Aucun repli dans la puce ; Resolve rejette un identifiant de montage inconnu.

- **Les journaux construisent-ils des chaînes ou parcourent-ils des données dans le chemin courant ?** Aucun log dans ce fichier.

- **Les contrôles identiques sont-ils répétés à plusieurs couches sans changement intermédiaire ?** Le catalogue valide son identifiant ; le constructeur valide son propre domaine, deux entrées différentes.

- **Les validations nécessaires sont-elles placées au bon niveau ?** Oui : sélection dans SegaEmu, domaine des valeurs dans Mce.

### Bloc 19 — Cohérence après réorganisation

- **Tous les appelants, namespaces, références et projets suivent-ils les déplacements ?** Aucun déplacement nécessaire.

- **Les anciens chemins et doublons sont-ils effectivement retirés ?** Aucun ancien chemin.

- **Les contrats publics restent-ils cohérents et limités au nécessaire ?** Le contrat identifie les révisions sans inventer des différences comportementales non implémentées.

- **La documentation décrit-elle le fonctionnement conservé ?** Le rapport distingue identité de révision et spécialisation : aucun gain de performance revendiqué.

## Fichier : Interfaces/IMce.Bus.cs

### Bloc 1 — Responsabilité et emplacement

- **Le fichier représente-t-il une responsabilité clairement définie ?** Oui : raccordements du MCE vers les bus et périphériques de la machine.

- **Appartient-il à la machine, à une puce, à un module intégré ou à un service commun ?** Interface matérielle de la puce ; son implémentation Scd appartient à SegaEmu.

- **Contient-il des comportements propres à d’autres machines qui devraient être séparés ?** Les adresses des cartes et les instances CPU/CDC/PCM/CDD restent dans Scd.

- **Respecte-t-il les API publiques et le sens des dépendances ?** MCE ne référence pas les classes des autres puces ; le port de fader expose désormais une consigne, plus leur tableau.

### Bloc 2 — Utilité réelle

- **Le fichier et ses méthodes sont-ils effectivement utilisés ?** Tous les membres ont des consommateurs dans MCE ; Scd et le double MegaCdChipBus implémentent le contrat.

- **Existe-t-il une ancienne implémentation, un chemin abandonné ou une fonctionnalité dupliquée ?** Aucun membre sans consommateur trouvé.

- **Certains paramètres, champs, résultats ou calculs ne servent-ils plus ?** Le port WriteDriveFader(uint) transmet la commande brute ; le décodage du montage et la consigne CDD appartiennent à Scd.

- **Les variantes et conditions de compilation ont-elles encore un consommateur ?** Pas de condition de compilation ; le double de test a été raccordé sans exécution.

### Bloc 3 — Découpage et nommage

- **Le nom décrit-il précisément le contenu ?** Oui : IMceBus.

- **Les méthodes regroupées travaillent-elles sur la même responsabilité ?** Le contrat regroupe les lignes et accès externes nécessaires au MCE.

- **Certains fichiers fragmentent-ils artificiellement une seule opération ?** Le fichier ne fragmente pas une implémentation ; il sépare la puce de son raccordement.

- **Les namespaces, noms de types et visibilité correspondent-ils à leur propriétaire ?** Interface publique dans le namespace du propriétaire MCE.

- **Les fichiers sont-ils rangés dans les dossiers correspondant à leur responsabilité ?** Oui : Interfaces.

- **Les textes et valeurs en brut sont-ils isolés dans des ressources ou des constantes ?** Aucune chaîne ; aucun nouveau nombre dans l’interface.

- **Les traductions sont-elles existantes pour tous les textes visibles par l’utilisateur ainsi que pour les messages d’erreur et de log ?** Aucun texte utilisateur, log ou erreur.

### Bloc 4 — Parcours complet des appels

- **Qui appelle cette méthode, combien de fois et pour quelle quantité de travail ?** Registres, DMA et contrôle MCE appellent les ports lors des accès et transitions ; pas de compteur d’appels mesuré.

- **Traverse-t-on des wrappers, interfaces, delegates ou conversions successifs sans nécessité ?** Scd relaie vers les périphériques et propriétaires CPU ; l’interface évite leur possession par MCE.

- **Une opération est-elle envoyée au mauvais composant, puis reroutée ?** Le fader est envoyé à la machine ; celle-ci applique la valeur au CDD.

- **Plusieurs chemins réalisent-ils la même opération différemment ?** ReadMainBusByte/Word conservent les largeurs ; les synchronisations principale/secondaire ont des propriétaires distincts.

- **Les callbacks provoquent-ils des retours ou des appels réentrants inattendus ?** ResetSystem rappelle la réinitialisation MCE via scd_reset(0). Les attentes CPU traitent les demandes réciproques ; cette route ne ferme pas le worker.

### Bloc 5 — Méthodes et traitements

- **Les préconditions et effets sont-ils clairement identifiables ?** Noms et arguments identifient les lectures, écritures, synchronisations et commandes.

- **Plusieurs méthodes ne font-elles que transmettre les mêmes arguments ?** Les relais Scd sont le raccordement des composants, pas une seconde implémentation du traitement MCE.

- **Peut-on fusionner un enchaînement toujours exécuté ensemble ?** Les commandes DMA arrêt/reprise dépendent de la route active ; pas de fusion aveugle.

- **À l’inverse, un traitement fréquent embarque-t-il des cas rares qui devraient être isolés ?** La répartition entre propriétaires CPU n’est activée que lorsque le worker existe et que l’appelant est sur l’autre thread.

- **Les valeurs retournées évitent-elles de refaire une recherche ou un calcul ?** PeekCdcTransferWord retourne le mot du CDC ; AdvanceCdcTransferWord fait avancer son transfert ; les lectures de bus retournent directement leurs données.

### Bloc 6 — Boucles et progression

- **Chaque boucle produit-elle une progression utile ?** L’interface ne boucle pas ; les attentes du raccordement drainent les demandes réciproques avant d’attendre.

- **Recommence-t-elle un parcours déjà effectué ?** Les demandes sont retirées avec TryDequeue, sans scan de recherche.

- **Contient-elle des recherches imbriquées, scans complets ou recalculs évitables ?** Aucune recherche de nom de port ; appels typés.

- **Les bornes, sorties, reprises et compteurs sont-ils corrects ?** Les boucles de DMA sont dans MCE ; les files CPU utilisent Completed publié avec Volatile.

- **Une liste est-elle reparcourue pour retrouver une information déjà disponible ?** Pas de liste de ports parcourue à chaque accès.

### Bloc 7 — Fréquence et regroupement du travail

- **Le traitement est-il exécuté par instruction, accès mémoire, échantillon, ligne ou image ?** Par accès registre ou transfert DMA, et lors des transitions CPU/mémoire.

- **Cette granularité est-elle nécessaire ?** Les accès CDC/PCM ont des effets matériels ; leurs appels ne sont pas remplaçables par des lectures d’état arbitraires.

- **Peut-on préparer une fois puis traiter plusieurs éléments ?** CdcRam expose une fenêtre mémoire pour les transferts ; le DMA Word RAM la récupère une fois par transfert.

- **Les initialisations, acquisitions et validations stables peuvent-elles vivre pendant tout le lot ?** Les delegates de mapping sont conservés par Scd ; pas de construction dans l’interface.

- **Les frontières de lot préservent-elles les interactions matérielles attendues ?** Les synchronisations CPU restent aux accès qui peuvent affecter l’autre propriétaire.

### Bloc 8 — Calculs et états redondants

- **Recalcule-t-on une valeur dont les entrées n’ont pas changé ?** L’interface ne calcule aucun état dérivé.

- **Relit-on plusieurs fois les mêmes registres, propriétés ou configurations ?** Certains producteurs relisent les ports ; leur granularité dépend du traitement, sans cache ajouté à cette interface.

- **Maintient-on plusieurs copies d’une information sans nécessité ?** Les ports exposent les données du raccordement, sans copie miroir créée par le contrat.

- **Les recalculs et notifications sont-ils déclenchés uniquement par les changements pertinents ?** Les commandes de suspension/reprise vérifient la route DMA active avant de la modifier.

- **Les états dérivés sont-ils invalidés précisément ?** Le mapping change par commandes explicites ; aucun cache ajouté.

### Bloc 9 — Accès mémoire et bus

- **La RAM ordinaire emprunte-t-elle un chemin direct approprié ?** Les DMA accèdent à la fenêtre CDC et aux RAM du MCE sans protocole par octet imposé par l’interface.

- **Les accès aux registres matériels conservent-ils leurs effets ?** Read/WriteCdcRegister, PeekCdcTransferWord et AdvanceCdcTransferWord conservent leurs effets ; le handshake du latch reste dans MCE.

- **Les traductions d’adresse, masques, miroirs, alignements et tailles sont-ils corrects ?** Masque CDC fourni par le raccordement ; cartographie machine conservée dans Scd.

- **Les lectures ou écritures sont-elles répétées, fractionnées ou converties inutilement ?** Le port de fader n’impose plus de construction de vue ArrayPointer ni d’accès au tableau depuis MCE.

- **Les transferts contigus peuvent-ils utiliser les opérations par blocs existantes ?** Le contrat mémoire permet le transfert Word RAM par spans ; pas de transfert copié dans l’interface.

### Bloc 10 — Copies, conversions et allocations

- **Existe-t-il des copies de buffers ou d’état évitables ?** CdcRam est une vue Memory<byte>, pas une copie de la RAM CDC.

- **Les conversions de types, formats ou boutismes sont-elles répétées ?** Pas de conversion de boutisme dans l’interface ; effectuée par le DMA concerné.

- **Des tableaux, listes, delegates ou objets sont-ils créés dans les chemins fréquents ?** Le port de fader transmet un ushort. Le dispatch CPU multithread crée des demandes et closures ; le chemin mono appelle directement le propriétaire.

- **Les capacités et buffers sont-ils réutilisés correctement ?** Les mémoires et delegates de raccordement sont réutilisés ; les demandes CPU sont ponctuelles.

- **Un résultat peut-il être écrit directement dans sa destination finale ?** WriteDriveFader transmet la commande brute à Scd, qui écrit la consigne au même élément final du CDD.

### Bloc 11 — Caches et réutilisation

- **Les clés représentent-elles toutes les conditions nécessaires, sans variations artificielles ?** Pas de cache dans IMceBus.

- **Recherche-t-on les données ou traductions existantes avant de les reconstruire ?** Aucune reconstruction de données par ce fichier.

- **Des entrées identiques ou des régions recouvrantes dupliquent-elles le stockage ?** Aucun stockage propre à l’interface.

- **Les invalidations sont-elles trop larges ou trop fréquentes ?** Aucune invalidation globale.

- **Les évictions provoquent-elles un cycle de reconstruction du travail encore utile ?** Aucune éviction.

- **Les index correspondent-ils aux éléments réellement disponibles ?** Les membres appelés ont une implémentation Scd et une implémentation du double partagé.

### Bloc 12 — Files, FIFO et saturation

- **Capacités, occupation, producteurs et consommateurs sont-ils cohérents ?** Pas de FIFO dans le contrat. Les files de requêtes CPU de Scd sont distinctes et synchrones pour chaque demande.

- **Une saturation entraîne-t-elle une perte silencieuse, un écrasement ou une boucle ?** Les files CPU ne suppriment pas silencieusement les demandes ; chaque émetteur attend sa réponse.

- **Les données consommées sont-elles retirées exactement une fois ?** TryDequeue retire une demande ; Execute publie Completed dans finally.

- **Les données en attente conservent-elles leur ordre et leur durée de vie ?** Les demandes restent référencées par la file et l’émetteur pendant l’attente.

- **Les traitements reprennent-ils correctement après saturation, annulation ou interruption ?** Les exceptions d’une demande sont capturées puis relancées au demandeur ; aucun succès inventé.

### Bloc 13 — Temps émulé et ordonnancement

- **Les cycles sont-ils comptés une seule fois, sans oubli ni double débit ?** Les ports SubCycles et MainCycleInSubClock fournissent les horloges ; aucun débit ajouté par l’interface.

- **Les reliquats et dépassements sont-ils conservés correctement ?** Les conversions d’horloge restent dans Scd, pas dans ce contrat.

- **Recalcule-t-on inutilement les prochaines échéances ?** MainCycleInSubClock est calculé à la demande ; aucune échéance propre à l’interface.

- **Des barrières logicielles imposent-elles des sorties ou attentes évitables ?** Les attentes observées servent au changement de propriétaire CPU ; aucun verrou ajouté au port de fader.

- **Les événements sont-ils délivrés au bon moment et dans le bon ordre ?** SuspendProgramRamDma/WordRamDma mettent à jour le transfert avant suspension ; ResumeMceDma conserve la référence de la route.

- **La taille d’un bloc est-elle artificiellement confondue avec un quantum indivisible ?** Aucun quantum imposé par IMceBus.

### Bloc 14 — Synchronisation et propriété

- **Chaque état mutable appartient-il à la bonne instance ?** Le bus est fourni à chaque Mce ; les ressources raccordées restent celles de sa machine.

- **Les puces restent-elles sur le thread machine dans le mode retenu ?** La machine choisit le worker ; les ports CPU dispatchent vers le propriétaire si nécessaire.

- **Y a-t-il des verrous, opérations atomiques ou attentes inutiles sur des données exclusivement locales ?** Pas de verrou dans l’interface ; les synchronisations sont dans la route multithread.

- **Des ressources sont-elles acquises et libérées à répétition sans changement de propriétaire ?** Aucun handle acquis par MCE pour appeler ces ports.

- **Les échanges entre threads ont-ils une publication et une consommation clairement définies ?** La route publie Completed avec Volatile, utilise des files ConcurrentQueue et transmet les erreurs au demandeur.

### Bloc 15 — Dépendances et possibilités de traitement groupé

- **Quelles opérations dépendent réellement du résultat précédent ?** La suspension DMA doit suivre sa mise à jour ; les changements de mapping doivent précéder les accès suivants.

- **Quelles opérations indépendantes sont inutilement sérialisées ?** Pas de nouveau parallélisme dans le contrat.

- **Peut-on regrouper ou vectoriser certains calculs sans changer leurs résultats ?** WriteDriveFader transmet une seule commande ; aucun calcul SIMD à introduire ici.

- **Peut-on différer une publication jusqu’à sa consommation effective ?** Les lectures CDC et les commandes CPU ne doivent pas être différées au-delà de leur observation.

- **Les changements préservent-ils les arrondis, saturations, débordements et effets matériels ?** Formules et conversions ushort des trois consignes conservées exactement.

### Bloc 16 — Contrats des helpers et du dynarec

- **Les lectures, écritures et effets déclarés correspondent-ils au traitement réel ?** Les opérations conservent leurs effets de lecture/écriture et de synchronisation ; aucun contrat d’effet natif ajouté.

- **Des effets trop larges détruisent-ils inutilement les valeurs conservées ?** Pas d’invalidation dynarec déclarée ici.

- **Les continuations et sorties reprennent-elles au bon endroit, sans refaire un effet déjà appliqué ?** Aucune continuation native dans cette interface.

- **Les changements de contexte provoquent-ils des sorties nécessaires ou artificielles ?** Les opérations CPU sont exécutées sur leur propriétaire ; pas de changement de contexte créé par le fader.

- **Des replis interprétés subsistent-ils pour compenser une limite logicielle évitable ?** Pas de repli interprété dans le contrat.

### Bloc 17 — Cycle de vie et ressources

- **Initialisation, reset, restauration et arrêt rétablissent-ils des états cohérents ?** Le reset via bus appelle scd_reset(0), puis les resets des périphériques et du MCE ; il ne ferme pas le worker en pleine exécution.

- **Les abonnements, handles, mappings et buffers sont-ils libérés exactement une fois ?** L’interface ne possède pas ses ressources ; Scd ferme le worker et les événements dans sa route de fermeture.

- **Des caches sont-ils vidés alors que leur contenu reste valide ?** Pas de cache vidé par WriteDriveFader.

- **Un reset partiel détruit-il inutilement des ressources coûteuses ?** Pas de ressource détruite par la nouvelle commande.

- **Une ancienne référence peut-elle survivre à une reconfiguration ?** La référence de bus est readonly dans Mce ; aucun bus emprunté détruit par la puce.

### Bloc 18 — Erreurs et diagnostics

- **Les exceptions sont-elles utilisées comme contrôle de flux fréquent ?** Les demandes CPU ne se servent pas des exceptions pour la réussite courante.

- **Les erreurs sont-elles avalées, transformées en succès ou masquées par un repli ?** Les erreurs capturées par CpuOwnerRequest sont relancées via ExceptionDispatchInfo.

- **Les journaux construisent-ils des chaînes ou parcourent-ils des données dans le chemin courant ?** Aucune chaîne créée par le port de fader ou les déclarations de l’interface.

- **Les contrôles identiques sont-ils répétés à plusieurs couches sans changement intermédiaire ?** Pas de nouvelle validation répétée.

- **Les validations nécessaires sont-elles placées au bon niveau ?** Les contrôles de propriétaire restent dans Scd ; l’interface n’invente pas de validation de machine.

### Bloc 19 — Cohérence après réorganisation

- **Tous les appelants, namespaces, références et projets suivent-ils les déplacements ?** Interface, port word, Scd et le double de test suivent WriteDriveFader(uint). Le port byte rejoint ce port word.

- **Les anciens chemins et doublons sont-ils effectivement retirés ?** L’ancien membre IMceBus.DriveFader est retiré ; le tableau du double reste un moyen d’observation propre au test.

- **Les contrats publics restent-ils cohérents et limités au nécessaire ?** Le fader est limité à la consigne ; CdcDataAddress et CdcRam restent les ports DMA existants, sans accès à une instance concrète CDC depuis MCE.

- **La documentation décrit-elle le fonctionnement conservé ?** Les changements et les allocations conditionnelles du dispatch CPU sont décrits ; aucun benchmark ni test exécuté.

## Fichier : Services/Mce.cs

### Bloc 1 — Responsabilité et emplacement

- **Le fichier représente-t-il une responsabilité clairement définie ?** Oui : construction de Mce et relais privés vers son bus.

- **Appartient-il à la machine, à une puce, à un module intégré ou à un service commun ?** Service de la puce MCE.

- **Contient-il des comportements propres à d’autres machines qui devraient être séparés ?** Aucune instance de machine ou d’autre puce dans le fichier.

- **Respecte-t-il les API publiques et le sens des dépendances ?** Le constructeur reçoit IMceBus ; les relais utilisent ce contrat.

### Bloc 2 — Utilité réelle

- **Le fichier et ses méthodes sont-ils effectivement utilisés ?** Le constructeur est appelé par Scd et le double de test ; les relais ont des consommateurs dans MCE.

- **Existe-t-il une ancienne implémentation, un chemin abandonné ou une fonctionnalité dupliquée ?** Pas de constructeur concurrent ni ancien chemin.

- **Certains paramètres, champs, résultats ou calculs ne servent-ils plus ?** Tous les champs et relais ont des lecteurs ; Revision sert à conserver l’identité, sans branche spécifique de traitement.

- **Les variantes et conditions de compilation ont-elles encore un consommateur ?** Les trois révisions sont acceptées ; aucune directive conditionnelle.

### Bloc 3 — Découpage et nommage

- **Le nom décrit-il précisément le contenu ?** Oui : point de construction du type Mce.

- **Les méthodes regroupées travaillent-elles sur la même responsabilité ?** Construction et raccourcis d’accès au bus ; les déclarations de champs ont été déplacées dans State.

- **Certains fichiers fragmentent-ils artificiellement une seule opération ?** Aucune opération supplémentaire extraite.

- **Les namespaces, noms de types et visibilité correspondent-ils à leur propriétaire ?** Public sealed partial Mce est le propriétaire ; les relais de bus restent privés.

- **Les fichiers sont-ils rangés dans les dossiers correspondant à leur responsabilité ?** Les trois références readonly sont désormais dans State/Mce.State.cs ; le constructeur reste dans Services.

- **Les textes et valeurs en brut sont-ils isolés dans des ressources ou des constantes ?** Pas de texte utilisateur ; les noms de révisions sont des membres enum.

- **Les traductions sont-elles existantes pour tous les textes visibles par l’utilisateur ainsi que pour les messages d’erreur et de log ?** Aucun nouveau texte ; ArgumentOutOfRangeException utilise seulement nameof(revision).

### Bloc 4 — Parcours complet des appels

- **Qui appelle cette méthode, combien de fois et pour quelle quantité de travail ?** Scd construit le MCE ; les méthodes de DMA, registres et interruptions utilisent ses relais.

- **Traverse-t-on des wrappers, interfaces, delegates ou conversions successifs sans nécessité ?** Les propriétés transmettent directement IMceBus ; pas de recherche ou de conversion objet.

- **Une opération est-elle envoyée au mauvais composant, puis reroutée ?** Non : le bus est l’interface de raccordement de la puce.

- **Plusieurs chemins réalisent-ils la même opération différemment ?** CdcRam est utilisé par le DMA programme, la vue Span par le DMA Word RAM ; ce ne sont pas deux banques CDC.

- **Les callbacks provoquent-ils des retours ou des appels réentrants inattendus ?** Le constructeur n’appelle aucun callback du bus.

### Bloc 5 — Méthodes et traitements

- **Les préconditions et effets sont-ils clairement identifiables ?** Révision valide requise ; construction des vues puis du contexte graphique lié à la RAM 2M.

- **Plusieurs méthodes ne font-elles que transmettre les mêmes arguments ?** Les relais CdcDataAddress, CdcRam, SubCycles, SubStopped et UpdateSubIrq restent privés au type partiel.

- **Peut-on fusionner un enchaînement toujours exécuté ensemble ?** Le constructeur construit une seule fois les deux vues puis leur BytePageMap.

- **À l’inverse, un traitement fréquent embarque-t-il des cas rares qui devraient être isolés ?** La validation de révision se fait au constructeur, pas dans les accès fréquents.

- **Les valeurs retournées évitent-elles de refaire une recherche ou un calcul ?** La référence CDC permet l’avancement de son adresse ; aucune recherche refaite par le constructeur.

### Bloc 6 — Boucles et progression

- **Chaque boucle produit-elle une progression utile ?** Aucune boucle.

- **Recommence-t-elle un parcours déjà effectué ?** Pas de parcours.

- **Contient-elle des recherches imbriquées, scans complets ou recalculs évitables ?** Pas de recherche imbriquée.

- **Les bornes, sorties, reprises et compteurs sont-ils corrects ?** Les deux vues de Word RAM couvrent chacune WordRamBankSize dans le tableau WordRamSize.

- **Une liste est-elle reparcourue pour retrouver une information déjà disponible ?** Aucune liste parcourue.

### Bloc 7 — Fréquence et regroupement du travail

- **Le traitement est-il exécuté par instruction, accès mémoire, échantillon, ligne ou image ?** Construction une fois par instance ; relais utilisés aux opérations de leurs consommateurs.

- **Cette granularité est-elle nécessaire ?** Les vues et le contexte sont déjà conservés durant la vie de la puce.

- **Peut-on préparer une fois puis traiter plusieurs éléments ?** Les vues 1M sont préparées une fois pour tous les accès suivants.

- **Les initialisations, acquisitions et validations stables peuvent-elles vivre pendant tout le lot ?** Oui : construction hors des transferts.

- **Les frontières de lot préservent-elles les interactions matérielles attendues ?** Aucune frontière temporelle modifiée.

### Bloc 8 — Calculs et états redondants

- **Recalcule-t-on une valeur dont les entrées n’ont pas changé ?** Pas de recalcul des vues à chaque accès.

- **Relit-on plusieurs fois les mêmes registres, propriétés ou configurations ?** Les relais relisent l’état fourni par le bus ; aucun cache d’horloge périmé ajouté.

- **Maintient-on plusieurs copies d’une information sans nécessité ?** BytePageMap référence le même tableau Memory<byte>[] que WordRam ; pas de deuxième copie des banques.

- **Les recalculs et notifications sont-ils déclenchés uniquement par les changements pertinents ?** Aucune notification émise par le constructeur.

- **Les états dérivés sont-ils invalidés précisément ?** Aucun cache dérivé dans ce fichier.

### Bloc 9 — Accès mémoire et bus

- **La RAM ordinaire emprunte-t-elle un chemin direct approprié ?** Les vues pointent sur les tableaux RAM de la puce.

- **Les accès aux registres matériels conservent-ils leurs effets ?** Les appels au bus conservent leurs effets.

- **Les traductions d’adresse, masques, miroirs, alignements et tailles sont-ils corrects ?** Deux vues de 128 Kio dans le tableau 256 Kio ; contexte graphique sur la représentation 2M.

- **Les lectures ou écritures sont-elles répétées, fractionnées ou converties inutilement ?** Le relais CdcRam construit une vue ref struct ; pas de copie des octets.

- **Les transferts contigus peuvent-ils utiliser les opérations par blocs existantes ?** Aucun transfert effectué au constructeur.

### Bloc 10 — Copies, conversions et allocations

- **Existe-t-il des copies de buffers ou d’état évitables ?** AsMemory crée des vues, sans recopier la RAM.

- **Les conversions de types, formats ou boutismes sont-elles répétées ?** CdcRam construit un ArrayPointer<byte> ref struct, sans conversion de boutisme.

- **Des tableaux, listes, delegates ou objets sont-ils créés dans les chemins fréquents ?** Un tableau de deux vues, un BytePageMap et un état graphique créés à la construction ; pas par accès.

- **Les capacités et buffers sont-ils réutilisés correctement ?** Ils sont conservés dans les champs readonly.

- **Un résultat peut-il être écrit directement dans sa destination finale ?** Le contexte graphique reçoit la RAM finale, sans buffer intermédiaire.

### Bloc 11 — Caches et réutilisation

- **Les clés représentent-elles toutes les conditions nécessaires, sans variations artificielles ?** Pas de clé de cache.

- **Recherche-t-on les données ou traductions existantes avant de les reconstruire ?** Les vues sont réutilisées.

- **Des entrées identiques ou des régions recouvrantes dupliquent-elles le stockage ?** Aucun doublon de stockage dans BytePageMap, qui conserve le tableau fourni.

- **Les invalidations sont-elles trop larges ou trop fréquentes ?** Aucune invalidation.

- **Les évictions provoquent-elles un cycle de reconstruction du travail encore utile ?** Aucune éviction.

- **Les index correspondent-ils aux éléments réellement disponibles ?** Les deux index de banque correspondent aux deux vues.

### Bloc 12 — Files, FIFO et saturation

- **Capacités, occupation, producteurs et consommateurs sont-ils cohérents ?** Aucune file.

- **Une saturation entraîne-t-elle une perte silencieuse, un écrasement ou une boucle ?** Aucune saturation.

- **Les données consommées sont-elles retirées exactement une fois ?** Aucune consommation différée.

- **Les données en attente conservent-elles leur ordre et leur durée de vie ?** Le bus et les vues restent référencés par Mce.

- **Les traitements reprennent-ils correctement après saturation, annulation ou interruption ?** Aucune reprise de file.

### Bloc 13 — Temps émulé et ordonnancement

- **Les cycles sont-ils comptés une seule fois, sans oubli ni double débit ?** Les relais SubCycles transmettent les cycles sans les incrémenter.

- **Les reliquats et dépassements sont-ils conservés correctement ?** Aucun reliquat calculé ici.

- **Recalcule-t-on inutilement les prochaines échéances ?** Aucune échéance calculée ici.

- **Des barrières logicielles imposent-elles des sorties ou attentes évitables ?** Aucun verrou ou attente dans le constructeur.

- **Les événements sont-ils délivrés au bon moment et dans le bon ordre ?** Aucun événement émis au constructeur.

- **La taille d’un bloc est-elle artificiellement confondue avec un quantum indivisible ?** Aucun quantum.

### Bloc 14 — Synchronisation et propriété

- **Chaque état mutable appartient-il à la bonne instance ?** Chaque Mce possède ses propres tableaux, vues et état graphique ; le bus est emprunté à la machine.

- **Les puces restent-elles sur le thread machine dans le mode retenu ?** Le constructeur ne choisit ni ne crée de thread.

- **Y a-t-il des verrous, opérations atomiques ou attentes inutiles sur des données exclusivement locales ?** Aucune synchronisation ajoutée.

- **Des ressources sont-elles acquises et libérées à répétition sans changement de propriétaire ?** Pas d’acquisition répétée de ressource.

- **Les échanges entre threads ont-ils une publication et une consommation clairement définies ?** Les relais s’appuient sur les règles de propriétaire du bus examinées dans IMceBus.

### Bloc 15 — Dépendances et possibilités de traitement groupé

- **Quelles opérations dépendent réellement du résultat précédent ?** Les tableaux sont initialisés avant la construction des vues ; les vues précèdent BytePageMap.

- **Quelles opérations indépendantes sont inutilement sérialisées ?** Aucune opération parallèle à introduire pendant la construction.

- **Peut-on regrouper ou vectoriser certains calculs sans changer leurs résultats ?** Aucun calcul à vectoriser.

- **Peut-on différer une publication jusqu’à sa consommation effective ?** L’instance doit être construite avant publication par la machine.

- **Les changements préservent-ils les arrondis, saturations, débordements et effets matériels ?** Seules les déclarations de trois champs ont changé de fichier ; les affectations restent au même endroit.

### Bloc 16 — Contrats des helpers et du dynarec

- **Les lectures, écritures et effets déclarés correspondent-ils au traitement réel ?** Les relais ne déclarent aucun effet natif artificiel.

- **Des effets trop larges détruisent-ils inutilement les valeurs conservées ?** Pas d’invalidation dynarec.

- **Les continuations et sorties reprennent-elles au bon endroit, sans refaire un effet déjà appliqué ?** Pas de continuation.

- **Les changements de contexte provoquent-ils des sorties nécessaires ou artificielles ?** Pas de contexte natif construit ici.

- **Des replis interprétés subsistent-ils pour compenser une limite logicielle évitable ?** Pas de repli interprété.

### Bloc 17 — Cycle de vie et ressources

- **Initialisation, reset, restauration et arrêt rétablissent-ils des états cohérents ?** Le constructeur crée l’état ; Initialize et Reset restent des opérations distinctes.

- **Les abonnements, handles, mappings et buffers sont-ils libérés exactement une fois ?** Aucun handle, thread ou ressource empruntée libéré par ce fichier.

- **Des caches sont-ils vidés alors que leur contenu reste valide ?** Aucun cache vidé.

- **Un reset partiel détruit-il inutilement des ressources coûteuses ?** Aucune destruction au constructeur.

- **Une ancienne référence peut-elle survivre à une reconfiguration ?** Le bus readonly ne change pas ; les vues gardent les tableaux de leur instance.

### Bloc 18 — Erreurs et diagnostics

- **Les exceptions sont-elles utilisées comme contrôle de flux fréquent ?** ArgumentOutOfRangeException n’est utilisée qu’à la construction pour une révision hors domaine.

- **Les erreurs sont-elles avalées, transformées en succès ou masquées par un repli ?** Aucune erreur avalée.

- **Les journaux construisent-ils des chaînes ou parcourent-ils des données dans le chemin courant ?** Aucun log.

- **Les contrôles identiques sont-ils répétés à plusieurs couches sans changement intermédiaire ?** La validation du domaine au constructeur n’est pas répétée dans les relais.

- **Les validations nécessaires sont-elles placées au bon niveau ?** Les contrôles de sélection utilisateur restent dans SegaEmu ; le constructeur contrôle son argument de révision.

### Bloc 19 — Cohérence après réorganisation

- **Tous les appelants, namespaces, références et projets suivent-ils les déplacements ?** Les champs restent dans le même type partiel et le même namespace ; import Common.Memory ajouté à State.

- **Les anciens chemins et doublons sont-ils effectivement retirés ?** Les trois déclarations ont été retirées de Services/Mce.cs.

- **Les contrats publics restent-ils cohérents et limités au nécessaire ?** Aucun changement de signature publique.

- **La documentation décrit-elle le fonctionnement conservé ?** Le rapport consigne un rangement de champs, sans annoncer un gain d’exécution.

## Fichier : Services/Control/Mce.Control.Initialize.cs

### Bloc 1 — Responsabilité et emplacement

- **Le fichier représente-t-il une responsabilité clairement définie ?** Oui : initialisation du contexte graphique et, par une méthode distincte, des trois tableaux RAM.

- **Appartient-il à la machine, à une puce, à un module intégré ou à un service commun ?** Service interne à la puce MCE, exposé par Initialize.

- **Contient-il des comportements propres à d’autres machines qui devraient être séparés ?** Pas de comportement de machine.

- **Respecte-t-il les API publiques et le sens des dépendances ?** Méthode publique de la puce ; aucun accès à une autre puce.

### Bloc 2 — Utilité réelle

- **Le fichier et ses méthodes sont-ils effectivement utilisés ?** Scd.Operations appelle Initialize dans scd_init ; les tests existants de contexte/DMA l’appellent aussi.

- **Existe-t-il une ancienne implémentation, un chemin abandonné ou une fonctionnalité dupliquée ?** Le relais privé ClearState a été supprimé ; son corps est maintenant dans Initialize.

- **Certains paramètres, champs, résultats ou calculs ne servent-ils plus ?** Les neuf affectations initialisent les neuf valeurs sauvegardées.

- **Les variantes et conditions de compilation ont-elles encore un consommateur ?** Aucune variante conditionnelle.

### Bloc 3 — Découpage et nommage

- **Le nom décrit-il précisément le contenu ?** Oui : Mce.Control.Initialize.cs.

- **Les méthodes regroupées travaillent-elles sur la même responsabilité ?** Initialize remet les neuf valeurs graphiques à zéro ; InitializeMemory efface les trois tableaux RAM. Deux API distinctes pour préserver les usages sans effacement.

- **Certains fichiers fragmentent-ils artificiellement une seule opération ?** Correction : suppression de la séparation artificielle Initialize/ClearState entre deux fichiers.

- **Les namespaces, noms de types et visibilité correspondent-ils à leur propriétaire ?** Mce public partiel, namespace MCE inchangé.

- **Les fichiers sont-ils rangés dans les dossiers correspondant à leur responsabilité ?** Les deux initialisations sont dans Control/Initialize ; Registers ne contient plus l’effacement RAM et Reset ne contient plus l’initialisation graphique complète.

- **Les textes et valeurs en brut sont-ils isolés dans des ressources ou des constantes ?** Les zéros sont les valeurs par défaut de cet état ; aucune chaîne brute.

- **Les traductions sont-elles existantes pour tous les textes visibles par l’utilisateur ainsi que pour les messages d’erreur et de log ?** Aucun texte visible.

### Bloc 4 — Parcours complet des appels

- **Qui appelle cette méthode, combien de fois et pour quelle quantité de travail ?** Scd appelle Initialize lors de l’initialisation du composant ; les tests existants l’appellent explicitement.

- **Traverse-t-on des wrappers, interfaces, delegates ou conversions successifs sans nécessité ?** Le relais ClearState a été retiré ; aucun autre wrapper dans cette opération.

- **Une opération est-elle envoyée au mauvais composant, puis reroutée ?** Aucun appel extérieur.

- **Plusieurs chemins réalisent-ils la même opération différemment ?** Le constructeur crée l’état zéro ; Initialize permet de le remettre à zéro après utilisation.

- **Les callbacks provoquent-ils des retours ou des appels réentrants inattendus ?** Aucun callback.

### Bloc 5 — Méthodes et traitements

- **Les préconditions et effets sont-ils clairement identifiables ?** Effet : remettre à zéro le contexte graphique sans vider RAM ni registres généraux.

- **Plusieurs méthodes ne font-elles que transmettre les mêmes arguments ?** Le relais sans autre consommateur a été supprimé.

- **Peut-on fusionner un enchaînement toujours exécuté ensemble ?** Corps de ClearState fusionné dans Initialize.

- **À l’inverse, un traitement fréquent embarque-t-il des cas rares qui devraient être isolés ?** Aucun cas rare dans cette méthode.

- **Les valeurs retournées évitent-elles de refaire une recherche ou un calcul ?** Retour void ; aucune recherche.

### Bloc 6 — Boucles et progression

- **Chaque boucle produit-elle une progression utile ?** Pas de boucle.

- **Recommence-t-elle un parcours déjà effectué ?** Pas de parcours.

- **Contient-elle des recherches imbriquées, scans complets ou recalculs évitables ?** Pas de recherche.

- **Les bornes, sorties, reprises et compteurs sont-ils corrects ?** Neuf affectations fixes.

- **Une liste est-elle reparcourue pour retrouver une information déjà disponible ?** Pas de liste.

### Bloc 7 — Fréquence et regroupement du travail

- **Le traitement est-il exécuté par instruction, accès mémoire, échantillon, ligne ou image ?** À l’initialisation, pas par pixel ou instruction.

- **Cette granularité est-elle nécessaire ?** Oui.

- **Peut-on préparer une fois puis traiter plusieurs éléments ?** Affectations directes ; pas de lot à préparer.

- **Les initialisations, acquisitions et validations stables peuvent-elles vivre pendant tout le lot ?** Aucun coût d’acquisition.

- **Les frontières de lot préservent-elles les interactions matérielles attendues ?** Aucune interaction extérieure pendant la remise à zéro.

### Bloc 8 — Calculs et états redondants

- **Recalcule-t-on une valeur dont les entrées n’ont pas changé ?** Les zéros ne nécessitent aucun calcul.

- **Relit-on plusieurs fois les mêmes registres, propriétés ou configurations ?** Aucune lecture de configuration.

- **Maintient-on plusieurs copies d’une information sans nécessité ?** Aucun second état graphique créé.

- **Les recalculs et notifications sont-ils déclenchés uniquement par les changements pertinents ?** Pas de notification.

- **Les états dérivés sont-ils invalidés précisément ?** Les deux offsets sont remis à zéro ; les vues seront recalculées depuis ces valeurs.

### Bloc 9 — Accès mémoire et bus

- **La RAM ordinaire emprunte-t-elle un chemin direct approprié ?** Ne vide pas la RAM ; seule sa configuration graphique est remise à zéro.

- **Les accès aux registres matériels conservent-ils leurs effets ?** Ne modifie pas les registres de contrôle ; la machine utilise leurs points d’entrée séparés.

- **Les traductions d’adresse, masques, miroirs, alignements et tailles sont-ils corrects ?** Aucun accès adressé.

- **Les lectures ou écritures sont-elles répétées, fractionnées ou converties inutilement ?** Aucune lecture/écriture des octets RAM.

- **Les transferts contigus peuvent-ils utiliser les opérations par blocs existantes ?** Aucun transfert.

### Bloc 10 — Copies, conversions et allocations

- **Existe-t-il des copies de buffers ou d’état évitables ?** Aucune copie.

- **Les conversions de types, formats ou boutismes sont-elles répétées ?** Aucune conversion.

- **Des tableaux, listes, delegates ou objets sont-ils créés dans les chemins fréquents ?** Aucune allocation.

- **Les capacités et buffers sont-ils réutilisés correctement ?** Le même état graphique et sa RAM sont conservés.

- **Un résultat peut-il être écrit directement dans sa destination finale ?** Écrit directement dans les champs finaux.

### Bloc 11 — Caches et réutilisation

- **Les clés représentent-elles toutes les conditions nécessaires, sans variations artificielles ?** Aucun cache.

- **Recherche-t-on les données ou traductions existantes avant de les reconstruire ?** Pas de reconstruction de table.

- **Des entrées identiques ou des régions recouvrantes dupliquent-elles le stockage ?** Pas de stockage dupliqué.

- **Les invalidations sont-elles trop larges ou trop fréquentes ?** Aucune table invalidée.

- **Les évictions provoquent-elles un cycle de reconstruction du travail encore utile ?** Pas d’éviction.

- **Les index correspondent-ils aux éléments réellement disponibles ?** Aucun index calculé.

### Bloc 12 — Files, FIFO et saturation

- **Capacités, occupation, producteurs et consommateurs sont-ils cohérents ?** Pas de file.

- **Une saturation entraîne-t-elle une perte silencieuse, un écrasement ou une boucle ?** Pas de saturation.

- **Les données consommées sont-elles retirées exactement une fois ?** Pas de consommation.

- **Les données en attente conservent-elles leur ordre et leur durée de vie ?** Pas de données en attente.

- **Les traitements reprennent-ils correctement après saturation, annulation ou interruption ?** Pas de reprise.

### Bloc 13 — Temps émulé et ordonnancement

- **Les cycles sont-ils comptés une seule fois, sans oubli ni double débit ?** Cycles et CyclesPerLine remis à zéro ; aucune avance de temps.

- **Les reliquats et dépassements sont-ils conservés correctement ?** Pas de reliquat conservé par cette initialisation complète du contexte graphique.

- **Recalcule-t-on inutilement les prochaines échéances ?** Aucune échéance calculée.

- **Des barrières logicielles imposent-elles des sorties ou attentes évitables ?** Aucune attente.

- **Les événements sont-ils délivrés au bon moment et dans le bon ordre ?** Aucun événement émis.

- **La taille d’un bloc est-elle artificiellement confondue avec un quantum indivisible ?** Aucun quantum.

### Bloc 14 — Synchronisation et propriété

- **Chaque état mutable appartient-il à la bonne instance ?** État de l’instance appelée.

- **Les puces restent-elles sur le thread machine dans le mode retenu ?** Aucun choix de thread.

- **Y a-t-il des verrous, opérations atomiques ou attentes inutiles sur des données exclusivement locales ?** Aucune synchronisation.

- **Des ressources sont-elles acquises et libérées à répétition sans changement de propriétaire ?** Aucune ressource acquise.

- **Les échanges entre threads ont-ils une publication et une consommation clairement définies ?** Appel de contrôle direct ; pas de publication interthread dans la méthode.

### Bloc 15 — Dépendances et possibilités de traitement groupé

- **Quelles opérations dépendent réellement du résultat précédent ?** Les neuf écritures sont indépendantes mais constituent une initialisation unique.

- **Quelles opérations indépendantes sont inutilement sérialisées ?** Aucune opération externe sérialisée.

- **Peut-on regrouper ou vectoriser certains calculs sans changer leurs résultats ?** Aucun besoin de SIMD pour neuf champs de types et tailles différents.

- **Peut-on différer une publication jusqu’à sa consommation effective ?** Aucune publication intermédiaire.

- **Les changements préservent-ils les arrondis, saturations, débordements et effets matériels ?** Même ordre et mêmes valeurs que l’ancien ClearState.

### Bloc 16 — Contrats des helpers et du dynarec

- **Les lectures, écritures et effets déclarés correspondent-ils au traitement réel ?** Pas d’effet natif déclaré.

- **Des effets trop larges détruisent-ils inutilement les valeurs conservées ?** Pas d’invalidation dynarec.

- **Les continuations et sorties reprennent-elles au bon endroit, sans refaire un effet déjà appliqué ?** Pas de continuation.

- **Les changements de contexte provoquent-ils des sorties nécessaires ou artificielles ?** Pas de contexte natif.

- **Des replis interprétés subsistent-ils pour compenser une limite logicielle évitable ?** Pas de repli.

### Bloc 17 — Cycle de vie et ressources

- **Initialisation, reset, restauration et arrêt rétablissent-ils des états cohérents ?** Initialise tout le contexte graphique ; Reset garde sa sémantique plus restreinte.

- **Les abonnements, handles, mappings et buffers sont-ils libérés exactement une fois ?** Aucun handle ou abonnement.

- **Des caches sont-ils vidés alors que leur contenu reste valide ?** Tables conservées.

- **Un reset partiel détruit-il inutilement des ressources coûteuses ?** Pas de destruction ni de nouveau tableau.

- **Une ancienne référence peut-elle survivre à une reconfiguration ?** Les offsets sont remis à zéro, la référence RAM demeure celle de l’instance.

### Bloc 18 — Erreurs et diagnostics

- **Les exceptions sont-elles utilisées comme contrôle de flux fréquent ?** Aucune exception explicite.

- **Les erreurs sont-elles avalées, transformées en succès ou masquées par un repli ?** Aucune erreur masquée.

- **Les journaux construisent-ils des chaînes ou parcourent-ils des données dans le chemin courant ?** Aucun log.

- **Les contrôles identiques sont-ils répétés à plusieurs couches sans changement intermédiaire ?** Aucun contrôle répété.

- **Les validations nécessaires sont-elles placées au bon niveau ?** Pas d’entrée externe à valider.

### Bloc 19 — Cohérence après réorganisation

- **Tous les appelants, namespaces, références et projets suivent-ils les déplacements ?** Signature publique conservée ; ClearState n’avait que ce consommateur.

- **Les anciens chemins et doublons sont-ils effectivement retirés ?** Ancienne méthode retirée de Mce.Control.Reset.cs.

- **Les contrats publics restent-ils cohérents et limités au nécessaire ?** Initialize garde exactement son effet précédent.

- **La documentation décrit-elle le fonctionnement conservé ?** Rapport mis à jour ; aucune mesure de vitesse ou validation exécutée.

## Fichier : Services/Control/Mce.Control.Registers.cs

### Bloc 1 — Responsabilité et emplacement

- **Le fichier représente-t-il une responsabilité clairement définie ?** Oui après déplacement : remise à zéro et valeurs initiales des registres du MCE.

- **Appartient-il à la machine, à une puce, à un module intégré ou à un service commun ?** Service de contrôle de la puce.

- **Contient-il des comportements propres à d’autres machines qui devraient être séparés ?** Aucun accès aux instances des autres périphériques.

- **Respecte-t-il les API publiques et le sens des dépendances ?** La machine utilise les méthodes publiques ; aucun callback dans ce fichier.

### Bloc 2 — Utilité réelle

- **Le fichier et ses méthodes sont-ils effectivement utilisés ?** Les quatre méthodes sont appelées par scd_reset ; InitializeMemory a été déplacée sans suppression d’API.

- **Existe-t-il une ancienne implémentation, un chemin abandonné ou une fonctionnalité dupliquée ?** Pas de méthode de reset abandonnée.

- **Certains paramètres, champs, résultats ou calculs ne servent-ils plus ?** currentCycle initialise Stopwatch ; les constantes et champs écrits sont utilisés.

- **Les variantes et conditions de compilation ont-elles encore un consommateur ?** Aucune condition de compilation.

### Bloc 3 — Découpage et nommage

- **Le nom décrit-il précisément le contenu ?** Après correction, oui : le fichier ne contient plus l’effacement des RAM.

- **Les méthodes regroupées travaillent-elles sur la même responsabilité ?** Les quatre méthodes traitent les registres et leurs compteurs associés.

- **Certains fichiers fragmentent-ils artificiellement une seule opération ?** Les étapes ont des usages distincts : reset complet ou secondaire puis périphériques.

- **Les namespaces, noms de types et visibilité correspondent-ils à leur propriétaire ?** Même type Mce ; méthodes publiques nécessaires au reset orchestré par la machine.

- **Les fichiers sont-ils rangés dans les dossiers correspondant à leur responsabilité ?** Dans Services/Control ; InitializeMemory est désormais dans Initialize.

- **Les textes et valeurs en brut sont-ils isolés dans des ressources ou des constantes ?** Indices et valeurs de démarrage utilisent les constantes privées existantes ; zéro signifie remise à zéro.

- **Les traductions sont-elles existantes pour tous les textes visibles par l’utilisateur ainsi que pour les messages d’erreur et de log ?** Pas de texte visible.

### Bloc 4 — Parcours complet des appels

- **Qui appelle cette méthode, combien de fois et pour quelle quantité de travail ?** scd_reset appelle ClearHardwareRegisters/ResetMemoryControl en hard, ResetSubRegisters en soft, puis ResetPeripheralRegisters dans les deux cas.

- **Traverse-t-on des wrappers, interfaces, delegates ou conversions successifs sans nécessité ?** Appels directs depuis la machine ; pas de delegate construit.

- **Une opération est-elle envoyée au mauvais composant, puis reroutée ?** La puce réinitialise ses propres registres.

- **Plusieurs chemins réalisent-ils la même opération différemment ?** Les routes hard/soft sont différentes volontairement ; les périphériques communs sont remis à zéro ensuite.

- **Les callbacks provoquent-ils des retours ou des appels réentrants inattendus ?** Aucun rappel extérieur.

### Bloc 5 — Méthodes et traitements

- **Les préconditions et effets sont-ils clairement identifiables ?** ClearHardwareRegisters vide tout le tableau ; ResetMemoryControl rétablit deux mots ; ResetSubRegisters efface le sous-ensemble ; ResetPeripheralRegisters rétablit ses valeurs et compteurs.

- **Plusieurs méthodes ne font-elles que transmettre les mêmes arguments ?** Pas de relais sans traitement.

- **Peut-on fusionner un enchaînement toujours exécuté ensemble ?** Fusionner les quatre supprimerait la distinction hard/soft.

- **À l’inverse, un traitement fréquent embarque-t-il des cas rares qui devraient être isolés ?** Aucun cas rare dans les remises à zéro.

- **Les valeurs retournées évitent-elles de refaire une recherche ou un calcul ?** Retour void ; pas de recherche refaite.

### Bloc 6 — Boucles et progression

- **Chaque boucle produit-elle une progression utile ?** Array.Clear et Span.Clear remplissent les zones visées.

- **Recommence-t-elle un parcours déjà effectué ?** Le reset hard efface tout puis rétablit les valeurs non nulles ; les écritures ultérieures sont nécessaires.

- **Contient-elle des recherches imbriquées, scans complets ou recalculs évitables ?** Aucune recherche imbriquée.

- **Les bornes, sorties, reprises et compteurs sont-ils corrects ?** SubRegisterStart vaut 0x18, inférieur aux 0x100 mots ; AsSpan efface de ce point à la fin.

- **Une liste est-elle reparcourue pour retrouver une information déjà disponible ?** Aucune liste.

### Bloc 7 — Fréquence et regroupement du travail

- **Le traitement est-il exécuté par instruction, accès mémoire, échantillon, ligne ou image ?** À l’initialisation/reset, pas par instruction.

- **Cette granularité est-elle nécessaire ?** Oui.

- **Peut-on préparer une fois puis traiter plusieurs éléments ?** Les zones entières sont effacées en bloc.

- **Les initialisations, acquisitions et validations stables peuvent-elles vivre pendant tout le lot ?** Les constantes restent statiques et les tableaux sont conservés.

- **Les frontières de lot préservent-elles les interactions matérielles attendues ?** Les API séparées préservent les étapes de reset choisies par la machine.

### Bloc 8 — Calculs et états redondants

- **Recalcule-t-on une valeur dont les entrées n’ont pas changé ?** Aucun calcul coûteux.

- **Relit-on plusieurs fois les mêmes registres, propriétés ou configurations ?** Pas de lecture répétée de configuration.

- **Maintient-on plusieurs copies d’une information sans nécessité ?** Pas de copie parallèle des registres.

- **Les recalculs et notifications sont-ils déclenchés uniquement par les changements pertinents ?** Pas de notification.

- **Les états dérivés sont-ils invalidés précisément ?** Timer, Stopwatch et PendingInterrupts sont remis à l’état initial correspondant.

### Bloc 9 — Accès mémoire et bus

- **La RAM ordinaire emprunte-t-elle un chemin direct approprié ?** Pas d’effacement RAM dans ce fichier après déplacement.

- **Les accès aux registres matériels conservent-ils leurs effets ?** Écrit les registres internes de reset, sans simuler les écritures ordinaires et leurs effets DMA.

- **Les traductions d’adresse, masques, miroirs, alignements et tailles sont-ils corrects ?** Indices nommés tous compris dans RegisterCount.

- **Les lectures ou écritures sont-elles répétées, fractionnées ou converties inutilement ?** Les initialisations non nulles après Clear sont voulues.

- **Les transferts contigus peuvent-ils utiliser les opérations par blocs existantes ?** Oui : effacement par Array.Clear/Span.Clear.

### Bloc 10 — Copies, conversions et allocations

- **Existe-t-il des copies de buffers ou d’état évitables ?** Aucune copie.

- **Les conversions de types, formats ou boutismes sont-elles répétées ?** Aucune conversion de format.

- **Des tableaux, listes, delegates ou objets sont-ils créés dans les chemins fréquents ?** Aucune allocation.

- **Les capacités et buffers sont-ils réutilisés correctement ?** Tableau de registres réutilisé.

- **Un résultat peut-il être écrit directement dans sa destination finale ?** Écrit directement dans les registres et compteurs.

### Bloc 11 — Caches et réutilisation

- **Les clés représentent-elles toutes les conditions nécessaires, sans variations artificielles ?** Pas de cache.

- **Recherche-t-on les données ou traductions existantes avant de les reconstruire ?** Pas de reconstruction de table.

- **Des entrées identiques ou des régions recouvrantes dupliquent-elles le stockage ?** Pas de stockage dupliqué.

- **Les invalidations sont-elles trop larges ou trop fréquentes ?** Aucune invalidation de table graphique.

- **Les évictions provoquent-elles un cycle de reconstruction du travail encore utile ?** Pas d’éviction.

- **Les index correspondent-ils aux éléments réellement disponibles ?** Indices de constantes dans le tableau de 256 mots.

### Bloc 12 — Files, FIFO et saturation

- **Capacités, occupation, producteurs et consommateurs sont-ils cohérents ?** Pas de FIFO.

- **Une saturation entraîne-t-elle une perte silencieuse, un écrasement ou une boucle ?** Pas de saturation.

- **Les données consommées sont-elles retirées exactement une fois ?** Pas de données consommées.

- **Les données en attente conservent-elles leur ordre et leur durée de vie ?** Pas de file.

- **Les traitements reprennent-ils correctement après saturation, annulation ou interruption ?** Pas de reprise.

### Bloc 13 — Temps émulé et ordonnancement

- **Les cycles sont-ils comptés une seule fois, sans oubli ni double débit ?** Stopwatch prend currentCycle ; Timer est annulé ; aucune avance de cycles dans ces méthodes.

- **Les reliquats et dépassements sont-ils conservés correctement ?** Le reset réinitialise ces compteurs, sans reliquat à reporter.

- **Recalcule-t-on inutilement les prochaines échéances ?** Pas d’échéance calculée.

- **Des barrières logicielles imposent-elles des sorties ou attentes évitables ?** Pas d’attente.

- **Les événements sont-ils délivrés au bon moment et dans le bon ordre ?** Pas d’interruption déclenchée ; PendingInterrupts est remis à zéro dans le reset commun.

- **La taille d’un bloc est-elle artificiellement confondue avec un quantum indivisible ?** Aucun quantum.

### Bloc 14 — Synchronisation et propriété

- **Chaque état mutable appartient-il à la bonne instance ?** Registres et compteurs de l’instance.

- **Les puces restent-elles sur le thread machine dans le mode retenu ?** Aucun thread créé ; la machine orchestre le reset.

- **Y a-t-il des verrous, opérations atomiques ou attentes inutiles sur des données exclusivement locales ?** Aucun verrou.

- **Des ressources sont-elles acquises et libérées à répétition sans changement de propriétaire ?** Aucune acquisition.

- **Les échanges entre threads ont-ils une publication et une consommation clairement définies ?** Aucune publication interthread propre à ces méthodes.

### Bloc 15 — Dépendances et possibilités de traitement groupé

- **Quelles opérations dépendent réellement du résultat précédent ?** Le clear hard doit précéder les valeurs initiales non nulles.

- **Quelles opérations indépendantes sont inutilement sérialisées ?** Aucun traitement externe sérialisé.

- **Peut-on regrouper ou vectoriser certains calculs sans changer leurs résultats ?** Effacements déjà regroupés ; pas de boucle manuelle ajoutée.

- **Peut-on différer une publication jusqu’à sa consommation effective ?** Pas de publication intermédiaire.

- **Les changements préservent-ils les arrondis, saturations, débordements et effets matériels ?** Valeurs et ordre des opérations inchangés.

### Bloc 16 — Contrats des helpers et du dynarec

- **Les lectures, écritures et effets déclarés correspondent-ils au traitement réel ?** Pas de déclaration d’effet dynarec.

- **Des effets trop larges détruisent-ils inutilement les valeurs conservées ?** Pas d’invalidation native ajoutée.

- **Les continuations et sorties reprennent-elles au bon endroit, sans refaire un effet déjà appliqué ?** Pas de continuation.

- **Les changements de contexte provoquent-ils des sorties nécessaires ou artificielles ?** Aucun contexte natif touché par ces déclarations de reset.

- **Des replis interprétés subsistent-ils pour compenser une limite logicielle évitable ?** Pas de repli.

### Bloc 17 — Cycle de vie et ressources

- **Initialisation, reset, restauration et arrêt rétablissent-ils des états cohérents ?** Hard et soft conservent leurs sous-ensembles ; les valeurs périphériques sont rétablies ensuite dans les deux routes.

- **Les abonnements, handles, mappings et buffers sont-ils libérés exactement une fois ?** Aucune ressource détenue.

- **Des caches sont-ils vidés alors que leur contenu reste valide ?** Tables conservées.

- **Un reset partiel détruit-il inutilement des ressources coûteuses ?** Aucune RAM détruite ou réallouée.

- **Une ancienne référence peut-elle survivre à une reconfiguration ?** Les références aux RAM et registres restent identiques.

### Bloc 18 — Erreurs et diagnostics

- **Les exceptions sont-elles utilisées comme contrôle de flux fréquent ?** Aucune exception explicite.

- **Les erreurs sont-elles avalées, transformées en succès ou masquées par un repli ?** Aucune erreur avalée.

- **Les journaux construisent-ils des chaînes ou parcourent-ils des données dans le chemin courant ?** Aucun log.

- **Les contrôles identiques sont-ils répétés à plusieurs couches sans changement intermédiaire ?** Aucun contrôle répété.

- **Les validations nécessaires sont-elles placées au bon niveau ?** Les tailles fixes des tableaux garantissent les indices de reset ; pas de donnée de fichier en entrée.

### Bloc 19 — Cohérence après réorganisation

- **Tous les appelants, namespaces, références et projets suivent-ils les déplacements ?** InitializeMemory a gardé sa signature et ses appels, dans le même type partiel.

- **Les anciens chemins et doublons sont-ils effectivement retirés ?** Corps RAM retiré de Registers.

- **Les contrats publics restent-ils cohérents et limités au nécessaire ?** Les quatre méthodes de registres restent nécessaires au montage hard/soft.

- **La documentation décrit-elle le fonctionnement conservé ?** Rapport décrit la séparation ; pas de tests ni de mesure exécutés.

## Fichier : Services/Control/Mce.Control.Reset.cs

### Bloc 1 — Responsabilité et emplacement

- **Le fichier représente-t-il une responsabilité clairement définie ?** Oui : reset du compteur graphique.

- **Appartient-il à la machine, à une puce, à un module intégré ou à un service commun ?** Service de contrôle de MCE.

- **Contient-il des comportements propres à d’autres machines qui devraient être séparés ?** Aucun comportement d’une autre machine.

- **Respecte-t-il les API publiques et le sens des dépendances ?** API publique de la puce, sans accès extérieur.

### Bloc 2 — Utilité réelle

- **Le fichier et ses méthodes sont-ils effectivement utilisés ?** Reset est appelé par scd_reset et les tests existants.

- **Existe-t-il une ancienne implémentation, un chemin abandonné ou une fonctionnalité dupliquée ?** ResetGraphics, appelé uniquement par Reset, a été supprimé.

- **Certains paramètres, champs, résultats ou calculs ne servent-ils plus ?** L’unique écriture du compteur est conservée.

- **Les variantes et conditions de compilation ont-elles encore un consommateur ?** Pas de variante.

### Bloc 3 — Découpage et nommage

- **Le nom décrit-il précisément le contenu ?** Oui : Mce.Control.Reset.cs.

- **Les méthodes regroupées travaillent-elles sur la même responsabilité ?** Une seule remise à zéro.

- **Certains fichiers fragmentent-ils artificiellement une seule opération ?** ClearState a été déplacé vers Initialize ; ResetGraphics a été intégré dans Reset.

- **Les namespaces, noms de types et visibilité correspondent-ils à leur propriétaire ?** Mce et namespace conservés.

- **Les fichiers sont-ils rangés dans les dossiers correspondant à leur responsabilité ?** Oui : Services/Control.

- **Les textes et valeurs en brut sont-ils isolés dans des ressources ou des constantes ?** Zéro est la valeur de reset du compteur ; pas de texte brut.

- **Les traductions sont-elles existantes pour tous les textes visibles par l’utilisateur ainsi que pour les messages d’erreur et de log ?** Aucun texte visible.

### Bloc 4 — Parcours complet des appels

- **Qui appelle cette méthode, combien de fois et pour quelle quantité de travail ?** La machine appelle Reset après les resets périphériques ; pas par pixel.

- **Traverse-t-on des wrappers, interfaces, delegates ou conversions successifs sans nécessité ?** Relais ResetGraphics supprimé.

- **Une opération est-elle envoyée au mauvais composant, puis reroutée ?** Aucun appel extérieur.

- **Plusieurs chemins réalisent-ils la même opération différemment ?** Initialize efface le contexte entier ; Reset efface seulement Cycles, distinction conservée.

- **Les callbacks provoquent-ils des retours ou des appels réentrants inattendus ?** Aucun callback.

### Bloc 5 — Méthodes et traitements

- **Les préconditions et effets sont-ils clairement identifiables ?** Effet explicite : Cycles = 0.

- **Plusieurs méthodes ne font-elles que transmettre les mêmes arguments ?** Ancien relais privé retiré.

- **Peut-on fusionner un enchaînement toujours exécuté ensemble ?** Une seule affectation désormais directement publique.

- **À l’inverse, un traitement fréquent embarque-t-il des cas rares qui devraient être isolés ?** Aucun cas rare.

- **Les valeurs retournées évitent-elles de refaire une recherche ou un calcul ?** Retour void.

### Bloc 6 — Boucles et progression

- **Chaque boucle produit-elle une progression utile ?** Pas de boucle.

- **Recommence-t-elle un parcours déjà effectué ?** Pas de parcours.

- **Contient-elle des recherches imbriquées, scans complets ou recalculs évitables ?** Pas de recherche.

- **Les bornes, sorties, reprises et compteurs sont-ils corrects ?** Une affectation fixe.

- **Une liste est-elle reparcourue pour retrouver une information déjà disponible ?** Pas de liste.

### Bloc 7 — Fréquence et regroupement du travail

- **Le traitement est-il exécuté par instruction, accès mémoire, échantillon, ligne ou image ?** Au reset.

- **Cette granularité est-elle nécessaire ?** Oui.

- **Peut-on préparer une fois puis traiter plusieurs éléments ?** Une opération, pas de lot.

- **Les initialisations, acquisitions et validations stables peuvent-elles vivre pendant tout le lot ?** Pas d’acquisition.

- **Les frontières de lot préservent-elles les interactions matérielles attendues ?** Pas d’effet extérieur à regrouper.

### Bloc 8 — Calculs et états redondants

- **Recalcule-t-on une valeur dont les entrées n’ont pas changé ?** Pas de calcul.

- **Relit-on plusieurs fois les mêmes registres, propriétés ou configurations ?** Aucune lecture.

- **Maintient-on plusieurs copies d’une information sans nécessité ?** Pas de copie.

- **Les recalculs et notifications sont-ils déclenchés uniquement par les changements pertinents ?** Pas de notification.

- **Les états dérivés sont-ils invalidés précisément ?** Ne modifie pas les paramètres graphiques, conformément à l’ancien corps.

### Bloc 9 — Accès mémoire et bus

- **La RAM ordinaire emprunte-t-elle un chemin direct approprié ?** Sans accès RAM.

- **Les accès aux registres matériels conservent-ils leurs effets ?** Sans écriture de registre matériel ordinaire.

- **Les traductions d’adresse, masques, miroirs, alignements et tailles sont-ils corrects ?** Aucune adresse.

- **Les lectures ou écritures sont-elles répétées, fractionnées ou converties inutilement ?** Aucun accès fractionné.

- **Les transferts contigus peuvent-ils utiliser les opérations par blocs existantes ?** Pas de transfert.

### Bloc 10 — Copies, conversions et allocations

- **Existe-t-il des copies de buffers ou d’état évitables ?** Pas de copie.

- **Les conversions de types, formats ou boutismes sont-elles répétées ?** Pas de conversion ; la constante zéro est représentable en uint.

- **Des tableaux, listes, delegates ou objets sont-ils créés dans les chemins fréquents ?** Pas d’allocation.

- **Les capacités et buffers sont-ils réutilisés correctement ?** État existant réutilisé.

- **Un résultat peut-il être écrit directement dans sa destination finale ?** Écriture directe du champ final.

### Bloc 11 — Caches et réutilisation

- **Les clés représentent-elles toutes les conditions nécessaires, sans variations artificielles ?** Pas de cache.

- **Recherche-t-on les données ou traductions existantes avant de les reconstruire ?** Pas de reconstruction.

- **Des entrées identiques ou des régions recouvrantes dupliquent-elles le stockage ?** Pas de stockage dupliqué.

- **Les invalidations sont-elles trop larges ou trop fréquentes ?** Tables conservées.

- **Les évictions provoquent-elles un cycle de reconstruction du travail encore utile ?** Pas d’éviction.

- **Les index correspondent-ils aux éléments réellement disponibles ?** Pas d’index.

### Bloc 12 — Files, FIFO et saturation

- **Capacités, occupation, producteurs et consommateurs sont-ils cohérents ?** Pas de file.

- **Une saturation entraîne-t-elle une perte silencieuse, un écrasement ou une boucle ?** Pas de saturation.

- **Les données consommées sont-elles retirées exactement une fois ?** Pas de consommation.

- **Les données en attente conservent-elles leur ordre et leur durée de vie ?** Pas d’attente.

- **Les traitements reprennent-ils correctement après saturation, annulation ou interruption ?** Pas de reprise.

### Bloc 13 — Temps émulé et ordonnancement

- **Les cycles sont-ils comptés une seule fois, sans oubli ni double débit ?** Le compteur graphique est remis à zéro ; pas de débit de temps.

- **Les reliquats et dépassements sont-ils conservés correctement ?** Le reset ne conserve pas l’ancienne valeur du compteur.

- **Recalcule-t-on inutilement les prochaines échéances ?** Aucune échéance calculée.

- **Des barrières logicielles imposent-elles des sorties ou attentes évitables ?** Aucune attente.

- **Les événements sont-ils délivrés au bon moment et dans le bon ordre ?** Aucun événement.

- **La taille d’un bloc est-elle artificiellement confondue avec un quantum indivisible ?** Aucun quantum.

### Bloc 14 — Synchronisation et propriété

- **Chaque état mutable appartient-il à la bonne instance ?** Champ de l’instance.

- **Les puces restent-elles sur le thread machine dans le mode retenu ?** Pas de choix de thread.

- **Y a-t-il des verrous, opérations atomiques ou attentes inutiles sur des données exclusivement locales ?** Pas de verrou.

- **Des ressources sont-elles acquises et libérées à répétition sans changement de propriétaire ?** Pas de ressource.

- **Les échanges entre threads ont-ils une publication et une consommation clairement définies ?** L’appelant reste responsable du contrôle exclusif de la puce.

### Bloc 15 — Dépendances et possibilités de traitement groupé

- **Quelles opérations dépendent réellement du résultat précédent ?** Aucune dépendance interne.

- **Quelles opérations indépendantes sont inutilement sérialisées ?** Pas de travail indépendant sérialisé.

- **Peut-on regrouper ou vectoriser certains calculs sans changer leurs résultats ?** Une affectation, rien à vectoriser.

- **Peut-on différer une publication jusqu’à sa consommation effective ?** Pas de publication différée.

- **Les changements préservent-ils les arrondis, saturations, débordements et effets matériels ?** Même valeur uint zéro, aucun débordement possible.

### Bloc 16 — Contrats des helpers et du dynarec

- **Les lectures, écritures et effets déclarés correspondent-ils au traitement réel ?** Pas d’effet natif déclaré.

- **Des effets trop larges détruisent-ils inutilement les valeurs conservées ?** Pas d’invalidation.

- **Les continuations et sorties reprennent-elles au bon endroit, sans refaire un effet déjà appliqué ?** Pas de continuation.

- **Les changements de contexte provoquent-ils des sorties nécessaires ou artificielles ?** Pas de contexte natif.

- **Des replis interprétés subsistent-ils pour compenser une limite logicielle évitable ?** Pas de repli.

### Bloc 17 — Cycle de vie et ressources

- **Initialisation, reset, restauration et arrêt rétablissent-ils des états cohérents ?** Sémantique du reset limitée à Cycles, conservée ; Initialize assure la remise à zéro complète séparément.

- **Les abonnements, handles, mappings et buffers sont-ils libérés exactement une fois ?** Aucune ressource détenue.

- **Des caches sont-ils vidés alors que leur contenu reste valide ?** Aucune table vidée.

- **Un reset partiel détruit-il inutilement des ressources coûteuses ?** Aucune destruction.

- **Une ancienne référence peut-elle survivre à une reconfiguration ?** Références RAM et état conservées.

### Bloc 18 — Erreurs et diagnostics

- **Les exceptions sont-elles utilisées comme contrôle de flux fréquent ?** Pas d’exception explicite.

- **Les erreurs sont-elles avalées, transformées en succès ou masquées par un repli ?** Pas de repli.

- **Les journaux construisent-ils des chaînes ou parcourent-ils des données dans le chemin courant ?** Pas de log.

- **Les contrôles identiques sont-ils répétés à plusieurs couches sans changement intermédiaire ?** Pas de contrôle répété.

- **Les validations nécessaires sont-elles placées au bon niveau ?** Aucune donnée externe à valider.

### Bloc 19 — Cohérence après réorganisation

- **Tous les appelants, namespaces, références et projets suivent-ils les déplacements ?** Reset garde sa signature ; ResetGraphics n’avait qu’un appelant.

- **Les anciens chemins et doublons sont-ils effectivement retirés ?** ClearState et ResetGraphics ne subsistent plus.

- **Les contrats publics restent-ils cohérents et limités au nécessaire ?** Une seule API publique de reset, inchangée.

- **La documentation décrit-elle le fonctionnement conservé ?** Rapport décrit la portée conservée ; aucune accélération mesurée annoncée.

## Fichier : Services/Dma/Mce.Dma.Program.Ram.cs

### Bloc 1 — Responsabilité et emplacement

- **Le fichier représente-t-il une responsabilité clairement définie ?** Oui : DMA de la fenêtre CDC vers la RAM programme du MCE.

- **Appartient-il à la machine, à une puce, à un module intégré ou à un service commun ?** Service DMA de la puce MCE ; la machine raccorde le CDC.

- **Contient-il des comportements propres à d’autres machines qui devraient être séparés ?** Aucune instance ni format de média manipulé.

- **Respecte-t-il les API publiques et le sens des dépendances ?** Le CDC est accessible via IMceBus ; aucune référence à sa classe.

### Bloc 2 — Utilité réelle

- **Le fichier et ses méthodes sont-ils effectivement utilisés ?** Route ProgramDmaCallback de Scd, plus le test existant de débordement DMA.

- **Existe-t-il une ancienne implémentation, un chemin abandonné ou une fonctionnalité dupliquée ?** Pas de route abandonnée.

- **Certains paramètres, champs, résultats ou calculs ne servent-ils plus ?** length détermine les mots, data transporte le mot assemblé, les deux index progressent.

- **Les variantes et conditions de compilation ont-elles encore un consommateur ?** Pas de variante de compilation.

### Bloc 3 — Découpage et nommage

- **Le nom décrit-il précisément le contenu ?** Oui : Dma.Program.Ram.

- **Les méthodes regroupées travaillent-elles sur la même responsabilité ?** Une seule opération de transfert.

- **Certains fichiers fragmentent-ils artificiellement une seule opération ?** Pas de fichier helper supplémentaire créé.

- **Les namespaces, noms de types et visibilité correspondent-ils à leur propriétaire ?** Mce et namespace conservés ; méthode publique raccordée par la machine.

- **Les fichiers sont-ils rangés dans les dossiers correspondant à leur responsabilité ?** Dans Services/Dma.

- **Les textes et valeurs en brut sont-ils isolés dans des ressources ou des constantes ?** Masques, taille de fenêtre et index de registre sont des constantes MCE ; zéro/deux sont absence de mot et largeur du mot.

- **Les traductions sont-elles existantes pour tous les textes visibles par l’utilisateur ainsi que pour les messages d’erreur et de log ?** Aucun texte visible.

### Bloc 4 — Parcours complet des appels

- **Qui appelle cette méthode, combien de fois et pour quelle quantité de travail ?** Le moteur CDC appelle la route DMA programme avec une longueur en octets.

- **Traverse-t-on des wrappers, interfaces, delegates ou conversions successifs sans nécessité ?** Le getter CdcRam était appelé deux fois par mot ; la vue est maintenant récupérée une fois par transfert non vide.

- **Une opération est-elle envoyée au mauvais composant, puis reroutée ?** Le DMA écrit sa propre RAM ; la machine fournit le raccordement source.

- **Plusieurs chemins réalisent-ils la même opération différemment ?** Le DMA Word RAM traite une autre destination et utilise déjà des blocs ; aucune modification anticipée de ce fichier.

- **Les callbacks provoquent-ils des retours ou des appels réentrants inattendus ?** Aucun callback dans la boucle après capture de la fenêtre source.

### Bloc 5 — Méthodes et traitements

- **Les préconditions et effets sont-ils clairement identifiables ?** Copie length >> 1 mots ; avance le registre destination de words >> 2 et l’adresse CDC de words << 1 avant les copies.

- **Plusieurs méthodes ne font-elles que transmettre les mêmes arguments ?** Pas de relais sans traitement.

- **Peut-on fusionner un enchaînement toujours exécuté ensemble ?** La vue source et la vue ushort destination sont préparées une fois pour toute la boucle.

- **À l’inverse, un traitement fréquent embarque-t-il des cas rares qui devraient être isolés ?** Le transfert vide retourne après les mêmes mises à jour de compteurs, sans demander la fenêtre CDC.

- **Les valeurs retournées évitent-elles de refaire une recherche ou un calcul ?** Aucun résultat retourné ; registres de fin conservés.

### Bloc 6 — Boucles et progression

- **Chaque boucle produit-elle une progression utile ?** Chaque tour copie un mot puis avance les deux index.

- **Recommence-t-elle un parcours déjà effectué ?** Une seule passe.

- **Contient-elle des recherches imbriquées, scans complets ou recalculs évitables ?** Suppression des deux lectures de propriété CdcRam par mot et de la reconstruction de vue destination par mot.

- **Les bornes, sorties, reprises et compteurs sont-ils corrects ?** Source alignée par CdcWindowWordMask ; destination alignée par ProgramRamWordMask ; progression de deux octets avec retour circulaire.

- **Une liste est-elle reparcourue pour retrouver une information déjà disponible ?** Pas de liste.

### Bloc 7 — Fréquence et regroupement du travail

- **Le traitement est-il exécuté par instruction, accès mémoire, échantillon, ligne ou image ?** Par transfert DMA et, dans ce fichier, par mot.

- **Cette granularité est-elle nécessaire ?** Le mot préserve l’ordre source et le stockage natif existants ; aucune nouvelle granularité temporelle.

- **Peut-on préparer une fois puis traiter plusieurs éléments ?** Correction : préparer les deux vues avant la boucle.

- **Les initialisations, acquisitions et validations stables peuvent-elles vivre pendant tout le lot ?** La fenêtre CDC est stable dans le raccordement Scd examiné pendant ce transfert synchrone.

- **Les frontières de lot préservent-elles les interactions matérielles attendues ?** Les masques restent appliqués après chaque mot.

### Bloc 8 — Calculs et états redondants

- **Recalcule-t-on une valeur dont les entrées n’ont pas changé ?** La même vue CDC était reconstruite deux fois par mot ; elle ne l’est plus qu’une fois pour le transfert non vide.

- **Relit-on plusieurs fois les mêmes registres, propriétés ou configurations ?** Les compteurs sont lus/écrits avant la boucle, sans nouvelle lecture par mot.

- **Maintient-on plusieurs copies d’une information sans nécessité ?** Pas de copie parallèle créée.

- **Les recalculs et notifications sont-ils déclenchés uniquement par les changements pertinents ?** Pas de notification.

- **Les états dérivés sont-ils invalidés précisément ?** Aucun état de cache ajouté ; les vues locales expirent au retour.

### Bloc 9 — Accès mémoire et bus

- **La RAM ordinaire emprunte-t-elle un chemin direct approprié ?** Destination directe dans _programRam.

- **Les accès aux registres matériels conservent-ils leurs effets ?** L’adresse CDC et TransferAddressRegister conservent leurs mises à jour avant la copie.

- **Les traductions d’adresse, masques, miroirs, alignements et tailles sont-ils corrects ?** Source 0x3ffe, destination 0x7fffe ; incréments de deux et masques inchangés.

- **Les lectures ou écritures sont-elles répétées, fractionnées ou converties inutilement ?** Deux lectures d’octets restent nécessaires à l’assemblage big-endian ; suppression des getters répétés, pas des données lues.

- **Les transferts contigus peuvent-ils utiliser les opérations par blocs existantes ?** La Word RAM utilise un autre chemin par blocs ; ici la correction conserve la boucle et son ordre.

### Bloc 10 — Copies, conversions et allocations

- **Existe-t-il des copies de buffers ou d’état évitables ?** Pas de copie intermédiaire.

- **Les conversions de types, formats ou boutismes sont-elles répétées ?** Assemblage big-endian source puis écriture ushort native conservés ; la conversion n’est pas changée.

- **Des tableaux, listes, delegates ou objets sont-ils créés dans les chemins fréquents ?** ArrayPointer est un ref struct ; les vues locales ne créent pas d’objet heap.

- **Les capacités et buffers sont-ils réutilisés correctement ?** Les RAM existantes sont réutilisées.

- **Un résultat peut-il être écrit directement dans sa destination finale ?** La vue ushort écrit directement dans _programRam à dst_index >> 1.

### Bloc 11 — Caches et réutilisation

- **Les clés représentent-elles toutes les conditions nécessaires, sans variations artificielles ?** Pas de cache persistant.

- **Recherche-t-on les données ou traductions existantes avant de les reconstruire ?** Vue source capturée une seule fois.

- **Des entrées identiques ou des régions recouvrantes dupliquent-elles le stockage ?** Aucun stockage dupliqué.

- **Les invalidations sont-elles trop larges ou trop fréquentes ?** Aucune invalidation.

- **Les évictions provoquent-elles un cycle de reconstruction du travail encore utile ?** Pas d’éviction.

- **Les index correspondent-ils aux éléments réellement disponibles ?** dst_index reste pair ; sa division par deux donne le même emplacement dans la vue ushort.

### Bloc 12 — Files, FIFO et saturation

- **Capacités, occupation, producteurs et consommateurs sont-ils cohérents ?** Pas de FIFO dans cette méthode.

- **Une saturation entraîne-t-elle une perte silencieuse, un écrasement ou une boucle ?** Le retour circulaire RAM est explicite par masque, pas une saturation de file.

- **Les données consommées sont-elles retirées exactement une fois ?** Chaque mot est copié une fois.

- **Les données en attente conservent-elles leur ordre et leur durée de vie ?** Les mots restent dans l’ordre du transfert, y compris au retour circulaire.

- **Les traitements reprennent-ils correctement après saturation, annulation ou interruption ?** Pas d’annulation ou de reprise interne à la méthode.

### Bloc 13 — Temps émulé et ordonnancement

- **Les cycles sont-ils comptés une seule fois, sans oubli ni double débit ?** Aucun cycle débité ici ; la route CDC orchestre la cadence.

- **Les reliquats et dépassements sont-ils conservés correctement ?** L’octet impair final est ignoré comme avant : length >> 1.

- **Recalcule-t-on inutilement les prochaines échéances ?** Pas d’échéance calculée.

- **Des barrières logicielles imposent-elles des sorties ou attentes évitables ?** Pas de barrière.

- **Les événements sont-ils délivrés au bon moment et dans le bon ordre ?** Les compteurs sont avancés dans le même ordre avant la copie.

- **La taille d’un bloc est-elle artificiellement confondue avec un quantum indivisible ?** La longueur est un transfert fourni par le moteur, pas un quantum défini par cette méthode.

### Bloc 14 — Synchronisation et propriété

- **Chaque état mutable appartient-il à la bonne instance ?** Destination et registre appartiennent au MCE ; source et adresse CDC sont fournis par son bus.

- **Les puces restent-elles sur le thread machine dans le mode retenu ?** Aucun thread choisi.

- **Y a-t-il des verrous, opérations atomiques ou attentes inutiles sur des données exclusivement locales ?** Pas de verrou.

- **Des ressources sont-elles acquises et libérées à répétition sans changement de propriétaire ?** Pas de ressource acquise.

- **Les échanges entre threads ont-ils une publication et une consommation clairement définies ?** Transfert synchrone sur le propriétaire ; aucune publication asynchrone ajoutée.

### Bloc 15 — Dépendances et possibilités de traitement groupé

- **Quelles opérations dépendent réellement du résultat précédent ?** La source et la destination avancent d’un mot à chaque copie ; leur bouclage reste indépendant.

- **Quelles opérations indépendantes sont inutilement sérialisées ?** Pas de sérialisation extérieure ajoutée.

- **Peut-on regrouper ou vectoriser certains calculs sans changer leurs résultats ?** La correction retire les reconstructions de vues ; aucun changement d’algorithme SIMD annoncé.

- **Peut-on différer une publication jusqu’à sa consommation effective ?** Les mises à jour d’adresse gardent leur position avant le transfert.

- **Les changements préservent-ils les arrondis, saturations, débordements et effets matériels ?** Casts ushort et calculs unchecked inchangés ; garde zéro sans effet observable sur un transfert vide.

### Bloc 16 — Contrats des helpers et du dynarec

- **Les lectures, écritures et effets déclarés correspondent-ils au traitement réel ?** Aucun effet dynarec déclaré.

- **Des effets trop larges détruisent-ils inutilement les valeurs conservées ?** Pas d’invalidation.

- **Les continuations et sorties reprennent-elles au bon endroit, sans refaire un effet déjà appliqué ?** Pas de continuation.

- **Les changements de contexte provoquent-ils des sorties nécessaires ou artificielles ?** Pas de contexte natif.

- **Des replis interprétés subsistent-ils pour compenser une limite logicielle évitable ?** Pas de repli.

### Bloc 17 — Cycle de vie et ressources

- **Initialisation, reset, restauration et arrêt rétablissent-ils des états cohérents ?** Les vues sont locales au transfert, pas conservées entre resets.

- **Les abonnements, handles, mappings et buffers sont-ils libérés exactement une fois ?** Aucun handle, abonnement ou ressource propriétaire.

- **Des caches sont-ils vidés alors que leur contenu reste valide ?** Aucun cache vidé.

- **Un reset partiel détruit-il inutilement des ressources coûteuses ?** Aucune réallocation RAM.

- **Une ancienne référence peut-elle survivre à une reconfiguration ?** Les vues ne survivent pas au retour de la méthode.

### Bloc 18 — Erreurs et diagnostics

- **Les exceptions sont-elles utilisées comme contrôle de flux fréquent ?** Aucune exception explicite de contrôle courant.

- **Les erreurs sont-elles avalées, transformées en succès ou masquées par un repli ?** Pas de repli masquant une erreur.

- **Les journaux construisent-ils des chaînes ou parcourent-ils des données dans le chemin courant ?** Pas de log.

- **Les contrôles identiques sont-ils répétés à plusieurs couches sans changement intermédiaire ?** Les masques sont conservés ; aucun nouveau contrôle par mot.

- **Les validations nécessaires sont-elles placées au bon niveau ?** La longueur de fenêtre et les RAM sont fournies par le raccordement ; pas de parseur de média ici.

### Bloc 19 — Cohérence après réorganisation

- **Tous les appelants, namespaces, références et projets suivent-ils les déplacements ?** Signature et route DMA inchangées.

- **Les anciens chemins et doublons sont-ils effectivement retirés ?** Anciennes constructions répétées retirées de la boucle.

- **Les contrats publics restent-ils cohérents et limités au nécessaire ?** Même API publique et mêmes compteurs.

- **La documentation décrit-elle le fonctionnement conservé ?** Lecture statique : pour N mots non nuls, 2N getters CdcRam deviennent 1 ; aucun temps ni gain FPS mesuré, aucun test exécuté.

## Fichier : Services/Dma/Mce.Dma.Word.Ram.cs

### Bloc 1 — Responsabilité et emplacement

- **Le fichier représente-t-il une responsabilité clairement définie ?** Oui : DMA vers les deux banques 1M ou la vue 2M de Word RAM.

- **Appartient-il à la machine, à une puce, à un module intégré ou à un service commun ?** Service DMA de MCE.

- **Contient-il des comportements propres à d’autres machines qui devraient être séparés ?** Aucune lecture de format de média ni instance d’une autre puce.

- **Respecte-t-il les API publiques et le sens des dépendances ?** Source via IMceBus ; destination appartenant au MCE.

### Bloc 2 — Utilité réelle

- **Le fichier et ses méthodes sont-ils effectivement utilisés ?** Les trois routes sont raccordées au moteur CDC ; tests existants couvrant banques, débordements et longueur impaire.

- **Existe-t-il une ancienne implémentation, un chemin abandonné ou une fonctionnalité dupliquée ?** TransferWordRam mutualise les trois routes, pas d’ancienne boucle concurrente dans ce fichier.

- **Certains paramètres, champs, résultats ou calculs ne servent-ils plus ?** length, destination et leurs index servent tous au transfert.

- **Les variantes et conditions de compilation ont-elles encore un consommateur ?** Branche BitConverter.IsLittleEndian nécessaire pour conserver le stockage natif des mots.

### Bloc 3 — Découpage et nommage

- **Le nom décrit-il précisément le contenu ?** Oui : Mce.Dma.Word.Ram.

- **Les méthodes regroupées travaillent-elles sur la même responsabilité ?** Les trois entrées choisissent une destination et partagent le même transfert.

- **Certains fichiers fragmentent-ils artificiellement une seule opération ?** Une seule implémentation pour les trois routes.

- **Les namespaces, noms de types et visibilité correspondent-ils à leur propriétaire ?** Mce et namespace conservés ; helper privé.

- **Les fichiers sont-ils rangés dans les dossiers correspondant à leur responsabilité ?** Dans Services/Dma.

- **Les textes et valeurs en brut sont-ils isolés dans des ressources ou des constantes ?** Indices de banques et tailles utilisent les constantes privées ; les décalages représentent la largeur des mots et le registre d’adresse.

- **Les traductions sont-elles existantes pour tous les textes visibles par l’utilisateur ainsi que pour les messages d’erreur et de log ?** Aucun texte visible.

### Bloc 4 — Parcours complet des appels

- **Qui appelle cette méthode, combien de fois et pour quelle quantité de travail ?** Le moteur CDC choisit une des trois routes selon le mapping mémoire.

- **Traverse-t-on des wrappers, interfaces, delegates ou conversions successifs sans nécessité ?** Un point d’entrée puis un helper privé commun ; pas de recherche de destination par mot.

- **Une opération est-elle envoyée au mauvais composant, puis reroutée ?** La machine choisit la route, MCE transfère vers sa mémoire.

- **Plusieurs chemins réalisent-ils la même opération différemment ?** Les banques et la vue 2M partagent le même helper.

- **Les callbacks provoquent-ils des retours ou des appels réentrants inattendus ?** Aucun callback dans la boucle après acquisition de la fenêtre CDC.

### Bloc 5 — Méthodes et traitements

- **Les préconditions et effets sont-ils clairement identifiables ?** length >> 1 mots ; destination fournie par la route ; compteurs avancés avant la copie.

- **Plusieurs méthodes ne font-elles que transmettre les mêmes arguments ?** Les trois entrées indiquent explicitement leur fenêtre, sans dupliquer l’algorithme.

- **Peut-on fusionner un enchaînement toujours exécuté ensemble ?** Elles utilisent déjà un helper unique.

- **À l’inverse, un traitement fréquent embarque-t-il des cas rares qui devraient être isolés ?** La branche d’endianness concerne le transfert effectif, pas une recherche de mode matériel.

- **Les valeurs retournées évitent-elles de refaire une recherche ou un calcul ?** Pas de valeur retournée ; les compteurs gardent la position finale.

### Bloc 6 — Boucles et progression

- **Chaque boucle produit-elle une progression utile ?** Chaque tour retire count de remaining et avance les index.

- **Recommence-t-elle un parcours déjà effectué ?** Une seule passe.

- **Contient-elle des recherches imbriquées, scans complets ou recalculs évitables ?** Aucun scan ni recherche imbriquée.

- **Les bornes, sorties, reprises et compteurs sont-ils corrects ?** Offsets pairs et dans leurs masques ; fenêtres de tailles paires ; count positif et pair tant que remaining ne vaut pas zéro.

- **Une liste est-elle reparcourue pour retrouver une information déjà disponible ?** Aucune liste.

### Bloc 7 — Fréquence et regroupement du travail

- **Le traitement est-il exécuté par instruction, accès mémoire, échantillon, ligne ou image ?** Par transfert puis par morceau contigu.

- **Cette granularité est-elle nécessaire ?** Les morceaux s’arrêtent exactement aux retours circulaires.

- **Peut-on préparer une fois puis traiter plusieurs éléments ?** Oui : copie ou inversion de mots par bloc.

- **Les initialisations, acquisitions et validations stables peuvent-elles vivre pendant tout le lot ?** Les spans source/destination sont acquis avant la boucle ; pas de nouveau tableau.

- **Les frontières de lot préservent-elles les interactions matérielles attendues ?** Les index sont masqués après chaque morceau, sans franchir une fin de fenêtre.

### Bloc 8 — Calculs et états redondants

- **Recalcule-t-on une valeur dont les entrées n’ont pas changé ?** Pas de reconstruction de la fenêtre CDC par mot.

- **Relit-on plusieurs fois les mêmes registres, propriétés ou configurations ?** Registre destination et adresse CDC traités avant la boucle.

- **Maintient-on plusieurs copies d’une information sans nécessité ?** Pas de copie parallèle.

- **Les recalculs et notifications sont-ils déclenchés uniquement par les changements pertinents ?** Pas de notification.

- **Les états dérivés sont-ils invalidés précisément ?** Vues locales, pas de cache à invalider.

### Bloc 9 — Accès mémoire et bus

- **La RAM ordinaire emprunte-t-elle un chemin direct approprié ?** Destination directe dans la banque courante ou _wordRam2M.

- **Les accès aux registres matériels conservent-ils leurs effets ?** Compte d’adresse CDC et TransferAddressRegister mis à jour comme dans le DMA programme.

- **Les traductions d’adresse, masques, miroirs, alignements et tailles sont-ils corrects ?** Source masquée sur 16 Kio ; destination masquée selon sa taille de 128/256 Kio ; offsets pairs.

- **Les lectures ou écritures sont-elles répétées, fractionnées ou converties inutilement ?** Pas de lecture ou écriture supplémentaire des mots.

- **Les transferts contigus peuvent-ils utiliser les opérations par blocs existantes ?** Oui : ReverseEndianness sur little-endian, CopyTo sinon.

### Bloc 10 — Copies, conversions et allocations

- **Existe-t-il des copies de buffers ou d’état évitables ?** Aucun buffer intermédiaire.

- **Les conversions de types, formats ou boutismes sont-elles répétées ?** Inversion par mots seulement sur hôte little-endian ; copie directe sur big-endian.

- **Des tableaux, listes, delegates ou objets sont-ils créés dans les chemins fréquents ?** Spans locaux, aucun tableau créé par transfert.

- **Les capacités et buffers sont-ils réutilisés correctement ?** RAM et banques courantes réutilisées.

- **Un résultat peut-il être écrit directement dans sa destination finale ?** Chaque morceau écrit directement dans le span destination final.

### Bloc 11 — Caches et réutilisation

- **Les clés représentent-elles toutes les conditions nécessaires, sans variations artificielles ?** Pas de cache.

- **Recherche-t-on les données ou traductions existantes avant de les reconstruire ?** Les banques courantes sont relues à l’entrée, respectant un remapping du tableau WordRam.

- **Des entrées identiques ou des régions recouvrantes dupliquent-elles le stockage ?** Pas de doublon créé par le helper.

- **Les invalidations sont-elles trop larges ou trop fréquentes ?** Pas d’invalidation.

- **Les évictions provoquent-elles un cycle de reconstruction du travail encore utile ?** Pas d’éviction.

- **Les index correspondent-ils aux éléments réellement disponibles ?** Deux banques indexées par leurs constantes ; la troisième route utilise la représentation 2M.

### Bloc 12 — Files, FIFO et saturation

- **Capacités, occupation, producteurs et consommateurs sont-ils cohérents ?** Pas de FIFO dans cette méthode.

- **Une saturation entraîne-t-elle une perte silencieuse, un écrasement ou une boucle ?** Le retour circulaire est défini par masque, pas par saturation silencieuse.

- **Les données consommées sont-elles retirées exactement une fois ?** remaining diminue une fois par morceau.

- **Les données en attente conservent-elles leur ordre et leur durée de vie ?** Ordre des mots conservé.

- **Les traitements reprennent-ils correctement après saturation, annulation ou interruption ?** Pas de reprise ou annulation interne.

### Bloc 13 — Temps émulé et ordonnancement

- **Les cycles sont-ils comptés une seule fois, sans oubli ni double débit ?** La cadence est pilotée par CDC ; aucun débit de cycle ici.

- **Les reliquats et dépassements sont-ils conservés correctement ?** Longueur impaire tronquée au nombre de mots, comme le chemin programme.

- **Recalcule-t-on inutilement les prochaines échéances ?** Pas d’échéance calculée.

- **Des barrières logicielles imposent-elles des sorties ou attentes évitables ?** Pas de verrou ou attente.

- **Les événements sont-ils délivrés au bon moment et dans le bon ordre ?** Adresse source et registre destination avancés avant la copie.

- **La taille d’un bloc est-elle artificiellement confondue avec un quantum indivisible ?** Le helper n’impose aucun quantum au moteur.

### Bloc 14 — Synchronisation et propriété

- **Chaque état mutable appartient-il à la bonne instance ?** Destination de l’instance ; source empruntée au raccordement.

- **Les puces restent-elles sur le thread machine dans le mode retenu ?** Pas de thread choisi.

- **Y a-t-il des verrous, opérations atomiques ou attentes inutiles sur des données exclusivement locales ?** Pas de verrou.

- **Des ressources sont-elles acquises et libérées à répétition sans changement de propriétaire ?** Pas de ressource acquise.

- **Les échanges entre threads ont-ils une publication et une consommation clairement définies ?** Appel synchrone ; aucune publication asynchrone ajoutée.

### Bloc 15 — Dépendances et possibilités de traitement groupé

- **Quelles opérations dépendent réellement du résultat précédent ?** Chaque morceau dépend des index laissés par le précédent.

- **Quelles opérations indépendantes sont inutilement sérialisées ?** Pas de travail indépendant artificiellement sérialisé par un callback.

- **Peut-on regrouper ou vectoriser certains calculs sans changer leurs résultats ?** Opérations de bloc de la BCL déjà utilisées.

- **Peut-on différer une publication jusqu’à sa consommation effective ?** Les compteurs conservent leur position de publication existante.

- **Les changements préservent-ils les arrondis, saturations, débordements et effets matériels ?** Casts ushort et calculs unchecked préservent les retours circulaires ; aucun algorithme changé.

### Bloc 16 — Contrats des helpers et du dynarec

- **Les lectures, écritures et effets déclarés correspondent-ils au traitement réel ?** Pas de déclaration d’effet dynarec.

- **Des effets trop larges détruisent-ils inutilement les valeurs conservées ?** Pas d’invalidation native.

- **Les continuations et sorties reprennent-elles au bon endroit, sans refaire un effet déjà appliqué ?** Pas de continuation.

- **Les changements de contexte provoquent-ils des sorties nécessaires ou artificielles ?** Pas de changement de contexte natif.

- **Des replis interprétés subsistent-ils pour compenser une limite logicielle évitable ?** Pas de repli interprété.

### Bloc 17 — Cycle de vie et ressources

- **Initialisation, reset, restauration et arrêt rétablissent-ils des états cohérents ?** Les banques sont récupérées à chaque entrée ; le helper ne les retient pas entre resets.

- **Les abonnements, handles, mappings et buffers sont-ils libérés exactement une fois ?** Aucune ressource détenue.

- **Des caches sont-ils vidés alors que leur contenu reste valide ?** Aucune table vidée.

- **Un reset partiel détruit-il inutilement des ressources coûteuses ?** Aucune réallocation.

- **Une ancienne référence peut-elle survivre à une reconfiguration ?** Les spans ne survivent pas au retour de la méthode.

### Bloc 18 — Erreurs et diagnostics

- **Les exceptions sont-elles utilisées comme contrôle de flux fréquent ?** Pas d’exception explicite pour le chemin courant.

- **Les erreurs sont-elles avalées, transformées en succès ou masquées par un repli ?** Aucun repli masquant une erreur.

- **Les journaux construisent-ils des chaînes ou parcourent-ils des données dans le chemin courant ?** Aucun log.

- **Les contrôles identiques sont-ils répétés à plusieurs couches sans changement intermédiaire ?** Bornes calculées par morceau, pas pour chaque mot.

- **Les validations nécessaires sont-elles placées au bon niveau ?** Les routes fournissent les fenêtres de taille attendue ; aucune entrée de média brut à parser.

### Bloc 19 — Cohérence après réorganisation

- **Tous les appelants, namespaces, références et projets suivent-ils les déplacements ?** Aucun déplacement ni changement de signature nécessaire.

- **Les anciens chemins et doublons sont-ils effectivement retirés ?** Pas de doublon ajouté.

- **Les contrats publics restent-ils cohérents et limités au nécessaire ?** Trois entrées publiques nécessaires au choix des destinations ; helper privé.

- **La documentation décrit-elle le fonctionnement conservé ?** Rapport décrit la copie par blocs conservée ; tests existants consultés, aucun exécuté.

## Fichier : Services/Graphics/Mce.Graphics.Render.cs

### Bloc 1 — Responsabilité et emplacement

- **Le fichier représente-t-il une responsabilité clairement définie ?** Oui : produire une ligne de pixels depuis la carte de stamps et ses paramètres de trace.

- **Appartient-il à la machine, à une puce, à un module intégré ou à un service commun ?** Moteur graphique intégré au MCE.

- **Contient-il des comportements propres à d’autres machines qui devraient être séparés ?** Aucune surface hôte, format de média ou instance de machine.

- **Respecte-t-il les API publiques et le sens des dépendances ?** Méthode privée appelée par UpdateGraphics ; pas d’accès à une autre puce.

### Bloc 2 — Utilité réelle

- **Le fichier et ses méthodes sont-ils effectivement utilisés ?** RenderLine est appelé pour chaque ligne traitée par UpdateGraphics.

- **Existe-t-il une ancienne implémentation, un chemin abandonné ou une fonctionnalité dupliquée ?** Pas de renderer parallèle dans ce fichier.

- **Certains paramètres, champs, résultats ou calculs ne servent-ils plus ?** Tous les index, pixels et paramètres sont consommés ; les valeurs invariantes ont été sorties de la boucle.

- **Les variantes et conditions de compilation ont-elles encore un consommateur ?** Modes de répétition et de taille de stamp ont des branches réelles ; pas de directive conditionnelle.

### Bloc 3 — Découpage et nommage

- **Le nom décrit-il précisément le contenu ?** Oui : rendu de ligne graphique.

- **Les méthodes regroupées travaillent-elles sur la même responsabilité ?** Lecture de carte, extraction de pixel et priorité forment une seule opération de ligne.

- **Certains fichiers fragmentent-ils artificiellement une seule opération ?** Pas de nouveau helper par pixel.

- **Les namespaces, noms de types et visibilité correspondent-ils à leur propriétaire ?** Mce et namespace conservés, RenderLine privé.

- **Les fichiers sont-ils rangés dans les dossiers correspondant à leur responsabilité ?** Dans Services/Graphics.

- **Les textes et valeurs en brut sont-ils isolés dans des ressources ou des constantes ?** Masques de coordonnées, transformations, index de tables et registre de contrôle nommés dans Constants ; constantes de pixels existantes réutilisées.

- **Les traductions sont-elles existantes pour tous les textes visibles par l’utilisateur ainsi que pour les messages d’erreur et de log ?** Aucun texte visible.

### Bloc 4 — Parcours complet des appels

- **Qui appelle cette méthode, combien de fois et pour quelle quantité de travail ?** UpdateGraphics appelle RenderLine avec BufferStart et la largeur du registre, une fois par ligne.

- **Traverse-t-on des wrappers, interfaces, delegates ou conversions successifs sans nécessité ?** MapPointer et la base de priorité sont désormais préparés une fois, pas par pixel.

- **Une opération est-elle envoyée au mauvais composant, puis reroutée ?** Tout le traitement concerne la RAM et les paramètres internes du MCE.

- **Plusieurs chemins réalisent-ils la même opération différemment ?** Les deux parités de nibble partagent le même accès au pixel destination.

- **Les callbacks provoquent-ils des retours ou des appels réentrants inattendus ?** Aucun appel extérieur dans la boucle ; les écritures RAM ne changent pas les registres de contrôle ni l’offset MapPointer.

### Bloc 5 — Méthodes et traitements

- **Les préconditions et effets sont-ils clairement identifiables ?** Consomme quatre mots de trace, boucle la trace en fin de RAM, puis produit width pixels.

- **Plusieurs méthodes ne font-elles que transmettre les mêmes arguments ?** Aucun relais public dans ce fichier.

- **Peut-on fusionner un enchaînement toujours exécuté ensemble ?** L’adresse du pixel destination est calculée une fois pour sa lecture et son écriture.

- **À l’inverse, un traitement fréquent embarque-t-il des cas rares qui devraient être isolés ?** L’absence de stamp produit un pixel nul ; elle est traitée avant l’accès aux données de stamp.

- **Les valeurs retournées évitent-elles de refaire une recherche ou un calcul ?** Aucune recherche doublée pour retrouver la destination.

### Bloc 6 — Boucles et progression

- **Chaque boucle produit-elle une progression utile ?** Un pixel écrit et les coordonnées avancées à chaque tour.

- **Recommence-t-elle un parcours déjà effectué ?** La carte reste lue par pixel ; elle peut être modifiée par les écritures du rendu, donc pas de préchargement de ses données.

- **Contient-elle des recherches imbriquées, scans complets ou recalculs évitables ?** Suppression du calcul répété de base de priorité et de la reconstruction MapPointer ; adresse destination calculée une fois.

- **Les bornes, sorties, reprises et compteurs sont-ils corrects ?** width diminue ; coordonnées uint en unchecked ; retour de trace conservé après les quatre mots.

- **Une liste est-elle reparcourue pour retrouver une information déjà disponible ?** Pas de liste.

### Bloc 7 — Fréquence et regroupement du travail

- **Le traitement est-il exécuté par instruction, accès mémoire, échantillon, ligne ou image ?** Par ligne puis par pixel.

- **Cette granularité est-elle nécessaire ?** La carte et les pixels doivent rester observés dans l’ordre actuel, notamment en cas de recouvrement RAM.

- **Peut-on préparer une fois puis traiter plusieurs éléments ?** Les paramètres stables sont préparés par ligne ; les données restent lues à leur consommation.

- **Les initialisations, acquisitions et validations stables peuvent-elles vivre pendant tout le lot ?** Contrôle, vue de carte et base de priorité vivent pendant la ligne.

- **Les frontières de lot préservent-elles les interactions matérielles attendues ?** Aucun ordre des lectures/écritures RAM changé.

### Bloc 8 — Calculs et états redondants

- **Recalcule-t-on une valeur dont les entrées n’ont pas changé ?** Correction : contrôle, MapPointer et base de priorité ne sont plus recalculés dans la boucle.

- **Relit-on plusieurs fois les mêmes registres, propriétés ou configurations ?** Le contrôle est lu une fois ; le registre de priorité une fois pour une ligne non vide.

- **Maintient-on plusieurs copies d’une information sans nécessité ?** Les variables locales remplacent les lectures invariantes, sans nouvelle copie de RAM.

- **Les recalculs et notifications sont-ils déclenchés uniquement par les changements pertinents ?** Pas de notification.

- **Les états dérivés sont-ils invalidés précisément ?** Pas de cache persistant ; les valeurs sont relues à la ligne suivante.

### Bloc 9 — Accès mémoire et bus

- **La RAM ordinaire emprunte-t-elle un chemin direct approprié ?** Accès directs à _wordRam2M et à sa vue de carte.

- **Les accès aux registres matériels conservent-ils leurs effets ?** Registres seulement lus ; leurs valeurs ne sont pas modifiées par RenderLine.

- **Les traductions d’adresse, masques, miroirs, alignements et tailles sont-ils corrects ?** Adresse destination masquée par WordRamByteMask et ordre d’octets conservé ; index de carte et de stamp ont les mêmes opérations qu’avant.

- **Les lectures ou écritures sont-elles répétées, fractionnées ou converties inutilement ?** Une lecture puis une écriture du pixel destination, même ordre ; son adresse n’est plus recalculée.

- **Les transferts contigus peuvent-ils utiliser les opérations par blocs existantes ?** Les pixels dépendent de la RAM en cours de modification ; pas de copie globale substituée.

### Bloc 10 — Copies, conversions et allocations

- **Existe-t-il des copies de buffers ou d’état évitables ?** Aucune copie de buffer.

- **Les conversions de types, formats ou boutismes sont-elles répétées ?** Extraction du nibble et ordre des octets conservés.

- **Des tableaux, listes, delegates ou objets sont-ils créés dans les chemins fréquents ?** Les vues ArrayPointer sont des ref structs ; aucune allocation heap par pixel.

- **Les capacités et buffers sont-ils réutilisés correctement ?** RAM et tables existantes réutilisées.

- **Un résultat peut-il être écrit directement dans sa destination finale ?** Pixel final écrit à son adresse finale.

### Bloc 11 — Caches et réutilisation

- **Les clés représentent-elles toutes les conditions nécessaires, sans variations artificielles ?** Pas de cache de données pixel ajouté.

- **Recherche-t-on les données ou traductions existantes avant de les reconstruire ?** Tables de transformation et priorité préexistantes réutilisées.

- **Des entrées identiques ou des régions recouvrantes dupliquent-elles le stockage ?** Aucun stockage dupliqué.

- **Les invalidations sont-elles trop larges ou trop fréquentes ?** Les paramètres locaux expirent à la fin de la ligne.

- **Les évictions provoquent-elles un cycle de reconstruction du travail encore utile ?** Pas d’éviction.

- **Les index correspondent-ils aux éléments réellement disponibles ?** Index cellule construit par bits distincts dans 0..255 ; index pixel dans 0..511 ; index de priorité dans 0..262143.

### Bloc 12 — Files, FIFO et saturation

- **Capacités, occupation, producteurs et consommateurs sont-ils cohérents ?** Pas de FIFO.

- **Une saturation entraîne-t-elle une perte silencieuse, un écrasement ou une boucle ?** Pas de saturation.

- **Les données consommées sont-elles retirées exactement une fois ?** Un pixel par tour.

- **Les données en attente conservent-elles leur ordre et leur durée de vie ?** Ordre RAM conservé ; aucune file différée.

- **Les traitements reprennent-ils correctement après saturation, annulation ou interruption ?** Pas de reprise interne.

### Bloc 13 — Temps émulé et ordonnancement

- **Les cycles sont-ils comptés une seule fois, sans oubli ni double débit ?** Aucun cycle débité dans RenderLine ; UpdateGraphics compte les lignes.

- **Les reliquats et dépassements sont-ils conservés correctement ?** Aucune modification de la comptabilité de ligne.

- **Recalcule-t-on inutilement les prochaines échéances ?** Pas d’échéance calculée.

- **Des barrières logicielles imposent-elles des sorties ou attentes évitables ?** Pas d’attente.

- **Les événements sont-ils délivrés au bon moment et dans le bon ordre ?** Pas d’interruption déclenchée ici.

- **La taille d’un bloc est-elle artificiellement confondue avec un quantum indivisible ?** width est une largeur de ligne, pas un quantum CPU.

### Bloc 14 — Synchronisation et propriété

- **Chaque état mutable appartient-il à la bonne instance ?** Trace, carte et pixels appartiennent à l’instance.

- **Les puces restent-elles sur le thread machine dans le mode retenu ?** Aucun thread choisi.

- **Y a-t-il des verrous, opérations atomiques ou attentes inutiles sur des données exclusivement locales ?** Pas de verrou ou atomique.

- **Des ressources sont-elles acquises et libérées à répétition sans changement de propriétaire ?** Pas de ressource acquise.

- **Les échanges entre threads ont-ils une publication et une consommation clairement définies ?** Appel synchrone ; la machine garde la responsabilité d’exécution exclusive.

### Bloc 15 — Dépendances et possibilités de traitement groupé

- **Quelles opérations dépendent réellement du résultat précédent ?** Coordonnées et destination du pixel suivant dépendent du précédent ; les données RAM peuvent se recouvrir.

- **Quelles opérations indépendantes sont inutilement sérialisées ?** Aucune sérialisation extérieure ajoutée.

- **Peut-on regrouper ou vectoriser certains calculs sans changer leurs résultats ?** Paramètres invariants regroupés ; pas de vectorisation qui changerait l’ordre observable des accès RAM.

- **Peut-on différer une publication jusqu’à sa consommation effective ?** L’écriture pixel reste immédiate.

- **Les changements préservent-ils les arrondis, saturations, débordements et effets matériels ?** Expressions de coordonnées, masques, parités et priorité conservées ; les nouvelles constantes ont les mêmes valeurs.

### Bloc 16 — Contrats des helpers et du dynarec

- **Les lectures, écritures et effets déclarés correspondent-ils au traitement réel ?** Pas de déclaration d’effet dynarec.

- **Des effets trop larges détruisent-ils inutilement les valeurs conservées ?** Pas d’invalidation native.

- **Les continuations et sorties reprennent-elles au bon endroit, sans refaire un effet déjà appliqué ?** Pas de continuation.

- **Les changements de contexte provoquent-ils des sorties nécessaires ou artificielles ?** Pas de changement de contexte natif.

- **Des replis interprétés subsistent-ils pour compenser une limite logicielle évitable ?** Pas de repli.

### Bloc 17 — Cycle de vie et ressources

- **Initialisation, reset, restauration et arrêt rétablissent-ils des états cohérents ?** La trace avance de quatre mots même pour width nul, comme avant ; retour avant acquisition de MapPointer pour conserver ce cas.

- **Les abonnements, handles, mappings et buffers sont-ils libérés exactement une fois ?** Aucune ressource détenue.

- **Des caches sont-ils vidés alors que leur contenu reste valide ?** Aucune table vidée.

- **Un reset partiel détruit-il inutilement des ressources coûteuses ?** Aucune réallocation.

- **Une ancienne référence peut-elle survivre à une reconfiguration ?** Les vues sont locales ; aucun nouveau pointeur conservé entre reconfigurations.

### Bloc 18 — Erreurs et diagnostics

- **Les exceptions sont-elles utilisées comme contrôle de flux fréquent ?** Aucune exception explicite de contrôle courant.

- **Les erreurs sont-elles avalées, transformées en succès ou masquées par un repli ?** Pas de repli masquant une erreur.

- **Les journaux construisent-ils des chaînes ou parcourent-ils des données dans le chemin courant ?** Pas de log.

- **Les contrôles identiques sont-ils répétés à plusieurs couches sans changement intermédiaire ?** Les tests de coordonnées restent par pixel ; pas de validation globale ajoutée.

- **Les validations nécessaires sont-elles placées au bon niveau ?** Les paramètres proviennent de Start/restauration ; aucune nouvelle validation de contexte inventée dans le renderer.

### Bloc 19 — Cohérence après réorganisation

- **Tous les appelants, namespaces, références et projets suivent-ils les déplacements ?** Signature privée et appelant conservés ; constantes dans le même type partiel.

- **Les anciens chemins et doublons sont-ils effectivement retirés ?** Calculs redondants retirés de la boucle ; aucune ancienne méthode créée.

- **Les contrats publics restent-ils cohérents et limités au nécessaire ?** Aucune API publique supplémentaire.

- **La documentation décrit-elle le fonctionnement conservé ?** Rapport décrit les lectures évitées, sans temps mesuré ni gain FPS ; aucun test ou build exécuté.

## Correction de durée du démarrage graphique

La formule C de `gfx_start` dans [Genesis Plus GX, core/cd_hw/gfx.c](https://github.com/ekeeke/Genesis-Plus-GX/blob/master/core/cd_hw/gfx.c) calcule `12 * (4 + 2 * largeur + ((largeur + (décalage & 3) + 3) >> 2))`, avec la largeur déjà masquée sur neuf bits. La transcription C# du MCE regroupait différemment multiplications, additions et masques. La correction remet ces parenthèses explicitement et ne change pas les quatre modes graphiques ni les accès RAM. Le fork GenesisPlusGXCS, qui possède la même ancienne transcription, n’a pas été modifié conformément au périmètre. Aucun test ni build exécuté ; aucune amélioration de FPS déduite de ce changement de temps émulé.

## Fichier : Services/Graphics/Mce.Graphics.Start.cs

### Bloc 1 — Responsabilité et emplacement

- **Le fichier représente-t-il une responsabilité clairement définie ?** Oui : démarrer une opération graphique et préparer son contexte.

- **Appartient-il à la machine, à une puce, à un module intégré ou à un service commun ?** Moteur graphique intégré au MCE.

- **Contient-il des comportements propres à d’autres machines qui devraient être séparés ?** Aucune connaissance de fichier média ou de machine concrète.

- **Respecte-t-il les API publiques et le sens des dépendances ?** Le démarrage est déclenché par le registre MCE ; le point d’entrée public appartient à la puce.

### Bloc 2 — Utilité réelle

- **Le fichier et ses méthodes sont-ils effectivement utilisés ?** WriteSubWord appelle maintenant Start au registre de déclenchement ; les écritures byte correspondantes passent par WriteSubWord.

- **Existe-t-il une ancienne implémentation, un chemin abandonné ou une fonctionnalité dupliquée ?** Start était un relais vers StartGraphics : une seule méthode contient désormais le traitement.

- **Certains paramètres, champs, résultats ou calculs ne servent-ils plus ?** Largeur et décalage sont lus une fois et servent au calcul de durée et au placement du buffer.

- **Les variantes et conditions de compilation ont-elles encore un consommateur ?** Les quatre combinaisons de tailles de carte/stamp ont des paramètres distincts.

### Bloc 3 — Découpage et nommage

- **Le nom décrit-il précisément le contenu ?** Oui : Mce.Graphics.Start.

- **Les méthodes regroupées travaillent-elles sur la même responsabilité ?** Préparation de trace, carte, buffer et durée de la même opération.

- **Certains fichiers fragmentent-ils artificiellement une seule opération ?** Relais Start/StartGraphics fusionné.

- **Les namespaces, noms de types et visibilité correspondent-ils à leur propriétaire ?** Start reste public dans Mce ; ancien helper privé retiré.

- **Les fichiers sont-ils rangés dans les dossiers correspondant à leur responsabilité ?** Dans Services/Graphics ; valeurs nommées dans Constants.

- **Les textes et valeurs en brut sont-ils isolés dans des ressources ou des constantes ?** Registres, masques, décalages et coûts sont désormais nommés ; les numéros de cas identifient les quatre modes.

- **Les traductions sont-elles existantes pour tous les textes visibles par l’utilisateur ainsi que pour les messages d’erreur et de log ?** Aucun texte visible ; aucune traduction nouvelle.

### Bloc 4 — Parcours complet des appels

- **Qui appelle cette méthode, combien de fois et pour quelle quantité de travail ?** Écriture du registre de trace 0x66 via WriteSubWord, avec SubCycles ; byte transmis via le même chemin word.

- **Traverse-t-on des wrappers, interfaces, delegates ou conversions successifs sans nécessité ?** Un seul traitement au lieu du relais privé.

- **Une opération est-elle envoyée au mauvais composant, puis reroutée ?** Le MCE prépare son état ; pas de reroutage machine.

- **Plusieurs chemins réalisent-ils la même opération différemment ?** Les deux largeurs d’écriture convergent vers le même démarrage.

- **Les callbacks provoquent-ils des retours ou des appels réentrants inattendus ?** Aucun callback dans Start.

### Bloc 5 — Méthodes et traitements

- **Les préconditions et effets sont-ils clairement identifiables ?** Prépare la trace alignée, choisit les quatre modes, configure le buffer, mémorise le cycle et positionne busy.

- **Plusieurs méthodes ne font-elles que transmettre les mêmes arguments ?** Relais sans effet supprimé.

- **Peut-on fusionner un enchaînement toujours exécuté ensemble ?** Paramètres préparés dans une seule méthode.

- **À l’inverse, un traitement fréquent embarque-t-il des cas rares qui devraient être isolés ?** Les quatre modes ne sont traités qu’au démarrage.

- **Les valeurs retournées évitent-elles de refaire une recherche ou un calcul ?** Les valeurs préparées sont conservées dans _graphicsState pour Update/RenderLine.

### Bloc 6 — Boucles et progression

- **Chaque boucle produit-elle une progression utile ?** Pas de boucle.

- **Recommence-t-elle un parcours déjà effectué ?** Pas de parcours.

- **Contient-elle des recherches imbriquées, scans complets ou recalculs évitables ?** Pas de recherche.

- **Les bornes, sorties, reprises et compteurs sont-ils corrects ?** Trace masquée sur 0x3fff8 ; carte alignée selon le mode ; largeur masquée sur neuf bits.

- **Une liste est-elle reparcourue pour retrouver une information déjà disponible ?** Pas de liste.

### Bloc 7 — Fréquence et regroupement du travail

- **Le traitement est-il exécuté par instruction, accès mémoire, échantillon, ligne ou image ?** Par déclenchement graphique, pas par pixel.

- **Cette granularité est-elle nécessaire ?** Oui.

- **Peut-on préparer une fois puis traiter plusieurs éléments ?** Prépare les paramètres communs à toutes les lignes.

- **Les initialisations, acquisitions et validations stables peuvent-elles vivre pendant tout le lot ?** Largeur et décalage sont lus une fois dans Start ; les tables existantes restent réutilisées.

- **Les frontières de lot préservent-elles les interactions matérielles attendues ?** Aucune nouvelle frontière temporelle ; le cycle de départ reste SubCycles.

### Bloc 8 — Calculs et états redondants

- **Recalcule-t-on une valeur dont les entrées n’ont pas changé ?** Les calculs de mode et de durée restent exécutés au démarrage.

- **Relit-on plusieurs fois les mêmes registres, propriétés ou configurations ?** Suppression des relectures du registre largeur et décalage dans la formule.

- **Maintient-on plusieurs copies d’une information sans nécessité ?** Aucune copie RAM créée.

- **Les recalculs et notifications sont-ils déclenchés uniquement par les changements pertinents ?** Le flag busy est positionné à la fin de la préparation.

- **Les états dérivés sont-ils invalidés précisément ?** Pas de cache supplémentaire entre opérations.

### Bloc 9 — Accès mémoire et bus

- **La RAM ordinaire emprunte-t-elle un chemin direct approprié ?** Vues directes sur _wordRam2M.

- **Les accès aux registres matériels conservent-ils leurs effets ?** L’écriture de déclenchement est conservée avant Start ; busy positionné après préparation.

- **Les traductions d’adresse, masques, miroirs, alignements et tailles sont-ils corrects ?** Les quatre masques de carte et celui de trace gardent leurs valeurs de référence ; buffer et offset conservent leurs masques.

- **Les lectures ou écritures sont-elles répétées, fractionnées ou converties inutilement ?** Aucune copie RAM ni accès pixel dans Start.

- **Les transferts contigus peuvent-ils utiliser les opérations par blocs existantes ?** Aucun transfert.

### Bloc 10 — Copies, conversions et allocations

- **Existe-t-il des copies de buffers ou d’état évitables ?** Aucune copie de buffer.

- **Les conversions de types, formats ou boutismes sont-elles répétées ?** Casts et unité d’adresse conservés ; la correction concerne les parenthèses du coût, pas le boutisme.

- **Des tableaux, listes, delegates ou objets sont-ils créés dans les chemins fréquents ?** Vues ArrayPointer locales de type ref struct ; aucune allocation heap.

- **Les capacités et buffers sont-ils réutilisés correctement ?** Réutilise l’état et la RAM existants.

- **Un résultat peut-il être écrit directement dans sa destination finale ?** Les paramètres sont écrits directement dans l’état graphique final.

### Bloc 11 — Caches et réutilisation

- **Les clés représentent-elles toutes les conditions nécessaires, sans variations artificielles ?** Pas de cache de traduction.

- **Recherche-t-on les données ou traductions existantes avant de les reconstruire ?** Tables existantes conservées.

- **Des entrées identiques ou des régions recouvrantes dupliquent-elles le stockage ?** Pas de stockage dupliqué.

- **Les invalidations sont-elles trop larges ou trop fréquentes ?** Pas d’invalidation.

- **Les évictions provoquent-elles un cycle de reconstruction du travail encore utile ?** Pas d’éviction.

- **Les index correspondent-ils aux éléments réellement disponibles ?** Le mode extrait vaut 0..3 ; les quatre cas sont couverts.

### Bloc 12 — Files, FIFO et saturation

- **Capacités, occupation, producteurs et consommateurs sont-ils cohérents ?** Pas de FIFO.

- **Une saturation entraîne-t-elle une perte silencieuse, un écrasement ou une boucle ?** Pas de saturation.

- **Les données consommées sont-elles retirées exactement une fois ?** Pas de consommation différée.

- **Les données en attente conservent-elles leur ordre et leur durée de vie ?** Pas de file.

- **Les traitements reprennent-ils correctement après saturation, annulation ou interruption ?** Pas de reprise.

### Bloc 13 — Temps émulé et ordonnancement

- **Les cycles sont-ils comptés une seule fois, sans oubli ni double débit ?** Correction : formule remise à celle de gfx_start C, avec largeur masquée avant multiplication et offset masqué avant addition ; la transcription précédente regroupait différemment ces opérations.

- **Les reliquats et dépassements sont-ils conservés correctement ?** Le cycle de départ est conservé ; Update gère ensuite le dépassement de ligne.

- **Recalcule-t-on inutilement les prochaines échéances ?** Coût calculé une fois par opération, pas à chaque pixel.

- **Des barrières logicielles imposent-elles des sorties ou attentes évitables ?** Pas de barrière.

- **Les événements sont-ils délivrés au bon moment et dans le bon ordre ?** Busy n’est positionné qu’après préparation ; l’interruption reste dans Update.

- **La taille d’un bloc est-elle artificiellement confondue avec un quantum indivisible ?** CyclesPerLine exprime un coût de ligne graphique, pas un quantum CPU.

### Bloc 14 — Synchronisation et propriété

- **Chaque état mutable appartient-il à la bonne instance ?** État de l’instance.

- **Les puces restent-elles sur le thread machine dans le mode retenu ?** Aucun thread choisi.

- **Y a-t-il des verrous, opérations atomiques ou attentes inutiles sur des données exclusivement locales ?** Pas de verrou.

- **Des ressources sont-elles acquises et libérées à répétition sans changement de propriétaire ?** Pas de ressource acquise.

- **Les échanges entre threads ont-ils une publication et une consommation clairement définies ?** Appel de registre synchrone ; la machine garde l’exclusivité d’exécution.

### Bloc 15 — Dépendances et possibilités de traitement groupé

- **Quelles opérations dépendent réellement du résultat précédent ?** Mode choisi avant la vue de carte ; largeur/offset disponibles avant le coût.

- **Quelles opérations indépendantes sont inutilement sérialisées ?** Aucun traitement externe sérialisé.

- **Peut-on regrouper ou vectoriser certains calculs sans changer leurs résultats ?** Pas de calcul par pixel ici ; pas de SIMD utile au démarrage.

- **Peut-on différer une publication jusqu’à sa consommation effective ?** Busy reste publié à la fin.

- **Les changements préservent-ils les arrondis, saturations, débordements et effets matériels ?** Les calculs RAM restent équivalents ; seul le coût mal parenthésé est corrigé selon la source C citée.

### Bloc 16 — Contrats des helpers et du dynarec

- **Les lectures, écritures et effets déclarés correspondent-ils au traitement réel ?** Pas de déclaration d’effet dynarec.

- **Des effets trop larges détruisent-ils inutilement les valeurs conservées ?** Pas d’invalidation native ajoutée.

- **Les continuations et sorties reprennent-elles au bon endroit, sans refaire un effet déjà appliqué ?** Pas de continuation.

- **Les changements de contexte provoquent-ils des sorties nécessaires ou artificielles ?** Pas de contexte natif.

- **Des replis interprétés subsistent-ils pour compenser une limite logicielle évitable ?** Pas de repli.

### Bloc 17 — Cycle de vie et ressources

- **Initialisation, reset, restauration et arrêt rétablissent-ils des états cohérents ?** Chaque démarrage remplace trace, carte, paramètres et durée de l’opération précédente.

- **Les abonnements, handles, mappings et buffers sont-ils libérés exactement une fois ?** Aucune ressource détenue.

- **Des caches sont-ils vidés alors que leur contenu reste valide ?** Aucune table vidée.

- **Un reset partiel détruit-il inutilement des ressources coûteuses ?** Pas de destruction.

- **Une ancienne référence peut-elle survivre à une reconfiguration ?** Les vues restent dans la même RAM propre à l’instance.

### Bloc 18 — Erreurs et diagnostics

- **Les exceptions sont-elles utilisées comme contrôle de flux fréquent ?** Aucune exception explicite de contrôle courant.

- **Les erreurs sont-elles avalées, transformées en succès ou masquées par un repli ?** Pas de repli.

- **Les journaux construisent-ils des chaînes ou parcourent-ils des données dans le chemin courant ?** Pas de log.

- **Les contrôles identiques sont-ils répétés à plusieurs couches sans changement intermédiaire ?** Masques appliqués aux champs avant leur utilisation.

- **Les validations nécessaires sont-elles placées au bon niveau ?** Les paramètres proviennent des registres ; aucune validation arbitraire de média.

### Bloc 19 — Cohérence après réorganisation

- **Tous les appelants, namespaces, références et projets suivent-ils les déplacements ?** WriteSubWord appelle Start ; signature publique conservée.

- **Les anciens chemins et doublons sont-ils effectivement retirés ?** StartGraphics retiré.

- **Les contrats publics restent-ils cohérents et limités au nécessaire ?** Une seule API publique de démarrage, inchangée.

- **La documentation décrit-elle le fonctionnement conservé ?** Formule et source C consignées dans ce rapport ; GenesisPlusGXCS inchangé ; aucun test, build ou gain FPS revendiqué.

## Fichier : Services/Graphics/Mce.Graphics.Update.cs

### Bloc 1 — Responsabilité et emplacement

- **Le fichier représente-t-il une responsabilité clairement définie ?** Oui : avancer le moteur graphique jusqu’au cycle demandé.

- **Appartient-il à la machine, à une puce, à un module intégré ou à un service commun ?** Service du module graphique intégré à MCE.

- **Contient-il des comportements propres à d’autres machines qui devraient être séparés ?** Aucune instance machine ou d’une autre puce.

- **Respecte-t-il les API publiques et le sens des dépendances ?** Update reste l’API publique ; synchronisation CPU/IRQ via IMceBus.

### Bloc 2 — Utilité réelle

- **Le fichier et ses méthodes sont-ils effectivement utilisés ?** Scd.Update et les changements de contrôle mémoire l’appellent lorsque l’opération graphique est active.

- **Existe-t-il une ancienne implémentation, un chemin abandonné ou une fonctionnalité dupliquée ?** Relais UpdateGraphics supprimé ; une seule implémentation Update.

- **Certains paramètres, champs, résultats ou calculs ne servent-ils plus ?** Tous les compteurs servent ; largeur et coût de ligne sont désormais lus une fois.

- **Les variantes et conditions de compilation ont-elles encore un consommateur ?** La branche Word RAM attribuée au CPU principal conserve la suspension graphique.

### Bloc 3 — Découpage et nommage

- **Le nom décrit-il précisément le contenu ?** Oui : Mce.Graphics.Update.

- **Les méthodes regroupées travaillent-elles sur la même responsabilité ?** Avance temporelle, fin d’opération et rendu des lignes correspondantes.

- **Certains fichiers fragmentent-ils artificiellement une seule opération ?** Relais privé fusionné dans Update.

- **Les namespaces, noms de types et visibilité correspondent-ils à leur propriétaire ?** Mce et namespace conservés, RenderLine reste privé.

- **Les fichiers sont-ils rangés dans les dossiers correspondant à leur responsabilité ?** Dans Services/Graphics ; valeurs nommées dans Constants.

- **Les textes et valeurs en brut sont-ils isolés dans des ressources ou des constantes ?** Registres, mode mémoire, polling, IRQ et avance de ligne utilisent des constantes privées.

- **Les traductions sont-elles existantes pour tous les textes visibles par l’utilisateur ainsi que pour les messages d’erreur et de log ?** Aucun texte visible.

### Bloc 4 — Parcours complet des appels

- **Qui appelle cette méthode, combien de fois et pour quelle quantité de travail ?** La machine appelle Update en fin de tranche ; les écritures mémoire le demandent avant transfert de propriété Word RAM.

- **Traverse-t-on des wrappers, interfaces, delegates ou conversions successifs sans nécessité ?** Le relais UpdateGraphics a été retiré.

- **Une opération est-elle envoyée au mauvais composant, puis reroutée ?** Les opérations CPU passent par le bus de machine, sans référence de puce CPU dans MCE.

- **Plusieurs chemins réalisent-ils la même opération différemment ?** Les trois appelants convergent vers Update.

- **Les callbacks provoquent-ils des retours ou des appels réentrants inattendus ?** Les callbacks de fin sont conservés avant le rendu ; Scd.UpdateSubIrq pose la ligne IRQ du CPU et ne lance pas son exécution.

### Bloc 5 — Méthodes et traitements

- **Les préconditions et effets sont-ils clairement identifiables ?** Mode RAM principal : seul le compteur est resynchronisé ; sinon avance positive et coût préparé par Start.

- **Plusieurs méthodes ne font-elles que transmettre les mêmes arguments ?** Update ne relaie plus vers une seconde méthode.

- **Peut-on fusionner un enchaînement toujours exécuté ensemble ?** Calcul des lignes retenues et mise à jour des compteurs regroupés avant la branche de fin.

- **À l’inverse, un traitement fréquent embarque-t-il des cas rares qui devraient être isolés ?** Réveil CPU et IRQ restent seulement dans la branche terminée.

- **Les valeurs retournées évitent-elles de refaire une recherche ou un calcul ?** remainingLines et requestedLines sont utilisés directement sans recherche répétée.

### Bloc 6 — Boucles et progression

- **Chaque boucle produit-elle une progression utile ?** Chaque tour rend une ligne et avance BufferStart.

- **Recommence-t-elle un parcours déjà effectué ?** Pas de parcours des lignes déjà rendues.

- **Contient-elle des recherches imbriquées, scans complets ou recalculs évitables ?** Largeur récupérée une fois après les callbacks, pas à chaque ligne.

- **Les bornes, sorties, reprises et compteurs sont-ils corrects ?** Nombre de lignes limité au byte de hauteur restant ; loop diminue lines jusqu’à zéro.

- **Une liste est-elle reparcourue pour retrouver une information déjà disponible ?** Pas de liste.

### Bloc 7 — Fréquence et regroupement du travail

- **Le traitement est-il exécuté par instruction, accès mémoire, échantillon, ligne ou image ?** Par échéance machine, puis par ligne graphique.

- **Cette granularité est-elle nécessaire ?** Oui : coût de ligne et hauteur déterminent le lot.

- **Peut-on préparer une fois puis traiter plusieurs éléments ?** Les lignes d’une même avance utilisent la largeur commune.

- **Les initialisations, acquisitions et validations stables peuvent-elles vivre pendant tout le lot ?** Coût de ligne et largeur conservés localement durant le lot.

- **Les frontières de lot préservent-elles les interactions matérielles attendues ?** Ordre de fin conservé : compteurs, busy, réveil CPU, IRQ, puis rendu.

### Bloc 8 — Calculs et états redondants

- **Recalcule-t-on une valeur dont les entrées n’ont pas changé ?** Les mises à jour de hauteur et cycles, auparavant dupliquées dans deux branches, sont communes.

- **Relit-on plusieurs fois les mêmes registres, propriétés ou configurations ?** Lectures du coût et de la largeur sorties des usages répétés.

- **Maintient-on plusieurs copies d’une information sans nécessité ?** Aucun état parallèle ajouté.

- **Les recalculs et notifications sont-ils déclenchés uniquement par les changements pertinents ?** IRQ et réveil uniquement à la fin atteinte.

- **Les états dérivés sont-ils invalidés précisément ?** Pas de nouveau cache persistant.

### Bloc 9 — Accès mémoire et bus

- **La RAM ordinaire emprunte-t-elle un chemin direct approprié ?** RenderLine utilise la RAM directe ; Update ne copie pas les pixels.

- **Les accès aux registres matériels conservent-ils leurs effets ?** Les effets de fin sur busy et IRQ sont conservés.

- **Les traductions d’adresse, masques, miroirs, alignements et tailles sont-ils corrects ?** Masque de largeur sur neuf bits ; attribution Word RAM masquée par les mêmes bits qu’avant.

- **Les lectures ou écritures sont-elles répétées, fractionnées ou converties inutilement ?** Aucun transfert RAM dans cette méthode.

- **Les transferts contigus peuvent-ils utiliser les opérations par blocs existantes ?** Le regroupement concerne les lignes ; RenderLine conserve l’ordre par pixel.

### Bloc 10 — Copies, conversions et allocations

- **Existe-t-il des copies de buffers ou d’état évitables ?** Aucune copie.

- **Les conversions de types, formats ou boutismes sont-elles répétées ?** Calcul du delta en int unchecked et compteur en uint conservés.

- **Des tableaux, listes, delegates ou objets sont-ils créés dans les chemins fréquents ?** Aucune allocation dans Update ; dispatch CPU éventuel dans le raccordement machine.

- **Les capacités et buffers sont-ils réutilisés correctement ?** État et RAM réutilisés.

- **Un résultat peut-il être écrit directement dans sa destination finale ?** Compteurs finaux mis à jour directement.

### Bloc 11 — Caches et réutilisation

- **Les clés représentent-elles toutes les conditions nécessaires, sans variations artificielles ?** Pas de cache.

- **Recherche-t-on les données ou traductions existantes avant de les reconstruire ?** Les paramètres sont relus à chaque Update.

- **Des entrées identiques ou des régions recouvrantes dupliquent-elles le stockage ?** Pas de stockage dupliqué.

- **Les invalidations sont-elles trop larges ou trop fréquentes ?** Pas d’invalidation.

- **Les évictions provoquent-elles un cycle de reconstruction du travail encore utile ?** Pas d’éviction.

- **Les index correspondent-ils aux éléments réellement disponibles ?** Hauteur restante borne le nombre de lignes rendues.

### Bloc 12 — Files, FIFO et saturation

- **Capacités, occupation, producteurs et consommateurs sont-ils cohérents ?** Pas de FIFO.

- **Une saturation entraîne-t-elle une perte silencieuse, un écrasement ou une boucle ?** Pas de saturation.

- **Les données consommées sont-elles retirées exactement une fois ?** Chaque ligne retenue est consommée une fois.

- **Les données en attente conservent-elles leur ordre et leur durée de vie ?** Ordre des lignes inchangé.

- **Les traitements reprennent-ils correctement après saturation, annulation ou interruption ?** L’appel suivant part du compteur et de BufferStart avancés.

### Bloc 13 — Temps émulé et ordonnancement

- **Les cycles sont-ils comptés une seule fois, sans oubli ni double débit ?** Cycles avancés une seule fois de lines * cyclesPerLine ; suspension RAM resynchronise sans rendre.

- **Les reliquats et dépassements sont-ils conservés correctement ?** Le calcul arrondi vers le haut et le compteur pouvant dépasser le cycle demandé restent ceux de la référence.

- **Recalcule-t-on inutilement les prochaines échéances ?** Coût préparé par Start, pas recalculé dans Update.

- **Des barrières logicielles imposent-elles des sorties ou attentes évitables ?** Pas d’attente ajoutée ; réveil seulement si le CPU pollait le statut graphique.

- **Les événements sont-ils délivrés au bon moment et dans le bon ordre ?** La fin et l’IRQ restent publiées avant le lot rendu, ordre préexistant conservé.

- **La taille d’un bloc est-elle artificiellement confondue avec un quantum indivisible ?** La ligne graphique reste l’unité de coût ; aucun quantum CPU ajouté.

### Bloc 14 — Synchronisation et propriété

- **Chaque état mutable appartient-il à la bonne instance ?** État de l’instance.

- **Les puces restent-elles sur le thread machine dans le mode retenu ?** Pas de thread choisi ; le bus rejoint le propriétaire CPU lorsque nécessaire.

- **Y a-t-il des verrous, opérations atomiques ou attentes inutiles sur des données exclusivement locales ?** Aucun verrou local ajouté.

- **Des ressources sont-elles acquises et libérées à répétition sans changement de propriétaire ?** Aucune ressource acquise.

- **Les échanges entre threads ont-ils une publication et une consommation clairement définies ?** Publication IRQ assurée par le raccordement ; pas de file ajoutée à MCE.

### Bloc 15 — Dépendances et possibilités de traitement groupé

- **Quelles opérations dépendent réellement du résultat précédent ?** Les lignes successives dépendent de trace et BufferStart ; les compteurs précèdent les callbacks.

- **Quelles opérations indépendantes sont inutilement sérialisées ?** Aucune sérialisation extérieure nouvelle.

- **Peut-on regrouper ou vectoriser certains calculs sans changer leurs résultats ?** Travail invariant préparé une fois ; aucune vectorisation du rendu ordonné.

- **Peut-on différer une publication jusqu’à sa consommation effective ?** Les publications de fin gardent leur position existante.

- **Les changements préservent-ils les arrondis, saturations, débordements et effets matériels ?** Delta, arrondi, casts byte/uint et débordements unchecked sont conservés.

### Bloc 16 — Contrats des helpers et du dynarec

- **Les lectures, écritures et effets déclarés correspondent-ils au traitement réel ?** Pas de déclaration d’effet dynarec.

- **Des effets trop larges détruisent-ils inutilement les valeurs conservées ?** Pas d’invalidation native.

- **Les continuations et sorties reprennent-elles au bon endroit, sans refaire un effet déjà appliqué ?** Pas de continuation.

- **Les changements de contexte provoquent-ils des sorties nécessaires ou artificielles ?** Pas de changement de contexte natif imposé.

- **Des replis interprétés subsistent-ils pour compenser une limite logicielle évitable ?** Pas de repli interprété.

### Bloc 17 — Cycle de vie et ressources

- **Initialisation, reset, restauration et arrêt rétablissent-ils des états cohérents ?** Start prépare cyclesPerLine avant une opération active ; Reset et restauration demeurent distincts.

- **Les abonnements, handles, mappings et buffers sont-ils libérés exactement une fois ?** Aucun handle, buffer ou abonnement détenu.

- **Des caches sont-ils vidés alors que leur contenu reste valide ?** Tables conservées.

- **Un reset partiel détruit-il inutilement des ressources coûteuses ?** Pas de réallocation.

- **Une ancienne référence peut-elle survivre à une reconfiguration ?** Aucune vue conservée par Update entre ses appels.

### Bloc 18 — Erreurs et diagnostics

- **Les exceptions sont-elles utilisées comme contrôle de flux fréquent ?** Aucune exception explicite de contrôle courant.

- **Les erreurs sont-elles avalées, transformées en succès ou masquées par un repli ?** Pas de fallback ; le coût nul d’un état non démarré n’est pas masqué par une durée inventée.

- **Les journaux construisent-ils des chaînes ou parcourent-ils des données dans le chemin courant ?** Pas de log.

- **Les contrôles identiques sont-ils répétés à plusieurs couches sans changement intermédiaire ?** Les conditions de mode et delta sont évaluées une fois par appel.

- **Les validations nécessaires sont-elles placées au bon niveau ?** Update attend le contexte d’une opération démarrée ; Start établit le coût ; la validation d’un contexte restauré relève de LoadContext.

### Bloc 19 — Cohérence après réorganisation

- **Tous les appelants, namespaces, références et projets suivent-ils les déplacements ?** API publique conservée et deux appels privés changés vers Update.

- **Les anciens chemins et doublons sont-ils effectivement retirés ?** UpdateGraphics n’existe plus dans MCE.

- **Les contrats publics restent-ils cohérents et limités au nécessaire ?** Aucune nouvelle API.

- **La documentation décrit-elle le fonctionnement conservé ?** Regroupement et ordre de fin consignés ; aucun build ou test exécuté, aucun gain chiffré annoncé.

## Fichier : Services/Interrupts/Mce.Interrupt.Acknowledge.cs

### Bloc 1 — Responsabilité et emplacement

- **Le fichier représente-t-il une responsabilité clairement définie ?** Oui : acquitter une interruption MCE et republier le niveau restant.

- **Appartient-il à la machine, à une puce, à un module intégré ou à un service commun ?** Service d’interruptions de la puce.

- **Contient-il des comportements propres à d’autres machines qui devraient être séparés ?** Aucun calcul de vecteur CPU à conserver dans MCE.

- **Respecte-t-il les API publiques et le sens des dépendances ?** La machine raccorde le signal d’acquittement ; le CPU calcule son propre autovecteur.

### Bloc 2 — Utilité réelle

- **Le fichier et ses méthodes sont-ils effectivement utilisés ?** Appelé par la callback Action<uint> du MegaCdCpuBus et les tests existants.

- **Existe-t-il une ancienne implémentation, un chemin abandonné ou une fonctionnalité dupliquée ?** Ancien résultat -1 non consommé par la route CPU : retiré.

- **Certains paramètres, champs, résultats ou calculs ne servent-ils plus ?** level sélectionne le bit pending et le cas IRQ principale ; aucun résultat inutile ne subsiste.

- **Les variantes et conditions de compilation ont-elles encore un consommateur ?** Pas de variante.

### Bloc 3 — Découpage et nommage

- **Le nom décrit-il précisément le contenu ?** Oui : Mce.Interrupt.Acknowledge.

- **Les méthodes regroupées travaillent-elles sur la même responsabilité ?** Effacement pending, acquittement IRQ principale et republication du niveau.

- **Certains fichiers fragmentent-ils artificiellement une seule opération ?** Pas de nouveau relais.

- **Les namespaces, noms de types et visibilité correspondent-ils à leur propriétaire ?** Méthode publique void dans Mce ; constantes privées.

- **Les fichiers sont-ils rangés dans les dossiers correspondant à leur responsabilité ?** Dans Services/Interrupts ; nouvelles valeurs nommées dans Constants/Mce.Interrupt.Constants.cs.

- **Les textes et valeurs en brut sont-ils isolés dans des ressources ou des constantes ?** Registres et bits matériels nommés ; la sentinelle logicielle de retour est supprimée.

- **Les traductions sont-elles existantes pour tous les textes visibles par l’utilisateur ainsi que pour les messages d’erreur et de log ?** Aucun texte visible.

### Bloc 4 — Parcours complet des appels

- **Qui appelle cette méthode, combien de fois et pour quelle quantité de travail ?** Le CPU signale l’acquittement via MegaCdCpuBus, qui appelle le MCE par la machine.

- **Traverse-t-on des wrappers, interfaces, delegates ou conversions successifs sans nécessité ?** Le retour int était jeté par Action<uint> ; la route est désormais void de bout en bout.

- **Une opération est-elle envoyée au mauvais composant, puis reroutée ?** Le vecteur appartient au CPU ; MCE ne fournit plus de fausse réponse de vecteur.

- **Plusieurs chemins réalisent-ils la même opération différemment ?** La route CPU et les appels directs de tests utilisent la même méthode.

- **Les callbacks provoquent-ils des retours ou des appels réentrants inattendus ?** UpdateSubIrq pose le niveau sur le propriétaire CPU ; aucun démarrage d’exécution guest.

### Bloc 5 — Méthodes et traitements

- **Les préconditions et effets sont-ils clairement identifiables ?** Retire le bit pending ; pour IRQ2 efface le bit de requête principal ; republie les bits encore actifs et autorisés.

- **Plusieurs méthodes ne font-elles que transmettre les mêmes arguments ?** Aucun relais sans effet.

- **Peut-on fusionner un enchaînement toujours exécuté ensemble ?** Les trois effets gardent leur ordre.

- **À l’inverse, un traitement fréquent embarque-t-il des cas rares qui devraient être isolés ?** La branche IRQ principale n’est exécutée que pour son niveau.

- **Les valeurs retournées évitent-elles de refaire une recherche ou un calcul ?** Le résultat constant inutile a été retiré.

### Bloc 6 — Boucles et progression

- **Chaque boucle produit-elle une progression utile ?** Pas de boucle.

- **Recommence-t-elle un parcours déjà effectué ?** Pas de parcours.

- **Contient-elle des recherches imbriquées, scans complets ou recalculs évitables ?** Pas de recherche.

- **Les bornes, sorties, reprises et compteurs sont-ils corrects ?** Décalage par le niveau fourni par le CPU ; largeur pending byte conservée.

- **Une liste est-elle reparcourue pour retrouver une information déjà disponible ?** Pas de liste.

### Bloc 7 — Fréquence et regroupement du travail

- **Le traitement est-il exécuté par instruction, accès mémoire, échantillon, ligne ou image ?** Une fois par interruption acquittée.

- **Cette granularité est-elle nécessaire ?** Oui.

- **Peut-on préparer une fois puis traiter plusieurs éléments ?** Une opération de masque puis une republication.

- **Les initialisations, acquisitions et validations stables peuvent-elles vivre pendant tout le lot ?** Pas d’acquisition.

- **Les frontières de lot préservent-elles les interactions matérielles attendues ?** La republication suit les deux effacements.

### Bloc 8 — Calculs et états redondants

- **Recalcule-t-on une valeur dont les entrées n’ont pas changé ?** Pas de calcul d’état dérivé coûteux.

- **Relit-on plusieurs fois les mêmes registres, propriétés ou configurations ?** Le masque IRQ est lu pour la republication.

- **Maintient-on plusieurs copies d’une information sans nécessité ?** PendingInterrupts est la source de l’état, sans seconde copie.

- **Les recalculs et notifications sont-ils déclenchés uniquement par les changements pertinents ?** Publication déclenchée par l’acquittement.

- **Les états dérivés sont-ils invalidés précisément ?** Pas de cache.

### Bloc 9 — Accès mémoire et bus

- **La RAM ordinaire emprunte-t-elle un chemin direct approprié ?** Pas d’accès RAM.

- **Les accès aux registres matériels conservent-ils leurs effets ?** Effet sur ResetRegister.High conservé pour IRQ2.

- **Les traductions d’adresse, masques, miroirs, alignements et tailles sont-ils corrects ?** Indices ResetRegister et InterruptMaskRegister dans le tableau de la puce.

- **Les lectures ou écritures sont-elles répétées, fractionnées ou converties inutilement ?** Une lecture/écriture des champs concernés.

- **Les transferts contigus peuvent-ils utiliser les opérations par blocs existantes ?** Pas de transfert.

### Bloc 10 — Copies, conversions et allocations

- **Existe-t-il des copies de buffers ou d’état évitables ?** Pas de copie.

- **Les conversions de types, formats ou boutismes sont-elles répétées ?** Casts byte/uint conservés ; suppression du cast de la sentinelle 0xffffffff.

- **Des tableaux, listes, delegates ou objets sont-ils créés dans les chemins fréquents ?** Aucune allocation dans la méthode.

- **Les capacités et buffers sont-ils réutilisés correctement ?** État existant réutilisé.

- **Un résultat peut-il être écrit directement dans sa destination finale ?** Écrit directement dans les champs finaux.

### Bloc 11 — Caches et réutilisation

- **Les clés représentent-elles toutes les conditions nécessaires, sans variations artificielles ?** Pas de cache.

- **Recherche-t-on les données ou traductions existantes avant de les reconstruire ?** Pas de reconstruction.

- **Des entrées identiques ou des régions recouvrantes dupliquent-elles le stockage ?** Pas de stockage dupliqué.

- **Les invalidations sont-elles trop larges ou trop fréquentes ?** Pas d’invalidation.

- **Les évictions provoquent-elles un cycle de reconstruction du travail encore utile ?** Pas d’éviction.

- **Les index correspondent-ils aux éléments réellement disponibles ?** Le bit correspond au niveau fourni par la callback CPU.

### Bloc 12 — Files, FIFO et saturation

- **Capacités, occupation, producteurs et consommateurs sont-ils cohérents ?** Pas de FIFO.

- **Une saturation entraîne-t-elle une perte silencieuse, un écrasement ou une boucle ?** Pas de saturation.

- **Les données consommées sont-elles retirées exactement une fois ?** Un bit acquitté par appel.

- **Les données en attente conservent-elles leur ordre et leur durée de vie ?** Pas de file.

- **Les traitements reprennent-ils correctement après saturation, annulation ou interruption ?** Pas de reprise.

### Bloc 13 — Temps émulé et ordonnancement

- **Les cycles sont-ils comptés une seule fois, sans oubli ni double débit ?** Aucun cycle débité.

- **Les reliquats et dépassements sont-ils conservés correctement ?** Pas de reliquat.

- **Recalcule-t-on inutilement les prochaines échéances ?** Pas d’échéance.

- **Des barrières logicielles imposent-elles des sorties ou attentes évitables ?** Aucune attente propre à MCE.

- **Les événements sont-ils délivrés au bon moment et dans le bon ordre ?** IRQ republiée après effacement pending et requête principale.

- **La taille d’un bloc est-elle artificiellement confondue avec un quantum indivisible ?** Aucun quantum.

### Bloc 14 — Synchronisation et propriété

- **Chaque état mutable appartient-il à la bonne instance ?** État de l’instance.

- **Les puces restent-elles sur le thread machine dans le mode retenu ?** Le bus pose l’IRQ sur le propriétaire CPU si un dispatch est nécessaire.

- **Y a-t-il des verrous, opérations atomiques ou attentes inutiles sur des données exclusivement locales ?** Pas de verrou MCE.

- **Des ressources sont-elles acquises et libérées à répétition sans changement de propriétaire ?** Pas de ressource.

- **Les échanges entre threads ont-ils une publication et une consommation clairement définies ?** Publication via IMceBus, sans accès direct au CPU depuis la puce.

### Bloc 15 — Dépendances et possibilités de traitement groupé

- **Quelles opérations dépendent réellement du résultat précédent ?** Le niveau restant dépend des effacements précédents.

- **Quelles opérations indépendantes sont inutilement sérialisées ?** Aucune sérialisation extérieure nouvelle.

- **Peut-on regrouper ou vectoriser certains calculs sans changer leurs résultats ?** Quelques masques, pas de vectorisation utile.

- **Peut-on différer une publication jusqu’à sa consommation effective ?** La republication doit rester immédiate pour l’IRQ suivante.

- **Les changements préservent-ils les arrondis, saturations, débordements et effets matériels ?** Casts byte et masques unchecked conservés.

### Bloc 16 — Contrats des helpers et du dynarec

- **Les lectures, écritures et effets déclarés correspondent-ils au traitement réel ?** Pas de déclaration d’effet dynarec.

- **Des effets trop larges détruisent-ils inutilement les valeurs conservées ?** Pas d’invalidation native.

- **Les continuations et sorties reprennent-elles au bon endroit, sans refaire un effet déjà appliqué ?** Pas de continuation.

- **Les changements de contexte provoquent-ils des sorties nécessaires ou artificielles ?** Pas de changement de contexte natif.

- **Des replis interprétés subsistent-ils pour compenser une limite logicielle évitable ?** Pas de repli.

### Bloc 17 — Cycle de vie et ressources

- **Initialisation, reset, restauration et arrêt rétablissent-ils des états cohérents ?** Aucun nouvel état à initialiser ou restaurer.

- **Les abonnements, handles, mappings et buffers sont-ils libérés exactement une fois ?** Pas de ressource détenue.

- **Des caches sont-ils vidés alors que leur contenu reste valide ?** Aucune table vidée.

- **Un reset partiel détruit-il inutilement des ressources coûteuses ?** Aucune destruction.

- **Une ancienne référence peut-elle survivre à une reconfiguration ?** Pas de référence conservée.

### Bloc 18 — Erreurs et diagnostics

- **Les exceptions sont-elles utilisées comme contrôle de flux fréquent ?** Pas d’exception explicite.

- **Les erreurs sont-elles avalées, transformées en succès ou masquées par un repli ?** Pas de repli.

- **Les journaux construisent-ils des chaînes ou parcourent-ils des données dans le chemin courant ?** Pas de log.

- **Les contrôles identiques sont-ils répétés à plusieurs couches sans changement intermédiaire ?** Pas de contrôle répété.

- **Les validations nécessaires sont-elles placées au bon niveau ?** Niveau fourni par le CPU ; aucune nouvelle validation arbitraire de média.

### Bloc 19 — Cohérence après réorganisation

- **Tous les appelants, namespaces, références et projets suivent-ils les déplacements ?** La lambda de Scd était déjà une Action<uint> et reste compatible ; test existant adapté à void.

- **Les anciens chemins et doublons sont-ils effectivement retirés ?** Retour -1 et constantes brutes correspondantes supprimés.

- **Les contrats publics restent-ils cohérents et limités au nécessaire ?** Le contrat public ne retourne plus une valeur sans consommateur ; effet matériel conservé.

- **La documentation décrit-elle le fonctionnement conservé ?** Rapport décrit la signature void ; assertion pending conservée et contrôle IRQ ajouté au test existant, non exécuté.

## Fichier : Constants/Mce.Interrupt.Constants.cs

### Bloc 1 — Responsabilité et emplacement

- **Le fichier représente-t-il une responsabilité clairement définie ?** Oui : niveau, bit de requête et décalage d’encodage IRQ du MCE.

- **Appartient-il à la machine, à une puce, à un module intégré ou à un service commun ?** Constantes privées de la puce.

- **Contient-il des comportements propres à d’autres machines qui devraient être séparés ?** Aucun nom de machine ou de CPU concret.

- **Respecte-t-il les API publiques et le sens des dépendances ?** Aucune dépendance extérieure.

### Bloc 2 — Utilité réelle

- **Le fichier et ses méthodes sont-ils effectivement utilisés ?** Les constantes sont utilisées par AcknowledgeInterrupt et les écritures de contrôle principal.

- **Existe-t-il une ancienne implémentation, un chemin abandonné ou une fonctionnalité dupliquée ?** Pas d’ancienne variante.

- **Certains paramètres, champs, résultats ou calculs ne servent-ils plus ?** Aucune valeur sans consommateur.

- **Les variantes et conditions de compilation ont-elles encore un consommateur ?** Pas de condition de compilation.

### Bloc 3 — Découpage et nommage

- **Le nom décrit-il précisément le contenu ?** Oui : Mce.Interrupt.Constants.

- **Les méthodes regroupées travaillent-elles sur la même responsabilité ?** Une seule responsabilité : acquittement IRQ.

- **Certains fichiers fragmentent-ils artificiellement une seule opération ?** Valeurs cohérentes d’acquittement et de requête dans le dossier Constants.

- **Les namespaces, noms de types et visibilité correspondent-ils à leur propriétaire ?** Constantes privées dans le type partiel Mce.

- **Les fichiers sont-ils rangés dans les dossiers correspondant à leur responsabilité ?** Oui : Constants.

- **Les textes et valeurs en brut sont-ils isolés dans des ressources ou des constantes ?** Toutes les valeurs de ce fichier sont des constantes nommées.

- **Les traductions sont-elles existantes pour tous les textes visibles par l’utilisateur ainsi que pour les messages d’erreur et de log ?** Aucun texte visible.

### Bloc 4 — Parcours complet des appels

- **Qui appelle cette méthode, combien de fois et pour quelle quantité de travail ?** AcknowledgeInterrupt et les écritures principales référencent ces constantes ; aucun appel exécuté par ce fichier.

- **Traverse-t-on des wrappers, interfaces, delegates ou conversions successifs sans nécessité ?** Aucun wrapper.

- **Une opération est-elle envoyée au mauvais composant, puis reroutée ?** Aucune opération envoyée ailleurs.

- **Plusieurs chemins réalisent-ils la même opération différemment ?** Pas de chemin concurrent.

- **Les callbacks provoquent-ils des retours ou des appels réentrants inattendus ?** Aucun callback.

### Bloc 5 — Méthodes et traitements

- **Les préconditions et effets sont-ils clairement identifiables ?** Valeurs compile-time : niveau 2, requête bit 0, priorité décalée de 1.

- **Plusieurs méthodes ne font-elles que transmettre les mêmes arguments ?** Aucune méthode.

- **Peut-on fusionner un enchaînement toujours exécuté ensemble ?** Rien à fusionner.

- **À l’inverse, un traitement fréquent embarque-t-il des cas rares qui devraient être isolés ?** Aucun traitement.

- **Les valeurs retournées évitent-elles de refaire une recherche ou un calcul ?** Aucun résultat calculé.

### Bloc 6 — Boucles et progression

- **Chaque boucle produit-elle une progression utile ?** Pas de boucle.

- **Recommence-t-elle un parcours déjà effectué ?** Pas de parcours.

- **Contient-elle des recherches imbriquées, scans complets ou recalculs évitables ?** Pas de recherche.

- **Les bornes, sorties, reprises et compteurs sont-ils corrects ?** Valeurs identiques à celles remplacées.

- **Une liste est-elle reparcourue pour retrouver une information déjà disponible ?** Pas de liste.

### Bloc 7 — Fréquence et regroupement du travail

- **Le traitement est-il exécuté par instruction, accès mémoire, échantillon, ligne ou image ?** Constantes incorporées dans l’acquittement.

- **Cette granularité est-elle nécessaire ?** Aucune granularité imposée.

- **Peut-on préparer une fois puis traiter plusieurs éléments ?** Pas de travail à préparer.

- **Les initialisations, acquisitions et validations stables peuvent-elles vivre pendant tout le lot ?** Pas d’acquisition.

- **Les frontières de lot préservent-elles les interactions matérielles attendues ?** Aucune frontière de lot.

### Bloc 8 — Calculs et états redondants

- **Recalcule-t-on une valeur dont les entrées n’ont pas changé ?** Pas de recalcul.

- **Relit-on plusieurs fois les mêmes registres, propriétés ou configurations ?** Pas de lecture de configuration.

- **Maintient-on plusieurs copies d’une information sans nécessité ?** Pas de copie d’état.

- **Les recalculs et notifications sont-ils déclenchés uniquement par les changements pertinents ?** Pas de notification.

- **Les états dérivés sont-ils invalidés précisément ?** Pas d’état dérivé.

### Bloc 9 — Accès mémoire et bus

- **La RAM ordinaire emprunte-t-elle un chemin direct approprié ?** Pas d’accès RAM.

- **Les accès aux registres matériels conservent-ils leurs effets ?** Le consommateur conserve ses effets de registre.

- **Les traductions d’adresse, masques, miroirs, alignements et tailles sont-ils corrects ?** Bit et décalage correspondent aux expressions antérieures.

- **Les lectures ou écritures sont-elles répétées, fractionnées ou converties inutilement ?** Aucun accès.

- **Les transferts contigus peuvent-ils utiliser les opérations par blocs existantes ?** Pas de transfert.

### Bloc 10 — Copies, conversions et allocations

- **Existe-t-il des copies de buffers ou d’état évitables ?** Pas de copie.

- **Les conversions de types, formats ou boutismes sont-elles répétées ?** Pas de conversion exécutée ici.

- **Des tableaux, listes, delegates ou objets sont-ils créés dans les chemins fréquents ?** Pas d’allocation.

- **Les capacités et buffers sont-ils réutilisés correctement ?** Pas de buffer.

- **Un résultat peut-il être écrit directement dans sa destination finale ?** Pas de destination.

### Bloc 11 — Caches et réutilisation

- **Les clés représentent-elles toutes les conditions nécessaires, sans variations artificielles ?** Pas de cache.

- **Recherche-t-on les données ou traductions existantes avant de les reconstruire ?** Pas de reconstruction.

- **Des entrées identiques ou des régions recouvrantes dupliquent-elles le stockage ?** Pas de stockage dupliqué.

- **Les invalidations sont-elles trop larges ou trop fréquentes ?** Pas d’invalidation.

- **Les évictions provoquent-elles un cycle de reconstruction du travail encore utile ?** Pas d’éviction.

- **Les index correspondent-ils aux éléments réellement disponibles ?** Aucun index calculé ici.

### Bloc 12 — Files, FIFO et saturation

- **Capacités, occupation, producteurs et consommateurs sont-ils cohérents ?** Pas de FIFO.

- **Une saturation entraîne-t-elle une perte silencieuse, un écrasement ou une boucle ?** Pas de saturation.

- **Les données consommées sont-elles retirées exactement une fois ?** Pas de consommation.

- **Les données en attente conservent-elles leur ordre et leur durée de vie ?** Pas de file.

- **Les traitements reprennent-ils correctement après saturation, annulation ou interruption ?** Pas de reprise.

### Bloc 13 — Temps émulé et ordonnancement

- **Les cycles sont-ils comptés une seule fois, sans oubli ni double débit ?** Pas de cycle.

- **Les reliquats et dépassements sont-ils conservés correctement ?** Pas de reliquat.

- **Recalcule-t-on inutilement les prochaines échéances ?** Pas d’échéance.

- **Des barrières logicielles imposent-elles des sorties ou attentes évitables ?** Pas d’attente.

- **Les événements sont-ils délivrés au bon moment et dans le bon ordre ?** Pas d’événement.

- **La taille d’un bloc est-elle artificiellement confondue avec un quantum indivisible ?** Pas de quantum.

### Bloc 14 — Synchronisation et propriété

- **Chaque état mutable appartient-il à la bonne instance ?** Immuable ; aucun état d’instance ajouté.

- **Les puces restent-elles sur le thread machine dans le mode retenu ?** Pas de thread.

- **Y a-t-il des verrous, opérations atomiques ou attentes inutiles sur des données exclusivement locales ?** Pas de verrou.

- **Des ressources sont-elles acquises et libérées à répétition sans changement de propriétaire ?** Pas de ressource.

- **Les échanges entre threads ont-ils une publication et une consommation clairement définies ?** Pas de publication.

### Bloc 15 — Dépendances et possibilités de traitement groupé

- **Quelles opérations dépendent réellement du résultat précédent ?** Pas de dépendance de calcul.

- **Quelles opérations indépendantes sont inutilement sérialisées ?** Pas de sérialisation.

- **Peut-on regrouper ou vectoriser certains calculs sans changer leurs résultats ?** Pas de calcul à vectoriser.

- **Peut-on différer une publication jusqu’à sa consommation effective ?** Pas de publication différée.

- **Les changements préservent-ils les arrondis, saturations, débordements et effets matériels ?** Valeurs numériques inchangées.

### Bloc 16 — Contrats des helpers et du dynarec

- **Les lectures, écritures et effets déclarés correspondent-ils au traitement réel ?** Pas de helper natif.

- **Des effets trop larges détruisent-ils inutilement les valeurs conservées ?** Pas d’effet déclaré.

- **Les continuations et sorties reprennent-elles au bon endroit, sans refaire un effet déjà appliqué ?** Pas de continuation.

- **Les changements de contexte provoquent-ils des sorties nécessaires ou artificielles ?** Pas de contexte.

- **Des replis interprétés subsistent-ils pour compenser une limite logicielle évitable ?** Pas de repli.

### Bloc 17 — Cycle de vie et ressources

- **Initialisation, reset, restauration et arrêt rétablissent-ils des états cohérents ?** Pas d’initialisation mutable.

- **Les abonnements, handles, mappings et buffers sont-ils libérés exactement une fois ?** Pas de ressource détenue.

- **Des caches sont-ils vidés alors que leur contenu reste valide ?** Pas de cache.

- **Un reset partiel détruit-il inutilement des ressources coûteuses ?** Pas de destruction.

- **Une ancienne référence peut-elle survivre à une reconfiguration ?** Pas de référence.

### Bloc 18 — Erreurs et diagnostics

- **Les exceptions sont-elles utilisées comme contrôle de flux fréquent ?** Pas d’exception.

- **Les erreurs sont-elles avalées, transformées en succès ou masquées par un repli ?** Pas de repli.

- **Les journaux construisent-ils des chaînes ou parcourent-ils des données dans le chemin courant ?** Pas de log.

- **Les contrôles identiques sont-ils répétés à plusieurs couches sans changement intermédiaire ?** Pas de contrôle.

- **Les validations nécessaires sont-elles placées au bon niveau ?** Valeurs compile-time privées.

### Bloc 19 — Cohérence après réorganisation

- **Tous les appelants, namespaces, références et projets suivent-ils les déplacements ?** Même type partiel et namespace ; consommateur raccordé.

- **Les anciens chemins et doublons sont-ils effectivement retirés ?** Pas de doublon créé.

- **Les contrats publics restent-ils cohérents et limités au nécessaire ?** Aucune API publique ajoutée.

- **La documentation décrit-elle le fonctionnement conservé ?** Constantes nommées ; aucune amélioration de vitesse revendiquée.

## Fichier : Services/Memory/Cell/Mce.Cell.Ram.Read.cs

### Bloc 1 — Responsabilité et emplacement

- **Le fichier représente-t-il une responsabilité clairement définie ?** Oui : lecture de la vue cellule des deux banques Word RAM.

- **Appartient-il à la machine, à une puce, à un module intégré ou à un service commun ?** Service mémoire de MCE.

- **Contient-il des comportements propres à d’autres machines qui devraient être séparés ?** Aucune adresse machine ni instance CPU.

- **Respecte-t-il les API publiques et le sens des dépendances ?** La machine utilise les quatre points d’entrée de la puce.

### Bloc 2 — Utilité réelle

- **Le fichier et ses méthodes sont-ils effectivement utilisés ?** Quatre delegates de Scd.Native.Memory raccordés par ApplyMemoryMapping ; tests existants des deux banques.

- **Existe-t-il une ancienne implémentation, un chemin abandonné ou une fonctionnalité dupliquée ?** Les quatre anciennes méthodes privées identiques deux à deux sont remplacées par deux helpers.

- **Certains paramètres, champs, résultats ou calculs ne servent-ils plus ?** address sélectionne table et lane ; bank sélectionne la vue courante.

- **Les variantes et conditions de compilation ont-elles encore un consommateur ?** Deux banques et deux largeurs réellement raccordées.

### Bloc 3 — Découpage et nommage

- **Le nom décrit-il précisément le contenu ?** Oui : Mce.Cell.Ram.Read.

- **Les méthodes regroupées travaillent-elles sur la même responsabilité ?** Les lectures byte et word utilisent la même projection cellule.

- **Certains fichiers fragmentent-ils artificiellement une seule opération ?** Partage par banque sans ajouter de fichier helper.

- **Les namespaces, noms de types et visibilité correspondent-ils à leur propriétaire ?** Quatre API publiques conservées ; helpers privés du même type.

- **Les fichiers sont-ils rangés dans les dossiers correspondant à leur responsabilité ?** Dans Services/Memory/Cell.

- **Les textes et valeurs en brut sont-ils isolés dans des ressources ou des constantes ?** Décalage nommé CellTableAddressShift ; masques, banques et ordre d’octets viennent de Constants.

- **Les traductions sont-elles existantes pour tous les textes visibles par l’utilisateur ainsi que pour les messages d’erreur et de log ?** Aucun texte visible.

### Bloc 4 — Parcours complet des appels

- **Qui appelle cette méthode, combien de fois et pour quelle quantité de travail ?** Les delegates de cartographie appellent les quatre API à chaque lecture cellule.

- **Traverse-t-on des wrappers, interfaces, delegates ou conversions successifs sans nécessité ?** Toujours une entrée publique puis un helper, comme avant ; seul le numéro de banque constant est ajouté.

- **Une opération est-elle envoyée au mauvais composant, puis reroutée ?** La lecture reste dans MCE, propriétaire des banques.

- **Plusieurs chemins réalisent-ils la même opération différemment ?** Les deux banques partagent désormais un helper par largeur.

- **Les callbacks provoquent-ils des retours ou des appels réentrants inattendus ?** Aucun callback dans les lectures.

### Bloc 5 — Méthodes et traitements

- **Les préconditions et effets sont-ils clairement identifiables ?** Traduit l’adresse par table, conserve les lanes puis lit la banque.

- **Plusieurs méthodes ne font-elles que transmettre les mêmes arguments ?** Les entrées publiques sélectionnent la banque pour les delegates existants.

- **Peut-on fusionner un enchaînement toujours exécuté ensemble ?** Deux traitements privés au lieu de quatre corps dupliqués.

- **À l’inverse, un traitement fréquent embarque-t-il des cas rares qui devraient être isolés ?** Les deux largeurs sont distinctes : lane word alignée contre byte avec XOR d’ordre.

- **Les valeurs retournées évitent-elles de refaire une recherche ou un calcul ?** Retourne directement la donnée.

### Bloc 6 — Boucles et progression

- **Chaque boucle produit-elle une progression utile ?** Pas de boucle.

- **Recommence-t-elle un parcours déjà effectué ?** Aucun parcours.

- **Contient-elle des recherches imbriquées, scans complets ou recalculs évitables ?** Un accès à la table, sans recherche.

- **Les bornes, sorties, reprises et compteurs sont-ils corrects ?** Index de table masqué à 0x7fff ; résultat ushort complété par la lane ; word pair, byte dans la banque 128 Kio.

- **Une liste est-elle reparcourue pour retrouver une information déjà disponible ?** Pas de liste.

### Bloc 7 — Fréquence et regroupement du travail

- **Le traitement est-il exécuté par instruction, accès mémoire, échantillon, ligne ou image ?** Par accès à la vue cellule.

- **Cette granularité est-elle nécessaire ?** La traduction dépend de l’adresse de chaque accès.

- **Peut-on préparer une fois puis traiter plusieurs éléments ?** La table est préparée statiquement et réutilisée.

- **Les initialisations, acquisitions et validations stables peuvent-elles vivre pendant tout le lot ?** Aucun paramètre acquis à répétition hors adresse et banque.

- **Les frontières de lot préservent-elles les interactions matérielles attendues ?** La méthode ne regroupe pas des accès pouvant observer des écritures intermédiaires.

### Bloc 8 — Calculs et états redondants

- **Recalcule-t-on une valeur dont les entrées n’ont pas changé ?** Traduction unique par lecture.

- **Relit-on plusieurs fois les mêmes registres, propriétés ou configurations ?** Pas de lecture de configuration.

- **Maintient-on plusieurs copies d’une information sans nécessité ?** Pas de copie parallèle.

- **Les recalculs et notifications sont-ils déclenchés uniquement par les changements pertinents ?** Pas de notification.

- **Les états dérivés sont-ils invalidés précisément ?** La banque est relue via BytePageMap, donc un remapping reste visible.

### Bloc 9 — Accès mémoire et bus

- **La RAM ordinaire emprunte-t-elle un chemin direct approprié ?** Une traduction par table puis accès direct à Word RAM.

- **Les accès aux registres matériels conservent-ils leurs effets ?** Pas d’accès à un registre matériel.

- **Les traductions d’adresse, masques, miroirs, alignements et tailles sont-ils corrects ?** Masques et XOR conservés ; lecture ushort native identique.

- **Les lectures ou écritures sont-elles répétées, fractionnées ou converties inutilement ?** Pas de lecture fractionnée du mot.

- **Les transferts contigus peuvent-ils utiliser les opérations par blocs existantes ?** Pas de transfert par blocs à substituer à une lecture adressée.

### Bloc 10 — Copies, conversions et allocations

- **Existe-t-il des copies de buffers ou d’état évitables ?** Pas de copie.

- **Les conversions de types, formats ou boutismes sont-elles répétées ?** Vue ushort pour word, XOR pour byte ; mêmes données qu’avant.

- **Des tableaux, listes, delegates ou objets sont-ils créés dans les chemins fréquents ?** Vues ref struct ; aucune allocation heap.

- **Les capacités et buffers sont-ils réutilisés correctement ?** Table et banques réutilisées.

- **Un résultat peut-il être écrit directement dans sa destination finale ?** Retour direct sans résultat intermédiaire alloué.

### Bloc 11 — Caches et réutilisation

- **Les clés représentent-elles toutes les conditions nécessaires, sans variations artificielles ?** Clé de table : bits de l’adresse après décalage et masque.

- **Recherche-t-on les données ou traductions existantes avant de les reconstruire ?** Table existante consultée au lieu de reconstruire la permutation.

- **Des entrées identiques ou des régions recouvrantes dupliquent-elles le stockage ?** Une table partagée par les deux banques.

- **Les invalidations sont-elles trop larges ou trop fréquentes ?** Pas d’invalidation : permutation indépendante du contenu RAM.

- **Les évictions provoquent-elles un cycle de reconstruction du travail encore utile ?** Pas d’éviction.

- **Les index correspondent-ils aux éléments réellement disponibles ?** 32768 entrées pour un index 0..32767.

### Bloc 12 — Files, FIFO et saturation

- **Capacités, occupation, producteurs et consommateurs sont-ils cohérents ?** Pas de FIFO.

- **Une saturation entraîne-t-elle une perte silencieuse, un écrasement ou une boucle ?** Pas de saturation.

- **Les données consommées sont-elles retirées exactement une fois ?** Une lecture par appel.

- **Les données en attente conservent-elles leur ordre et leur durée de vie ?** Pas de file.

- **Les traitements reprennent-ils correctement après saturation, annulation ou interruption ?** Pas de reprise.

### Bloc 13 — Temps émulé et ordonnancement

- **Les cycles sont-ils comptés une seule fois, sans oubli ni double débit ?** Aucun cycle débité dans l’accès.

- **Les reliquats et dépassements sont-ils conservés correctement ?** Pas de reliquat.

- **Recalcule-t-on inutilement les prochaines échéances ?** Pas d’échéance.

- **Des barrières logicielles imposent-elles des sorties ou attentes évitables ?** Pas d’attente.

- **Les événements sont-ils délivrés au bon moment et dans le bon ordre ?** Pas d’événement.

- **La taille d’un bloc est-elle artificiellement confondue avec un quantum indivisible ?** Aucun quantum.

### Bloc 14 — Synchronisation et propriété

- **Chaque état mutable appartient-il à la bonne instance ?** Banques de l’instance, table statique en lecture seule.

- **Les puces restent-elles sur le thread machine dans le mode retenu ?** Aucun thread choisi.

- **Y a-t-il des verrous, opérations atomiques ou attentes inutiles sur des données exclusivement locales ?** Pas de verrou.

- **Des ressources sont-elles acquises et libérées à répétition sans changement de propriétaire ?** Pas de ressource.

- **Les échanges entre threads ont-ils une publication et une consommation clairement définies ?** Accès synchrone sous la propriété d’exécution choisie par la machine.

### Bloc 15 — Dépendances et possibilités de traitement groupé

- **Quelles opérations dépendent réellement du résultat précédent ?** L’adresse traduite précède la lecture.

- **Quelles opérations indépendantes sont inutilement sérialisées ?** Aucune sérialisation extérieure.

- **Peut-on regrouper ou vectoriser certains calculs sans changer leurs résultats ?** Pas de SIMD utile pour une lecture unique.

- **Peut-on différer une publication jusqu’à sa consommation effective ?** Pas de publication.

- **Les changements préservent-ils les arrondis, saturations, débordements et effets matériels ?** Masques, ordre d’octets et casts inchangés.

### Bloc 16 — Contrats des helpers et du dynarec

- **Les lectures, écritures et effets déclarés correspondent-ils au traitement réel ?** Pas de déclaration d’effet dynarec dans ces méthodes.

- **Des effets trop larges détruisent-ils inutilement les valeurs conservées ?** Pas d’invalidation.

- **Les continuations et sorties reprennent-elles au bon endroit, sans refaire un effet déjà appliqué ?** Pas de continuation.

- **Les changements de contexte provoquent-ils des sorties nécessaires ou artificielles ?** Pas de contexte natif.

- **Des replis interprétés subsistent-ils pour compenser une limite logicielle évitable ?** Pas de repli interprété.

### Bloc 17 — Cycle de vie et ressources

- **Initialisation, reset, restauration et arrêt rétablissent-ils des états cohérents ?** Les helpers récupèrent la banque actuelle à chaque accès.

- **Les abonnements, handles, mappings et buffers sont-ils libérés exactement une fois ?** Aucune ressource détenue.

- **Des caches sont-ils vidés alors que leur contenu reste valide ?** Aucune table vidée.

- **Un reset partiel détruit-il inutilement des ressources coûteuses ?** Pas de réallocation.

- **Une ancienne référence peut-elle survivre à une reconfiguration ?** Aucune vue gardée entre appels.

### Bloc 18 — Erreurs et diagnostics

- **Les exceptions sont-elles utilisées comme contrôle de flux fréquent ?** Pas d’exception explicite de contrôle courant.

- **Les erreurs sont-elles avalées, transformées en succès ou masquées par un repli ?** Pas de repli.

- **Les journaux construisent-ils des chaînes ou parcourent-ils des données dans le chemin courant ?** Pas de log.

- **Les contrôles identiques sont-ils répétés à plusieurs couches sans changement intermédiaire ?** Pas de validation répétée.

- **Les validations nécessaires sont-elles placées au bon niveau ?** Masques de décodage au niveau de la puce ; pas de connaissance de média.

### Bloc 19 — Cohérence après réorganisation

- **Tous les appelants, namespaces, références et projets suivent-ils les déplacements ?** Delegates publics inchangés ; aucune modification des cartes machine.

- **Les anciens chemins et doublons sont-ils effectivement retirés ?** Anciens noms privés cell_ram_0/1_read8/16 retirés.

- **Les contrats publics restent-ils cohérents et limités au nécessaire ?** Helpers privés, mêmes quatre API publiques.

- **La documentation décrit-elle le fonctionnement conservé ?** Partage de code et même nombre d’appels décrits ; pas de mesure d’inlining, de temps ni de FPS, aucun test exécuté.

## Fichier : Services/Memory/Cell/Mce.Cell.Ram.Write.cs

### Bloc 1 — Responsabilité et emplacement

- **Le fichier représente-t-il une responsabilité clairement définie ?** Oui : écriture de la vue cellule des deux banques Word RAM.

- **Appartient-il à la machine, à une puce, à un module intégré ou à un service commun ?** Service mémoire de MCE.

- **Contient-il des comportements propres à d’autres machines qui devraient être séparés ?** Aucune adresse machine ni instance CPU.

- **Respecte-t-il les API publiques et le sens des dépendances ?** La machine utilise les quatre points d’entrée de la puce.

### Bloc 2 — Utilité réelle

- **Le fichier et ses méthodes sont-ils effectivement utilisés ?** Quatre delegates de Scd.Native.Memory raccordés par ApplyMemoryMapping ; tests existants des deux banques.

- **Existe-t-il une ancienne implémentation, un chemin abandonné ou une fonctionnalité dupliquée ?** Les quatre anciennes méthodes privées identiques deux à deux sont remplacées par deux helpers.

- **Certains paramètres, champs, résultats ou calculs ne servent-ils plus ?** address sélectionne table et lane ; data fournit les bits bas à écrire ; bank sélectionne la vue courante.

- **Les variantes et conditions de compilation ont-elles encore un consommateur ?** Deux banques et deux largeurs réellement raccordées.

### Bloc 3 — Découpage et nommage

- **Le nom décrit-il précisément le contenu ?** Oui : Mce.Cell.Ram.Write.

- **Les méthodes regroupées travaillent-elles sur la même responsabilité ?** Les écritures byte et word utilisent la même projection cellule.

- **Certains fichiers fragmentent-ils artificiellement une seule opération ?** Partage par banque sans ajouter de fichier helper.

- **Les namespaces, noms de types et visibilité correspondent-ils à leur propriétaire ?** Quatre API publiques conservées ; helpers privés du même type.

- **Les fichiers sont-ils rangés dans les dossiers correspondant à leur responsabilité ?** Dans Services/Memory/Cell.

- **Les textes et valeurs en brut sont-ils isolés dans des ressources ou des constantes ?** Décalage nommé CellTableAddressShift ; masques, banques et ordre d’octets viennent de Constants.

- **Les traductions sont-elles existantes pour tous les textes visibles par l’utilisateur ainsi que pour les messages d’erreur et de log ?** Aucun texte visible.

### Bloc 4 — Parcours complet des appels

- **Qui appelle cette méthode, combien de fois et pour quelle quantité de travail ?** Les delegates de cartographie appellent les quatre API à chaque écriture cellule.

- **Traverse-t-on des wrappers, interfaces, delegates ou conversions successifs sans nécessité ?** Toujours une entrée publique puis un helper, comme avant ; seul le numéro de banque constant est ajouté.

- **Une opération est-elle envoyée au mauvais composant, puis reroutée ?** La écriture reste dans MCE, propriétaire des banques.

- **Plusieurs chemins réalisent-ils la même opération différemment ?** Les deux banques partagent désormais un helper par largeur.

- **Les callbacks provoquent-ils des retours ou des appels réentrants inattendus ?** Aucun callback dans les écritures.

### Bloc 5 — Méthodes et traitements

- **Les préconditions et effets sont-ils clairement identifiables ?** Traduit l’adresse par table, conserve les lanes puis écrit dans la banque.

- **Plusieurs méthodes ne font-elles que transmettre les mêmes arguments ?** Les entrées publiques sélectionnent la banque pour les delegates existants.

- **Peut-on fusionner un enchaînement toujours exécuté ensemble ?** Deux traitements privés au lieu de quatre corps dupliqués.

- **À l’inverse, un traitement fréquent embarque-t-il des cas rares qui devraient être isolés ?** Les largeurs gardent leur propre lane : mot aligné tronqué sur ushort ; octet réordonné et tronqué sur byte.

- **Les valeurs retournées évitent-elles de refaire une recherche ou un calcul ?** Retour void ; écriture directe à l’adresse traduite.

### Bloc 6 — Boucles et progression

- **Chaque boucle produit-elle une progression utile ?** Pas de boucle.

- **Recommence-t-elle un parcours déjà effectué ?** Aucun parcours.

- **Contient-elle des recherches imbriquées, scans complets ou recalculs évitables ?** Un accès à la table, sans recherche.

- **Les bornes, sorties, reprises et compteurs sont-ils corrects ?** Index de table masqué à 0x7fff ; résultat ushort complété par la lane ; word pair, byte dans la banque 128 Kio.

- **Une liste est-elle reparcourue pour retrouver une information déjà disponible ?** Pas de liste.

### Bloc 7 — Fréquence et regroupement du travail

- **Le traitement est-il exécuté par instruction, accès mémoire, échantillon, ligne ou image ?** Par accès à la vue cellule.

- **Cette granularité est-elle nécessaire ?** La traduction dépend de l’adresse de chaque accès.

- **Peut-on préparer une fois puis traiter plusieurs éléments ?** La table est préparée statiquement et réutilisée.

- **Les initialisations, acquisitions et validations stables peuvent-elles vivre pendant tout le lot ?** Aucun paramètre acquis à répétition hors adresse et banque.

- **Les frontières de lot préservent-elles les interactions matérielles attendues ?** La méthode ne regroupe pas des accès pouvant observer des écritures intermédiaires.

### Bloc 8 — Calculs et états redondants

- **Recalcule-t-on une valeur dont les entrées n’ont pas changé ?** Traduction unique par écriture.

- **Relit-on plusieurs fois les mêmes registres, propriétés ou configurations ?** Pas de écriture de configuration.

- **Maintient-on plusieurs copies d’une information sans nécessité ?** Pas de copie parallèle.

- **Les recalculs et notifications sont-ils déclenchés uniquement par les changements pertinents ?** Pas de notification.

- **Les états dérivés sont-ils invalidés précisément ?** La banque est relue via BytePageMap, donc un remapping reste visible.

### Bloc 9 — Accès mémoire et bus

- **La RAM ordinaire emprunte-t-elle un chemin direct approprié ?** Une traduction par table puis accès direct à Word RAM.

- **Les accès aux registres matériels conservent-ils leurs effets ?** Pas d’accès à un registre matériel.

- **Les traductions d’adresse, masques, miroirs, alignements et tailles sont-ils corrects ?** Masques et XOR conservés ; écriture ushort native identique.

- **Les lectures ou écritures sont-elles répétées, fractionnées ou converties inutilement ?** Une seule écriture par appel, sans lecture préalable de RAM.

- **Les transferts contigus peuvent-ils utiliser les opérations par blocs existantes ?** Pas de transfert par blocs à substituer à une écriture adressée.

### Bloc 10 — Copies, conversions et allocations

- **Existe-t-il des copies de buffers ou d’état évitables ?** Pas de copie.

- **Les conversions de types, formats ou boutismes sont-elles répétées ?** Cast ushort pour word ; cast byte pour byte, équivalent au masque 255 suivi du cast précédent.

- **Des tableaux, listes, delegates ou objets sont-ils créés dans les chemins fréquents ?** Vues ref struct ; aucune allocation heap.

- **Les capacités et buffers sont-ils réutilisés correctement ?** Table et banques réutilisées.

- **Un résultat peut-il être écrit directement dans sa destination finale ?** Écriture directe dans la destination finale.

### Bloc 11 — Caches et réutilisation

- **Les clés représentent-elles toutes les conditions nécessaires, sans variations artificielles ?** Clé de table : bits de l’adresse après décalage et masque.

- **Recherche-t-on les données ou traductions existantes avant de les reconstruire ?** Table existante consultée au lieu de reconstruire la permutation.

- **Des entrées identiques ou des régions recouvrantes dupliquent-elles le stockage ?** Une table partagée par les deux banques.

- **Les invalidations sont-elles trop larges ou trop fréquentes ?** Pas d’invalidation : permutation indépendante du contenu RAM.

- **Les évictions provoquent-elles un cycle de reconstruction du travail encore utile ?** Pas d’éviction.

- **Les index correspondent-ils aux éléments réellement disponibles ?** 32768 entrées pour un index 0..32767.

### Bloc 12 — Files, FIFO et saturation

- **Capacités, occupation, producteurs et consommateurs sont-ils cohérents ?** Pas de FIFO.

- **Une saturation entraîne-t-elle une perte silencieuse, un écrasement ou une boucle ?** Pas de saturation.

- **Les données consommées sont-elles retirées exactement une fois ?** Une écriture par appel.

- **Les données en attente conservent-elles leur ordre et leur durée de vie ?** Pas de file.

- **Les traitements reprennent-ils correctement après saturation, annulation ou interruption ?** Pas de reprise.

### Bloc 13 — Temps émulé et ordonnancement

- **Les cycles sont-ils comptés une seule fois, sans oubli ni double débit ?** Aucun cycle débité dans l’accès.

- **Les reliquats et dépassements sont-ils conservés correctement ?** Pas de reliquat.

- **Recalcule-t-on inutilement les prochaines échéances ?** Pas d’échéance.

- **Des barrières logicielles imposent-elles des sorties ou attentes évitables ?** Pas d’attente.

- **Les événements sont-ils délivrés au bon moment et dans le bon ordre ?** Pas d’événement.

- **La taille d’un bloc est-elle artificiellement confondue avec un quantum indivisible ?** Aucun quantum.

### Bloc 14 — Synchronisation et propriété

- **Chaque état mutable appartient-il à la bonne instance ?** Banques de l’instance, table statique en écriture seule.

- **Les puces restent-elles sur le thread machine dans le mode retenu ?** Aucun thread choisi.

- **Y a-t-il des verrous, opérations atomiques ou attentes inutiles sur des données exclusivement locales ?** Pas de verrou.

- **Des ressources sont-elles acquises et libérées à répétition sans changement de propriétaire ?** Pas de ressource.

- **Les échanges entre threads ont-ils une publication et une consommation clairement définies ?** Accès synchrone sous la propriété d’exécution choisie par la machine.

### Bloc 15 — Dépendances et possibilités de traitement groupé

- **Quelles opérations dépendent réellement du résultat précédent ?** La traduction de l’adresse précède l’écriture.

- **Quelles opérations indépendantes sont inutilement sérialisées ?** Aucune sérialisation extérieure.

- **Peut-on regrouper ou vectoriser certains calculs sans changer leurs résultats ?** Pas de SIMD utile pour une écriture unique.

- **Peut-on différer une publication jusqu’à sa consommation effective ?** Pas de publication.

- **Les changements préservent-ils les arrondis, saturations, débordements et effets matériels ?** Masques, ordre d’octets et troncatures unchecked conservés.

### Bloc 16 — Contrats des helpers et du dynarec

- **Les lectures, écritures et effets déclarés correspondent-ils au traitement réel ?** Pas de déclaration d’effet dynarec dans ces méthodes.

- **Des effets trop larges détruisent-ils inutilement les valeurs conservées ?** Pas d’invalidation.

- **Les continuations et sorties reprennent-elles au bon endroit, sans refaire un effet déjà appliqué ?** Pas de continuation.

- **Les changements de contexte provoquent-ils des sorties nécessaires ou artificielles ?** Pas de contexte natif.

- **Des replis interprétés subsistent-ils pour compenser une limite logicielle évitable ?** Pas de repli interprété.

### Bloc 17 — Cycle de vie et ressources

- **Initialisation, reset, restauration et arrêt rétablissent-ils des états cohérents ?** Les helpers récupèrent la banque actuelle à chaque accès.

- **Les abonnements, handles, mappings et buffers sont-ils libérés exactement une fois ?** Aucune ressource détenue.

- **Des caches sont-ils vidés alors que leur contenu reste valide ?** Aucune table vidée.

- **Un reset partiel détruit-il inutilement des ressources coûteuses ?** Pas de réallocation.

- **Une ancienne référence peut-elle survivre à une reconfiguration ?** Aucune vue gardée entre appels.

### Bloc 18 — Erreurs et diagnostics

- **Les exceptions sont-elles utilisées comme contrôle de flux fréquent ?** Pas d’exception explicite de contrôle courant.

- **Les erreurs sont-elles avalées, transformées en succès ou masquées par un repli ?** Pas de repli.

- **Les journaux construisent-ils des chaînes ou parcourent-ils des données dans le chemin courant ?** Pas de log.

- **Les contrôles identiques sont-ils répétés à plusieurs couches sans changement intermédiaire ?** Pas de validation répétée.

- **Les validations nécessaires sont-elles placées au bon niveau ?** Masques de décodage au niveau de la puce ; pas de connaissance de média.

### Bloc 19 — Cohérence après réorganisation

- **Tous les appelants, namespaces, références et projets suivent-ils les déplacements ?** Delegates publics inchangés ; aucune modification des cartes machine.

- **Les anciens chemins et doublons sont-ils effectivement retirés ?** Anciens noms privés cell_ram_0/1_write8/16 retirés.

- **Les contrats publics restent-ils cohérents et limités au nécessaire ?** Helpers privés, mêmes quatre API publiques.

- **La documentation décrit-elle le fonctionnement conservé ?** Partage de code et même nombre d’appels décrits ; pas de mesure d’inlining, de temps ni de FPS, aucun test exécuté.

## Fichier : Services/Memory/Dot/Mce.Dot.Ram.Read.cs

### Bloc 1 — Responsabilité et emplacement

- **Le fichier représente-t-il une responsabilité clairement définie ?** Oui : lire la vue à un pixel par adresse dans les deux banques Word RAM.

- **Appartient-il à la machine, à une puce, à un module intégré ou à un service commun ?** Service mémoire de MCE.

- **Contient-il des comportements propres à d’autres machines qui devraient être séparés ?** Aucune adresse machine ni instance CPU.

- **Respecte-t-il les API publiques et le sens des dépendances ?** La machine utilise les quatre points d’entrée de la puce.

### Bloc 2 — Utilité réelle

- **Le fichier et ses méthodes sont-ils effectivement utilisés ?** Quatre delegates de Scd.Native.Memory raccordés par ApplyMemoryMapping ; tests existants des deux banques.

- **Existe-t-il une ancienne implémentation, un chemin abandonné ou une fonctionnalité dupliquée ?** Les quatre anciennes méthodes privées identiques deux à deux sont remplacées par deux helpers.

- **Certains paramètres, champs, résultats ou calculs ne servent-ils plus ?** address sélectionne table et lane ; bank sélectionne la vue courante.

- **Les variantes et conditions de compilation ont-elles encore un consommateur ?** Deux banques et deux largeurs réellement raccordées.

### Bloc 3 — Découpage et nommage

- **Le nom décrit-il précisément le contenu ?** Oui : Mce.Dot.Ram.Read.

- **Les méthodes regroupées travaillent-elles sur la même responsabilité ?** Les deux banques partagent le même décodage de pixels empaquetés, pour byte ou word.

- **Certains fichiers fragmentent-ils artificiellement une seule opération ?** Partage par banque sans ajouter de fichier helper.

- **Les namespaces, noms de types et visibilité correspondent-ils à leur propriétaire ?** Quatre API publiques conservées ; helpers privés du même type.

- **Les fichiers sont-ils rangés dans les dossiers correspondant à leur responsabilité ?** Dans Services/Memory/Dot.

- **Les textes et valeurs en brut sont-ils isolés dans des ressources ou des constantes ?** PackedPixelAddressShift/LaneMask, DotAddressMask, PixelMask, HighPixelMask et PixelBits remplacent les valeurs brutes.

- **Les traductions sont-elles existantes pour tous les textes visibles par l’utilisateur ainsi que pour les messages d’erreur et de log ?** Aucun texte visible.

### Bloc 4 — Parcours complet des appels

- **Qui appelle cette méthode, combien de fois et pour quelle quantité de travail ?** Les delegates de cartographie appellent les quatre API à chaque lecture pixel.

- **Traverse-t-on des wrappers, interfaces, delegates ou conversions successifs sans nécessité ?** Toujours une entrée publique puis un helper, comme avant ; seul le numéro de banque constant est ajouté.

- **Une opération est-elle envoyée au mauvais composant, puis reroutée ?** La lecture reste dans MCE, propriétaire des banques.

- **Plusieurs chemins réalisent-ils la même opération différemment ?** Les deux banques partagent désormais un helper par largeur.

- **Les callbacks provoquent-ils des retours ou des appels réentrants inattendus ?** Aucun callback dans les lectures.

### Bloc 5 — Méthodes et traitements

- **Les préconditions et effets sont-ils clairement identifiables ?** Décode l’octet empaqueté ; byte choisit un nibble, word place les deux nibbles dans les bits 0..3 et 8..11.

- **Plusieurs méthodes ne font-elles que transmettre les mêmes arguments ?** Les entrées publiques sélectionnent la banque pour les delegates existants.

- **Peut-on fusionner un enchaînement toujours exécuté ensemble ?** Deux traitements privés au lieu de quatre corps dupliqués.

- **À l’inverse, un traitement fréquent embarque-t-il des cas rares qui devraient être isolés ?** La lecture word ne lit pas deux octets : elle expose les deux pixels d’un même octet, comme avant.

- **Les valeurs retournées évitent-elles de refaire une recherche ou un calcul ?** Retourne directement la donnée.

### Bloc 6 — Boucles et progression

- **Chaque boucle produit-elle une progression utile ?** Pas de boucle.

- **Recommence-t-elle un parcours déjà effectué ?** Aucun parcours.

- **Contient-elle des recherches imbriquées, scans complets ou recalculs évitables ?** Un décalage, un masque et un XOR ; aucune table ou recherche.

- **Les bornes, sorties, reprises et compteurs sont-ils corrects ?** Offset dans 0..0x1ffff après masque ; XOR d’ordre d’octets conserve la plage.

- **Une liste est-elle reparcourue pour retrouver une information déjà disponible ?** Pas de liste.

### Bloc 7 — Fréquence et regroupement du travail

- **Le traitement est-il exécuté par instruction, accès mémoire, échantillon, ligne ou image ?** Par accès à la vue pixel.

- **Cette granularité est-elle nécessaire ?** L’adresse et sa parité sélectionnent le pixel à observer.

- **Peut-on préparer une fois puis traiter plusieurs éléments ?** Pas de calcul par lot à préparer ; masques constants.

- **Les initialisations, acquisitions et validations stables peuvent-elles vivre pendant tout le lot ?** Aucun paramètre acquis à répétition hors adresse et banque.

- **Les frontières de lot préservent-elles les interactions matérielles attendues ?** La méthode ne regroupe pas des accès pouvant observer des écritures intermédiaires.

### Bloc 8 — Calculs et états redondants

- **Recalcule-t-on une valeur dont les entrées n’ont pas changé ?** Un calcul d’offset par appel.

- **Relit-on plusieurs fois les mêmes registres, propriétés ou configurations ?** Pas de lecture de configuration.

- **Maintient-on plusieurs copies d’une information sans nécessité ?** Pas de copie parallèle.

- **Les recalculs et notifications sont-ils déclenchés uniquement par les changements pertinents ?** Pas de notification.

- **Les états dérivés sont-ils invalidés précisément ?** La banque est relue via WordRam[bank].Span, donc un remapping reste visible.

### Bloc 9 — Accès mémoire et bus

- **La RAM ordinaire emprunte-t-elle un chemin direct approprié ?** Accès direct à la Span de la banque courante après décodage.

- **Les accès aux registres matériels conservent-ils leurs effets ?** Pas d’accès à un registre matériel.

- **Les traductions d’adresse, masques, miroirs, alignements et tailles sont-ils corrects ?** Masque 128 Kio et XOR conservés ; word expose le même encodage de deux nibbles.

- **Les lectures ou écritures sont-elles répétées, fractionnées ou converties inutilement ?** Un seul octet lu par appel, byte comme word.

- **Les transferts contigus peuvent-ils utiliser les opérations par blocs existantes ?** Pas de transfert par blocs à substituer à une lecture adressée.

### Bloc 10 — Copies, conversions et allocations

- **Existe-t-il des copies de buffers ou d’état évitables ?** Pas de copie.

- **Les conversions de types, formats ou boutismes sont-elles répétées ?** Extraction de nibbles inchangée ; (data & 0xf0) << 4 équivaut à (data << 4) & 0xf00 pour un octet.

- **Des tableaux, listes, delegates ou objets sont-ils créés dans les chemins fréquents ?** Vues ref struct ; aucune allocation heap.

- **Les capacités et buffers sont-ils réutilisés correctement ?** Banques existantes réutilisées.

- **Un résultat peut-il être écrit directement dans sa destination finale ?** Retour direct sans résultat intermédiaire alloué.

### Bloc 11 — Caches et réutilisation

- **Les clés représentent-elles toutes les conditions nécessaires, sans variations artificielles ?** Pas de cache.

- **Recherche-t-on les données ou traductions existantes avant de les reconstruire ?** Pas de reconstruction.

- **Des entrées identiques ou des régions recouvrantes dupliquent-elles le stockage ?** Aucun stockage dupliqué.

- **Les invalidations sont-elles trop larges ou trop fréquentes ?** Pas d’invalidation.

- **Les évictions provoquent-elles un cycle de reconstruction du travail encore utile ?** Pas d’éviction.

- **Les index correspondent-ils aux éléments réellement disponibles ?** Offset masqué dans la banque de 128 Kio.

### Bloc 12 — Files, FIFO et saturation

- **Capacités, occupation, producteurs et consommateurs sont-ils cohérents ?** Pas de FIFO.

- **Une saturation entraîne-t-elle une perte silencieuse, un écrasement ou une boucle ?** Pas de saturation.

- **Les données consommées sont-elles retirées exactement une fois ?** Une lecture par appel.

- **Les données en attente conservent-elles leur ordre et leur durée de vie ?** Pas de file.

- **Les traitements reprennent-ils correctement après saturation, annulation ou interruption ?** Pas de reprise.

### Bloc 13 — Temps émulé et ordonnancement

- **Les cycles sont-ils comptés une seule fois, sans oubli ni double débit ?** Aucun cycle débité dans l’accès.

- **Les reliquats et dépassements sont-ils conservés correctement ?** Pas de reliquat.

- **Recalcule-t-on inutilement les prochaines échéances ?** Pas d’échéance.

- **Des barrières logicielles imposent-elles des sorties ou attentes évitables ?** Pas d’attente.

- **Les événements sont-ils délivrés au bon moment et dans le bon ordre ?** Pas d’événement.

- **La taille d’un bloc est-elle artificiellement confondue avec un quantum indivisible ?** Aucun quantum.

### Bloc 14 — Synchronisation et propriété

- **Chaque état mutable appartient-il à la bonne instance ?** Les banques appartiennent à l’instance.

- **Les puces restent-elles sur le thread machine dans le mode retenu ?** Aucun thread choisi.

- **Y a-t-il des verrous, opérations atomiques ou attentes inutiles sur des données exclusivement locales ?** Pas de verrou.

- **Des ressources sont-elles acquises et libérées à répétition sans changement de propriétaire ?** Pas de ressource.

- **Les échanges entre threads ont-ils une publication et une consommation clairement définies ?** Accès synchrone sous la propriété d’exécution choisie par la machine.

### Bloc 15 — Dépendances et possibilités de traitement groupé

- **Quelles opérations dépendent réellement du résultat précédent ?** L’adresse traduite précède la lecture.

- **Quelles opérations indépendantes sont inutilement sérialisées ?** Aucune sérialisation extérieure.

- **Peut-on regrouper ou vectoriser certains calculs sans changer leurs résultats ?** Pas de SIMD utile pour une lecture unique.

- **Peut-on différer une publication jusqu’à sa consommation effective ?** Pas de publication.

- **Les changements préservent-ils les arrondis, saturations, débordements et effets matériels ?** Masques, ordre d’octets et casts inchangés.

### Bloc 16 — Contrats des helpers et du dynarec

- **Les lectures, écritures et effets déclarés correspondent-ils au traitement réel ?** Pas de déclaration d’effet dynarec dans ces méthodes.

- **Des effets trop larges détruisent-ils inutilement les valeurs conservées ?** Pas d’invalidation.

- **Les continuations et sorties reprennent-elles au bon endroit, sans refaire un effet déjà appliqué ?** Pas de continuation.

- **Les changements de contexte provoquent-ils des sorties nécessaires ou artificielles ?** Pas de contexte natif.

- **Des replis interprétés subsistent-ils pour compenser une limite logicielle évitable ?** Pas de repli interprété.

### Bloc 17 — Cycle de vie et ressources

- **Initialisation, reset, restauration et arrêt rétablissent-ils des états cohérents ?** Les helpers récupèrent la banque actuelle à chaque accès.

- **Les abonnements, handles, mappings et buffers sont-ils libérés exactement une fois ?** Aucune ressource détenue.

- **Des caches sont-ils vidés alors que leur contenu reste valide ?** Aucune table vidée.

- **Un reset partiel détruit-il inutilement des ressources coûteuses ?** Pas de réallocation.

- **Une ancienne référence peut-elle survivre à une reconfiguration ?** Aucune vue gardée entre appels.

### Bloc 18 — Erreurs et diagnostics

- **Les exceptions sont-elles utilisées comme contrôle de flux fréquent ?** Pas d’exception explicite de contrôle courant.

- **Les erreurs sont-elles avalées, transformées en succès ou masquées par un repli ?** Pas de repli.

- **Les journaux construisent-ils des chaînes ou parcourent-ils des données dans le chemin courant ?** Pas de log.

- **Les contrôles identiques sont-ils répétés à plusieurs couches sans changement intermédiaire ?** Pas de validation répétée.

- **Les validations nécessaires sont-elles placées au bon niveau ?** Masques de décodage au niveau de la puce ; pas de connaissance de média.

### Bloc 19 — Cohérence après réorganisation

- **Tous les appelants, namespaces, références et projets suivent-ils les déplacements ?** Delegates publics inchangés ; aucune modification des cartes machine.

- **Les anciens chemins et doublons sont-ils effectivement retirés ?** Anciens noms privés dot_ram_0/1_read8/16 retirés.

- **Les contrats publics restent-ils cohérents et limités au nécessaire ?** Helpers privés, mêmes quatre API publiques.

- **La documentation décrit-elle le fonctionnement conservé ?** Partage de code et même nombre d’appels décrits ; pas de mesure d’inlining, de temps ni de FPS, aucun test exécuté.

## Fichier : Services/Memory/Dot/Mce.Dot.Ram.Write.cs

### Bloc 1 — Responsabilité et emplacement

- **Le fichier représente-t-il une responsabilité clairement définie ?** Oui : écrire les pixels des deux banques avec application de priorité.

- **Appartient-il à la machine, à une puce, à un module intégré ou à un service commun ?** Service mémoire de MCE.

- **Contient-il des comportements propres à d’autres machines qui devraient être séparés ?** Aucune adresse machine ni instance CPU.

- **Respecte-t-il les API publiques et le sens des dépendances ?** La machine utilise les quatre points d’entrée de la puce.

### Bloc 2 — Utilité réelle

- **Le fichier et ses méthodes sont-ils effectivement utilisés ?** Quatre delegates de Scd.Native.Memory raccordés par ApplyMemoryMapping ; tests existants des deux banques.

- **Existe-t-il une ancienne implémentation, un chemin abandonné ou une fonctionnalité dupliquée ?** Les deux banques partagent déjà les helpers WriteDotByte et WriteDotWord.

- **Certains paramètres, champs, résultats ou calculs ne servent-ils plus ?** address, data, banque, ancien pixel et priorité sont tous utilisés.

- **Les variantes et conditions de compilation ont-elles encore un consommateur ?** Deux banques et deux largeurs réellement raccordées.

### Bloc 3 — Découpage et nommage

- **Le nom décrit-il précisément le contenu ?** Oui : Mce.Dot.Ram.Write.

- **Les méthodes regroupées travaillent-elles sur la même responsabilité ?** Les deux banques partagent le même décodage de pixels empaquetés, pour byte ou word.

- **Certains fichiers fragmentent-ils artificiellement une seule opération ?** Aucun nouveau helper ; les deux formats d’écriture restent distincts.

- **Les namespaces, noms de types et visibilité correspondent-ils à leur propriétaire ?** Quatre API publiques conservées ; helpers privés du même type.

- **Les fichiers sont-ils rangés dans les dossiers correspondant à leur responsabilité ?** Dans Services/Memory/Dot.

- **Les textes et valeurs en brut sont-ils isolés dans des ressources ou des constantes ?** Masques et décalages déjà nommés ; la parité utilise désormais PackedPixelLaneMask.

- **Les traductions sont-elles existantes pour tous les textes visibles par l’utilisateur ainsi que pour les messages d’erreur et de log ?** Aucun texte visible.

### Bloc 4 — Parcours complet des appels

- **Qui appelle cette méthode, combien de fois et pour quelle quantité de travail ?** Les delegates de cartographie appellent les quatre API à chaque écriture pixel.

- **Traverse-t-on des wrappers, interfaces, delegates ou conversions successifs sans nécessité ?** Toujours une entrée publique puis un helper, comme avant ; seul le numéro de banque constant est ajouté.

- **Une opération est-elle envoyée au mauvais composant, puis reroutée ?** La écriture reste dans MCE, propriétaire des banques.

- **Plusieurs chemins réalisent-ils la même opération différemment ?** Les deux banques partagent désormais un helper par largeur.

- **Les callbacks provoquent-ils des retours ou des appels réentrants inattendus ?** Aucun callback dans les écritures.

### Bloc 5 — Méthodes et traitements

- **Les préconditions et effets sont-ils clairement identifiables ?** Lit l’octet précédent, assemble l’octet entrant puis applique la priorité et écrit le résultat.

- **Plusieurs méthodes ne font-elles que transmettre les mêmes arguments ?** Les entrées publiques sélectionnent la banque pour les delegates existants.

- **Peut-on fusionner un enchaînement toujours exécuté ensemble ?** Les deux banques utilisent déjà un helper par largeur.

- **À l’inverse, un traitement fréquent embarque-t-il des cas rares qui devraient être isolés ?** Byte modifie un nibble ; word remplace les deux nibbles à partir des bits 0..3 et 8..11.

- **Les valeurs retournées évitent-elles de refaire une recherche ou un calcul ?** Retour void ; le résultat de table est écrit directement.

### Bloc 6 — Boucles et progression

- **Chaque boucle produit-elle une progression utile ?** Pas de boucle.

- **Recommence-t-elle un parcours déjà effectué ?** Aucun parcours.

- **Contient-elle des recherches imbriquées, scans complets ou recalculs évitables ?** Un décodage d’adresse et une recherche dans PixelPriorityTable, sans scan.

- **Les bornes, sorties, reprises et compteurs sont-ils corrects ?** Offset dans 0..0x1ffff après masque ; XOR d’ordre d’octets conserve la plage.

- **Une liste est-elle reparcourue pour retrouver une information déjà disponible ?** Pas de liste.

### Bloc 7 — Fréquence et regroupement du travail

- **Le traitement est-il exécuté par instruction, accès mémoire, échantillon, ligne ou image ?** Par accès à la vue pixel.

- **Cette granularité est-elle nécessaire ?** Le résultat dépend des pixels présents et du mode de priorité de chaque accès.

- **Peut-on préparer une fois puis traiter plusieurs éléments ?** La table de priorité est préparée statiquement ; pas d’allocation par accès.

- **Les initialisations, acquisitions et validations stables peuvent-elles vivre pendant tout le lot ?** Aucun paramètre acquis à répétition hors adresse et banque.

- **Les frontières de lot préservent-elles les interactions matérielles attendues ?** La méthode ne regroupe pas des accès pouvant observer des écritures intermédiaires.

### Bloc 8 — Calculs et états redondants

- **Recalcule-t-on une valeur dont les entrées n’ont pas changé ?** Adresse et priorité calculées une fois par appel.

- **Relit-on plusieurs fois les mêmes registres, propriétés ou configurations ?** Pas de écriture de configuration.

- **Maintient-on plusieurs copies d’une information sans nécessité ?** Pas de copie parallèle.

- **Les recalculs et notifications sont-ils déclenchés uniquement par les changements pertinents ?** Pas de notification.

- **Les états dérivés sont-ils invalidés précisément ?** La banque est relue via WordRam[bank].Span, donc un remapping reste visible.

### Bloc 9 — Accès mémoire et bus

- **La RAM ordinaire emprunte-t-elle un chemin direct approprié ?** Accès direct à la Span de la banque courante après décodage.

- **Les accès aux registres matériels conservent-ils leurs effets ?** Pas d’accès à un registre matériel.

- **Les traductions d’adresse, masques, miroirs, alignements et tailles sont-ils corrects ?** Masque de banque et XOR conservés ; data limité aux nibbles matériellement écrits.

- **Les lectures ou écritures sont-elles répétées, fractionnées ou converties inutilement ?** Une lecture-modification-écriture d’un octet, nécessaire à la priorité et à la préservation de l’autre nibble.

- **Les transferts contigus peuvent-ils utiliser les opérations par blocs existantes ?** Pas de copie brute de bloc : chaque pixel dépend du précédent et de la priorité.

### Bloc 10 — Copies, conversions et allocations

- **Existe-t-il des copies de buffers ou d’état évitables ?** Pas de copie.

- **Les conversions de types, formats ou boutismes sont-elles répétées ?** Assemblage des deux nibbles par masques et décalages, sans conversion de boutisme supplémentaire.

- **Des tableaux, listes, delegates ou objets sont-ils créés dans les chemins fréquents ?** Vues ref struct ; aucune allocation heap.

- **Les capacités et buffers sont-ils réutilisés correctement ?** Banques existantes réutilisées.

- **Un résultat peut-il être écrit directement dans sa destination finale ?** Écriture directe du résultat de table dans ram[offset].

### Bloc 11 — Caches et réutilisation

- **Les clés représentent-elles toutes les conditions nécessaires, sans variations artificielles ?** Clé de table : priorité sur deux bits, ancien octet et octet entrant.

- **Recherche-t-on les données ou traductions existantes avant de les reconstruire ?** PixelPriorityTable évite de refaire les règles de priorité pour chaque nibble.

- **Des entrées identiques ou des régions recouvrantes dupliquent-elles le stockage ?** Une table partagée par les deux banques et le renderer.

- **Les invalidations sont-elles trop larges ou trop fréquentes ?** Pas d’invalidation : règles indépendantes du contenu RAM.

- **Les évictions provoquent-elles un cycle de reconstruction du travail encore utile ?** Pas d’éviction.

- **Les index correspondent-ils aux éléments réellement disponibles ?** Index maximal 0x3ffff, dans les 262144 entrées.

### Bloc 12 — Files, FIFO et saturation

- **Capacités, occupation, producteurs et consommateurs sont-ils cohérents ?** Pas de FIFO.

- **Une saturation entraîne-t-elle une perte silencieuse, un écrasement ou une boucle ?** Pas de saturation.

- **Les données consommées sont-elles retirées exactement une fois ?** Une écriture par appel.

- **Les données en attente conservent-elles leur ordre et leur durée de vie ?** Pas de file.

- **Les traitements reprennent-ils correctement après saturation, annulation ou interruption ?** Pas de reprise.

### Bloc 13 — Temps émulé et ordonnancement

- **Les cycles sont-ils comptés une seule fois, sans oubli ni double débit ?** Aucun cycle débité dans l’accès.

- **Les reliquats et dépassements sont-ils conservés correctement ?** Pas de reliquat.

- **Recalcule-t-on inutilement les prochaines échéances ?** Pas d’échéance.

- **Des barrières logicielles imposent-elles des sorties ou attentes évitables ?** Pas d’attente.

- **Les événements sont-ils délivrés au bon moment et dans le bon ordre ?** Pas d’événement.

- **La taille d’un bloc est-elle artificiellement confondue avec un quantum indivisible ?** Aucun quantum.

### Bloc 14 — Synchronisation et propriété

- **Chaque état mutable appartient-il à la bonne instance ?** Banques propres à l’instance ; table privée statique en lecture seule.

- **Les puces restent-elles sur le thread machine dans le mode retenu ?** Aucun thread choisi.

- **Y a-t-il des verrous, opérations atomiques ou attentes inutiles sur des données exclusivement locales ?** Pas de verrou.

- **Des ressources sont-elles acquises et libérées à répétition sans changement de propriétaire ?** Pas de ressource.

- **Les échanges entre threads ont-ils une publication et une consommation clairement définies ?** Accès synchrone sous la propriété d’exécution choisie par la machine.

### Bloc 15 — Dépendances et possibilités de traitement groupé

- **Quelles opérations dépendent réellement du résultat précédent ?** La priorité dépend de l’ancien octet lu avant l’écriture.

- **Quelles opérations indépendantes sont inutilement sérialisées ?** Aucune sérialisation extérieure.

- **Peut-on regrouper ou vectoriser certains calculs sans changer leurs résultats ?** Pas de SIMD utile pour une écriture unique.

- **Peut-on différer une publication jusqu’à sa consommation effective ?** L’octet final est écrit immédiatement.

- **Les changements préservent-ils les arrondis, saturations, débordements et effets matériels ?** Masques, ordre d’octets et casts inchangés.

### Bloc 16 — Contrats des helpers et du dynarec

- **Les lectures, écritures et effets déclarés correspondent-ils au traitement réel ?** Pas de déclaration d’effet dynarec dans ces méthodes.

- **Des effets trop larges détruisent-ils inutilement les valeurs conservées ?** Pas d’invalidation.

- **Les continuations et sorties reprennent-elles au bon endroit, sans refaire un effet déjà appliqué ?** Pas de continuation.

- **Les changements de contexte provoquent-ils des sorties nécessaires ou artificielles ?** Pas de contexte natif.

- **Des replis interprétés subsistent-ils pour compenser une limite logicielle évitable ?** Pas de repli interprété.

### Bloc 17 — Cycle de vie et ressources

- **Initialisation, reset, restauration et arrêt rétablissent-ils des états cohérents ?** Les helpers récupèrent la banque actuelle à chaque accès.

- **Les abonnements, handles, mappings et buffers sont-ils libérés exactement une fois ?** Aucune ressource détenue.

- **Des caches sont-ils vidés alors que leur contenu reste valide ?** Aucune table vidée.

- **Un reset partiel détruit-il inutilement des ressources coûteuses ?** Pas de réallocation.

- **Une ancienne référence peut-elle survivre à une reconfiguration ?** Aucune vue gardée entre appels.

### Bloc 18 — Erreurs et diagnostics

- **Les exceptions sont-elles utilisées comme contrôle de flux fréquent ?** Pas d’exception explicite de contrôle courant.

- **Les erreurs sont-elles avalées, transformées en succès ou masquées par un repli ?** Pas de repli.

- **Les journaux construisent-ils des chaînes ou parcourent-ils des données dans le chemin courant ?** Pas de log.

- **Les contrôles identiques sont-ils répétés à plusieurs couches sans changement intermédiaire ?** Pas de validation répétée.

- **Les validations nécessaires sont-elles placées au bon niveau ?** Masques de décodage au niveau de la puce ; pas de connaissance de média.

### Bloc 19 — Cohérence après réorganisation

- **Tous les appelants, namespaces, références et projets suivent-ils les déplacements ?** Delegates publics inchangés ; aucune modification des cartes machine.

- **Les anciens chemins et doublons sont-ils effectivement retirés ?** Pas d’ancien helper supprimé ; seul le littéral de parité est remplacé.

- **Les contrats publics restent-ils cohérents et limités au nécessaire ?** Helpers privés, mêmes quatre API publiques.

- **La documentation décrit-elle le fonctionnement conservé ?** Contrôles existants des deux banques et priorités consultés sans exécution ; aucune accélération chiffrée annoncée.

## Fichier : Services/Memory/ProgramRam/Mce.Program.Ram.Write.Byte.cs → Services/Memory/ProgramRam/Mce.Program.Ram.Write.cs

### Bloc 1 — Responsabilité et emplacement

- **Le fichier représente-t-il une responsabilité clairement définie ?** Oui après regroupement : écritures CPU protégées dans la RAM programme.

- **Appartient-il à la machine, à une puce, à un module intégré ou à un service commun ?** Service mémoire de MCE.

- **Contient-il des comportements propres à d’autres machines qui devraient être séparés ?** La protection matérielle est calculée par la puce, pas redécodée par la machine.

- **Respecte-t-il les API publiques et le sens des dépendances ?** La machine utilise désormais ProgramWriteProtectionLength pour préparer les accès natifs.

### Bloc 2 — Utilité réelle

- **Le fichier et ses méthodes sont-ils effectivement utilisés ?** WriteProgramByte et WriteProgramWord sont utilisés par les delegates CPU, les routes natives et les tests existants.

- **Existe-t-il une ancienne implémentation, un chemin abandonné ou une fonctionnalité dupliquée ?** Deux fichiers presque identiques réunis ; aucune seconde implémentation conservée.

- **Certains paramètres, champs, résultats ou calculs ne servent-ils plus ?** address, data et seuil de protection sont nécessaires.

- **Les variantes et conditions de compilation ont-elles encore un consommateur ?** Deux largeurs réellement raccordées.

### Bloc 3 — Découpage et nommage

- **Le nom décrit-il précisément le contenu ?** Renommé Mce.Program.Ram.Write.cs pour les deux largeurs.

- **Les méthodes regroupées travaillent-elles sur la même responsabilité ?** Même responsabilité : masquer, vérifier la protection puis écrire.

- **Certains fichiers fragmentent-ils artificiellement une seule opération ?** Fusion des deux petits fichiers ; deux API distinctes conservées pour les bus.

- **Les namespaces, noms de types et visibilité correspondent-ils à leur propriétaire ?** Mce et namespace conservés ; propriété publique en lecture seule pour le seuil natif.

- **Les fichiers sont-ils rangés dans les dossiers correspondant à leur responsabilité ?** Dans Services/Memory/ProgramRam ; constantes dans Constants/Mce.Memory.Constants.cs.

- **Les textes et valeurs en brut sont-ils isolés dans des ressources ou des constantes ?** Protection et ordre des octets nommés ; masques existants réutilisés.

- **Les traductions sont-elles existantes pour tous les textes visibles par l’utilisateur ainsi que pour les messages d’erreur et de log ?** Aucun texte visible.

### Bloc 4 — Parcours complet des appels

- **Qui appelle cette méthode, combien de fois et pour quelle quantité de travail ?** Les delegates Scd et la projection native appellent ces points d’entrée ou utilisent le seuil publié par la puce.

- **Traverse-t-on des wrappers, interfaces, delegates ou conversions successifs sans nécessité ?** Deux API directes sans nouveau helper générique de largeur ; seuil calculé par une petite propriété.

- **Une opération est-elle envoyée au mauvais composant, puis reroutée ?** Le décodeur de protection a été retiré de Scd.Native.Memory : il reste dans son propriétaire MCE.

- **Plusieurs chemins réalisent-ils la même opération différemment ?** Interpréteur et mapping natif utilisent maintenant le même seuil.

- **Les callbacks provoquent-ils des retours ou des appels réentrants inattendus ?** Pas de callback dans les écritures.

### Bloc 5 — Méthodes et traitements

- **Les préconditions et effets sont-ils clairement identifiables ?** Masque d’adresse appliqué avant le contrôle ; adresse inférieure au seuil : aucune écriture.

- **Plusieurs méthodes ne font-elles que transmettre les mêmes arguments ?** Pas de relais sans traitement.

- **Peut-on fusionner un enchaînement toujours exécuté ensemble ?** Fichiers réunis ; pas de méthode générique ajoutant une branche de largeur par accès.

- **À l’inverse, un traitement fréquent embarque-t-il des cas rares qui devraient être isolés ?** Le cas protégé ne réalise aucune écriture.

- **Les valeurs retournées évitent-elles de refaire une recherche ou un calcul ?** La propriété retourne directement le seuil en octets, sans lecture du registre par la machine.

### Bloc 6 — Boucles et progression

- **Chaque boucle produit-elle une progression utile ?** Pas de boucle.

- **Recommence-t-elle un parcours déjà effectué ?** Pas de parcours.

- **Contient-elle des recherches imbriquées, scans complets ou recalculs évitables ?** Pas de recherche.

- **Les bornes, sorties, reprises et compteurs sont-ils corrects ?** Byte masqué à 0x7ffff ; word à 0x7fffe ; seuil égal au byte haut du registre mémoire multiplié par 512.

- **Une liste est-elle reparcourue pour retrouver une information déjà disponible ?** Pas de liste.

### Bloc 7 — Fréquence et regroupement du travail

- **Le traitement est-il exécuté par instruction, accès mémoire, échantillon, ligne ou image ?** Par écriture CPU ; le mapping natif consulte le seuil lors de sa préparation.

- **Cette granularité est-elle nécessaire ?** La protection dépend du registre courant.

- **Peut-on préparer une fois puis traiter plusieurs éléments ?** Le natif prépare déjà des fenêtres protégées ; pas de cache de seuil ajouté au MCE.

- **Les initialisations, acquisitions et validations stables peuvent-elles vivre pendant tout le lot ?** RAM conservée pour toute l’instance.

- **Les frontières de lot préservent-elles les interactions matérielles attendues ?** Le DMA programme garde son propre chemin et sa sémantique préexistante ; ces méthodes sont les accès CPU.

### Bloc 8 — Calculs et états redondants

- **Recalcule-t-on une valeur dont les entrées n’ont pas changé ?** Seuil calculé une fois par écriture.

- **Relit-on plusieurs fois les mêmes registres, propriétés ou configurations ?** La machine ne duplique plus son décodage.

- **Maintient-on plusieurs copies d’une information sans nécessité ?** Aucune copie de RAM ni de seuil mutable.

- **Les recalculs et notifications sont-ils déclenchés uniquement par les changements pertinents ?** Pas de notification nouvelle.

- **Les états dérivés sont-ils invalidés précisément ?** La propriété lit le registre courant ; pas d’invalidation de cache MCE à ajouter.

### Bloc 9 — Accès mémoire et bus

- **La RAM ordinaire emprunte-t-elle un chemin direct approprié ?** Écriture directe dans _programRam après le contrôle.

- **Les accès aux registres matériels conservent-ils leurs effets ?** La protection s’appuie sur MemoryControlRegister.High.

- **Les traductions d’adresse, masques, miroirs, alignements et tailles sont-ils corrects ?** Décodage, alignement, miroir et XOR byte conservent leurs valeurs.

- **Les lectures ou écritures sont-elles répétées, fractionnées ou converties inutilement ?** Une seule écriture si autorisée.

- **Les transferts contigus peuvent-ils utiliser les opérations par blocs existantes ?** Pas de copie brute de bloc substituée à des écritures CPU protégées.

### Bloc 10 — Copies, conversions et allocations

- **Existe-t-il des copies de buffers ou d’état évitables ?** Pas de copie intermédiaire.

- **Les conversions de types, formats ou boutismes sont-elles répétées ?** Cast byte/ushort conserve les bits bas ; ordre natif du mot et XOR du byte inchangés.

- **Des tableaux, listes, delegates ou objets sont-ils créés dans les chemins fréquents ?** ArrayPointer est un ref struct ; aucune allocation heap.

- **Les capacités et buffers sont-ils réutilisés correctement ?** RAM existante réutilisée.

- **Un résultat peut-il être écrit directement dans sa destination finale ?** Écrit directement dans la destination finale.

### Bloc 11 — Caches et réutilisation

- **Les clés représentent-elles toutes les conditions nécessaires, sans variations artificielles ?** Pas de cache propre à ces méthodes.

- **Recherche-t-on les données ou traductions existantes avant de les reconstruire ?** La projection native reçoit le seuil déjà décodé par la puce.

- **Des entrées identiques ou des régions recouvrantes dupliquent-elles le stockage ?** Pas de stockage dupliqué.

- **Les invalidations sont-elles trop larges ou trop fréquentes ?** Aucune invalidation ajoutée ici ; la projection existante compare le seuil.

- **Les évictions provoquent-elles un cycle de reconstruction du travail encore utile ?** Pas d’éviction.

- **Les index correspondent-ils aux éléments réellement disponibles ?** Indices limités aux 512 Kio de RAM ; word toujours aligné.

### Bloc 12 — Files, FIFO et saturation

- **Capacités, occupation, producteurs et consommateurs sont-ils cohérents ?** Pas de FIFO.

- **Une saturation entraîne-t-elle une perte silencieuse, un écrasement ou une boucle ?** La protection ignore l’écriture comme avant, ce n’est pas une saturation de file.

- **Les données consommées sont-elles retirées exactement une fois ?** Une écriture au maximum par appel.

- **Les données en attente conservent-elles leur ordre et leur durée de vie ?** Pas de file.

- **Les traitements reprennent-ils correctement après saturation, annulation ou interruption ?** Pas de reprise.

### Bloc 13 — Temps émulé et ordonnancement

- **Les cycles sont-ils comptés une seule fois, sans oubli ni double débit ?** Aucun cycle débité dans les méthodes.

- **Les reliquats et dépassements sont-ils conservés correctement ?** Pas de reliquat.

- **Recalcule-t-on inutilement les prochaines échéances ?** Pas d’échéance.

- **Des barrières logicielles imposent-elles des sorties ou attentes évitables ?** Pas d’attente.

- **Les événements sont-ils délivrés au bon moment et dans le bon ordre ?** Pas d’événement.

- **La taille d’un bloc est-elle artificiellement confondue avec un quantum indivisible ?** Aucun quantum.

### Bloc 14 — Synchronisation et propriété

- **Chaque état mutable appartient-il à la bonne instance ?** RAM et registre de protection de l’instance.

- **Les puces restent-elles sur le thread machine dans le mode retenu ?** Aucun thread choisi.

- **Y a-t-il des verrous, opérations atomiques ou attentes inutiles sur des données exclusivement locales ?** Pas de verrou.

- **Des ressources sont-elles acquises et libérées à répétition sans changement de propriétaire ?** Pas de ressource acquise.

- **Les échanges entre threads ont-ils une publication et une consommation clairement définies ?** Appels synchrones sous le propriétaire d’exécution machine.

### Bloc 15 — Dépendances et possibilités de traitement groupé

- **Quelles opérations dépendent réellement du résultat précédent ?** Le décodage précède la protection, qui précède l’écriture.

- **Quelles opérations indépendantes sont inutilement sérialisées ?** Pas de sérialisation extérieure.

- **Peut-on regrouper ou vectoriser certains calculs sans changer leurs résultats ?** Pas de vectorisation utile pour un accès unique.

- **Peut-on différer une publication jusqu’à sa consommation effective ?** Écriture immédiate si autorisée.

- **Les changements préservent-ils les arrondis, saturations, débordements et effets matériels ?** Masques, troncatures unchecked et frontière >= conservés.

### Bloc 16 — Contrats des helpers et du dynarec

- **Les lectures, écritures et effets déclarés correspondent-ils au traitement réel ?** La projection native utilise le même seuil calculé par MCE.

- **Des effets trop larges détruisent-ils inutilement les valeurs conservées ?** Pas de déclaration d’effet trop large ajoutée.

- **Les continuations et sorties reprennent-elles au bon endroit, sans refaire un effet déjà appliqué ?** Pas de continuation modifiée.

- **Les changements de contexte provoquent-ils des sorties nécessaires ou artificielles ?** Aucun changement de contexte natif imposé par ces méthodes.

- **Des replis interprétés subsistent-ils pour compenser une limite logicielle évitable ?** Pas de repli ajouté.

### Bloc 17 — Cycle de vie et ressources

- **Initialisation, reset, restauration et arrêt rétablissent-ils des états cohérents ?** La propriété suit le registre après reset/restauration sans état dérivé supplémentaire.

- **Les abonnements, handles, mappings et buffers sont-ils libérés exactement une fois ?** Aucune ressource détenue.

- **Des caches sont-ils vidés alors que leur contenu reste valide ?** Aucune table vidée.

- **Un reset partiel détruit-il inutilement des ressources coûteuses ?** Pas de réallocation.

- **Une ancienne référence peut-elle survivre à une reconfiguration ?** Pas de vue conservée entre appels.

### Bloc 18 — Erreurs et diagnostics

- **Les exceptions sont-elles utilisées comme contrôle de flux fréquent ?** Pas d’exception explicite de contrôle courant.

- **Les erreurs sont-elles avalées, transformées en succès ou masquées par un repli ?** Les écritures protégées restent ignorées matériellement ; pas de fallback masquant une erreur.

- **Les journaux construisent-ils des chaînes ou parcourent-ils des données dans le chemin courant ?** Pas de log.

- **Les contrôles identiques sont-ils répétés à plusieurs couches sans changement intermédiaire ?** Un contrôle de protection par accès CPU ; la projection native peut l’éviter dans une fenêtre autorisée.

- **Les validations nécessaires sont-elles placées au bon niveau ?** Décodage du seuil centralisé dans MCE ; la machine applique seulement sa projection de mémoire.

### Bloc 19 — Cohérence après réorganisation

- **Tous les appelants, namespaces, références et projets suivent-ils les déplacements ?** Les noms des méthodes publiques et les delegates sont inchangés ; aucune référence de projet aux anciens fichiers trouvée.

- **Les anciens chemins et doublons sont-ils effectivement retirés ?** Ancien fichier Word supprimé après transfert ; Byte renommé, sans doublon.

- **Les contrats publics restent-ils cohérents et limités au nécessaire ?** Seuil exposé en lecture seule ; les registres internes ne sont plus décodés dans NativeWriteProtection.

- **La documentation décrit-elle le fonctionnement conservé ?** Rangement et décodage commun consignés ; aucune mesure de JIT ou de vitesse, aucun build ni test exécuté.

## Fichier : Services/Memory/ProgramRam/Mce.Program.Ram.Write.Word.cs — supprimé après regroupement

Le corps de WriteProgramWord est désormais dans Mce.Program.Ram.Write.cs avec WriteProgramByte. Les deux méthodes, leurs appelants CPU/natifs, le seuil de protection, les masques et les troncatures sont traités dans les 19 blocs du fichier regroupé juste au-dessus. Aucun doublon de méthode ou ancien fichier Word conservé ; aucune référence de projet à modifier trouvée.

## Fichier : Services/Memory/WordRam/Mce.Word.Ram.Switch.cs

### Bloc 1 — Responsabilité et emplacement

- **Le fichier représente-t-il une responsabilité clairement définie ?** Oui : convertir les représentations 2M/1M de Word RAM et notifier les cartes mémoire.

- **Appartient-il à la machine, à une puce, à un module intégré ou à un service commun ?** Service mémoire de MCE.

- **Contient-il des comportements propres à d’autres machines qui devraient être séparés ?** La puce ne connaît pas les pages CPU ; elle émet MceMemoryMapping.

- **Respecte-t-il les API publiques et le sens des dépendances ?** La machine applique les commandes, sans instance CPU dans MCE.

### Bloc 2 — Utilité réelle

- **Le fichier et ses méthodes sont-ils effectivement utilisés ?** Appelé aux changements de mode des registres, au reset dur de Scd et dans le test existant de permutation.

- **Existe-t-il une ancienne implémentation, un chemin abandonné ou une fonctionnalité dupliquée ?** Une seule conversion pour les deux sens ; les deux branches ont des destinations inverses.

- **Certains paramètres, champs, résultats ou calculs ne servent-ils plus ?** Les trois vues, le mode et les index sont nécessaires.

- **Les variantes et conditions de compilation ont-elles encore un consommateur ?** Deux modes effectifs, aucune directive conditionnelle.

### Bloc 3 — Découpage et nommage

- **Le nom décrit-il précisément le contenu ?** Oui : Mce.Word.Ram.Switch.

- **Les méthodes regroupées travaillent-elles sur la même responsabilité ?** Permutation des mots et publication du mapping correspondant.

- **Certains fichiers fragmentent-ils artificiellement une seule opération ?** Les deux sens restent dans un seul fichier.

- **Les namespaces, noms de types et visibilité correspondent-ils à leur propriétaire ?** Méthode publique de Mce ; constantes privées.

- **Les fichiers sont-ils rangés dans les dossiers correspondant à leur responsabilité ?** Dans Services/Memory/WordRam.

- **Les textes et valeurs en brut sont-ils isolés dans des ressources ou des constantes ?** Mode nommé ; WordRamInterleavedPairs remplace le nom trompeur InterleavedWords ; largeur d’entrelacement nommée.

- **Les traductions sont-elles existantes pour tous les textes visibles par l’utilisateur ainsi que pour les messages d’erreur et de log ?** Aucun texte visible.

### Bloc 4 — Parcours complet des appels

- **Qui appelle cette méthode, combien de fois et pour quelle quantité de travail ?** Les écritures byte/word appellent la conversion lors du changement de bit ; Scd l’appelle aussi pour établir le mode au reset dur.

- **Traverse-t-on des wrappers, interfaces, delegates ou conversions successifs sans nécessité ?** Les anciens ArrayPointer sont remplacés par des spans préparées une fois ; pas de callback par mot.

- **Une opération est-elle envoyée au mauvais composant, puis reroutée ?** La conversion reste dans MCE ; la machine applique les pages concrètes.

- **Plusieurs chemins réalisent-ils la même opération différemment ?** Les deux sens inversent la même permutation entre vue 2M et deux banques.

- **Les callbacks provoquent-ils des retours ou des appels réentrants inattendus ?** Les deux callbacks de mapping surviennent après toutes les copies.

### Bloc 5 — Méthodes et traitements

- **Les préconditions et effets sont-ils clairement identifiables ?** Bit 1M sélectionne la séparation ; sinon entrelacement ; les données sont traitées dans le même ordre.

- **Plusieurs méthodes ne font-elles que transmettre les mêmes arguments ?** Pas de relais interne sans traitement dans la puce.

- **Peut-on fusionner un enchaînement toujours exécuté ensemble ?** Les deux sens partagent la préparation des vues.

- **À l’inverse, un traitement fréquent embarque-t-il des cas rares qui devraient être isolés ?** Aucun cas rare dans la boucle ; le choix de mode est fait avant.

- **Les valeurs retournées évitent-elles de refaire une recherche ou un calcul ?** Retour void ; les vues finales contiennent directement les données.

### Bloc 6 — Boucles et progression

- **Chaque boucle produit-elle une progression utile ?** Chaque tour transfère une paire de mots.

- **Recommence-t-elle un parcours déjà effectué ?** Une passe sur les 65536 paires, pas de recherche.

- **Contient-elle des recherches imbriquées, scans complets ou recalculs évitables ?** Suppression des incréments/reconstructions de trois vues ArrayPointer à chaque paire.

- **Les bornes, sorties, reprises et compteurs sont-ils corrects ?** 65536 mots par banque et 131072 mots dans la vue 2M ; dernier index 2*i+1 vaut 131071.

- **Une liste est-elle reparcourue pour retrouver une information déjà disponible ?** Aucune liste.

### Bloc 7 — Fréquence et regroupement du travail

- **Le traitement est-il exécuté par instruction, accès mémoire, échantillon, ligne ou image ?** Par conversion de mode, pas par accès RAM.

- **Cette granularité est-elle nécessaire ?** Le choix de deux représentations permet ensuite les accès directs des différentes vues.

- **Peut-on préparer une fois puis traiter plusieurs éléments ?** Les trois spans sont préparées une fois.

- **Les initialisations, acquisitions et validations stables peuvent-elles vivre pendant tout le lot ?** Pas d’acquisition par mot.

- **Les frontières de lot préservent-elles les interactions matérielles attendues ?** Le mapping ne change qu’après la permutation complète.

### Bloc 8 — Calculs et états redondants

- **Recalcule-t-on une valeur dont les entrées n’ont pas changé ?** Les index sont calculés une fois par paire.

- **Relit-on plusieurs fois les mêmes registres, propriétés ou configurations ?** Pas de relecture de configuration dans la boucle.

- **Maintient-on plusieurs copies d’une information sans nécessité ?** Deux représentations hôtes de la même RAM sont conservées pour les vues 1M/2M ; pas de troisième copie ajoutée.

- **Les recalculs et notifications sont-ils déclenchés uniquement par les changements pertinents ?** Pas de notification par mot ; deux commandes en fin de branche.

- **Les états dérivés sont-ils invalidés précisément ?** La fonction conserve les appels de mapping existants.

### Bloc 9 — Accès mémoire et bus

- **La RAM ordinaire emprunte-t-elle un chemin direct approprié ?** Accès directs aux spans des banques courantes et de _wordRam2M.

- **Les accès aux registres matériels conservent-ils leurs effets ?** Aucun registre ordinaire écrit par la conversion.

- **Les traductions d’adresse, masques, miroirs, alignements et tailles sont-ils corrects ?** Permutation paire/impair des mots, mêmes tailles et mêmes banques.

- **Les lectures ou écritures sont-elles répétées, fractionnées ou converties inutilement ?** Deux lectures et deux écritures de mots par paire, ordre inchangé.

- **Les transferts contigus peuvent-ils utiliser les opérations par blocs existantes ?** Pas de CopyTo brut équivalent à cette permutation ; aucune vectorisation modifiant l’ordre introduite.

### Bloc 10 — Copies, conversions et allocations

- **Existe-t-il des copies de buffers ou d’état évitables ?** Copie entre les deux représentations conservée ; pas de buffer intermédiaire.

- **Les conversions de types, formats ou boutismes sont-elles répétées ?** MemoryMarshal.Cast préparé une fois par vue ; les mots natifs sont copiés sans conversion de boutisme.

- **Des tableaux, listes, delegates ou objets sont-ils créés dans les chemins fréquents ?** Spans locales, aucune allocation heap.

- **Les capacités et buffers sont-ils réutilisés correctement ?** Tableaux et banques actuelles réutilisés.

- **Un résultat peut-il être écrit directement dans sa destination finale ?** Chaque mot est écrit dans sa destination finale.

### Bloc 11 — Caches et réutilisation

- **Les clés représentent-elles toutes les conditions nécessaires, sans variations artificielles ?** Pas de cache.

- **Recherche-t-on les données ou traductions existantes avant de les reconstruire ?** Les vues actuelles de WordRam sont récupérées à chaque conversion.

- **Des entrées identiques ou des régions recouvrantes dupliquent-elles le stockage ?** Deux représentations existantes, pas de stockage supplémentaire.

- **Les invalidations sont-elles trop larges ou trop fréquentes ?** Pas d’invalidation de table.

- **Les évictions provoquent-elles un cycle de reconstruction du travail encore utile ?** Pas d’éviction.

- **Les index correspondent-ils aux éléments réellement disponibles ?** Index de paire et index dans chaque banque bornés par les tailles fixes.

### Bloc 12 — Files, FIFO et saturation

- **Capacités, occupation, producteurs et consommateurs sont-ils cohérents ?** Pas de FIFO.

- **Une saturation entraîne-t-elle une perte silencieuse, un écrasement ou une boucle ?** Pas de saturation.

- **Les données consommées sont-elles retirées exactement une fois ?** Chaque paire traitée une fois.

- **Les données en attente conservent-elles leur ordre et leur durée de vie ?** Ordre des copies conservé, y compris si des vues se recouvrent.

- **Les traitements reprennent-ils correctement après saturation, annulation ou interruption ?** Pas de reprise interne.

### Bloc 13 — Temps émulé et ordonnancement

- **Les cycles sont-ils comptés une seule fois, sans oubli ni double débit ?** Aucun cycle guest ajouté pour cette permutation logicielle des vues.

- **Les reliquats et dépassements sont-ils conservés correctement ?** Pas de reliquat.

- **Recalcule-t-on inutilement les prochaines échéances ?** Pas d’échéance.

- **Des barrières logicielles imposent-elles des sorties ou attentes évitables ?** Aucune attente.

- **Les événements sont-ils délivrés au bon moment et dans le bon ordre ?** Les commandes de mapping gardent leur ordre après la copie.

- **La taille d’un bloc est-elle artificiellement confondue avec un quantum indivisible ?** Pas de quantum CPU imposé.

### Bloc 14 — Synchronisation et propriété

- **Chaque état mutable appartient-il à la bonne instance ?** RAM de l’instance ; spans locales empruntées aux tableaux.

- **Les puces restent-elles sur le thread machine dans le mode retenu ?** La machine choisit l’exécution ; le reset dur externe ferme le worker avant scd_reset.

- **Y a-t-il des verrous, opérations atomiques ou attentes inutiles sur des données exclusivement locales ?** Pas de verrou.

- **Des ressources sont-elles acquises et libérées à répétition sans changement de propriétaire ?** Pas de ressource acquise.

- **Les échanges entre threads ont-ils une publication et une consommation clairement définies ?** Appel synchrone ; aucune publication de mapping pendant la copie.

### Bloc 15 — Dépendances et possibilités de traitement groupé

- **Quelles opérations dépendent réellement du résultat précédent ?** Chaque paire est copiée dans le même ordre que les anciens pointeurs.

- **Quelles opérations indépendantes sont inutilement sérialisées ?** Pas de synchronisation ajoutée par paire.

- **Peut-on regrouper ou vectoriser certains calculs sans changer leurs résultats ?** Indexation directe par spans ; pas de nouvel algorithme SIMD.

- **Peut-on différer une publication jusqu’à sa consommation effective ?** Publication déjà différée jusqu’à la fin de la permutation.

- **Les changements préservent-ils les arrondis, saturations, débordements et effets matériels ?** Même copie ushort native ; index maximaux inférieurs à int.MaxValue, sans changement de débordement utile.

### Bloc 16 — Contrats des helpers et du dynarec

- **Les lectures, écritures et effets déclarés correspondent-ils au traitement réel ?** Pas de déclaration d’effet dynarec.

- **Des effets trop larges détruisent-ils inutilement les valeurs conservées ?** Pas d’invalidation native ajoutée.

- **Les continuations et sorties reprennent-elles au bon endroit, sans refaire un effet déjà appliqué ?** Pas de continuation.

- **Les changements de contexte provoquent-ils des sorties nécessaires ou artificielles ?** Les deux commandes de mapping existantes restent celles du raccordement machine.

- **Des replis interprétés subsistent-ils pour compenser une limite logicielle évitable ?** Pas de repli interprété.

### Bloc 17 — Cycle de vie et ressources

- **Initialisation, reset, restauration et arrêt rétablissent-ils des états cohérents ?** Les routes de changement de mode et de reset sont conservées ; la restauration machine établit sa carte séparément.

- **Les abonnements, handles, mappings et buffers sont-ils libérés exactement une fois ?** Spans non propriétaires ; rien à libérer.

- **Des caches sont-ils vidés alors que leur contenu reste valide ?** Aucune table vidée.

- **Un reset partiel détruit-il inutilement des ressources coûteuses ?** Pas de destruction ni de réallocation.

- **Une ancienne référence peut-elle survivre à une reconfiguration ?** Les spans expirent au retour ; les banques sont relues à l’appel suivant.

### Bloc 18 — Erreurs et diagnostics

- **Les exceptions sont-elles utilisées comme contrôle de flux fréquent ?** Pas d’exception explicite de contrôle courant.

- **Les erreurs sont-elles avalées, transformées en succès ou masquées par un repli ?** Pas de repli.

- **Les journaux construisent-ils des chaînes ou parcourent-ils des données dans le chemin courant ?** Pas de log.

- **Les contrôles identiques sont-ils répétés à plusieurs couches sans changement intermédiaire ?** Pas de contrôle répété par mot au niveau logiciel ajouté.

- **Les validations nécessaires sont-elles placées au bon niveau ?** Les fenêtres viennent de WordRam et de la RAM interne ; pas d’entrée de format de fichier.

### Bloc 19 — Cohérence après réorganisation

- **Tous les appelants, namespaces, références et projets suivent-ils les déplacements ?** Signature publique conservée ; ancien nom de constante remplacé dans les deux boucles.

- **Les anciens chemins et doublons sont-ils effectivement retirés ?** Import Common.Memory et les trois ArrayPointer retirés de ce fichier.

- **Les contrats publics restent-ils cohérents et limités au nécessaire ?** Aucune nouvelle API.

- **La documentation décrit-elle le fonctionnement conservé ?** Permutation, ordre de copie et callbacks conservés ; aucun build ni test exécuté, aucun temps ou gain FPS annoncé.

## Fichier : Services/Registers/Mce.Main.Register.Read.Byte.cs

### Bloc 1 — Responsabilité et emplacement

- **Le fichier représente-t-il une responsabilité clairement définie ?** Oui : lectures byte des registres accessibles au bus principal.

- **Appartient-il à la machine, à une puce, à un module intégré ou à un service commun ?** Service de registres de MCE.

- **Contient-il des comportements propres à d’autres machines qui devraient être séparés ?** La sélection de la zone CPU reste dans les boards SegaEmu ; pas d’assemblage de machine dans ce fichier.

- **Respecte-t-il les API publiques et le sens des dépendances ?** Appels CPU via l’API publique ; synchronisation et polling passent par IMceBus.

### Bloc 2 — Utilité réelle

- **Le fichier et ses méthodes sont-ils effectivement utilisés ?** Les handlers Main.Memory des boards raccordent ReadMainByte dans leur zone CD ; tests existants de communication et masques.

- **Existe-t-il une ancienne implémentation, un chemin abandonné ou une fonctionnalité dupliquée ?** Pas d’ancien décodeur conservé dans ce fichier.

- **Certains paramètres, champs, résultats ou calculs ne servent-ils plus ?** address sert au décodage et à l’open bus ; index est limité à six bits.

- **Les variantes et conditions de compilation ont-elles encore un consommateur ?** Cas mémoire, statut CDC, flags, reset et communication ont des effets différents.

### Bloc 3 — Découpage et nommage

- **Le nom décrit-il précisément le contenu ?** Oui : Mce.Main.Register.Read.Byte.

- **Les méthodes regroupées travaillent-elles sur la même responsabilité ?** Même responsabilité : lecture byte du port principal.

- **Certains fichiers fragmentent-ils artificiellement une seule opération ?** Séparation byte/word conservée : leurs registres spéciaux et synchronisations diffèrent.

- **Les namespaces, noms de types et visibilité correspondent-ils à leur propriétaire ?** Mce et namespace conservés, méthode publique de port.

- **Les fichiers sont-ils rangés dans les dossiers correspondant à leur responsabilité ?** Dans Services/Registers ; valeurs nommées dans Constants/Mce.Register.Constants.cs.

- **Les textes et valeurs en brut sont-ils isolés dans des ressources ou des constantes ?** Masque d’adresse, bornes, lanes, adresses et masques de retour nommés ; casts imbriqués retirés.

- **Les traductions sont-elles existantes pour tous les textes visibles par l’utilisateur ainsi que pour les messages d’erreur et de log ?** Aucun texte visible.

### Bloc 4 — Parcours complet des appels

- **Qui appelle cette méthode, combien de fois et pour quelle quantité de travail ?** Le bus CPU principal appelle la méthode par accès dans la zone CD.

- **Traverse-t-on des wrappers, interfaces, delegates ou conversions successifs sans nécessité ?** Appel direct puis ports IMceBus nécessaires à la coordination ; aucune nouvelle couche.

- **Une opération est-elle envoyée au mauvais composant, puis reroutée ?** Les boards gardent le décodage de zone ; MCE garde celui de ses registres.

- **Plusieurs chemins réalisent-ils la même opération différemment ?** ReadMainWord a des effets CDC/stopwatch spécifiques ; pas de fusion aveugle avec byte.

- **Les callbacks provoquent-ils des retours ou des appels réentrants inattendus ?** SynchronizeSubCpu peut exécuter le CPU secondaire et modifier les registres ; les lectures restent après ce callback.

### Bloc 5 — Méthodes et traitements

- **Les préconditions et effets sont-ils clairement identifiables ?** Adresse ramenée à six bits ; statuts masqués, registre CDC bas nul, autres octets ou open bus.

- **Plusieurs méthodes ne font-elles que transmettre les mêmes arguments ?** Aucun relais sans traitement.

- **Peut-on fusionner un enchaînement toujours exécuté ensemble ?** Les cas avec callbacks distincts ne sont pas regroupés.

- **À l’inverse, un traitement fréquent embarque-t-il des cas rares qui devraient être isolés ?** Open bus reste isolé après les registres accessibles.

- **Les valeurs retournées évitent-elles de refaire une recherche ou un calcul ?** Retour direct de l’octet courant, sans recherche répétée.

### Bloc 6 — Boucles et progression

- **Chaque boucle produit-elle une progression utile ?** Pas de boucle dans le décodeur.

- **Recommence-t-elle un parcours déjà effectué ?** Pas de parcours.

- **Contient-elle des recherches imbriquées, scans complets ou recalculs évitables ?** Conditions fixes, aucun scan.

- **Les bornes, sorties, reprises et compteurs sont-ils corrects ?** Index 0..63 ; les registres ordinaires sont limités à <48 puis indexés par >>1.

- **Une liste est-elle reparcourue pour retrouver une information déjà disponible ?** Pas de liste.

### Bloc 7 — Fréquence et regroupement du travail

- **Le traitement est-il exécuté par instruction, accès mémoire, échantillon, ligne ou image ?** Par lecture byte CPU.

- **Cette granularité est-elle nécessaire ?** La synchronisation conserve l’observation des registres écrits par le secondaire.

- **Peut-on préparer une fois puis traiter plusieurs éléments ?** Pas de lot à substituer à des lectures avec effets de polling.

- **Les initialisations, acquisitions et validations stables peuvent-elles vivre pendant tout le lot ?** Les constantes sont compilées ; aucun état d’accès mis en cache.

- **Les frontières de lot préservent-elles les interactions matérielles attendues ?** Ordre synchronisation, polling et lecture inchangé.

### Bloc 8 — Calculs et états redondants

- **Recalcule-t-on une valeur dont les entrées n’ont pas changé ?** Index calculé une fois.

- **Relit-on plusieurs fois les mêmes registres, propriétés ou configurations ?** Les registres sont lus après les éventuelles synchronisations, pas mis en cache avant.

- **Maintient-on plusieurs copies d’une information sans nécessité ?** Pas de seconde copie d’état.

- **Les recalculs et notifications sont-ils déclenchés uniquement par les changements pertinents ?** Détection de polling aux mêmes adresses et masques.

- **Les états dérivés sont-ils invalidés précisément ?** Pas de cache de registre ajouté.

### Bloc 9 — Accès mémoire et bus

- **La RAM ordinaire emprunte-t-elle un chemin direct approprié ?** Registres lus directement dans leur tableau ; les octets hors zone vont à l’open bus.

- **Les accès aux registres matériels conservent-ils leurs effets ?** SynchronizeSubCpu et DetectMainPolling conservés exactement dans leurs cas.

- **Les traductions d’adresse, masques, miroirs, alignements et tailles sont-ils corrects ?** Masque 0x3f, limite 0x30, lane A0 et masques 0xc7 inchangés.

- **Les lectures ou écritures sont-elles répétées, fractionnées ou converties inutilement ?** Une lecture d’octet par résultat ; aucune lecture word substituée.

- **Les transferts contigus peuvent-ils utiliser les opérations par blocs existantes ?** Aucun transfert.

### Bloc 10 — Copies, conversions et allocations

- **Existe-t-il des copies de buffers ou d’état évitables ?** Pas de copie.

- **Les conversions de types, formats ou boutismes sont-elles répétées ?** Byte et index décodés sans casts redondants ; valeurs de retour inchangées.

- **Des tableaux, listes, delegates ou objets sont-ils créés dans les chemins fréquents ?** Aucune allocation locale ; dispatch CPU éventuel dans le raccordement multithread.

- **Les capacités et buffers sont-ils réutilisés correctement ?** Tableau de registres existant réutilisé.

- **Un résultat peut-il être écrit directement dans sa destination finale ?** Retour direct.

### Bloc 11 — Caches et réutilisation

- **Les clés représentent-elles toutes les conditions nécessaires, sans variations artificielles ?** Pas de cache.

- **Recherche-t-on les données ou traductions existantes avant de les reconstruire ?** Les valeurs sont relues à chaque accès.

- **Des entrées identiques ou des régions recouvrantes dupliquent-elles le stockage ?** Pas de stockage dupliqué.

- **Les invalidations sont-elles trop larges ou trop fréquentes ?** Pas d’invalidation.

- **Les évictions provoquent-elles un cycle de reconstruction du travail encore utile ?** Pas d’éviction.

- **Les index correspondent-ils aux éléments réellement disponibles ?** Index du tableau limité à 0..23 pour la zone ordinaire.

### Bloc 12 — Files, FIFO et saturation

- **Capacités, occupation, producteurs et consommateurs sont-ils cohérents ?** Pas de FIFO dans le décodeur.

- **Une saturation entraîne-t-elle une perte silencieuse, un écrasement ou une boucle ?** Pas de saturation.

- **Les données consommées sont-elles retirées exactement une fois ?** Une lecture par appel.

- **Les données en attente conservent-elles leur ordre et leur durée de vie ?** La synchronisation CPU attend sa réponse lorsque nécessaire.

- **Les traitements reprennent-ils correctement après saturation, annulation ou interruption ?** Pas de reprise interne.

### Bloc 13 — Temps émulé et ordonnancement

- **Les cycles sont-ils comptés une seule fois, sans oubli ni double débit ?** Pas de débit de cycle dans le décodeur ; les callbacks de polling peuvent céder l’exécution CPU.

- **Les reliquats et dépassements sont-ils conservés correctement ?** Pas de reliquat local.

- **Recalcule-t-on inutilement les prochaines échéances ?** Pas d’échéance calculée ici ; les échéances de polling restent dans la machine.

- **Des barrières logicielles imposent-elles des sorties ou attentes évitables ?** Synchronisation conservée pour statut CDC, flags et reset ; pas d’attente supplémentaire.

- **Les événements sont-ils délivrés au bon moment et dans le bon ordre ?** Les lectures sont effectuées après la synchronisation, dans l’ordre antérieur.

- **La taille d’un bloc est-elle artificiellement confondue avec un quantum indivisible ?** Aucun quantum imposé par MCE.

### Bloc 14 — Synchronisation et propriété

- **Chaque état mutable appartient-il à la bonne instance ?** Registres de l’instance ; CPU et polling appartiennent à la machine.

- **Les puces restent-elles sur le thread machine dans le mode retenu ?** IMceBus route vers le propriétaire lorsque le worker est actif.

- **Y a-t-il des verrous, opérations atomiques ou attentes inutiles sur des données exclusivement locales ?** Pas de verrou MCE.

- **Des ressources sont-elles acquises et libérées à répétition sans changement de propriétaire ?** Pas de ressource acquise.

- **Les échanges entre threads ont-ils une publication et une consommation clairement définies ?** Le raccordement utilise les requêtes de propriétaire déjà examinées ; pas de référence mutable gardée pendant l’attente.

### Bloc 15 — Dépendances et possibilités de traitement groupé

- **Quelles opérations dépendent réellement du résultat précédent ?** La donnée de statut dépend de l’achèvement de la synchronisation.

- **Quelles opérations indépendantes sont inutilement sérialisées ?** Pas de sérialisation ajoutée.

- **Peut-on regrouper ou vectoriser certains calculs sans changer leurs résultats ?** Pas de vectorisation utile pour une lecture unique avec effets.

- **Peut-on différer une publication jusqu’à sa consommation effective ?** La détection de polling reste au moment de la lecture.

- **Les changements préservent-ils les arrondis, saturations, débordements et effets matériels ?** Masques et décalages de polling identiques, y compris le bit 31 des dernières adresses de communication.

### Bloc 16 — Contrats des helpers et du dynarec

- **Les lectures, écritures et effets déclarés correspondent-ils au traitement réel ?** Aucune déclaration d’effet native ajoutée.

- **Des effets trop larges détruisent-ils inutilement les valeurs conservées ?** Aucun cache de valeur conservé à travers les callbacks.

- **Les continuations et sorties reprennent-elles au bon endroit, sans refaire un effet déjà appliqué ?** Pas de continuation modifiée.

- **Les changements de contexte provoquent-ils des sorties nécessaires ou artificielles ?** Aucun changement de contexte natif déclenché directement.

- **Des replis interprétés subsistent-ils pour compenser une limite logicielle évitable ?** Pas de repli introduit.

### Bloc 17 — Cycle de vie et ressources

- **Initialisation, reset, restauration et arrêt rétablissent-ils des états cohérents ?** Les registres reflètent reset/restauration sans cache local.

- **Les abonnements, handles, mappings et buffers sont-ils libérés exactement une fois ?** Aucune ressource détenue.

- **Des caches sont-ils vidés alors que leur contenu reste valide ?** Aucune table vidée.

- **Un reset partiel détruit-il inutilement des ressources coûteuses ?** Pas de destruction.

- **Une ancienne référence peut-elle survivre à une reconfiguration ?** Aucune vue ou valeur de registre conservée entre appels.

### Bloc 18 — Erreurs et diagnostics

- **Les exceptions sont-elles utilisées comme contrôle de flux fréquent ?** Pas d’exception explicite de contrôle courant.

- **Les erreurs sont-elles avalées, transformées en succès ou masquées par un repli ?** Les octets réservés et l’open bus gardent leurs retours ; aucune erreur transformée en succès.

- **Les journaux construisent-ils des chaînes ou parcourent-ils des données dans le chemin courant ?** Pas de log.

- **Les contrôles identiques sont-ils répétés à plusieurs couches sans changement intermédiaire ?** Un seul décodage d’index.

- **Les validations nécessaires sont-elles placées au bon niveau ?** Décodage des registres dans MCE ; décodage de zone et timing CPU dans les boards.

### Bloc 19 — Cohérence après réorganisation

- **Tous les appelants, namespaces, références et projets suivent-ils les déplacements ?** Signature et handlers des boards inchangés.

- **Les anciens chemins et doublons sont-ils effectivement retirés ?** Ancien corps remplacé ; aucune seconde méthode créée.

- **Les contrats publics restent-ils cohérents et limités au nécessaire ?** Aucune API supplémentaire.

- **La documentation décrit-elle le fonctionnement conservé ?** Constantes et ordre des effets consignés ; aucune accélération mesurée, aucun test ou build exécuté.

## Raccordement du port hôte CDC

Le handshake et les bits du latch hôte sont maintenant traités par Mce.ReadCdcHost, méthode privée utilisée par les accès word principal/secondaire. IMceBus expose seulement PeekCdcTransferWord et AdvanceCdcTransferWord ; Scd les raccorde aux API publiques de LC8951. Le nouveau mot est toujours écrit dans le latch avant Advance, dont les callbacks peuvent publier la fin de transfert et l’IRQ. Les lectures qui ne correspondent pas au port actif retournent le latch sans traverser la machine.

Les sept anciens relais privés cdc_host_r des boards n’avaient aucun appelant et sont retirés. Le test existant HostPrefetchCompletionAndReadyFlagKeepTheirOrder passe désormais par Controller.ReadMainWord(0x08), avec les mêmes mots, adresses, flags et IRQ attendus. Aucun test ni build exécuté.

## Fichier : Services/Registers/Mce.Main.Register.Read.Word.cs

### Bloc 1 — Responsabilité et emplacement

- **Le fichier représente-t-il une responsabilité clairement définie ?** Oui : lectures word du port principal de MCE.

- **Appartient-il à la machine, à une puce, à un module intégré ou à un service commun ?** Service de registres de la puce.

- **Contient-il des comportements propres à d’autres machines qui devraient être séparés ?** Zone CPU et raccordements LC8951 restent dans la machine ; handshake du latch replacé dans MCE.

- **Respecte-t-il les API publiques et le sens des dépendances ?** Correction : la machine ne lit/modifie plus les registres du handshake hôte à la place du MCE.

### Bloc 2 — Utilité réelle

- **Le fichier et ses méthodes sont-ils effectivement utilisés ?** Les handlers Main.Memory appellent ReadMainWord ; le test existant de préfetch CDC utilise maintenant cette API.

- **Existe-t-il une ancienne implémentation, un chemin abandonné ou une fonctionnalité dupliquée ?** Ancien ReadCdcHost machine et sept relais privés de boards sans consommateur retirés.

- **Certains paramètres, champs, résultats ou calculs ne servent-ils plus ?** Adresse et index servent au décodage ; cycles sert à la valeur stopwatch.

- **Les variantes et conditions de compilation ont-elles encore un consommateur ?** Cas de mémoire, CDC, BootLatch, stopwatch et communication tous utilisés.

### Bloc 3 — Découpage et nommage

- **Le nom décrit-il précisément le contenu ?** Oui : Mce.Main.Register.Read.Word.

- **Les méthodes regroupées travaillent-elles sur la même responsabilité ?** Lecture word avec effets propres au port principal.

- **Certains fichiers fragmentent-ils artificiellement une seule opération ?** Byte/word restent distincts ; handshake partagé dans un helper privé MCE.

- **Les namespaces, noms de types et visibilité correspondent-ils à leur propriétaire ?** Mce et namespace conservés ; nouveau helper privé, pas d’API publique de handshake.

- **Les fichiers sont-ils rangés dans les dossiers correspondant à leur responsabilité ?** Dans Services/Registers ; constantes CDC, registre et timer rangées dans Constants.

- **Les textes et valeurs en brut sont-ils isolés dans des ressources ou des constantes ?** Masques, coût de tick, décalages et accès CDC nommés ; adresse BootLatch distincte du registre CDC secondaire au même numéro.

- **Les traductions sont-elles existantes pour tous les textes visibles par l’utilisateur ainsi que pour les messages d’erreur et de log ?** Aucun texte visible.

### Bloc 4 — Parcours complet des appels

- **Qui appelle cette méthode, combien de fois et pour quelle quantité de travail ?** Le bus CPU principal appelle la méthode par accès ; ReadCdcHost prépare éventuellement le mot suivant.

- **Traverse-t-on des wrappers, interfaces, delegates ou conversions successifs sans nécessité ?** Les retours de latch inactif ne traversent plus la machine ; transfert actif utilise Peek puis Advance via le bus.

- **Une opération est-elle envoyée au mauvais composant, puis reroutée ?** Handshake du latch géré par MCE ; LC8951 appelé uniquement par le raccordement machine.

- **Plusieurs chemins réalisent-ils la même opération différemment ?** Word comporte un accès CDC, un stopwatch et une synchronisation communication qui diffèrent de byte.

- **Les callbacks provoquent-ils des retours ou des appels réentrants inattendus ?** SynchronizeSubCpu précède les lectures concernées ; la nouvelle lecture de latch reste avant les callbacks de fin déclenchés par Advance.

### Bloc 5 — Méthodes et traitements

- **Les préconditions et effets sont-ils clairement identifiables ?** Masque d’adresse de six bits ; statuts et stopwatch masqués selon le port ; accès hôte avec préfetch.

- **Plusieurs méthodes ne font-elles que transmettre les mêmes arguments ?** Ancien relais de handshake machine supprimé.

- **Peut-on fusionner un enchaînement toujours exécuté ensemble ?** Les quatre accès word hôtes main/sub en lecture/écriture utilisent le même ReadCdcHost privé.

- **À l’inverse, un traitement fréquent embarque-t-il des cas rares qui devraient être isolés ?** Open bus après les registres accessibles ; transfert CDC seulement lorsque son port est actif.

- **Les valeurs retournées évitent-elles de refaire une recherche ou un calcul ?** Retourne le latch précédent tout en préparant le suivant, comme avant.

### Bloc 6 — Boucles et progression

- **Chaque boucle produit-elle une progression utile ?** Pas de boucle dans le décodeur.

- **Recommence-t-elle un parcours déjà effectué ?** Pas de parcours.

- **Contient-elle des recherches imbriquées, scans complets ou recalculs évitables ?** Conditions fixes sans scan.

- **Les bornes, sorties, reprises et compteurs sont-ils corrects ?** Index 0..63, zone ordinaire <48 et tableau indexé par >>1.

- **Une liste est-elle reparcourue pour retrouver une information déjà disponible ?** Pas de liste.

### Bloc 7 — Fréquence et regroupement du travail

- **Le traitement est-il exécuté par instruction, accès mémoire, échantillon, ligne ou image ?** Par lecture word CPU.

- **Cette granularité est-elle nécessaire ?** Le latch et les registres peuvent changer à la synchronisation ; pas de mise en cache entre accès.

- **Peut-on préparer une fois puis traiter plusieurs éléments ?** Coût de tick constant ; pas de batch de lectures à substituer aux effets matériels.

- **Les initialisations, acquisitions et validations stables peuvent-elles vivre pendant tout le lot ?** Pas d’acquisition de ressource.

- **Les frontières de lot préservent-elles les interactions matérielles attendues ?** Ordre synchronisation, lecture, préfetch et avancement conservé.

### Bloc 8 — Calculs et états redondants

- **Recalcule-t-on une valeur dont les entrées n’ont pas changé ?** Index calculé une fois ; aucune valeur de registre conservée entre appels.

- **Relit-on plusieurs fois les mêmes registres, propriétés ou configurations ?** Les lectures restent après les callbacks qui peuvent modifier l’état.

- **Maintient-on plusieurs copies d’une information sans nécessité ?** Pas de nouvelle copie de latch.

- **Les recalculs et notifications sont-ils déclenchés uniquement par les changements pertinents ?** Polling aux mêmes adresses et mêmes masques.

- **Les états dérivés sont-ils invalidés précisément ?** Pas de cache de registre.

### Bloc 9 — Accès mémoire et bus

- **La RAM ordinaire emprunte-t-elle un chemin direct approprié ?** Registres directs ; open bus pour les zones non accessibles.

- **Les accès aux registres matériels conservent-ils leurs effets ?** CDC conserve le préfetch et l’avancement ; BootLatch conserve son port machine.

- **Les traductions d’adresse, masques, miroirs, alignements et tailles sont-ils corrects ?** Masques 0x3f et 0xffc7 conservés ; statut CDC word reste high << 8, sans le masque du retour byte.

- **Les lectures ou écritures sont-elles répétées, fractionnées ou converties inutilement ?** Une lecture word demandée ; pas de simulation par deux accès byte aux effets différents.

- **Les transferts contigus peuvent-ils utiliser les opérations par blocs existantes ?** Pas de transfert par blocs à ce niveau.

### Bloc 10 — Copies, conversions et allocations

- **Existe-t-il des copies de buffers ou d’état évitables ?** Pas de copie de buffer.

- **Les conversions de types, formats ou boutismes sont-elles répétées ?** Stopwatch conserve uint pour la différence de cycles ; byte/ushort promus en uint sans casts superflus.

- **Des tableaux, listes, delegates ou objets sont-ils créés dans les chemins fréquents ?** Aucune allocation locale ; éventuel dispatch CPU dans la machine.

- **Les capacités et buffers sont-ils réutilisés correctement ?** Registres existants réutilisés.

- **Un résultat peut-il être écrit directement dans sa destination finale ?** Retour direct du résultat.

### Bloc 11 — Caches et réutilisation

- **Les clés représentent-elles toutes les conditions nécessaires, sans variations artificielles ?** Pas de cache.

- **Recherche-t-on les données ou traductions existantes avant de les reconstruire ?** Les valeurs sont relues à chaque accès.

- **Des entrées identiques ou des régions recouvrantes dupliquent-elles le stockage ?** Pas de stockage dupliqué.

- **Les invalidations sont-elles trop larges ou trop fréquentes ?** Pas d’invalidation.

- **Les évictions provoquent-elles un cycle de reconstruction du travail encore utile ?** Pas d’éviction.

- **Les index correspondent-ils aux éléments réellement disponibles ?** Index ordinaire limité à 0..23.

### Bloc 12 — Files, FIFO et saturation

- **Capacités, occupation, producteurs et consommateurs sont-ils cohérents ?** Pas de FIFO dans le décodeur.

- **Une saturation entraîne-t-elle une perte silencieuse, un écrasement ou une boucle ?** Pas de saturation.

- **Les données consommées sont-elles retirées exactement une fois ?** ReadCdcHost avance au plus un mot lorsque son accès est accepté.

- **Les données en attente conservent-elles leur ordre et leur durée de vie ?** Le latch précédent est retourné ; le suivant est chargé avant Advance.

- **Les traitements reprennent-ils correctement après saturation, annulation ou interruption ?** Pas de reprise interne.

### Bloc 13 — Temps émulé et ordonnancement

- **Les cycles sont-ils comptés une seule fois, sans oubli ni double débit ?** Pas de débit de cycles ajouté ; le stopwatch utilise la même unité de 1536 cycles.

- **Les reliquats et dépassements sont-ils conservés correctement ?** Différence cycles - Stopwatch en uint unchecked puis masque douze bits, comme avant.

- **Recalcule-t-on inutilement les prochaines échéances ?** Pas d’échéance calculée ici.

- **Des barrières logicielles imposent-elles des sorties ou attentes évitables ?** Synchronisation secondaire gardée si CDC non ready, et pour les mots de communication.

- **Les événements sont-ils délivrés au bon moment et dans le bon ordre ?** Les callbacks restent aux mêmes points ; masque de polling word sur les deux lanes conservé.

- **La taille d’un bloc est-elle artificiellement confondue avec un quantum indivisible ?** Aucun quantum imposé.

### Bloc 14 — Synchronisation et propriété

- **Chaque état mutable appartient-il à la bonne instance ?** Registres et latch de l’instance ; CPU/CDC raccordés par la machine.

- **Les puces restent-elles sur le thread machine dans le mode retenu ?** Le bus appelle le propriétaire CPU lorsque nécessaire.

- **Y a-t-il des verrous, opérations atomiques ou attentes inutiles sur des données exclusivement locales ?** Pas de verrou MCE.

- **Des ressources sont-elles acquises et libérées à répétition sans changement de propriétaire ?** Pas de ressource acquise.

- **Les échanges entre threads ont-ils une publication et une consommation clairement définies ?** Aucune vue mutable conservée au-delà des callbacks.

### Bloc 15 — Dépendances et possibilités de traitement groupé

- **Quelles opérations dépendent réellement du résultat précédent ?** La lecture hôte dépend de la synchronisation éventuelle ; le latch doit être écrit avant Advance.

- **Quelles opérations indépendantes sont inutilement sérialisées ?** Pas de sérialisation extérieure ajoutée.

- **Peut-on regrouper ou vectoriser certains calculs sans changer leurs résultats ?** Pas de SIMD utile à une lecture word isolée avec effets.

- **Peut-on différer une publication jusqu’à sa consommation effective ?** La republication CDC garde son ordre après chargement du latch.

- **Les changements préservent-ils les arrondis, saturations, débordements et effets matériels ?** Masques, retours uint, soustraction circulaire et données attendues conservés.

### Bloc 16 — Contrats des helpers et du dynarec

- **Les lectures, écritures et effets déclarés correspondent-ils au traitement réel ?** Les effets de registre et de latch restent réels ; aucun effet natif artificiel ajouté.

- **Des effets trop larges détruisent-ils inutilement les valeurs conservées ?** Pas de cache de valeur à travers une synchronisation.

- **Les continuations et sorties reprennent-elles au bon endroit, sans refaire un effet déjà appliqué ?** Pas de continuation modifiée.

- **Les changements de contexte provoquent-ils des sorties nécessaires ou artificielles ?** Aucun changement de contexte natif déclenché directement.

- **Des replis interprétés subsistent-ils pour compenser une limite logicielle évitable ?** Pas de repli introduit.

### Bloc 17 — Cycle de vie et ressources

- **Initialisation, reset, restauration et arrêt rétablissent-ils des états cohérents ?** Les registres et le latch suivent reset/restauration sans cache local.

- **Les abonnements, handles, mappings et buffers sont-ils libérés exactement une fois ?** Aucune ressource détenue.

- **Des caches sont-ils vidés alors que leur contenu reste valide ?** Aucune table vidée.

- **Un reset partiel détruit-il inutilement des ressources coûteuses ?** Pas de destruction.

- **Une ancienne référence peut-elle survivre à une reconfiguration ?** Aucune vue conservée entre appels.

### Bloc 18 — Erreurs et diagnostics

- **Les exceptions sont-elles utilisées comme contrôle de flux fréquent ?** Pas d’exception explicite de contrôle courant.

- **Les erreurs sont-elles avalées, transformées en succès ou masquées par un repli ?** Open bus et retours de latch conservent leur sémantique ; pas de repli d’erreur.

- **Les journaux construisent-ils des chaînes ou parcourent-ils des données dans le chemin courant ?** Pas de log.

- **Les contrôles identiques sont-ils répétés à plusieurs couches sans changement intermédiaire ?** Un seul décodage d’index.

- **Les validations nécessaires sont-elles placées au bon niveau ?** Décodage des ports dans MCE ; échanges et timing des CPU dans la machine.

### Bloc 19 — Cohérence après réorganisation

- **Tous les appelants, namespaces, références et projets suivent-ils les déplacements ?** Signatures ReadMainWord/ReadMainByte inchangées ; interface bus et ses deux implémentations adaptées aux ports Peek/Advance.

- **Les anciens chemins et doublons sont-ils effectivement retirés ?** Ancien handshake machine et relais de boards retirés ; un seul helper de handshake MCE.

- **Les contrats publics restent-ils cohérents et limités au nécessaire ?** Pas de nouvelle API publique de handshake ; deux opérations matérielles CDC sur IMceBus.

- **La documentation décrit-elle le fonctionnement conservé ?** Test existant de préfetch adapté avec les mêmes attentes numériques ; aucun test ou build exécuté, aucun gain FPS annoncé.

## Fichier : Constants/Mce.Cdc.Constants.cs

### Bloc 1 — Responsabilité et emplacement

- **Le fichier représente-t-il une responsabilité clairement définie ?** Oui : bits et sélecteurs du port hôte CDC du MCE.

- **Appartient-il à la machine, à une puce, à un module intégré ou à un service commun ?** Constantes privées de la puce.

- **Contient-il des comportements propres à d’autres machines qui devraient être séparés ?** Pas de connaissance de machine concrète.

- **Respecte-t-il les API publiques et le sens des dépendances ?** Aucune dépendance vers LC8951 ou un projet Emulation.

### Bloc 2 — Utilité réelle

- **Le fichier et ses méthodes sont-ils effectivement utilisés ?** Les constantes sont consommées par les accès hôtes et le contrôle CDC.

- **Existe-t-il une ancienne implémentation, un chemin abandonné ou une fonctionnalité dupliquée ?** Pas de variante abandonnée.

- **Certains paramètres, champs, résultats ou calculs ne servent-ils plus ?** Aucune valeur sans consommateur.

- **Les variantes et conditions de compilation ont-elles encore un consommateur ?** Pas de compilation conditionnelle.

### Bloc 3 — Découpage et nommage

- **Le nom décrit-il précisément le contenu ?** Oui : Mce.Cdc.Constants.

- **Les méthodes regroupées travaillent-elles sur la même responsabilité ?** Même protocole de latch hôte.

- **Certains fichiers fragmentent-ils artificiellement une seule opération ?** Constantes regroupées dans un seul fichier, sans helper artificiel.

- **Les namespaces, noms de types et visibilité correspondent-ils à leur propriétaire ?** Constantes privées dans le type partiel Mce.

- **Les fichiers sont-ils rangés dans les dossiers correspondant à leur responsabilité ?** Dans Constants.

- **Les textes et valeurs en brut sont-ils isolés dans des ressources ou des constantes ?** Toutes les valeurs sont nommées.

- **Les traductions sont-elles existantes pour tous les textes visibles par l’utilisateur ainsi que pour les messages d’erreur et de log ?** Aucun texte visible.

### Bloc 4 — Parcours complet des appels

- **Qui appelle cette méthode, combien de fois et pour quelle quantité de travail ?** Références directes par les méthodes de registres ; pas d’appel exécuté par ce fichier.

- **Traverse-t-on des wrappers, interfaces, delegates ou conversions successifs sans nécessité ?** Aucun wrapper.

- **Une opération est-elle envoyée au mauvais composant, puis reroutée ?** Aucune opération envoyée ailleurs.

- **Plusieurs chemins réalisent-ils la même opération différemment ?** Les quatre accès word utilisent les mêmes sélecteurs.

- **Les callbacks provoquent-ils des retours ou des appels réentrants inattendus ?** Aucun callback dans les déclarations.

### Bloc 5 — Méthodes et traitements

- **Les préconditions et effets sont-ils clairement identifiables ?** Valeurs compile-time des ports et flags, identiques aux anciens littéraux.

- **Plusieurs méthodes ne font-elles que transmettre les mêmes arguments ?** Aucune méthode.

- **Peut-on fusionner un enchaînement toujours exécuté ensemble ?** Rien à fusionner.

- **À l’inverse, un traitement fréquent embarque-t-il des cas rares qui devraient être isolés ?** Aucun traitement.

- **Les valeurs retournées évitent-elles de refaire une recherche ou un calcul ?** Aucun résultat calculé.

### Bloc 6 — Boucles et progression

- **Chaque boucle produit-elle une progression utile ?** Pas de boucle.

- **Recommence-t-elle un parcours déjà effectué ?** Pas de parcours.

- **Contient-elle des recherches imbriquées, scans complets ou recalculs évitables ?** Pas de recherche.

- **Les bornes, sorties, reprises et compteurs sont-ils corrects ?** Bits et masques inchangés.

- **Une liste est-elle reparcourue pour retrouver une information déjà disponible ?** Pas de liste.

### Bloc 7 — Fréquence et regroupement du travail

- **Le traitement est-il exécuté par instruction, accès mémoire, échantillon, ligne ou image ?** Constantes incorporées dans les accès hôtes.

- **Cette granularité est-elle nécessaire ?** Aucune granularité imposée.

- **Peut-on préparer une fois puis traiter plusieurs éléments ?** Pas de travail à préparer.

- **Les initialisations, acquisitions et validations stables peuvent-elles vivre pendant tout le lot ?** Pas d’acquisition.

- **Les frontières de lot préservent-elles les interactions matérielles attendues ?** Aucune frontière de lot.

### Bloc 8 — Calculs et états redondants

- **Recalcule-t-on une valeur dont les entrées n’ont pas changé ?** Pas de recalcul.

- **Relit-on plusieurs fois les mêmes registres, propriétés ou configurations ?** Pas de lecture de configuration.

- **Maintient-on plusieurs copies d’une information sans nécessité ?** Pas de copie d’état mutable.

- **Les recalculs et notifications sont-ils déclenchés uniquement par les changements pertinents ?** Pas de notification.

- **Les états dérivés sont-ils invalidés précisément ?** Pas d’état dérivé.

### Bloc 9 — Accès mémoire et bus

- **La RAM ordinaire emprunte-t-elle un chemin direct approprié ?** Pas d’accès RAM dans ce fichier.

- **Les accès aux registres matériels conservent-ils leurs effets ?** Les consommateurs conservent leurs effets de latch.

- **Les traductions d’adresse, masques, miroirs, alignements et tailles sont-ils corrects ?** 0x42/0x43 identifient les deux accès, 0x47 les bits d’acceptation, 0x80 la fin et 0x40/0xbf data-ready.

- **Les lectures ou écritures sont-elles répétées, fractionnées ou converties inutilement ?** Aucun accès répété par les déclarations.

- **Les transferts contigus peuvent-ils utiliser les opérations par blocs existantes ?** Pas de transfert.

### Bloc 10 — Copies, conversions et allocations

- **Existe-t-il des copies de buffers ou d’état évitables ?** Pas de copie.

- **Les conversions de types, formats ou boutismes sont-elles répétées ?** Pas de conversion exécutée ici.

- **Des tableaux, listes, delegates ou objets sont-ils créés dans les chemins fréquents ?** Pas d’allocation.

- **Les capacités et buffers sont-ils réutilisés correctement ?** Pas de buffer.

- **Un résultat peut-il être écrit directement dans sa destination finale ?** Pas de destination.

### Bloc 11 — Caches et réutilisation

- **Les clés représentent-elles toutes les conditions nécessaires, sans variations artificielles ?** Pas de cache.

- **Recherche-t-on les données ou traductions existantes avant de les reconstruire ?** Pas de reconstruction.

- **Des entrées identiques ou des régions recouvrantes dupliquent-elles le stockage ?** Pas de stockage mutable dupliqué.

- **Les invalidations sont-elles trop larges ou trop fréquentes ?** Pas d’invalidation.

- **Les évictions provoquent-elles un cycle de reconstruction du travail encore utile ?** Pas d’éviction.

- **Les index correspondent-ils aux éléments réellement disponibles ?** Aucun index calculé ici.

### Bloc 12 — Files, FIFO et saturation

- **Capacités, occupation, producteurs et consommateurs sont-ils cohérents ?** Pas de FIFO.

- **Une saturation entraîne-t-elle une perte silencieuse, un écrasement ou une boucle ?** Pas de saturation.

- **Les données consommées sont-elles retirées exactement une fois ?** Pas de consommation.

- **Les données en attente conservent-elles leur ordre et leur durée de vie ?** Pas de file.

- **Les traitements reprennent-ils correctement après saturation, annulation ou interruption ?** Pas de reprise.

### Bloc 13 — Temps émulé et ordonnancement

- **Les cycles sont-ils comptés une seule fois, sans oubli ni double débit ?** Pas de cycle.

- **Les reliquats et dépassements sont-ils conservés correctement ?** Pas de reliquat.

- **Recalcule-t-on inutilement les prochaines échéances ?** Pas d’échéance.

- **Des barrières logicielles imposent-elles des sorties ou attentes évitables ?** Pas d’attente.

- **Les événements sont-ils délivrés au bon moment et dans le bon ordre ?** Pas d’événement.

- **La taille d’un bloc est-elle artificiellement confondue avec un quantum indivisible ?** Pas de quantum.

### Bloc 14 — Synchronisation et propriété

- **Chaque état mutable appartient-il à la bonne instance ?** Immuable, aucun état d’instance ajouté.

- **Les puces restent-elles sur le thread machine dans le mode retenu ?** Pas de thread.

- **Y a-t-il des verrous, opérations atomiques ou attentes inutiles sur des données exclusivement locales ?** Pas de verrou.

- **Des ressources sont-elles acquises et libérées à répétition sans changement de propriétaire ?** Pas de ressource.

- **Les échanges entre threads ont-ils une publication et une consommation clairement définies ?** Pas de publication.

### Bloc 15 — Dépendances et possibilités de traitement groupé

- **Quelles opérations dépendent réellement du résultat précédent ?** Pas de dépendance de calcul.

- **Quelles opérations indépendantes sont inutilement sérialisées ?** Pas de sérialisation.

- **Peut-on regrouper ou vectoriser certains calculs sans changer leurs résultats ?** Pas de calcul à vectoriser.

- **Peut-on différer une publication jusqu’à sa consommation effective ?** Pas de publication différée.

- **Les changements préservent-ils les arrondis, saturations, débordements et effets matériels ?** Valeurs numériques et largeur byte conservées.

### Bloc 16 — Contrats des helpers et du dynarec

- **Les lectures, écritures et effets déclarés correspondent-ils au traitement réel ?** Pas de helper natif.

- **Des effets trop larges détruisent-ils inutilement les valeurs conservées ?** Pas d’effet déclaré.

- **Les continuations et sorties reprennent-elles au bon endroit, sans refaire un effet déjà appliqué ?** Pas de continuation.

- **Les changements de contexte provoquent-ils des sorties nécessaires ou artificielles ?** Pas de contexte.

- **Des replis interprétés subsistent-ils pour compenser une limite logicielle évitable ?** Pas de repli.

### Bloc 17 — Cycle de vie et ressources

- **Initialisation, reset, restauration et arrêt rétablissent-ils des états cohérents ?** Pas d’initialisation mutable.

- **Les abonnements, handles, mappings et buffers sont-ils libérés exactement une fois ?** Pas de ressource détenue.

- **Des caches sont-ils vidés alors que leur contenu reste valide ?** Pas de cache.

- **Un reset partiel détruit-il inutilement des ressources coûteuses ?** Pas de destruction.

- **Une ancienne référence peut-elle survivre à une reconfiguration ?** Pas de référence.

### Bloc 18 — Erreurs et diagnostics

- **Les exceptions sont-elles utilisées comme contrôle de flux fréquent ?** Pas d’exception.

- **Les erreurs sont-elles avalées, transformées en succès ou masquées par un repli ?** Pas de repli.

- **Les journaux construisent-ils des chaînes ou parcourent-ils des données dans le chemin courant ?** Pas de log.

- **Les contrôles identiques sont-ils répétés à plusieurs couches sans changement intermédiaire ?** Pas de contrôle.

- **Les validations nécessaires sont-elles placées au bon niveau ?** Valeurs privées compile-time.

### Bloc 19 — Cohérence après réorganisation

- **Tous les appelants, namespaces, références et projets suivent-ils les déplacements ?** Même type partiel et namespace ; consommateurs raccordés.

- **Les anciens chemins et doublons sont-ils effectivement retirés ?** HostAccessMask et DataReadyClear retirés du fichier de constantes machine après déplacement ; pas d’ancien handshake conservé.

- **Les contrats publics restent-ils cohérents et limités au nécessaire ?** Aucune constante publique ajoutée.

- **La documentation décrit-elle le fonctionnement conservé ?** Bits conservés et appartenance MCE décrits ; aucun test ou build exécuté.

## Fichier : Constants/Mce.Timer.Constants.cs

### Bloc 1 — Responsabilité et emplacement

- **Le fichier représente-t-il une responsabilité clairement définie ?** Oui : unité de tick du timer et masque du stopwatch.

- **Appartient-il à la machine, à une puce, à un module intégré ou à un service commun ?** Constantes privées de MCE.

- **Contient-il des comportements propres à d’autres machines qui devraient être séparés ?** Pas de fréquence hôte ni de modèle de machine.

- **Respecte-t-il les API publiques et le sens des dépendances ?** Aucune dépendance extérieure.

### Bloc 2 — Utilité réelle

- **Le fichier et ses méthodes sont-ils effectivement utilisés ?** Lectures word main/sub, écritures du timer, RebaseStopwatch et AdvanceTimer utilisent les valeurs.

- **Existe-t-il une ancienne implémentation, un chemin abandonné ou une fonctionnalité dupliquée ?** Pas de variante abandonnée.

- **Certains paramètres, champs, résultats ou calculs ne servent-ils plus ?** Aucune valeur sans consommateur.

- **Les variantes et conditions de compilation ont-elles encore un consommateur ?** Pas de compilation conditionnelle.

### Bloc 3 — Découpage et nommage

- **Le nom décrit-il précisément le contenu ?** Oui : Mce.Timer.Constants.

- **Les méthodes regroupées travaillent-elles sur la même responsabilité ?** Unité de comptage et largeur du compteur de timer.

- **Certains fichiers fragmentent-ils artificiellement une seule opération ?** Constantes regroupées dans un seul fichier, sans helper artificiel.

- **Les namespaces, noms de types et visibilité correspondent-ils à leur propriétaire ?** Constantes privées dans le type partiel Mce.

- **Les fichiers sont-ils rangés dans les dossiers correspondant à leur responsabilité ?** Dans Constants.

- **Les textes et valeurs en brut sont-ils isolés dans des ressources ou des constantes ?** Toutes les valeurs sont nommées.

- **Les traductions sont-elles existantes pour tous les textes visibles par l’utilisateur ainsi que pour les messages d’erreur et de log ?** Aucun texte visible.

### Bloc 4 — Parcours complet des appels

- **Qui appelle cette méthode, combien de fois et pour quelle quantité de travail ?** Références directes des méthodes de registres et timers ; aucun appel exécuté ici.

- **Traverse-t-on des wrappers, interfaces, delegates ou conversions successifs sans nécessité ?** Aucun wrapper.

- **Une opération est-elle envoyée au mauvais composant, puis reroutée ?** Aucune opération envoyée ailleurs.

- **Plusieurs chemins réalisent-ils la même opération différemment ?** Les chemins signés et non signés gardent leurs domaines de calcul ; les constantes ont les mêmes valeurs.

- **Les callbacks provoquent-ils des retours ou des appels réentrants inattendus ?** Aucun callback dans les déclarations.

### Bloc 5 — Méthodes et traitements

- **Les préconditions et effets sont-ils clairement identifiables ?** Valeurs compile-time de l’unité de tick et du masque du compteur, identiques aux anciens littéraux.

- **Plusieurs méthodes ne font-elles que transmettre les mêmes arguments ?** Aucune méthode.

- **Peut-on fusionner un enchaînement toujours exécuté ensemble ?** Rien à fusionner.

- **À l’inverse, un traitement fréquent embarque-t-il des cas rares qui devraient être isolés ?** Aucun traitement.

- **Les valeurs retournées évitent-elles de refaire une recherche ou un calcul ?** Aucun résultat calculé.

### Bloc 6 — Boucles et progression

- **Chaque boucle produit-elle une progression utile ?** Pas de boucle.

- **Recommence-t-elle un parcours déjà effectué ?** Pas de parcours.

- **Contient-elle des recherches imbriquées, scans complets ou recalculs évitables ?** Pas de recherche.

- **Les bornes, sorties, reprises et compteurs sont-ils corrects ?** Bits et masques inchangés.

- **Une liste est-elle reparcourue pour retrouver une information déjà disponible ?** Pas de liste.

### Bloc 7 — Fréquence et regroupement du travail

- **Le traitement est-il exécuté par instruction, accès mémoire, échantillon, ligne ou image ?** Constantes incorporées dans les calculs des timers.

- **Cette granularité est-elle nécessaire ?** Aucune granularité imposée.

- **Peut-on préparer une fois puis traiter plusieurs éléments ?** Pas de travail à préparer.

- **Les initialisations, acquisitions et validations stables peuvent-elles vivre pendant tout le lot ?** Pas d’acquisition.

- **Les frontières de lot préservent-elles les interactions matérielles attendues ?** Aucune frontière de lot.

### Bloc 8 — Calculs et états redondants

- **Recalcule-t-on une valeur dont les entrées n’ont pas changé ?** Pas de recalcul.

- **Relit-on plusieurs fois les mêmes registres, propriétés ou configurations ?** Pas de lecture de configuration.

- **Maintient-on plusieurs copies d’une information sans nécessité ?** Pas de copie d’état mutable.

- **Les recalculs et notifications sont-ils déclenchés uniquement par les changements pertinents ?** Pas de notification.

- **Les états dérivés sont-ils invalidés précisément ?** Pas d’état dérivé.

### Bloc 9 — Accès mémoire et bus

- **La RAM ordinaire emprunte-t-elle un chemin direct approprié ?** Pas d’accès RAM dans ce fichier.

- **Les accès aux registres matériels conservent-ils leurs effets ?** Les consommateurs conservent leurs effets de compteur.

- **Les traductions d’adresse, masques, miroirs, alignements et tailles sont-ils corrects ?** TimerCyclesPerTick vaut 1536 et StopwatchCounterMask vaut 0xfff, valeurs déjà employées.

- **Les lectures ou écritures sont-elles répétées, fractionnées ou converties inutilement ?** Aucun accès répété par les déclarations.

- **Les transferts contigus peuvent-ils utiliser les opérations par blocs existantes ?** Pas de transfert.

### Bloc 10 — Copies, conversions et allocations

- **Existe-t-il des copies de buffers ou d’état évitables ?** Pas de copie.

- **Les conversions de types, formats ou boutismes sont-elles répétées ?** Pas de conversion exécutée ici.

- **Des tableaux, listes, delegates ou objets sont-ils créés dans les chemins fréquents ?** Pas d’allocation.

- **Les capacités et buffers sont-ils réutilisés correctement ?** Pas de buffer.

- **Un résultat peut-il être écrit directement dans sa destination finale ?** Pas de destination.

### Bloc 11 — Caches et réutilisation

- **Les clés représentent-elles toutes les conditions nécessaires, sans variations artificielles ?** Pas de cache.

- **Recherche-t-on les données ou traductions existantes avant de les reconstruire ?** Pas de reconstruction.

- **Des entrées identiques ou des régions recouvrantes dupliquent-elles le stockage ?** Pas de stockage mutable dupliqué.

- **Les invalidations sont-elles trop larges ou trop fréquentes ?** Pas d’invalidation.

- **Les évictions provoquent-elles un cycle de reconstruction du travail encore utile ?** Pas d’éviction.

- **Les index correspondent-ils aux éléments réellement disponibles ?** Aucun index calculé ici.

### Bloc 12 — Files, FIFO et saturation

- **Capacités, occupation, producteurs et consommateurs sont-ils cohérents ?** Pas de FIFO.

- **Une saturation entraîne-t-elle une perte silencieuse, un écrasement ou une boucle ?** Pas de saturation.

- **Les données consommées sont-elles retirées exactement une fois ?** Pas de consommation.

- **Les données en attente conservent-elles leur ordre et leur durée de vie ?** Pas de file.

- **Les traitements reprennent-ils correctement après saturation, annulation ou interruption ?** Pas de reprise.

### Bloc 13 — Temps émulé et ordonnancement

- **Les cycles sont-ils comptés une seule fois, sans oubli ni double débit ?** Pas de cycle.

- **Les reliquats et dépassements sont-ils conservés correctement ?** Pas de reliquat.

- **Recalcule-t-on inutilement les prochaines échéances ?** Pas d’échéance.

- **Des barrières logicielles imposent-elles des sorties ou attentes évitables ?** Pas d’attente.

- **Les événements sont-ils délivrés au bon moment et dans le bon ordre ?** Pas d’événement.

- **La taille d’un bloc est-elle artificiellement confondue avec un quantum indivisible ?** Pas de quantum.

### Bloc 14 — Synchronisation et propriété

- **Chaque état mutable appartient-il à la bonne instance ?** Immuable, aucun état d’instance ajouté.

- **Les puces restent-elles sur le thread machine dans le mode retenu ?** Pas de thread.

- **Y a-t-il des verrous, opérations atomiques ou attentes inutiles sur des données exclusivement locales ?** Pas de verrou.

- **Des ressources sont-elles acquises et libérées à répétition sans changement de propriétaire ?** Pas de ressource.

- **Les échanges entre threads ont-ils une publication et une consommation clairement définies ?** Pas de publication.

### Bloc 15 — Dépendances et possibilités de traitement groupé

- **Quelles opérations dépendent réellement du résultat précédent ?** Pas de dépendance de calcul.

- **Quelles opérations indépendantes sont inutilement sérialisées ?** Pas de sérialisation.

- **Peut-on regrouper ou vectoriser certains calculs sans changer leurs résultats ?** Pas de calcul à vectoriser.

- **Peut-on différer une publication jusqu’à sa consommation effective ?** Pas de publication différée.

- **Les changements préservent-ils les arrondis, saturations, débordements et effets matériels ?** Valeurs numériques et types int conservés ; casts uint maintenus dans les consommateurs concernés.

### Bloc 16 — Contrats des helpers et du dynarec

- **Les lectures, écritures et effets déclarés correspondent-ils au traitement réel ?** Pas de helper natif.

- **Des effets trop larges détruisent-ils inutilement les valeurs conservées ?** Pas d’effet déclaré.

- **Les continuations et sorties reprennent-elles au bon endroit, sans refaire un effet déjà appliqué ?** Pas de continuation.

- **Les changements de contexte provoquent-ils des sorties nécessaires ou artificielles ?** Pas de contexte.

- **Des replis interprétés subsistent-ils pour compenser une limite logicielle évitable ?** Pas de repli.

### Bloc 17 — Cycle de vie et ressources

- **Initialisation, reset, restauration et arrêt rétablissent-ils des états cohérents ?** Pas d’initialisation mutable.

- **Les abonnements, handles, mappings et buffers sont-ils libérés exactement une fois ?** Pas de ressource détenue.

- **Des caches sont-ils vidés alors que leur contenu reste valide ?** Pas de cache.

- **Un reset partiel détruit-il inutilement des ressources coûteuses ?** Pas de destruction.

- **Une ancienne référence peut-elle survivre à une reconfiguration ?** Pas de référence.

### Bloc 18 — Erreurs et diagnostics

- **Les exceptions sont-elles utilisées comme contrôle de flux fréquent ?** Pas d’exception.

- **Les erreurs sont-elles avalées, transformées en succès ou masquées par un repli ?** Pas de repli.

- **Les journaux construisent-ils des chaînes ou parcourent-ils des données dans le chemin courant ?** Pas de log.

- **Les contrôles identiques sont-ils répétés à plusieurs couches sans changement intermédiaire ?** Pas de contrôle.

- **Les validations nécessaires sont-elles placées au bon niveau ?** Valeurs privées compile-time.

### Bloc 19 — Cohérence après réorganisation

- **Tous les appelants, namespaces, références et projets suivent-ils les déplacements ?** Même type partiel et namespace ; consommateurs raccordés.

- **Les anciens chemins et doublons sont-ils effectivement retirés ?** Les occurrences brutes de l’unité et du masque ont été remplacées dans les consommateurs liés.

- **Les contrats publics restent-ils cohérents et limités au nécessaire ?** Aucune constante publique ajoutée.

- **La documentation décrit-elle le fonctionnement conservé ?** Unités conservées ; aucune logique de progression modifiée lors de cette substitution, aucun test ni build exécuté.

## Fichier : Services/Registers/Mce.Cdc.Host.Read.cs

### Bloc 1 — Responsabilité et emplacement

- **Le fichier représente-t-il une responsabilité clairement définie ?** Oui : lecture du latch et handshake hôte CDC appartenant au MCE.

- **Appartient-il à la machine, à une puce, à un module intégré ou à un service commun ?** Service de registres de la puce.

- **Contient-il des comportements propres à d’autres machines qui devraient être séparés ?** Aucune instance LC8951 ou machine dans le helper.

- **Respecte-t-il les API publiques et le sens des dépendances ?** Les données et avancements CDC passent par IMceBus ; les registres du latch restent dans leur propriétaire.

### Bloc 2 — Utilité réelle

- **Le fichier et ses méthodes sont-ils effectivement utilisés ?** Quatre accès word main/sub en lecture/écriture appellent le helper.

- **Existe-t-il une ancienne implémentation, un chemin abandonné ou une fonctionnalité dupliquée ?** Ancien corps de Scd.Cdc.Binding retiré ; aucun second handshake conservé.

- **Certains paramètres, champs, résultats ou calculs ne servent-ils plus ?** access sélectionne le port, data conserve le latch à retourner, control porte les flags.

- **Les variantes et conditions de compilation ont-elles encore un consommateur ?** Les deux ports et les trois états inactif/actif/terminé sont utilisés.

### Bloc 3 — Découpage et nommage

- **Le nom décrit-il précisément le contenu ?** Oui : Mce.Cdc.Host.Read.

- **Les méthodes regroupées travaillent-elles sur la même responsabilité ?** Préfetch et acquittement de data-ready pour le même latch.

- **Certains fichiers fragmentent-ils artificiellement une seule opération ?** Un helper partagé par les quatre entrées word.

- **Les namespaces, noms de types et visibilité correspondent-ils à leur propriétaire ?** Méthode privée de Mce ; pas de nouveau point d’entrée public.

- **Les fichiers sont-ils rangés dans les dossiers correspondant à leur responsabilité ?** Dans Services/Registers ; valeurs dans Constants/Mce.Cdc.Constants.cs.

- **Les textes et valeurs en brut sont-ils isolés dans des ressources ou des constantes ?** Masques et sélecteurs nommés.

- **Les traductions sont-elles existantes pour tous les textes visibles par l’utilisateur ainsi que pour les messages d’erreur et de log ?** Aucun texte visible.

### Bloc 4 — Parcours complet des appels

- **Qui appelle cette méthode, combien de fois et pour quelle quantité de travail ?** Les méthodes word des registres appellent le helper à chaque accès au port hôte.

- **Traverse-t-on des wrappers, interfaces, delegates ou conversions successifs sans nécessité ?** Latch inactif ou terminé : aucun appel machine ; transfert actif : Peek puis Advance.

- **Une opération est-elle envoyée au mauvais composant, puis reroutée ?** Handshake dans MCE, lecture et progression LC8951 dans son raccordement machine.

- **Plusieurs chemins réalisent-ils la même opération différemment ?** Les quatre accès partagent le même helper ; la synchronisation spécifique au CPU reste chez l’appelant.

- **Les callbacks provoquent-ils des retours ou des appels réentrants inattendus ?** Advance peut publier fin et IRQ ; le nouveau latch est écrit avant cet appel, comme dans l’ancien corps machine.

### Bloc 5 — Méthodes et traitements

- **Les préconditions et effets sont-ils clairement identifiables ?** Retourne toujours l’ancien latch ; ne préfetch que pour le port actif non terminé.

- **Plusieurs méthodes ne font-elles que transmettre les mêmes arguments ?** Les deux ports bus correspondent à deux opérations dont l’ordre doit rester observable.

- **Peut-on fusionner un enchaînement toujours exécuté ensemble ?** Le traitement du latch n’est plus réparti entre MCE et Scd.

- **À l’inverse, un traitement fréquent embarque-t-il des cas rares qui devraient être isolés ?** Les accès inactifs retournent immédiatement ; fin de transfert efface seulement ready.

- **Les valeurs retournées évitent-elles de refaire une recherche ou un calcul ?** La donnée à retourner est conservée avant toute mutation du latch.

### Bloc 6 — Boucles et progression

- **Chaque boucle produit-elle une progression utile ?** Pas de boucle.

- **Recommence-t-elle un parcours déjà effectué ?** Pas de parcours.

- **Contient-elle des recherches imbriquées, scans complets ou recalculs évitables ?** Pas de recherche.

- **Les bornes, sorties, reprises et compteurs sont-ils corrects ?** Un seul mot au maximum préchargé par appel.

- **Une liste est-elle reparcourue pour retrouver une information déjà disponible ?** Pas de liste.

### Bloc 7 — Fréquence et regroupement du travail

- **Le traitement est-il exécuté par instruction, accès mémoire, échantillon, ligne ou image ?** Par accès word hôte.

- **Cette granularité est-elle nécessaire ?** Le protocole de préfetch est observable par les lectures successives.

- **Peut-on préparer une fois puis traiter plusieurs éléments ?** Pas de lot à substituer aux transitions du latch.

- **Les initialisations, acquisitions et validations stables peuvent-elles vivre pendant tout le lot ?** Aucune acquisition de ressource.

- **Les frontières de lot préservent-elles les interactions matérielles attendues ?** Retour de l’ancien mot, chargement du nouveau, puis avancement conservés.

### Bloc 8 — Calculs et états redondants

- **Recalcule-t-on une valeur dont les entrées n’ont pas changé ?** Pas de recalcul.

- **Relit-on plusieurs fois les mêmes registres, propriétés ou configurations ?** control est pris par référence ; pas de relecture de configuration machine.

- **Maintient-on plusieurs copies d’une information sans nécessité ?** data est la valeur précédente nécessaire au retour, pas un cache permanent.

- **Les recalculs et notifications sont-ils déclenchés uniquement par les changements pertinents ?** Advance seulement pour l’accès accepté non terminé.

- **Les états dérivés sont-ils invalidés précisément ?** Pas de cache logiciel.

### Bloc 9 — Accès mémoire et bus

- **La RAM ordinaire emprunte-t-elle un chemin direct approprié ?** Le helper accède à ses registres ; le CDC fournit le prochain mot via son API.

- **Les accès aux registres matériels conservent-ils leurs effets ?** Data-ready, préfetch et fin de transfert gardent leurs effets.

- **Les traductions d’adresse, masques, miroirs, alignements et tailles sont-ils corrects ?** Sélecteur accepté par masque 0x47 ; bit de fin 0x80 et clear ready 0xbf inchangés.

- **Les lectures ou écritures sont-elles répétées, fractionnées ou converties inutilement ?** Un Peek et un Advance au maximum ; aucune lecture supplémentaire de charge utile.

- **Les transferts contigus peuvent-ils utiliser les opérations par blocs existantes ?** Pas de transfert par blocs compatible avec le latch mot par mot.

### Bloc 10 — Copies, conversions et allocations

- **Existe-t-il des copies de buffers ou d’état évitables ?** Copie scalaire d’un ushort seulement, nécessaire au latch précédent.

- **Les conversions de types, formats ou boutismes sont-elles répétées ?** Pas de conversion de boutisme dans ce helper ; Peek conserve le mot fourni par LC8951.

- **Des tableaux, listes, delegates ou objets sont-ils créés dans les chemins fréquents ?** Aucune allocation locale.

- **Les capacités et buffers sont-ils réutilisés correctement ?** Latch existant réutilisé.

- **Un résultat peut-il être écrit directement dans sa destination finale ?** Le nouveau mot est écrit directement dans CdcHostDataRegister.

### Bloc 11 — Caches et réutilisation

- **Les clés représentent-elles toutes les conditions nécessaires, sans variations artificielles ?** Pas de cache logiciel.

- **Recherche-t-on les données ou traductions existantes avant de les reconstruire ?** Le latch est un état de protocole, pas une reconstruction d’une traduction.

- **Des entrées identiques ou des régions recouvrantes dupliquent-elles le stockage ?** Un seul registre de latch, plus sa valeur de retour locale.

- **Les invalidations sont-elles trop larges ou trop fréquentes ?** Pas d’invalidation.

- **Les évictions provoquent-elles un cycle de reconstruction du travail encore utile ?** Pas d’éviction.

- **Les index correspondent-ils aux éléments réellement disponibles ?** Indices de registres nommés dans le tableau MCE.

### Bloc 12 — Files, FIFO et saturation

- **Capacités, occupation, producteurs et consommateurs sont-ils cohérents ?** Un latch préchargé, avec son état data-ready et sa fin de transfert.

- **Une saturation entraîne-t-elle une perte silencieuse, un écrasement ou une boucle ?** Un accès à un autre port retourne le latch sans consommer ; aucune donnée écrasée par une boucle.

- **Les données consommées sont-elles retirées exactement une fois ?** Un seul Advance par appel accepté non terminé ; après fin, seul ready est effacé.

- **Les données en attente conservent-elles leur ordre et leur durée de vie ?** L’ancien mot est retourné et le suivant est chargé dans l’ordre.

- **Les traitements reprennent-ils correctement après saturation, annulation ou interruption ?** Aucune file ni reprise asynchrone ; la fin est conservée dans control.

### Bloc 13 — Temps émulé et ordonnancement

- **Les cycles sont-ils comptés une seule fois, sans oubli ni double débit ?** Aucun débit de cycle dans le helper ; LC8951 conserve son avancement de transfert.

- **Les reliquats et dépassements sont-ils conservés correctement ?** Aucun reliquat ajouté.

- **Recalcule-t-on inutilement les prochaines échéances ?** Pas d’échéance calculée.

- **Des barrières logicielles imposent-elles des sorties ou attentes évitables ?** Pas d’attente introduite dans MCE ; les ports gardent leur raccordement synchrone.

- **Les événements sont-ils délivrés au bon moment et dans le bon ordre ?** Les callbacks de fin/IRQ restent après l’écriture du nouveau latch.

- **La taille d’un bloc est-elle artificiellement confondue avec un quantum indivisible ?** Aucun quantum.

### Bloc 14 — Synchronisation et propriété

- **Chaque état mutable appartient-il à la bonne instance ?** Latch et contrôle de l’instance ; CDC fourni par le bus de machine.

- **Les puces restent-elles sur le thread machine dans le mode retenu ?** Aucun thread choisi par le helper.

- **Y a-t-il des verrous, opérations atomiques ou attentes inutiles sur des données exclusivement locales ?** Pas de verrou local.

- **Des ressources sont-elles acquises et libérées à répétition sans changement de propriétaire ?** Pas de ressource acquise.

- **Les échanges entre threads ont-ils une publication et une consommation clairement définies ?** Appel synchrone ; publication des flags via les callbacks existants du raccordement.

### Bloc 15 — Dépendances et possibilités de traitement groupé

- **Quelles opérations dépendent réellement du résultat précédent ?** L’état initial détermine le préfetch ; le chargement du latch précède Advance.

- **Quelles opérations indépendantes sont inutilement sérialisées ?** Pas de sérialisation ajoutée par mot au-delà du protocole existant.

- **Peut-on regrouper ou vectoriser certains calculs sans changer leurs résultats ?** Un mot et des flags, pas de SIMD utile.

- **Peut-on différer une publication jusqu’à sa consommation effective ?** L’écriture du latch ne peut pas être différée après Advance.

- **Les changements préservent-ils les arrondis, saturations, débordements et effets matériels ?** Les trois branches reprennent les mêmes opérations et valeurs que l’ancien corps machine.

### Bloc 16 — Contrats des helpers et du dynarec

- **Les lectures, écritures et effets déclarés correspondent-ils au traitement réel ?** Pas de déclaration d’effet dynarec.

- **Des effets trop larges détruisent-ils inutilement les valeurs conservées ?** Pas de cache de valeurs conservé à travers Advance.

- **Les continuations et sorties reprennent-elles au bon endroit, sans refaire un effet déjà appliqué ?** Pas de continuation modifiée.

- **Les changements de contexte provoquent-ils des sorties nécessaires ou artificielles ?** Pas de contexte natif.

- **Des replis interprétés subsistent-ils pour compenser une limite logicielle évitable ?** Pas de repli.

### Bloc 17 — Cycle de vie et ressources

- **Initialisation, reset, restauration et arrêt rétablissent-ils des états cohérents ?** Les registres restent réinitialisés et restaurés par les API existantes ; aucun nouveau champ.

- **Les abonnements, handles, mappings et buffers sont-ils libérés exactement une fois ?** Aucune ressource détenue.

- **Des caches sont-ils vidés alors que leur contenu reste valide ?** Pas de cache vidé.

- **Un reset partiel détruit-il inutilement des ressources coûteuses ?** Pas de réallocation.

- **Une ancienne référence peut-elle survivre à une reconfiguration ?** La référence de registre reste locale et le tableau n’est pas remplacé par le helper.

### Bloc 18 — Erreurs et diagnostics

- **Les exceptions sont-elles utilisées comme contrôle de flux fréquent ?** Pas d’exception explicite de contrôle courant.

- **Les erreurs sont-elles avalées, transformées en succès ou masquées par un repli ?** Les erreurs des ports ne sont pas avalées ; aucune valeur de substitution.

- **Les journaux construisent-ils des chaînes ou parcourent-ils des données dans le chemin courant ?** Pas de log.

- **Les contrôles identiques sont-ils répétés à plusieurs couches sans changement intermédiaire ?** Un test d’accès puis un test de fin.

- **Les validations nécessaires sont-elles placées au bon niveau ?** Sélection du port dans MCE ; validation du transfert interne dans LC8951.

### Bloc 19 — Cohérence après réorganisation

- **Tous les appelants, namespaces, références et projets suivent-ils les déplacements ?** Quatre appelants MCE, interface, Scd et double de test suivent Peek/Advance ; test d’intégration passe par ReadMainWord.

- **Les anciens chemins et doublons sont-ils effectivement retirés ?** Ancien cdc_host_r machine et relais de boards retirés.

- **Les contrats publics restent-ils cohérents et limités au nécessaire ?** Helper privé ; pas de sélection de flags bruts exposée à la machine.

- **La documentation décrit-elle le fonctionnement conservé ?** Ordre et données du préfetch conservés dans le code et les attentes du test existant ; aucun test ou build exécuté.

## Traitements communs des écritures principales

WriteMainCpuControl reprend les mêmes transitions reset/halt et les mêmes commandes de mapping/DMA des accès byte et word. WriteMainMemoryControl reçoit le masque 0xc0 pour l’accès byte et 0xffc0 pour l’accès word ; il garde la protection haute inchangée pour byte et conserve l’ordre polling, choix de banque, mapping, registre, réveil CPU, synchronisation graphique et reprise DMA. Les requêtes IRQ restent dans les deux points d’entrée, avec leur synchronisation différente.

Le décodage de communication conserve `(address >> 1) & 0xff`, également présent dans la [source mem68k.c de Genesis Plus GX](https://sources.debian.org/src/genesisplusgx/1.7.4%2Bgit20221128-2/core/mem68k.c/). Aucun changement d’alias matériel déduit d’une seule asymétrie avec les lectures. Aucun test, build ou mesure d’inlining exécuté.

## Fichier : Services/Registers/Mce.Main.Register.Write.Byte.cs

### Bloc 1 — Responsabilité et emplacement

- **Le fichier représente-t-il une responsabilité clairement définie ?** Oui : écritures byte du port principal de MCE.

- **Appartient-il à la machine, à une puce, à un module intégré ou à un service commun ?** Service de registres de la puce.

- **Contient-il des comportements propres à d’autres machines qui devraient être séparés ?** CPU, DMA et cartes mémoire sont raccordés par la machine ; pas d’instance de puce externe détenue.

- **Respecte-t-il les API publiques et le sens des dépendances ?** Les requêtes passent par IMceBus ; les registres et leur décodage restent dans MCE.

### Bloc 2 — Utilité réelle

- **Le fichier et ses méthodes sont-ils effectivement utilisés ?** Les handlers Main.Memory des boards appellent WriteMainByte ; tests existants de communication et IRQ.

- **Existe-t-il une ancienne implémentation, un chemin abandonné ou une fonctionnalité dupliquée ?** Les deux blocs CPU/mémoire dupliqués avec word sont remplacés par des helpers partagés.

- **Certains paramètres, champs, résultats ou calculs ne servent-ils plus ?** address, data et masques de largeur sont tous utilisés.

- **Les variantes et conditions de compilation ont-elles encore un consommateur ?** Reset, protection, propriété RAM, flags et communication gardent leurs cas distincts.

### Bloc 3 — Découpage et nommage

- **Le nom décrit-il précisément le contenu ?** Oui : Mce.Main.Register.Write.Byte.

- **Les méthodes regroupées travaillent-elles sur la même responsabilité ?** Décode les écritures byte et leurs effets.

- **Certains fichiers fragmentent-ils artificiellement une seule opération ?** Transitions communes regroupées dans Mce.Main.Register.Write.Control.cs, sans fusionner les ports byte/word.

- **Les namespaces, noms de types et visibilité correspondent-ils à leur propriétaire ?** API publique inchangée, helpers privés du même type.

- **Les fichiers sont-ils rangés dans les dossiers correspondant à leur responsabilité ?** Dans Services/Registers ; constantes dans leurs fichiers dédiés.

- **Les textes et valeurs en brut sont-ils isolés dans des ressources ou des constantes ?** Adresses, bits et masques nommés ; casts imbriqués retirés.

- **Les traductions sont-elles existantes pour tous les textes visibles par l’utilisateur ainsi que pour les messages d’erreur et de log ?** Aucun texte visible.

### Bloc 4 — Parcours complet des appels

- **Qui appelle cette méthode, combien de fois et pour quelle quantité de travail ?** Le bus CPU principal appelle la méthode par écriture ; seuls les ports de contrôle passent par les nouveaux helpers.

- **Traverse-t-on des wrappers, interfaces, delegates ou conversions successifs sans nécessité ?** Un appel privé ajouté aux deux transitions partagées ; pas de wrapper sur la RAM ordinaire ou les lectures de polling.

- **Une opération est-elle envoyée au mauvais composant, puis reroutée ?** La puce gère ses registres ; la machine exécute les opérations CPU et les mappings demandés.

- **Plusieurs chemins réalisent-ils la même opération différemment ?** Les deux largeurs partagent CPU/Word RAM avec leurs masques respectifs ; IRQ byte garde sa synchronisation propre.

- **Les callbacks provoquent-ils des retours ou des appels réentrants inattendus ?** Les callbacks restent aux mêmes points ; aucune valeur de registre n’est préchargée avant eux pour remplacer une lecture ultérieure.

### Bloc 5 — Méthodes et traitements

- **Les préconditions et effets sont-ils clairement identifiables ?** Décodage byte ; écriture de protection indépendante ; contrôle bas CPU/RAM via helpers ; flags et communication comme avant.

- **Plusieurs méthodes ne font-elles que transmettre les mêmes arguments ?** Deux grands blocs dupliqués ont été réunis ; pas de helper ajouté par octet de données RAM.

- **Peut-on fusionner un enchaînement toujours exécuté ensemble ?** Transitions reset/halt et DMNA réunies avec celles du port word.

- **À l’inverse, un traitement fréquent embarque-t-il des cas rares qui devraient être isolés ?** Écritures unused gardées en fin de dispatch.

- **Les valeurs retournées évitent-elles de refaire une recherche ou un calcul ?** Retour void ; les méthodes écrivent l’état final directement.

### Bloc 6 — Boucles et progression

- **Chaque boucle produit-elle une progression utile ?** Pas de boucle dans le dispatch ou les helpers.

- **Recommence-t-elle un parcours déjà effectué ?** Pas de parcours.

- **Contient-elle des recherches imbriquées, scans complets ou recalculs évitables ?** Cas fixes, sans scan.

- **Les bornes, sorties, reprises et compteurs sont-ils corrects ?** Switch sur six bits ; communication conserve son index (address >> 1) & 0xff et la lane byte.

- **Une liste est-elle reparcourue pour retrouver une information déjà disponible ?** Pas de liste.

### Bloc 7 — Fréquence et regroupement du travail

- **Le traitement est-il exécuté par instruction, accès mémoire, échantillon, ligne ou image ?** Par écriture de registre principal.

- **Cette granularité est-elle nécessaire ?** Les callbacks correspondent aux changements de contrôle observables.

- **Peut-on préparer une fois puis traiter plusieurs éléments ?** Le traitement est partagé par transition, sans batch de requêtes CPU.

- **Les initialisations, acquisitions et validations stables peuvent-elles vivre pendant tout le lot ?** Pas de ressource acquise.

- **Les frontières de lot préservent-elles les interactions matérielles attendues ?** Ordre polling, mapping, registre, réveil et reprise DMA conservé.

### Bloc 8 — Calculs et états redondants

- **Recalcule-t-on une valeur dont les entrées n’ont pas changé ?** Index et masques simples ; pas de nouvel état dérivé.

- **Relit-on plusieurs fois les mêmes registres, propriétés ou configurations ?** Les lectures de statut et d’horloge de part et d’autre des callbacks restent distinctes.

- **Maintient-on plusieurs copies d’une information sans nécessité ?** Pas de copie parallèle des registres.

- **Les recalculs et notifications sont-ils déclenchés uniquement par les changements pertinents ?** Les changements de mapping/DMA restent conditionnés par les mêmes transitions.

- **Les états dérivés sont-ils invalidés précisément ?** Pas de cache de contrôle ajouté.

### Bloc 9 — Accès mémoire et bus

- **La RAM ordinaire emprunte-t-elle un chemin direct approprié ?** Accès direct aux registres ; cartes RAM changées par les ports du bus.

- **Les accès aux registres matériels conservent-ils leurs effets ?** IRQ, reset/halt, DMNA, réveils et flags conservés.

- **Les traductions d’adresse, masques, miroirs, alignements et tailles sont-ils corrects ?** Masques de communication et troncatures byte inchangés ; décodage d’index conservé selon la source mem68k.c citée.

- **Les lectures ou écritures sont-elles répétées, fractionnées ou converties inutilement ?** Une écriture de champ ; le helper mémoire utilise un masque word qui préserve les huit bits hauts dans le cas byte.

- **Les transferts contigus peuvent-ils utiliser les opérations par blocs existantes ?** Pas de transfert par blocs à ce niveau.

### Bloc 10 — Copies, conversions et allocations

- **Existe-t-il des copies de buffers ou d’état évitables ?** Pas de copie de buffer.

- **Les conversions de types, formats ou boutismes sont-elles répétées ?** Casts byte/ushort et opérations unchecked conservent les bits bas.

- **Des tableaux, listes, delegates ou objets sont-ils créés dans les chemins fréquents ?** Aucune allocation locale ; éventuelles requêtes CPU dans le raccordement multithread.

- **Les capacités et buffers sont-ils réutilisés correctement ?** Registres et RAM existants réutilisés.

- **Un résultat peut-il être écrit directement dans sa destination finale ?** Écrit directement dans les champs finaux.

### Bloc 11 — Caches et réutilisation

- **Les clés représentent-elles toutes les conditions nécessaires, sans variations artificielles ?** Pas de cache.

- **Recherche-t-on les données ou traductions existantes avant de les reconstruire ?** Les registres sont relus au moment de leur effet.

- **Des entrées identiques ou des régions recouvrantes dupliquent-elles le stockage ?** Pas de stockage dupliqué.

- **Les invalidations sont-elles trop larges ou trop fréquentes ?** Pas d’invalidation nouvelle ; la projection native continue de lire le seuil courant.

- **Les évictions provoquent-elles un cycle de reconstruction du travail encore utile ?** Pas d’éviction.

- **Les index correspondent-ils aux éléments réellement disponibles ?** Index de communication masqué à 255, dans les 256 registres.

### Bloc 12 — Files, FIFO et saturation

- **Capacités, occupation, producteurs et consommateurs sont-ils cohérents ?** Pas de FIFO dans cette méthode.

- **Une saturation entraîne-t-elle une perte silencieuse, un écrasement ou une boucle ?** Pas de saturation.

- **Les données consommées sont-elles retirées exactement une fois ?** Une écriture traitée par appel.

- **Les données en attente conservent-elles leur ordre et leur durée de vie ?** La synchronisation du bus conserve l’ordre des requêtes.

- **Les traitements reprennent-ils correctement après saturation, annulation ou interruption ?** Pas de reprise interne.

### Bloc 13 — Temps émulé et ordonnancement

- **Les cycles sont-ils comptés une seule fois, sans oubli ni double débit ?** Aucun cycle débité dans le dispatch ; les callbacks CPU conservent leurs effets de synchronisation.

- **Les reliquats et dépassements sont-ils conservés correctement ?** Le handover conserve la reprise au cycle principal converti ; pas de durée inventée.

- **Recalcule-t-on inutilement les prochaines échéances ?** Pas d’échéance calculée ici.

- **Des barrières logicielles imposent-elles des sorties ou attentes évitables ?** Pas d’attente ajoutée dans MCE ; ports de synchronisation conservés.

- **Les événements sont-ils délivrés au bon moment et dans le bon ordre ?** IRQ byte synchronise le polling avant publication ; la différence avec word reste explicite.

- **La taille d’un bloc est-elle artificiellement confondue avec un quantum indivisible ?** Aucun quantum.

### Bloc 14 — Synchronisation et propriété

- **Chaque état mutable appartient-il à la bonne instance ?** Registres de l’instance ; CPU et DMA raccordés par le bus.

- **Les puces restent-elles sur le thread machine dans le mode retenu ?** Aucun thread choisi par la puce.

- **Y a-t-il des verrous, opérations atomiques ou attentes inutiles sur des données exclusivement locales ?** Pas de verrou MCE.

- **Des ressources sont-elles acquises et libérées à répétition sans changement de propriétaire ?** Pas de ressource acquise.

- **Les échanges entre threads ont-ils une publication et une consommation clairement définies ?** Les callbacks utilisent le propriétaire CPU comme dans la route existante.

### Bloc 15 — Dépendances et possibilités de traitement groupé

- **Quelles opérations dépendent réellement du résultat précédent ?** Les effets CPU dépendent du contrôle demandé et du statut avant/après ; le handover dépend du mode RAM.

- **Quelles opérations indépendantes sont inutilement sérialisées ?** Aucune sérialisation extérieure nouvelle.

- **Peut-on regrouper ou vectoriser certains calculs sans changer leurs résultats ?** Partage de code, pas de vectorisation utile pour ces transitions.

- **Peut-on différer une publication jusqu’à sa consommation effective ?** Les registres restent publiés aux mêmes points avant réveil et reprise DMA.

- **Les changements préservent-ils les arrondis, saturations, débordements et effets matériels ?** Masques byte/word distincts ; troncatures et ordre des effets conservés.

### Bloc 16 — Contrats des helpers et du dynarec

- **Les lectures, écritures et effets déclarés correspondent-ils au traitement réel ?** Aucune déclaration d’effet native ajoutée.

- **Des effets trop larges détruisent-ils inutilement les valeurs conservées ?** Pas de cache de valeur à travers les callbacks.

- **Les continuations et sorties reprennent-elles au bon endroit, sans refaire un effet déjà appliqué ?** Pas de continuation modifiée.

- **Les changements de contexte provoquent-ils des sorties nécessaires ou artificielles ?** La projection mémoire suit les mêmes changements de banque/protection.

- **Des replis interprétés subsistent-ils pour compenser une limite logicielle évitable ?** Pas de repli introduit.

### Bloc 17 — Cycle de vie et ressources

- **Initialisation, reset, restauration et arrêt rétablissent-ils des états cohérents ?** Les points de reset existants restent appelés ; aucun nouveau champ à restaurer.

- **Les abonnements, handles, mappings et buffers sont-ils libérés exactement une fois ?** Aucune ressource détenue.

- **Des caches sont-ils vidés alors que leur contenu reste valide ?** Aucune table vidée.

- **Un reset partiel détruit-il inutilement des ressources coûteuses ?** Pas de réallocation.

- **Une ancienne référence peut-elle survivre à une reconfiguration ?** Pas de référence locale conservée après la transition.

### Bloc 18 — Erreurs et diagnostics

- **Les exceptions sont-elles utilisées comme contrôle de flux fréquent ?** Pas d’exception explicite de contrôle courant.

- **Les erreurs sont-elles avalées, transformées en succès ou masquées par un repli ?** Les écritures non décodées passent au même WriteMainUnusedByte.

- **Les journaux construisent-ils des chaînes ou parcourent-ils des données dans le chemin courant ?** Pas de log.

- **Les contrôles identiques sont-ils répétés à plusieurs couches sans changement intermédiaire ?** Même nombre de contrôles logiques ; branches partagées, pas de validation supplémentaire.

- **Les validations nécessaires sont-elles placées au bon niveau ?** Contrôle des registres dans MCE, propriétés CPU/mappings dans la machine.

### Bloc 19 — Cohérence après réorganisation

- **Tous les appelants, namespaces, références et projets suivent-ils les déplacements ?** Signature et handlers publics conservés ; word raccordé aux mêmes helpers.

- **Les anciens chemins et doublons sont-ils effectivement retirés ?** Anciens blocs CPU/mémoire retirés des deux ports ; une seule implémentation commune.

- **Les contrats publics restent-ils cohérents et limités au nécessaire ?** Helpers privés ; aucune nouvelle API publique de contrôle.

- **La documentation décrit-elle le fonctionnement conservé ?** Partage de code documenté ; inlining et temps d’exécution non mesurés, aucun build ni test exécuté.

## Fichier : Services/Registers/Mce.Main.Register.Write.Control.cs

### Bloc 1 — Responsabilité et emplacement

- **Le fichier représente-t-il une responsabilité clairement définie ?** Oui : transitions CPU et mémoire communes aux écritures principales.

- **Appartient-il à la machine, à une puce, à un module intégré ou à un service commun ?** Service de registres de la puce.

- **Contient-il des comportements propres à d’autres machines qui devraient être séparés ?** CPU, DMA et cartes mémoire sont raccordés par la machine ; pas d’instance de puce externe détenue.

- **Respecte-t-il les API publiques et le sens des dépendances ?** Les requêtes passent par IMceBus ; les registres et leur décodage restent dans MCE.

### Bloc 2 — Utilité réelle

- **Le fichier et ses méthodes sont-ils effectivement utilisés ?** WriteMainByte et WriteMainWord appellent les deux helpers avec leurs masques propres.

- **Existe-t-il une ancienne implémentation, un chemin abandonné ou une fonctionnalité dupliquée ?** Les deux blocs CPU/mémoire dupliqués avec word sont remplacés par des helpers partagés.

- **Certains paramètres, champs, résultats ou calculs ne servent-ils plus ?** data, writeMask et le statut CPU avant/après sont tous utilisés.

- **Les variantes et conditions de compilation ont-elles encore un consommateur ?** Reset/halt, protection, banque et propriété RAM gardent leurs transitions distinctes.

### Bloc 3 — Découpage et nommage

- **Le nom décrit-il précisément le contenu ?** Oui : Mce.Main.Register.Write.Control.

- **Les méthodes regroupées travaillent-elles sur la même responsabilité ?** Les deux helpers gèrent les transitions des registres de contrôle principaux.

- **Certains fichiers fragmentent-ils artificiellement une seule opération ?** Une implémentation CPU et une mémoire au lieu des deux copies byte/word.

- **Les namespaces, noms de types et visibilité correspondent-ils à leur propriétaire ?** Deux méthodes privées de Mce ; aucune exposition extérieure.

- **Les fichiers sont-ils rangés dans les dossiers correspondant à leur responsabilité ?** Dans Services/Registers ; constantes dans leurs fichiers dédiés.

- **Les textes et valeurs en brut sont-ils isolés dans des ressources ou des constantes ?** Adresses, bits et masques nommés ; casts imbriqués retirés.

- **Les traductions sont-elles existantes pour tous les textes visibles par l’utilisateur ainsi que pour les messages d’erreur et de log ?** Aucun texte visible.

### Bloc 4 — Parcours complet des appels

- **Qui appelle cette méthode, combien de fois et pour quelle quantité de travail ?** Deux entrées publiques, deux helpers privés ; aucune utilisation par les accès RAM ordinaires.

- **Traverse-t-on des wrappers, interfaces, delegates ou conversions successifs sans nécessité ?** Les helpers remplacent des corps dupliqués ; un appel privé par transition, sans allocation locale.

- **Une opération est-elle envoyée au mauvais composant, puis reroutée ?** La puce gère ses registres ; la machine exécute les opérations CPU et les mappings demandés.

- **Plusieurs chemins réalisent-ils la même opération différemment ?** Les deux largeurs partagent CPU/Word RAM avec leurs masques respectifs ; IRQ byte garde sa synchronisation propre.

- **Les callbacks provoquent-ils des retours ou des appels réentrants inattendus ?** Les callbacks restent aux mêmes points ; aucune valeur de registre n’est préchargée avant eux pour remplacer une lecture ultérieure.

### Bloc 5 — Méthodes et traitements

- **Les préconditions et effets sont-ils clairement identifiables ?** WriteMainCpuControl applique reset/bus-request et mapping ; WriteMainMemoryControl applique banque, DMNA et handover avec le masque fourni.

- **Plusieurs méthodes ne font-elles que transmettre les mêmes arguments ?** Deux grands blocs dupliqués ont été réunis ; pas de helper ajouté par octet de données RAM.

- **Peut-on fusionner un enchaînement toujours exécuté ensemble ?** Transitions reset/halt et DMNA réunies avec celles du port word.

- **À l’inverse, un traitement fréquent embarque-t-il des cas rares qui devraient être isolés ?** Le choix 1M/2M précède les opérations ; callbacks limités aux mêmes branches.

- **Les valeurs retournées évitent-elles de refaire une recherche ou un calcul ?** Retour void ; les méthodes écrivent l’état final directement.

### Bloc 6 — Boucles et progression

- **Chaque boucle produit-elle une progression utile ?** Pas de boucle dans le dispatch ou les helpers.

- **Recommence-t-elle un parcours déjà effectué ?** Pas de parcours.

- **Contient-elle des recherches imbriquées, scans complets ou recalculs évitables ?** Cas fixes, sans scan.

- **Les bornes, sorties, reprises et compteurs sont-ils corrects ?** Masque 0xc0 pour byte, 0xffc0 pour word ; DMNA ajoute bit 1, RET ajoute bit 0 à effacer au handover.

- **Une liste est-elle reparcourue pour retrouver une information déjà disponible ?** Pas de liste.

### Bloc 7 — Fréquence et regroupement du travail

- **Le traitement est-il exécuté par instruction, accès mémoire, échantillon, ligne ou image ?** Par écriture de contrôle, pas par accès RAM.

- **Cette granularité est-elle nécessaire ?** Les callbacks correspondent aux changements de contrôle observables.

- **Peut-on préparer une fois puis traiter plusieurs éléments ?** Le traitement est partagé par transition, sans batch de requêtes CPU.

- **Les initialisations, acquisitions et validations stables peuvent-elles vivre pendant tout le lot ?** Pas de ressource acquise.

- **Les frontières de lot préservent-elles les interactions matérielles attendues ?** Ordre polling, mapping, registre, réveil et reprise DMA conservé.

### Bloc 8 — Calculs et états redondants

- **Recalcule-t-on une valeur dont les entrées n’ont pas changé ?** Les masques dérivés sont calculés dans la branche qui les utilise.

- **Relit-on plusieurs fois les mêmes registres, propriétés ou configurations ?** Les lectures de statut et d’horloge de part et d’autre des callbacks restent distinctes.

- **Maintient-on plusieurs copies d’une information sans nécessité ?** Registre word unique ; le masque byte préserve sa partie haute.

- **Les recalculs et notifications sont-ils déclenchés uniquement par les changements pertinents ?** Les changements de mapping/DMA restent conditionnés par les mêmes transitions.

- **Les états dérivés sont-ils invalidés précisément ?** Pas de cache de contrôle ajouté.

### Bloc 9 — Accès mémoire et bus

- **La RAM ordinaire emprunte-t-elle un chemin direct approprié ?** Les helpers modifient les registres et demandent le mapping via IMceBus.

- **Les accès aux registres matériels conservent-ils leurs effets ?** Reset/halt, DMNA, propriété RAM et réveils conservés ; la publication IRQ reste dans les appelants.

- **Les traductions d’adresse, masques, miroirs, alignements et tailles sont-ils corrects ?** WriteMask détermine les champs de banque/protection ; les masques DMNA/RET reproduisent 0xc2/0xc3 et 0xffc2/0xffc3.

- **Les lectures ou écritures sont-elles répétées, fractionnées ou converties inutilement ?** Une écriture de champ ; le helper mémoire utilise un masque word qui préserve les huit bits hauts dans le cas byte.

- **Les transferts contigus peuvent-ils utiliser les opérations par blocs existantes ?** Pas de transfert par blocs à ce niveau.

### Bloc 10 — Copies, conversions et allocations

- **Existe-t-il des copies de buffers ou d’état évitables ?** Pas de copie de buffer.

- **Les conversions de types, formats ou boutismes sont-elles répétées ?** Casts byte/ushort et opérations unchecked conservent les bits bas.

- **Des tableaux, listes, delegates ou objets sont-ils créés dans les chemins fréquents ?** Aucune allocation locale ; éventuelles requêtes CPU dans le raccordement multithread.

- **Les capacités et buffers sont-ils réutilisés correctement ?** Registres et RAM existants réutilisés.

- **Un résultat peut-il être écrit directement dans sa destination finale ?** Écrit directement dans les champs finaux.

### Bloc 11 — Caches et réutilisation

- **Les clés représentent-elles toutes les conditions nécessaires, sans variations artificielles ?** Pas de cache.

- **Recherche-t-on les données ou traductions existantes avant de les reconstruire ?** Les registres sont relus au moment de leur effet.

- **Des entrées identiques ou des régions recouvrantes dupliquent-elles le stockage ?** Pas de stockage dupliqué.

- **Les invalidations sont-elles trop larges ou trop fréquentes ?** Pas d’invalidation nouvelle ; la projection native continue de lire le seuil courant.

- **Les évictions provoquent-elles un cycle de reconstruction du travail encore utile ?** Pas d’éviction.

- **Les index correspondent-ils aux éléments réellement disponibles ?** Indices des registres nommés ; aucun index de communication dans les helpers.

### Bloc 12 — Files, FIFO et saturation

- **Capacités, occupation, producteurs et consommateurs sont-ils cohérents ?** Pas de FIFO dans cette méthode.

- **Une saturation entraîne-t-elle une perte silencieuse, un écrasement ou une boucle ?** Pas de saturation.

- **Les données consommées sont-elles retirées exactement une fois ?** Une écriture traitée par appel.

- **Les données en attente conservent-elles leur ordre et leur durée de vie ?** La synchronisation du bus conserve l’ordre des requêtes.

- **Les traitements reprennent-ils correctement après saturation, annulation ou interruption ?** Pas de reprise interne.

### Bloc 13 — Temps émulé et ordonnancement

- **Les cycles sont-ils comptés une seule fois, sans oubli ni double débit ?** Aucun cycle débité dans le dispatch ; les callbacks CPU conservent leurs effets de synchronisation.

- **Les reliquats et dépassements sont-ils conservés correctement ?** Le handover conserve la reprise au cycle principal converti ; pas de durée inventée.

- **Recalcule-t-on inutilement les prochaines échéances ?** Pas d’échéance calculée ici.

- **Des barrières logicielles imposent-elles des sorties ou attentes évitables ?** Pas d’attente ajoutée dans MCE ; ports de synchronisation conservés.

- **Les événements sont-ils délivrés au bon moment et dans le bon ordre ?** Les IRQ restent dans les entrées publiques ; les helpers ne modifient pas leur ordre relatif.

- **La taille d’un bloc est-elle artificiellement confondue avec un quantum indivisible ?** Aucun quantum.

### Bloc 14 — Synchronisation et propriété

- **Chaque état mutable appartient-il à la bonne instance ?** Registres de l’instance ; CPU et DMA raccordés par le bus.

- **Les puces restent-elles sur le thread machine dans le mode retenu ?** Aucun thread choisi par la puce.

- **Y a-t-il des verrous, opérations atomiques ou attentes inutiles sur des données exclusivement locales ?** Pas de verrou MCE.

- **Des ressources sont-elles acquises et libérées à répétition sans changement de propriétaire ?** Pas de ressource acquise.

- **Les échanges entre threads ont-ils une publication et une consommation clairement définies ?** Les callbacks utilisent le propriétaire CPU comme dans la route existante.

### Bloc 15 — Dépendances et possibilités de traitement groupé

- **Quelles opérations dépendent réellement du résultat précédent ?** Les effets CPU dépendent du contrôle demandé et du statut avant/après ; le handover dépend du mode RAM.

- **Quelles opérations indépendantes sont inutilement sérialisées ?** Aucune sérialisation extérieure nouvelle.

- **Peut-on regrouper ou vectoriser certains calculs sans changer leurs résultats ?** Partage de code, pas de vectorisation utile pour ces transitions.

- **Peut-on différer une publication jusqu’à sa consommation effective ?** Mise à jour des registres conservée avant réveil/reprise DMA ; aucun report de publication.

- **Les changements préservent-ils les arrondis, saturations, débordements et effets matériels ?** Masques byte/word distincts ; troncatures et ordre des effets conservés.

### Bloc 16 — Contrats des helpers et du dynarec

- **Les lectures, écritures et effets déclarés correspondent-ils au traitement réel ?** Aucune déclaration d’effet native ajoutée.

- **Des effets trop larges détruisent-ils inutilement les valeurs conservées ?** Pas de cache de valeur à travers les callbacks.

- **Les continuations et sorties reprennent-elles au bon endroit, sans refaire un effet déjà appliqué ?** Pas de continuation modifiée.

- **Les changements de contexte provoquent-ils des sorties nécessaires ou artificielles ?** La projection mémoire suit les mêmes changements de banque/protection.

- **Des replis interprétés subsistent-ils pour compenser une limite logicielle évitable ?** Pas de repli introduit.

### Bloc 17 — Cycle de vie et ressources

- **Initialisation, reset, restauration et arrêt rétablissent-ils des états cohérents ?** Pas de nouvel état ; les routes reset/halt existantes sont appelées selon les mêmes bits.

- **Les abonnements, handles, mappings et buffers sont-ils libérés exactement une fois ?** Aucune ressource détenue.

- **Des caches sont-ils vidés alors que leur contenu reste valide ?** Aucune table vidée.

- **Un reset partiel détruit-il inutilement des ressources coûteuses ?** Pas de réallocation.

- **Une ancienne référence peut-elle survivre à une reconfiguration ?** Pas de référence locale conservée après la transition.

### Bloc 18 — Erreurs et diagnostics

- **Les exceptions sont-elles utilisées comme contrôle de flux fréquent ?** Pas d’exception explicite de contrôle courant.

- **Les erreurs sont-elles avalées, transformées en succès ou masquées par un repli ?** Pas de repli ni d’erreur avalée ; les erreurs des ports restent propagées.

- **Les journaux construisent-ils des chaînes ou parcourent-ils des données dans le chemin courant ?** Pas de log.

- **Les contrôles identiques sont-ils répétés à plusieurs couches sans changement intermédiaire ?** Même nombre de contrôles logiques ; branches partagées, pas de validation supplémentaire.

- **Les validations nécessaires sont-elles placées au bon niveau ?** Contrôle des registres dans MCE, propriétés CPU/mappings dans la machine.

### Bloc 19 — Cohérence après réorganisation

- **Tous les appelants, namespaces, références et projets suivent-ils les déplacements ?** Deux appelants publics raccordés ; banque/protection choisies par le masque constant de chaque largeur.

- **Les anciens chemins et doublons sont-ils effectivement retirés ?** Anciens blocs CPU/mémoire retirés des deux ports ; une seule implémentation commune.

- **Les contrats publics restent-ils cohérents et limités au nécessaire ?** Helpers privés ; les constantes de statut reprennent le contrat du bus existant.

- **La documentation décrit-elle le fonctionnement conservé ?** Partage de code documenté ; inlining et temps d’exécution non mesurés, aucun build ni test exécuté.

## Fichier : Services/Registers/Mce.Main.Register.Write.Word.cs

### Bloc 1 — Responsabilité et emplacement

- **Le fichier représente-t-il une responsabilité clairement définie ?** Oui : écritures word du port principal de MCE.

- **Appartient-il à la machine, à une puce, à un module intégré ou à un service commun ?** Service de registres de la puce.

- **Contient-il des comportements propres à d’autres machines qui devraient être séparés ?** CPU, DMA et cartes mémoire sont raccordés par la machine ; pas d’instance de puce externe détenue.

- **Respecte-t-il les API publiques et le sens des dépendances ?** Les requêtes passent par IMceBus ; les registres et leur décodage restent dans MCE.

### Bloc 2 — Utilité réelle

- **Le fichier et ses méthodes sont-ils effectivement utilisés ?** Les handlers Main.Memory appellent WriteMainWord ; tests existants de communication et IRQ.

- **Existe-t-il une ancienne implémentation, un chemin abandonné ou une fonctionnalité dupliquée ?** Les deux blocs CPU/mémoire dupliqués avec byte sont remplacés par les helpers partagés.

- **Certains paramètres, champs, résultats ou calculs ne servent-ils plus ?** address, data et masques de largeur sont tous utilisés.

- **Les variantes et conditions de compilation ont-elles encore un consommateur ?** Reset, protection, propriété RAM, flags et communication gardent leurs cas distincts.

### Bloc 3 — Découpage et nommage

- **Le nom décrit-il précisément le contenu ?** Oui : Mce.Main.Register.Write.Word.

- **Les méthodes regroupées travaillent-elles sur la même responsabilité ?** Décode les écritures word et leurs effets.

- **Certains fichiers fragmentent-ils artificiellement une seule opération ?** Transitions communes regroupées dans Mce.Main.Register.Write.Control.cs, sans fusionner les ports byte/word.

- **Les namespaces, noms de types et visibilité correspondent-ils à leur propriétaire ?** API publique inchangée, helpers privés du même type.

- **Les fichiers sont-ils rangés dans les dossiers correspondant à leur responsabilité ?** Dans Services/Registers ; constantes dans leurs fichiers dédiés.

- **Les textes et valeurs en brut sont-ils isolés dans des ressources ou des constantes ?** Adresses, bits et masques nommés ; casts imbriqués retirés.

- **Les traductions sont-elles existantes pour tous les textes visibles par l’utilisateur ainsi que pour les messages d’erreur et de log ?** Aucun texte visible.

### Bloc 4 — Parcours complet des appels

- **Qui appelle cette méthode, combien de fois et pour quelle quantité de travail ?** Le bus CPU principal appelle la méthode par écriture ; seuls les ports de contrôle passent par les nouveaux helpers.

- **Traverse-t-on des wrappers, interfaces, delegates ou conversions successifs sans nécessité ?** Un appel privé ajouté aux deux transitions partagées ; pas de wrapper sur la RAM ordinaire ou les lectures de polling.

- **Une opération est-elle envoyée au mauvais composant, puis reroutée ?** La puce gère ses registres ; la machine exécute les opérations CPU et les mappings demandés.

- **Plusieurs chemins réalisent-ils la même opération différemment ?** Contrôles communs avec byte ; IRQ word reste après le contrôle CPU et sans la synchronisation propre à l’accès byte haut.

- **Les callbacks provoquent-ils des retours ou des appels réentrants inattendus ?** Les callbacks restent aux mêmes points ; aucune valeur de registre n’est préchargée avant eux pour remplacer une lecture ultérieure.

### Bloc 5 — Méthodes et traitements

- **Les préconditions et effets sont-ils clairement identifiables ?** Décodage word aligné, contrôle CPU/mémoire, BootLatch, accès CDC et flags avec leurs effets propres.

- **Plusieurs méthodes ne font-elles que transmettre les mêmes arguments ?** Deux grands blocs dupliqués ont été réunis ; pas de helper ajouté par octet de données RAM.

- **Peut-on fusionner un enchaînement toujours exécuté ensemble ?** Transitions reset/halt et DMNA réunies avec celles du port word.

- **À l’inverse, un traitement fréquent embarque-t-il des cas rares qui devraient être isolés ?** Écritures unused gardées en fin de dispatch.

- **Les valeurs retournées évitent-elles de refaire une recherche ou un calcul ?** Retour void ; les méthodes écrivent l’état final directement.

### Bloc 6 — Boucles et progression

- **Chaque boucle produit-elle une progression utile ?** Pas de boucle dans le dispatch ou les helpers.

- **Recommence-t-elle un parcours déjà effectué ?** Pas de parcours.

- **Contient-elle des recherches imbriquées, scans complets ou recalculs évitables ?** Cas fixes, sans scan.

- **Les bornes, sorties, reprises et compteurs sont-ils corrects ?** Switch masqué par 0x3e ; communication conserve son index (address >> 1) & 0xff.

- **Une liste est-elle reparcourue pour retrouver une information déjà disponible ?** Pas de liste.

### Bloc 7 — Fréquence et regroupement du travail

- **Le traitement est-il exécuté par instruction, accès mémoire, échantillon, ligne ou image ?** Par écriture de registre principal.

- **Cette granularité est-elle nécessaire ?** Les callbacks correspondent aux changements de contrôle observables.

- **Peut-on préparer une fois puis traiter plusieurs éléments ?** Le traitement est partagé par transition, sans batch de requêtes CPU.

- **Les initialisations, acquisitions et validations stables peuvent-elles vivre pendant tout le lot ?** Pas de ressource acquise.

- **Les frontières de lot préservent-elles les interactions matérielles attendues ?** Ordre polling, mapping, registre, réveil et reprise DMA conservé.

### Bloc 8 — Calculs et états redondants

- **Recalcule-t-on une valeur dont les entrées n’ont pas changé ?** Index et masques simples ; pas de nouvel état dérivé.

- **Relit-on plusieurs fois les mêmes registres, propriétés ou configurations ?** Les lectures de statut et d’horloge de part et d’autre des callbacks restent distinctes.

- **Maintient-on plusieurs copies d’une information sans nécessité ?** Pas de copie parallèle des registres.

- **Les recalculs et notifications sont-ils déclenchés uniquement par les changements pertinents ?** Les changements de mapping/DMA restent conditionnés par les mêmes transitions.

- **Les états dérivés sont-ils invalidés précisément ?** Pas de cache de contrôle ajouté.

### Bloc 9 — Accès mémoire et bus

- **La RAM ordinaire emprunte-t-elle un chemin direct approprié ?** Accès direct aux registres ; cartes RAM changées par les ports du bus.

- **Les accès aux registres matériels conservent-ils leurs effets ?** IRQ, reset/halt, DMNA, réveils et flags conservés.

- **Les traductions d’adresse, masques, miroirs, alignements et tailles sont-ils corrects ?** Masques et troncatures word inchangés ; les flags principaux prennent toujours les huit bits bas de data.

- **Les lectures ou écritures sont-elles répétées, fractionnées ou converties inutilement ?** Le helper mémoire met à jour banque et protection haute avec 0xffc0 ; pas de troncature byte de ce contrôle.

- **Les transferts contigus peuvent-ils utiliser les opérations par blocs existantes ?** Pas de transfert par blocs à ce niveau.

### Bloc 10 — Copies, conversions et allocations

- **Existe-t-il des copies de buffers ou d’état évitables ?** Pas de copie de buffer.

- **Les conversions de types, formats ou boutismes sont-elles répétées ?** Casts byte/ushort et opérations unchecked conservent les bits bas.

- **Des tableaux, listes, delegates ou objets sont-ils créés dans les chemins fréquents ?** Aucune allocation locale ; éventuelles requêtes CPU dans le raccordement multithread.

- **Les capacités et buffers sont-ils réutilisés correctement ?** Registres et RAM existants réutilisés.

- **Un résultat peut-il être écrit directement dans sa destination finale ?** Écrit directement dans les champs finaux.

### Bloc 11 — Caches et réutilisation

- **Les clés représentent-elles toutes les conditions nécessaires, sans variations artificielles ?** Pas de cache.

- **Recherche-t-on les données ou traductions existantes avant de les reconstruire ?** Les registres sont relus au moment de leur effet.

- **Des entrées identiques ou des régions recouvrantes dupliquent-elles le stockage ?** Pas de stockage dupliqué.

- **Les invalidations sont-elles trop larges ou trop fréquentes ?** Pas d’invalidation nouvelle ; la projection native continue de lire le seuil courant.

- **Les évictions provoquent-elles un cycle de reconstruction du travail encore utile ?** Pas d’éviction.

- **Les index correspondent-ils aux éléments réellement disponibles ?** Index de communication masqué à 255, dans les 256 registres.

### Bloc 12 — Files, FIFO et saturation

- **Capacités, occupation, producteurs et consommateurs sont-ils cohérents ?** Pas de FIFO dans cette méthode.

- **Une saturation entraîne-t-elle une perte silencieuse, un écrasement ou une boucle ?** Pas de saturation.

- **Les données consommées sont-elles retirées exactement une fois ?** Une écriture traitée par appel.

- **Les données en attente conservent-elles leur ordre et leur durée de vie ?** La synchronisation du bus conserve l’ordre des requêtes.

- **Les traitements reprennent-ils correctement après saturation, annulation ou interruption ?** Pas de reprise interne.

### Bloc 13 — Temps émulé et ordonnancement

- **Les cycles sont-ils comptés une seule fois, sans oubli ni double débit ?** Aucun cycle débité dans le dispatch ; les callbacks CPU conservent leurs effets de synchronisation.

- **Les reliquats et dépassements sont-ils conservés correctement ?** Le handover conserve la reprise au cycle principal converti ; pas de durée inventée.

- **Recalcule-t-on inutilement les prochaines échéances ?** Pas d’échéance calculée ici.

- **Des barrières logicielles imposent-elles des sorties ou attentes évitables ?** Pas d’attente ajoutée dans MCE ; ports de synchronisation conservés.

- **Les événements sont-ils délivrés au bon moment et dans le bon ordre ?** IRQ word appliquée après le contrôle CPU ; BootLatch et consommation du latch CDC gardent leur place.

- **La taille d’un bloc est-elle artificiellement confondue avec un quantum indivisible ?** Aucun quantum.

### Bloc 14 — Synchronisation et propriété

- **Chaque état mutable appartient-il à la bonne instance ?** Registres de l’instance ; CPU et DMA raccordés par le bus.

- **Les puces restent-elles sur le thread machine dans le mode retenu ?** Aucun thread choisi par la puce.

- **Y a-t-il des verrous, opérations atomiques ou attentes inutiles sur des données exclusivement locales ?** Pas de verrou MCE.

- **Des ressources sont-elles acquises et libérées à répétition sans changement de propriétaire ?** Pas de ressource acquise.

- **Les échanges entre threads ont-ils une publication et une consommation clairement définies ?** Les callbacks utilisent le propriétaire CPU comme dans la route existante.

### Bloc 15 — Dépendances et possibilités de traitement groupé

- **Quelles opérations dépendent réellement du résultat précédent ?** Les effets CPU dépendent du contrôle demandé et du statut avant/après ; le handover dépend du mode RAM.

- **Quelles opérations indépendantes sont inutilement sérialisées ?** Aucune sérialisation extérieure nouvelle.

- **Peut-on regrouper ou vectoriser certains calculs sans changer leurs résultats ?** Partage de code, pas de vectorisation utile pour ces transitions.

- **Peut-on différer une publication jusqu’à sa consommation effective ?** Les registres restent publiés aux mêmes points avant réveil et reprise DMA.

- **Les changements préservent-ils les arrondis, saturations, débordements et effets matériels ?** Masques word, troncatures ushort et ordre CPU puis IRQ conservés.

### Bloc 16 — Contrats des helpers et du dynarec

- **Les lectures, écritures et effets déclarés correspondent-ils au traitement réel ?** Aucune déclaration d’effet native ajoutée.

- **Des effets trop larges détruisent-ils inutilement les valeurs conservées ?** Pas de cache de valeur à travers les callbacks.

- **Les continuations et sorties reprennent-elles au bon endroit, sans refaire un effet déjà appliqué ?** Pas de continuation modifiée.

- **Les changements de contexte provoquent-ils des sorties nécessaires ou artificielles ?** La projection mémoire suit les mêmes changements de banque/protection.

- **Des replis interprétés subsistent-ils pour compenser une limite logicielle évitable ?** Pas de repli introduit.

### Bloc 17 — Cycle de vie et ressources

- **Initialisation, reset, restauration et arrêt rétablissent-ils des états cohérents ?** Les points de reset existants restent appelés ; aucun nouveau champ à restaurer.

- **Les abonnements, handles, mappings et buffers sont-ils libérés exactement une fois ?** Aucune ressource détenue.

- **Des caches sont-ils vidés alors que leur contenu reste valide ?** Aucune table vidée.

- **Un reset partiel détruit-il inutilement des ressources coûteuses ?** Pas de réallocation.

- **Une ancienne référence peut-elle survivre à une reconfiguration ?** Pas de référence locale conservée après la transition.

### Bloc 18 — Erreurs et diagnostics

- **Les exceptions sont-elles utilisées comme contrôle de flux fréquent ?** Pas d’exception explicite de contrôle courant.

- **Les erreurs sont-elles avalées, transformées en succès ou masquées par un repli ?** Les écritures non décodées passent au même WriteMainUnusedWord.

- **Les journaux construisent-ils des chaînes ou parcourent-ils des données dans le chemin courant ?** Pas de log.

- **Les contrôles identiques sont-ils répétés à plusieurs couches sans changement intermédiaire ?** Même nombre de contrôles logiques ; branches partagées, pas de validation supplémentaire.

- **Les validations nécessaires sont-elles placées au bon niveau ?** Contrôle des registres dans MCE, propriétés CPU/mappings dans la machine.

### Bloc 19 — Cohérence après réorganisation

- **Tous les appelants, namespaces, références et projets suivent-ils les déplacements ?** Signature et handlers publics conservés ; byte utilise les mêmes helpers privés.

- **Les anciens chemins et doublons sont-ils effectivement retirés ?** Anciens blocs CPU/mémoire retirés des deux ports ; une seule implémentation commune.

- **Les contrats publics restent-ils cohérents et limités au nécessaire ?** Helpers privés ; aucune nouvelle API publique de contrôle.

- **La documentation décrit-elle le fonctionnement conservé ?** Partage de code documenté ; inlining et temps d’exécution non mesurés, aucun build ni test exécuté.

## Nommage CDD et lecture byte de police

Les constantes de reset des mots 0x40..0x4a avaient des noms Font alors que Cdd.Command.cs les utilise comme fin de statut et mots de commande CDD. Elles sont renommées CddStatus4Register et CddCommand0..4Register ; ResetPeripheralRegisters conserve exactement les mêmes indices et valeurs. Les vrais registres de couleur/pattern de police restent 0x4c et 0x4e.

ReadSubByte sélectionne la paire de pixels demandée avant le choix des couleurs : pixels 0/1 pour la lane impaire, 2/3 pour la lane paire. Deux sélections de couleur remplacent les quatre sélections suivies du rejet d’un byte ; aucune table ni allocation ajoutée. Aucune mesure de durée ni test exécuté.

## Auto-incrément du sélecteur de registre CDC

MCE fournit désormais l’adresse sélectionnée aux deux ports physiques ReadCdcRegister/WriteCdcRegister du bus ; Scd ne fait que transmettre à LC8951. L’auto-incrément est privé au MCE et reste après l’accès CDC : si un callback de reset remet le sélecteur à zéro, il n’est pas incrémenté. Le masque d’adressage reste fourni par le raccordement. Les anciens helpers cdc_reg_r/cdc_reg_w/AdvanceCdcAddress sont retirés de Scd. Aucun test ni build exécuté.

## Fichier : Services/Registers/Mce.Sub.Register.Read.Byte.cs

### Bloc 1 — Responsabilité et emplacement

- **Le fichier représente-t-il une responsabilité clairement définie ?** Oui : lectures byte des registres secondaires et du port PCM raccordé.

- **Appartient-il à la machine, à une puce, à un module intégré ou à un service commun ?** Service de registres de MCE ; lecture PCM transmise par la machine.

- **Contient-il des comportements propres à d’autres machines qui devraient être séparés ?** Aucune instance PCM/CDC détenue ; aucun fichier média lu.

- **Respecte-t-il les API publiques et le sens des dépendances ?** L’auto-incrément du sélecteur CDC est replacé dans MCE ; le bus reçoit explicitement l’adresse CDC.

### Bloc 2 — Utilité réelle

- **Le fichier et ses méthodes sont-ils effectivement utilisés ?** ReadSubByte est raccordé au read8 de la page PCM/Gate Array par Scd.Operations.

- **Existe-t-il une ancienne implémentation, un chemin abandonné ou une fonctionnalité dupliquée ?** Ancien auto-incrément machine supprimé ; calcul des deux pixels inutilisés retiré de la lecture font byte.

- **Certains paramètres, champs, résultats ou calculs ne servent-ils plus ?** Adresse, lane, pattern et deux couleurs retournées sont utilisés.

- **Les variantes et conditions de compilation ont-elles encore un consommateur ?** PCM, polling, CDC, police et miroir subcode ont des chemins distincts.

### Bloc 3 — Découpage et nommage

- **Le nom décrit-il précisément le contenu ?** Oui : Mce.Sub.Register.Read.Byte.

- **Les méthodes regroupées travaillent-elles sur la même responsabilité ?** Même responsabilité : réponse aux lectures byte du port secondaire.

- **Certains fichiers fragmentent-ils artificiellement une seule opération ?** Pas de nouveau helper par pixel ; décodage font byte reste dans son cas.

- **Les namespaces, noms de types et visibilité correspondent-ils à leur propriétaire ?** Mce et namespace conservés ; helper d’accès CDC privé.

- **Les fichiers sont-ils rangés dans les dossiers correspondant à leur responsabilité ?** Dans Services/Registers ; constantes de registre, mémoire et font à leur place.

- **Les textes et valeurs en brut sont-ils isolés dans des ressources ou des constantes ?** Constantes nommées ; anciens noms Font de 0x40..0x4a corrigés en CDD sans modifier le reset.

- **Les traductions sont-elles existantes pour tous les textes visibles par l’utilisateur ainsi que pour les messages d’erreur et de log ?** Aucun texte visible.

### Bloc 4 — Parcours complet des appels

- **Qui appelle cette méthode, combien de fois et pour quelle quantité de travail ?** Le bus secondaire appelle ReadSubByte ; le port PCM utilise SubCycles et l’adresse physique décodée.

- **Traverse-t-on des wrappers, interfaces, delegates ou conversions successifs sans nécessité ?** Les registres sont directs ; l’accès CDC passe par le helper propriétaire puis le port physique adressé.

- **Une opération est-elle envoyée au mauvais composant, puis reroutée ?** Auto-incrément déplacé de Scd dans MCE ; lecture LC8951 reste dans la machine.

- **Plusieurs chemins réalisent-ils la même opération différemment ?** Les lectures font byte et word diffèrent par la quantité de pixels retournée ; elles ne sont pas simulées l’une par l’autre.

- **Les callbacks provoquent-ils des retours ou des appels réentrants inattendus ?** Le callback CDC peut remettre le sélecteur à zéro ; l’incrément observe sa valeur après le callback.

### Bloc 5 — Méthodes et traitements

- **Les préconditions et effets sont-ils clairement identifiables ?** PCM sur lane impaire, open bus sur paire ; sinon registre secondaire décodé.

- **Plusieurs méthodes ne font-elles que transmettre les mêmes arguments ?** Pas de relais sans traitement ajouté aux lectures ordinaires.

- **Peut-on fusionner un enchaînement toujours exécuté ensemble ?** Lecture CDC et auto-incrément regroupés dans l’accès privé MCE.

- **À l’inverse, un traitement fréquent embarque-t-il des cas rares qui devraient être isolés ?** Le calcul font est limité à la plage concernée.

- **Les valeurs retournées évitent-elles de refaire une recherche ou un calcul ?** Retour direct du byte demandé ; les deux autres pixels ne sont plus calculés.

### Bloc 6 — Boucles et progression

- **Chaque boucle produit-elle une progression utile ?** Pas de boucle.

- **Recommence-t-elle un parcours déjà effectué ?** Pas de parcours.

- **Contient-elle des recherches imbriquées, scans complets ou recalculs évitables ?** Décodage fixe et deux sélections de couleur, sans scan.

- **Les bornes, sorties, reprises et compteurs sont-ils corrects ?** Adresse registre masquée sur neuf bits ; index final au plus 191 après miroir ; décalage font dans 0,4,8,12.

- **Une liste est-elle reparcourue pour retrouver une information déjà disponible ?** Pas de liste.

### Bloc 7 — Fréquence et regroupement du travail

- **Le traitement est-il exécuté par instruction, accès mémoire, échantillon, ligne ou image ?** Par lecture byte CPU.

- **Cette granularité est-elle nécessaire ?** Les effets de polling/CDC empêchent un cache arbitraire de résultats.

- **Peut-on préparer une fois puis traiter plusieurs éléments ?** Font : la paire utile est sélectionnée avant les calculs de couleur.

- **Les initialisations, acquisitions et validations stables peuvent-elles vivre pendant tout le lot ?** Aucune acquisition ; palette et pattern lus une fois.

- **Les frontières de lot préservent-elles les interactions matérielles attendues ?** Ordre des lectures et des callbacks conservé.

### Bloc 8 — Calculs et états redondants

- **Recalcule-t-on une valeur dont les entrées n’ont pas changé ?** Suppression de deux sélections de couleur dont le résultat était jeté au retour byte.

- **Relit-on plusieurs fois les mêmes registres, propriétés ou configurations ?** Palette et pattern lus une fois ; pas de valeur mise en cache entre accès.

- **Maintient-on plusieurs copies d’une information sans nécessité ?** Deux pixels locaux nécessaires au résultat, pas de copie parallèle.

- **Les recalculs et notifications sont-ils déclenchés uniquement par les changements pertinents ?** Polling aux mêmes ports ; aucun effet ajouté au calcul font.

- **Les états dérivés sont-ils invalidés précisément ?** Le miroir subcode reste calculé à chaque adresse ; aucun cache à invalider.

### Bloc 9 — Accès mémoire et bus

- **La RAM ordinaire emprunte-t-elle un chemin direct approprié ?** Registres directs ; port PCM via bus ; font calculée depuis ses deux registres.

- **Les accès aux registres matériels conservent-ils leurs effets ?** Polling et lecture CDC avec auto-incrément conservés.

- **Les traductions d’adresse, masques, miroirs, alignements et tailles sont-ils corrects ?** Masque 0x1ff, lane PCM, masque 0x1fff et miroir 0x17f inchangés.

- **Les lectures ou écritures sont-elles répétées, fractionnées ou converties inutilement ?** Lecture byte non remplacée par une lecture word aux effets différents.

- **Les transferts contigus peuvent-ils utiliser les opérations par blocs existantes ?** Aucun transfert.

### Bloc 10 — Copies, conversions et allocations

- **Existe-t-il des copies de buffers ou d’état évitables ?** Pas de copie de buffer.

- **Les conversions de types, formats ou boutismes sont-elles répétées ?** Pattern int conserve les bits utiles ; deux nibbles assemblés dans un byte, même ordre que le mot précédent tronqué.

- **Des tableaux, listes, delegates ou objets sont-ils créés dans les chemins fréquents ?** Aucune allocation locale ni table font ajoutée.

- **Les capacités et buffers sont-ils réutilisés correctement ?** Tableau de registres existant réutilisé.

- **Un résultat peut-il être écrit directement dans sa destination finale ?** Résultat de la paire écrit directement dans la valeur retournée.

### Bloc 11 — Caches et réutilisation

- **Les clés représentent-elles toutes les conditions nécessaires, sans variations artificielles ?** Pas de cache.

- **Recherche-t-on les données ou traductions existantes avant de les reconstruire ?** Les registres sont relus à chaque accès.

- **Des entrées identiques ou des régions recouvrantes dupliquent-elles le stockage ?** Pas de stockage dupliqué.

- **Les invalidations sont-elles trop larges ou trop fréquentes ?** Pas d’invalidation.

- **Les évictions provoquent-elles un cycle de reconstruction du travail encore utile ?** Pas d’éviction.

- **Les index correspondent-ils aux éléments réellement disponibles ?** Index du tableau borné par le décodage secondaire et son miroir.

### Bloc 12 — Files, FIFO et saturation

- **Capacités, occupation, producteurs et consommateurs sont-ils cohérents ?** Pas de FIFO dans le décodeur.

- **Une saturation entraîne-t-elle une perte silencieuse, un écrasement ou une boucle ?** Pas de saturation.

- **Les données consommées sont-elles retirées exactement une fois ?** Un accès CDC et un auto-incrément au maximum par appel au port de données.

- **Les données en attente conservent-elles leur ordre et leur durée de vie ?** Le byte retourné est conservé avant l’auto-incrément.

- **Les traitements reprennent-ils correctement après saturation, annulation ou interruption ?** Le sélecteur zéro reste maintenu, y compris si un callback vient de le réinitialiser.

### Bloc 13 — Temps émulé et ordonnancement

- **Les cycles sont-ils comptés une seule fois, sans oubli ni double débit ?** Aucun cycle débité dans le décodeur ; PCM reçoit le cycle secondaire courant.

- **Les reliquats et dépassements sont-ils conservés correctement ?** Pas de reliquat local.

- **Recalcule-t-on inutilement les prochaines échéances ?** Pas d’échéance calculée ici.

- **Des barrières logicielles imposent-elles des sorties ou attentes évitables ?** Pas d’attente ajoutée ; polling aux mêmes emplacements.

- **Les événements sont-ils délivrés au bon moment et dans le bon ordre ?** La lecture CDC reste avant l’avancement de son sélecteur.

- **La taille d’un bloc est-elle artificiellement confondue avec un quantum indivisible ?** Aucun quantum.

### Bloc 14 — Synchronisation et propriété

- **Chaque état mutable appartient-il à la bonne instance ?** Registres de l’instance ; PCM et CDC raccordés par la machine.

- **Les puces restent-elles sur le thread machine dans le mode retenu ?** Aucun thread choisi.

- **Y a-t-il des verrous, opérations atomiques ou attentes inutiles sur des données exclusivement locales ?** Pas de verrou MCE.

- **Des ressources sont-elles acquises et libérées à répétition sans changement de propriétaire ?** Pas de ressource acquise.

- **Les échanges entre threads ont-ils une publication et une consommation clairement définies ?** Appels synchrones sous le propriétaire d’exécution existant.

### Bloc 15 — Dépendances et possibilités de traitement groupé

- **Quelles opérations dépendent réellement du résultat précédent ?** Le groupe et la lane déterminent les deux bits de pattern utilisés pour les couleurs.

- **Quelles opérations indépendantes sont inutilement sérialisées ?** Pas de sérialisation extérieure ajoutée.

- **Peut-on regrouper ou vectoriser certains calculs sans changer leurs résultats ?** Les deux pixels écartés ne sont plus traités ; pas de SIMD ni nouvelle table.

- **Peut-on différer une publication jusqu’à sa consommation effective ?** L’auto-incrément reste après l’accès CDC.

- **Les changements préservent-ils les arrondis, saturations, débordements et effets matériels ?** Lane paire retourne les pixels 2/3 et impaire 0/1 ; masques et retour uint inchangés.

### Bloc 16 — Contrats des helpers et du dynarec

- **Les lectures, écritures et effets déclarés correspondent-ils au traitement réel ?** Aucune déclaration d’effet native ajoutée.

- **Des effets trop larges détruisent-ils inutilement les valeurs conservées ?** Pas de cache de registre à travers les callbacks.

- **Les continuations et sorties reprennent-elles au bon endroit, sans refaire un effet déjà appliqué ?** Pas de continuation modifiée.

- **Les changements de contexte provoquent-ils des sorties nécessaires ou artificielles ?** Aucun changement de contexte natif déclenché directement.

- **Des replis interprétés subsistent-ils pour compenser une limite logicielle évitable ?** Pas de repli introduit.

### Bloc 17 — Cycle de vie et ressources

- **Initialisation, reset, restauration et arrêt rétablissent-ils des états cohérents ?** Reset/restauration restent dans les API existantes ; les changements de noms CDD ne changent aucune valeur de reset.

- **Les abonnements, handles, mappings et buffers sont-ils libérés exactement une fois ?** Aucune ressource détenue.

- **Des caches sont-ils vidés alors que leur contenu reste valide ?** Aucune table vidée.

- **Un reset partiel détruit-il inutilement des ressources coûteuses ?** Pas de réallocation.

- **Une ancienne référence peut-elle survivre à une reconfiguration ?** Aucune vue ou valeur de registre conservée entre appels.

### Bloc 18 — Erreurs et diagnostics

- **Les exceptions sont-elles utilisées comme contrôle de flux fréquent ?** Pas d’exception explicite de contrôle courant.

- **Les erreurs sont-elles avalées, transformées en succès ou masquées par un repli ?** PCM/open bus et retours réservés conservent leurs comportements ; pas de repli d’erreur.

- **Les journaux construisent-ils des chaînes ou parcourent-ils des données dans le chemin courant ?** Pas de log.

- **Les contrôles identiques sont-ils répétés à plusieurs couches sans changement intermédiaire ?** Un seul décodage d’adresse.

- **Les validations nécessaires sont-elles placées au bon niveau ?** Décodage et auto-incrément dans MCE ; accès physiques aux autres puces dans la machine.

### Bloc 19 — Cohérence après réorganisation

- **Tous les appelants, namespaces, références et projets suivent-ils les déplacements ?** Signature publique conservée ; interface et deux implémentations adaptées à l’adresse CDC explicite.

- **Les anciens chemins et doublons sont-ils effectivement retirés ?** Ancien auto-incrément machine retiré ; aucun second décodeur byte créé.

- **Les contrats publics restent-ils cohérents et limités au nécessaire ?** Helpers privés ; aucune nouvelle API publique de lecture.

- **La documentation décrit-elle le fonctionnement conservé ?** Réduction des sélections de pixels constatée dans le code ; aucun temps mesuré, aucun test ni build exécuté.

## Fichier : Constants/Mce.Font.Constants.cs

### Bloc 1 — Responsabilité et emplacement

- **Le fichier représente-t-il une responsabilité clairement définie ?** Oui : décodage des sorties de police du MCE.

- **Appartient-il à la machine, à une puce, à un module intégré ou à un service commun ?** Constantes privées de la puce.

- **Contient-il des comportements propres à d’autres machines qui devraient être séparés ?** Pas de connaissance de machine concrète.

- **Respecte-t-il les API publiques et le sens des dépendances ?** Aucune dépendance extérieure.

### Bloc 2 — Utilité réelle

- **Le fichier et ses méthodes sont-ils effectivement utilisés ?** ReadSubByte et ReadSubWord utilisent les constantes pour leurs sorties de police.

- **Existe-t-il une ancienne implémentation, un chemin abandonné ou une fonctionnalité dupliquée ?** Pas de variante abandonnée.

- **Certains paramètres, champs, résultats ou calculs ne servent-ils plus ?** Aucune valeur sans consommateur.

- **Les variantes et conditions de compilation ont-elles encore un consommateur ?** Pas de compilation conditionnelle.

### Bloc 3 — Découpage et nommage

- **Le nom décrit-il précisément le contenu ?** Oui : Mce.Font.Constants.

- **Les méthodes regroupées travaillent-elles sur la même responsabilité ?** Plage de sortie, groupe de pixels et sélection de couleur.

- **Certains fichiers fragmentent-ils artificiellement une seule opération ?** Constantes regroupées dans un seul fichier, sans helper artificiel.

- **Les namespaces, noms de types et visibilité correspondent-ils à leur propriétaire ?** Constantes privées dans le type partiel Mce.

- **Les fichiers sont-ils rangés dans les dossiers correspondant à leur responsabilité ?** Dans Constants.

- **Les textes et valeurs en brut sont-ils isolés dans des ressources ou des constantes ?** Toutes les valeurs sont nommées.

- **Les traductions sont-elles existantes pour tous les textes visibles par l’utilisateur ainsi que pour les messages d’erreur et de log ?** Aucun texte visible.

### Bloc 4 — Parcours complet des appels

- **Qui appelle cette méthode, combien de fois et pour quelle quantité de travail ?** Références directes par les méthodes de registres ; pas d’appel exécuté par ce fichier.

- **Traverse-t-on des wrappers, interfaces, delegates ou conversions successifs sans nécessité ?** Aucun wrapper.

- **Une opération est-elle envoyée au mauvais composant, puis reroutée ?** Aucune opération envoyée ailleurs.

- **Plusieurs chemins réalisent-ils la même opération différemment ?** La lecture byte sélectionne la paire utile avant le calcul des couleurs.

- **Les callbacks provoquent-ils des retours ou des appels réentrants inattendus ?** Aucun callback dans les déclarations.

### Bloc 5 — Méthodes et traitements

- **Les préconditions et effets sont-ils clairement identifiables ?** Valeurs compile-time du décodage font, identiques aux valeurs et positions de bits existantes.

- **Plusieurs méthodes ne font-elles que transmettre les mêmes arguments ?** Aucune méthode.

- **Peut-on fusionner un enchaînement toujours exécuté ensemble ?** Rien à fusionner.

- **À l’inverse, un traitement fréquent embarque-t-il des cas rares qui devraient être isolés ?** Aucun traitement.

- **Les valeurs retournées évitent-elles de refaire une recherche ou un calcul ?** Aucun résultat calculé.

### Bloc 6 — Boucles et progression

- **Chaque boucle produit-elle une progression utile ?** Pas de boucle.

- **Recommence-t-elle un parcours déjà effectué ?** Pas de parcours.

- **Contient-elle des recherches imbriquées, scans complets ou recalculs évitables ?** Pas de recherche.

- **Les bornes, sorties, reprises et compteurs sont-ils corrects ?** Bits et masques inchangés.

- **Une liste est-elle reparcourue pour retrouver une information déjà disponible ?** Pas de liste.

### Bloc 7 — Fréquence et regroupement du travail

- **Le traitement est-il exécuté par instruction, accès mémoire, échantillon, ligne ou image ?** Constantes incorporées dans le décodage de police.

- **Cette granularité est-elle nécessaire ?** Aucune granularité imposée.

- **Peut-on préparer une fois puis traiter plusieurs éléments ?** Pas de travail à préparer.

- **Les initialisations, acquisitions et validations stables peuvent-elles vivre pendant tout le lot ?** Pas d’acquisition.

- **Les frontières de lot préservent-elles les interactions matérielles attendues ?** Aucune frontière de lot.

### Bloc 8 — Calculs et états redondants

- **Recalcule-t-on une valeur dont les entrées n’ont pas changé ?** Pas de recalcul.

- **Relit-on plusieurs fois les mêmes registres, propriétés ou configurations ?** Pas de lecture de configuration.

- **Maintient-on plusieurs copies d’une information sans nécessité ?** Pas de copie d’état mutable.

- **Les recalculs et notifications sont-ils déclenchés uniquement par les changements pertinents ?** Pas de notification.

- **Les états dérivés sont-ils invalidés précisément ?** Pas d’état dérivé.

### Bloc 9 — Accès mémoire et bus

- **La RAM ordinaire emprunte-t-elle un chemin direct approprié ?** Pas d’accès RAM dans ce fichier.

- **Les accès aux registres matériels conservent-ils leurs effets ?** Le calcul de police ne modifie aucun registre.

- **Les traductions d’adresse, masques, miroirs, alignements et tailles sont-ils corrects ?** Plage 0x50..0x57, masque de groupe 6, sélection de couleur par bit 2 et deux pixels par byte.

- **Les lectures ou écritures sont-elles répétées, fractionnées ou converties inutilement ?** Aucun accès répété par les déclarations.

- **Les transferts contigus peuvent-ils utiliser les opérations par blocs existantes ?** Pas de transfert.

### Bloc 10 — Copies, conversions et allocations

- **Existe-t-il des copies de buffers ou d’état évitables ?** Pas de copie.

- **Les conversions de types, formats ou boutismes sont-elles répétées ?** Pas de conversion exécutée ici.

- **Des tableaux, listes, delegates ou objets sont-ils créés dans les chemins fréquents ?** Pas d’allocation.

- **Les capacités et buffers sont-ils réutilisés correctement ?** Pas de buffer.

- **Un résultat peut-il être écrit directement dans sa destination finale ?** Pas de destination.

### Bloc 11 — Caches et réutilisation

- **Les clés représentent-elles toutes les conditions nécessaires, sans variations artificielles ?** Pas de cache.

- **Recherche-t-on les données ou traductions existantes avant de les reconstruire ?** Pas de reconstruction.

- **Des entrées identiques ou des régions recouvrantes dupliquent-elles le stockage ?** Pas de stockage mutable dupliqué.

- **Les invalidations sont-elles trop larges ou trop fréquentes ?** Pas d’invalidation.

- **Les évictions provoquent-elles un cycle de reconstruction du travail encore utile ?** Pas d’éviction.

- **Les index correspondent-ils aux éléments réellement disponibles ?** Aucun index calculé ici.

### Bloc 12 — Files, FIFO et saturation

- **Capacités, occupation, producteurs et consommateurs sont-ils cohérents ?** Pas de FIFO.

- **Une saturation entraîne-t-elle une perte silencieuse, un écrasement ou une boucle ?** Pas de saturation.

- **Les données consommées sont-elles retirées exactement une fois ?** Pas de consommation.

- **Les données en attente conservent-elles leur ordre et leur durée de vie ?** Pas de file.

- **Les traitements reprennent-ils correctement après saturation, annulation ou interruption ?** Pas de reprise.

### Bloc 13 — Temps émulé et ordonnancement

- **Les cycles sont-ils comptés une seule fois, sans oubli ni double débit ?** Pas de cycle.

- **Les reliquats et dépassements sont-ils conservés correctement ?** Pas de reliquat.

- **Recalcule-t-on inutilement les prochaines échéances ?** Pas d’échéance.

- **Des barrières logicielles imposent-elles des sorties ou attentes évitables ?** Pas d’attente.

- **Les événements sont-ils délivrés au bon moment et dans le bon ordre ?** Pas d’événement.

- **La taille d’un bloc est-elle artificiellement confondue avec un quantum indivisible ?** Pas de quantum.

### Bloc 14 — Synchronisation et propriété

- **Chaque état mutable appartient-il à la bonne instance ?** Immuable, aucun état d’instance ajouté.

- **Les puces restent-elles sur le thread machine dans le mode retenu ?** Pas de thread.

- **Y a-t-il des verrous, opérations atomiques ou attentes inutiles sur des données exclusivement locales ?** Pas de verrou.

- **Des ressources sont-elles acquises et libérées à répétition sans changement de propriétaire ?** Pas de ressource.

- **Les échanges entre threads ont-ils une publication et une consommation clairement définies ?** Pas de publication.

### Bloc 15 — Dépendances et possibilités de traitement groupé

- **Quelles opérations dépendent réellement du résultat précédent ?** Pas de dépendance de calcul.

- **Quelles opérations indépendantes sont inutilement sérialisées ?** Pas de sérialisation.

- **Peut-on regrouper ou vectoriser certains calculs sans changer leurs résultats ?** Pas de calcul à vectoriser.

- **Peut-on différer une publication jusqu’à sa consommation effective ?** Pas de publication différée.

- **Les changements préservent-ils les arrondis, saturations, débordements et effets matériels ?** Types uint/int et positions des bits conservés.

### Bloc 16 — Contrats des helpers et du dynarec

- **Les lectures, écritures et effets déclarés correspondent-ils au traitement réel ?** Pas de helper natif.

- **Des effets trop larges détruisent-ils inutilement les valeurs conservées ?** Pas d’effet déclaré.

- **Les continuations et sorties reprennent-elles au bon endroit, sans refaire un effet déjà appliqué ?** Pas de continuation.

- **Les changements de contexte provoquent-ils des sorties nécessaires ou artificielles ?** Pas de contexte.

- **Des replis interprétés subsistent-ils pour compenser une limite logicielle évitable ?** Pas de repli.

### Bloc 17 — Cycle de vie et ressources

- **Initialisation, reset, restauration et arrêt rétablissent-ils des états cohérents ?** Pas d’initialisation mutable.

- **Les abonnements, handles, mappings et buffers sont-ils libérés exactement une fois ?** Pas de ressource détenue.

- **Des caches sont-ils vidés alors que leur contenu reste valide ?** Pas de cache.

- **Un reset partiel détruit-il inutilement des ressources coûteuses ?** Pas de destruction.

- **Une ancienne référence peut-elle survivre à une reconfiguration ?** Pas de référence.

### Bloc 18 — Erreurs et diagnostics

- **Les exceptions sont-elles utilisées comme contrôle de flux fréquent ?** Pas d’exception.

- **Les erreurs sont-elles avalées, transformées en succès ou masquées par un repli ?** Pas de repli.

- **Les journaux construisent-ils des chaînes ou parcourent-ils des données dans le chemin courant ?** Pas de log.

- **Les contrôles identiques sont-ils répétés à plusieurs couches sans changement intermédiaire ?** Pas de contrôle.

- **Les validations nécessaires sont-elles placées au bon niveau ?** Valeurs privées compile-time.

### Bloc 19 — Cohérence après réorganisation

- **Tous les appelants, namespaces, références et projets suivent-ils les déplacements ?** Même type partiel et namespace ; consommateurs raccordés.

- **Les anciens chemins et doublons sont-ils effectivement retirés ?** Pas de doublon de fichier ; les constantes restent privées au MCE.

- **Les contrats publics restent-ils cohérents et limités au nécessaire ?** Aucune constante publique ajoutée.

- **La documentation décrit-elle le fonctionnement conservé ?** Décodage et paire de pixels décrits ; aucun test ni build exécuté.

## Fichier : Services/Registers/Mce.Cdc.Register.Access.cs

### Bloc 1 — Responsabilité et emplacement

- **Le fichier représente-t-il une responsabilité clairement définie ?** Oui : accès à la fenêtre de registres CDC et auto-incrément du sélecteur MCE.

- **Appartient-il à la machine, à une puce, à un module intégré ou à un service commun ?** Service de registres de MCE.

- **Contient-il des comportements propres à d’autres machines qui devraient être séparés ?** Aucune instance LC8951 ; le bus reçoit l’adresse physique à utiliser.

- **Respecte-t-il les API publiques et le sens des dépendances ?** Sélecteur et incrément dans MCE ; lecture/écriture LC8951 dans son raccordement machine.

### Bloc 2 — Utilité réelle

- **Le fichier et ses méthodes sont-ils effectivement utilisés ?** Les quatre accès secondaires byte/word de lecture/écriture utilisent les helpers.

- **Existe-t-il une ancienne implémentation, un chemin abandonné ou une fonctionnalité dupliquée ?** Anciens cdc_reg_r/cdc_reg_w/AdvanceCdcAddress de Scd supprimés.

- **Certains paramètres, champs, résultats ou calculs ne servent-ils plus ?** data sert au retour ou à l’écriture ; le sélecteur et le masque restent utilisés.

- **Les variantes et conditions de compilation ont-elles encore un consommateur ?** Lecture et écriture partagent le même avancement après accès.

### Bloc 3 — Découpage et nommage

- **Le nom décrit-il précisément le contenu ?** Oui : Mce.Cdc.Register.Access.

- **Les méthodes regroupées travaillent-elles sur la même responsabilité ?** Lecture/écriture d’une même fenêtre et mise à jour de son adresse.

- **Certains fichiers fragmentent-ils artificiellement une seule opération ?** Trois méthodes cohérentes dans un seul fichier, sans fichier par opération élémentaire.

- **Les namespaces, noms de types et visibilité correspondent-ils à leur propriétaire ?** Méthodes privées du type Mce.

- **Les fichiers sont-ils rangés dans les dossiers correspondant à leur responsabilité ?** Dans Services/Registers.

- **Les textes et valeurs en brut sont-ils isolés dans des ressources ou des constantes ?** Index nommé CdcControlRegister ; largeur d’adresse fournie par le bus, pas imposée arbitrairement.

- **Les traductions sont-elles existantes pour tous les textes visibles par l’utilisateur ainsi que pour les messages d’erreur et de log ?** Aucun texte visible.

### Bloc 4 — Parcours complet des appels

- **Qui appelle cette méthode, combien de fois et pour quelle quantité de travail ?** Les ports de données CDC des registres secondaires appellent ces helpers.

- **Traverse-t-on des wrappers, interfaces, delegates ou conversions successifs sans nécessité ?** Une méthode privée puis un port physique adressé ; pas de retour machine pour redécoder le sélecteur.

- **Une opération est-elle envoyée au mauvais composant, puis reroutée ?** Correction de propriété : la machine ne met plus à jour le sélecteur MCE.

- **Plusieurs chemins réalisent-ils la même opération différemment ?** Les deux largeurs utilisent les mêmes opérations byte CDC, comme avant.

- **Les callbacks provoquent-ils des retours ou des appels réentrants inattendus ?** Read/WriteRegister peut remettre le sélecteur à zéro ; l’avancement lit sa valeur après le callback.

### Bloc 5 — Méthodes et traitements

- **Les préconditions et effets sont-ils clairement identifiables ?** Accès au sélecteur courant, puis incrément si sa valeur après accès est non nulle.

- **Plusieurs méthodes ne font-elles que transmettre les mêmes arguments ?** Les helpers de lecture/écriture portent l’ordre accès puis incrément, pas un relais vide.

- **Peut-on fusionner un enchaînement toujours exécuté ensemble ?** Auto-incrément partagé par les deux opérations.

- **À l’inverse, un traitement fréquent embarque-t-il des cas rares qui devraient être isolés ?** Le sélecteur zéro reste maintenu sans lecture supplémentaire du masque.

- **Les valeurs retournées évitent-elles de refaire une recherche ou un calcul ?** La lecture conserve sa donnée avant d’avancer.

### Bloc 6 — Boucles et progression

- **Chaque boucle produit-elle une progression utile ?** Pas de boucle.

- **Recommence-t-elle un parcours déjà effectué ?** Pas de parcours.

- **Contient-elle des recherches imbriquées, scans complets ou recalculs évitables ?** Pas de recherche.

- **Les bornes, sorties, reprises et compteurs sont-ils corrects ?** Low byte plus un puis masque byte ; résultat toujours représentable sur huit bits.

- **Une liste est-elle reparcourue pour retrouver une information déjà disponible ?** Pas de liste.

### Bloc 7 — Fréquence et regroupement du travail

- **Le traitement est-il exécuté par instruction, accès mémoire, échantillon, ligne ou image ?** Par transaction de registre CDC.

- **Cette granularité est-elle nécessaire ?** Chaque accès peut avoir des effets, donc pas de batch aveugle.

- **Peut-on préparer une fois puis traiter plusieurs éléments ?** Masque fourni par le raccordement ; pas de nouvelle préparation par instruction.

- **Les initialisations, acquisitions et validations stables peuvent-elles vivre pendant tout le lot ?** Aucune ressource acquise.

- **Les frontières de lot préservent-elles les interactions matérielles attendues ?** Ordre CDC puis auto-incrément conservé.

### Bloc 8 — Calculs et états redondants

- **Recalcule-t-on une valeur dont les entrées n’ont pas changé ?** Pas de calcul d’état dérivé.

- **Relit-on plusieurs fois les mêmes registres, propriétés ou configurations ?** La valeur du sélecteur n’est pas mise en cache pour l’incrément après callback.

- **Maintient-on plusieurs copies d’une information sans nécessité ?** Aucune copie parallèle du sélecteur.

- **Les recalculs et notifications sont-ils déclenchés uniquement par les changements pertinents ?** Incrément seulement après un accès réussi et si le sélecteur n’est pas zéro.

- **Les états dérivés sont-ils invalidés précisément ?** Pas de cache.

### Bloc 9 — Accès mémoire et bus

- **La RAM ordinaire emprunte-t-elle un chemin direct approprié ?** Accès direct au registre de sélection MCE ; données CDC via le bus.

- **Les accès aux registres matériels conservent-ils leurs effets ?** Les effets du registre LC8951 sont conservés avant l’incrément.

- **Les traductions d’adresse, masques, miroirs, alignements et tailles sont-ils corrects ?** Le masque d’adresse reste celui fourni par la machine, avec ses capacités existantes.

- **Les lectures ou écritures sont-elles répétées, fractionnées ou converties inutilement ?** Une lecture ou écriture physique par appel ; pas de doublon.

- **Les transferts contigus peuvent-ils utiliser les opérations par blocs existantes ?** Pas de transfert par blocs à substituer à ces registres à effets.

### Bloc 10 — Copies, conversions et allocations

- **Existe-t-il des copies de buffers ou d’état évitables ?** Copie scalaire d’un byte pour la lecture.

- **Les conversions de types, formats ou boutismes sont-elles répétées ?** Aucune conversion de format ; cast byte après masque identique.

- **Des tableaux, listes, delegates ou objets sont-ils créés dans les chemins fréquents ?** Aucune allocation locale.

- **Les capacités et buffers sont-ils réutilisés correctement ?** Registre existant réutilisé.

- **Un résultat peut-il être écrit directement dans sa destination finale ?** Écriture directe du sélecteur final.

### Bloc 11 — Caches et réutilisation

- **Les clés représentent-elles toutes les conditions nécessaires, sans variations artificielles ?** Pas de cache.

- **Recherche-t-on les données ou traductions existantes avant de les reconstruire ?** Les valeurs sont relues à chaque transaction.

- **Des entrées identiques ou des régions recouvrantes dupliquent-elles le stockage ?** Pas de stockage dupliqué.

- **Les invalidations sont-elles trop larges ou trop fréquentes ?** Pas d’invalidation.

- **Les évictions provoquent-elles un cycle de reconstruction du travail encore utile ?** Pas d’éviction.

- **Les index correspondent-ils aux éléments réellement disponibles ?** Index du sélecteur fixe dans les registres MCE.

### Bloc 12 — Files, FIFO et saturation

- **Capacités, occupation, producteurs et consommateurs sont-ils cohérents ?** Pas de FIFO dans ces helpers.

- **Une saturation entraîne-t-elle une perte silencieuse, un écrasement ou une boucle ?** Pas de saturation.

- **Les données consommées sont-elles retirées exactement une fois ?** Une transaction, puis au plus un incrément.

- **Les données en attente conservent-elles leur ordre et leur durée de vie ?** La donnée de lecture est conservée pendant l’incrément.

- **Les traitements reprennent-ils correctement après saturation, annulation ou interruption ?** Zéro maintenu même si un reset vient de l’écrire pendant la transaction.

### Bloc 13 — Temps émulé et ordonnancement

- **Les cycles sont-ils comptés une seule fois, sans oubli ni double débit ?** Aucun cycle débité dans les helpers.

- **Les reliquats et dépassements sont-ils conservés correctement ?** Pas de reliquat.

- **Recalcule-t-on inutilement les prochaines échéances ?** Pas d’échéance.

- **Des barrières logicielles imposent-elles des sorties ou attentes évitables ?** Pas d’attente propre à MCE.

- **Les événements sont-ils délivrés au bon moment et dans le bon ordre ?** Les effets CDC précèdent le changement de sélection.

- **La taille d’un bloc est-elle artificiellement confondue avec un quantum indivisible ?** Aucun quantum.

### Bloc 14 — Synchronisation et propriété

- **Chaque état mutable appartient-il à la bonne instance ?** Sélecteur propre à l’instance ; CDC fourni par le bus.

- **Les puces restent-elles sur le thread machine dans le mode retenu ?** Aucun thread choisi.

- **Y a-t-il des verrous, opérations atomiques ou attentes inutiles sur des données exclusivement locales ?** Pas de verrou.

- **Des ressources sont-elles acquises et libérées à répétition sans changement de propriétaire ?** Pas de ressource acquise.

- **Les échanges entre threads ont-ils une publication et une consommation clairement définies ?** Transactions synchrones sous le propriétaire d’exécution existant.

### Bloc 15 — Dépendances et possibilités de traitement groupé

- **Quelles opérations dépendent réellement du résultat précédent ?** L’incrément dépend de la valeur laissée par le callback, pas seulement de l’adresse envoyée.

- **Quelles opérations indépendantes sont inutilement sérialisées ?** Pas de sérialisation extérieure ajoutée.

- **Peut-on regrouper ou vectoriser certains calculs sans changer leurs résultats ?** Pas de SIMD utile pour une transaction isolée.

- **Peut-on différer une publication jusqu’à sa consommation effective ?** Le sélecteur doit être publié après l’accès.

- **Les changements préservent-ils les arrondis, saturations, débordements et effets matériels ?** Règle zéro maintenu et retour circulaire par masque conservés.

### Bloc 16 — Contrats des helpers et du dynarec

- **Les lectures, écritures et effets déclarés correspondent-ils au traitement réel ?** Aucune déclaration d’effet native ajoutée.

- **Des effets trop larges détruisent-ils inutilement les valeurs conservées ?** Aucun cache conservé à travers le callback.

- **Les continuations et sorties reprennent-elles au bon endroit, sans refaire un effet déjà appliqué ?** Pas de continuation modifiée.

- **Les changements de contexte provoquent-ils des sorties nécessaires ou artificielles ?** Pas de contexte natif.

- **Des replis interprétés subsistent-ils pour compenser une limite logicielle évitable ?** Pas de repli.

### Bloc 17 — Cycle de vie et ressources

- **Initialisation, reset, restauration et arrêt rétablissent-ils des états cohérents ?** Le sélecteur reste dans le tableau de registres déjà réinitialisé/restauré ; aucun nouveau champ.

- **Les abonnements, handles, mappings et buffers sont-ils libérés exactement une fois ?** Aucune ressource détenue.

- **Des caches sont-ils vidés alors que leur contenu reste valide ?** Aucune table vidée.

- **Un reset partiel détruit-il inutilement des ressources coûteuses ?** Pas de destruction.

- **Une ancienne référence peut-elle survivre à une reconfiguration ?** Référence de registre locale ; aucun pointeur de périphérique conservé.

### Bloc 18 — Erreurs et diagnostics

- **Les exceptions sont-elles utilisées comme contrôle de flux fréquent ?** Pas d’exception explicite de contrôle courant.

- **Les erreurs sont-elles avalées, transformées en succès ou masquées par un repli ?** Les erreurs du port restent propagées ; l’incrément n’est pas exécuté après une erreur d’accès.

- **Les journaux construisent-ils des chaînes ou parcourent-ils des données dans le chemin courant ?** Pas de log.

- **Les contrôles identiques sont-ils répétés à plusieurs couches sans changement intermédiaire ?** Pas de validation répétée.

- **Les validations nécessaires sont-elles placées au bon niveau ?** MCE fournit l’adresse ; LC8951 garde sa logique de registre ; la machine fournit le masque.

### Bloc 19 — Cohérence après réorganisation

- **Tous les appelants, namespaces, références et projets suivent-ils les déplacements ?** Quatre appelants MCE, interface, Scd et double de test adaptés aux adresses explicites.

- **Les anciens chemins et doublons sont-ils effectivement retirés ?** Anciennes méthodes machine retirées.

- **Les contrats publics restent-ils cohérents et limités au nécessaire ?** Helpers privés ; seuls les ports physiques nécessaires sont exposés par IMceBus.

- **La documentation décrit-elle le fonctionnement conservé ?** L’ordre d’accès et le cas de reset du sélecteur sont consignés ; aucun build ni test exécuté.

## Fichier : Services/Registers/Mce.Sub.Register.Read.Word.cs

### Bloc 1 — Responsabilité et emplacement

- **Le fichier représente-t-il une responsabilité clairement définie ?** Oui : lectures word des registres secondaires et du port PCM.

- **Appartient-il à la machine, à une puce, à un module intégré ou à un service commun ?** Service de registres de MCE.

- **Contient-il des comportements propres à d’autres machines qui devraient être séparés ?** Aucune instance PCM/CDC détenue ; accès via le bus de machine.

- **Respecte-t-il les API publiques et le sens des dépendances ?** Handshake hôte et auto-incrément CDC restent dans MCE ; le bus reçoit les opérations physiques.

### Bloc 2 — Utilité réelle

- **Le fichier et ses méthodes sont-ils effectivement utilisés ?** ReadSubWord est raccordé au read16 de la page PCM/Gate Array par Scd.Operations.

- **Existe-t-il une ancienne implémentation, un chemin abandonné ou une fonctionnalité dupliquée ?** Pas de second décodeur conservé ; le corps ancien est remplacé.

- **Certains paramètres, champs, résultats ou calculs ne servent-ils plus ?** Adresse, quatre pixels retournés et calcul de stopwatch sont tous utilisés.

- **Les variantes et conditions de compilation ont-elles encore un consommateur ?** PCM, mémoire, CDC, reset, stopwatch, font et communication ont leurs cas propres.

### Bloc 3 — Découpage et nommage

- **Le nom décrit-il précisément le contenu ?** Oui : Mce.Sub.Register.Read.Word.

- **Les méthodes regroupées travaillent-elles sur la même responsabilité ?** Répond aux lectures word du port secondaire.

- **Certains fichiers fragmentent-ils artificiellement une seule opération ?** Séparation avec byte conservée : quatre pixels et effets de synchronisation différents.

- **Les namespaces, noms de types et visibilité correspondent-ils à leur propriétaire ?** Mce et namespace conservés, méthode publique de port.

- **Les fichiers sont-ils rangés dans les dossiers correspondant à leur responsabilité ?** Dans Services/Registers ; valeurs nommées dans Constants.

- **Les textes et valeurs en brut sont-ils isolés dans des ressources ou des constantes ?** Masques, registres, plage font et unité de tick nommés ; casts imbriqués retirés.

- **Les traductions sont-elles existantes pour tous les textes visibles par l’utilisateur ainsi que pour les messages d’erreur et de log ?** Aucun texte visible.

### Bloc 4 — Parcours complet des appels

- **Qui appelle cette méthode, combien de fois et pour quelle quantité de travail ?** Bus secondaire par accès word ; appels aux helpers CDC pour leurs ports respectifs.

- **Traverse-t-on des wrappers, interfaces, delegates ou conversions successifs sans nécessité ?** Registres directs ; helpers CDC partagés ; aucune méthode par pixel ajoutée.

- **Une opération est-elle envoyée au mauvais composant, puis reroutée ?** MCE gère ses sélecteurs et latch, la machine raccorde les périphériques.

- **Plusieurs chemins réalisent-ils la même opération différemment ?** Word conserve quatre pixels, stopwatch et synchronisation principale ; byte conserve deux pixels et ses effets propres.

- **Les callbacks provoquent-ils des retours ou des appels réentrants inattendus ?** Les valeurs de communication sont lues après SynchronizeMainCpu ; les accès CDC gardent leurs callbacks et leur ordre.

### Bloc 5 — Méthodes et traitements

- **Les préconditions et effets sont-ils clairement identifiables ?** Décode PCM ou registres ; masque mémoire secondaire ; stopwatch signé ; quatre pixels pour une sortie font.

- **Plusieurs méthodes ne font-elles que transmettre les mêmes arguments ?** Pas de relais sans traitement.

- **Peut-on fusionner un enchaînement toujours exécuté ensemble ?** Accès CDC et auto-incrément déjà partagés par les deux largeurs.

- **À l’inverse, un traitement fréquent embarque-t-il des cas rares qui devraient être isolés ?** Calcul de font seulement dans sa plage.

- **Les valeurs retournées évitent-elles de refaire une recherche ou un calcul ?** Retour direct du word, sans reconstruction par deux lectures byte.

### Bloc 6 — Boucles et progression

- **Chaque boucle produit-elle une progression utile ?** Pas de boucle.

- **Recommence-t-elle un parcours déjà effectué ?** Pas de parcours.

- **Contient-elle des recherches imbriquées, scans complets ou recalculs évitables ?** Conditions fixes, quatre sélections de couleur sans scan.

- **Les bornes, sorties, reprises et compteurs sont-ils corrects ?** Adresse masquée à 0x1ff ; index final au plus 191 après miroir ; décalage font dans 0,4,8,12.

- **Une liste est-elle reparcourue pour retrouver une information déjà disponible ?** Pas de liste.

### Bloc 7 — Fréquence et regroupement du travail

- **Le traitement est-il exécuté par instruction, accès mémoire, échantillon, ligne ou image ?** Par lecture word CPU.

- **Cette granularité est-elle nécessaire ?** Les effets de synchronisation et de CDC restent observables à chaque transaction.

- **Peut-on préparer une fois puis traiter plusieurs éléments ?** Coût de tick constant ; pas de lot de lectures substitué.

- **Les initialisations, acquisitions et validations stables peuvent-elles vivre pendant tout le lot ?** Palette et pattern lus une fois.

- **Les frontières de lot préservent-elles les interactions matérielles attendues ?** Synchronisation avant lecture communication ; accès CDC avant incrément de sélection.

### Bloc 8 — Calculs et états redondants

- **Recalcule-t-on une valeur dont les entrées n’ont pas changé ?** Les quatre pixels calculés sont tous retournés ; pas de moitié jetée comme l’ancien cas byte.

- **Relit-on plusieurs fois les mêmes registres, propriétés ou configurations ?** Palette et pattern lus une fois, aucune valeur mise en cache entre accès.

- **Maintient-on plusieurs copies d’une information sans nécessité ?** Pas de copie parallèle.

- **Les recalculs et notifications sont-ils déclenchés uniquement par les changements pertinents ?** Polling et synchronisation aux mêmes ports.

- **Les états dérivés sont-ils invalidés précisément ?** Aucun cache à invalider.

### Bloc 9 — Accès mémoire et bus

- **La RAM ordinaire emprunte-t-elle un chemin direct approprié ?** Registres directs et PCM raccordé par la machine.

- **Les accès aux registres matériels conservent-ils leurs effets ?** CDC conserve ses effets de préfetch/avancement et d’auto-incrément.

- **Les traductions d’adresse, masques, miroirs, alignements et tailles sont-ils corrects ?** Masque mémoire 0xff1f et miroir 0x17f conservés ; la lecture word PCM reste un accès byte sur son câblage existant.

- **Les lectures ou écritures sont-elles répétées, fractionnées ou converties inutilement ?** Pas de lecture word simulée par deux transactions byte.

- **Les transferts contigus peuvent-ils utiliser les opérations par blocs existantes ?** Aucun transfert.

### Bloc 10 — Copies, conversions et allocations

- **Existe-t-il des copies de buffers ou d’état évitables ?** Pas de copie de buffer.

- **Les conversions de types, formats ou boutismes sont-elles répétées ?** Stopwatch conserve la soustraction et division int ; quatre nibbles assemblés dans les mêmes positions du word.

- **Des tableaux, listes, delegates ou objets sont-ils créés dans les chemins fréquents ?** Aucune allocation locale ni table font ajoutée.

- **Les capacités et buffers sont-ils réutilisés correctement ?** Registres existants réutilisés.

- **Un résultat peut-il être écrit directement dans sa destination finale ?** Retour uint direct du word calculé.

### Bloc 11 — Caches et réutilisation

- **Les clés représentent-elles toutes les conditions nécessaires, sans variations artificielles ?** Pas de cache.

- **Recherche-t-on les données ou traductions existantes avant de les reconstruire ?** Les valeurs sont relues à chaque accès.

- **Des entrées identiques ou des régions recouvrantes dupliquent-elles le stockage ?** Pas de stockage dupliqué.

- **Les invalidations sont-elles trop larges ou trop fréquentes ?** Pas d’invalidation.

- **Les évictions provoquent-elles un cycle de reconstruction du travail encore utile ?** Pas d’éviction.

- **Les index correspondent-ils aux éléments réellement disponibles ?** Index du tableau borné par l’adresse et son miroir.

### Bloc 12 — Files, FIFO et saturation

- **Capacités, occupation, producteurs et consommateurs sont-ils cohérents ?** Pas de FIFO dans le décodeur.

- **Une saturation entraîne-t-elle une perte silencieuse, un écrasement ou une boucle ?** Pas de saturation.

- **Les données consommées sont-elles retirées exactement une fois ?** Un accès hôte ou registre CDC au maximum selon le port.

- **Les données en attente conservent-elles leur ordre et leur durée de vie ?** Les helpers conservent préfetch et incrément après leurs transactions.

- **Les traitements reprennent-ils correctement après saturation, annulation ou interruption ?** Pas de reprise interne.

### Bloc 13 — Temps émulé et ordonnancement

- **Les cycles sont-ils comptés une seule fois, sans oubli ni double débit ?** Aucun cycle débité dans le décodeur ; PCM reçoit le cycle secondaire courant.

- **Les reliquats et dépassements sont-ils conservés correctement ?** Stopwatch conserve son domaine int, différent de la lecture principale uint ; pas d’unification qui changerait les valeurs négatives.

- **Recalcule-t-on inutilement les prochaines échéances ?** Pas d’échéance calculée ici.

- **Des barrières logicielles imposent-elles des sorties ou attentes évitables ?** SynchronizeMainCpu conservé pour les mots de communication.

- **Les événements sont-ils délivrés au bon moment et dans le bon ordre ?** Polling après synchronisation, donnée lue ensuite.

- **La taille d’un bloc est-elle artificiellement confondue avec un quantum indivisible ?** Aucun quantum.

### Bloc 14 — Synchronisation et propriété

- **Chaque état mutable appartient-il à la bonne instance ?** Registres de l’instance ; CPU/PCM/CDC raccordés par la machine.

- **Les puces restent-elles sur le thread machine dans le mode retenu ?** Aucun thread choisi.

- **Y a-t-il des verrous, opérations atomiques ou attentes inutiles sur des données exclusivement locales ?** Pas de verrou MCE.

- **Des ressources sont-elles acquises et libérées à répétition sans changement de propriétaire ?** Pas de ressource acquise.

- **Les échanges entre threads ont-ils une publication et une consommation clairement définies ?** Appels synchrones sous le propriétaire d’exécution existant.

### Bloc 15 — Dépendances et possibilités de traitement groupé

- **Quelles opérations dépendent réellement du résultat précédent ?** Les quatre choix de couleur dépendent du pattern ; les lectures communication dépendent de la synchronisation.

- **Quelles opérations indépendantes sont inutilement sérialisées ?** Pas de sérialisation extérieure ajoutée.

- **Peut-on regrouper ou vectoriser certains calculs sans changer leurs résultats ?** Pas de SIMD ajouté ; les quatre composantes utiles restent calculées directement.

- **Peut-on différer une publication jusqu’à sa consommation effective ?** Pas de publication différée.

- **Les changements préservent-ils les arrondis, saturations, débordements et effets matériels ?** Positions 0/4/8/12 des nibbles et masque douze bits du stopwatch conservés.

### Bloc 16 — Contrats des helpers et du dynarec

- **Les lectures, écritures et effets déclarés correspondent-ils au traitement réel ?** Aucune déclaration d’effet native ajoutée.

- **Des effets trop larges détruisent-ils inutilement les valeurs conservées ?** Pas de cache de registre à travers les callbacks.

- **Les continuations et sorties reprennent-elles au bon endroit, sans refaire un effet déjà appliqué ?** Pas de continuation modifiée.

- **Les changements de contexte provoquent-ils des sorties nécessaires ou artificielles ?** Aucun changement de contexte natif déclenché directement.

- **Des replis interprétés subsistent-ils pour compenser une limite logicielle évitable ?** Pas de repli introduit.

### Bloc 17 — Cycle de vie et ressources

- **Initialisation, reset, restauration et arrêt rétablissent-ils des états cohérents ?** Les registres suivent reset/restauration sans cache local.

- **Les abonnements, handles, mappings et buffers sont-ils libérés exactement une fois ?** Aucune ressource détenue.

- **Des caches sont-ils vidés alors que leur contenu reste valide ?** Aucune table vidée.

- **Un reset partiel détruit-il inutilement des ressources coûteuses ?** Pas de réallocation.

- **Une ancienne référence peut-elle survivre à une reconfiguration ?** Aucune vue ou valeur de registre conservée entre appels.

### Bloc 18 — Erreurs et diagnostics

- **Les exceptions sont-elles utilisées comme contrôle de flux fréquent ?** Pas d’exception explicite de contrôle courant.

- **Les erreurs sont-elles avalées, transformées en succès ou masquées par un repli ?** Les retours et ports existants sont conservés ; pas de repli d’erreur.

- **Les journaux construisent-ils des chaînes ou parcourent-ils des données dans le chemin courant ?** Pas de log.

- **Les contrôles identiques sont-ils répétés à plusieurs couches sans changement intermédiaire ?** Un seul décodage d’adresse.

- **Les validations nécessaires sont-elles placées au bon niveau ?** Décodage des ports dans MCE ; opérations des autres puces via la machine.

### Bloc 19 — Cohérence après réorganisation

- **Tous les appelants, namespaces, références et projets suivent-ils les déplacements ?** Signature et handler read16 conservés ; helpers CDC adressés raccordés.

- **Les anciens chemins et doublons sont-ils effectivement retirés ?** Ancien corps remplacé ; aucun second décodeur word.

- **Les contrats publics restent-ils cohérents et limités au nécessaire ?** Aucune nouvelle API publique de lecture.

- **La documentation décrit-elle le fonctionnement conservé ?** Différences byte/word et arithmétique signée conservées ; aucun test, build ou mesure exécuté.

## Traitements communs des écritures secondaires

Les transitions Word RAM, le redémarrage DMA, le timer et le masque IRQ ont une implémentation privée commune aux entrées byte et word. Les différences de largeur restent explicites : word masque les données du timer et du masque IRQ avant l’appel, tandis que byte conserve la valeur uint reçue par son API. Les deux écritures de contrôle CDC conservent leurs affectations distinctes avant RestartSubCdcDma.

Les callbacks de mapping, rendu, suspension DMA et publication IRQ restent dans leur ordre antérieur. Le relais byte vers WriteSubWord garde l’adresse d’origine avec son bit de zone registre, ainsi que la réplication de données existante. Aucune mesure d’inlining, test ou build exécuté.

## Fichier : Services/Registers/Mce.Sub.Register.Write.Byte.cs

### Bloc 1 — Responsabilité et emplacement

- **Le fichier représente-t-il une responsabilité clairement définie ?** Oui : décodage des écritures byte du port secondaire.

- **Appartient-il à la machine, à une puce, à un module intégré ou à un service commun ?** À MCE ; le montage reste fourni par IMceBus.

- **Contient-il des comportements propres à d’autres machines qui devraient être séparés ?** Le décodage du fader selon le montage a été déplacé dans Scd.Audio.Fader.cs, via le port word appelé ici.

- **Respecte-t-il les API publiques et le sens des dépendances ?** Oui : callbacks matériels IMceBus, sans accès direct à une autre puce.

### Bloc 2 — Utilité réelle

- **Le fichier et ses méthodes sont-ils effectivement utilisés ?** WriteSubByte est raccordé aux accès secondaires de Scd.Native.Memory.

- **Existe-t-il une ancienne implémentation, un chemin abandonné ou une fonctionnalité dupliquée ?** Les quatre transitions répétées byte/word sont désormais communes dans Write.Control.

- **Certains paramètres, champs, résultats ou calculs ne servent-ils plus ?** Adresse et donnée restent utiles ; l’adresse originale doit survivre au renvoi vers WriteSubWord.

- **Les variantes et conditions de compilation ont-elles encore un consommateur ?** Pas de branche conditionnelle de compilation.

### Bloc 3 — Découpage et nommage

- **Le nom décrit-il précisément le contenu ?** Oui : écritures secondaires sur un octet.

- **Les méthodes regroupées travaillent-elles sur la même responsabilité ?** Oui : sélection du registre et de la voie byte.

- **Certains fichiers fragmentent-ils artificiellement une seule opération ?** Les transitions mémoire, CDC, timer et IRQ ont été regroupées ; le décodage par largeur reste distinct.

- **Les namespaces, noms de types et visibilité correspondent-ils à leur propriétaire ?** API publique Mce ; helpers privés du même type.

- **Les fichiers sont-ils rangés dans les dossiers correspondant à leur responsabilité ?** Oui : Services/Registers.

- **Les textes et valeurs en brut sont-ils isolés dans des ressources ou des constantes ?** Les adresses, masques et shifts utilisent les constantes MCE dédiées.

- **Les traductions sont-elles existantes pour tous les textes visibles par l’utilisateur ainsi que pour les messages d’erreur et de log ?** Aucun texte visible ni diagnostic ajouté.

### Bloc 4 — Parcours complet des appels

- **Qui appelle cette méthode, combien de fois et pour quelle quantité de travail ?** Scd transmet chaque écriture du CPU secondaire ; un appel traite un accès.

- **Traverse-t-on des wrappers, interfaces, delegates ou conversions successifs sans nécessité ?** Les callbacks séparent les composants ; aucun nouveau delegate ni wrapper public ajouté.

- **Une opération est-elle envoyée au mauvais composant, puis reroutée ?** La conversion du fader revient au montage Scd, après transmission brute par MCE.

- **Plusieurs chemins réalisent-ils la même opération différemment ?** Le byte et le word partagent les transitions, mais conservent leurs masques et voies distincts.

- **Les callbacks provoquent-ils des retours ou des appels réentrants inattendus ?** Les synchronisations et mises à jour peuvent changer l’état ; les lectures après callback sont conservées.

### Bloc 5 — Méthodes et traitements

- **Les préconditions et effets sont-ils clairement identifiables ?** A15 distingue PCM et registres ; les autres effets dépendent de l’adresse décodée.

- **Plusieurs méthodes ne font-elles que transmettre les mêmes arguments ?** Les quatre traitements communs remplacent les corps répétés, plutôt que des wrappers successifs.

- **Peut-on fusionner un enchaînement toujours exécuté ensemble ?** Le redémarrage DMA regroupe mise à jour éventuelle, initialisation et remise à zéro de l’adresse.

- **À l’inverse, un traitement fréquent embarque-t-il des cas rares qui devraient être isolés ?** Le switch sépare déjà les effets particuliers ; aucune branche déplacée sur tous les accès.

- **Les valeurs retournées évitent-elles de refaire une recherche ou un calcul ?** Méthode void ; aucune recherche à réutiliser via un résultat.

### Bloc 6 — Boucles et progression

- **Chaque boucle produit-elle une progression utile ?** Pas de boucle locale ; SwitchWordRam peut effectuer la conversion requise par un changement de mode.

- **Recommence-t-elle un parcours déjà effectué ?** Pas de scan de registres.

- **Contient-elle des recherches imbriquées, scans complets ou recalculs évitables ?** Décodage par switch et comparaisons bornées.

- **Les bornes, sorties, reprises et compteurs sont-ils corrects ?** Chaque branche se termine ; les index sont dérivés de l’adresse masquée sur neuf bits.

- **Une liste est-elle reparcourue pour retrouver une information déjà disponible ?** Aucune liste.

### Bloc 7 — Fréquence et regroupement du travail

- **Le traitement est-il exécuté par instruction, accès mémoire, échantillon, ligne ou image ?** Par écriture matérielle byte.

- **Cette granularité est-elle nécessaire ?** Oui, effets observables des ports.

- **Peut-on préparer une fois puis traiter plusieurs éléments ?** Les écritures distinctes ne sont pas regroupables sans changer les synchronisations.

- **Les initialisations, acquisitions et validations stables peuvent-elles vivre pendant tout le lot ?** Les constantes sont statiques ; l’état matériel reste lu au moment de l’accès.

- **Les frontières de lot préservent-elles les interactions matérielles attendues ?** Le renvoi vers le word conserve un seul effet final.

### Bloc 8 — Calculs et états redondants

- **Recalcule-t-on une valeur dont les entrées n’ont pas changé ?** L’adresse alignée est calculée une fois dans la branche par défaut.

- **Relit-on plusieurs fois les mêmes registres, propriétés ou configurations ?** Les lectures autour des callbacks restent nécessaires ; pas de snapshot conservé à travers ceux-ci.

- **Maintient-on plusieurs copies d’une information sans nécessité ?** Pas de copie persistante nouvelle.

- **Les recalculs et notifications sont-ils déclenchés uniquement par les changements pertinents ?** Les conditions de transition mémoire restent dans le helper partagé.

- **Les états dérivés sont-ils invalidés précisément ?** Les mappings sont modifiés lors des transitions mémoire prévues.

### Bloc 9 — Accès mémoire et bus

- **La RAM ordinaire emprunte-t-elle un chemin direct approprié ?** Ce fichier traite des ports ; les mappings RAM sont appliqués par le bus.

- **Les accès aux registres matériels conservent-ils leurs effets ?** Reset, polling, CDC, DMA, timer, IRQ, police et écritures ordinaires sont conservés.

- **Les traductions d’adresse, masques, miroirs, alignements et tailles sont-ils corrects ?** Masque 0x1ff, voie paire/impaire et alignement word conservés. Le bit A15 original est conservé pour WriteSubWord.

- **Les lectures ou écritures sont-elles répétées, fractionnées ou converties inutilement ?** Les ports nécessitant un accès word reçoivent la valeur byte répliquée comme auparavant.

- **Les transferts contigus peuvent-ils utiliser les opérations par blocs existantes ?** Pas de transfert contigu ici.

### Bloc 10 — Copies, conversions et allocations

- **Existe-t-il des copies de buffers ou d’état évitables ?** Aucun buffer copié.

- **Les conversions de types, formats ou boutismes sont-elles répétées ?** Les casts byte ne subsistent qu’aux frontières de stockage ou de port ; la réplication word reste requise.

- **Des tableaux, listes, delegates ou objets sont-ils créés dans les chemins fréquents ?** Aucune allocation locale.

- **Les capacités et buffers sont-ils réutilisés correctement ?** Les registres et RAM existants sont réutilisés.

- **Un résultat peut-il être écrit directement dans sa destination finale ?** Les voies ordinaires sont écrites directement dans Register16.

### Bloc 11 — Caches et réutilisation

- **Les clés représentent-elles toutes les conditions nécessaires, sans variations artificielles ?** Aucun cache local.

- **Recherche-t-on les données ou traductions existantes avant de les reconstruire ?** Aucune reconstruction de données.

- **Des entrées identiques ou des régions recouvrantes dupliquent-elles le stockage ?** Aucun stockage dupliqué ajouté.

- **Les invalidations sont-elles trop larges ou trop fréquentes ?** Pas d’invalidation de cache ici.

- **Les évictions provoquent-elles un cycle de reconstruction du travail encore utile ?** Pas d’éviction.

- **Les index correspondent-ils aux éléments réellement disponibles ?** Index word borné par le masque d’adresse ; voies explicites.

### Bloc 12 — Files, FIFO et saturation

- **Capacités, occupation, producteurs et consommateurs sont-ils cohérents ?** Aucune FIFO locale ; le port CDC est délégué à son propriétaire.

- **Une saturation entraîne-t-elle une perte silencieuse, un écrasement ou une boucle ?** Aucune boucle d’attente ni nouvelle politique de saturation.

- **Les données consommées sont-elles retirées exactement une fois ?** Une écriture CDC appelle une fois WriteCdcRegister ; les autres ports ne la doublent pas.

- **Les données en attente conservent-elles leur ordre et leur durée de vie ?** Synchronisations et ordre des callbacks conservés.

- **Les traitements reprennent-ils correctement après saturation, annulation ou interruption ?** Pas de reprise différée locale.

### Bloc 13 — Temps émulé et ordonnancement

- **Les cycles sont-ils comptés une seule fois, sans oubli ni double débit ?** La méthode ne débite pas de budget CPU ; SubCycles est transmis aux périphériques.

- **Les reliquats et dépassements sont-ils conservés correctement ?** Le timer conserve l’écart SubCycles/ElapsedCycles dans son helper.

- **Recalcule-t-on inutilement les prochaines échéances ?** Le timer est recalculé seulement lors de son écriture.

- **Des barrières logicielles imposent-elles des sorties ou attentes évitables ?** Pas de verrou ou attente ajoutés ; polling matériel conservé.

- **Les événements sont-ils délivrés au bon moment et dans le bon ordre ?** L’ancien ordre des synchronisations, écritures et callbacks est préservé.

- **La taille d’un bloc est-elle artificiellement confondue avec un quantum indivisible ?** Un accès reste un accès, sans nouveau quantum.

### Bloc 14 — Synchronisation et propriété

- **Chaque état mutable appartient-il à la bonne instance ?** Registres et champs appartiennent à l’instance Mce.

- **Les puces restent-elles sur le thread machine dans le mode retenu ?** Aucun thread créé ; le propriétaire machine appelle le port.

- **Y a-t-il des verrous, opérations atomiques ou attentes inutiles sur des données exclusivement locales ?** Aucun verrou ni opération atomique ajouté.

- **Des ressources sont-elles acquises et libérées à répétition sans changement de propriétaire ?** Pas d’acquisition de ressource.

- **Les échanges entre threads ont-ils une publication et une consommation clairement définies ?** Le raccordement machine conserve la responsabilité des échanges entre threads.

### Bloc 15 — Dépendances et possibilités de traitement groupé

- **Quelles opérations dépendent réellement du résultat précédent ?** La donnée de registre précède le redémarrage DMA ; la conversion RAM précède les nouveaux mappings.

- **Quelles opérations indépendantes sont inutilement sérialisées ?** Les effets d’un même accès ne sont pas indépendants.

- **Peut-on regrouper ou vectoriser certains calculs sans changer leurs résultats ?** Pas de lot SIMD utile pour ce décodage scalaire.

- **Peut-on différer une publication jusqu’à sa consommation effective ?** Le polling et les effets périphériques doivent rester immédiats.

- **Les changements préservent-ils les arrondis, saturations, débordements et effets matériels ?** Arithmétique unchecked conservée ; byte conserve la donnée uint dans timer/IRQ, contrairement au masquage word.

### Bloc 16 — Contrats des helpers et du dynarec

- **Les lectures, écritures et effets déclarés correspondent-ils au traitement réel ?** Oui : le port écrit et peut synchroniser, mapper, réinitialiser ou déclencher un périphérique.

- **Des effets trop larges détruisent-ils inutilement les valeurs conservées ?** Pas de métadonnée dynarec modifiée.

- **Les continuations et sorties reprennent-elles au bon endroit, sans refaire un effet déjà appliqué ?** Le renvoi word retourne immédiatement pour ne pas appliquer une seconde écriture byte.

- **Les changements de contexte provoquent-ils des sorties nécessaires ou artificielles ?** Aucune sortie de contexte ajoutée.

- **Des replis interprétés subsistent-ils pour compenser une limite logicielle évitable ?** Pas de repli interprété dans ce fichier.

### Bloc 17 — Cycle de vie et ressources

- **Initialisation, reset, restauration et arrêt rétablissent-ils des états cohérents ?** Le port de reset continue d’appeler ResetSystem lorsque le bit de relâchement est nul.

- **Les abonnements, handles, mappings et buffers sont-ils libérés exactement une fois ?** Aucun handle, abonnement ou buffer possédé ici.

- **Des caches sont-ils vidés alors que leur contenu reste valide ?** Pas de cache vidé.

- **Un reset partiel détruit-il inutilement des ressources coûteuses ?** La sémantique du reset existant est conservée.

- **Une ancienne référence peut-elle survivre à une reconfiguration ?** Pas de nouvelle référence mémorisée ; le bus reste celui de l’instance.

### Bloc 18 — Erreurs et diagnostics

- **Les exceptions sont-elles utilisées comme contrôle de flux fréquent ?** Aucune exception de contrôle de flux.

- **Les erreurs sont-elles avalées, transformées en succès ou masquées par un repli ?** Aucun catch ni repli ajouté.

- **Les journaux construisent-ils des chaînes ou parcourent-ils des données dans le chemin courant ?** Aucune chaîne construite.

- **Les contrôles identiques sont-ils répétés à plusieurs couches sans changement intermédiaire ?** Le word redécode uniquement les ports dont l’accès byte doit avoir la sémantique word.

- **Les validations nécessaires sont-elles placées au bon niveau ?** La sélection PCM/registres précède le décodage ; la validation de support appartient aux couches média, absentes ici.

### Bloc 19 — Cohérence après réorganisation

- **Tous les appelants, namespaces, références et projets suivent-ils les déplacements ?** Les signatures publiques byte/word restent en place ; le contrat fader et ses deux implémentations ont été actualisés.

- **Les anciens chemins et doublons sont-ils effectivement retirés ?** Les corps communs répétés ont été retirés des deux largeurs.

- **Les contrats publics restent-ils cohérents et limités au nécessaire ?** Seul le port matériel fader change de contrat ; aucun helper interne exposé.

- **La documentation décrit-elle le fonctionnement conservé ?** Le rapport décrit les différences byte/word et le déplacement du décodage fader. Aucun test ni build exécuté.

## Fichier : Services/Registers/Mce.Sub.Register.Write.Control.cs

### Bloc 1 — Responsabilité et emplacement

- **Le fichier représente-t-il une responsabilité clairement définie ?** Oui : transitions communes aux écritures secondaires byte et word.

- **Appartient-il à la machine, à une puce, à un module intégré ou à un service commun ?** À MCE, propriétaire des registres, du timer et des transitions mémoire.

- **Contient-il des comportements propres à d’autres machines qui devraient être séparés ?** Aucun choix de modèle machine dans ces helpers.

- **Respecte-t-il les API publiques et le sens des dépendances ?** Callbacks IMceBus pour les raccordements ; modules internes appelés dans Mce.

### Bloc 2 — Utilité réelle

- **Le fichier et ses méthodes sont-ils effectivement utilisés ?** Les quatre helpers sont appelés par les deux largeurs d’écriture.

- **Existe-t-il une ancienne implémentation, un chemin abandonné ou une fonctionnalité dupliquée ?** Les anciens corps mémoire, redémarrage CDC, timer et IRQ ont été retirés des deux fichiers.

- **Certains paramètres, champs, résultats ou calculs ne servent-ils plus ?** Les quatre paramètres/data utiles sont conservés ; RestartSubCdcDma n’en reçoit pas.

- **Les variantes et conditions de compilation ont-elles encore un consommateur ?** Aucune condition de compilation.

### Bloc 3 — Découpage et nommage

- **Le nom décrit-il précisément le contenu ?** Write.Control décrit les transitions secondaires partagées.

- **Les méthodes regroupées travaillent-elles sur la même responsabilité ?** Oui : effets des écritures de contrôle secondaires.

- **Certains fichiers fragmentent-ils artificiellement une seule opération ?** Les quatre corps identiques sont centralisés sans ajouter de variantes de largeur dans les helpers.

- **Les namespaces, noms de types et visibilité correspondent-ils à leur propriétaire ?** Méthodes privées du type partiel Mce.

- **Les fichiers sont-ils rangés dans les dossiers correspondant à leur responsabilité ?** Services/Registers correspond au rôle.

- **Les textes et valeurs en brut sont-ils isolés dans des ressources ou des constantes ?** Masques mémoire, CDC, timer et IRQ dans leurs fichiers Constants.

- **Les traductions sont-elles existantes pour tous les textes visibles par l’utilisateur ainsi que pour les messages d’erreur et de log ?** Aucun texte visible.

### Bloc 4 — Parcours complet des appels

- **Qui appelle cette méthode, combien de fois et pour quelle quantité de travail ?** WriteSubByte et WriteSubWord appellent ces helpers pour leurs ports respectifs.

- **Traverse-t-on des wrappers, interfaces, delegates ou conversions successifs sans nécessité ?** Un appel privé remplace chaque corps partagé ; pas de delegate créé.

- **Une opération est-elle envoyée au mauvais composant, puis reroutée ?** La machine réalise les mappings et raccordements demandés par IMceBus.

- **Plusieurs chemins réalisent-ils la même opération différemment ?** Byte et word passent la même donnée mémoire ; word masque le timer/IRQ à huit bits, byte garde le uint existant.

- **Les callbacks provoquent-ils des retours ou des appels réentrants inattendus ?** Les callbacks de polling, graphisme, DMA et IRQ peuvent modifier les états ; les lectures vivantes après callback sont conservées.

### Bloc 5 — Méthodes et traitements

- **Les préconditions et effets sont-ils clairement identifiables ?** Chaque helper porte une transition : mémoire, redémarrage CDC, timer ou IRQ.

- **Plusieurs méthodes ne font-elles que transmettre les mêmes arguments ?** Pas de chaîne de wrappers transmettant uniquement les arguments.

- **Peut-on fusionner un enchaînement toujours exécuté ensemble ?** RestartSubCdcDma regroupe les trois effets toujours successifs ; les registres de commande sont écrits avant son appel.

- **À l’inverse, un traitement fréquent embarque-t-il des cas rares qui devraient être isolés ?** Les transitions mémoire détaillées restent hors des ports sans accès à ce registre.

- **Les valeurs retournées évitent-elles de refaire une recherche ou un calcul ?** Helpers void ; aucun calcul recherché deux fois à cause d’un résultat perdu.

### Bloc 6 — Boucles et progression

- **Chaque boucle produit-elle une progression utile ?** Pas de boucle locale ; SwitchWordRam effectue la conversion des représentations lors d’un changement de mode.

- **Recommence-t-elle un parcours déjà effectué ?** Pas de parcours de collection répété.

- **Contient-elle des recherches imbriquées, scans complets ou recalculs évitables ?** Pas de scan ni recherche imbriquée.

- **Les bornes, sorties, reprises et compteurs sont-ils corrects ?** Les retours ferment les transitions spécifiques ; la branche finale ne modifie que priorité/mode.

- **Une liste est-elle reparcourue pour retrouver une information déjà disponible ?** Aucune liste.

### Bloc 7 — Fréquence et regroupement du travail

- **Le traitement est-il exécuté par instruction, accès mémoire, échantillon, ligne ou image ?** Seulement lors des écritures des quatre ports concernés.

- **Cette granularité est-elle nécessaire ?** Oui : chacune peut modifier un état observable.

- **Peut-on préparer une fois puis traiter plusieurs éléments ?** On ne fusionne pas plusieurs accès du CPU, qui peuvent observer les effets intermédiaires.

- **Les initialisations, acquisitions et validations stables peuvent-elles vivre pendant tout le lot ?** Les masques restent des constantes ; les registres doivent rester vivants autour des callbacks.

- **Les frontières de lot préservent-elles les interactions matérielles attendues ?** Les limites sont celles des accès byte/word d’origine.

### Bloc 8 — Calculs et états redondants

- **Recalcule-t-on une valeur dont les entrées n’ont pas changé ?** La transition mémoire est filtrée par XOR et masque des bits de mode/retour.

- **Relit-on plusieurs fois les mêmes registres, propriétés ou configurations ?** Les lectures répétées autour des callbacks ne sont pas remplacées par une valeur périmée.

- **Maintient-on plusieurs copies d’une information sans nécessité ?** Pas de copie persistante nouvelle.

- **Les recalculs et notifications sont-ils déclenchés uniquement par les changements pertinents ?** Mapping sur changement pertinent ; écriture timer redéfinit son échéance et écriture IRQ republie son masque.

- **Les états dérivés sont-ils invalidés précisément ?** Les mappings sont appliqués dans les branches de transition ; pas d’invalidation globale ajoutée.

### Bloc 9 — Accès mémoire et bus

- **La RAM ordinaire emprunte-t-elle un chemin direct approprié ?** Les changements de RAM passent par SwitchWordRam et les mappings ; aucun accès octet indirect ajouté au chemin RAM ordinaire.

- **Les accès aux registres matériels conservent-ils leurs effets ?** Les effets des registres sont conservés, y compris arrêt DMA et rattrapage graphique avant retour RAM.

- **Les traductions d’adresse, masques, miroirs, alignements et tailles sont-ils corrects ?** Les masques mémoire 0x05/0x1c/0x1f/0x1d et les index sont nommés dans Constants.

- **Les lectures ou écritures sont-elles répétées, fractionnées ou converties inutilement ?** Les callbacks DMA restent un appel chacun ; pas de nouveau fractionnement.

- **Les transferts contigus peuvent-ils utiliser les opérations par blocs existantes ?** La conversion RAM existante emploie les vues mémoire déjà partagées.

### Bloc 10 — Copies, conversions et allocations

- **Existe-t-il des copies de buffers ou d’état évitables ?** Aucune copie supplémentaire de buffer.

- **Les conversions de types, formats ou boutismes sont-elles répétées ?** Casts à l’écriture byte et pour l’arithmétique uint/int d’origine.

- **Des tableaux, listes, delegates ou objets sont-ils créés dans les chemins fréquents ?** Aucune allocation locale.

- **Les capacités et buffers sont-ils réutilisés correctement ?** Registres et mémoires existants.

- **Un résultat peut-il être écrit directement dans sa destination finale ?** Chaque résultat est écrit dans son registre ou champ final.

### Bloc 11 — Caches et réutilisation

- **Les clés représentent-elles toutes les conditions nécessaires, sans variations artificielles ?** Aucun cache local.

- **Recherche-t-on les données ou traductions existantes avant de les reconstruire ?** Pas de reconstruction de table.

- **Des entrées identiques ou des régions recouvrantes dupliquent-elles le stockage ?** Aucun nouveau doublon d’état.

- **Les invalidations sont-elles trop larges ou trop fréquentes ?** Pas d’invalidation de cache.

- **Les évictions provoquent-elles un cycle de reconstruction du travail encore utile ?** Pas d’éviction.

- **Les index correspondent-ils aux éléments réellement disponibles ?** Index de registres constants existants.

### Bloc 12 — Files, FIFO et saturation

- **Capacités, occupation, producteurs et consommateurs sont-ils cohérents ?** Pas de file locale ; HasCdcDma indique le transfert actif du propriétaire.

- **Une saturation entraîne-t-elle une perte silencieuse, un écrasement ou une boucle ?** Pas de boucle ni politique nouvelle de saturation.

- **Les données consommées sont-elles retirées exactement une fois ?** Le transfert actif est mis à jour une fois avant InitializeCdcDma.

- **Les données en attente conservent-elles leur ordre et leur durée de vie ?** Mise à jour, initialisation, puis adresse à zéro : ordre conservé.

- **Les traitements reprennent-ils correctement après saturation, annulation ou interruption ?** La reprise DMA appartient aux mappings et au bus existants ; aucune attente ajoutée.

### Bloc 13 — Temps émulé et ordonnancement

- **Les cycles sont-ils comptés une seule fois, sans oubli ni double débit ?** Pas de débit CPU ajouté ; lecture du temps courant pour DMA, graphisme et timer.

- **Les reliquats et dépassements sont-ils conservés correctement ?** WriteSubTimer conserve l’écart courant avec ElapsedCycles, avec l’arithmétique unchecked initiale.

- **Recalcule-t-on inutilement les prochaines échéances ?** Pas de recalcul périodique ; uniquement à l’écriture du timer.

- **Des barrières logicielles imposent-elles des sorties ou attentes évitables ?** Pas de barrière logicielle nouvelle.

- **Les événements sont-ils délivrés au bon moment et dans le bon ordre ?** La mise à jour graphique précède la suspension DMA et le changement de mapping ; l’IRQ est publiée après les champs.

- **La taille d’un bloc est-elle artificiellement confondue avec un quantum indivisible ?** Pas de quantum ajouté.

### Bloc 14 — Synchronisation et propriété

- **Chaque état mutable appartient-il à la bonne instance ?** Les champs appartiennent à chaque Mce ; le bus correspond à cette instance.

- **Les puces restent-elles sur le thread machine dans le mode retenu ?** Les helpers s’exécutent sur le thread appelant, sans choisir le threading.

- **Y a-t-il des verrous, opérations atomiques ou attentes inutiles sur des données exclusivement locales ?** Aucun verrou ou atomique.

- **Des ressources sont-elles acquises et libérées à répétition sans changement de propriétaire ?** Pas de ressource acquise.

- **Les échanges entre threads ont-ils une publication et une consommation clairement définies ?** Le raccordement machine reste propriétaire des opérations CPU et des publications traversant son bus.

### Bloc 15 — Dépendances et possibilités de traitement groupé

- **Quelles opérations dépendent réellement du résultat précédent ?** SwitchWordRam précède les mappings ; rattrapage graphique précède la restitution ; le masque IRQ précède UpdateSubIrq.

- **Quelles opérations indépendantes sont inutilement sérialisées ?** Ces effets d’un même registre ont des dépendances réelles.

- **Peut-on regrouper ou vectoriser certains calculs sans changer leurs résultats ?** Pas de SIMD utile sur ces quelques champs et callbacks.

- **Peut-on différer une publication jusqu’à sa consommation effective ?** La publication IRQ et les mappings doivent suivre l’écriture sans différé nouveau.

- **Les changements préservent-ils les arrondis, saturations, débordements et effets matériels ?** Les uint non tronqués du byte et les uint masqués du word gardent leurs différences ; casts, débordements et ordre restent explicites.

### Bloc 16 — Contrats des helpers et du dynarec

- **Les lectures, écritures et effets déclarés correspondent-ils au traitement réel ?** Helpers privés aux effets mémoire/DMA/timer/IRQ réels.

- **Des effets trop larges détruisent-ils inutilement les valeurs conservées ?** Aucune déclaration dynarec élargie.

- **Les continuations et sorties reprennent-elles au bon endroit, sans refaire un effet déjà appliqué ?** Chaque port retourne après son helper, sans rejouer l’effet.

- **Les changements de contexte provoquent-ils des sorties nécessaires ou artificielles ?** Aucune sortie de contexte ajoutée.

- **Des replis interprétés subsistent-ils pour compenser une limite logicielle évitable ?** Pas de repli interprété ici.

### Bloc 17 — Cycle de vie et ressources

- **Initialisation, reset, restauration et arrêt rétablissent-ils des états cohérents ?** Ces helpers utilisent les états initialisés/restaurés par Mce ; ils n’en créent pas de parallèles.

- **Les abonnements, handles, mappings et buffers sont-ils libérés exactement une fois ?** Aucune ressource externe possédée.

- **Des caches sont-ils vidés alors que leur contenu reste valide ?** Pas de cache vidé.

- **Un reset partiel détruit-il inutilement des ressources coûteuses ?** Aucun reset supplémentaire introduit.

- **Une ancienne référence peut-elle survivre à une reconfiguration ?** Les helpers n’enregistrent pas de nouvelle référence vers un mapping ou un buffer.

### Bloc 18 — Erreurs et diagnostics

- **Les exceptions sont-elles utilisées comme contrôle de flux fréquent ?** Aucune exception comme branche fréquente.

- **Les erreurs sont-elles avalées, transformées en succès ou masquées par un repli ?** Pas de catch ou de succès artificiel.

- **Les journaux construisent-ils des chaînes ou parcourent-ils des données dans le chemin courant ?** Aucun journal construit.

- **Les contrôles identiques sont-ils répétés à plusieurs couches sans changement intermédiaire ?** Pas de validation répétée ajoutée.

- **Les validations nécessaires sont-elles placées au bon niveau ?** Les ports gardent les règles de largeur ; les helpers traitent les effets communs.

### Bloc 19 — Cohérence après réorganisation

- **Tous les appelants, namespaces, références et projets suivent-ils les déplacements ?** Les deux fichiers d’écriture appellent les quatre noms privés ; namespace inchangé.

- **Les anciens chemins et doublons sont-ils effectivement retirés ?** Corps communs retirés des deux appelants.

- **Les contrats publics restent-ils cohérents et limités au nécessaire ?** Aucune extension d’API publique pour ces helpers.

- **La documentation décrit-elle le fonctionnement conservé ?** Les 19 blocs décrivent les traitements et leurs différences de largeur ; aucune mesure de gain, aucun test exécuté.

## Fichier : Services/Registers/Mce.Sub.Register.Write.Word.cs

### Bloc 1 — Responsabilité et emplacement

- **Le fichier représente-t-il une responsabilité clairement définie ?** Oui : écritures word du port secondaire.

- **Appartient-il à la machine, à une puce, à un module intégré ou à un service commun ?** À MCE.

- **Contient-il des comportements propres à d’autres machines qui devraient être séparés ?** La sélection du format fader selon le montage a été déplacée dans Scd.

- **Respecte-t-il les API publiques et le sens des dépendances ?** IMceBus sépare les composants ; aucun type concret de périphérique importé.

### Bloc 2 — Utilité réelle

- **Le fichier et ses méthodes sont-ils effectivement utilisés ?** WriteSubWord reçoit les accès word du CPU secondaire et les ports byte à sémantique word.

- **Existe-t-il une ancienne implémentation, un chemin abandonné ou une fonctionnalité dupliquée ?** Les quatre transitions répétées sont partagées avec le byte.

- **Certains paramètres, champs, résultats ou calculs ne servent-ils plus ?** Adresse et donnée sont nécessaires ; les casts imbriqués du portage ont été retirés.

- **Les variantes et conditions de compilation ont-elles encore un consommateur ?** Aucune condition de compilation.

### Bloc 3 — Découpage et nommage

- **Le nom décrit-il précisément le contenu ?** Oui.

- **Les méthodes regroupées travaillent-elles sur la même responsabilité ?** Oui : décodage et effets d’une écriture word.

- **Certains fichiers fragmentent-ils artificiellement une seule opération ?** Les traitements communs sont regroupés dans Write.Control.

- **Les namespaces, noms de types et visibilité correspondent-ils à leur propriétaire ?** Méthode publique de Mce ; helpers privés.

- **Les fichiers sont-ils rangés dans les dossiers correspondant à leur responsabilité ?** Services/Registers.

- **Les textes et valeurs en brut sont-ils isolés dans des ressources ou des constantes ?** Adresses, index, masque de polling et bit de contrôle CDD sont dans Constants.

- **Les traductions sont-elles existantes pour tous les textes visibles par l’utilisateur ainsi que pour les messages d’erreur et de log ?** Aucun texte visible.

### Bloc 4 — Parcours complet des appels

- **Qui appelle cette méthode, combien de fois et pour quelle quantité de travail ?** Scd transmet chaque accès word ; WriteSubByte réutilise ce port pour les registres concernés.

- **Traverse-t-on des wrappers, interfaces, delegates ou conversions successifs sans nécessité ?** Pas de nouveau delegate ; helpers privés pour les traitements communs.

- **Une opération est-elle envoyée au mauvais composant, puis reroutée ?** Le port fader transmet la donnée brute au montage Scd, propriétaire de sa conversion.

- **Plusieurs chemins réalisent-ils la même opération différemment ?** Les différences byte/word de timer, IRQ, communication et police sont conservées.

- **Les callbacks provoquent-ils des retours ou des appels réentrants inattendus ?** Les callbacks restent dans leur ordre initial ; les registres ne sont pas cachés à travers leurs appels.

### Bloc 5 — Méthodes et traitements

- **Les préconditions et effets sont-ils clairement identifiables ?** A15 distingue PCM et registres ; le switch porte sur l’adresse word masquée.

- **Plusieurs méthodes ne font-elles que transmettre les mêmes arguments ?** Les corps communs sont partagés ; pas de chaîne de wrappers ajoutée.

- **Peut-on fusionner un enchaînement toujours exécuté ensemble ?** Le redémarrage CDC regroupe les trois effets successifs.

- **À l’inverse, un traitement fréquent embarque-t-il des cas rares qui devraient être isolés ?** Les effets particuliers sont isolés dans leurs cases.

- **Les valeurs retournées évitent-elles de refaire une recherche ou un calcul ?** Méthode void ; la lecture CDC est volontairement appelée pour son effet même si son résultat est ignoré.

### Bloc 6 — Boucles et progression

- **Chaque boucle produit-elle une progression utile ?** Pas de boucle locale.

- **Recommence-t-elle un parcours déjà effectué ?** Pas de scan.

- **Contient-elle des recherches imbriquées, scans complets ou recalculs évitables ?** Pas de recherche imbriquée.

- **Les bornes, sorties, reprises et compteurs sont-ils corrects ?** Chaque case retourne ; l’ancien break de commande CDD équivalait à la fin de méthode.

- **Une liste est-elle reparcourue pour retrouver une information déjà disponible ?** Aucune liste.

### Bloc 7 — Fréquence et regroupement du travail

- **Le traitement est-il exécuté par instruction, accès mémoire, échantillon, ligne ou image ?** Par écriture word.

- **Cette granularité est-elle nécessaire ?** Oui, effets des ports observables.

- **Peut-on préparer une fois puis traiter plusieurs éléments ?** Les écritures distinctes ne sont pas regroupées.

- **Les initialisations, acquisitions et validations stables peuvent-elles vivre pendant tout le lot ?** Masques constants ; temps et états restent lus lors de l’accès.

- **Les frontières de lot préservent-elles les interactions matérielles attendues ?** Le port reste une opération matérielle unique.

### Bloc 8 — Calculs et états redondants

- **Recalcule-t-on une valeur dont les entrées n’ont pas changé ?** L’adresse alignée est calculée par le switch.

- **Relit-on plusieurs fois les mêmes registres, propriétés ou configurations ?** Aucun cache périmé ajouté autour des callbacks.

- **Maintient-on plusieurs copies d’une information sans nécessité ?** Aucun nouvel état dupliqué.

- **Les recalculs et notifications sont-ils déclenchés uniquement par les changements pertinents ?** Transitions mémoire filtrées dans le helper ; timer uniquement recalculé à son écriture.

- **Les états dérivés sont-ils invalidés précisément ?** Pas d’invalidation globale ajoutée.

### Bloc 9 — Accès mémoire et bus

- **La RAM ordinaire emprunte-t-elle un chemin direct approprié ?** Les ports ne remplacent pas le chemin direct de RAM.

- **Les accès aux registres matériels conservent-ils leurs effets ?** Effets PCM, reset, CDC, stopwatch, polling, IRQ, CDD et graphisme conservés.

- **Les traductions d’adresse, masques, miroirs, alignements et tailles sont-ils corrects ?** Masque word 0x1fe ; groupe communication 0x1f0 ; index final (address >> 1) & 0xff conservé.

- **Les lectures ou écritures sont-elles répétées, fractionnées ou converties inutilement ?** Casts superflus retirés ; un accès PCM reste une écriture byte au périphérique.

- **Les transferts contigus peuvent-ils utiliser les opérations par blocs existantes ?** Pas de transfert par bloc ici.

### Bloc 10 — Copies, conversions et allocations

- **Existe-t-il des copies de buffers ou d’état évitables ?** Aucun buffer copié.

- **Les conversions de types, formats ou boutismes sont-elles répétées ?** Conversions aux frontières byte/ushort et temps conservées ; unchecked reste autour du traitement.

- **Des tableaux, listes, delegates ou objets sont-ils créés dans les chemins fréquents ?** Aucune allocation locale.

- **Les capacités et buffers sont-ils réutilisés correctement ?** Stockages de Mce réutilisés.

- **Un résultat peut-il être écrit directement dans sa destination finale ?** Registres écrits directement ; le fader écrit sa consigne côté Scd.

### Bloc 11 — Caches et réutilisation

- **Les clés représentent-elles toutes les conditions nécessaires, sans variations artificielles ?** Aucun cache local.

- **Recherche-t-on les données ou traductions existantes avant de les reconstruire ?** Pas de reconstruction.

- **Des entrées identiques ou des régions recouvrantes dupliquent-elles le stockage ?** Aucun stockage ajouté.

- **Les invalidations sont-elles trop larges ou trop fréquentes ?** Pas d’invalidation.

- **Les évictions provoquent-elles un cycle de reconstruction du travail encore utile ?** Pas d’éviction.

- **Les index correspondent-ils aux éléments réellement disponibles ?** Index final borné sur 256 registres.

### Bloc 12 — Files, FIFO et saturation

- **Capacités, occupation, producteurs et consommateurs sont-ils cohérents ?** Pas de FIFO locale.

- **Une saturation entraîne-t-elle une perte silencieuse, un écrasement ou une boucle ?** Aucune attente de saturation ajoutée.

- **Les données consommées sont-elles retirées exactement une fois ?** WriteCdcRegister ou ReadCdcHost est appelé une fois selon le port.

- **Les données en attente conservent-elles leur ordre et leur durée de vie ?** Les callbacks gardent l’ordre des opérations.

- **Les traitements reprennent-ils correctement après saturation, annulation ou interruption ?** Pas de reprise différée locale.

### Bloc 13 — Temps émulé et ordonnancement

- **Les cycles sont-ils comptés une seule fois, sans oubli ni double débit ?** Aucun débit CPU ajouté ; SubCycles est transmis aux opérations concernées.

- **Les reliquats et dépassements sont-ils conservés correctement ?** Stopwatch conserve le calcul signé du delta et son reliquat ; timer garde son écart de cycles.

- **Recalcule-t-on inutilement les prochaines échéances ?** Pas de recalcul périodique ajouté.

- **Des barrières logicielles imposent-elles des sorties ou attentes évitables ?** Polling matériel conservé ; pas de barrière logicielle nouvelle.

- **Les événements sont-ils délivrés au bon moment et dans le bon ordre ?** Écriture commande avant redémarrage DMA ; registre de trace avant Start ; commande CDD remise à zéro avant ProcessDriveCommand.

- **La taille d’un bloc est-elle artificiellement confondue avec un quantum indivisible ?** Pas de quantum ajouté.

### Bloc 14 — Synchronisation et propriété

- **Chaque état mutable appartient-il à la bonne instance ?** Champs par instance Mce.

- **Les puces restent-elles sur le thread machine dans le mode retenu ?** Aucun thread créé ni sélectionné.

- **Y a-t-il des verrous, opérations atomiques ou attentes inutiles sur des données exclusivement locales ?** Aucun verrou ou atomique.

- **Des ressources sont-elles acquises et libérées à répétition sans changement de propriétaire ?** Pas d’acquisition de ressource.

- **Les échanges entre threads ont-ils une publication et une consommation clairement définies ?** Les callbacks et le threading restent raccordés par la machine.

### Bloc 15 — Dépendances et possibilités de traitement groupé

- **Quelles opérations dépendent réellement du résultat précédent ?** Le nouveau registre de commande précède les callbacks qui le consomment.

- **Quelles opérations indépendantes sont inutilement sérialisées ?** Les effets successifs d’un accès ont des dépendances réelles.

- **Peut-on regrouper ou vectoriser certains calculs sans changer leurs résultats ?** Pas de SIMD utile sur ce décodage scalaire.

- **Peut-on différer une publication jusqu’à sa consommation effective ?** Les effets de port doivent rester immédiats.

- **Les changements préservent-ils les arrondis, saturations, débordements et effets matériels ?** Données byte/ushort, shifts, débordements unchecked et arithmétique signée stopwatch conservés.

### Bloc 16 — Contrats des helpers et du dynarec

- **Les lectures, écritures et effets déclarés correspondent-ils au traitement réel ?** Le port peut modifier les mappings, synchroniser, déclencher un transfert ou un rendu.

- **Des effets trop larges détruisent-ils inutilement les valeurs conservées ?** Aucune déclaration dynarec modifiée.

- **Les continuations et sorties reprennent-elles au bon endroit, sans refaire un effet déjà appliqué ?** Retour immédiat après chaque effet ; le byte appelant retourne également.

- **Les changements de contexte provoquent-ils des sorties nécessaires ou artificielles ?** Pas de sortie de contexte ajoutée.

- **Des replis interprétés subsistent-ils pour compenser une limite logicielle évitable ?** Pas de repli interprété ici.

### Bloc 17 — Cycle de vie et ressources

- **Initialisation, reset, restauration et arrêt rétablissent-ils des états cohérents ?** ResetSystem reste déclenché par le bit de reset ; aucun état parallèle créé.

- **Les abonnements, handles, mappings et buffers sont-ils libérés exactement une fois ?** Aucune ressource externe possédée.

- **Des caches sont-ils vidés alors que leur contenu reste valide ?** Pas de cache vidé.

- **Un reset partiel détruit-il inutilement des ressources coûteuses ?** Aucun reset supplémentaire ajouté.

- **Une ancienne référence peut-elle survivre à une reconfiguration ?** Pas de nouvelle référence mémorisée.

### Bloc 18 — Erreurs et diagnostics

- **Les exceptions sont-elles utilisées comme contrôle de flux fréquent ?** Aucune exception de contrôle de flux.

- **Les erreurs sont-elles avalées, transformées en succès ou masquées par un repli ?** Aucun catch ni repli.

- **Les journaux construisent-ils des chaînes ou parcourent-ils des données dans le chemin courant ?** Aucun journal construit.

- **Les contrôles identiques sont-ils répétés à plusieurs couches sans changement intermédiaire ?** Pas de contrôle identique ajouté à plusieurs couches.

- **Les validations nécessaires sont-elles placées au bon niveau ?** La largeur et le décodage restent traités au port ; le montage fader est interprété côté machine.

### Bloc 19 — Cohérence après réorganisation

- **Tous les appelants, namespaces, références et projets suivent-ils les déplacements ?** Signature word conservée ; contrat WriteDriveFader et ses deux implémentations actualisés.

- **Les anciens chemins et doublons sont-ils effectivement retirés ?** Les corps communs et l’ancien SetDriveFader sont retirés.

- **Les contrats publics restent-ils cohérents et limités au nécessaire ?** Les helpers restent privés ; seul le port matériel fader expose la commande brute.

- **La documentation décrit-elle le fonctionnement conservé ?** Rapport actualisé ; vérification statique du diff effectuée, sans compilation, test ou mesure de gain.

## Fichier : Services/State/Mce.Graphics.Context.Capture.cs

### Bloc 1 — Responsabilité et emplacement

- **Le fichier représente-t-il une responsabilité clairement définie ?** Oui : sérialiser le contexte graphique de MCE.

- **Appartient-il à la machine, à une puce, à un module intégré ou à un service commun ?** À la puce MCE.

- **Contient-il des comportements propres à d’autres machines qui devraient être séparés ?** Aucun comportement propre à un montage.

- **Respecte-t-il les API publiques et le sens des dépendances ?** Appel public SaveContext ; aucun accès à une autre puce.

### Bloc 2 — Utilité réelle

- **Le fichier et ses méthodes sont-ils effectivement utilisés ?** Scd.SaveContext et les tests MCE utilisent SaveContext.

- **Existe-t-il une ancienne implémentation, un chemin abandonné ou une fonctionnalité dupliquée ?** Pas de seconde écriture de ces 28 octets dans MCE ; la machine sauvegarde séparément RAM et registres.

- **Certains paramètres, champs, résultats ou calculs ne servent-ils plus ?** Les neuf champs sérialisés servent à reprendre le rendu courant.

- **Les variantes et conditions de compilation ont-elles encore un consommateur ?** Aucune condition de compilation.

### Bloc 3 — Découpage et nommage

- **Le nom décrit-il précisément le contenu ?** Graphics.Context.Capture décrit cette portion du contexte.

- **Les méthodes regroupées travaillent-elles sur la même responsabilité ?** Oui : un format binaire fixe.

- **Certains fichiers fragmentent-ils artificiellement une seule opération ?** Capture et restauration sont deux opérations distinctes du même format, sans chaîne artificielle.

- **Les namespaces, noms de types et visibilité correspondent-ils à leur propriétaire ?** API publique de Mce ; état graphique privé.

- **Les fichiers sont-ils rangés dans les dossiers correspondant à leur responsabilité ?** Services/State et offsets dans Constants.

- **Les textes et valeurs en brut sont-ils isolés dans des ressources ou des constantes ?** Taille et offsets nommés ; facteur deux correspond aux octets par ushort.

- **Les traductions sont-elles existantes pour tous les textes visibles par l’utilisateur ainsi que pour les messages d’erreur et de log ?** Erreur structurée BufferTooSmall, traduite par la couche consommatrice ; aucun nouveau texte.

### Bloc 4 — Parcours complet des appels

- **Qui appelle cette méthode, combien de fois et pour quelle quantité de travail ?** Scd.SaveContext appelle une fois ce port après ses registres/timers ; les tests appellent aussi directement.

- **Traverse-t-on des wrappers, interfaces, delegates ou conversions successifs sans nécessité ?** Écritures BinaryPrimitives sur Span, sans flux intermédiaire.

- **Une opération est-elle envoyée au mauvais composant, puis reroutée ?** Aucun reroutage.

- **Plusieurs chemins réalisent-ils la même opération différemment ?** Le lecteur reprend les mêmes offsets et le même ordre little-endian.

- **Les callbacks provoquent-ils des retours ou des appels réentrants inattendus ?** Aucun callback dans cette méthode.

### Bloc 5 — Méthodes et traitements

- **Les préconditions et effets sont-ils clairement identifiables ?** Buffer d’au moins ContextSize ; écrit exactement 28 octets.

- **Plusieurs méthodes ne font-elles que transmettre les mêmes arguments ?** Pas de wrapper privé sans effet.

- **Peut-on fusionner un enchaînement toujours exécuté ensemble ?** Les neuf écritures constituent déjà une seule capture.

- **À l’inverse, un traitement fréquent embarque-t-il des cas rares qui devraient être isolés ?** Pas de cas rare coûteux sur la capture valide.

- **Les valeurs retournées évitent-elles de refaire une recherche ou un calcul ?** Le nombre d’octets écrit permet à Scd d’avancer son offset.

### Bloc 6 — Boucles et progression

- **Chaque boucle produit-elle une progression utile ?** Pas de boucle.

- **Recommence-t-elle un parcours déjà effectué ?** Pas de scan.

- **Contient-elle des recherches imbriquées, scans complets ou recalculs évitables ?** Pas de recherche.

- **Les bornes, sorties, reprises et compteurs sont-ils corrects ?** Les champs occupent les offsets 0 à 27, sans débordement après le contrôle initial.

- **Une liste est-elle reparcourue pour retrouver une information déjà disponible ?** Aucune liste.

### Bloc 7 — Fréquence et regroupement du travail

- **Le traitement est-il exécuté par instruction, accès mémoire, échantillon, ligne ou image ?** Lors d’une capture d’état, pas par instruction ni par pixel.

- **Cette granularité est-elle nécessaire ?** Oui.

- **Peut-on préparer une fois puis traiter plusieurs éléments ?** Une opération de 28 octets, sans lot supplémentaire utile.

- **Les initialisations, acquisitions et validations stables peuvent-elles vivre pendant tout le lot ?** Le contrôle global de taille précède les écritures.

- **Les frontières de lot préservent-elles les interactions matérielles attendues ?** La machine ferme son worker secondaire avant cette capture.

### Bloc 8 — Calculs et états redondants

- **Recalcule-t-on une valeur dont les entrées n’ont pas changé ?** Les adresses en octets sont dérivées des offsets ushort au moment de la capture.

- **Relit-on plusieurs fois les mêmes registres, propriétés ou configurations ?** Chaque champ est lu une fois.

- **Maintient-on plusieurs copies d’une information sans nécessité ?** Le buffer de destination est le résultat demandé, pas une copie permanente d’état.

- **Les recalculs et notifications sont-ils déclenchés uniquement par les changements pertinents ?** Pas de notification.

- **Les états dérivés sont-ils invalidés précisément ?** Pas d’état dérivé invalidé.

### Bloc 9 — Accès mémoire et bus

- **La RAM ordinaire emprunte-t-elle un chemin direct approprié ?** Pas d’accès RAM de rendu ici.

- **Les accès aux registres matériels conservent-ils leurs effets ?** Pas d’accès de registre à effet ; l’état est lu directement.

- **Les traductions d’adresse, masques, miroirs, alignements et tailles sont-ils corrects ?** UInt32/UInt16 explicitement little-endian ; offsets de pointeurs convertis en octets.

- **Les lectures ou écritures sont-elles répétées, fractionnées ou converties inutilement ?** Pas de lecture répétée du même champ.

- **Les transferts contigus peuvent-ils utiliser les opérations par blocs existantes ?** Le format mélange plusieurs tailles ; pas de copie brute de struct dépendant du padding.

### Bloc 10 — Copies, conversions et allocations

- **Existe-t-il des copies de buffers ou d’état évitables ?** Écriture directe dans le Span fourni.

- **Les conversions de types, formats ou boutismes sont-elles répétées ?** Conversion de boutisme explicite et requise pour le format portable.

- **Des tableaux, listes, delegates ou objets sont-ils créés dans les chemins fréquents ?** Aucune allocation locale.

- **Les capacités et buffers sont-ils réutilisés correctement ?** Buffer emprunté à l’appelant.

- **Un résultat peut-il être écrit directement dans sa destination finale ?** Oui, directement dans le buffer final.

### Bloc 11 — Caches et réutilisation

- **Les clés représentent-elles toutes les conditions nécessaires, sans variations artificielles ?** Aucun cache.

- **Recherche-t-on les données ou traductions existantes avant de les reconstruire ?** Pas de reconstruction de table.

- **Des entrées identiques ou des régions recouvrantes dupliquent-elles le stockage ?** Pas de stockage dupliqué ajouté.

- **Les invalidations sont-elles trop larges ou trop fréquentes ?** Pas d’invalidation.

- **Les évictions provoquent-elles un cycle de reconstruction du travail encore utile ?** Pas d’éviction.

- **Les index correspondent-ils aux éléments réellement disponibles ?** Offsets constants couvrant 28 octets.

### Bloc 12 — Files, FIFO et saturation

- **Capacités, occupation, producteurs et consommateurs sont-ils cohérents ?** Aucune FIFO.

- **Une saturation entraîne-t-elle une perte silencieuse, un écrasement ou une boucle ?** Aucun risque de saturation locale ; buffer court refusé avant écriture.

- **Les données consommées sont-elles retirées exactement une fois ?** Pas de donnée consommée.

- **Les données en attente conservent-elles leur ordre et leur durée de vie ?** Le propriétaire conserve le buffer ; aucun stockage du Span.

- **Les traitements reprennent-ils correctement après saturation, annulation ou interruption ?** Pas de reprise différée.

### Bloc 13 — Temps émulé et ordonnancement

- **Les cycles sont-ils comptés une seule fois, sans oubli ni double débit ?** Cycles et CyclesPerLine sont copiés sans avancer le temps.

- **Les reliquats et dépassements sont-ils conservés correctement ?** Les valeurs sont conservées intégralement sur uint.

- **Recalcule-t-on inutilement les prochaines échéances ?** Aucune échéance recalculée.

- **Des barrières logicielles imposent-elles des sorties ou attentes évitables ?** La méthode ne bloque pas ; Scd arrête son worker avant la capture.

- **Les événements sont-ils délivrés au bon moment et dans le bon ordre ?** Aucun événement émis.

- **La taille d’un bloc est-elle artificiellement confondue avec un quantum indivisible ?** Pas de quantum.

### Bloc 14 — Synchronisation et propriété

- **Chaque état mutable appartient-il à la bonne instance ?** État de l’instance Mce.

- **Les puces restent-elles sur le thread machine dans le mode retenu ?** La capture doit être exclusive ; Scd.CloseSubCpuWorker précède l’appel.

- **Y a-t-il des verrous, opérations atomiques ou attentes inutiles sur des données exclusivement locales ?** Aucun verrou local ajouté.

- **Des ressources sont-elles acquises et libérées à répétition sans changement de propriétaire ?** Pas d’acquisition.

- **Les échanges entre threads ont-ils une publication et une consommation clairement définies ?** La stabilité de l’état est assurée par le propriétaire machine avant l’appel.

### Bloc 15 — Dépendances et possibilités de traitement groupé

- **Quelles opérations dépendent réellement du résultat précédent ?** Les champs sont indépendants mais leur ensemble doit décrire le même instant.

- **Quelles opérations indépendantes sont inutilement sérialisées ?** Les neuf écritures ne justifient pas de parallélisme.

- **Peut-on regrouper ou vectoriser certains calculs sans changer leurs résultats ?** Pas de vectorisation utile pour ce petit format hétérogène.

- **Peut-on différer une publication jusqu’à sa consommation effective ?** La capture doit être complète au retour.

- **Les changements préservent-ils les arrondis, saturations, débordements et effets matériels ?** Conversions des offsets int vers uint en unchecked conservées.

### Bloc 16 — Contrats des helpers et du dynarec

- **Les lectures, écritures et effets déclarés correspondent-ils au traitement réel ?** Lecture de l’état et écriture du buffer uniquement.

- **Des effets trop larges détruisent-ils inutilement les valeurs conservées ?** Aucun effet déclaré au dynarec.

- **Les continuations et sorties reprennent-elles au bon endroit, sans refaire un effet déjà appliqué ?** Pas de continuation.

- **Les changements de contexte provoquent-ils des sorties nécessaires ou artificielles ?** La capture n’introduit pas de sortie d’exécution locale.

- **Des replis interprétés subsistent-ils pour compenser une limite logicielle évitable ?** Pas de repli interprété.

### Bloc 17 — Cycle de vie et ressources

- **Initialisation, reset, restauration et arrêt rétablissent-ils des états cohérents ?** L’état initialisé ou réinitialisé est sérialisé tel quel.

- **Les abonnements, handles, mappings et buffers sont-ils libérés exactement une fois ?** Aucun handle ou buffer possédé.

- **Des caches sont-ils vidés alors que leur contenu reste valide ?** Pas de cache vidé.

- **Un reset partiel détruit-il inutilement des ressources coûteuses ?** La capture ne réinitialise rien.

- **Une ancienne référence peut-elle survivre à une reconfiguration ?** Aucune référence sauvegardée : adresses relatives, pas de pointeur hôte.

### Bloc 18 — Erreurs et diagnostics

- **Les exceptions sont-elles utilisées comme contrôle de flux fréquent ?** Exception seulement sur un buffer insuffisant.

- **Les erreurs sont-elles avalées, transformées en succès ou masquées par un repli ?** Aucun catch ni repli.

- **Les journaux construisent-ils des chaînes ou parcourent-ils des données dans le chemin courant ?** Pas de chaîne de log.

- **Les contrôles identiques sont-ils répétés à plusieurs couches sans changement intermédiaire ?** La taille globale et la taille locale protègent deux contrats distincts, machine et puce.

- **Les validations nécessaires sont-elles placées au bon niveau ?** Contrôle avant toute écriture.

### Bloc 19 — Cohérence après réorganisation

- **Tous les appelants, namespaces, références et projets suivent-ils les déplacements ?** SaveContext et ContextSize restent inchangés.

- **Les anciens chemins et doublons sont-ils effectivement retirés ?** Aucun déplacement ni doublon introduit.

- **Les contrats publics restent-ils cohérents et limités au nécessaire ?** API limitée à Span et nombre d’octets.

- **La documentation décrit-elle le fonctionnement conservé ?** Format 28 octets conservé. Tests de round-trip existants lus, non exécutés ; aucun défaut local nécessitant une modification constaté.

## Fichier : Services/State/Mce.Graphics.Context.Restore.cs

### Bloc 1 — Responsabilité et emplacement

- **Le fichier représente-t-il une responsabilité clairement définie ?** Oui : restaurer le contexte graphique de MCE.

- **Appartient-il à la machine, à une puce, à un module intégré ou à un service commun ?** À MCE.

- **Contient-il des comportements propres à d’autres machines qui devraient être séparés ?** Aucune sélection de montage.

- **Respecte-t-il les API publiques et le sens des dépendances ?** LoadContext public, sans appel à une autre puce.

### Bloc 2 — Utilité réelle

- **Le fichier et ses méthodes sont-ils effectivement utilisés ?** Scd.LoadContext et les tests MCE appellent ce lecteur.

- **Existe-t-il une ancienne implémentation, un chemin abandonné ou une fonctionnalité dupliquée ?** Pas de lecteur concurrent de ces 28 octets.

- **Certains paramètres, champs, résultats ou calculs ne servent-ils plus ?** Tous les champs reconstruisent l’état graphique ; les pointeurs restent des offsets relatifs.

- **Les variantes et conditions de compilation ont-elles encore un consommateur ?** Aucune condition de compilation.

### Bloc 3 — Découpage et nommage

- **Le nom décrit-il précisément le contenu ?** Graphics.Context.Restore décrit le contenu.

- **Les méthodes regroupées travaillent-elles sur la même responsabilité ?** Oui : lecture du format graphique.

- **Certains fichiers fragmentent-ils artificiellement une seule opération ?** Capture/restauration ont des sens distincts ; aucune chaîne artificielle.

- **Les namespaces, noms de types et visibilité correspondent-ils à leur propriétaire ?** API publique de Mce ; état privé.

- **Les fichiers sont-ils rangés dans les dossiers correspondant à leur responsabilité ?** Services/State.

- **Les textes et valeurs en brut sont-ils isolés dans des ressources ou des constantes ?** Taille, offsets et masques dans Constants ; facteur deux correspond aux mots ushort.

- **Les traductions sont-elles existantes pour tous les textes visibles par l’utilisateur ainsi que pour les messages d’erreur et de log ?** Erreur BufferTooSmall structurée ; aucun texte ajouté.

### Bloc 4 — Parcours complet des appels

- **Qui appelle cette méthode, combien de fois et pour quelle quantité de travail ?** Scd restaure une fois le bloc après registres/timers, puis RAM et mappings.

- **Traverse-t-on des wrappers, interfaces, delegates ou conversions successifs sans nécessité ?** BinaryPrimitives lit directement le ReadOnlySpan.

- **Une opération est-elle envoyée au mauvais composant, puis reroutée ?** Aucun reroutage.

- **Plusieurs chemins réalisent-ils la même opération différemment ?** Le lecteur reprend les offsets et le little-endian de SaveContext ; les adresses sont normalisées par les masques existants.

- **Les callbacks provoquent-ils des retours ou des appels réentrants inattendus ?** Aucun callback local.

### Bloc 5 — Méthodes et traitements

- **Les préconditions et effets sont-ils clairement identifiables ?** Taille contrôlée avant mutation ; la méthode restaure neuf champs.

- **Plusieurs méthodes ne font-elles que transmettre les mêmes arguments ?** Pas de wrapper privé sans effet.

- **Peut-on fusionner un enchaînement toujours exécuté ensemble ?** La lecture et la reconstruction des offsets sont déjà dans une opération.

- **À l’inverse, un traitement fréquent embarque-t-il des cas rares qui devraient être isolés ?** Pas de cas rare coûteux sur la restauration valide.

- **Les valeurs retournées évitent-elles de refaire une recherche ou un calcul ?** ContextSize retourné avance l’offset du contexte machine.

### Bloc 6 — Boucles et progression

- **Chaque boucle produit-elle une progression utile ?** Pas de boucle.

- **Recommence-t-elle un parcours déjà effectué ?** Pas de scan.

- **Contient-elle des recherches imbriquées, scans complets ou recalculs évitables ?** Pas de recherche imbriquée.

- **Les bornes, sorties, reprises et compteurs sont-ils corrects ?** Champs bornés à 28 octets ; trace masquée sur la RAM, carte alignée selon MapShift.

- **Une liste est-elle reparcourue pour retrouver une information déjà disponible ?** Aucune liste.

### Bloc 7 — Fréquence et regroupement du travail

- **Le traitement est-il exécuté par instruction, accès mémoire, échantillon, ligne ou image ?** Lors du chargement d’un état.

- **Cette granularité est-elle nécessaire ?** Oui.

- **Peut-on préparer une fois puis traiter plusieurs éléments ?** Petit bloc hétérogène ; pas de lot supplémentaire utile.

- **Les initialisations, acquisitions et validations stables peuvent-elles vivre pendant tout le lot ?** Contrôle de taille unique à l’entrée.

- **Les frontières de lot préservent-elles les interactions matérielles attendues ?** Scd ferme le worker secondaire avant l’appel et restaure RAM/mappings ensuite.

### Bloc 8 — Calculs et états redondants

- **Recalcule-t-on une valeur dont les entrées n’ont pas changé ?** Alignement calculé une fois à la restauration, pas pendant chaque pixel.

- **Relit-on plusieurs fois les mêmes registres, propriétés ou configurations ?** MapShift est lu après sa restauration, comme requis pour l’alignement.

- **Maintient-on plusieurs copies d’une information sans nécessité ?** Pas de copie persistante nouvelle.

- **Les recalculs et notifications sont-ils déclenchés uniquement par les changements pertinents ?** Aucune notification.

- **Les états dérivés sont-ils invalidés précisément ?** Les offsets relatifs sont reconstruits sans invalider les tables immuables.

### Bloc 9 — Accès mémoire et bus

- **La RAM ordinaire emprunte-t-elle un chemin direct approprié ?** Pas d’accès RAM de rendu ici.

- **Les accès aux registres matériels conservent-ils leurs effets ?** Pas d’accès de registre à effet.

- **Les traductions d’adresse, masques, miroirs, alignements et tailles sont-ils corrects ?** TracePointerMask et MapPointerMask bornent les adresses en octets ; division par deux reconstruit les offsets ushort.

- **Les lectures ou écritures sont-elles répétées, fractionnées ou converties inutilement ?** Chaque champ est lu une fois.

- **Les transferts contigus peuvent-ils utiliser les opérations par blocs existantes ?** Pas de copie brute de struct dépendant du padding.

### Bloc 10 — Copies, conversions et allocations

- **Existe-t-il des copies de buffers ou d’état évitables ?** Aucune copie de buffer.

- **Les conversions de types, formats ou boutismes sont-elles répétées ?** Little-endian explicite ; conversions octets/mots une fois par restauration.

- **Des tableaux, listes, delegates ou objets sont-ils créés dans les chemins fréquents ?** Aucune allocation locale.

- **Les capacités et buffers sont-ils réutilisés correctement ?** ReadOnlySpan emprunté, non conservé.

- **Un résultat peut-il être écrit directement dans sa destination finale ?** Champs écrits directement dans _graphicsState.

### Bloc 11 — Caches et réutilisation

- **Les clés représentent-elles toutes les conditions nécessaires, sans variations artificielles ?** Aucun cache local.

- **Recherche-t-on les données ou traductions existantes avant de les reconstruire ?** Pas de reconstruction de table.

- **Des entrées identiques ou des régions recouvrantes dupliquent-elles le stockage ?** Pas de stockage dupliqué.

- **Les invalidations sont-elles trop larges ou trop fréquentes ?** Pas d’invalidation globale.

- **Les évictions provoquent-elles un cycle de reconstruction du travail encore utile ?** Pas d’éviction.

- **Les index correspondent-ils aux éléments réellement disponibles ?** Offsets constants correspondants au format écrit.

### Bloc 12 — Files, FIFO et saturation

- **Capacités, occupation, producteurs et consommateurs sont-ils cohérents ?** Aucune FIFO.

- **Une saturation entraîne-t-elle une perte silencieuse, un écrasement ou une boucle ?** Buffer court rejeté avant mutation.

- **Les données consommées sont-elles retirées exactement une fois ?** Pas de donnée consommée.

- **Les données en attente conservent-elles leur ordre et leur durée de vie ?** Le buffer appartient à l’appelant et n’est pas mémorisé.

- **Les traitements reprennent-ils correctement après saturation, annulation ou interruption ?** Pas de reprise différée.

### Bloc 13 — Temps émulé et ordonnancement

- **Les cycles sont-ils comptés une seule fois, sans oubli ni double débit ?** Cycles et CyclesPerLine restaurés sans avancer le temps.

- **Les reliquats et dépassements sont-ils conservés correctement ?** Valeurs uint conservées.

- **Recalcule-t-on inutilement les prochaines échéances ?** Pas d’échéance recalculée autre que reconstruction des adresses.

- **Des barrières logicielles imposent-elles des sorties ou attentes évitables ?** Aucune attente locale.

- **Les événements sont-ils délivrés au bon moment et dans le bon ordre ?** Aucun événement émis au milieu de la restauration.

- **La taille d’un bloc est-elle artificiellement confondue avec un quantum indivisible ?** Pas de quantum.

### Bloc 14 — Synchronisation et propriété

- **Chaque état mutable appartient-il à la bonne instance ?** État de l’instance Mce.

- **Les puces restent-elles sur le thread machine dans le mode retenu ?** Exclusivité fournie par la machine ; CloseSubCpuWorker précède la restauration.

- **Y a-t-il des verrous, opérations atomiques ou attentes inutiles sur des données exclusivement locales ?** Pas de verrou ajouté.

- **Des ressources sont-elles acquises et libérées à répétition sans changement de propriétaire ?** Aucune ressource acquise.

- **Les échanges entre threads ont-ils une publication et une consommation clairement définies ?** Le propriétaire doit publier l’état restauré avant de reprendre l’exécution.

### Bloc 15 — Dépendances et possibilités de traitement groupé

- **Quelles opérations dépendent réellement du résultat précédent ?** MapShift doit être restauré avant le calcul d’alignement de la carte.

- **Quelles opérations indépendantes sont inutilement sérialisées ?** Pas de travail indépendant assez important pour paralléliser.

- **Peut-on regrouper ou vectoriser certains calculs sans changer leurs résultats ?** Pas de SIMD utile ici.

- **Peut-on différer une publication jusqu’à sa consommation effective ?** Les champs doivent être prêts au retour.

- **Les changements préservent-ils les arrondis, saturations, débordements et effets matériels ?** Masquage, shifts C# et conversions existants conservés ; aucune nouvelle restriction sur les octets de contexte historiques.

### Bloc 16 — Contrats des helpers et du dynarec

- **Les lectures, écritures et effets déclarés correspondent-ils au traitement réel ?** Écriture de l’état graphique uniquement.

- **Des effets trop larges détruisent-ils inutilement les valeurs conservées ?** Pas d’effet dynarec ajouté.

- **Les continuations et sorties reprennent-elles au bon endroit, sans refaire un effet déjà appliqué ?** Pas de continuation ni de rejeu d’effet.

- **Les changements de contexte provoquent-ils des sorties nécessaires ou artificielles ?** La machine gère l’exclusivité, sans sortie artificielle ajoutée au lecteur.

- **Des replis interprétés subsistent-ils pour compenser une limite logicielle évitable ?** Pas de repli interprété.

### Bloc 17 — Cycle de vie et ressources

- **Initialisation, reset, restauration et arrêt rétablissent-ils des états cohérents ?** Restaure le contexte graphique ; Scd restaure séparément les registres, RAM et mappings.

- **Les abonnements, handles, mappings et buffers sont-ils libérés exactement une fois ?** Aucun handle ou buffer possédé.

- **Des caches sont-ils vidés alors que leur contenu reste valide ?** Pas de cache vidé.

- **Un reset partiel détruit-il inutilement des ressources coûteuses ?** La restauration ne lance aucun reset supplémentaire.

- **Une ancienne référence peut-elle survivre à une reconfiguration ?** Pointeurs relatifs à la RAM de l’instance, sans adresse hôte persistée.

### Bloc 18 — Erreurs et diagnostics

- **Les exceptions sont-elles utilisées comme contrôle de flux fréquent ?** Exception uniquement sur une taille insuffisante.

- **Les erreurs sont-elles avalées, transformées en succès ou masquées par un repli ?** Aucun catch ni repli.

- **Les journaux construisent-ils des chaînes ou parcourent-ils des données dans le chemin courant ?** Pas de journal construit.

- **Les contrôles identiques sont-ils répétés à plusieurs couches sans changement intermédiaire ?** CanLoadContext machine et contrôle local de longueur protègent des blocs différents.

- **Les validations nécessaires sont-elles placées au bon niveau ?** Taille contrôlée avant mutation ; pas de règle inventée interdisant les états actuellement acceptés.

### Bloc 19 — Cohérence après réorganisation

- **Tous les appelants, namespaces, références et projets suivent-ils les déplacements ?** LoadContext et ContextSize inchangés.

- **Les anciens chemins et doublons sont-ils effectivement retirés ?** Pas de doublon créé.

- **Les contrats publics restent-ils cohérents et limités au nécessaire ?** Contrat ReadOnlySpan/nombre d’octets conservé.

- **La documentation décrit-elle le fonctionnement conservé ?** Format conservé ; tests existants de round-trip lus et non exécutés. Aucun défaut local nécessitant une modification constaté.

## Fichier : Tables/Mce.Cell.Address.Table.cs

### Bloc 1 — Responsabilité et emplacement

- **Le fichier représente-t-il une responsabilité clairement définie ?** Oui : construire la traduction d’adresses de la vue cellule Word RAM.

- **Appartient-il à la machine, à une puce, à un module intégré ou à un service commun ?** À MCE.

- **Contient-il des comportements propres à d’autres machines qui devraient être séparés ?** Aucune particularité de machine hors de la puce.

- **Respecte-t-il les API publiques et le sens des dépendances ?** Table privée ; consommateurs internes Mce.

### Bloc 2 — Utilité réelle

- **Le fichier et ses méthodes sont-ils effectivement utilisés ?** Cell.Ram.Read et Cell.Ram.Write utilisent cette table pour les deux banques et largeurs.

- **Existe-t-il une ancienne implémentation, un chemin abandonné ou une fonctionnalité dupliquée ?** Une seule table partagée, sans copie par instance.

- **Certains paramètres, champs, résultats ou calculs ne servent-ils plus ?** Chaque entrée remplace les permutations de bits d’une adresse cellule.

- **Les variantes et conditions de compilation ont-elles encore un consommateur ?** Aucune condition de compilation.

### Bloc 3 — Découpage et nommage

- **Le nom décrit-il précisément le contenu ?** Cell.Address.Table décrit la fonction.

- **Les méthodes regroupées travaillent-elles sur la même responsabilité ?** Oui : table et fabrique associée.

- **Certains fichiers fragmentent-ils artificiellement une seule opération ?** La fabrique reste avec sa table ; pas de fichier supplémentaire par disposition.

- **Les namespaces, noms de types et visibilité correspondent-ils à leur propriétaire ?** Champ et fabrique privés statiques de Mce.

- **Les fichiers sont-ils rangés dans les dossiers correspondant à leur responsabilité ?** Tables, hors Services/Tables.

- **Les textes et valeurs en brut sont-ils isolés dans des ressources ou des constantes ?** Masques et shifts restants nommés dans Mce.Memory.Constants.cs ; formules inchangées.

- **Les traductions sont-elles existantes pour tous les textes visibles par l’utilisateur ainsi que pour les messages d’erreur et de log ?** Aucun texte visible.

### Bloc 4 — Parcours complet des appels

- **Qui appelle cette méthode, combien de fois et pour quelle quantité de travail ?** Initialisation statique une fois ; consultation à chaque accès RAM en mode cellule.

- **Traverse-t-on des wrappers, interfaces, delegates ou conversions successifs sans nécessité ?** Une indexation directe remplace le calcul de disposition sur le chemin d’accès.

- **Une opération est-elle envoyée au mauvais composant, puis reroutée ?** Aucun reroutage.

- **Plusieurs chemins réalisent-ils la même opération différemment ?** Byte/word partagent la table puis appliquent leur masque de voie spécifique.

- **Les callbacks provoquent-ils des retours ou des appels réentrants inattendus ?** Aucun callback dans la fabrique.

### Bloc 5 — Méthodes et traitements

- **Les préconditions et effets sont-ils clairement identifiables ?** Produit 32768 offsets ushort couvrant les quatre dispositions et leurs sous-zones.

- **Plusieurs méthodes ne font-elles que transmettre les mêmes arguments ?** Pas de wrapper.

- **Peut-on fusionner un enchaînement toujours exécuté ensemble ?** Allocation et remplissage forment une fabrique unique.

- **À l’inverse, un traitement fréquent embarque-t-il des cas rares qui devraient être isolés ?** Les branches de disposition ne sont exécutées qu’à la construction.

- **Les valeurs retournées évitent-elles de refaire une recherche ou un calcul ?** Le tableau retourné devient la table privée partagée.

### Bloc 6 — Boucles et progression

- **Chaque boucle produit-elle une progression utile ?** Chaque itération écrit l’entrée suivante.

- **Recommence-t-elle un parcours déjà effectué ?** Une seule passe.

- **Contient-elle des recherches imbriquées, scans complets ou recalculs évitables ?** Aucune recherche imbriquée.

- **Les bornes, sorties, reprises et compteurs sont-ils corrects ?** i progresse de zéro à Length exclu ; les frontières couvrent toutes les entrées.

- **Une liste est-elle reparcourue pour retrouver une information déjà disponible ?** Aucune liste.

### Bloc 7 — Fréquence et regroupement du travail

- **Le traitement est-il exécuté par instruction, accès mémoire, échantillon, ligne ou image ?** Construction unique au premier usage du type ; lectures par accès cellule.

- **Cette granularité est-elle nécessaire ?** Le pré-calcul évite les branches et permutations par accès.

- **Peut-on préparer une fois puis traiter plusieurs éléments ?** Toutes les adresses sont déjà préparées dans une seule table.

- **Les initialisations, acquisitions et validations stables peuvent-elles vivre pendant tout le lot ?** Allocation unique, réutilisée par toutes les instances.

- **Les frontières de lot préservent-elles les interactions matérielles attendues ?** Aucun effet matériel déplacé : calcul pur d’adresse.

### Bloc 8 — Calculs et états redondants

- **Recalcule-t-on une valeur dont les entrées n’ont pas changé ?** Aucune reconstruction par instance ou reset.

- **Relit-on plusieurs fois les mêmes registres, propriétés ou configurations ?** L’index d’entrée est calculé une fois par itération.

- **Maintient-on plusieurs copies d’une information sans nécessité ?** Une table commune aux instances, sans état invité partagé.

- **Les recalculs et notifications sont-ils déclenchés uniquement par les changements pertinents ?** Aucune notification.

- **Les états dérivés sont-ils invalidés précisément ?** La traduction est indépendante de tout état mutable.

### Bloc 9 — Accès mémoire et bus

- **La RAM ordinaire emprunte-t-elle un chemin direct approprié ?** Les consommateurs emploient ensuite la RAM de banque directement.

- **Les accès aux registres matériels conservent-ils leurs effets ?** Aucun effet de registre dans la fabrique.

- **Les traductions d’adresse, masques, miroirs, alignements et tailles sont-ils corrects ?** Masque d’index 32767 dans les consommateurs ; chaque résultat tient sur ushort et les bits de voie sont ajoutés ensuite.

- **Les lectures ou écritures sont-elles répétées, fractionnées ou converties inutilement ?** Pas de lecture RAM pendant la construction.

- **Les transferts contigus peuvent-ils utiliser les opérations par blocs existantes ?** Pas de transfert contigu ; chaque entrée encode une permutation d’adresse.

### Bloc 10 — Copies, conversions et allocations

- **Existe-t-il des copies de buffers ou d’état évitables ?** Une allocation ushort[32768], soit 65536 octets utiles, sans copie intermédiaire.

- **Les conversions de types, formats ou boutismes sont-elles répétées ?** Conversion finale en ushort seulement.

- **Des tableaux, listes, delegates ou objets sont-ils créés dans les chemins fréquents ?** Allocation à l’initialisation statique, aucune pendant les accès.

- **Les capacités et buffers sont-ils réutilisés correctement ?** Table réutilisée.

- **Un résultat peut-il être écrit directement dans sa destination finale ?** Chaque offset est écrit dans son entrée finale.

### Bloc 11 — Caches et réutilisation

- **Les clés représentent-elles toutes les conditions nécessaires, sans variations artificielles ?** Clé : les bits d’adresse couverts par CellTableAddressMask ; banques et voies sont traitées hors table.

- **Recherche-t-on les données ou traductions existantes avant de les reconstruire ?** La table est réutilisée sans recalcul.

- **Des entrées identiques ou des régions recouvrantes dupliquent-elles le stockage ?** Pas de table par banque ou instance.

- **Les invalidations sont-elles trop larges ou trop fréquentes ?** Aucune invalidation nécessaire.

- **Les évictions provoquent-elles un cycle de reconstruction du travail encore utile ?** Aucune éviction.

- **Les index correspondent-ils aux éléments réellement disponibles ?** 32768 entrées correspondent aux 15 bits d’index.

### Bloc 12 — Files, FIFO et saturation

- **Capacités, occupation, producteurs et consommateurs sont-ils cohérents ?** Aucune FIFO.

- **Une saturation entraîne-t-elle une perte silencieuse, un écrasement ou une boucle ?** Pas de saturation.

- **Les données consommées sont-elles retirées exactement une fois ?** Aucune consommation destructive.

- **Les données en attente conservent-elles leur ordre et leur durée de vie ?** Données privées accessibles après initialisation statique.

- **Les traitements reprennent-ils correctement après saturation, annulation ou interruption ?** Pas de reprise différée.

### Bloc 13 — Temps émulé et ordonnancement

- **Les cycles sont-ils comptés une seule fois, sans oubli ni double débit ?** Aucun cycle émulé modifié.

- **Les reliquats et dépassements sont-ils conservés correctement ?** Sans reliquat.

- **Recalcule-t-on inutilement les prochaines échéances ?** Aucune échéance.

- **Des barrières logicielles imposent-elles des sorties ou attentes évitables ?** Pas d’attente hors initialisation statique CLR.

- **Les événements sont-ils délivrés au bon moment et dans le bon ordre ?** Aucun événement.

- **La taille d’un bloc est-elle artificiellement confondue avec un quantum indivisible ?** Pas de quantum.

### Bloc 14 — Synchronisation et propriété

- **Chaque état mutable appartient-il à la bonne instance ?** Table calculée partagée ; RAM et registres restent par instance.

- **Les puces restent-elles sur le thread machine dans le mode retenu ?** La fabrique ne choisit aucun thread.

- **Y a-t-il des verrous, opérations atomiques ou attentes inutiles sur des données exclusivement locales ?** Pas de verrou explicite ; publication statique assurée par le runtime.

- **Des ressources sont-elles acquises et libérées à répétition sans changement de propriétaire ?** Une allocation conservée pour la durée du type.

- **Les échanges entre threads ont-ils une publication et une consommation clairement définies ?** Aucun remplissage après publication.

### Bloc 15 — Dépendances et possibilités de traitement groupé

- **Quelles opérations dépendent réellement du résultat précédent ?** Chaque entrée dépend uniquement de son index.

- **Quelles opérations indépendantes sont inutilement sérialisées ?** Entrées indépendantes, mais la construction unique ne justifie pas un worker.

- **Peut-on regrouper ou vectoriser certains calculs sans changer leurs résultats ?** Calcul préparé hors chemin critique ; pas de SIMD ajouté.

- **Peut-on différer une publication jusqu’à sa consommation effective ?** Publication après remplissage complet.

- **Les changements préservent-ils les arrondis, saturations, débordements et effets matériels ?** Renommage des paramètres uniquement ; mêmes branches, masques, shifts et cast final.

### Bloc 16 — Contrats des helpers et du dynarec

- **Les lectures, écritures et effets déclarés correspondent-ils au traitement réel ?** Lecture pure d’une traduction par les consommateurs.

- **Des effets trop larges détruisent-ils inutilement les valeurs conservées ?** Aucune métadonnée dynarec.

- **Les continuations et sorties reprennent-elles au bon endroit, sans refaire un effet déjà appliqué ?** Pas de continuation.

- **Les changements de contexte provoquent-ils des sorties nécessaires ou artificielles ?** Pas de changement de contexte.

- **Des replis interprétés subsistent-ils pour compenser une limite logicielle évitable ?** Pas de repli interprété.

### Bloc 17 — Cycle de vie et ressources

- **Initialisation, reset, restauration et arrêt rétablissent-ils des états cohérents ?** Initialize/reset/restauration réutilisent cette table stable.

- **Les abonnements, handles, mappings et buffers sont-ils libérés exactement une fois ?** Mémoire gérée statique, aucun handle externe.

- **Des caches sont-ils vidés alors que leur contenu reste valide ?** La table n’est pas vidée.

- **Un reset partiel détruit-il inutilement des ressources coûteuses ?** Aucune reconstruction au reset.

- **Une ancienne référence peut-elle survivre à une reconfiguration ?** Aucune référence à une instance ou RAM mémorisée dans la table.

### Bloc 18 — Erreurs et diagnostics

- **Les exceptions sont-elles utilisées comme contrôle de flux fréquent ?** Pas d’exception comme contrôle de flux.

- **Les erreurs sont-elles avalées, transformées en succès ou masquées par un repli ?** Pas de catch ou repli.

- **Les journaux construisent-ils des chaînes ou parcourent-ils des données dans le chemin courant ?** Pas de journal.

- **Les contrôles identiques sont-ils répétés à plusieurs couches sans changement intermédiaire ?** Masques d’index appliqués chez les consommateurs.

- **Les validations nécessaires sont-elles placées au bon niveau ?** Les entrées couvrent tout l’espace d’index utilisé.

### Bloc 19 — Cohérence après réorganisation

- **Tous les appelants, namespaces, références et projets suivent-ils les déplacements ?** Le chemin réel est Tables/Mce.Cell.Address.Table.cs ; consommateurs inchangés.

- **Les anciens chemins et doublons sont-ils effectivement retirés ?** Ancien Services/Tables retiré.

- **Les contrats publics restent-ils cohérents et limités au nécessaire ?** Table privée ; aucune nouvelle API.

- **La documentation décrit-elle le fonctionnement conservé ?** Formules et stockage conservés ; test existant de table complète identifié, non exécuté. Aucun gain chiffré annoncé.

## Fichier : Tables/Mce.Pixel.Priority.Table.cs

### Bloc 1 — Responsabilité et emplacement

- **Le fichier représente-t-il une responsabilité clairement définie ?** Oui : construire les résultats de priorité de deux pixels empaquetés.

- **Appartient-il à la machine, à une puce, à un module intégré ou à un service commun ?** À MCE.

- **Contient-il des comportements propres à d’autres machines qui devraient être séparés ?** Aucune particularité de machine.

- **Respecte-t-il les API publiques et le sens des dépendances ?** Table privée, lue par le rendu et les écritures Dot RAM.

### Bloc 2 — Utilité réelle

- **Le fichier et ses méthodes sont-ils effectivement utilisés ?** RenderLine et WriteDotByte/Word consultent PixelPriorityTable.

- **Existe-t-il une ancienne implémentation, un chemin abandonné ou une fonctionnalité dupliquée ?** Une table commune aux modes et aux instances.

- **Certains paramètres, champs, résultats ou calculs ne servent-ils plus ?** Les quatre modes couvrent remplacement, sous-écriture, sur-écriture et conservation.

- **Les variantes et conditions de compilation ont-elles encore un consommateur ?** Aucune condition de compilation.

### Bloc 3 — Découpage et nommage

- **Le nom décrit-il précisément le contenu ?** Pixel.Priority.Table décrit le contenu.

- **Les méthodes regroupées travaillent-elles sur la même responsabilité ?** Table et fabrique ont une seule responsabilité.

- **Certains fichiers fragmentent-ils artificiellement une seule opération ?** La fabrique reste avec la table.

- **Les namespaces, noms de types et visibilité correspondent-ils à leur propriétaire ?** Champ et fabrique privés statiques de Mce.

- **Les fichiers sont-ils rangés dans les dossiers correspondant à leur responsabilité ?** Tables.

- **Les textes et valeurs en brut sont-ils isolés dans des ressources ou des constantes ?** Tailles, masques de nibbles, shifts et offsets déjà dans Graphics.Constants.

- **Les traductions sont-elles existantes pour tous les textes visibles par l’utilisateur ainsi que pour les messages d’erreur et de log ?** Aucun texte visible.

### Bloc 4 — Parcours complet des appels

- **Qui appelle cette méthode, combien de fois et pour quelle quantité de travail ?** Construction statique unique ; consultation pour chaque paire de pixels écrite par Dot RAM ou le rendu.

- **Traverse-t-on des wrappers, interfaces, delegates ou conversions successifs sans nécessité ?** Indexation directe, sans callback de priorité.

- **Une opération est-elle envoyée au mauvais composant, puis reroutée ?** Aucun reroutage.

- **Plusieurs chemins réalisent-ils la même opération différemment ?** Les deux consommateurs emploient la même combinaison mode/ancien/nouveau.

- **Les callbacks provoquent-ils des retours ou des appels réentrants inattendus ?** Aucun callback dans la fabrique.

### Bloc 5 — Méthodes et traitements

- **Les préconditions et effets sont-ils clairement identifiables ?** Produit quatre résultats pour chaque paire ancien/nouveau, soit 262144 entrées.

- **Plusieurs méthodes ne font-elles que transmettre les mêmes arguments ?** Pas de wrapper.

- **Peut-on fusionner un enchaînement toujours exécuté ensemble ?** Les quatre modes sont remplis dans la même boucle.

- **À l’inverse, un traitement fréquent embarque-t-il des cas rares qui devraient être isolés ?** Les tests de transparence restent dans l’initialisation, hors du rendu courant.

- **Les valeurs retournées évitent-elles de refaire une recherche ou un calcul ?** La fabrique renvoie le tableau final.

### Bloc 6 — Boucles et progression

- **Chaque boucle produit-elle une progression utile ?** Les deux boucles couvrent 256 × 256 paires.

- **Recommence-t-elle un parcours déjà effectué ?** Chaque paire remplit une fois ses quatre modes.

- **Contient-elle des recherches imbriquées, scans complets ou recalculs évitables ?** Boucles imbriquées nécessaires pour énumérer toutes les combinaisons, sans recherche.

- **Les bornes, sorties, reprises et compteurs sont-ils corrects ?** Index de base 0..65535 ; offsets 0x10000/0x20000/0x30000 disjoints et bornés.

- **Une liste est-elle reparcourue pour retrouver une information déjà disponible ?** Aucune liste.

### Bloc 7 — Fréquence et regroupement du travail

- **Le traitement est-il exécuté par instruction, accès mémoire, échantillon, ligne ou image ?** Construction unique ; lecture à chaque écriture de pixels.

- **Cette granularité est-elle nécessaire ?** Le résultat des branches de transparence est pré-calculé.

- **Peut-on préparer une fois puis traiter plusieurs éléments ?** Toutes les combinaisons sont déjà regroupées.

- **Les initialisations, acquisitions et validations stables peuvent-elles vivre pendant tout le lot ?** Une allocation statique réutilisée.

- **Les frontières de lot préservent-elles les interactions matérielles attendues ?** Le pré-calcul ne lit aucun état invité.

### Bloc 8 — Calculs et états redondants

- **Recalcule-t-on une valeur dont les entrées n’ont pas changé ?** Les choix de transparence ne sont pas recalculés pendant l’écriture.

- **Relit-on plusieurs fois les mêmes registres, propriétés ou configurations ?** Nibbles locaux aux index de construction ; pas de registre relu.

- **Maintient-on plusieurs copies d’une information sans nécessité ?** Une table partagée, sans duplication par instance.

- **Les recalculs et notifications sont-ils déclenchés uniquement par les changements pertinents ?** Aucune notification.

- **Les états dérivés sont-ils invalidés précisément ?** Table indépendante de l’état mutable ; le mode sélectionne une région.

### Bloc 9 — Accès mémoire et bus

- **La RAM ordinaire emprunte-t-elle un chemin direct approprié ?** Consommateurs : lecture/écriture directe du byte RAM contenant deux pixels.

- **Les accès aux registres matériels conservent-ils leurs effets ?** Pas d’effet de registre dans la fabrique.

- **Les traductions d’adresse, masques, miroirs, alignements et tailles sont-ils corrects ?** Clé de 18 bits : mode 2 bits, ancien byte 8 bits, nouveau byte 8 bits.

- **Les lectures ou écritures sont-elles répétées, fractionnées ou converties inutilement ?** Pas de lecture RAM pendant la construction.

- **Les transferts contigus peuvent-ils utiliser les opérations par blocs existantes ?** Pas de transfert par bloc ; chaque entrée encode une combinaison de priorité.

### Bloc 10 — Copies, conversions et allocations

- **Existe-t-il des copies de buffers ou d’état évitables ?** Une allocation byte[262144], soit 256 Kio utiles.

- **Les conversions de types, formats ou boutismes sont-elles répétées ?** Casts finaux en byte, valeurs composées de deux nibbles.

- **Des tableaux, listes, delegates ou objets sont-ils créés dans les chemins fréquents ?** Allocation à l’initialisation statique uniquement.

- **Les capacités et buffers sont-ils réutilisés correctement ?** Table réutilisée.

- **Un résultat peut-il être écrit directement dans sa destination finale ?** Les quatre résultats vont directement dans leurs régions.

### Bloc 11 — Caches et réutilisation

- **Les clés représentent-elles toutes les conditions nécessaires, sans variations artificielles ?** La clé inclut mode, ancien et nouveau byte ; aucune autre condition n’influence le résultat.

- **Recherche-t-on les données ou traductions existantes avant de les reconstruire ?** Réutilisation directe.

- **Des entrées identiques ou des régions recouvrantes dupliquent-elles le stockage ?** Les quatre régions ont des sémantiques distinctes ; pas de copie par instance.

- **Les invalidations sont-elles trop larges ou trop fréquentes ?** Pas d’invalidation.

- **Les évictions provoquent-elles un cycle de reconstruction du travail encore utile ?** Pas d’éviction.

- **Les index correspondent-ils aux éléments réellement disponibles ?** 4 × 256 × 256 entrées.

### Bloc 12 — Files, FIFO et saturation

- **Capacités, occupation, producteurs et consommateurs sont-ils cohérents ?** Aucune FIFO.

- **Une saturation entraîne-t-elle une perte silencieuse, un écrasement ou une boucle ?** Pas de saturation.

- **Les données consommées sont-elles retirées exactement une fois ?** Aucune consommation destructive.

- **Les données en attente conservent-elles leur ordre et leur durée de vie ?** Données privées accessibles après initialisation statique.

- **Les traitements reprennent-ils correctement après saturation, annulation ou interruption ?** Pas de reprise différée.

### Bloc 13 — Temps émulé et ordonnancement

- **Les cycles sont-ils comptés une seule fois, sans oubli ni double débit ?** Aucun cycle émulé modifié.

- **Les reliquats et dépassements sont-ils conservés correctement ?** Sans reliquat.

- **Recalcule-t-on inutilement les prochaines échéances ?** Aucune échéance.

- **Des barrières logicielles imposent-elles des sorties ou attentes évitables ?** Pas d’attente hors initialisation statique CLR.

- **Les événements sont-ils délivrés au bon moment et dans le bon ordre ?** Aucun événement.

- **La taille d’un bloc est-elle artificiellement confondue avec un quantum indivisible ?** Pas de quantum.

### Bloc 14 — Synchronisation et propriété

- **Chaque état mutable appartient-il à la bonne instance ?** Table calculée partagée ; RAM et registres restent par instance.

- **Les puces restent-elles sur le thread machine dans le mode retenu ?** La fabrique ne choisit aucun thread.

- **Y a-t-il des verrous, opérations atomiques ou attentes inutiles sur des données exclusivement locales ?** Pas de verrou explicite ; publication statique assurée par le runtime.

- **Des ressources sont-elles acquises et libérées à répétition sans changement de propriétaire ?** Une allocation conservée pour la durée du type.

- **Les échanges entre threads ont-ils une publication et une consommation clairement définies ?** Aucun remplissage après publication.

### Bloc 15 — Dépendances et possibilités de traitement groupé

- **Quelles opérations dépendent réellement du résultat précédent ?** Chaque résultat dépend uniquement de la paire ancien/nouveau et du mode.

- **Quelles opérations indépendantes sont inutilement sérialisées ?** Pas d’intérêt identifié à paralléliser cette initialisation unique.

- **Peut-on regrouper ou vectoriser certains calculs sans changer leurs résultats ?** Le pré-calcul garde les branches hors du traitement des pixels ; pas de nouvelle vectorisation.

- **Peut-on différer une publication jusqu’à sa consommation effective ?** Publication après remplissage complet.

- **Les changements préservent-ils les arrondis, saturations, débordements et effets matériels ?** Nibbles transparents conservés indépendamment ; mode conservation renvoie l’ancien byte.

### Bloc 16 — Contrats des helpers et du dynarec

- **Les lectures, écritures et effets déclarés correspondent-ils au traitement réel ?** Lecture pure d’une traduction par les consommateurs.

- **Des effets trop larges détruisent-ils inutilement les valeurs conservées ?** Aucune métadonnée dynarec.

- **Les continuations et sorties reprennent-elles au bon endroit, sans refaire un effet déjà appliqué ?** Pas de continuation.

- **Les changements de contexte provoquent-ils des sorties nécessaires ou artificielles ?** Pas de changement de contexte.

- **Des replis interprétés subsistent-ils pour compenser une limite logicielle évitable ?** Pas de repli interprété.

### Bloc 17 — Cycle de vie et ressources

- **Initialisation, reset, restauration et arrêt rétablissent-ils des états cohérents ?** Initialize/reset/restauration réutilisent cette table stable.

- **Les abonnements, handles, mappings et buffers sont-ils libérés exactement une fois ?** Mémoire gérée statique, aucun handle externe.

- **Des caches sont-ils vidés alors que leur contenu reste valide ?** La table n’est pas vidée.

- **Un reset partiel détruit-il inutilement des ressources coûteuses ?** Aucune reconstruction au reset.

- **Une ancienne référence peut-elle survivre à une reconfiguration ?** Aucune référence à une instance ou RAM mémorisée dans la table.

### Bloc 18 — Erreurs et diagnostics

- **Les exceptions sont-elles utilisées comme contrôle de flux fréquent ?** Pas d’exception comme contrôle de flux.

- **Les erreurs sont-elles avalées, transformées en succès ou masquées par un repli ?** Pas de catch ou repli.

- **Les journaux construisent-ils des chaînes ou parcourent-ils des données dans le chemin courant ?** Pas de journal.

- **Les contrôles identiques sont-ils répétés à plusieurs couches sans changement intermédiaire ?** Masques d’index appliqués chez les consommateurs.

- **Les validations nécessaires sont-elles placées au bon niveau ?** Les entrées couvrent tout l’espace d’index utilisé.

### Bloc 19 — Cohérence après réorganisation

- **Tous les appelants, namespaces, références et projets suivent-ils les déplacements ?** Chemin réel Tables/Mce.Pixel.Priority.Table.cs ; consommateurs inchangés.

- **Les anciens chemins et doublons sont-ils effectivement retirés ?** Ancien Services/Tables retiré.

- **Les contrats publics restent-ils cohérents et limités au nécessaire ?** Table privée, aucune API ajoutée.

- **La documentation décrit-elle le fonctionnement conservé ?** Formules inchangées ; test existant de table complète identifié et non exécuté. Aucun gain chiffré annoncé.

## Fichier : Tables/Mce.Stamp.Cell.Table.cs

### Bloc 1 — Responsabilité et emplacement

- **Le fichier représente-t-il une responsabilité clairement définie ?** Oui : construire les indices de cellules après transformation d’un stamp.

- **Appartient-il à la machine, à une puce, à un module intégré ou à un service commun ?** À MCE.

- **Contient-il des comportements propres à d’autres machines qui devraient être séparés ?** Aucune particularité de machine.

- **Respecte-t-il les API publiques et le sens des dépendances ?** Table privée consommée par RenderLine.

### Bloc 2 — Utilité réelle

- **Le fichier et ses méthodes sont-ils effectivement utilisés ?** RenderLine sélectionne chaque cellule de stamp avec cette table.

- **Existe-t-il une ancienne implémentation, un chemin abandonné ou une fonctionnalité dupliquée ?** Une seule table partagée.

- **Certains paramètres, champs, résultats ou calculs ne servent-ils plus ?** Bits de transformation, taille du stamp et coordonnées déterminent chaque entrée.

- **Les variantes et conditions de compilation ont-elles encore un consommateur ?** Aucune condition de compilation.

### Bloc 3 — Découpage et nommage

- **Le nom décrit-il précisément le contenu ?** Stamp.Cell.Table décrit le contenu.

- **Les méthodes regroupées travaillent-elles sur la même responsabilité ?** Table et fabrique restent ensemble.

- **Certains fichiers fragmentent-ils artificiellement une seule opération ?** Pas de fragmentation supplémentaire.

- **Les namespaces, noms de types et visibilité correspondent-ils à leur propriétaire ?** Champ et fabrique privés statiques de Mce.

- **Les fichiers sont-ils rangés dans les dossiers correspondant à leur responsabilité ?** Tables.

- **Les textes et valeurs en brut sont-ils isolés dans des ressources ou des constantes ?** Bits de taille/transformation et masques/shifts déplacés dans Graphics.Constants.

- **Les traductions sont-elles existantes pour tous les textes visibles par l’utilisateur ainsi que pour les messages d’erreur et de log ?** Aucun texte visible.

### Bloc 4 — Parcours complet des appels

- **Qui appelle cette méthode, combien de fois et pour quelle quantité de travail ?** Construction unique ; consultation lors du calcul de l’adresse de chaque cellule de stamp rendue.

- **Traverse-t-on des wrappers, interfaces, delegates ou conversions successifs sans nécessité ?** Indexation directe, sans callback.

- **Une opération est-elle envoyée au mauvais composant, puis reroutée ?** Aucun reroutage.

- **Plusieurs chemins réalisent-ils la même opération différemment ?** Les tailles utilisent le même algorithme avec un masque 1 ou 3.

- **Les callbacks provoquent-ils des retours ou des appels réentrants inattendus ?** Aucun callback dans la fabrique.

### Bloc 5 — Méthodes et traitements

- **Les préconditions et effets sont-ils clairement identifiables ?** Produit 256 indices de cellules pour les combinaisons de taille, transformation et coordonnées.

- **Plusieurs méthodes ne font-elles que transmettre les mêmes arguments ?** Pas de wrapper.

- **Peut-on fusionner un enchaînement toujours exécuté ensemble ?** Retournement, demi-tour et quart de tour restent successifs dans une fabrique.

- **À l’inverse, un traitement fréquent embarque-t-il des cas rares qui devraient être isolés ?** Branches de transformation exécutées seulement à l’initialisation.

- **Les valeurs retournées évitent-elles de refaire une recherche ou un calcul ?** Le tableau retourné devient le stockage final.

### Bloc 6 — Boucles et progression

- **Chaque boucle produit-elle une progression utile ?** Chaque itération remplit l’entrée suivante.

- **Recommence-t-elle un parcours déjà effectué ?** Une passe.

- **Contient-elle des recherches imbriquées, scans complets ou recalculs évitables ?** Aucune recherche imbriquée.

- **Les bornes, sorties, reprises et compteurs sont-ils corrects ?** i dans 0..255 ; résultat 0..3 ou 0..15 selon la taille.

- **Une liste est-elle reparcourue pour retrouver une information déjà disponible ?** Aucune liste.

### Bloc 7 — Fréquence et regroupement du travail

- **Le traitement est-il exécuté par instruction, accès mémoire, échantillon, ligne ou image ?** Construction unique ; consultation par cellule rendue.

- **Cette granularité est-elle nécessaire ?** Évite les transformations de coordonnées dans le chemin courant.

- **Peut-on préparer une fois puis traiter plusieurs éléments ?** Toutes les combinaisons sont préparées.

- **Les initialisations, acquisitions et validations stables peuvent-elles vivre pendant tout le lot ?** Une allocation statique réutilisée.

- **Les frontières de lot préservent-elles les interactions matérielles attendues ?** Calcul pur sans effet matériel.

### Bloc 8 — Calculs et états redondants

- **Recalcule-t-on une valeur dont les entrées n’ont pas changé ?** Les transformations ne sont pas recalculées par pixel.

- **Relit-on plusieurs fois les mêmes registres, propriétés ou configurations ?** Coordonnées extraites une fois par entrée.

- **Maintient-on plusieurs copies d’une information sans nécessité ?** Table partagée sans état invité partagé.

- **Les recalculs et notifications sont-ils déclenchés uniquement par les changements pertinents ?** Aucune notification.

- **Les états dérivés sont-ils invalidés précisément ?** Données constantes, pas d’invalidation.

### Bloc 9 — Accès mémoire et bus

- **La RAM ordinaire emprunte-t-elle un chemin direct approprié ?** Le consommateur ajoute l’index de cellule à l’adresse de stamp en RAM.

- **Les accès aux registres matériels conservent-ils leurs effets ?** Pas d’effet de registre dans la fabrique.

- **Les traductions d’adresse, masques, miroirs, alignements et tailles sont-ils corrects ?** Clé sur huit bits ; masques 1/3 bornent les coordonnées aux cellules du stamp.

- **Les lectures ou écritures sont-elles répétées, fractionnées ou converties inutilement ?** Pas de lecture RAM pendant la construction.

- **Les transferts contigus peuvent-ils utiliser les opérations par blocs existantes ?** Chaque entrée exprime une permutation, pas un transfert contigu.

### Bloc 10 — Copies, conversions et allocations

- **Existe-t-il des copies de buffers ou d’état évitables ?** Une allocation byte[256].

- **Les conversions de types, formats ou boutismes sont-elles répétées ?** Cast final en byte.

- **Des tableaux, listes, delegates ou objets sont-ils créés dans les chemins fréquents ?** Aucune allocation pendant le rendu.

- **Les capacités et buffers sont-ils réutilisés correctement ?** Table réutilisée.

- **Un résultat peut-il être écrit directement dans sa destination finale ?** Résultat écrit dans son entrée finale.

### Bloc 11 — Caches et réutilisation

- **Les clés représentent-elles toutes les conditions nécessaires, sans variations artificielles ?** Clé : taille, transformation et coordonnées de cellule.

- **Recherche-t-on les données ou traductions existantes avant de les reconstruire ?** Réutilisation directe.

- **Des entrées identiques ou des régions recouvrantes dupliquent-elles le stockage ?** Pas de table par instance.

- **Les invalidations sont-elles trop larges ou trop fréquentes ?** Aucune invalidation.

- **Les évictions provoquent-elles un cycle de reconstruction du travail encore utile ?** Pas d’éviction.

- **Les index correspondent-ils aux éléments réellement disponibles ?** 256 entrées correspondant au domaine d’index du consommateur.

### Bloc 12 — Files, FIFO et saturation

- **Capacités, occupation, producteurs et consommateurs sont-ils cohérents ?** Aucune FIFO.

- **Une saturation entraîne-t-elle une perte silencieuse, un écrasement ou une boucle ?** Pas de saturation.

- **Les données consommées sont-elles retirées exactement une fois ?** Aucune consommation destructive.

- **Les données en attente conservent-elles leur ordre et leur durée de vie ?** Données privées accessibles après initialisation statique.

- **Les traitements reprennent-ils correctement après saturation, annulation ou interruption ?** Pas de reprise différée.

### Bloc 13 — Temps émulé et ordonnancement

- **Les cycles sont-ils comptés une seule fois, sans oubli ni double débit ?** Aucun cycle émulé modifié.

- **Les reliquats et dépassements sont-ils conservés correctement ?** Sans reliquat.

- **Recalcule-t-on inutilement les prochaines échéances ?** Aucune échéance.

- **Des barrières logicielles imposent-elles des sorties ou attentes évitables ?** Pas d’attente hors initialisation statique CLR.

- **Les événements sont-ils délivrés au bon moment et dans le bon ordre ?** Aucun événement.

- **La taille d’un bloc est-elle artificiellement confondue avec un quantum indivisible ?** Pas de quantum.

### Bloc 14 — Synchronisation et propriété

- **Chaque état mutable appartient-il à la bonne instance ?** Table calculée partagée ; RAM et registres restent par instance.

- **Les puces restent-elles sur le thread machine dans le mode retenu ?** La fabrique ne choisit aucun thread.

- **Y a-t-il des verrous, opérations atomiques ou attentes inutiles sur des données exclusivement locales ?** Pas de verrou explicite ; publication statique assurée par le runtime.

- **Des ressources sont-elles acquises et libérées à répétition sans changement de propriétaire ?** Une allocation conservée pour la durée du type.

- **Les échanges entre threads ont-ils une publication et une consommation clairement définies ?** Aucun remplissage après publication.

### Bloc 15 — Dépendances et possibilités de traitement groupé

- **Quelles opérations dépendent réellement du résultat précédent ?** Les transformations s’appliquent dans leur ordre initial aux coordonnées de l’entrée.

- **Quelles opérations indépendantes sont inutilement sérialisées ?** Chaque entrée indépendante ; pas de worker utile pour 256 éléments.

- **Peut-on regrouper ou vectoriser certains calculs sans changer leurs résultats ?** Pré-calcul déjà hors rendu ; aucun SIMD ajouté.

- **Peut-on différer une publication jusqu’à sa consommation effective ?** Publication statique après remplissage.

- **Les changements préservent-ils les arrondis, saturations, débordements et effets matériels ?** Même XOR, échange et linéarisation row + col × (mask + 1).

### Bloc 16 — Contrats des helpers et du dynarec

- **Les lectures, écritures et effets déclarés correspondent-ils au traitement réel ?** Lecture pure d’une traduction par les consommateurs.

- **Des effets trop larges détruisent-ils inutilement les valeurs conservées ?** Aucune métadonnée dynarec.

- **Les continuations et sorties reprennent-elles au bon endroit, sans refaire un effet déjà appliqué ?** Pas de continuation.

- **Les changements de contexte provoquent-ils des sorties nécessaires ou artificielles ?** Pas de changement de contexte.

- **Des replis interprétés subsistent-ils pour compenser une limite logicielle évitable ?** Pas de repli interprété.

### Bloc 17 — Cycle de vie et ressources

- **Initialisation, reset, restauration et arrêt rétablissent-ils des états cohérents ?** Initialize/reset/restauration réutilisent cette table stable.

- **Les abonnements, handles, mappings et buffers sont-ils libérés exactement une fois ?** Mémoire gérée statique, aucun handle externe.

- **Des caches sont-ils vidés alors que leur contenu reste valide ?** La table n’est pas vidée.

- **Un reset partiel détruit-il inutilement des ressources coûteuses ?** Aucune reconstruction au reset.

- **Une ancienne référence peut-elle survivre à une reconfiguration ?** Aucune référence à une instance ou RAM mémorisée dans la table.

### Bloc 18 — Erreurs et diagnostics

- **Les exceptions sont-elles utilisées comme contrôle de flux fréquent ?** Pas d’exception comme contrôle de flux.

- **Les erreurs sont-elles avalées, transformées en succès ou masquées par un repli ?** Pas de catch ou repli.

- **Les journaux construisent-ils des chaînes ou parcourent-ils des données dans le chemin courant ?** Pas de journal.

- **Les contrôles identiques sont-ils répétés à plusieurs couches sans changement intermédiaire ?** Masques d’index appliqués chez les consommateurs.

- **Les validations nécessaires sont-elles placées au bon niveau ?** Les entrées couvrent tout l’espace d’index utilisé.

### Bloc 19 — Cohérence après réorganisation

- **Tous les appelants, namespaces, références et projets suivent-ils les déplacements ?** Chemin réel Tables/Mce.Stamp.Cell.Table.cs ; RenderLine conserve son accès.

- **Les anciens chemins et doublons sont-ils effectivement retirés ?** Ancien Services/Tables retiré.

- **Les contrats publics restent-ils cohérents et limités au nécessaire ?** Table privée ; aucune API nouvelle.

- **La documentation décrit-elle le fonctionnement conservé ?** Nommage des constantes uniquement ; test existant de table complète identifié et non exécuté.

## Fichier : Tables/Mce.Stamp.Pixel.Table.cs

### Bloc 1 — Responsabilité et emplacement

- **Le fichier représente-t-il une responsabilité clairement définie ?** Oui : construire les indices de pixels transformés à l’intérieur d’une cellule de stamp.

- **Appartient-il à la machine, à une puce, à un module intégré ou à un service commun ?** À MCE.

- **Contient-il des comportements propres à d’autres machines qui devraient être séparés ?** Aucune particularité de machine.

- **Respecte-t-il les API publiques et le sens des dépendances ?** Table privée consommée par RenderLine.

### Bloc 2 — Utilité réelle

- **Le fichier et ses méthodes sont-ils effectivement utilisés ?** RenderLine consulte StampPixelTable pour l’adresse du pixel dans la cellule.

- **Existe-t-il une ancienne implémentation, un chemin abandonné ou une fonctionnalité dupliquée ?** Une seule table partagée.

- **Certains paramètres, champs, résultats ou calculs ne servent-ils plus ?** Transformation et coordonnées du pixel déterminent l’entrée ; la taille du stamp est traitée par StampCellTable.

- **Les variantes et conditions de compilation ont-elles encore un consommateur ?** Aucune condition de compilation.

### Bloc 3 — Découpage et nommage

- **Le nom décrit-il précisément le contenu ?** Stamp.Pixel.Table décrit le contenu.

- **Les méthodes regroupées travaillent-elles sur la même responsabilité ?** Table et fabrique restent ensemble.

- **Certains fichiers fragmentent-ils artificiellement une seule opération ?** Pas de fragmentation supplémentaire.

- **Les namespaces, noms de types et visibilité correspondent-ils à leur propriétaire ?** Champ et fabrique privés statiques de Mce.

- **Les fichiers sont-ils rangés dans les dossiers correspondant à leur responsabilité ?** Tables.

- **Les textes et valeurs en brut sont-ils isolés dans des ressources ou des constantes ?** Dimensions, masques, shifts et bits de transformation nommés dans Graphics.Constants.

- **Les traductions sont-elles existantes pour tous les textes visibles par l’utilisateur ainsi que pour les messages d’erreur et de log ?** Aucun texte visible.

### Bloc 4 — Parcours complet des appels

- **Qui appelle cette méthode, combien de fois et pour quelle quantité de travail ?** Construction unique ; consultation pour chaque pixel de stamp rendu.

- **Traverse-t-on des wrappers, interfaces, delegates ou conversions successifs sans nécessité ?** Indexation directe, sans callback.

- **Une opération est-elle envoyée au mauvais composant, puis reroutée ?** Aucun reroutage.

- **Plusieurs chemins réalisent-ils la même opération différemment ?** Les transformations emploient le même ordre que la table de cellules, mais un domaine 8 × 8 et une linéarisation pixel distincts.

- **Les callbacks provoquent-ils des retours ou des appels réentrants inattendus ?** Aucun callback dans la fabrique.

### Bloc 5 — Méthodes et traitements

- **Les préconditions et effets sont-ils clairement identifiables ?** Produit 512 indices : huit transformations × 64 positions de pixel.

- **Plusieurs méthodes ne font-elles que transmettre les mêmes arguments ?** Pas de wrapper.

- **Peut-on fusionner un enchaînement toujours exécuté ensemble ?** Retournement, demi-tour et quart de tour restent successifs dans une fabrique.

- **À l’inverse, un traitement fréquent embarque-t-il des cas rares qui devraient être isolés ?** Branches de transformation exécutées seulement à l’initialisation.

- **Les valeurs retournées évitent-elles de refaire une recherche ou un calcul ?** Le tableau retourné devient le stockage final.

### Bloc 6 — Boucles et progression

- **Chaque boucle produit-elle une progression utile ?** Chaque itération remplit l’entrée suivante.

- **Recommence-t-elle un parcours déjà effectué ?** Une passe.

- **Contient-elle des recherches imbriquées, scans complets ou recalculs évitables ?** Aucune recherche imbriquée.

- **Les bornes, sorties, reprises et compteurs sont-ils corrects ?** i dans 0..511 ; coordonnées 0..7 ; résultat 0..63.

- **Une liste est-elle reparcourue pour retrouver une information déjà disponible ?** Aucune liste.

### Bloc 7 — Fréquence et regroupement du travail

- **Le traitement est-il exécuté par instruction, accès mémoire, échantillon, ligne ou image ?** Construction unique ; consultation par pixel rendu.

- **Cette granularité est-elle nécessaire ?** Évite les transformations de coordonnées dans le chemin courant.

- **Peut-on préparer une fois puis traiter plusieurs éléments ?** Toutes les combinaisons sont préparées.

- **Les initialisations, acquisitions et validations stables peuvent-elles vivre pendant tout le lot ?** Une allocation statique réutilisée.

- **Les frontières de lot préservent-elles les interactions matérielles attendues ?** Calcul pur sans effet matériel.

### Bloc 8 — Calculs et états redondants

- **Recalcule-t-on une valeur dont les entrées n’ont pas changé ?** Les transformations ne sont pas recalculées pendant le rendu.

- **Relit-on plusieurs fois les mêmes registres, propriétés ou configurations ?** Coordonnées extraites une fois par entrée.

- **Maintient-on plusieurs copies d’une information sans nécessité ?** Table partagée sans état invité partagé.

- **Les recalculs et notifications sont-ils déclenchés uniquement par les changements pertinents ?** Aucune notification.

- **Les états dérivés sont-ils invalidés précisément ?** Données constantes, pas d’invalidation.

### Bloc 9 — Accès mémoire et bus

- **La RAM ordinaire emprunte-t-elle un chemin direct approprié ?** Le consommateur ajoute l’index de pixel à l’adresse de la cellule en RAM.

- **Les accès aux registres matériels conservent-ils leurs effets ?** Pas d’effet de registre dans la fabrique.

- **Les traductions d’adresse, masques, miroirs, alignements et tailles sont-ils corrects ?** Clé sur neuf bits ; coordonnées masquées sur trois bits.

- **Les lectures ou écritures sont-elles répétées, fractionnées ou converties inutilement ?** Pas de lecture RAM pendant la construction.

- **Les transferts contigus peuvent-ils utiliser les opérations par blocs existantes ?** Chaque entrée exprime une permutation, pas un transfert contigu.

### Bloc 10 — Copies, conversions et allocations

- **Existe-t-il des copies de buffers ou d’état évitables ?** Une allocation byte[512].

- **Les conversions de types, formats ou boutismes sont-elles répétées ?** Cast final en byte.

- **Des tableaux, listes, delegates ou objets sont-ils créés dans les chemins fréquents ?** Aucune allocation pendant le rendu.

- **Les capacités et buffers sont-ils réutilisés correctement ?** Table réutilisée.

- **Un résultat peut-il être écrit directement dans sa destination finale ?** Résultat écrit dans son entrée finale.

### Bloc 11 — Caches et réutilisation

- **Les clés représentent-elles toutes les conditions nécessaires, sans variations artificielles ?** Clé : huit transformations et coordonnées 8 × 8.

- **Recherche-t-on les données ou traductions existantes avant de les reconstruire ?** Réutilisation directe.

- **Des entrées identiques ou des régions recouvrantes dupliquent-elles le stockage ?** Pas de table par instance.

- **Les invalidations sont-elles trop larges ou trop fréquentes ?** Aucune invalidation.

- **Les évictions provoquent-elles un cycle de reconstruction du travail encore utile ?** Pas d’éviction.

- **Les index correspondent-ils aux éléments réellement disponibles ?** 512 entrées correspondant au domaine d’index du consommateur.

### Bloc 12 — Files, FIFO et saturation

- **Capacités, occupation, producteurs et consommateurs sont-ils cohérents ?** Aucune FIFO.

- **Une saturation entraîne-t-elle une perte silencieuse, un écrasement ou une boucle ?** Pas de saturation.

- **Les données consommées sont-elles retirées exactement une fois ?** Aucune consommation destructive.

- **Les données en attente conservent-elles leur ordre et leur durée de vie ?** Données privées accessibles après initialisation statique.

- **Les traitements reprennent-ils correctement après saturation, annulation ou interruption ?** Pas de reprise différée.

### Bloc 13 — Temps émulé et ordonnancement

- **Les cycles sont-ils comptés une seule fois, sans oubli ni double débit ?** Aucun cycle émulé modifié.

- **Les reliquats et dépassements sont-ils conservés correctement ?** Sans reliquat.

- **Recalcule-t-on inutilement les prochaines échéances ?** Aucune échéance.

- **Des barrières logicielles imposent-elles des sorties ou attentes évitables ?** Pas d’attente hors initialisation statique CLR.

- **Les événements sont-ils délivrés au bon moment et dans le bon ordre ?** Aucun événement.

- **La taille d’un bloc est-elle artificiellement confondue avec un quantum indivisible ?** Pas de quantum.

### Bloc 14 — Synchronisation et propriété

- **Chaque état mutable appartient-il à la bonne instance ?** Table calculée partagée ; RAM et registres restent par instance.

- **Les puces restent-elles sur le thread machine dans le mode retenu ?** La fabrique ne choisit aucun thread.

- **Y a-t-il des verrous, opérations atomiques ou attentes inutiles sur des données exclusivement locales ?** Pas de verrou explicite ; publication statique assurée par le runtime.

- **Des ressources sont-elles acquises et libérées à répétition sans changement de propriétaire ?** Une allocation conservée pour la durée du type.

- **Les échanges entre threads ont-ils une publication et une consommation clairement définies ?** Aucun remplissage après publication.

### Bloc 15 — Dépendances et possibilités de traitement groupé

- **Quelles opérations dépendent réellement du résultat précédent ?** Retournement, demi-tour et quart de tour restent dans leur ordre initial.

- **Quelles opérations indépendantes sont inutilement sérialisées ?** Chaque entrée indépendante ; pas de worker utile pour 512 éléments.

- **Peut-on regrouper ou vectoriser certains calculs sans changer leurs résultats ?** Pré-calcul déjà hors rendu ; aucun SIMD ajouté.

- **Peut-on différer une publication jusqu’à sa consommation effective ?** Publication statique après remplissage.

- **Les changements préservent-ils les arrondis, saturations, débordements et effets matériels ?** Même XOR, échange et linéarisation col + row × 8 ; aucun calcul d’image ajouté.

### Bloc 16 — Contrats des helpers et du dynarec

- **Les lectures, écritures et effets déclarés correspondent-ils au traitement réel ?** Lecture pure d’une traduction par les consommateurs.

- **Des effets trop larges détruisent-ils inutilement les valeurs conservées ?** Aucune métadonnée dynarec.

- **Les continuations et sorties reprennent-elles au bon endroit, sans refaire un effet déjà appliqué ?** Pas de continuation.

- **Les changements de contexte provoquent-ils des sorties nécessaires ou artificielles ?** Pas de changement de contexte.

- **Des replis interprétés subsistent-ils pour compenser une limite logicielle évitable ?** Pas de repli interprété.

### Bloc 17 — Cycle de vie et ressources

- **Initialisation, reset, restauration et arrêt rétablissent-ils des états cohérents ?** Initialize/reset/restauration réutilisent cette table stable.

- **Les abonnements, handles, mappings et buffers sont-ils libérés exactement une fois ?** Mémoire gérée statique, aucun handle externe.

- **Des caches sont-ils vidés alors que leur contenu reste valide ?** La table n’est pas vidée.

- **Un reset partiel détruit-il inutilement des ressources coûteuses ?** Aucune reconstruction au reset.

- **Une ancienne référence peut-elle survivre à une reconfiguration ?** Aucune référence à une instance ou RAM mémorisée dans la table.

### Bloc 18 — Erreurs et diagnostics

- **Les exceptions sont-elles utilisées comme contrôle de flux fréquent ?** Pas d’exception comme contrôle de flux.

- **Les erreurs sont-elles avalées, transformées en succès ou masquées par un repli ?** Pas de catch ou repli.

- **Les journaux construisent-ils des chaînes ou parcourent-ils des données dans le chemin courant ?** Pas de journal.

- **Les contrôles identiques sont-ils répétés à plusieurs couches sans changement intermédiaire ?** Masques d’index appliqués chez les consommateurs.

- **Les validations nécessaires sont-elles placées au bon niveau ?** Les entrées couvrent tout l’espace d’index utilisé.

### Bloc 19 — Cohérence après réorganisation

- **Tous les appelants, namespaces, références et projets suivent-ils les déplacements ?** Chemin réel Tables/Mce.Stamp.Pixel.Table.cs ; RenderLine conserve son accès.

- **Les anciens chemins et doublons sont-ils effectivement retirés ?** Ancien Services/Tables retiré.

- **Les contrats publics restent-ils cohérents et limités au nécessaire ?** Table privée ; aucune API nouvelle.

- **La documentation décrit-elle le fonctionnement conservé ?** Nommage des constantes uniquement ; test existant de table complète identifié et non exécuté.

## Fichier : Services/Timers/Mce.Stopwatch.cs

### Bloc 1 — Responsabilité et emplacement

- **Le fichier représente-t-il une responsabilité clairement définie ?** Oui : ramener le stopwatch dans le repère temporel de la nouvelle trame.

- **Appartient-il à la machine, à une puce, à un module intégré ou à un service commun ?** À MCE.

- **Contient-il des comportements propres à d’autres machines qui devraient être séparés ?** Le choix du moment de rebasage reste dans Scd.scd_end_frame, sans politique machine dans la puce.

- **Respecte-t-il les API publiques et le sens des dépendances ?** API Mce sans dépendance de machine.

### Bloc 2 — Utilité réelle

- **Le fichier et ses méthodes sont-ils effectivement utilisés ?** Scd.scd_end_frame appelle RebaseStopwatch.

- **Existe-t-il une ancienne implémentation, un chemin abandonné ou une fonctionnalité dupliquée ?** Pas de seconde implémentation MCE.

- **Certains paramètres, champs, résultats ou calculs ne servent-ils plus ?** cycles, ticks, registre et origine sont tous nécessaires.

- **Les variantes et conditions de compilation ont-elles encore un consommateur ?** Aucune condition de compilation.

### Bloc 3 — Découpage et nommage

- **Le nom décrit-il précisément le contenu ?** Stopwatch décrit le compteur concerné ; RebaseStopwatch indique l’opération.

- **Les méthodes regroupées travaillent-elles sur la même responsabilité ?** Une seule opération de rebasage.

- **Certains fichiers fragmentent-ils artificiellement une seule opération ?** Pas de wrapper artificiel.

- **Les namespaces, noms de types et visibilité correspondent-ils à leur propriétaire ?** Méthode publique de Mce.

- **Les fichiers sont-ils rangés dans les dossiers correspondant à leur responsabilité ?** Services/Timers.

- **Les textes et valeurs en brut sont-ils isolés dans des ressources ou des constantes ?** Index StopwatchRegister et constantes de période/masque employés.

- **Les traductions sont-elles existantes pour tous les textes visibles par l’utilisateur ainsi que pour les messages d’erreur et de log ?** Aucun texte visible.

### Bloc 4 — Parcours complet des appels

- **Qui appelle cette méthode, combien de fois et pour quelle quantité de travail ?** Une fois en fin de trame par Scd ; les ports lisent le compteur entre ces rebasages.

- **Traverse-t-on des wrappers, interfaces, delegates ou conversions successifs sans nécessité ?** Appel direct de la machine.

- **Une opération est-elle envoyée au mauvais composant, puis reroutée ?** Aucun reroutage.

- **Plusieurs chemins réalisent-ils la même opération différemment ?** Les ports de lecture calculent la valeur courante ; cette méthode accumule les ticks avant changement de repère.

- **Les callbacks provoquent-ils des retours ou des appels réentrants inattendus ?** Aucun callback.

### Bloc 5 — Méthodes et traitements

- **Les préconditions et effets sont-ils clairement identifiables ?** cycles représente l’origine de la trame suivante dans le repère courant.

- **Plusieurs méthodes ne font-elles que transmettre les mêmes arguments ?** Pas de wrapper.

- **Peut-on fusionner un enchaînement toujours exécuté ensemble ?** Accumulation et rebasage doivent rester ensemble.

- **À l’inverse, un traitement fréquent embarque-t-il des cas rares qui devraient être isolés ?** Pas de cas rare.

- **Les valeurs retournées évitent-elles de refaire une recherche ou un calcul ?** Méthode void ; état final mis à jour directement.

### Bloc 6 — Boucles et progression

- **Chaque boucle produit-elle une progression utile ?** Pas de boucle.

- **Recommence-t-elle un parcours déjà effectué ?** Pas de scan.

- **Contient-elle des recherches imbriquées, scans complets ou recalculs évitables ?** Une seule division.

- **Les bornes, sorties, reprises et compteurs sont-ils corrects ?** Calcul uint du delta conservé ; résultat compteur masqué sur 12 bits.

- **Une liste est-elle reparcourue pour retrouver une information déjà disponible ?** Aucune liste.

### Bloc 7 — Fréquence et regroupement du travail

- **Le traitement est-il exécuté par instruction, accès mémoire, échantillon, ligne ou image ?** Une fois par fin de trame.

- **Cette granularité est-elle nécessaire ?** Oui, le compteur reste calculable à la demande entre deux trames.

- **Peut-on préparer une fois puis traiter plusieurs éléments ?** Le rebasage regroupe les ticks entiers écoulés.

- **Les initialisations, acquisitions et validations stables peuvent-elles vivre pendant tout le lot ?** Constantes stables ; origine lue au moment de l’appel.

- **Les frontières de lot préservent-elles les interactions matérielles attendues ?** La machine rebase ensuite SubCycles et les autres périphériques.

### Bloc 8 — Calculs et états redondants

- **Recalcule-t-on une valeur dont les entrées n’ont pas changé ?** ticks calculé une fois.

- **Relit-on plusieurs fois les mêmes registres, propriétés ou configurations ?** Origine lue pour le delta puis modifiée ; pas de relecture de configuration.

- **Maintient-on plusieurs copies d’une information sans nécessité ?** Le registre conserve les ticks entiers ; Stopwatch conserve leur phase, deux informations distinctes.

- **Les recalculs et notifications sont-ils déclenchés uniquement par les changements pertinents ?** Aucune notification.

- **Les états dérivés sont-ils invalidés précisément ?** Pas de cache dérivé.

### Bloc 9 — Accès mémoire et bus

- **La RAM ordinaire emprunte-t-elle un chemin direct approprié ?** Pas de RAM ordinaire parcourue.

- **Les accès aux registres matériels conservent-ils leurs effets ?** Écriture interne du registre stopwatch sans callback périphérique.

- **Les traductions d’adresse, masques, miroirs, alignements et tailles sont-ils corrects ?** Compteur modulo 4096 ; delta uint et casts explicites conservés.

- **Les lectures ou écritures sont-elles répétées, fractionnées ou converties inutilement ?** Pas de transfert ou conversion répétée.

- **Les transferts contigus peuvent-ils utiliser les opérations par blocs existantes ?** Aucun transfert par blocs.

### Bloc 10 — Copies, conversions et allocations

- **Existe-t-il des copies de buffers ou d’état évitables ?** Aucune copie de buffer.

- **Les conversions de types, formats ou boutismes sont-elles répétées ?** Casts imbriqués retirés ; frontières uint/int/ushort conservées.

- **Des tableaux, listes, delegates ou objets sont-ils créés dans les chemins fréquents ?** Aucune allocation.

- **Les capacités et buffers sont-ils réutilisés correctement ?** État existant réutilisé.

- **Un résultat peut-il être écrit directement dans sa destination finale ?** Registre et origine écrits directement.

### Bloc 11 — Caches et réutilisation

- **Les clés représentent-elles toutes les conditions nécessaires, sans variations artificielles ?** Aucun cache.

- **Recherche-t-on les données ou traductions existantes avant de les reconstruire ?** Pas de reconstruction.

- **Des entrées identiques ou des régions recouvrantes dupliquent-elles le stockage ?** Pas de stockage dupliqué ajouté.

- **Les invalidations sont-elles trop larges ou trop fréquentes ?** Pas d’invalidation.

- **Les évictions provoquent-elles un cycle de reconstruction du travail encore utile ?** Pas d’éviction.

- **Les index correspondent-ils aux éléments réellement disponibles ?** Index constant du registre stopwatch.

### Bloc 12 — Files, FIFO et saturation

- **Capacités, occupation, producteurs et consommateurs sont-ils cohérents ?** Aucune FIFO.

- **Une saturation entraîne-t-elle une perte silencieuse, un écrasement ou une boucle ?** Pas de saturation : compteur matériel modulo 4096.

- **Les données consommées sont-elles retirées exactement une fois ?** Pas de consommation de donnée.

- **Les données en attente conservent-elles leur ordre et leur durée de vie ?** Pas de donnée en attente.

- **Les traitements reprennent-ils correctement après saturation, annulation ou interruption ?** Pas de reprise différée.

### Bloc 13 — Temps émulé et ordonnancement

- **Les cycles sont-ils comptés une seule fois, sans oubli ni double débit ?** Les ticks entiers sont ajoutés une fois, puis leur durée est retirée du delta d’origine.

- **Les reliquats et dépassements sont-ils conservés correctement ?** La phase résiduelle reste dans Stopwatch après soustraction de cycles.

- **Recalcule-t-on inutilement les prochaines échéances ?** Une division par rebasage, pas de calcul périodique ajouté.

- **Des barrières logicielles imposent-elles des sorties ou attentes évitables ?** Pas de barrière logicielle.

- **Les événements sont-ils délivrés au bon moment et dans le bon ordre ?** Aucun événement émis.

- **La taille d’un bloc est-elle artificiellement confondue avec un quantum indivisible ?** La trame est un changement de repère, pas un quantum CPU imposé par ce fichier.

### Bloc 14 — Synchronisation et propriété

- **Chaque état mutable appartient-il à la bonne instance ?** Registre et origine propres à l’instance.

- **Les puces restent-elles sur le thread machine dans le mode retenu ?** Thread fourni par la machine ; aucun worker créé.

- **Y a-t-il des verrous, opérations atomiques ou attentes inutiles sur des données exclusivement locales ?** Pas de verrou ou atomique.

- **Des ressources sont-elles acquises et libérées à répétition sans changement de propriétaire ?** Pas de ressource.

- **Les échanges entre threads ont-ils une publication et une consommation clairement définies ?** L’ordonnancement de fin de trame reste dans Scd.

### Bloc 15 — Dépendances et possibilités de traitement groupé

- **Quelles opérations dépendent réellement du résultat précédent ?** L’accumulation et la nouvelle origine utilisent le même nombre de ticks.

- **Quelles opérations indépendantes sont inutilement sérialisées ?** Pas d’opération indépendante à paralléliser.

- **Peut-on regrouper ou vectoriser certains calculs sans changer leurs résultats ?** La division remplace déjà un comptage tick par tick.

- **Peut-on différer une publication jusqu’à sa consommation effective ?** Les mises à jour doivent précéder la nouvelle trame.

- **Les changements préservent-ils les arrondis, saturations, débordements et effets matériels ?** Arithmétique unchecked et différence uint inchangées.

### Bloc 16 — Contrats des helpers et du dynarec

- **Les lectures, écritures et effets déclarés correspondent-ils au traitement réel ?** Écriture du registre stopwatch et de son origine uniquement.

- **Des effets trop larges détruisent-ils inutilement les valeurs conservées ?** Pas d’effet dynarec modifié.

- **Les continuations et sorties reprennent-elles au bon endroit, sans refaire un effet déjà appliqué ?** Pas de continuation.

- **Les changements de contexte provoquent-ils des sorties nécessaires ou artificielles ?** Pas de sortie de contexte ajoutée.

- **Des replis interprétés subsistent-ils pour compenser une limite logicielle évitable ?** Pas de repli interprété.

### Bloc 17 — Cycle de vie et ressources

- **Initialisation, reset, restauration et arrêt rétablissent-ils des états cohérents ?** Reset/restore fournissent le registre et l’origine ; le rebasage conserve leur relation.

- **Les abonnements, handles, mappings et buffers sont-ils libérés exactement une fois ?** Aucune ressource externe.

- **Des caches sont-ils vidés alors que leur contenu reste valide ?** Pas de cache vidé.

- **Un reset partiel détruit-il inutilement des ressources coûteuses ?** Aucun reset déclenché.

- **Une ancienne référence peut-elle survivre à une reconfiguration ?** Aucune référence mémorisée.

### Bloc 18 — Erreurs et diagnostics

- **Les exceptions sont-elles utilisées comme contrôle de flux fréquent ?** Aucune exception fréquente.

- **Les erreurs sont-elles avalées, transformées en succès ou masquées par un repli ?** Pas de catch ou repli.

- **Les journaux construisent-ils des chaînes ou parcourent-ils des données dans le chemin courant ?** Pas de journal.

- **Les contrôles identiques sont-ils répétés à plusieurs couches sans changement intermédiaire ?** Aucun contrôle redondant ajouté.

- **Les validations nécessaires sont-elles placées au bon niveau ?** Le temps est fourni par la machine ; période fixe non nulle.

### Bloc 19 — Cohérence après réorganisation

- **Tous les appelants, namespaces, références et projets suivent-ils les déplacements ?** Appelant et signature inchangés.

- **Les anciens chemins et doublons sont-ils effectivement retirés ?** Ancien corps cast-heavy remplacé, pas de méthode parallèle.

- **Les contrats publics restent-ils cohérents et limités au nécessaire ?** API inchangée.

- **La documentation décrit-elle le fonctionnement conservé ?** Delta uint, compteur 12 bits et phase conservés. Test existant de frontière identifié, non exécuté.

## Fichier : Services/Timers/Mce.Timer.Advance.cs

### Bloc 1 — Responsabilité et emplacement

- **Le fichier représente-t-il une responsabilité clairement définie ?** Oui : avancer le timer et publier son interruption à l’échéance.

- **Appartient-il à la machine, à une puce, à un module intégré ou à un service commun ?** À MCE.

- **Contient-il des comportements propres à d’autres machines qui devraient être séparés ?** La taille du pas est choisie par Scd, pas par ce fichier.

- **Respecte-t-il les API publiques et le sens des dépendances ?** Appel UpdateSubIrq via le contrat matériel.

### Bloc 2 — Utilité réelle

- **Le fichier et ses méthodes sont-ils effectivement utilisés ?** Scd.scd_update appelle AdvanceTimer après chaque pas.

- **Existe-t-il une ancienne implémentation, un chemin abandonné ou une fonctionnalité dupliquée ?** Une seule implémentation du timer MCE.

- **Certains paramètres, champs, résultats ou calculs ne servent-ils plus ?** elapsedCycles est le pas effectivement exécuté ; Timer garde le restant.

- **Les variantes et conditions de compilation ont-elles encore un consommateur ?** Aucune condition de compilation.

### Bloc 3 — Découpage et nommage

- **Le nom décrit-il précisément le contenu ?** Timer.Advance décrit l’opération.

- **Les méthodes regroupées travaillent-elles sur la même responsabilité ?** Débit, rechargement et interruption d’un seul timer.

- **Certains fichiers fragmentent-ils artificiellement une seule opération ?** Ces trois effets restent ensemble.

- **Les namespaces, noms de types et visibilité correspondent-ils à leur propriétaire ?** Méthode publique Mce.

- **Les fichiers sont-ils rangés dans les dossiers correspondant à leur responsabilité ?** Services/Timers.

- **Les textes et valeurs en brut sont-ils isolés dans des ressources ou des constantes ?** Index TimerRegister/InterruptMaskRegister, TimerInterruptMask et InterruptPriorityShift nommés.

- **Les traductions sont-elles existantes pour tous les textes visibles par l’utilisateur ainsi que pour les messages d’erreur et de log ?** Aucun texte visible.

### Bloc 4 — Parcours complet des appels

- **Qui appelle cette méthode, combien de fois et pour quelle quantité de travail ?** Scd.scd_update appelle une fois après chaque segment limité par les échéances timer/CDC.

- **Traverse-t-on des wrappers, interfaces, delegates ou conversions successifs sans nécessité ?** Un seul callback IRQ lors d’une échéance autorisée.

- **Une opération est-elle envoyée au mauvais composant, puis reroutée ?** Aucun reroutage.

- **Plusieurs chemins réalisent-ils la même opération différemment ?** Le port d’écriture programme Timer ; ce fichier le fait avancer.

- **Les callbacks provoquent-ils des retours ou des appels réentrants inattendus ?** Le callback IRQ suit l’écriture de PendingInterrupts ; aucune opération ensuite ne dépend d’un snapshot périmé.

### Bloc 5 — Méthodes et traitements

- **Les préconditions et effets sont-ils clairement identifiables ?** Timer zéro désactive l’avance ; valeur non nulle débitée ; échéance à zéro ou négative recharge et peut demander IRQ.

- **Plusieurs méthodes ne font-elles que transmettre les mêmes arguments ?** Pas de wrapper.

- **Peut-on fusionner un enchaînement toujours exécuté ensemble ?** Débit et publication restent une seule opération.

- **À l’inverse, un traitement fréquent embarque-t-il des cas rares qui devraient être isolés ?** Pas de cas rare coûteux séparé.

- **Les valeurs retournées évitent-elles de refaire une recherche ou un calcul ?** Méthode void ; état et IRQ publiés directement.

### Bloc 6 — Boucles et progression

- **Chaque boucle produit-elle une progression utile ?** Pas de boucle.

- **Recommence-t-elle un parcours déjà effectué ?** Pas de scan.

- **Contient-elle des recherches imbriquées, scans complets ou recalculs évitables ?** Pas de recherche.

- **Les bornes, sorties, reprises et compteurs sont-ils corrects ?** Un rechargement par appel conservé : Scd limite le pas à Timer positif avant l’exécution.

- **Une liste est-elle reparcourue pour retrouver une information déjà disponible ?** Aucune liste.

### Bloc 7 — Fréquence et regroupement du travail

- **Le traitement est-il exécuté par instruction, accès mémoire, échantillon, ligne ou image ?** À chaque segment d’exécution secondaire fourni par Scd.

- **Cette granularité est-elle nécessaire ?** Oui : le scheduler s’arrête aux échéances observables.

- **Peut-on préparer une fois puis traiter plusieurs éléments ?** Le débit porte déjà sur tout le segment, pas cycle par cycle.

- **Les initialisations, acquisitions et validations stables peuvent-elles vivre pendant tout le lot ?** Période constante ; registre de recharge lu seulement à l’échéance.

- **Les frontières de lot préservent-elles les interactions matérielles attendues ?** La limite timer est appliquée avant exécution ; AdvanceTimer publie ensuite l’événement.

### Bloc 8 — Calculs et états redondants

- **Recalcule-t-on une valeur dont les entrées n’ont pas changé ?** Pas de calcul de période tant que l’échéance n’est pas atteinte.

- **Relit-on plusieurs fois les mêmes registres, propriétés ou configurations ?** Masque IRQ relu pour publication après modification du pending, comme auparavant.

- **Maintient-on plusieurs copies d’une information sans nécessité ?** Timer stocke le restant ; registre stocke la recharge, deux rôles distincts.

- **Les recalculs et notifications sont-ils déclenchés uniquement par les changements pertinents ?** Callback IRQ uniquement à l’échéance si le masque l’autorise.

- **Les états dérivés sont-ils invalidés précisément ?** Aucune invalidation de cache.

### Bloc 9 — Accès mémoire et bus

- **La RAM ordinaire emprunte-t-elle un chemin direct approprié ?** Aucun parcours de RAM.

- **Les accès aux registres matériels conservent-ils leurs effets ?** Effets de timer et masque d’interruption conservés.

- **Les traductions d’adresse, masques, miroirs, alignements et tailles sont-ils corrects ?** Index constants des deux registres ; masque timer bit 3 et priorité décalée de 1.

- **Les lectures ou écritures sont-elles répétées, fractionnées ou converties inutilement ?** Pas de lecture ou écriture de bus répétée ajoutée.

- **Les transferts contigus peuvent-ils utiliser les opérations par blocs existantes ?** Pas de transfert par blocs.

### Bloc 10 — Copies, conversions et allocations

- **Existe-t-il des copies de buffers ou d’état évitables ?** Aucune copie.

- **Les conversions de types, formats ou boutismes sont-elles répétées ?** Casts imbriqués supprimés ; conversion uint à la frontière IRQ conservée.

- **Des tableaux, listes, delegates ou objets sont-ils créés dans les chemins fréquents ?** Aucune allocation.

- **Les capacités et buffers sont-ils réutilisés correctement ?** État existant réutilisé.

- **Un résultat peut-il être écrit directement dans sa destination finale ?** Timer et PendingInterrupts écrits directement.

### Bloc 11 — Caches et réutilisation

- **Les clés représentent-elles toutes les conditions nécessaires, sans variations artificielles ?** Aucun cache.

- **Recherche-t-on les données ou traductions existantes avant de les reconstruire ?** Pas de reconstruction.

- **Des entrées identiques ou des régions recouvrantes dupliquent-elles le stockage ?** Pas de stockage dupliqué ajouté.

- **Les invalidations sont-elles trop larges ou trop fréquentes ?** Aucune invalidation.

- **Les évictions provoquent-elles un cycle de reconstruction du travail encore utile ?** Pas d’éviction.

- **Les index correspondent-ils aux éléments réellement disponibles ?** Index constants.

### Bloc 12 — Files, FIFO et saturation

- **Capacités, occupation, producteurs et consommateurs sont-ils cohérents ?** Aucune FIFO.

- **Une saturation entraîne-t-elle une perte silencieuse, un écrasement ou une boucle ?** Interruption pending représentée par un bit, sans file d’événements nouvelle.

- **Les données consommées sont-elles retirées exactement une fois ?** Un seul débit et un seul rechargement par appel.

- **Les données en attente conservent-elles leur ordre et leur durée de vie ?** Le pending reste jusqu’à acquittement.

- **Les traitements reprennent-ils correctement après saturation, annulation ou interruption ?** Aucune attente de saturation.

### Bloc 13 — Temps émulé et ordonnancement

- **Les cycles sont-ils comptés une seule fois, sans oubli ni double débit ?** elapsedCycles est soustrait une fois.

- **Les reliquats et dépassements sont-ils conservés correctement ?** Le dépassement éventuel est conservé par addition de la période au restant négatif.

- **Recalcule-t-on inutilement les prochaines échéances ?** La période n’est calculée qu’au rechargement.

- **Des barrières logicielles imposent-elles des sorties ou attentes évitables ?** Pas de barrière logicielle ajoutée.

- **Les événements sont-ils délivrés au bon moment et dans le bon ordre ?** Rechargement puis pending puis UpdateSubIrq ; masque désactivé conserve le comportement initial sans publication.

- **La taille d’un bloc est-elle artificiellement confondue avec un quantum indivisible ?** Le segment est fourni par Scd ; pas de quantum imposé ici.

### Bloc 14 — Synchronisation et propriété

- **Chaque état mutable appartient-il à la bonne instance ?** Timer, registres et pending propres à Mce.

- **Les puces restent-elles sur le thread machine dans le mode retenu ?** Aucun thread choisi ou créé.

- **Y a-t-il des verrous, opérations atomiques ou attentes inutiles sur des données exclusivement locales ?** Pas de verrou ou atomique.

- **Des ressources sont-elles acquises et libérées à répétition sans changement de propriétaire ?** Aucune ressource acquise.

- **Les échanges entre threads ont-ils une publication et une consommation clairement définies ?** Le scheduler machine assure le propriétaire d’exécution.

### Bloc 15 — Dépendances et possibilités de traitement groupé

- **Quelles opérations dépendent réellement du résultat précédent ?** L’échéance dépend du débit ; la publication dépend du masque et du pending mis à jour.

- **Quelles opérations indépendantes sont inutilement sérialisées ?** Pas de calcul indépendant utile à paralléliser.

- **Peut-on regrouper ou vectoriser certains calculs sans changer leurs résultats ?** Débit par segment déjà groupé ; pas de SIMD utile.

- **Peut-on différer une publication jusqu’à sa consommation effective ?** L’IRQ doit être visible à la frontière d’échéance.

- **Les changements préservent-ils les arrondis, saturations, débordements et effets matériels ?** Arithmétique int unchecked et rechargement unique conservés.

### Bloc 16 — Contrats des helpers et du dynarec

- **Les lectures, écritures et effets déclarés correspondent-ils au traitement réel ?** Écrit Timer et éventuellement PendingInterrupts, puis publie l’IRQ.

- **Des effets trop larges détruisent-ils inutilement les valeurs conservées ?** Aucune déclaration dynarec modifiée.

- **Les continuations et sorties reprennent-elles au bon endroit, sans refaire un effet déjà appliqué ?** Pas de continuation ni de rejeu.

- **Les changements de contexte provoquent-ils des sorties nécessaires ou artificielles ?** Aucune sortie de contexte ajoutée.

- **Des replis interprétés subsistent-ils pour compenser une limite logicielle évitable ?** Pas de repli interprété.

### Bloc 17 — Cycle de vie et ressources

- **Initialisation, reset, restauration et arrêt rétablissent-ils des états cohérents ?** Timer et pending initialisés/restaurés ailleurs dans Mce ; aucune ressource parallèle.

- **Les abonnements, handles, mappings et buffers sont-ils libérés exactement une fois ?** Aucun handle.

- **Des caches sont-ils vidés alors que leur contenu reste valide ?** Pas de cache vidé.

- **Un reset partiel détruit-il inutilement des ressources coûteuses ?** Aucun reset déclenché.

- **Une ancienne référence peut-elle survivre à une reconfiguration ?** Aucune référence mémorisée.

### Bloc 18 — Erreurs et diagnostics

- **Les exceptions sont-elles utilisées comme contrôle de flux fréquent ?** Aucune exception de contrôle de flux.

- **Les erreurs sont-elles avalées, transformées en succès ou masquées par un repli ?** Pas de catch ou repli.

- **Les journaux construisent-ils des chaînes ou parcourent-ils des données dans le chemin courant ?** Pas de journal.

- **Les contrôles identiques sont-ils répétés à plusieurs couches sans changement intermédiaire ?** Aucun contrôle redondant ajouté.

- **Les validations nécessaires sont-elles placées au bon niveau ?** Le scheduler borne le pas ; le port garde le comportement existant pour ses données.

### Bloc 19 — Cohérence après réorganisation

- **Tous les appelants, namespaces, références et projets suivent-ils les déplacements ?** Appelant et signature inchangés.

- **Les anciens chemins et doublons sont-ils effectivement retirés ?** Ancien corps cast-heavy remplacé, pas de chemin parallèle.

- **Les contrats publics restent-ils cohérents et limités au nécessaire ?** API inchangée.

- **La documentation décrit-elle le fonctionnement conservé ?** Pas borné par Scd, reliquat et ordre IRQ documentés ; test existant de frontière lu et non exécuté.

## Bilan de la revue MCE

Les 49 fichiers C# présents dans MCE ont chacun leurs 19 blocs et 96 questions. Les titres avec une flèche indiquent les renommages ; les fichiers absorbés ou supprimés ont leur note de retrait. Les routes concernées ont été examinées dans SegaEmu et les doubles de tests ont suivi les contrats ; GenesisPlusGXCS reste inchangé.

Les écritures secondaires partagent leurs transitions mémoire, CDC, timer et IRQ tout en conservant les différences de largeur. Le formatage du fader selon le montage appartient maintenant à Scd ; MCE transmet la commande brute par WriteDriveFader(uint). Les tables restent privées et partagées, les contextes graphiques conservent 28 octets et les timers conservent le repère et les échéances fournis par la machine.

Contrôle documentaire : 49 fichiers couverts, aucun bloc/question manquant dans ces sections. Recherche des anciens contrats SetDriveFader et IMceBus.HardwareType : aucune référence restante dans src/tests. Contrôle de diff ciblé sans erreur d’espacement. Aucun build, test ou benchmark exécuté ; aucun gain de vitesse mesuré ou résultat fonctionnel d’exécution revendiqué.
