# Sauvegardes d'état Acorn

Revue du 28 décembre 2026. Les sauvegardes utilisateur utilisent le format commun `.rmlstate` du SDK, avec signature `RMLSTATE`, version 1 et vérification d'intégrité. Aucun déplacement de fichiers utilisateur ni migration n'est ajouté.

## Parcours RML

L'application appelle `IEmulationSavedStates` sur la session Acorn. `Machine.SaveStateAsync/LoadStateAsync` exécute la commande sur le propriétaire du cœur et passe par le service de fichiers du SDK. `EmulatorCore.SupportsSaveStates` consulte `IAcornMachine.StateType` ; le cœur conserve aussi les séquences et tampons de présentation. Les commandes rapides et nommées existantes utilisent cette disponibilité.

L'A3000 ARM2 et ARM3 publie désormais son état complet : CPU, RAM et mapping MEMC, IOC, VIDC, clavier, CMOS, lecteur WD177x, phases d'horloge et DMA, latches, filtre et tampon audio. La série 6551 et le contrôleur ST506 possèdent leurs propres contextes, incluant leurs opérations en cours. Les médias montés restent empruntés ; leurs identités et géométries doivent correspondre. Les fichiers de médias externes ne sont pas incorporés ni restaurés par cet instantané.

La validation précède la mutation de la carte. Elle vérifie la version, le firmware, les fréquences, les périphériques, les médias et les contextes de chaque composant. La restauration ne rejoue ni reset ni écriture de registre ni front artificiel.

## Vérifications réalisées

- 16 tests ciblés en DebugOptimized : reprise des images, du PCM et de l'état complet ; ARM2 et ARM3 à travers `EmulatorCore.SaveState/LoadState`, en interpréteur et dynarec ; données invalides et configurations incompatibles ; transmission série et lecture HDD en cours.
- Un test temporaire supplémentaire a écrit puis relu un vrai fichier `.rmlstate` via le SDK avec les types du module Acorn, restauré le cœur, puis vérifié le rejet d'un contenu corrompu. Le test et son fichier ont été supprimés après réussite.
- Le banc Elite A3000 conserve une scène native dans `artifacts/Tests_Machines/Acorn/Acorn A3000/States/A3000.Elite.Scene.context`. Ce cache interne du banc est distinct des fichiers utilisateur `.rmlstate`. Sa reprise après 12 trames donne exactement le même contexte complet. Son rechargement depuis le fichier retrouve la capture initiale, SHA-256 BMP `B27F4FBEED3531A6BCE23CB8DE1375923885207EC70DD1ACB508417BCC26F966`.
- Les commandes de l'application ont été suivies dans le code ; aucun essai manuel de l'interface ni build complet de l'application n'a été exécuté pour cette vérification.

## Machines complétées

Les contextes manquants sont raccordés à `IAcornMachine` et au parcours RML existant. Les formats internes des nouveaux contextes commencent à la version 1 ; le contexte BBC commun passe à la version 3 pour ses extensions Compact, Master 512 et Winchester. Le conteneur utilisateur `.rmlstate` reste à la version 1.

| Machines ou configurations | État constaté dans le code |
|---|---|
| A3000 ARM2 et ARM3 | Implémenté et contrôlé ci-dessus. |
| Archimedes ARM2 et ARM3 | Implémenté ; 8 reprises à travers le cœur RML, en interpréteur/dynarec, avec/sans ST506. |
| Acorn Atom et Electron | Implémenté ; 4 reprises Atom avec/sans interface disque, 2 reprises Electron, en interpréteur/dynarec. |
| Acorn System 1, 2, 3, 4 et 5, dont System 3 M6809 | Implémenté ; 24 reprises, en interpréteur/dynarec et avec/sans interface disque. Horloges, vidéo, cassette, afficheur et circuits du lecteur System 5 sont conservés. |
| BBC Master Compact et Master 512 | Implémenté ; 6 reprises. EEPROM/joystick du Compact ; Tube, 80186 et rafraîchissement du 512. Coprocesseur contrôlé en interpréteur/dynarec, en mono et sur worker. |
| BBC Micro A, B, B+, B+128 ; Master 128, ET, Turbo, Compact et 512 avec Winchester | Disponible ; 18 reprises des cartes en interpréteur/dynarec, plus 2 reprises d'une lecture physique Winchester en cours. Les AIC010/AIC250/AIC300, canaux, bus et curseurs sont conservés. |
| A3010, A3020 et A4000 | Contextes présents, carte ARM250 effectivement construite. Non retestés ici. |

La campagne finale ciblée a réussi **65 contrôles en DebugOptimized** : 64 contrôles permanents ci-dessus et un contrôle temporaire de fichier SDK. Les reprises comparent l'instantané complet immédiatement après restauration et après la trame suivante, incluant les images et le PCM conservés par le cœur. Le Winchester reprend après réception de la commande et après 128 octets transférés ; données restantes, statut et contexte final sont identiques.

Le contrôle de fichier a écrit un `.rmlstate` portant `RMLSTATE`, relu son en-tête et ses données, restauré le cœur, puis rejeté un octet corrompu. Son fichier, son test et le projet ciblé temporaire ont été supprimés. Les tests permanents restent sous `tests/RetroMediaLab.LocalEmulationTests/Emulation/Acorn`.

Les contrôles de cartes emploient des firmwares synthétiques ; ils valident la capture/restauration et sa continuité, pas tous les logiciels de chaque machine. Aucun essai manuel de l'interface ni nouveau build complet de l'application. Les médias externes doivent rester montés et compatibles ; leur contenu n'est pas rembobiné par le savestate.

## Références de code

- [Contrat des cartes Acorn](../../../../src/RetroMediaLab.Emulation.Acorn/Emulators/AcornEmu/Interfaces/IAcornMachine.cs).
- [État du cœur AcornEmu](../../../../src/RetroMediaLab.Emulation.Acorn/Emulators/AcornEmu/Services/Emulator.Core.State.cs).
- [Session et fichiers RML](../../../../src/RetroMediaLab.Emulation.Acorn/Common/Services/Machine.Lifecycle.cs).
- [Contexte A3000 ARM2](../../../../src/RetroMediaLab.Emulation.Acorn/Emulators/AcornEmu/Machines/A3000/Board/Services/A3000.Board.Context.cs) et [ARM3](../../../../src/RetroMediaLab.Emulation.Acorn/Emulators/AcornEmu/Machines/A3000/Board/Services/A3000.Arm3.Board.Context.cs).
