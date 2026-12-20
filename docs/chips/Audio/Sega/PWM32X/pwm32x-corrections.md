# PWM32X — découpage et corrections vérifiées

- [x] 1. Découpage structurel sans changement fonctionnel.
  - [x] Modifier `src/RetroMediaLab.Chips/Audio/Sega/PWM32X/Pwm32X.cs` pour conserver état, constructeur et reset ; créer les partial Registers, Fifo, Timing, Interrupts et Audio avec les méthodes existantes déplacées sans changement ; reformater Context.cs sans changer ses octets.
- [x] 2. Comparaison des références.
  - [x] Inscrire ici les références PicoDrive, ares et manuel Sega, leurs comportements et les divergences confirmées avant correction.
- [x] 3. Registres et amplitudes.
  - [x] Inscrire les modifications exactes des fichiers Registers/Audio et du raccordement Mega32X confirmées par les références, puis les appliquer.
- [x] 4. FIFO.
  - [x] Inscrire et appliquer uniquement les changements confirmés par les sources ; documenter les cas non établis.
- [x] 5. IRQ, DMA et scheduler.
  - [x] Inscrire les modifications exactes confirmées des échéances et notifications PWM/Mega32X, puis les appliquer sans temporisation inventée.
- [x] 6. Sauvegardes.
  - [x] Modifier Pwm32X.Context.cs pour valider l’état sans changer le format binaire existant ; inscrire ses invariants ici.
- [x] 7. Optimisation après profilage.
  - [x] Inscrire les coûts disponibles et les seules optimisations démontrées ; ne pas créer un dynarec PWM ou optimiser sans profil.
- [x] 8. Validation.
  - [x] Modifier les tests PWM/32X existants pour couvrir les comportements corrigés, les sauvegardes et la reprise PCM ; inscrire les résultats et les limites des comparatifs SH-2.

## Références et décisions avant corrections

- [Manuel Sega, sections 3.2 et 3.4](https://consolemods.org/wiki/images/e/e9/32X_Hardware_Manual_1994_Sega_text.pdf) : TM/RTP réservés aux écritures SH-2 ; largeur encodée par valeur moins un sur douze bits, FIFO trois échantillons, maintien à vide, arrêt au cycle 1. Horloge SH-2 = horloge maître × 3/7.
- [PicoDrive pwm.c](https://github.com/irixxxx/picodrive/blob/master/pico/32x/pwm.c) : conversion de l’entrée à l’écriture, remplacement de la plus ancienne donnée à saturation, protection contre la réentrance DMA ; statut mono lu depuis la droite.
- [ares m32x.hpp](https://github.com/ares-emulator/ares/blob/master/ares/md/m32x/m32x.hpp) : FIFO pleine remplace également la plus ancienne donnée.
- [ares io-internal.cpp](https://github.com/ares-emulator/ares/blob/master/ares/md/m32x/io-internal.cpp) et [io-external.cpp](https://github.com/ares-emulator/ares/blob/master/ares/md/m32x/io-external.cpp) : TM/RTP protégés côté 68000 ; statut mono combiné comme RML, bit 4 conservé. Ces deux derniers points divergent de PicoDrive/du tableau du manuel : pas de modification aveugle.
- [ares pwm.cpp](https://github.com/ares-emulator/ares/blob/master/ares/md/m32x/pwm.cpp) : IRQ/DREQ déclenchés au terme du compteur, sortie nulle pour un canal coupé ; compteur piloté par son horloge propre.

Étape 3 : modifier Pwm32X.Fifo.cs pour stocker `(value - 1) & 4095` ; modifier Pwm32X.Registers.cs pour publier zéro immédiatement quand les canaux sont coupés ; modifier Mega32X.Registers.cs pour limiter le masque de contrôle 68000 aux bits 0–3. Conserver le bit 4 en attente de preuve matérielle.
Étape 4 : modifier Push dans Pwm32X.Fifo.cs pour avancer la tête lorsque pleine avant l’écriture ; ne pas changer le statut mono car les deux sources divergent.
Étape 5 : avancer l’échéance avant les notifications et protéger Update contre sa réentrance ; exposer NextEventTick dans Timing et limiter les tranches du scheduler Mega32X à cette échéance. Ne pas inventer une autre fréquence. L’écriture Cycle et le lien DREQ/acquittement doivent rester explicitement distingués des points prouvés.

### Précisions du point 5 avant application

La lecture de [ares SH7604 DMA](https://github.com/ares-emulator/ares/blob/master/ares/component/processor/sh2/sh7604/dma.cpp) confirme un DREQ maintenu, pas effacé par l’acquittement PWM. Ajouter `_dmaRequest` au PWM, le positionner à l’échéance RTP et l’effacer seulement à la coupure de RTP/reset ; Acknowledge ne change que l’IRQ. Réserver l’octet 76 du contexte existant : 0 = ancien contexte (état DREQ dérivé historiquement), 0x80/0x81 = nouvel état indépendant. La taille et les offsets existants restent identiques.

Le contrat ISh2Bus expose déjà NextEventCycle et AdvanceCycles. Modifier `Chips/Controllers/Hitachi/SH7095/Sh7095.cs` pour inclure l’échéance du bus externe et transmettre son avancement (méthodes par défaut sans effet pour les autres bus). Modifier `Mega32X.Bus.cs` pour exposer l’échéance PWM dans le domaine des cycles SH-2 et synchroniser l’autre SH-2 avant la publication PWM. Modifier `Mega32X.Scheduling.cs` pour borner les tranches à l’échéance. Conserver la phase en tiers d’horloge maître : aucune division entière prématurée du facteur 3/7. La publication utilise le minimum des deux horloges SH-2 afin de ne pas livrer une IRQ à un processeur encore dans le passé.

Point 6 : valider masque F9F (bit 4 conservé), cycle/échantillons/FIFO 12 bits, indices 0–2, compteurs 0–3, périodes 0–15, sorties int16, booléens canoniques et échéance dans le domaine représentable des horloges uint. Ne pas imposer un ordre temporel plus strict aux anciennes sauvegardes. Refuser avant toute mutation. Taille 96 et signature historique conservées.

Point 7 : aucun profil PWM exploitable trouvé dans les artifacts/relevés existants. Aucune nouvelle approximation ou transformation d’arrondi introduite pour accélérer. Les conversions et le rééchantillonneur restent inchangés ; aucune promesse de gain de FPS.

Validation à ajouter : Mega32XChipTests — encodage 0/1/4095, remplacement FIFO, arrêt immédiat, relecture canonique du contexte, rejet des champs invalides avant mutation, DREQ conservé après acquittement IRQ, callback réentrant sans double consommation. Mega32XIntegrationTests — protection TM/RTP via le bus 68000, IRQ/DREQ avec SH-2 interprété/compilé/natif et même budget ; échéance propagée dans le CpuBus commun. La comparaison de performances sur jeu exige une scène de référence existante : ne pas inventer des FPS à partir de tests synthétiques.

Validation complémentaire nécessaire : modifier le test d’intégration pour partir du tick réel après Board.Load, qui a déjà avancé l’horloge 68000 (le zéro n’est pas son origine). Programmer le DMA1 SH-2 vers le registre mono et vérifier les trois mots transférés et le remplissage effectif des FIFO. Modifier Timing/Bus pour transmettre les tiers d’horloge sans arrondir en clocks entiers avant Update ; sinon l’événement SH-2 de cycle 100 correspondant à 233⅓ clocks maître serait retardé d’un cycle SH-2 lors d’une écriture PWM en cours de tranche.

Validation finale : étendre le test existant MachineStateIncludesThe32XAndRejectsCorruptionBeforeMutation aux trois modes SH-2 avec le PWM actif, vérifier le PCM de la reprise ainsi que le contexte intégral (donc cycles CPU). Réutiliser la ROM en mémoire existante et le finally de la fixture ; aucun fichier de ROM ni outil temporaire. Ajouter au relevé les résultats ciblés, puis construire l’application Debug et tous les modules.

- [x] Construire avec `scripts/local-building.cmd --building=debug --modules=A` puis inscrire ici le résultat et vérifier exe/modules.

Validation : l’assertion de reprise PCM de la machine complète révèle 736 échantillons avant chargement contre 735 après, dans les trois modes SH-2. SoundUnit.Context ne sauvegarde ni la phase de son rééchantillonneur ni les tampons des sorties mélangées. Le test reste actif et son exigence inchangée. Une autorisation d’étendre le contexte audio commun avec compatibilité de lecture a été demandée ; aucune extension de format n’est effectuée en attendant.

Action de raccordement restante : modifier `Mega32X.Bus.cs/AdvanceCycles` pour ne synchroniser l’autre processeur qu’à une échéance PWM atteinte ; lorsque le PWM est arrêté ou que l’échéance est future, le nouveau raccordement ne doit pas introduire de synchronisation absente auparavant.

Tests finaux PWM à ajouter dans Mega32XChipTests : vérifier l’IRQ à 700 tiers de clock (pas à 699) et la lecture d’un contexte historique sans marqueur DREQ ; conserver les cas précédents.

## Résultats intermédiaires avant extension audio

- 77 tests puces PWM/SH-2/SH7095 réussis dans `artifacts/pwm32x-chips-tests.log`.
- 3 tests de transfert DMA, échéance SH-2 et acquittement IRQ indépendants réussis dans `artifacts/pwm32x-deadline-final.log` (interpréteur, blocs compilés et natif x64).
- La campagne d’intégration comprenant la reprise PCM a 22 réussites / 3 échecs : exclusivement l’exigence ajoutée de reprise PCM exacte, 736 → 735 échantillons, inchangée dans le test. Le défaut du contexte audio commun est décrit ci-dessus et aucune correction hors périmètre n’a été appliquée sans réponse.
- Aucun gain de FPS annoncé ; aucun profil ou scène 32X de référence disponible dans les artifacts inspectés. Les tests synthétiques ne sont pas un benchmark de jeu.
- Le build complet est différé jusqu’à la décision sur la sauvegarde audio afin de ne pas reconstruire deux fois tous les modules.

Les heuristiques PicoDrive d’intervalle IRQ adaptatif ne sont pas reprises. Le statut mono et le bit 4 restent inchangés. Le réamorçage du cycle à son écriture reste également inchangé faute de référence temporelle suffisamment établie.

## Extension autorisée : sauvegarde audio commune

L’utilisateur autorise la correction globale sans complexifier la lecture des anciens états. Les algorithmes de rééchantillonnage restent inchangés.

- [x] 9. Sérialisation commune complète.
  - [x] Créer `Chips/Audio/Common/Resampling/BandLimitedBuffer.Context.cs` : format signé avec capacité, facteur, phase, intégrateurs et tableaux gauche/droite complets ; validation préalable ; Save/Load/CanLoad publics sans duplication du calcul audio.
- [x] 10. Raccordement de l’état audio SegaEmu.
  - [x] Créer `SegaEmu/Audio/Sound.Unit.Output.Context.cs` et modifier `Sound.Unit.Context.cs` pour sérialiser le buffer principal et chaque buffer mélangé via leur propriétaire SoundUnit, les amplitudes FM précédentes, les échantillons FM intermédiaires, compteurs et historique passe-bas.
  - [x] Modifier `SegaEmu/State/SegaBoard.State.cs` et `Machines/Pico/PicoMachine.cs` : signature 5 pour le nouveau format complet, rejet clair des anciennes signatures ; conserver les critères de validation.
  - [x] Modifier les restaurations PWM et Pico ADPCM pour ne pas réinjecter l’amplitude dans un buffer restauré ; vérifier les autres consommateurs et l’ordre de restauration PSG/PCM/CD/YX5200.
- [x] 11. Validation et compilation.
  - [x] Ajouter les tests du buffer commun (reprise exacte, mélange, phase fractionnaire, rejet sans mutation) ; étendre les tests machine existants aux utilisateurs concernés et aux trois modes SH-2 ; conserver l’assertion PCM précédemment en échec.
  - [x] Inscrire les résultats ciblés et construire Debug avec tous les modules ; vérifier l’exécutable et les modules.

Inventaire : SN76489, RF5C164, CDD, YX5200, PWM32X et Pico ADPCM empruntent leurs sorties à SegaBoard/SoundUnit ; les quatre sorties possibles (principale, PCM CD, CDDA, cartouche) sont couvertes. Le PSG applique historiquement un delta dans LoadContext : le chargement du buffer propriétaire vient après et l’écrase, sans modifier l’API PSG. RF5C164/CDD/YX5200 ne réinjectent pas de delta dans LoadContext. PWM/Pico ne réinjectent plus. GenesisPlusGXCS utilise son propre BlipBuffer distinct, pas BandLimitedBuffer : aucun remplacement algorithmique de ce moteur ajouté à ce lot.

Tests autorisés du nouveau format : créer `Chips.Tests/SegaEmu/BandLimitedBufferContextTests.cs` avec reprise fractionnaire, intégrateurs et queues non vides, mélange de plusieurs buffers, et refus atomique des données invalides. Modifier `LocalEmulationTests/.../PicoIntegrationTests.cs` pour attendre la signature 5 et le rejet sans mutation de l’ancien format, selon la décision explicite de ne pas conserver la rétrocompatibilité. Étendre le test de machines existant pour comparer les échantillons PCM et leur nombre après restauration (mêmes exigences pour Mega Drive, Master System/Game Gear, Pico, Mega-CD).

Validation demandée des sources actives : créer `LocalEmulationTests/.../AudioStateSourceTests.cs` pour PSG, FM, PCM/CDDA Mega-CD et ADPCM Pico, avec programmes/BIOS/disque synthétiques en mémoire, quatre sauvegardes/restaurations successives et PCM strictement identique. Étendre également le cas PWM aux restaurations répétées. Tous les propriétaires de cores sont détruits dans finally.
Ordre de restauration : modifier Sound.Unit.Context.cs pour permettre le chargement différé de ses buffers ; modifier SegaBoard.State.cs pour restaurer ces derniers après tous les contextes matériels, cartouches et psg_config, en dernière opération avant la reprise. La méthode directe SoundUnit.LoadContext continue de restaurer ses buffers pour les utilisateurs autonomes.

Le premier passage ADPCM comparait aussi l’état VDP après une sauvegarde prise directement au reset, alors que les autres sources avaient deux trames de chauffe. Aligner la préparation du scénario ADPCM sur la même chauffe avant injection du flux : l’exigence PCM et la comparaison de l’état complet restent inchangées ; aucune correction vidéo hors périmètre.

## Résultats de l’extension audio

- 89 tests puces réussis : `artifacts/audio-state-chips-tests.log`.
- 113 tests machine réussis : `artifacts/audio-state-machine-tests.log`.
- Les cinq scénarios de sources actives exécutent quatre sauvegardes/restaurations successives : PSG, FM, PCM Mega-CD, CDDA avec disque synthétique en mémoire, ADPCM Pico. À chaque passage : même nombre de trames audio, même PCM int16 échantillon par échantillon, même contexte complet après la trame.
- Le scénario PWM fait également quatre reprises, dans les trois modes SH-2 ; les IRQ/DREQ et transferts DMA restent couverts. L’échec initial 736 → 735 n’est plus présent.
- Les tests ne créent aucun fichier de ROM/BIOS/disque et libèrent les machines dans finally. Pas de nouveau lecteur ou changement d’algorithme audio.
- Les nouveaux savestates SegaEmu portent la signature 5 ; les anciennes signatures sont rejetées avant mutation. Tous les états du buffer sont centralisés dans BandLimitedBuffer, les puces ne sauvegardent pas le buffer qu’elles empruntent.
- La restauration des buffers propriétaires est désormais la dernière action de SegaBoard.LoadState, après tous les resets, restaurations matérielles et réglages PSG. Aucune réinjection ensuite.

Compilation Debug complète réussie (code 0), exécutable et 24 modules vérifiés : `artifacts/pwm32x-audio-state-debug-build.log`. Le chantier reste limité à PWM32X et à l’extension audio explicitement autorisée.

Validation finale : `scripts/local-building.cmd --building=debug --modules=A`
réussi. Exécutable : `build/Debug/Retro Media Lab/retromedialab.exe`.
Chaque entryAssembly des 24 manifests source est présente dans Modules.
Les algorithmes et coefficients de BandLimitedBuffer.cs/Tables.cs n’ont pas
été modifiés. Le plan Dreamcast n’a pas été modifié. Aucun benchmark de jeu
ou gain de FPS n’est revendiqué par cette correction de fidélité.
