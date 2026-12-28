# Astra 6.3 — Refonte de l’exécution des machines, des puces et des moteurs

**Objectif.** Faire progresser chaque machine au bon rythme avec les mêmes entrées, les mêmes résultats utiles et le moins de travail hôte possible. Pour chaque unité programmable, obtenir un dynarec plus rapide que l’interpréteur sur une charge équivalente. Pour Saturn, rechercher le changement d’échelle demandé (×400) et publier le facteur obtenu avec sa référence précise. Un résultat inférieur ne clôt pas cet objectif.

**Décision de conception.** Repartir du comportement observable, indépendamment des interfaces actuelles. La carte décrit son montage et le moment où chaque effet devient visible. Une puce décrit ses entrées, ses sorties et ses transitions. Le moteur natif décrit comment exécuter des opérations, s’arrêter et reprendre. On reconstruit ces trois contrats ensemble. Une contrainte de l’implémentation actuelle d’un voisin ne définit jamais ce que l’autre doit faire.

**Règle par fichier.** Reconstituer d’abord les données indispensables, le calcul et les effets attendus. Confronter ensuite le résultat au fichier, à ses producteurs et à ses consommateurs. Remplacer les chemins incorrects, supprimer les intermédiaires sans effet et compléter les fonctions absentes. Une solution qui aboutit exactement au code existant garde ce code. Indiquer dans ce cas l’invariant qu’il respecte et le contrôle qui l’établit. Une absence de preuve impose de reprendre la conception. Elle ne constitue pas un résultat de mesure.

[Constats](#constats) · [Exécution commune](#execution) · [SegaEmu](#sega) · [AcornEmu](#acorn) · [Puces](#puces) · [Réalisation](#realisation) · [Références](#references) · [Bilan des 37 modèles](#couverture)

**Résultat sur les machines.** Le dynarec prend l’avantage sur la fenêtre Dreamcast de 600 trames à ratio identique, avec des images intermédiaires encore différentes. Sur Saturn, l’état de démarrage concorde entre moteurs et il manque 8,33 ms par trame au natif pour atteindre le temps de l’interpréteur. Sur SF‑7000, les six contrôles concordent, mais le dynarec reste derrière en Release. Les 37 modèles ont un [bilan par famille](#couverture). Les chiffres détaillent le niveau de contrôle obtenu pour chacun.

**Décision à tirer des références.** Réserver une entrée dans le moteur aux suites de travail qui peuvent réellement s’enchaîner. Résoudre une cible déjà compilée à travers un lien révocable. Faire produire par la puce le prochain état observable et la cause d’arrêt. Faire fixer par la carte l’échéance de l’échange. Les deux exemples mesurés expliquent pourquoi il faut traiter ces trois niveaux ensemble. Sur Dreamcast ×1, 218 107 558 retours dus au seul historique de temporisation tombent à 116 sans changer les cycles des opérations. Sur Saturn, même une boucle SH‑2 devenue deux fois plus rapide que son interprétation ne compense pas tous les échanges et accès de la trame.

## Périmètre et état de départ

Arbre de travail `40bec9730f` avec les modifications locales de la campagne Astra, au 28 décembre 2026. Le décompte porte sur les sources C# hors `bin` et `obj`. Il sert à vérifier la couverture des dossiers. Il ne représente ni un nombre de défauts ni un nombre de fichiers à modifier.

| Repère | Propriétaire | Sources | Lignes | Responsabilité à reconstruire |
|---|---|---:|---:|---|
| C | [RetroMediaLab.Chips](../src/RetroMediaLab.Chips) | 2 979 | 361 540 | Circuits, modules intégrés, contrats matériels et services génériques |
| S | [SegaEmu](../src/RetroMediaLab.Emulation.Sega/Emulators/SegaEmu) | 963 | 99 432 | Cartes Sega, raccordements et entrée/sortie de l’émulateur |
| A | [AcornEmu](../src/RetroMediaLab.Emulation.Acorn/Emulators/AcornEmu) | 566 | 42 869 | Cartes Acorn, périphériques et entrée/sortie de l’émulateur |
| Ensemble | Trois racines | 4 508 | 503 841 | Examiner tous les chemins, y compris les modules non sollicités par les jeux de référence |

Les chemins abrégés commencent par C, S ou A. Une ligne portant un dossier couvre tous ses fichiers et sous-dossiers. Les fichiers explicitement cités sont les points d’entrée de la lecture, puis de la correction. Les contrats du SDK et les services de médias sont suivis jusqu’à leur raccordement. Les cœurs tiers dont GenesisPlusGX restent hors du périmètre.

<a id="constats"></a>
## 1. Ce qui explique les écarts et ce qui reste à reconstruire

### 1.1 Interpréter les mesures sur Saturn

**NiGHTS PAL, Release x64.** La série historique, les contrôles à trames fixes et le débit à chaud ont trois usages distincts. Aucune division d’une colonne par une autre ne mesure une accélération entre protocoles.

| Série | Entrée et charge | Interpréteur | Dynarec | Ce qu’on peut en conclure |
|---|---|---:|---:|---|
| Refonte chip, `2b2cb4b93e` | Série FPS de référence | 1 300 trames en 30,008 s, 43,322 FPS | 11 en 32,755 s, 0,336 FPS | La scène initiale diffère déjà de l’ancienne référence. Point de départ historique à reproduire. |
| `Opcode`, `961FCEF6C96B` | Rejeu de 2 731 trames, 10 s de chauffe, 30 s dont 10 sous EventPipe, compteurs actifs | 1 277 en 30,020 s, 42,54 FPS | 122 en 30,199 s, 4,04 FPS | Même protocole de débit, fenêtres de jeu de longueurs différentes. |
| `Batch`, `7158E25DCEB1` | Même protocole avec enchaînement natif | Pas de nouvelle mesure interpréteur | 483 en 30,006 s, 16,10 FPS | ×3,98 entre les deux séries dynarec instrumentées. L’interpréteur de référence reste devant. |
| `Poll`, `6D46C5EA18DE` | Même protocole avec lecture directe, suites de calculs et attentes bornées | 4 116 en 30,005 s, **137,18 FPS** | 843 en 30,043 s, **28,06 FPS** | Rapport observé D/I de 0,205. Le dynarec reste en retrait. |
| `Links`, `F43E9D1D085F` | Même protocole à chaud, liaisons et sortie vidéo par groupes de pixels | 4 229 en 30,008 s, **140,93 FPS** | 1 440 en 30,025 s, **47,96 FPS** | Le natif demande 2,94 fois le temps de l’interpréteur. Voir 8.2 pour les durées à froid. |
| `FullWords`, `DA1C8B671EE0` | Même protocole, suites SH‑2 vérifiées | 4 286 en 30,003 s, **142,85 FPS** | 1 897 en 30,009 s, **63,22 FPS** | D/I = 0,443. Le dynarec reste plus lent sur la machine entière. |
| `FullSpeed`, `66AEB8D516D9` | Choix public depuis l’allumage, 10 s de chauffe et 30 s sans profileur ni compteurs détaillés | 4 242 en 30,003 s, **141,38 FPS** | 1 948 en 30,006 s, **64,92 FPS** | État et image identiques entre les moteurs après 2 731 trames. La référence historique diffère. |

Le rapport ×400 s’exprime par rapport à une exécution reproductible. Avec les 11 trames en 32,755 s de la ligne historique, il correspondrait à environ **134,33 FPS**, soit **7,44 ms par trame**. Retenir la même scène, le même matériel hôte, les mêmes options, les mêmes contrôles et la même durée pour annoncer un facteur. Le débit instrumenté de `Batch`, environ 62,12 ms par trame, ne valide aucune comparaison directe à cette ligne. Les objectifs exprimés en FPS absolus restent distincts des multiplicateurs.

### 1.2 Douze trames contrôlées après le même rejeu

| Étape du diagnostic | Temps cumulé | Ce qui a changé | Travail encore présent |
|---|---:|---|---|
| `BeforeCache` | 37,964 s | Référence avant retrait ciblé | Balayage de domaines et de plages très peu peuplées |
| `Cache` | 22,627 s | Retrait des liaisons et purge bornés par les entrées utiles | Une traduction dépend encore de l’adresse et du mot |
| `Domains`, `8E5DD74CCCDB` | 25,216 s | Compteurs supplémentaires pour le diagnostic | 105 239 compilations au maître, 1 841 à l’esclave |
| `Opcode` | 5,112 s | Le mot réellement lu choisit le corps, le PC effectif sert aux calculs relatifs | 3 365 et 991 compilations, 10 022 444 entrées SH‑2 |
| `Batch` | 3,919 s | Les corps natifs se rejoignent dans une même session | 75 120 entrées SH‑2, 270 741 entrées 68000, fin d’instruction SH‑2 encore gérée |
| `GroupTable`, `4B7320A9FBDD` | 3,548 s | Vue des mots natifs en mémoire directe mono et suites de 2 à 4 calculs sur registres, un seul retour par suite | −9,49 % de temps face à `Batch` sur ce passage. Les neuf champs concordent sur 12 trames. Les compilations des deux SH‑2 augmentent de 4 356 à 4 921. |
| `Poll` | 3,533 s | Tours d’attente stables complets sur les deux SH‑2 | 0,152 s en interpréteur. Aucune différence sur les neuf champs des douze trames entre moteurs ou entre les deux passages dynarec. Les −0,40 % face à `GroupTable` ne suffisent pas à établir un gain à froid. |

`Batch` et `Opcode` concordent sur chaque trame pour le numéro, la vidéo, le PCM, le maître, l’esclave, le 68000, la SCU, le SCSP et les échéances relevées. Les 10 022 444 instructions représentent 133,42 instructions par entrée après regroupement. La baisse de 23,32 % du temps sur cette paire montre la limite d’une réduction des seules entrées. Ce contrôle inclut la préparation de code et les empreintes. Ne pas l’inscrire dans le tableau de débit.

### 1.3 Le travail que la refonte doit éliminer

| Source de travail | Observation vérifiée | Conséquence pour la conception |
|---|---|---|
| Répétition d’une même décision | Le maître passe 2 583 124 de ses 4 571 667 instructions dans une lecture relative à GBR, CMP/PZ et BT à `06004BDE`. L’esclave passe 4 043 898 de ses 5 450 777 instructions dans une lecture, TST, BT/S et l’addition du slot à `06005F9E`. | Les deux boucles couvrent 66,12 % des instructions de cette séquence. Reconstruire la progression jusqu’au prochain changement observable. Préserver le calcul répété du slot. Ces adresses servent exclusivement au diagnostic. |
| Réveil du secondaire | Dernière adresse lue dans cette boucle de l’esclave, `FFFFFE11`. Le masque `80` correspond au bit que le timer pose à la capture. | Faire dépendre la reprise du signal et des autres échéances pouvant changer la valeur. Un sommeil forcé jusqu’à VBlank ferait perdre des événements. |
| Travail restant après enchaînement | Sous `Batch`, 84,43 % des piles du fil principal contiennent la paire SH‑2, dont 46,45 % le secondaire. 13,20 % contiennent le 68000 et 1,15 % Titan dans le classement par branche. | Refaire ensemble la progression machine, les deux CPU, la route sonore et le passage au moteur natif. Ces échantillons inclusifs ne donnent ni une somme de durées ni un gain prévisible. |
| Verrous | Sous `Opcode`, `Monitor.Enter_Slowpath` apparaît dans 76,52 % des piles dynarec et 93,51 % des piles interpréteur. La contention CLR du fil principal totalise respectivement 0 attente et 7 attentes pour 0,306 ms sur 10 s. | La trace ne justifie pas de retirer une protection de durée de vie. Séparer les entrées fréquentes, l’exécution utile et le temps réellement bloqué. |
| Travail déplacé | Sur les contrôles Saturn, les DSP SCU et SCSP n’ont pas d’appel natif observé dans la séquence retenue. | Les solliciter par des programmes actifs avant toute conclusion sur leur exécution. |

Les compteurs temporaires de boucles ont été retirés. Les neuf champs du contrôle concordaient avec `Batch`. La proportion d’instructions répétées ne dit pas quelle fraction du temps hôte disparaîtra.

En mode direct mono, le bus Saturn prête les mots du BIOS et des deux RAM dans leur ordre natif. La zone haute lue comme code s’arrête à `0x06ffffff`, les alias des données vont jusqu’à `0x07ffffff`. Chaque entrée relit les mots. Un changement du dernier mot sélectionne une autre suite, y compris si le premier reste identique. `Sh2.Read.Page.Map.cs` gère les données en grand-boutiste. Lui confier ces lectures inverserait les octets. Les accès physiques, les autres organisations du cache et les bus coordonnés gardent leurs propres transactions.

Sur 7 lots de 1 024 tranches de 128 `ADD #1,R0` après deux lots de chauffe, le coût médian Release du dynarec passe de 160,95 à 129,45 puis 99,76 ns par cycle émulé (origine, vue seule, vue et regroupement avec table). Ce dernier relevé varie de 24,32 à 186,27 ns. La dispersion limite la conclusion. En Debug, la reconnaissance dans la première version allouait 72 octets par appel. La table fixe ramène ce coût à 0 octet sur le même contrôle. Les budgets de 2 et 4 cycles, la réécriture du dernier mot et la modification par événement au deuxième cycle ont été contrôlés dans les deux moteurs.

#### Attentes et temps d’exécution après regroupement

Sur un Ryzen 7 5700X, Windows x64 10.0.26300, SDK .NET 10.0.401, la paire `Poll` est issue de `40bec9730f` avec les modifications locales. Préfixes SHA‑256 communs du média `CFA39AD88F5AF9C1`, du firmware `96E106F740AB448C`, de la sauvegarde initiale `20E49FC5B63AF355`, des commandes `4A6115B56777B3D5` et de Chips `6D46C5EA18DE1244`. Pour le débit, la chauffe a fait avancer l’interpréteur de 1 048 trames et le dynarec de 220. Les fenêtres diffèrent donc et leur image finale aussi. Seuls les rejouages de longueur fixée établissent l’accord aux mêmes trames.

La règle [Sh2.Polling.cs](../src/RetroMediaLab.Chips/CPU/Hitachi/SH2/Common/Services/Sh2.Polling.cs) est commune à l’interprétation et à la préparation des blocs. Le SH‑2 reconnaît la lecture, le test, le retour et le slot éventuel. Le SH7095 garantit la stabilité du statut FRT jusqu’à l’événement suivant. La carte ne prête que des zones de mémoire sans effet de lecture et sans écriture concurrente. Le calcul restitue le mot étendu, le bit T, le compteur de destination et la somme des additions du slot. Il laisse le tour exposé à une interruption, une capture ou un transfert au parcours ordinaire. Le générateur de branchement et l’interpréteur utilisent la même durée du saut retardé.

| Boucle synthétique Release | Avant, interpréteur | Après, interpréteur | Avant, dynarec | Après, dynarec |
|---|---:|---:|---:|---:|
| Lecture par GBR et test de signe | 56,14 | 1,80 | 107,61 | 6,32 |
| Lecture indirecte, masque et addition en slot | 89,82 | 2,10 | 148,06 | 11,53 |

Médianes en ns par cycle émulé, 7 lots de 1 024 tranches de 120 cycles après deux lots de chauffe. Ces résultats portent sur des octets stables. En relançant la seule mesure après modification, les médianes dynarec des deux boucles passent à 3,40 et 3,98 ns. La suite linéaire de 128 additions fluctue davantage, de 168,50 ns pendant la suite à 88,81 ns en isolation. Ce cas ne démontre pas de gain reproductible. Les tests autonomes de [Sh2.Dynarec.Cache.Tests.cs](../tests/RetroMediaLab.Chips.Tests/CPU/Hitachi/Sh2.Dynarec.Cache.Tests.cs) contrôlent aussi les fins de budget décalées, le refus de regrouper les lectures volatiles, le slot modifiant l’adresse, la capture sur SH7095 et l’IRQ au seizième cycle. Les contrôles ciblés passent en Debug et en Release.

Sur les 843 trames dynarec, le maître entre 2 310 591 fois dans le moteur, le secondaire 2 581 733 fois. Le maître installe et retire pour capacité 18 166 corps. Le secondaire compile 38 corps. Le 68000 effectue 19 348 456 entrées pour autant d’unités exécutées et 518 compilations. Les piles du fil principal comportent la paire SH‑2 dans 72,05 % des échantillons et le 68000 dans 23,64 %. Les 6,93 % comprenant l’installation de code recoupent ces parcours. La suite doit réduire le nombre de retours entre calculs et accès mémoire, conserver l’ordre des transactions du 68000 et mesurer les retraits avant toute décision de capacité.

## 2. Références utilisées pour redéfinir le fonctionnement

### 2.1 Sources et portée

Les cinq familles du dossier `artifacts/References/Machines` comprennent **26 projets**, répartis entre 21 clones dont la révision locale concorde avec `Emulator.Sources.Downloads.json` et cinq distributions Saturn identifiées par `Sega/Saturn/sources.json`. Les liens de la section suivante indiquent les révisions et les points d’entrée étudiés. Les chemins relatifs permettent de retrouver les implémentations dans les copies locales. Les sources ont été consultées sans exécuter les émulateurs tiers. Les performances qu’ils atteignent sur un hôte donné ne sont pas déduites de leur code.

| Famille | Dossiers et références complémentaires | Usage dans la refonte |
|---|---|---|
| Acorn | Acorn Archimedes, BBC Micro, BBC Master 512, Risc PC et A7000 | Pipeline, mémoire, 6502, Tube et budgets. `512gemdiscs.zip` et `Gem Disc 1 v21.640` servent au scénario 512. Le manuel Elite décrit l’usage du logiciel. Aucun de ces médias ne spécifie le moteur CPU. |
| IBM | PC compatibles | Traduction sur mémoire modifiable, liens et invalidations de pages. Reprendre le principe en fonction de la visibilité des écritures de nos unités. |
| Nintendo | GameCube et Wii, Nintendo 3DS, Nintendo 64, Nintendo Switch | Enchaînement direct, ordonnancement, validation du code et coût de compilation, y compris les implémentations C# et AArch64. |
| Sega | Dreamcast, MasterSystem et Saturn | Les deux textes Dreamcast accompagnent les PDF. `Dreamcast.System.Architecture.txt`, lignes 820 et 905, identifie la FIFO TA et la route des store queues. `GdRom.Spi.Protocol.txt`, lignes 383, 406 et 571, distingue transfert DMA, notification PIO et état. Pour le périphérique graphique Master System, relier `Graphic.Board.Disassembly.asm`, lignes 44–51, `Graphic.Board.Ram.asm` et `Graphic.Board.Software.asm`, lignes 34–42, aux transactions des ports et du VDP. Le manuel Sports Pad fournit un scénario de commande. |
| Sony | PlayStation, PlayStation 2, PlayStation 3, PlayStation 4, PlayStation 4 et PlayStation 5, PlayStation Portable | Cache de code, synchronisation des unités programmables, registres temporaires et réutilisation des pipelines graphiques. |

### 2.2 Les autres dossiers de travail

| Dossier sous `artifacts` | Ce qu’il apporte |
|---|---|
| `Tests_Machines` | 19 dossiers de référence Acorn et 16 Sega. Des assemblies Chips existent pour les trois configurations dans ces 35 dossiers. Les chemins BBC peuvent inclure `Current` sous `Reference`. Plusieurs variantes binaires coexistent. Faire correspondre l’empreinte au résultat avant de comparer. Les essais `Concurrent` isolent le comportement partagé entre instances. |
| `Tests_Chips` | Les résultats `Common/Dynarec`, `Controllers`, `CPU` et `Video` donnent des contrôles isolés. Le relevé du SMPC est classé historiquement sous Sega. Les sources actuelles du circuit sont sous Hitachi. |
| `Tests_MediaEngine/Optical` | La comparaison locale `Optical.Acquisition.Grouped.Comparison.json` donne 565,39 puis 608,98 Mio/s en médiane Release sur la lecture groupée. Distinguer le débit de cette acquisition de la latence du lecteur et des trames complètes. |
| `Tests_Emulation` et `Tools` | Dossiers vides au relevé. |
| `DO_NOT_REMOVE` | Propositions d’icônes, recherche audio mécanique, traduction PC Engine et revue des thèmes. Aucun de ces dossiers ne constitue une référence de traduction CPU. |

**Contre-exemple utile.** Le contrôle A3010 `0b9e8eda25`, consigné dans `Tests_Machines/Acorn/Acorn Archimedes/Results/Arm26.Restored.Release.Results.md`, rapporte 51,157 FPS en interpréteur et 53,750 en dynarec, états CPU et MEMC, images et PCM identiques. Il utilise un point de contrôle, 200 images de chauffe et 200 mesurées, ordre I/D/D/I et compilation par niveaux désactivée. Le moteur natif peut déjà avoir l’avantage sur une charge où le tableau général montre l’inverse. Comparer les routes, les paramètres et le code exécuté avant de transposer une conclusion.

**Échelle des mesures locales.** Dans `Tests_Chips`, `Smpc.Final.Current.Release.json` donne 55,08 et 61,80 ns en médiane selon les limites 15 et 255. `Vidc.Tables.After.Release.json` recense 2 048 cas DAC stéréo et mesure notamment `PixelHalfClocks` à 5,85 ns. `Arm26.Native.Comparison.json` contient plusieurs séries par modèle et charge, à conserver séparées. Les 18 vérifications Debug de `Jit.Common.Corrections.Debug.Results.json` concernent l’assembly `7C5756F27AA9`. Ces résultats historiques ne dispensent aucun de ces circuits de l’examen global.

### 2.3 Ce que chaque implémentation permet de reprendre

Dans les tableaux, le chemin est relatif à la racine du projet indiqué. La colonne centrale décrit le code lu. La dernière donne la règle proposée pour RML, à vérifier sur ses propres charges. Un mécanisme utile au rendu ne prouve rien sur le coût du CPU et une particularité d’un autre jeu d’instructions ne devient jamais une règle du compilateur commun.

#### Sega

| Projet et source | Mécanisme observé | Conséquence pour RML |
|---|---|---|
| [Yabause · 7e38821dba](https://github.com/Yabause/yabause/blob/7e38821dbac265490f115e163c523a939acda759/yabause/src/sh2_dynarec/sh2_dynarec.c#L867) · `yabause/src/sh2_dynarec/sh2_dynarec.c:867` | Les listes de sauts entrants et sortants d’une page sont traitées à l’invalidation. `sh2_recompile_block` identifie la zone à partir de la ligne 5 325. `c68kexec.c`, lignes 166–271, avance dans une tranche de cycles. | Défaire les deux sens d’un lien périmé. Garder la continuité d’exécution du 68000 sonore en présence d’une IRQ. |
| [YabaSanshiro · a40dace1ae](https://github.com/sydarn/yabause/blob/a40dace1ae0af3ebd45848549fdf396f40e3930f/yabause/src/sh2_dynarec_devmiyax/DynarecSh2.cpp#L783) · `yabause/src/sh2_dynarec_devmiyax/DynarecSh2.cpp:783` | Le compilateur retire l’ancienne adresse avant de réutiliser un emplacement. `Execute`, ligne 1 578, distingue des tables de recherche par zone. `ExecuteCount` reçoit un résultat spécifique pour les boucles. | Résoudre une cible connue sans refaire la recherche complète. Prouver la sortie de boucle et le réveil avant de regrouper les tours. |
| [Kronos · e21fe2f983](https://github.com/FCare/Kronos/blob/e21fe2f983165eb80800d1916d59234680ebaa45/yabause/src/core/sh2/sh2_kronos/src/sh2int.c#L940) · `yabause/src/core/sh2/sh2_kronos/src/sh2int.c:940` | La notification d’écriture tient compte de l’autre SH‑2 et du mode de cache. `sh2_opcodes.c`, ligne 55, comporte une fin de tranche pour une boucle infinie. | Séparer l’octet écrit de sa visibilité pour chaque processeur. Une attente avec modification d’un registre exige de restituer l’effet cumulé. |
| [Mednafen · 1.32.1](https://mednafen.github.io/releases/) · `src/ss/ss.cpp:698` | La boucle synchronise l’esclave à l’horodatage du maître, tient compte du temps mémoire puis passe les événements arrivés à échéance. `sh7095.inc` et `sound.cpp` ont leurs propres échéances. | Calculer qui peut avancer et jusqu’à quand. Conserver l’ordre des transactions simultanées et le décalage entre son et CPU. |
| [Saturnin · 1e86095b6b](https://github.com/rtoumazet/saturnin/blob/1e86095b6bd170e55f8896c019f0eb972831a0e9/saturnin/src/sh2/sh2.cpp#L1343) · `saturnin/src/sh2/sh2.cpp:1343` | `Sh2::run` arbitre l’interruption, charge l’instruction, exécute puis avance le timer par les cycles consommés. Deux interpréteurs sont sélectionnables aux lignes 1 426 et 1 432. | Utiliser les états de part et d’autre d’une instruction comme contrôle indépendant du bloc, y compris au moment d’une capture du timer. |
| [Flycast · fbe185a064](https://github.com/flyinghead/flycast/blob/fbe185a064750d94dea8d6a81657a1a89b49d1a9/core/hw/sh4/dyna/decoder.cpp#L86) · `core/hw/sh4/dyna/decoder.cpp:86` | `dec_End` distingue la fin et le slot à exécuter. `blockmanager.cpp` gère pages, prédécesseurs et rétablissement des liens. `sh4_sched.cpp` réarme les échéances. `aica/dsp.cpp` suit les changements du programme. | Séparer une fin de bloc, un état de temporisation, une modification de code et une échéance. Garder le slot et la facturation à la reprise. |

#### Acorn

| Projet et source | Mécanisme observé | Conséquence pour RML |
|---|---|---|
| [Arculator · 03685ef4f2](https://github.com/sarah-walker-pcem/arculator/blob/03685ef4f2487e337731832e580357e0e883439d/src/arm.c#L1009) · `src/arm.c:1009` | Le chargement réutilise la page du PC et son pointeur. Lors du changement de page, les permissions et la table mémoire sont consultées. | Porter l’identité et les droits sur la vue. Réexaminer la permission au remappage et au changement de privilège. |
| [ArcEm · 020f258f47](https://github.com/ArcEm-emu/ArcEm/blob/020f258f474265a4823442ba811e74efac40ec0a/armemu.c#L46) · `armemu.c:46` | `ARMul_LoadInstr` remplit une entrée du pipeline et distingue une lecture directe du redécodage d’une fonction invalidée. | Modéliser les deux mots en vol séparément des données mémoire actuelles. Conserver les abandons et leur moment de visibilité. |
| [RPCEmu · dc997a7b6f](https://github.com/riscoscloverleaf/rpcemu/blob/dc997a7b6f238639b95a2a1b707694e501192bfb/src/ArmDynarec.c#L762) · `src/ArmDynarec.c:762` | Le traducteur détermine quelles écritures du PC et quels transferts terminent le bloc. L’émetteur AMD64 a une fin de bloc explicite. | Décrire la sortie dans le décodeur de l’unité concernée. Repartir des règles ARM26 pour les bits d’état associés à R15. |
| [beebjit · 80ed51d4a8](https://github.com/scarybeasts/beebjit/blob/80ed51d4a865bc48700af5a817f100fd989896d7/jit_optimizer.c#L430) · `jit_optimizer.c:430` | Le regroupement de boucle examine les opérations admissibles, la cible du branchement et les cycles. `timing.c` tient un compte à rebours. `jit_compiler.c` mémorise les sites dynamiques. | Compiler des boucles bornées par leur effet observable. Séparer code auto-modifié, opérande changeant et pointeur stable. |
| [B-em · a76c365514](https://github.com/stardot/b-em/blob/a76c3655140a9fc3c70ecef25660932e0890b1e5/src/6502.c#L233) · `src/6502.c:233` | `polltime` est appelé à plusieurs étapes des instructions. `tube.c` sépare les cycles du coprocesseur et ses signaux. | Faire avancer les E/S au moment où le logiciel observe une transition. Conserver le crédit Tube et l’ordre des messages. |
| [b2 · 2cd8e53a8a](https://github.com/tom-seddon/b2/blob/2cd8e53a8ab3c366f8b0c015770f724fe49d8533/src/beeb/src/BBCMicro_Update.inl#L102) · `src/beeb/src/BBCMicro_Update.inl:102` | La mise à jour distingue le bord de l’horloge 1 MHz et les variantes de coprocesseur par drapeaux de compilation. | Construire un chemin pour le montage réel. Conserver l’étirement du bus et la phase d’accès du second processeur. |

#### IBM

| Projet et source | Mécanisme observé | Conséquence pour RML |
|---|---|---|
| [86Box · a6931697db](https://github.com/86Box/86Box/blob/a6931697dbcf6597712b85075d8ce1fbd5127dff/src/cpu/386_dynarec.c#L770) · `src/cpu/386_dynarec.c:770` | La recherche par empreinte est suivie d’une vérification du bloc et du statut des pages modifiées. | Faire d’un succès de table un candidat. Vérifier la vue et les dépendances avant l’entrée native. |
| [PCem · aba65f98e4](https://github.com/sarah-walker-pcem/pcem/blob/aba65f98e4318bede286238c4f888bc90302f935/src/cpu/386_dynarec.c#L315) · `src/cpu/386_dynarec.c:315` | Le code valide PC, adresse physique et drapeaux puis croise le masque de la page avec les écritures. | Invalider la partie couverte par le code. Une écriture de données voisine ne doit pas obliger à recompiler. |
| [VARCem · ff76e85262](https://github.com/VARCem/VARCem/blob/ff76e8526266489a828c4486895ffe28bdc0f020/src/cpu/386_dynarec.c#L644) · `src/cpu/386_dynarec.c:644` | Le contrôle des pages modifiées atteint aussi la deuxième page d’un bloc à la ligne 695. | Enregistrer toute page lue pour produire le bloc, y compris la dernière lorsqu’elle ne fournit qu’un octet. |
| [DOSBox Staging · 2d9f522c9d](https://github.com/dosbox-staging/dosbox-staging/blob/2d9f522c9de7e3d704f0b335cf9b9e48d1e36e56/src/cpu/core_dynrec.cpp#L177) · `src/cpu/core_dynrec.cpp:177` | La cible en cache est reliée selon la sortie prise. Le code distingue une sortie liée au code auto-modifié. | Résoudre séparément les deux branches et interrompre avant réutilisation d’une instruction modifiée par le bloc courant. |

#### Nintendo

| Projet et source | Mécanisme observé | Conséquence pour RML |
|---|---|---|
| [Dolphin · a33da04572](https://github.com/dolphin-emu/dolphin/blob/a33da0457293a4eafff6f7f2aabd86c739f4b58c/Source/Core/Core/PowerPC/JitCommon/JitCache.cpp#L199) · `Source/Core/Core/PowerPC/JitCommon/JitCache.cpp:199` | Le cache relie les blocs puis traite l’invalidation de ligne après traduction de l’adresse. `CoreTiming.cpp` distingue décompte et cycles. | Conserver le lien tant que la cible et la vue sont valides. Une échéance plus proche doit primer sur le lien. |
| [Azahar · 9103e90217](https://github.com/azahar-emu/azahar/tree/9103e90217ea1ca7252dd03e2cc73d366fe0c91f/externals/dynarmic) · `externals/dynarmic/src/dynarmic/backend/x64/a32_interface.cpp:121` | Dans Dynarmic, les plages à invalider sont distinguées d’une demande globale. `arm64/a32_address_space.cpp` émet les transitions d’accès mémoire. | Traiter les plages au point sûr. Garantir les mêmes sorties, registres visibles et droits sur les trois hôtes. Révision locale de Dynarmic `a46601580d55`. |
| [Mupen64Plus · eb403312af](https://github.com/mupen64plus/mupen64plus-core/blob/eb403312affbf1e17ad3338367e9a998b2dc90a0/src/device/r4300/new_dynarec/new_dynarec.c#L3002) · `src/device/r4300/new_dynarec/new_dynarec.c:3002` | `invalidate_block` et `clean_blocks` distinguent retrait et réexamen des blocs, `new_recompile_block` est séparé. | Séparer déliaison immédiate, contrôle du contenu et destruction différée. Vérifier aussi le slot. |
| [Ryubing · cefc4b470e](https://git.ryujinx.app/projects/Ryubing/src/commit/cefc4b470e3d2b2678db1702f6da4e91d8c39e16/src/ARMeilleure/Translation/Translator.cs#L260) · `src/ARMeilleure/Translation/Translator.cs:260` | Le chemin C# `GetOrTranslate` démarre avec une traduction de premier niveau et alimente une table de fonctions. Le traducteur LightningJit a également une table et des points d’entrée dédiés. | Servir directement une traduction connue. Distinguer coût initial et coût de réutilisation. Réserver les passes coûteuses aux sites qui les amortissent. |

#### Sony

| Projet et source | Mécanisme observé | Conséquence pour RML |
|---|---|---|
| [DuckStation · 30b867eaa9](https://github.com/stenzek/duckstation/blob/30b867eaa9855b270af64e9a08cff2b463a51b1e/src/core/cpu_code_cache.cpp#L567) · `src/core/cpu_code_cache.cpp:567` | Le cache distingue revalidation, retrait par page, rétablissement des liens et déliaison. `timing_event.cpp` réduit le décompte si une interruption est en attente. | Rendre une cible inaccessible avant recyclage, puis relier les prédécesseurs encore valides. Vérifier une IRQ plus précoce que le budget courant. |
| [PCSX2 · 08745a6277](https://github.com/PCSX2/pcsx2/blob/08745a627738cb0c0f5413d79284904042610970/pcsx2/x86/ix86-32/iR5900.cpp#L398) · `pcsx2/x86/ix86-32/iR5900.cpp:398` | Le code émis possède une sortie pour les événements et un chemin de branchement. Le traitement des événements est séparé de la traduction. | Garder les transitions ordinaires dans le code hôte et sortir à une frontière où l’état est reconstructible. |
| [RPCS3 · 253dc1f6cf](https://github.com/RPCS3/rpcs3/blob/253dc1f6cf3abf9269ea14320e115e5a4e3a852f/rpcs3/Emu/Cell/SPUASMJITRecompiler.cpp#L725) · `rpcs3/Emu/Cell/SPUASMJITRecompiler.cpp:725` | La vérification du code local peut comparer plusieurs mots. En cas d’échec, la ligne 843 renvoie au répartiteur. Le fil PPU vérifie son propre état. | Valider ensemble les mots d’une mémoire de programme modifiable. Préserver une sortie coopérative et un état distinct par unité. |
| [shadPS4 · 620a7e1348](https://github.com/shadps4-emu/shadPS4/blob/620a7e1348746cca129265ced1e489e5c127bc5a/src/video_core/renderer_vulkan/vk_pipeline_cache.cpp#L405) · `src/video_core/renderer_vulkan/vk_pipeline_cache.cpp:405` | `GetGraphicsPipeline` et `GetComputePipeline` traitent deux chemins de rendu distincts. | Limiter la reconstruction des pipelines vidéo aux paramètres déterminants. Ce code ne renseigne pas sur la vitesse du dynarec CPU. |
| [Kyty · 4733b7e1c9](https://github.com/InoriRus/Kyty/blob/4733b7e1c91b10554a52007903d74dc76c39a230/source/emulator/src/Graphics/GraphicsRender.cpp#L2514) · `source/emulator/src/Graphics/GraphicsRender.cpp:2514` | La recherche d’un pipeline précède sa création. Le framebuffer et les paramètres de rendu interviennent dans le chemin graphique. | Séparer ressources stables et données de chaque trame. Ne jamais réutiliser une surface libérée ou appartenant à une autre instance. |
| [PPSSPP · cff8ff8fc3](https://github.com/hrydgard/ppsspp/blob/cff8ff8fc30f6402ce731dc8cd92848865925974/Core/MIPS/IR/IRJit.cpp#L281) · `Core/MIPS/IR/IRJit.cpp:281` | Des invalidations de plage et de bloc sont distinctes. `IRRegCache.cpp` sépare publication et abandon d’une valeur. `CoreTiming.cpp` traite les échéances avancées. | Publier ce qu’un service peut lire et abandonner seulement une valeur morte. Raccourcir la tranche après programmation d’un événement plus proche. |

<a id="execution"></a>
## 3. Repartir du travail utile d’une machine

### 3.1 La limite de la solution actuelle

Sur les douze trames Saturn, passer de 10 022 444 à 75 120 entrées SH‑2 n’a supprimé ni les fins d’instruction gérées ni les lectures répétées du bus. Même une entrée native gratuite laisserait ce travail. Le problème de conception est le nombre de passages entre propriétaires nécessaires pour obtenir un effet visible. Le même diagnostic doit couvrir une trame complète, depuis les entrées jusqu’à la remise des images et des échantillons.

| Frontière | Point de départ dans les sources | Travail à produire une fois | Ce qui doit rester observable |
|---|---|---|---|
| Application → cœur | `src/RetroMediaLab.Emulation/Functions/EmulationHostProtocolFunctions.Host.cs`, lignes 235–264 | Transmettre les entrées et l’état audio, exécuter la trame, publier les changements. Séparer le temps du protocole du temps CPU. | Numéros de séquence, diagnostics, LED, supports et audio même si l’image ne change pas. |
| Configuration → carte | `S/Factories/Board.Factory.cs` et `A/Factories/AcornEmuMachineFactory.cs` | Fixer les unités présentes, leurs moteurs et leurs propriétaires. Rendre compte du mode réellement actif par unité. | Variante, options, état initial et topologie identiques depuis l’application et le banc. |
| Carte → puce | Fichiers `*.Board.cs` et horloges de la machine | Calculer la première échéance à laquelle un autre composant peut observer ou modifier le résultat. Avancer les unités indépendantes jusque-là. | Ordre des écritures, arbitrages du bus, résidus de conversion d’horloge, instant des IRQ et DMA. |
| Puce → exécution | Décodeur et points d’entrée de la puce propriétaire | Définir les effets de chaque opération, les dépendances du code et les sorties qui imposent une restitution d’état. | Même effet pour l’interpréteur et le code produit, y compris les fautes, le préchargement et les instructions partiellement exécutées. |
| Exécution → mémoire | `C/Common/Dynarec/Runtime/Memory` et bus de la carte | Résoudre la vue stable et ses droits une fois par intervalle valide. Une transaction observable passe par son propriétaire à l’instant requis. | Valeur, masque, ordre des octets, attente, changement de banque, miroir et identité de la mémoire écrite. |
| Carte → sortie | `S/Services/Managed.Core.cs` et `A/Services/Emulator.Core.cs` | Produire la trame et le PCM une fois puis transmettre le résultat selon la durée de vie convenue. | Aucun tampon écrasé tant qu’il est détenu, silence et nombre d’échantillons justes, même progression du jeu. |

**Règle d’avancement.** La machine ordonne les événements à une même date suivant le matériel concerné. Elle fournit à l’unité un budget dans son horloge avec le reste de la conversion précédente. L’unité retire le travail effectivement accompli et rend le temps consommé, le point de reprise et la raison de sortie. Une écriture qui programme une échéance plus proche raccourcit le budget avant la prochaine opération qui pourrait la franchir. Si la prochaine frontière tombe dans un transfert, conserver sa phase et les effets déjà produits. Empêcher une boucle de durée nulle en traitant la cause arrivée à échéance avant de redonner le même budget.

**Règle d’indépendance.** Le compilateur connaît les opérations intermédiaires, les espaces mémoire décrits, les appels autorisés et les sorties. Il ignore le PC de NiGHTS, les registres d’un contrôleur et les fréquences d’une carte. Les puces restent exécutables indépendamment du choix du moteur. L’activation d’un worker ne modifie ni le programme ni la facturation. Une simplification interne se justifie par les événements qu’elle peut sauter sans modifier un résultat observable.

### 3.2 Où le moteur natif doit gagner

Les chemins G1 à G4 partent de `C/Common/Dynarec`. Les résultats des références guident le choix des mécanismes. Les colonnes de contrôle déterminent si les remplacements tiennent leurs engagements.

| Étape | Fichiers et comportement actuel | Reconstruction | Contrôle décisif |
|---|---|---|---|
| G1. Identifier | `Contracts/Dynarec.Translation.Domain.Key.cs` regroupe `Mode`, `Variant`, `MemoryView` et `Continuation`. `Runtime/Execution/Dynarec.Native.Translation.cs` crée une table à la première demande. | Réserver le domaine aux conditions stables qui changent réellement le code. Attacher le contenu lu et les mots en vol à l’entrée qui en dépend. Pour un corps indépendant du PC, utiliser l’opération lue comme index et conserver le vrai PC dans l’état. Pour un bloc spécialisé, vérifier les octets et la vue avant l’entrée. | Même PC, deux banques. Même opcode, deux PC relatifs. Même mémoire, deux pipelines. Reprise au milieu d’un transfert. Mesurer domaines vides, entrées, octets et recompilations. |
| G2. Invalider | `Runtime/Dynarec.Binding.Domain.cs` possède déjà les sources par page et les entrées secondaires. `Runtime/Execution/Dynarec.Native.Coordination.cs` parcourt encore les domaines pour une plage. | Utiliser l’identité physique et les plages touchées, y compris la seconde page. Retirer entrées, alias et liens dans les deux sens avant réemploi. Réserver la purge générale à la perte générale de validité. Retirer les domaines vides au point sûr. Un index supplémentaire doit coûter moins à maintenir que les parcours évités. | Modifier le premier et le dernier octet par CPU, DMA et alias. Restaurer une banque et invalider en cours d’exécution. Aucune ancienne cible joignable. |
| G3. Former | `Compilation/Dynarec.Region.Builder.cs`, `Dynarec.Control.Flow.cs`, `Dynarec.Budget.cs` et les traducteurs des unités | Compiler une suite réelle à partir de code lisible sans effet. Arrêter la lecture à la première limite non garantie. Pour un accès d’instruction observable, conserver exactement sa transaction. Garder les successeurs connus dans le flot natif tant que le budget et la validité le permettent. | Distinguer instructions terminées, blocs, appels de service et entrées runtime. Une séquence de N opérations ordinaires ne doit plus nécessiter N retours gérés. |
| G3. Exécuter | `Runtime/Execution/Dynarec.Native.Execution.cs`, `Dynarec.Execution.Session.cs` et `Runtime/Dispatch/Dynarec.Native.Address.Table.cs` | Acquérir les protections de durée de vie une fois par tranche. Entrer directement sur une cible valide. Au changement de vue, à la faute ou au service, publier le seul état exigé et reprendre exactement après le dernier effet consommé. | Interruption avant et après accès. Échéance avancée par le service. Sortie, pause et destruction pendant une chaîne. Comparer les coûts en régime établi. |
| G3. Émettre | `Compilation/Dynarec.Register.Allocation.cs`, `Dynarec.Call.Preservation.cs`, `Compilation/Optimization` et émetteurs `Arm64`, `X64`, `X86` | Conserver en registre les valeurs vivantes, fusionner comparaison et saut quand le prédicat est consommé une fois, calculer sur la sortie les expressions propres à celle-ci. Éliminer un contrôle seulement avec une preuve sur toutes les entrées. | Examiner les instructions réellement émises, les sauvegardes autour des appels et les rechargements. Vérifier drapeaux, valeurs flottantes, exceptions, décalages et résultats entiers sur chaque ABI disponible. |
| G4. Publier | `Runtime/Cache/Dynarec.Shared.Code.Cache.cs`, `Dynarec.Image.Publication.cs`, `Runtime/Code/Dynarec.Code.Arena.Owner.cs` et `Platforms` | Mutualiser uniquement une image compatible avec l’architecture, l’ABI, la disposition d’état, les services et les dépendances. Les instances gardent leurs propres mémoires, tables modifiables et durées de vie. Séparer premier passage, exécution connue et recompilation. | Deux instances simultanées, éviction de l’une pendant l’utilisation de l’autre, fermeture après erreur. Comparer temps de compilation, taille produite et durée d’utilisation avant retrait. |

Une table trouvée évite une nouvelle compilation. Elle ne contient pas le résultat d’un calcul dont les opérandes peuvent changer. De même, un lien natif ne décide jamais de l’avancement matériel. Il matérialise la destination déjà déterminée par l’opération et reste subordonné aux échéances.

### 3.3 Quand une boucle peut disparaître

1. Déduire de la suite décodée les lectures et écritures, le prédicat de retour, les effets du branchement et de son éventuel slot. Ne jamais sonder une instruction de plus par un accès matériel à effet.
2. Trouver la première date à laquelle le producteur peut changer la valeur, un autre maître écrire, une interruption devenir recevable, une commande propriétaire arriver ou le code changer. Une simple répétition d’adresse ne donne aucune de ces garanties.
3. Si la valeur, la prise du branchement et le coût complet d’un tour sont stables, calculer le nombre entier de tours complets qui précèdent cette limite. Reproduire leurs effets cumulés, y compris compteurs avec débordement, drapeaux et horloges. Traiter le reste à la granularité requise.
4. Si la lecture efface un drapeau, si le délai est variable ou si un producteur n’offre aucune borne, exécuter la lecture requise à chaque tour. Le reste de la boucle peut rester traduit. En présence d’un événement à la frontière, rendre la main avant la prochaine observation affectée.

Les mécanismes de beebjit, Mednafen et Kronos se complètent ici. La reconnaissance du calcul appartient à l’unité, l’information sur les producteurs à la carte et l’exécution des opérations à l’hôte. Ni sommeil arbitraire, ni adresse de jeu, ni accélération obtenue en changeant le ratio.

### 3.4 G5. Coûts que le dynarec ne supprime pas

| Dossier ou route | Décision et preuve à obtenir |
|---|---|
| `C/Common/Diagnostics` et `C/Common/Dynarec/Diagnostics` | Séparer erreurs et relevés détaillés de l’exécution ordinaire. Vérifier l’absence de formatage et de collecte facultative dans la mesure de débit. Garder le diagnostic d’une faute réelle. |
| `C/Common/Memory` | `Byte.Page.Map.cs` et `Memory.Burst32.cs` ne peuvent regrouper que des octets contigus de la même vue. Choisir l’ordre des octets à partir du stockage réel. Comparer les franchissements de pages, accès non alignés, miroirs et écritures partielles avec les transactions visibles. |
| `C/Common/Registers` | `Contracts/Register16.cs` est un mot de 16 bits dont les deux accesseurs préservent l’octet opposé. RF5C164 et MCE l’emploient. Cette valeur peut rester identique si sa disposition et ses accès sont confirmés. Garder les effets matériels dans chaque propriétaire. |
| `C/Common/Multithreading/Services` | `Execution.Worker.Dispatch.cs`, `Execution.Worker.Execution.cs` et `Execution.Group.Session.cs` doivent amortir la remise du travail sur une tranche indépendante. En mono, éviter les allers-retours inutiles. En multi, borner la progression par les échanges et distinguer attente effective, calcul et contention. Rendre la session avant l’exclusivité, annuler les attentes, libérer sur le propriétaire en `finally` puis joindre les workers. |
| `S/Services/Managed.Core.cs` | La publication Saturn crée un tableau de pixels puis convertit la trame. Le chemin son protégé transfère des lots. Reconstituer la durée de possession par le consommateur avant de réutiliser un tampon ou de supprimer une copie. Mesurer octets alloués, conversion et latence de remise. |
| `A/Services/Emulator.Core.cs` | Hors temps réel, la cassette peut faire exécuter jusqu’à 31 trames en plus et drainer le son intermédiaire. Distinguer trames produites et images publiées. Préserver la fonction cassette, le nombre d’échantillons et les changements de média. |
| Acquisition et périphériques | Lire les supports par MediaEngine. Garder montage, chronologie et signaux sur la machine. Regrouper les lectures contiguës jusqu’au premier changement de piste, de format, de sous-canal ou de validité. Une lecture hôte anticipée ne doit déclencher ni IRQ ni transfert prématuré. |
| Rendu et audio | Séparer décodage, préparation, rendu, mélange et publication. Réutiliser les données stables jusqu’à l’écriture qui les modifie. Traiter par segments entre changements de registres. Mesurer l’intervalle entre deux trames rendues avec le son et les périphériques actifs. |

Le temps d’une trame se lit sur la suite de travaux qui retarde sa livraison. Un appel imbriqué appartient déjà au temps de son parent. Des workers simultanés peuvent se recouvrir. Calculer les temps propres et les intervalles bloquants avant d’additionner des coûts.

<a id="sega"></a>
## 4. SegaEmu — reconstruire le trajet complet de chaque carte

`S/Services/Managed.Core.cs` lance deux circuits spécifiques, Saturn et Dreamcast. `S/Factories/Board.Factory.cs` crée seize autres montages. Les variantes d’une famille conservent chacune leur carte. Les noms de fichiers des tableaux sont relatifs à la machine ou à la puce indiquée. La sélection des moteurs passe par `Managed.Core.Options.cs`, `MachineResources.cs`, `CpuConfigurationFunctions.cs` et les fichiers `*.Board.Composition.cs` et `*.Board.Chip.Wiring.cs`. Contrôler cette sélection au démarrage, au reset et à la restauration jusque dans la première exécution effective. Un réglage du 68000 ne sélectionne ni Z80, ni SVP, ni SH‑2.

### 4.1 Saturn — deux SH7095, son, stockage et image

Chemin prioritaire de `S/Machines/Saturn/Saturn.Machine.cs` à `Saturn.Video.Output.cs`. `Saturn.Cpu.Workers.cs` et `Saturn.Cpu.Signals.cs` raccordent les unités. Le découpage PAL de 313 lignes en dix sous-périodes donne 3 130 passages théoriques. Leur nombre ne mesure ni le travail processeur ni les rendez-vous réellement nécessaires. Partir de la date des événements vidéo, SMPC, SCU, son et CD puis borner aussi par les accès partagés entre les deux processeurs.

| Route | Remplacement à réaliser | Frontière de fidélité |
|---|---|---|
| SAT.1. Démarrage, commandes et entrées | Reconstituer dans `Saturn.Smpc.Bus.cs`, `Saturn.Peripheral.cs` et le SMPC l’ordre de la commande INTBACK, du changement de fréquence et de l’activation du secondaire. Suivre la première différence acoustique jusqu’à l’instruction du 68000 et au lot SCSP qui la produit. | Les versions anciennes et courantes diffèrent encore. L’ancienne facturation d’IRQ ne suffit pas à définir le bon comportement. Contrôler un démarrage et le rejeu, même sans entrée. |
| SAT.2. Lecture du code | Dans `Saturn.Cpu.External.Bus.cs`, `Saturn.Memory.Mapping.External.Cpu.cs`, `Saturn.Memory.Bios.cs` et `Saturn.Memory.Work.Ram.cs`, exposer les zones dont la lecture est stable avec adresse physique, longueur, ordre des octets, propriétaire et validité. Reconstituer le mot comme le ferait le fetch. | Ces tableaux sont organisés par mots de 16 bits en ordre hôte. Les lire comme une suite brute de mots big-endian inverserait les octets sur x64. Ne pas étendre cette vue aux zones cachées, observées ou concurrentes sans reproduire leurs effets. |
| SAT.2. Visibilité | Reprendre `Sh7095.Compilation.Mapping.cs`, `Sh7095.Cache.Control.cs`, `Sh7095.Bus.Cpu.Timing.cs` et `Saturn.Memory.Cpu.Bus.cs`. Distinguer une source physique, la ligne visible de chaque CPU et la transaction de données. Raccorder les écritures RAM, DMA, miroirs et changements de CCR à leurs dépendances. | Le montage actuel offre des chemins de version inconnue et de notification vide. Une absence de notification ne prouve aucune stabilité. Éprouver le cas où l’un écrit du code que l’autre a déjà chargé. |
| SAT.2. Blocs | Dans `C/CPU/Hitachi/SH2/Common/Services/Dynarec`, reconstruire `Sh2.Compilation.Compiler.cs`, `Sh2.Compilation.Builder.cs`, `Sh2.Dynarec.Frontend.cs` et `Sh2.Dynarec.Execution.cs`. Sur la partie stable, émettre progression du PC, cycles, calculs, contrôle des sorties et branchement dans une seule région. Supprimer le passage systématique par `CompleteInstruction` sur cette partie. | Une lecture de code normale, une lecture cachée et une reprise après accès ont des effets différents. Comparer PC, PPC, SR, slot, UBC, échéance, délai de bus et première IRQ acceptée. Une instruction lue ne doit jamais être relue lors de la reprise. |
| SAT.3. Boucles des deux processeurs | Dans `Sh2.Instructions.cs` et `Sh2.Compilation.Control.cs`, utiliser les mêmes règles d’éligibilité. À la lecture relative à GBR, résoudre l’adresse effective et son producteur. Pour le timer, relier `Sh7095.FRT.Capture.cs`, `Sh7095.FRT.Timing.cs`, `Sh7095.Register.Read.cs` et `Sh7095.Timing.Event.cs` à la prochaine mutation observable. | Sur le secondaire, le slot `ADD #1,R4` s’exécute à chaque tour, y compris au dernier branchement retardé. Conserver R0, T et la valeur cumulée de R4. Interrompre avant capture, changement du compteur, DMA, changement externe ou IRQ utile. Aucune hypothèse de RAM pour GBR. |
| SAT.4. Son | Dans `Saturn.Scsp.Host.Sound.Cpu.cs` et `C/CPU/Motorola/M68000/Services/Dynarec`, remplacer l’aller-retour par mot du C68k par une tranche bornée par le prochain échange SCSP. Vérifier mot préchargé, biais de lecture, resynchronisation du bus et report des cycles. | 270 741 entrées sur les douze trames de `Batch` subsistent. Comparer IRQ, adresses, cycles, pas de voix, mémoire d’effets et PCM aux mêmes dates, y compris processeur sonore à l’arrêt. |
| SAT.4. CD et SCU | Dans le bloc CD Saturn, `Saturn.Scu.Bus.cs`, SH7034 et SCU, distinguer la gestion du lecteur par la machine, le programme SH‑1 en mode bas niveau, l’exécution DSP et les transferts. Grouper les mots jusqu’au premier changement d’arbitrage. | Secteur courant, statut, fin de transfert, réveil CPU et priorité des interruptions. Évaluer le DSP SCU et le DSP SCSP sur des programmes qui les démarrent effectivement. |
| SAT.4. Rendu | De `Vdp1.cs` et `Vdp2.cs` vers `Saturn.Video.Software.cs` et `Saturn.Video.Output.cs`, séparer listes, accès VRAM, composition Titan et conversion de présentation. Réutiliser les données de dessin jusqu’au premier changement d’état pertinent. | Limites de lignes, modifications de palette, mélange, priorités et durée de possession de la surface. La part de Titan de la section 1 ne couvre pas toute la chaîne de sortie. |

**Critère principal.** Pour un bloc de calcul connu, le nombre de retours gérés doit suivre les effets externes, les échéances et les invalidations. Pour une boucle d’attente, il doit suivre les changements observables. Compter aussi les appels de service internes au bloc. Une seule entrée suivie d’un service par instruction garde une grande partie du coût initial.

### 4.2 Dreamcast — le code existe déjà presque toujours

Sur 120 trames de combat, le diagnostic `Exits` distingue l’absence de cible dans le domaine courant de la nécessité de compiler. La part de réutilisation se calcule sur les seules sorties `CodeMissing`.

| Ratio SH‑4 | Sorties | Entrées déjà installées | Installations | Changement limité à Issue | Entrées et sorties de blocs bornés par l’échéance |
|---|---:|---:|---:|---:|---:|
| ×1 | 45 012 586 | 45 006 520 (99,9865 %) | 6 066 | 43 623 014 (96,91 %) | 602 083 et 599 846 |
| ×8 | 6 343 957 | 6 332 549 (99,82 %) | 11 408 | 4 818 729 (75,96 %) | 732 924 et 727 085 |

**Décision.** À ×1, 43 623 014 sorties ne changent que l’historique de groupement des instructions dans la clé. Cet historique sert à facturer correctement l’entrée. Reconstruire son emploi dans `Sh4.Cycles.cs`, `Sh4.Decoder.cs`, `Sh4.Dynarec.State.cs`, `Sh4.Compilation.Compiler.cs` et `Sh4.Dynarec.Frontend.cs`. Calculer à l’entrée la différence de coût due à l’état précédent puis conserver la séquence commune si les effets suivants sont identiques. Quand cet état change le code lui-même, émettre une sélection native des entrées compatibles. Le contrôle de budget intervient avant le premier effet. Vérifier les événements qui tombent entre deux instructions et les branches à slot. Retirer simplement les bits de la clé détruirait l’information nécessaire.

| Route | Travail à réaliser et critère |
|---|---|
| `Dreamcast.Board.cs` → `Dreamcast.Execution.cs` → `Sh4.Recompiler.Driver.cs` | Fixer séparément ratio, moteur, modèle de bus et propriétaire d’exécution. Comparer à ratio identique, en gardant les conversions de cycles externes. À la reprise, vérifier PC, registre d’état, délai de branchement et premier accès TMU. |
| SH‑4 → mémoire → Holly | Suivre `Dreamcast.Memory.Chip.Routing.cs` et `Dreamcast.Holly.Bindings.cs` jusqu’aux store queues, listes TA et VRAM. Sortir à l’instant d’une écriture qui reprogramme un événement. Comparer les mots envoyés avant d’attribuer un défaut au renderer. Préserver le chemin de reset matériel et distinguer la demande hôte. |
| SH‑4 → FPU → sommets | Dans `Sh4.Ssa.Optimizer.cs` et `Sh4.Compilation.Floating.Conversions.cs`, garder les valeurs visibles aux sorties mémoire, les banques FR et XF, les conversions et le mode d’arrondi FPSCR. Traiter FTRV et le produit scalaire en respectant les dépendances. Étudier le coût des appels fréquents après les sorties de domaine. Les relevés de combat n’indiquent aucune reprise protégée. |
| Holly → image → cadence | Suivre le module interne PowerVR2 à travers Holly, `Dreamcast.Video.Scheduling.cs`, `Dreamcast.Video.Output.cs` et `ManagedCore.Dreamcast.Video.cs`. Séparer rendu, attente de VBlank et copie ligne par ligne avec son pas réel. Une publication demandée doit correspondre à la bonne image. |
| Horloge → AICA → PCM | `Dreamcast.Audio.Clock.cs` doit consommer les échantillons réellement avancés. Dans AICA, borner ARM7DI par la fin d’échantillon, conserver la cohérence des écritures de RAM sonore et régénérer les données DSP touchées par un changement de programme ou de base. Grouper les voix entre écritures pertinentes, puis comparer le PCM et les IRQ. |
| Supports, entrées et mémoire persistante | `Dreamcast.GdRom.Bus.cs`, `S/Media/Media.Engine.Disc.cs`, `S/Hardware/Maple` et `Dreamcast.Flash.Core.cs`. Séparer préparation des secteurs, statut du lecteur et DMA. Contrôler insertion pendant le fonctionnement, changement de support, réponses Maple et Flash au démarrage. Mesurer attente du support et temps CPU indépendamment. |
| Mode parallèle et arrêt | `Dreamcast.Execution.Worker.cs` et `Managed.Core.Dreamcast.Lifecycle.cs`. Séparer attente volontaire, verrou disputé, pause et reset. Rendre les sessions, terminer les travaux et libérer la surface et les ressources sur leurs propriétaires, y compris en cas d’erreur. |

### 4.3 Z80 et les neuf montages 8 bits

Dans `C/CPU/Zilog/Z80/Instruction/Services/Execution/Dynarec`, le plafond de seize instructions n’est pas une longueur obtenue. SF‑7000 a exécuté 897 833 instructions en 298 041 entrées, soit **3,01 par entrée** sur le contrôle de 120 trames. Identifier le motif de fin dans `Z80.Compilation.Instructions.cs`. Laisser suivre les opérations de la page ED qui ne changent ni la vue ni le flot et dont la progression reste vérifiable. Traiter préfixes, EI, HALT, rafraîchissement et répétitions aux moments observables. Dans `Z80.Compilation.Builder.cs`, séparer les compteurs d’observation de la facturation. Dans `Z80.Dynarec.Memory.Windows.cs` et `Z80.Dynarec.Frontend.cs`, ne reconstruire que les fenêtres touchées lorsque les notifications sont exhaustives.

| Cartes sous `S/Machines` | Entrées à reconstruire et contrôle |
|---|---|
| `Sg1000/SG1000.Board.cs`, `SG1000II.Board.cs` et `SG1000II.Ram.Expansion.Board.cs` | Repartir des miroirs et de la capacité RAM de chaque carte dans ses fichiers `*.Board.Z80.Memory.cs`. Former les plages de programme admissibles et conserver l’ordre des écritures PSG et VDP dans `*.Frame.EightBit.cs`. Contrôler les adresses qui divergent entre les trois montages. |
| `Sc3000/SC3000.Board.cs` | Dans `SC3000.Board.Initialization.cs` et `SC3000.Board.Z80.Ports.cs`, séparer mémoire linéaire et lectures de ports. Borner par clavier, cassette, demande vidéo et changement de sélection. |
| `Sf7000/SF7000.Board.cs` | Dans `Sf7000.Board.Hardware.cs` et `Sf7000.Disk.Timing.cs`, dissocier l’IPL de la RAM recouverte. Invalider les alias au retrait de l’IPL. Comparer rotation, requête de données, interruption du lecteur et première lecture du programme en RAM. |
| `MarkIII/MarkIII.Board.cs`, `MasterSystem/MasterSystem.Board.cs` et `MasterSystemII.Board.cs` | Dans les routes Z80 et `*.Frame.EightBit.cs` des trois variantes, borner par changement de cartouche, banque, ligne, port VDP et interruptions. Contrôler les écritures FM et PSG selon le montage et les changements de périphérique, dont la tablette graphique. |
| `GameGear/GameGear.Board.cs` | Dans `GameGear.Board.Z80.Ports.cs` et `GameGear.Frame.EightBit.cs`, séparer le port série, le routage stéréo, le cadrage et le filtrage LCD. Contrôler la fenêtre visible et le PCM gauche et droit. |

### 4.4 Sept montages à 68000 et leurs coprocesseurs

Dans `C/CPU/Motorola/M68000/Execution/Services`, les groupes du 68000 s’enchaînent maintenant sur une tranche bornée par les horloges. `M68000.Compilation.Advance.cs` traite le cas direct. `Cpu68000.cs` traite les cas observables, dont les interruptions retardées. Les mesures par moteur et les limites sont détaillées en section 8.2.

| Cartes sous `S/Machines` | Travaux particuliers |
|---|---|
| `MegaDrive/MegaDrive.Board.cs` et `MegaDriveII.Board.cs` | Dans leurs `*.Frame.MegaDrive.cs` et `*.Board.Z80.Bank.Window.cs`, reconstruire les périodes de propriété du bus et les rendez-vous VDP, FM et PSG. Sur cartouche équipée, suivre `S/Cartridge/Md.Cartridge.cs` puis le SVP jusqu’au SSP1601. Dans `Ssp1601.Compilation.Block.cs`, conserver les groupes valides, retirer les dépendances modifiées et vérifier les échanges de mémoire partagée. |
| `Pico/Pico.Board.cs` | Relier `Pico.Frame.MegaDrive.cs`, `Pico.Board.Hardware.cs` et `Pico.Audio.cs` au 315‑5641. Ce montage exclut le Z80. Vérifier que les routines héritées ne lui donnent aucun travail. Conserver seuils et IRQ de la FIFO, vérifier séparément place disponible, place annoncée, refus de débordement et PCM. |
| `MegaCd/MegaCd.Board.cs` et `MegaCdII.Board.cs` | Examiner les deux 68000, le Z80 et les échanges Word RAM dans chaque `*.Frame.MegaCd.cs`. Regrouper le secondaire dans `Scd.Cpu.Ports.cs` et `Scd.Cpu.Worker.cs` entre changements de propriétaire. Suivre `Cdd.Timing.cs`, `Scd.Cdc.Binding.cs` et `Scd.Mce.Bus.cs` du secteur au LC8951 puis au DMA. Conserver l’audio CD et la cadence du lecteur. |
| `ThirtyTwoX/ThirtyTwoX.Board.cs` | À partir de `Mega32X.Bus.cs` et `Mega32X.Scheduling.cs`, dériver les limites des deux SH7095 des accès partagés, du PWM, du VDP et des signaux du 68000. Les plafonds de 588 ticks maître et 252 cycles SH‑2 ne garantissent pas la longueur utile. Conserver les observateurs de fetch et mesurer la synchronisation avec les deux moteurs. |
| `MegaCd/MegaCdThirtyTwoX.Board.cs` | Combiner les échéances réelles du 32X et du CD dans `MegaCdThirtyTwoX.Frame.MegaCd.cs` et `MegaCdThirtyTwoX.Board.32X.cs`. Contrôler l’ordre simultané d’une requête CD, d’un changement de banque et d’une IRQ SH‑2. Distinguer le temps des quatre processeurs 68000 et SH‑2 du Z80 et des sorties. |

**Autres fichiers SegaEmu.** `Audio`, `Buses`, `Cartridge`, `Media`, `Hardware/Input` et `Services` sont des tronçons des circuits précédents. Suivre aussi leurs constantes, contrats et fabriques. `Hardware/JVS`, `Hardware/RFID` et les descriptions `Atomiswave`, `Naomi`, `Naomi2` et `SystemSp` ne prouvent pas la présence d’une machine lancée. Aucune de ces quatre descriptions ne fournit une carte dans la fabrique actuelle. Ne leur attribuer aucun chiffre de débit.

<a id="acorn"></a>
## 5. AcornEmu — partir de la carte qui possède le bus

Les 21 modèles du tableau de comparaison comprennent des variantes de processeur. Suivre `A/Dictionaries/Model.Catalog.cs`, `A/Factories/AcornEmuMachineFactory.cs`, `A/Functions` et `A/Services/Emulator.Core.cs` jusqu’à la carte effectivement créée. Conserver les clés indépendantes de `Mos.6502.Execution.Functions.cs`, `Motorola.6809.Execution.Functions.cs` et `Intel.80186.Execution.Functions.cs`. Les extensions, mémoire et périphériques actifs font partie du scénario.

### 5.1 6502 — deux obstacles à traiter ensemble

Dans `C/CPU/MOS/MCS6500/6502`, `Mos.6502.cs` et `Mos.6502.Clock.cs` permettent un appel par phase. `Mos.6502.Dynarec.Control.cs` et `Mos.6502.Dynarec.Frontend.cs` peuvent donc aboutir à `RunOnePhase`. Dans `Mos.6502.Compilation.Capture.cs`, même une demande groupée retombe sur `CompilePhase` si le premier octet ne peut être lu sans effet. Modifier uniquement le plafond de longueur ne corrige aucun de ces deux chemins.

| Famille | Mode actuel | Reconstruction |
|---|---|---|
| System 1 à 4 avec 6502, Atom, Electron | Pilotage par `Step` et absence de vue de code dédiée | Séparer la lecture sans effet de la transaction réelle. Déterminer le prochain événement de carte et y borner la suite émise. |
| System 5 | Horloges matérielles et périodes privées | Exploiter les fenêtres déjà identifiées, sans modifier la phase du prochain accès externe. |
| BBC A et B | `RunInstructionsWhile` et lecture possible hors E/S | Étendre seulement les chemins où les effets sont connus. Respecter les restrictions des extensions et de la cassette directe. |
| B+, B+128 et les cinq Master | Même exécution groupée, sept `TryReadCode` qui refusent systématiquement | Fournir les plages du modèle actif et leur identité. Garder les phases de données nécessaires, même pour du code lu directement. |

Le décodeur produit une séquence de calculs et les phases que l’extérieur doit voir. Le bus de la carte détermine quelles adresses peuvent être examinées sans déclencher ces phases. Un bloc ne peut ni effacer une lecture factice observable par un périphérique ni déplacer une écriture en dehors de son cycle. Vérifier la dernière instruction à cheval sur une page, une IRQ au milieu d’un accès étiré, une écriture dans le code à venir et la dernière phase de trame.

### 5.2 System, Atom et Electron

| Carte dans `A/Machines` | Remplacement et contrôle |
|---|---|
| `AcornSystem/Acorn.System1.Board.cs` | Dans `Acorn.System1.Board.Bus.cs`, donner au processeur les plages stables entre deux événements du clavier, du port et de l’afficheur. Mesurer le temps hôte par seconde émulée et les transitions affichées. Aucune cadence vidéo artificielle. |
| `Acorn.System2.Board.cs` | Dans `Acorn.System2.Board.Bus.cs`, borner la suite par les accès cassette, clavier et affichage. Produire un rejeu reproductible pour la ligne absente du tableau de référence. |
| `Acorn.System3.Board.cs` | Dans `Acorn.System3.Board.Bus.cs`, séparer les accès RAM et les effets du VIA, de la vidéo et du contrôleur de disquette. Contrôler une écriture vidéo entre deux lectures CPU. |
| `Acorn.System3.M6809.Board.cs` | La variante 6809 emploie `Step`. Dans `Motorola.6809.Dynarec.Frontend.cs`, remplacer l’export et le retour `Stop` systématiques par une sortie à la frontière requise. Conserver les deux piles, l’adressage indexé, les drapeaux et IRQ, FIRQ et NMI. |
| `Acorn.System4.Board.cs` | Dans `Acorn.System4.Board.Bus.cs`, résoudre RAM, ROM et zones sélectionnées à partir du décodeur propre à cette carte. Vérifier le chargement complet d’un programme, la vidéo et les fronts du lecteur. |
| `Acorn.System5.Board.cs` | Dans `Acorn.System5.Board.Private.Clock.cs`, `Acorn.System5.Board.Clock.cs` et `Acorn.System5.Cpu.Bus.cs`, prolonger les périodes éligibles de `TryRunPrivateClockPrefix` jusqu’au premier changement de ligne, VIA, bande ou disquette. Conserver les phases et l’ordre des fronts. |
| `AcornAtom/Atom.Board.cs` | Coordonner `Atom.Board.Bus.cs`, `Atom.Board.Clock.cs` et `Atom.Video.cs`. Tirer les plages du décodeur et rendre la main avant tout effet cassette, vidéo, clavier ou changement de sélection. Comparer les lignes et la première transition audio. |
| `AcornElectron/Electron.Board.cs` | Dans `Electron.Board.Bus.cs` et `Electron.Board.Ram.cs`, distinguer ROM stable, RAM partagée et fenêtres ULA. Maintenir les attentes de RAM, les écritures de palette et les interruptions observées. |

### 5.3 BBC Micro, Master et Tube

| Montage et fichier | Correction spécifique |
|---|---|
| `BbcMicro.ModelA.Board.Code.cs` et `BbcMicro.ModelB.Board.Code.cs` | Conserver les lectures admissibles et les états de fin de cycle VIA. Distinguer une tentative de chargement direct de cassette de la voie courante. Vérifier l’alias RAM et la même adresse logique après commutation de ROM latérale. |
| `BbcMicro.ModelBPlus.Board.Code.cs` et `BbcMicro.ModelBPlus128.Board.Code.cs` | Déduire les plages de la banque sélectionnée et de la vue CPU de la RAM écran. Refaire la sélection après écriture de commande. Pour le 128, tester également une banque latérale modifiable. |
| `BbcMaster.128.Board.Code.cs`, `BbcMaster.Compact.Board.Code.cs` et `BbcMaster.ET.Board.Code.cs` | Définir les vues par variante avec sa RAM privée, ses ROM, son écran et ses périphériques présents. Invalider les zones touchées par les sélections mémoire. Vérifier l’accès de l’ULA pendant une modification de vue CPU. |
| `BbcMaster.512.Board.Code.cs` et `BbcMaster.512.Board.Execution.cs` | Séparer moteur hôte et moteur 80186. Dans `BbcMaster.512.Coprocessor.Board.cs` et `Cpu.80186.Dynarec.Frontend.cs`, supprimer le transfert complet d’état par instruction. Borner par E/S, interruption, DMA, écriture de code et progression interruptible des chaînes. Comparer les quatre couples de moteurs sur les mêmes échanges Tube. |
| `BbcMaster.Turbo.Board.Code.cs` et `BbcMaster.Turbo.Board.Execution.cs` | Dans `BbcMaster.Turbo.Coprocessor.Board.cs`, utiliser la cible d’horloge du 65C102. Compter séparément progression hôte et coprocesseur, en conservant la sélection offerte par la carte. Vérifier l’ordre des octets, FIFO, drapeaux et réveils Tube. |
| `BbcMaster.512.Board.Worker.cs` et `BbcMaster.Turbo.Board.Worker.cs` | Les deux sites envoient `Dispatch(1)` puis attendent dans le même tick. Construire une tranche de calcul indépendant et conserver l’échange bloquant à la première requête Tube. Ne lancer un worker que pour du travail qui peut effectivement avancer. Mesurer le recouvrement et le temps bloqué séparément. |

### 5.4 ARM26 et contrôleurs mémoire

Les cartes `Archimedes.Board.cs` et `A3000.Board.cs` montent l’ARM2. `Archimedes.Arm3.Board.cs` et `A3000.Arm3.Board.cs` montent l’ARM3. Les composants externes communiquent par la carte. Les fichiers `A3010.Board.cs`, `A3020.Board.cs` et `A4000.Board.cs` passent par l’ARM250 dont les modules MEMC, IOC et VIDC restent intégrés. Comparer chaque montage avec sa propre mémoire et ses propres périphériques.

1. **Exécution.** Dans `C/CPU/ARM/Common/ARM26`, `Arm26.Dynarec.State.cs` fait intervenir les deux mots en vol dans la variante. Valider ces deux mots à l’entrée, avec la bonne vue et les droits. Préserver la valeur déjà préchargée même si la RAM a changé entre-temps. Ne pas traiter une branche ordinaire comme une modification de mémoire.
2. **Capture.** `Arm26.Dynarec.Translation.cs` consomme directement les deux mots en vol. L’ancien observateur copiait les préfixes des seuls pas réinterprétés. Le chemin natif ordinaire ne les alimentait jamais. Le stockage de travail sans second lecteur a été supprimé. Pour dépasser deux mots, il faut établir la vue de code accessible sans consommer d’accès au bus, y compris les droits et le cache ARM3.
3. **Retrait.** Dans `Arm26.Dynarec.Services.cs` et `Arm26.Dynarec.Frontend.cs`, séparer écart de PC, changement de mot et perte de la vue. Ne retirer que les dépendances effectivement invalidées. Éprouver le changement de privilège, les abandons préchargés, les registres bancarisés, IRQ et FIQ. Sur ARM3 inclure le cache et le coprocesseur.
4. **Machine.** Dans les `*.Board.Bus.cs`, `Arm250.Board.Bus.cs` et `Arm250.Board.Peripherals.cs` de chaque modèle, calculer la prochaine activité de rafraîchissement, DMA, VIDC, IOC, clavier, série, disque et CMOS. Remplacer les avances unitaires sans événement par une avance équivalente. Conserver le premier cycle où une lecture de registre, un échantillon ou une ligne d’image diffère.

### 5.5 Services raccordés

Pour les familles précédentes, reconstituer `A/Services/Emulator.Core.Disks.cs` et `Emulator.Core.Hard.Disks.cs` jusqu’à `Intel8271.Drive.Clock.cs`, `Wd1770.Drive.Rotation.cs` et aux contrôleurs propres à la carte. Distinguer lecture de piste, phase de rotation, changement de média et sauvegarde des données. Dans `Analog.Tape.cs`, `Econet.Transport.cs`, `Emulator.Core.Keyboard.cs` et les services de son mécanique, consommer le prochain événement utile sans rejouer les intervalles inactifs. Contrôler `Emulator.Core.State.cs` sur une reprise au milieu d’un transfert, sans réutiliser de pointeur ou de liaison native d’une autre instance.

<a id="puces"></a>
## 6. Répertoire des fichiers et des effets à préserver

Les **102 entrées** ci-dessous répartissent les 2 976 sources de Chips une seule fois, y compris les contrats, tables, exceptions et modules intégrés. Une ligne désigne un ensemble de fichiers, parfois plusieurs révisions d’un composant. Le total de chaque ligne exclut les sous-dossiers ayant leur propre ligne. Les liens ciblent les fichiers où commencer. Le nombre de sources indique l’étendue à couvrir, sans prétendre que chaque ligne de code a été validée.

Pour chaque ensemble, reconstruire le trajet entre le premier appel et son dernier effet, puis vérifier les dépendances en sens inverse. Les profils immuables, tables correctes et calculs déjà minimaux peuvent aboutir à une solution identique. Pour une unité sans programme, la question est le prochain changement observable. Pour une unité programmable, inclure aussi capture, exécution, interruption et reprise. L’ordre de réalisation est celui de la section 7. Chaque décision indique le travail changé ou la raison de conserver une opération. Les contrôles indiqués à l’impératif définissent la vérification à effectuer. Seuls les résultats de la section 8 sont mesurés.

### 6.1 Racine

| Dossier dans C et fichiers de départ | Sources | Circuit ou usage | Travail et condition de validité |
|---|---:|---|---|
| `.` · [Global.Usings.cs](../src/RetroMediaLab.Chips/Global.Usings.cs) | 1 | Imports du projet | Garder les imports génériques du projet. Aucune opération par instruction et aucune dépendance vers une carte ne sont nécessaires ici. **Décision.** Les directives `using` n’émettent aucune instruction. Fichier identique. |

### 6.2 Audio et rééchantillonnage

| Dossier dans C et fichiers de départ | Sources | Circuit ou usage | Travail et condition de validité |
|---|---:|---|---|
| `Audio/Common/Resampling` · [BandLimitedBuffer.cs](../src/RetroMediaLab.Chips/Audio/Common/Resampling/Services/BandLimitedBuffer.cs) | 5 | PSG, PCM, PWM et autres sources Sega | Réemployer le tampon de rééchantillonnage et avancer entre deux variations. Conserver fraction de phase, niveau continu, impulsions et reste en fin de trame. **Décision.** `AddDelta` représente un changement de niveau. `MixSamples` consomme la réponse déjà accumulée. Une sortie muette ne permet pas de jeter la queue du filtre. |
| `Audio/Ricoh/RF5C164` · [Rf5c164.Audio.cs](../src/RetroMediaLab.Chips/Audio/Ricoh/RF5C164/Services/Rf5c164.Audio.cs), [Rf5c164.Memory.cs](../src/RetroMediaLab.Chips/Audio/Ricoh/RF5C164/Services/Rf5c164.Memory.cs) | 7 | Mega-CD, RF5C164 | Regrouper les sorties PCM entre variations de pas, de banque et marqueur de boucle. Comparer position, volume et écriture de RAM pendant le son. **Décision.** `WriteWaveRam` peut changer le prochain marqueur lu par `GenerateSamples`. Le 68000 secondaire reste le point de remise des écritures. |
| `Audio/Sega/315-5641` · [Sega3155641.Fifo.cs](../src/RetroMediaLab.Chips/Audio/Sega/315-5641/Services/Sega3155641.Fifo.cs), [Sega3155641.Timing.cs](../src/RetroMediaLab.Chips/Audio/Sega/315-5641/Services/Audio/Sega3155641.Timing.cs) | 13 | Pico, 315-5641 | Dater la prochaine consommation FIFO et le franchissement de seuil. Contrôler 64 octets stockables, statut maximal 63, octet final, débordement et IRQ. **Décision.** Les indices de `Push` et `Pop` comptent les places physiques. La valeur de statut plafonnée ne définit pas la capacité de stockage. |
| `Audio/TexasInstruments/SN76489A` · [Sn76489A.Pins.cs](../src/RetroMediaLab.Chips/Audio/TexasInstruments/SN76489A/Services/Sn76489A.Pins.cs), [Sn76489A.Audio.cs](../src/RetroMediaLab.Chips/Audio/TexasInstruments/SN76489A/Services/Audio/Sn76489A.Audio.cs) | 13 | BBC, SN76489A autonome | Traiter les changements de broches et le prochain front utile. Vérifier état du bruit et fronts READY sur le bus BBC. Garder la puce autonome. **Décision.** `ReceiveClock` et `AdvanceTo` amènent le niveau à la date d’observation. `UpdateOutput` garde la transition électrique du composant autonome. |
| `Audio/TexasInstruments/SN764xx` · [Sn764xx.Timing.cs](../src/RetroMediaLab.Chips/Audio/TexasInstruments/SN764xx/Services/Audio/Sn764xx.Timing.cs), [Sn764xx.Noise.cs](../src/RetroMediaLab.Chips/Audio/TexasInstruments/SN764xx/Services/Audio/Sn764xx.Noise.cs) | 11 | `Sound.Unit.cs:55–65`, profils SG-1000 | Fixer le profil à la construction. Comparer le premier basculement des diviseurs, le bruit et la sortie après écriture de volume. Ne pas importer le PSG interne du VDP. **Décision.** `UpdateNoise` dépend de la suite des transitions. Garder le décalage résiduel au passage de `EndFrame`. |
| `Audio/Yamaha/AICA` · [Aica.Sound.Generator.Mixer.cs](../src/RetroMediaLab.Chips/Audio/Yamaha/AICA/Modules/SoundGenerator/Services/Aica.Sound.Generator.Mixer.cs), [Aica.Dsp.Compilation.Frontend.cs](../src/RetroMediaLab.Chips/Audio/Yamaha/AICA/Modules/Dsp/Services/Aica.Dsp.Compilation.Frontend.cs), [Arm7Di.Dynarec.Execution.cs](../src/RetroMediaLab.Chips/Audio/Yamaha/AICA/Modules/ARM/ARM7DI/Services/Dynarec/Arm7Di.Dynarec.Execution.cs) | 152 | Dreamcast, AICA | Bornes séparées pour ARM7DI, SoundGenerator, DSP et timers. Arrêter un lot sur une écriture visible de RAM sonore. Recalculer les adresses DSP après changement de base. Vérifier compteurs, IRQ et PCM. **Décision.** `Arm7Di.Dynarec.Frontend.cs` protège l’état stable une fois. Le DSP peut changer de vue. Les compteurs et le PCM de la Dreamcast contrôlent le parcours intégré. |
| `Audio/Yamaha/SCSP` · [Scsp.Sound.Clock.cs](../src/RetroMediaLab.Chips/Audio/Yamaha/SCSP/Services/Scsp.Sound.Clock.cs), [Scsp.Dma.cs](../src/RetroMediaLab.Chips/Audio/Yamaha/SCSP/Modules/Dma/Services/Scsp.Dma.cs), [Scsp.Dsp.Compilation.Frontend.cs](../src/RetroMediaLab.Chips/Audio/Yamaha/SCSP/Modules/Dsp/Services/Scsp.Dsp.Compilation.Frontend.cs) | 112 | Saturn, SCSP | Grouper les voix entre écritures de registres. Distinguer DMA, horloge d’échantillon, DSP et échanges avec le 68000. Contrôler la fin du programme et le dernier échantillon avant IRQ. **Décision.** `ExecuteScspCycles` entraîne le mixage et les interruptions. L’horloge ne dépend pas du nombre d’entrées du 68000. Son ordonnanceur reçoit les mêmes cycles après regroupement. |
| `Audio/Yamaha/YM2413` · [Ym2413.Cycle.cs](../src/RetroMediaLab.Chips/Audio/Yamaha/YM2413/Cycle/Services/Ym2413.Cycle.cs), [Ym2413.Sample.Timing.cs](../src/RetroMediaLab.Chips/Audio/Yamaha/YM2413/Sample/Services/Ym2413.Sample.Timing.cs) | 64 | Sega 8 bits avec FM | Séparer exécution par cycle et production par échantillon. Garder rythme, enveloppes, percussion et écritures intermédiaires. Comparer une même suite de registres datés pour chaque mode pris en charge. **Décision.** `AdvanceSynthesisState` doit garder la phase entre deux écritures d’opérateurs. Un reset invalide la projection. |
| `Audio/Yamaha/YM2612` · [Ym2612.Audio.cs](../src/RetroMediaLab.Chips/Audio/Yamaha/YM2612/Services/Ym2612.Audio.cs), [Ym2612.Timers.cs](../src/RetroMediaLab.Chips/Audio/Yamaha/YM2612/Services/Ym2612.Timers.cs) | 40 | Mega Drive et extensions avec YM2612 | Produire les segments FM jusqu’au premier timer, changement DAC ou écriture d’opérateur. Vérifier les intervalles silencieux sans perdre l’avancement des phases. **Décision.** `WriteTimerControl` peut démarrer, arrêter ou acquitter un timer avant le prochain bloc de `Update`. Le timer garde sa date propre. |
| `Audio/Yamaha/YM3438` · [Ym3438.Timing.cs](../src/RetroMediaLab.Chips/Audio/Yamaha/YM3438/Services/Ym3438.Timing.cs), [Ym3438.Channel.Output.cs](../src/RetroMediaLab.Chips/Audio/Yamaha/YM3438/Services/Synthesis/Ym3438.Channel.Output.cs) | 33 | Profil YM3438 | Réutiliser les valeurs de canaux jusqu’au changement observable. Préserver les différences du modèle, la cadence et la saturation de sortie. **Décision.** `OPN2_Clock` et `OPN2_ChOutput` se partagent la phase. Une valeur de sortie constante ne signifie pas que le canal a cessé d’avancer. |
| `Audio/YueXin/YX5200` · [Yx5200.Playback.Track.cs](../src/RetroMediaLab.Chips/Audio/YueXin/YX5200/Services/Playback/Yx5200.Playback.Track.cs), [Yx5200.Uart.Receive.cs](../src/RetroMediaLab.Chips/Audio/YueXin/YX5200/Services/Uart/Yx5200.Uart.Receive.cs) | 49 | Cartouche avec YX5200 | Piloter les événements UART et la fin de piste par date. Contrôler commande partielle, état de lecture et arrêt. N’imputer ce travail qu’à une cartouche équipée. **Décision.** La sélection dans `LoadTrack` change au décodage de la commande UART. Garder la lecture de piste hors de la réception d’un bit. |

### 6.3 Mécanismes communs

| Dossier dans C et fichiers de départ | Sources | Circuit ou usage | Travail et condition de validité |
|---|---:|---|---|
| `Common/Diagnostics` · [Chip.Exception.cs](../src/RetroMediaLab.Chips/Common/Diagnostics/Contracts/Chip.Exception.cs) | 3 | Erreurs de puces | Construire identifiant et exception au moment de la faute. Garder les chemins normaux sans construction de chaînes. Vérifier le code d’erreur et le contexte transmis. **Décision.** Le catalogue produit l’identifiant d’une erreur à sa remontée. Les compteurs facultatifs sont séparés du débit public. |
| `Common/Dynarec` · [Dynarec.Native.Execution.cs](../src/RetroMediaLab.Chips/Common/Dynarec/Runtime/Execution/Dynarec.Native.Execution.cs), [Dynarec.Native.Translation.cs](../src/RetroMediaLab.Chips/Common/Dynarec/Runtime/Execution/Dynarec.Native.Translation.cs), [Dynarec.Binding.Domain.cs](../src/RetroMediaLab.Chips/Common/Dynarec/Runtime/Dynarec.Binding.Domain.cs) | 132 | Unités programmables | Appliquer G1 à G4, y compris les trois émetteurs et les règles ABI. Distinguer une cible absente du domaine courant d’une traduction absente de tout le cache. **Décision.** `Dynarec.Native.Execution.cs` conserve le domaine courant. Les trois émetteurs pointent la case révocable de la cible constante. Coûts selon la géométrie en 8.2. |
| `Common/Memory` · [Memory.Burst32.cs](../src/RetroMediaLab.Chips/Common/Memory/Contracts/Memory.Burst32.cs), [Byte.Page.Map.cs](../src/RetroMediaLab.Chips/Common/Memory/Services/Byte.Page.Map.cs), [Memory.Access.Word.Swapped.cs](../src/RetroMediaLab.Chips/Common/Memory/Services/Memory.Access.Word.Swapped.cs) | 6 | Accès directs | Résoudre une plage bornée avec l’ordre de stockage réel. Comparer accès direct, dernier octet, mot non aligné et franchissement vers une fenêtre à effets. **Décision.** `ReadLongWordSwapped` et `WriteLongWordSwapped` opèrent sur la représentation de l’hôte. La carte expose séparément sa vue de code et les lectures du bus. |
| `Common/Multithreading` · [Execution.Worker.Dispatch.cs](../src/RetroMediaLab.Chips/Common/Multithreading/Services/Execution.Worker.Dispatch.cs), [Execution.Group.Session.cs](../src/RetroMediaLab.Chips/Common/Multithreading/Services/Execution.Group.Session.cs) | 24 | Exécution par propriétaire | Remettre une tranche indépendante au propriétaire. Vérifier requête de pause bloquée, arrêt, exclusivité sur mapping et destruction effective. **Décision.** Le budget appartient à la carte. La séquence publiée identifie le résultat qu’une seule attente peut consommer. Voir 8.2. |
| `Common/Registers` · [Register16.cs](../src/RetroMediaLab.Chips/Common/Registers/Contracts/Register16.cs) | 2 | RF5C164 et MCE | Préserver le stockage par valeur et le masquage de l’octet opposé. Toute logique de registre à effets reste dans son circuit. **Décision.** `Register16` est une valeur. Les deux écritures d’octet masquent la moitié modifiée et gardent l’autre. Aucun annuaire ni routage ne participe à cet accès. |

### 6.4 Contrôleurs, bus et modules intégrés

| Dossier dans C et fichiers de départ | Sources | Circuit ou usage | Travail et condition de validité |
|---|---:|---|---|
| `Controllers/Adaptec/AIC010` · [Aic010.Sequencer.Clock.cs](../src/RetroMediaLab.Chips/Controllers/Adaptec/AIC010/Modules/Sequencer/Services/Aic010.Sequencer.Clock.cs), [Aic010.Ecc.Byte.cs](../src/RetroMediaLab.Chips/Controllers/Adaptec/AIC010/Modules/Ecc/Services/Aic010.Ecc.Byte.cs) | 32 | Acorn, ensemble ACB4000 | Coordonner horloge du séquenceur et ECC avec le prochain octet du canal. Comparer la première erreur et le résultat de fin de secteur. **Décision.** `FinishByte` fixe le moment où l’ECC peut consommer un octet complet. La table de termes reste locale au circuit et indépendante de la tête du disque. |
| `Controllers/Adaptec/AIC250` · [Aic250.Read.Pipeline.cs](../src/RetroMediaLab.Chips/Controllers/Adaptec/AIC250/Modules/Read/Services/Aic250.Read.Pipeline.cs), [Aic250.Write.Encoder.cs](../src/RetroMediaLab.Chips/Controllers/Adaptec/AIC250/Modules/Write/Services/Aic250.Write.Encoder.cs) | 9 | ACB4000, canal MFM | Grouper les intervalles MFM sans transition observable. Conserver phase de synchronisation, premier bit utile et écriture interrompue. **Décision.** `ClockCell` distingue le bit lu de celui à émettre. La phase du codeur à la reprise appartient au canal. |
| `Controllers/Adaptec/AIC300` · [Aic300.Buffer.cs](../src/RetroMediaLab.Chips/Controllers/Adaptec/AIC300/Services/Buffer/Aic300.Buffer.cs), [Aic300.Host.cs](../src/RetroMediaLab.Chips/Controllers/Adaptec/AIC300/Services/Host/Aic300.Host.cs) | 14 | ACB4000, échange hôte | Transférer seulement ce que le tampon et l’acquittement permettent. Vérifier le changement de direction et le dernier octet remis à l’hôte. **Décision.** `ReadBuffer` et `WriteBuffer` font évoluer le tampon. `PublishHostOutputs` rend la disponibilité visible sur l’interface hôte. |
| `Controllers/Common/Constants` · [Drive.Signal.Constants.cs](../src/RetroMediaLab.Chips/Controllers/Common/Constants/Drive.Signal.Constants.cs) | 1 | Signaux du lecteur | Garder les niveaux et masques du contrat. Vérifier la polarité auprès des producteurs et consommateurs avant toute suppression d’un signal. **Décision.** Les constantes décrivent les niveaux du lecteur. Elles ne planifient ni recherche de piste ni transfert. |
| `Controllers/Common/Interfaces` · [IDisk.Sector.cs](../src/RetroMediaLab.Chips/Controllers/Common/Interfaces/IDisk.Sector.cs), [IDisk.Sectors.cs](../src/RetroMediaLab.Chips/Controllers/Common/Interfaces/IDisk.Sectors.cs), [IDrive.Signals.cs](../src/RetroMediaLab.Chips/Controllers/Common/Interfaces/IDrive.Signals.cs) | 3 | Contrats de secteurs et de lecteur | Décrire les limites de secteur et le moment des signaux du lecteur. Confier le format et le support aux couches qui les détiennent. **Décision.** Les contrats transmettent secteur, collection et signaux. Les octets de fichier arrivent par la carte. |
| `Controllers/Fujitsu/MCE` · [Mce.Dma.Word.Ram.cs](../src/RetroMediaLab.Chips/Controllers/Fujitsu/MCE/Services/Dma/Mce.Dma.Word.Ram.cs), [Mce.Graphics.Update.cs](../src/RetroMediaLab.Chips/Controllers/Fujitsu/MCE/Services/Graphics/Mce.Graphics.Update.cs) | 49 | Mega-CD, MCE | Arrêter une copie DMA ou une ligne de transformation au changement de propriété de Word RAM. Comparer destination, pas, fin et IRQ. **Décision.** Les transferts `DmaWordRam1` dépendent du détenteur de la banque. La fin de travail du 68000 secondaire publie son instant effectif avant la reprise côté hôte. |
| `Controllers/Hitachi/HDC` · [Hd63463.Dma.cs](../src/RetroMediaLab.Chips/Controllers/Hitachi/HDC/HD63463/Services/Dma/Hd63463.Dma.cs), [Hd63463.Seek.cs](../src/RetroMediaLab.Chips/Controllers/Hitachi/HDC/HD63463/Services/Seeking/Hd63463.Seek.cs) | 87 | HD63463, machines ARM avec disque correspondant | Exploiter les échéances de déplacement et de DMA du HD63463. Vérifier premier secteur, fin de transfert, statut et commande interrompue. **Décision.** `BeginSeek` programme la recherche. `DmaDone` marque un autre événement. L’un ne peut tenir lieu d’acquittement de l’autre. |
| `Controllers/Hitachi/SMPC` · [Smpc.Timing.cs](../src/RetroMediaLab.Chips/Controllers/Hitachi/SMPC/Services/Timing/Smpc.Timing.cs), [Smpc.Clock.cs](../src/RetroMediaLab.Chips/Controllers/Hitachi/SMPC/Services/Clock/Smpc.Clock.cs) | 31 | Saturn | Traiter l’instant de changement d’horloge et la réponse INTBACK dans le même ordre que les commandes. Contrôler les entrées avant et après activation de l’esclave. **Décision.** `SetTiming` et `ChangeClock` modifient la base de temps de `Execute`. INTBACK est contrôlé au rejeu Saturn. |
| `Controllers/Hitachi/YGR` · [Ygr019a.Fifo.Wait.cs](../src/RetroMediaLab.Chips/Controllers/Hitachi/YGR/YGR019A/Services/Fifo/Ygr019a.Fifo.Wait.cs), [Ygr019a.Interrupt.cs](../src/RetroMediaLab.Chips/Controllers/Hitachi/YGR/YGR019A/Services/Interrupts/Ygr019a.Interrupt.cs) | 23 | Saturn, YGR019A en mode bas niveau | Suspendre le consommateur seulement jusqu’au prochain changement de FIFO du YGR019A. Vérifier les octets déjà servis au SH‑1 et le réveil sur interruption. **Décision.** `CheckFifoWait` borne l’attente par la place disponible. Le secteur n’est signalé qu’à sa terminaison. |
| `Controllers/Intel/FDC` · [Intel8271.Serial.Read.Search.cs](../src/RetroMediaLab.Chips/Controllers/Intel/FDC/8271/Services/Serial/Read/Intel8271.Serial.Read.Search.cs), [Intel8271.Timing.cs](../src/RetroMediaLab.Chips/Controllers/Intel/FDC/8271/Services/Timing/Intel8271.Timing.cs) | 67 | Acorn avec 8271 | Rejoindre la prochaine marque de piste du 8271 tout en gardant phase, index, contrôle CRC et demande d’octet. Éprouver le cas de donnée perdue. **Décision.** `SerialIndexPulse` peut interrompre `SerialNextSector`. Garder la phase fractionnaire de la conversion de temps. |
| `Controllers/NEC/FDC` · [Upd765.Timing.Advance.cs](../src/RetroMediaLab.Chips/Controllers/NEC/FDC/UPD765/Common/Services/Timing/Upd765.Timing.Advance.cs), [Upd765.Transfer.cs](../src/RetroMediaLab.Chips/Controllers/NEC/FDC/UPD765/Common/Services/Transfers/Upd765.Transfer.cs), [Upd765A.cs](../src/RetroMediaLab.Chips/Controllers/NEC/FDC/UPD765/UPD765A/Services/Upd765A.cs) | 95 | SF7000, famille µPD765 | Mutualiser les phases communes du µPD765. Vérifier la variante A du SF‑7000, requête de données, écriture, résultat final et comportement des autres révisions séparément. **Décision.** `Advance` détermine quand `ConsumeWrite` peut recevoir l’octet suivant. `FinishSector` est une limite de commande sur le SF‑7000. |
| `Controllers/NEC/Holly` · [Holly.Maple.Dma.Transfer.cs](../src/RetroMediaLab.Chips/Controllers/NEC/Holly/Services/Maple/Holly.Maple.Dma.Transfer.cs), [Holly.Pvr.Dma.Transfer.cs](../src/RetroMediaLab.Chips/Controllers/NEC/Holly/Services/Pvr/Holly.Pvr.Dma.Transfer.cs), [Pvr.Dx11.Renderer.cs](../src/RetroMediaLab.Chips/Controllers/NEC/Holly/Modules/PowerVR2/Direct3D11/Pvr.Dx11.Renderer.cs) | 217 | Dreamcast, Holly et PowerVR2 | Distinguer DMA Maple, DMA PVR, interruptions, listes TA et rendu du PowerVR2 intégré. Contrôler mots, pas vidéo et délai de publication à travers l’API de Holly. **Décision.** Les DMA Maple et PVR ont des notifications séparées. La publication contrôlée conserve l’image fournie. Les écarts de pixels avant publication restent à résoudre. |
| `Controllers/Sanyo/LC8951` · [Lc8951.Decoder.Ram.cs](../src/RetroMediaLab.Chips/Controllers/Sanyo/LC8951/Services/Decoder/Lc8951.Decoder.Ram.cs), [Lc8951.Dma.Update.cs](../src/RetroMediaLab.Chips/Controllers/Sanyo/LC8951/Services/Dma/Lc8951.Dma.Update.cs) | 49 | Mega-CD | Réutiliser le tampon et borner par son rebouclage, la demande DMA et le secteur. Comparer en-tête, correction de données, destination et fin de transfert. **Décision.** `cdc_dma_update` consomme les données du décodeur avec sa propre échéance. Le regroupement des notifications du Mega CD s’arrête quand le DMA reprend. |
| `Controllers/Sega/315-5818` · [Sega3155818.Pwm.Fifo.cs](../src/RetroMediaLab.Chips/Controllers/Sega/315-5818/Services/Pwm/Sega3155818.Pwm.Fifo.cs), [Sega3155818.Pwm.Timing.cs](../src/RetroMediaLab.Chips/Controllers/Sega/315-5818/Services/Pwm/Sega3155818.Pwm.Timing.cs) | 9 | 32X, PWM | Calculer le prochain changement PWM à partir du débit et des FIFO. Vérifier routage gauche et droite, consommation finale et requête de transfert. **Décision.** `Push` ajoute une valeur à la FIFO. `UpdateAtMasterClockThirds` détermine la consommation effective. Une même durée ne donne pas les mêmes demandes si la FIFO change. |
| `Controllers/Sega/315-6137` · [Sega3156137.cs](../src/RetroMediaLab.Chips/Controllers/Sega/315-6137/Services/Sega3156137.cs) | 3 | Dreamcast, pont modem | Ne décoder les accès modem qu’au moment de la transaction. Vérifier le reset, la largeur et la sélection du registre réellement atteint. **Décision.** `ReadRegister` et `WriteRegister` sont déjà déclenchés par une transaction. Une boucle supplémentaire au repos serait sans entrée. |
| `Controllers/Sega/GAPS` · [Gaps.Dma.Read.cs](../src/RetroMediaLab.Chips/Controllers/Sega/GAPS/Services/Dma/Gaps.Dma.Read.cs), [Gaps.Dma.Write.cs](../src/RetroMediaLab.Chips/Controllers/Sega/GAPS/Services/Dma/Gaps.Dma.Write.cs) | 17 | Dreamcast, BBA | Borner les copies par fenêtre PCI et changement de descripteur. Comparer adresses, fin de rafale et IRQ via la carte. **Décision.** Les deux directions du DMA ont une voie contiguë et une voie avec rebouclage. Conserver la coupure à l’adresse de retour. |
| `Controllers/Sega/SVP` · [Ssp1601.Compilation.Block.cs](../src/RetroMediaLab.Chips/Controllers/Sega/SVP/Modules/Samsung/SSP1601/Services/Dynarec/Ssp1601.Compilation.Block.cs), [Svp.Memory.cs](../src/RetroMediaLab.Chips/Controllers/Sega/SVP/Services/Svp.Memory.cs) | 15 | Cartouche SVP, SSP1601 | Conserver le SSP1601 interne au SVP. Valider le programme modifiable par plage et le solde de cycles à chaque accès partagé. **Décision.** `Svp.Memory.cs` signale les mots réellement modifiés. Le frontal ne retire que les dépendances touchées à la frontière sûre. |
| `Controllers/WesternDigital/WD177x` · [Wd177x.Timing.Event.cs](../src/RetroMediaLab.Chips/Controllers/WesternDigital/WD177x/Services/Timing/Wd177x.Timing.Event.cs), [Wd177x.Read.Channel.Timing.cs](../src/RetroMediaLab.Chips/Controllers/WesternDigital/WD177x/Services/Serial/Read/Wd177x.Read.Channel.Timing.cs) | 41 | WD1770 et WD1772 Acorn | Exploiter l’échéance WD1770 ou WD1772 de recherche et de lecture. Comparer index, écriture, marque, erreur CRC, DRQ et fin de commande. **Décision.** `ClocksUntilWork` borne le canal jusqu’à `TimerFinished`. Une nouvelle commande rend la projection antérieure caduque. |
| `Controllers/Yamaha/SCU` · [Scu.Dma.Bus.cs](../src/RetroMediaLab.Chips/Controllers/Yamaha/SCU/Services/Dma/Scu.Dma.Bus.cs), [Scu.Dsp.Native.Runtime.cs](../src/RetroMediaLab.Chips/Controllers/Yamaha/SCU/Services/Dsp/Compilation/Scu.Dsp.Native.Runtime.cs) | 62 | Saturn, SCU | Séparer arbitrage, DMA et DSP de la SCU. Garder les groupes du DSP jusqu’à branchement, changement de banque, événement DMA ou fin de programme. **Décision.** Le DSP exécute son programme et peut changer de contexte. Les accès du DMA dépendent du bus identifié par `GetBusType`. Les deux ont des contraintes distinctes. |

### 6.5 Unités programmables et bus

| Dossier dans C et fichiers de départ | Sources | Circuit ou usage | Travail et condition de validité |
|---|---:|---|---|
| `CPU/ARM/ARM250` · [Arm250.Cpu.cs](../src/RetroMediaLab.Chips/CPU/ARM/ARM250/Services/Ports/Arm250.Cpu.cs), [Arm250.Memc.cs](../src/RetroMediaLab.Chips/CPU/ARM/ARM250/Services/Memory/Arm250.Memc.cs), [Arm250.Vidc.Fifo.cs](../src/RetroMediaLab.Chips/CPU/ARM/ARM250/Services/Video/Arm250.Vidc.Fifo.cs) | 32 | A3010, A3020, A4000 | Faire évoluer en interne les échéances CPU, MEMC, IOC et VIDC de l’ARM250. Vérifier la première lecture après DMA et rafraîchissement. Conserver l’API externe de la puce. **Décision.** Le chemin ARM26 de 8.2 est utilisé par le CPU intégré. MEMC, IOC et VIDC restent atteints par le propriétaire ARM250. |
| `CPU/ARM/ARM3` · [Arm3.Cache.Access.cs](../src/RetroMediaLab.Chips/CPU/ARM/ARM3/Services/Cache/Arm3.Cache.Access.cs), [Arm3.Cache.Fill.cs](../src/RetroMediaLab.Chips/CPU/ARM/ARM3/Services/Cache/Arm3.Cache.Fill.cs) | 5 | Archimedes et A3000 ARM3 | Distinguer accès servi, remplissage, changement de contrôle et invalidation ARM3. Comparer les mots vus du pipeline après modification de la RAM. **Décision.** Le mot observé est celui du pipeline ARM3. Relire la RAM seule ne reconstitue pas le contenu du cache. |
| `CPU/ARM/Common` · [Arm26.Dynarec.Translation.cs](../src/RetroMediaLab.Chips/CPU/ARM/Common/ARM26/Services/Execution/Dynarec/Arm26.Dynarec.Translation.cs), [Arm26.Dynarec.Services.cs](../src/RetroMediaLab.Chips/CPU/ARM/Common/ARM26/Services/Execution/Dynarec/Arm26.Dynarec.Services.cs) | 48 | ARM26 commun, ARM2, ARM3, ARM250 | Traduire depuis le pipeline, revalider chaque mot et retirer ses dépendances. Vérifier R15, exceptions, privilège et un seul échantillonnage des interruptions. **Décision.** `Arm26.Dynarec.Translation.cs` suit les deux mots en vol. L’entrée échantillonne une fois chaque ligne IRQ et FIQ. |
| `CPU/Common/Contracts` · [Cpu.Bus.Control.Signals.cs](../src/RetroMediaLab.Chips/CPU/Common/Contracts/Cpu.Bus.Control.Signals.cs) | 1 | Contrôle de bus CPU | Conserver le sens de chaque signal et sa phase. Exclure les décisions propres au câblage d’une carte. **Décision.** Ces valeurs portent les signaux du bus. Aucun état de cartographie ni travail périodique ne leur revient. |
| `CPU/Common/Interfaces` · [ICpuBus.cs](../src/RetroMediaLab.Chips/CPU/Common/Interfaces/ICpuBus.cs), [ICpuBusCyclePins.cs](../src/RetroMediaLab.Chips/CPU/Common/Interfaces/ICpuBusCyclePins.cs) | 2 | Accès et phases de bus | Distinguer consultation du code sans effet, cycle physique et accès aux données. Vérifier un cycle étiré et une lecture avec acquittement. **Décision.** La consultation sans effet n’est autorisée que sur une fenêtre déclarée par la carte. Les phases observables restent des transferts matériels. |
| `CPU/Hitachi/SH1` · [Sh1.Dynarec.Frontend.cs](../src/RetroMediaLab.Chips/CPU/Hitachi/SH1/SH7034/Modules/SH1/Services/Dynarec/Sh1.Dynarec.Frontend.cs), [Sh7034.Dma.Transfer.cs](../src/RetroMediaLab.Chips/CPU/Hitachi/SH1/SH7034/Modules/Peripherals/Services/DMA/Sh7034.Dma.Transfer.cs) | 55 | SH7034, Saturn CD bas niveau | Regrouper le SH‑1 jusqu’au premier registre interne, transfert ou IRQ observable. Conserver le mot déjà lu et la phase du DMA du SH7034. **Décision.** Le mot acquis sélectionne le corps. `Sh1.Dynarec.Frontend.cs` obtient l’adresse de l’état à chaque exécution car son ancrage prend fin en sortie. |
| `CPU/Hitachi/SH2` · [Sh2.Dynarec.Execution.cs](../src/RetroMediaLab.Chips/CPU/Hitachi/SH2/Common/Services/Dynarec/Sh2.Dynarec.Execution.cs), [Sh2.Compilation.Control.cs](../src/RetroMediaLab.Chips/CPU/Hitachi/SH2/Common/Services/Dynarec/Sh2.Compilation.Control.cs) | 39 | Saturn et 32X | Former les suites décrites en SAT.2 et les boucles de SAT.3. Vérifier slot et reprise sur les deux montages, avec et sans observateur. **Décision.** `Sh2.Dynarec.Execution.cs` forme les suites d’après les mots visibles et les échéances. `Sh2.Polling.cs` garde les effets des tours évités. `Sh2.Compilation.Advance.cs` relit les mots de la cible et débite la suite à l’intérieur de la tranche. Voir les limites chiffrées en 8.2. |
| `CPU/Hitachi/SH4` · [Sh4.Decoder.cs](../src/RetroMediaLab.Chips/CPU/Hitachi/SH4/Sh4.Decoder.cs), [Sh4.Cycles.cs](../src/RetroMediaLab.Chips/CPU/Hitachi/SH4/Sh4.Cycles.cs), [Sh4.Block.Manager.cs](../src/RetroMediaLab.Chips/CPU/Hitachi/SH4/Sh4.Block.Manager.cs) | 159 | Dreamcast | Traiter l’état Issue à l’entrée du bloc, conserver les sorties SSA et la facturation. Comparer TMU, MMU, FPSCR et première commande TA. **Décision.** `Sh4.Compilation.Compiler.cs` sépare PC invité, historique du débit et préfixe. L’adresse matérielle et le temps débité restent ceux du SH‑4. |
| `CPU/Hitachi/SH7095` · [Sh7095.Compilation.Mapping.cs](../src/RetroMediaLab.Chips/CPU/Hitachi/SH7095/Services/Compilation/Sh7095.Compilation.Mapping.cs), [Sh7095.Cache.Control.cs](../src/RetroMediaLab.Chips/CPU/Hitachi/SH7095/Services/Cache/Sh7095.Cache.Control.cs) | 141 | Saturn et 32X, SH7095 | Décrire les vues du cache et les réveils FRT, BSC, DMAC, SCI, division et watchdog. Rendre la main avant le premier effet accessible au programme. **Décision.** La vue de code directe du SH7095 exige une cartographie stable et l’absence d’observation incompatible. Le compteur libre borne les boucles d’attente. |
| `CPU/Intel/MCS80x86` · [Cpu.80186.Dynarec.Frontend.cs](../src/RetroMediaLab.Chips/CPU/Intel/MCS80x86/80186/Services/Execution/Dynarec/Cpu.80186.Dynarec.Frontend.cs), [Cpu.80186.Dma.cs](../src/RetroMediaLab.Chips/CPU/Intel/MCS80x86/80186/Services/Cpu.80186.Dma.cs) | 41 | 80186 du Master 512 | Garder le préchargement du 80186 et les répétitions interruptibles. Avancer jusqu’au premier effet de sélection de circuit, DMA, minuterie ou Tube. **Décision.** `Cpu.80186.Dynarec.Frontend.cs` identifie la phase et l’opération. La carte 512 borne la tranche par les échanges Tube et le temps écoulé. |
| `CPU/MOS/MCS6500` · [Mos.6502.Compilation.Capture.cs](../src/RetroMediaLab.Chips/CPU/MOS/MCS6500/6502/Services/Execution/Dynarec/Mos.6502.Compilation.Capture.cs), [Mos.65C12.cs](../src/RetroMediaLab.Chips/CPU/MOS/MCS6500/65C12/Services/Mos.65C12.cs), [Mos.65C102.cs](../src/RetroMediaLab.Chips/CPU/MOS/MCS6500/65C102/Services/Mos.65C102.cs) | 48 | 6502 et dérivés Acorn | Construire les suites sur les plages du modèle actif. Vérifier séparément phases, instructions et IRQ du 6502, du 65C12 et du 65C102. **Décision.** La capture de code et le transfert réel sont séparés. En horloge externe le cœur respecte encore RDY, PHI et RESET, y compris au milieu d’une instruction. |
| `CPU/Motorola/M6800` · [Motorola.6809.Dynarec.Frontend.cs](../src/RetroMediaLab.Chips/CPU/Motorola/M6800/6809/Services/Execution/Dynarec/Motorola.6809.Dynarec.Frontend.cs), [Motorola.6809.Interrupts.cs](../src/RetroMediaLab.Chips/CPU/Motorola/M6800/6809/Services/Interrupts/Motorola.6809.Interrupts.cs) | 24 | Variante 6809 du System 3 | Grouper les instructions du 6809 en conservant les deux piles, l’adressage indexé et les sorties distinctes d’IRQ, FIRQ et NMI. **Décision.** Le 6809 enchaîne les phases avec leur préfixe et leur post-octet. L’adresse réelle des opérandes continue de provenir du CPU. |
| `CPU/Motorola/M68000` · [C68k.Dynarec.Execution.cs](../src/RetroMediaLab.Chips/CPU/Motorola/M68000/Services/Dynarec/C68k.Dynarec.Execution.cs), [M68000.Dynarec.Lifecycle.cs](../src/RetroMediaLab.Chips/CPU/Motorola/M68000/Execution/Services/Dynarec/M68000.Dynarec.Lifecycle.cs) | 109 | 68000 Saturn et famille Mega Drive | Distinguer C68k et le moteur de la famille Mega Drive. Produire des suites dans chacun avec son propre modèle de prélecture, ses fautes et ses délais d’interruption. **Décision.** Le 68000 principal emploie son IR et son préchargement. Le 68000 audio reprend au mot acquis et réemprunte l’adresse de son état. Les deux comptabilisent la sortie de tranche. |
| `CPU/Zilog/Z80` · [Z80.Compilation.Instructions.cs](../src/RetroMediaLab.Chips/CPU/Zilog/Z80/Instruction/Services/Execution/Dynarec/Z80.Compilation.Instructions.cs), [Z80.Bus.Dynarec.Frontend.cs](../src/RetroMediaLab.Chips/CPU/Zilog/Z80/Bus/Services/Execution/Dynarec/Z80.Bus.Dynarec.Frontend.cs), [Upd780C1.Profile.cs](../src/RetroMediaLab.Chips/CPU/Zilog/Z80/Variants/NEC/UPD780C1/Models/Upd780C1.Profile.cs) | 100 | Z80 instruction, voie par bus, variante NEC µPD780C1 | Garder la reprise par phase du bus distincte de l’instruction complète. Réduire les fins de bloc ED par effet réel. Vérifier préfixes, R, HALT, EI et profil NEC. **Décision.** `Z80.Compilation.Instructions.cs` garde la suite des sauts conditionnels et des ED compatibles. La destination effective d’un saut local est comparée à celle prévue. |

### 6.6 Circuits spécifiques

| Dossier dans C et fichiers de départ | Sources | Circuit ou usage | Travail et condition de validité |
|---|---:|---|---|
| `Custom/Acorn/Electron` · [Electron.Video.CpuClock.cs](../src/RetroMediaLab.Chips/Custom/Acorn/Electron/ULA/Modules/Video/Services/Electron.Video.CpuClock.cs), [Electron.Video.Memory.cs](../src/RetroMediaLab.Chips/Custom/Acorn/Electron/ULA/Modules/Video/Services/Electron.Video.Memory.cs), [Electron.Ula.Bus.cs](../src/RetroMediaLab.Chips/Custom/Acorn/Electron/ULA/Services/Electron.Ula.Bus.cs) | 27 | Electron, ULA | Déduire l’accès CPU possible de la phase de l’ULA. Comparer adresse écran, attente RAM et changement de palette au milieu d’une ligne. **Décision.** `SelectCpuAccess` arbitre l’accès ULA. La lecture de code publiée pour Electron respecte la sélection du BASIC et les phases de RAM. |
| `Custom/Acorn/Master512` · [Master512Refresh.cs](../src/RetroMediaLab.Chips/Custom/Acorn/Master512/Refresh/Services/Master512Refresh.cs) | 2 | Master 512 | Placer la limite du 80186 sur la prochaine demande de rafraîchissement. Conserver les cycles dérobés et leur position face au Tube. **Décision.** `TimerOutput` alimente le rafraîchissement. La remise par lot du 80186 n’annule aucune échéance de ce signal. |

### 6.7 Ports et entrées-sorties

| Dossier dans C et fichiers de départ | Sources | Circuit ou usage | Travail et condition de validité |
|---|---:|---|---|
| `IO/Acorn/Archimedes` · [ArchimedesKeyboard.cs](../src/RetroMediaLab.Chips/IO/Acorn/Archimedes/Keyboard/Services/ArchimedesKeyboard.cs) | 5 | Cartes ARM | Planifier le prochain octet du clavier, sa réponse et son acquittement. Vérifier la file lors d’un changement de touche pendant une transmission. **Décision.** `Write` introduit la commande du clavier. `Advance` conserve la date de livraison de la réponse, indépendamment du rafraîchissement de l’écran. |
| `IO/Acorn/SerialUla` · [BbcSerialUla.Tape.cs](../src/RetroMediaLab.Chips/IO/Acorn/SerialUla/BbcSerialUla/Services/BbcSerialUla.Tape.cs), [BbcSerialUla.Clock.cs](../src/RetroMediaLab.Chips/IO/Acorn/SerialUla/BbcSerialUla/Services/BbcSerialUla.Clock.cs) | 8 | BBC, liaison série et cassette | Propager les transitions cassette et série à la bonne phase du diviseur. Conserver sélection, moteur et premier bit après changement de vitesse. **Décision.** `FlushPendingClock` précède l’observation des transitions. La suppression des copies PCM intermédiaires ne dispense pas de synthèse. |
| `IO/Acorn/Tube` · [Tube.Ula.Bus.cs](../src/RetroMediaLab.Chips/IO/Acorn/Tube/ULA/Services/Tube.Ula.Bus.cs) | 6 | Master 512 et Turbo | Borner le lot des deux côtés du Tube par changement de disponibilité. Vérifier ordre des octets, FIFO, acquittement et interruption dans chaque sens. **Décision.** `Tube.Ula.cs` expose l’autorisation d’IRQ hôte. Les cartes 512 et Turbo réduisent l’avance dès qu’un signal de retour peut devenir visible. |
| `IO/ChipsAndTechnologies/SuperIO` · [Upc82C711.Floppy.Timing.cs](../src/RetroMediaLab.Chips/IO/ChipsAndTechnologies/SuperIO/82C711/Services/Timing/Upc82C711.Floppy.Timing.cs), [Upc82C711.Dma.cs](../src/RetroMediaLab.Chips/IO/ChipsAndTechnologies/SuperIO/82C711/Services/Dma/Upc82C711.Dma.cs), [SerialController.BaudClock.cs](../src/RetroMediaLab.Chips/IO/ChipsAndTechnologies/SuperIO/82C711/Modules/Serial/Services/SerialController.BaudClock.cs) | 123 | 82C711 sur les cartes avec ARM250 | Séparer les échéances disquette, DMA, ports série et parallèle du 82C711. Exécuter jusqu’à la première requête ou au premier changement de statut. **Décision.** `SetDmaBus` et `AdvanceObservedBaud` ne partagent pas le même événement. La commande disquette doit pouvoir interrompre l’avance série. |
| `IO/Intel/MCS80` · [Ppi8255.Ports.cs](../src/RetroMediaLab.Chips/IO/Intel/MCS80/8255/Services/Ppi8255.Ports.cs), [Ppi8255.Handshake.cs](../src/RetroMediaLab.Chips/IO/Intel/MCS80/8255/Services/Ppi8255.Handshake.cs) | 8 | PPI 8255, SC-3000 et SF7000 | Réévaluer les sorties du 8255 au changement de données, direction ou acquittement. Vérifier le sens de chaque port et les fronts du handshake. **Décision.** `Publish` reflète les directions actives. `SetPortCInput` peut modifier le résultat avant une nouvelle écriture du CPU. |
| `IO/MOS/MCS6500` · [Via6522.StableClocks.cs](../src/RetroMediaLab.Chips/IO/MOS/MCS6500/6522/Services/Via6522.StableClocks.cs), [Mos6551.Clock.cs](../src/RetroMediaLab.Chips/IO/MOS/MCS6500/6551/Services/Mos6551.Clock.cs) | 24 | VIA 6522 et ACIA 6551 Acorn | Calculer les horloges stables du VIA 6522 et les bits utiles du 6551 séparément. Préserver les effets de lecture et les IRQ de fin de compteur. **Décision.** `TryAdvanceStableClocks` fournit l’avance des VIA. Les transitions du port série gardent leur propre horloge. |
| `IO/Motorola/M6800` · [Acia6850.Receive.cs](../src/RetroMediaLab.Chips/IO/Motorola/M6800/6850/Services/Acia6850.Receive.cs), [Acia6850.Transmit.cs](../src/RetroMediaLab.Chips/IO/Motorola/M6800/6850/Services/Acia6850.Transmit.cs) | 11 | BBC, ACIA 6850 | Avancer l’ACIA 6850 jusqu’à la prochaine transition RX ou TX. Contrôler parité, dépassement et lecture du registre de réception. **Décision.** `ReceiveBit` et `ClockTransmit` sont liés à deux directions distinctes. Un changement de ligne est une borne même sans octet complet. |
| `IO/NationalSemiconductor/INS815x` · [RamIo8154.Bus.cs](../src/RetroMediaLab.Chips/IO/NationalSemiconductor/INS815x/8154/Services/RamIo8154.Bus.cs), [RamIo8154.Ports.cs](../src/RetroMediaLab.Chips/IO/NationalSemiconductor/INS815x/8154/Services/RamIo8154.Ports.cs) | 6 | System avec INS8154 raccordé | Réserver l’accès mémoire sans effet à la RAM du 8154. Respecter masque de direction, commande et transitions des ports. **Décision.** `SetStrobe` peut déclencher une publication indépendamment de la RAM. Conserver la séparation des accès mémoire et de port. |
| `IO/NationalSemiconductor/UART` · [Ns16450.BaudClock.cs](../src/RetroMediaLab.Chips/IO/NationalSemiconductor/UART/NS16450/Services/Ns16450.BaudClock.cs), [Ns16450.Receive.cs](../src/RetroMediaLab.Chips/IO/NationalSemiconductor/UART/NS16450/Services/Ns16450.Receive.cs) | 12 | NS16450 autonome | Regrouper les intervalles sans bit de l’UART. Vérifier diviseur, prochaine réception, erreur et interruption après lecture. **Décision.** `AdvanceObservedBaud` borne l’accumulation de phase. `ScheduleReceiveInterrupt` donne la limite observable de réception. |
| `IO/NEC/UPD700x` · [Adc7002.Clock.cs](../src/RetroMediaLab.Chips/IO/NEC/UPD700x/UPD7002/Services/Adc7002.Clock.cs), [Adc7002.Bus.cs](../src/RetroMediaLab.Chips/IO/NEC/UPD700x/UPD7002/Services/Adc7002.Bus.cs) | 12 | BBC avec µPD7002 | Déduire l’échéance du convertisseur de la sélection du canal. Comparer lecture occupée, résultat et signal de fin de conversion. **Décision.** `AdvanceTo` amène la conversion à l’instant de `SetBus`. La valeur précédente reste visible avant la fin de conversion. |
| `IO/VLSI/VL86C410` · [Vl86C410.Core.cs](../src/RetroMediaLab.Chips/IO/VLSI/VL86C410/Services/Vl86C410.Core.cs), [Vl86C410.Register.cs](../src/RetroMediaLab.Chips/IO/VLSI/VL86C410/Enums/Vl86C410.Register.cs) | 6 | IOC externe, Archimedes et A3000 | Dater timers et changements de masque de l’IOC externe. Contrôler le premier événement IRQ ou FIQ et les échanges série via la carte. **Décision.** La lecture et l’écriture de l’IOC VL86C410 appartiennent au composant externe. Le chemin de l’ARM250 reste interne à son propriétaire. |
| `IO/Yamaha/YM6046` · [Ym6046.Registers.Read.cs](../src/RetroMediaLab.Chips/IO/Yamaha/YM6046/Services/Registers/Ym6046.Registers.Read.cs), [Ym6046.Registers.Write.cs](../src/RetroMediaLab.Chips/IO/Yamaha/YM6046/Services/Registers/Ym6046.Registers.Write.cs) | 7 | Ports Mega Drive, `Sega.Input.Ports.Binding.cs` | Recalculer les broches effectivement affectées. Vérifier direction, écriture et lecture des ports au changement d’état du contrôleur. **Décision.** La direction et la valeur pilotée déterminent les bits visibles à la lecture. Garder la décision de câblage sur la carte. |

### 6.8 Logique et propagation

| Dossier dans C et fichiers de départ | Sources | Circuit ou usage | Travail et condition de validité |
|---|---:|---|---|
| `Logic/Common/Contracts` · [CombinationalState.cs](../src/RetroMediaLab.Chips/Logic/Common/Contracts/CombinationalState.cs), [LogicInputRange.cs](../src/RetroMediaLab.Chips/Logic/Common/Contracts/LogicInputRange.cs), [LogicOutputRange.cs](../src/RetroMediaLab.Chips/Logic/Common/Contracts/LogicOutputRange.cs), [RationalClockSource.cs](../src/RetroMediaLab.Chips/Logic/Common/Contracts/RationalClockSource.cs) | 4 | Entrées et sorties de logique | Conserver les intervalles d’entrée et de sortie avec leurs bornes exactes. Éprouver le cas de deux transitions simultanées. **Décision.** Les plages portent leurs bornes et `EdgeNanoseconds` reconstruit le temps des fronts. Préserver la phase lors d’une coupure. |
| `Logic/Common/Enums` · [LogicPinState.cs](../src/RetroMediaLab.Chips/Logic/Common/Enums/LogicPinState.cs) | 1 | Niveaux des broches | Garder les niveaux distincts jusqu’à l’observation des broches. Un encodage plus compact doit préserver tous les états du contrat. **Décision.** Un niveau de broche est une valeur. Une haute impédance ne peut être remplacée arbitrairement par un zéro. |
| `Logic/Common/Interfaces` · [ICombinationalRangeModel.cs](../src/RetroMediaLab.Chips/Logic/Common/Interfaces/ICombinationalRangeModel.cs) | 1 | Modèles combinatoires | Conserver la dépendance entrée-sortie du modèle. Vérifier le même résultat pour une plage constante et ses cycles individuels. **Décision.** Le contrat de plage permet un changement groupé. Il n’exécute aucun circuit à lui seul. |
| `Logic/Common/Services` · [CombinationalOutputs.cs](../src/RetroMediaLab.Chips/Logic/Common/Services/CombinationalOutputs.cs), [RationalClockInput.cs](../src/RetroMediaLab.Chips/Logic/Common/Services/RationalClockInput.cs) | 2 | Calcul des plages stables | Calculer le prochain changement et le reste d’horloge en une fois. Vérifier début et fin de plage sur plusieurs fréquences. **Décision.** `ExecuteInputRange` et `ConsumeBefore` délimitent les fronts déjà consommés. Le premier front exclu doit rester disponible pour la plage suivante. |
| `Logic/TexasInstruments/CD4000` · [Cd4013B.Timing.cs](../src/RetroMediaLab.Chips/Logic/TexasInstruments/CD4000/CD4013B/Contracts/Cd4013B.Timing.cs), [Cd4020B.Timing.cs](../src/RetroMediaLab.Chips/Logic/TexasInstruments/CD4000/CD4020B/Contracts/Cd4020B.Timing.cs) | 8 | CD4013B et CD4020B du montage disquette System | Distinguer bascule CD4013B et compteur CD4020B. Conserver les fronts de sortie et la priorité de remise à zéro dans le montage disquette. **Décision.** Les validations de temporisation portent sur les profils de bascule et de compteur. Elles n’ont aucune opération de synthèse à compiler. |
| `Logic/TexasInstruments/SN74xx` · [Sn74Ls138.OutputDeadline.cs](../src/RetroMediaLab.Chips/Logic/TexasInstruments/SN74xx/SN74LS138/Services/Sn74Ls138.OutputDeadline.cs), [Sn74Ls165.StableClock.cs](../src/RetroMediaLab.Chips/Logic/TexasInstruments/SN74xx/SN74LS165/Services/Sn74Ls165.StableClock.cs), [Sn74Ls393.ClockProjection.cs](../src/RetroMediaLab.Chips/Logic/TexasInstruments/SN74xx/SN74LS393/Services/Sn74Ls393.ClockProjection.cs), [Sn74S163.RepresentedClock.cs](../src/RetroMediaLab.Chips/Logic/TexasInstruments/SN74xx/SN74S163/Services/Sn74S163.RepresentedClock.cs) | 57 | SN7438, LS00, LS138, LS139, LS165, LS257, LS32, LS374, LS393, LS74A, LS93, S163 | Pour les portes et décodeurs, propager les changements des entrées utiles. Pour les bascules, registres et compteurs, projeter les horloges stables jusqu’à la prochaine sortie observable. **Décision.** `PublishOutputDeadline`, `AdvanceStableClockPeriods` et les projections de compteur traitent des sorties différentes. La première sortie susceptible de changer coupe le lot. |

### 6.9 Mémoires, profils et liaisons série

| Dossier dans C et fichiers de départ | Sources | Circuit ou usage | Travail et condition de validité |
|---|---:|---|---|
| `Memory/Common/Contracts` · [MemorySignalRange.cs](../src/RetroMediaLab.Chips/Memory/Common/Contracts/MemorySignalRange.cs) | 1 | Phases mémoire | Garder les fenêtres d’activation de la mémoire, les états du bus et leur durée. Comparer une écriture en bord de plage. **Décision.** La plage d’entrée transporte la durée et les changements de signaux. Sa validation ne doit pas devenir une boucle par cycle. |
| `Memory/Flash/Cfi` · [FlashCfi.cs](../src/RetroMediaLab.Chips/Memory/Flash/Cfi/FlashCfi.cs) | 4 | Cartouche Mega Drive avec CFI | Arrêter la lecture ordinaire dès une commande CFI. Contrôler programmation, effacement partiel et visibilité du code de cartouche. **Décision.** `Write` détermine la phase de commande. `LoadContext` doit retrouver cette phase avant la prochaine lecture. |
| `Memory/Flash` · [X76F100.Serial.Flash.cs](../src/RetroMediaLab.Chips/Memory/Flash/X76F100.Serial.Flash.cs) | 2 | `Naomi.Serial.Ids.cs` | Vérifier les fronts de la Flash série X76F100 et les identifiants de la route Naomi. Cette mémoire ne commande pas la Flash système Dreamcast. **Décision.** `WriteScl` et `WriteSda` traitent séparément les deux fronts. Conserver la transaction série de la X76F100 indépendamment de la Flash système. |
| `Memory/Fujitsu/MB81xx` · [Mb8118.ReadCycle.cs](../src/RetroMediaLab.Chips/Memory/Fujitsu/MB81xx/MB8118/Services/Mb8118.ReadCycle.cs) | 11 | DRAM MB8118 | Regrouper les intervalles stables de la DRAM en respectant ligne, colonne et rafraîchissement. Vérifier la première donnée lue et le maintien de la sortie. **Décision.** `ResolveReadPrefix` délimite le programme de lecture reçu. Une activation de ligne empêche de reconduire la sélection antérieure. |
| `Memory/Fujitsu/MB83xx` · [Mb83256Profile.cs](../src/RetroMediaLab.Chips/Memory/Fujitsu/MB83xx/MB83256/Models/Mb83256Profile.cs) | 1 | Profil Fujitsu MB83256 | Conserver les données de sélection du profil MB83256. Vérifier leur utilisation par la ROM correspondante sans ajouter de calcul à la lecture. **Décision.** Le profil MB83256 fournit des caractéristiques fixes. Aucun calcul de données ni accès à la carte n’appartient à ce profil. |
| `Memory/Fujitsu/MB84xx` · [Mb8464Profile.cs](../src/RetroMediaLab.Chips/Memory/Fujitsu/MB84xx/MB8464/Models/Mb8464Profile.cs) | 1 | Profil Fujitsu MB8464 | Garder les grades de temporisation MB8464 distincts. Vérifier le délai choisi avec le modèle de SRAM au moment de la construction. **Décision.** La création du profil MB8464 fixe ses délais. Une écriture reste commandée par les signaux appliqués à la SRAM. |
| `Memory/Generic/I2C` · [Eeprom128.Clock.cs](../src/RetroMediaLab.Chips/Memory/Generic/I2C/EEPROM128/Services/Eeprom128.Clock.cs) | 4 | BBC Master Compact | Avancer l’EEPROM du Master Compact au prochain front. Garder acquittement, contenu et adresse après arrêt ou redémarrage de la transaction. **Décision.** `StartWriteCycle` fixe l’échéance de disponibilité de l’EEPROM. `AdvanceTo` doit la franchir avant le prochain acquittement. |
| `Memory/NationalSemiconductor/MM52116` · [Mm52116.cs](../src/RetroMediaLab.Chips/Memory/NationalSemiconductor/MM52116/Services/Mm52116.cs) | 3 | Générateur de caractères du VDU80 | Réutiliser les données de caractères pour chaque ligne de glyphe du VDU80. Vérifier la première et la dernière adresse valides. **Décision.** La sélection de puce intervient avant la disponibilité du caractère. `AdvanceTo` conserve cette date. |
| `Memory/NEC/UPD23xx` · [Upd23256AProfile.cs](../src/RetroMediaLab.Chips/Memory/NEC/UPD23xx/UPD23256A/Models/Upd23256AProfile.cs) | 1 | Profil NEC µPD23256A | Conserver le profil de ROM µPD23256A et sa sélection. Contrôler le délai d’activation à la frontière de validité. **Décision.** Le profil µPD23256A est choisi à la création. L’activation de la sortie appartient au composant qui utilise ce profil. |
| `Memory/NEC/UPD40xx` · [Upd4016Profile.cs](../src/RetroMediaLab.Chips/Memory/NEC/UPD40xx/UPD4016/Models/Upd4016Profile.cs) | 1 | Profil NEC µPD4016 | Contrôler les délais de la SRAM µPD4016 au changement de sélection et pendant l’écriture. Éviter la répétition de la sélection du profil. **Décision.** Le profil µPD4016 porte les contraintes de SRAM. Conserver les limites d’écriture et de maintien à la désélection. |
| `Memory` · [Ram.Region.cs](../src/RetroMediaLab.Chips/Memory/Ram.Region.cs) | 1 | Régions natives utilisées par le SH‑4, Holly et AICA | Différencier allocation propre et région empruntée. Retirer les vues actives avant remplacement et libérer exactement une fois sur le propriétaire. **Décision.** `Ram.Region.cs` distingue la région allouée de la vue. Une adresse empruntée par un traducteur ne reste exploitable que pendant sa validité réelle. |
| `Memory/Serial/I2c` · [EepromI2c.Operations.cs](../src/RetroMediaLab.Chips/Memory/Serial/I2c/EepromI2c.Operations.cs) | 5 | Cartouches Sega avec I²C | Traiter les fronts I²C utiles. Vérifier début répété, acquittement, dernier octet de page, arrêt et relecture. **Décision.** `Detect_START` observe la transition de données pendant l’état haut de l’horloge. Une comparaison des seuls octets finis manquerait un redémarrage. |
| `Memory/Serial/Microwire` · [Eeprom93c.Operations.cs](../src/RetroMediaLab.Chips/Memory/Serial/Microwire/Eeprom93c.Operations.cs) | 5 | Cartouches Sega avec Microwire | Conserver sélection, taille de mot et autorisation d’écriture Microwire. Éprouver un front de sortie après commande partielle. **Décision.** `eeprom_93c_write` avance la transaction Microwire. La lecture doit restituer le bit courant sans déplacer l’horloge. |
| `Memory/Serial/Spi` · [EepromSpi.Operations.cs](../src/RetroMediaLab.Chips/Memory/Serial/Spi/EepromSpi.Operations.cs) | 5 | Cartouches Sega avec SPI | Respecter sélection SPI, phase de décalage, commande et état occupé. Vérifier fin prématurée et reprise de transaction. **Décision.** `eeprom_spi_write` traite la sélection et les bits actifs de SPI. Une commande partielle reste distincte d’une écriture complète. |
| `Memory/Toshiba/TMM20xx` · [Tmm2009.SignalRange.cs](../src/RetroMediaLab.Chips/Memory/Toshiba/TMM20xx/TMM2009/Services/Tmm2009.SignalRange.cs), [Tmm2016.SignalRange.cs](../src/RetroMediaLab.Chips/Memory/Toshiba/TMM20xx/TMM2016/Services/Tmm2016.SignalRange.cs) | 11 | SRAM TMM2009 et TMM2016 | Conserver les plages de signaux TMM2009 et TMM2016 et leurs différences de sélection. Une puce non raccordée ne reçoit aucun gain FPS imputé. **Décision.** Les deux `ExecuteInputRange` traitent la plage de leur modèle en conservant la fenêtre active d’écriture. |
| `Memory/Toshiba/TMM23xx` · [Tmm23256.Local.Timing.cs](../src/RetroMediaLab.Chips/Memory/Toshiba/TMM23xx/TMM23256/Services/Tmm23256.Local.Timing.cs), [Tmm23256.SignalRange.cs](../src/RetroMediaLab.Chips/Memory/Toshiba/TMM23xx/TMM23256/Services/Tmm23256.SignalRange.cs) | 8 | ROM TMM23256 et profils associés | Vérifier les délais de sélection et de sortie TMM23256 pour chaque profil utilisateur. Ne recalculer la plage qu’à la transition utile. **Décision.** Le délai local de la TMM23256 conditionne la sortie du traitement par plage. Un changement de sélection interrompt la projection. |
| `Memory/VLSI/VL86C110` · [Vl86C110.Core.cs](../src/RetroMediaLab.Chips/Memory/VLSI/VL86C110/Services/Vl86C110.Core.cs) | 3 | MEMC externe, Archimedes et A3000 | Dater les changements de page, droits et rafraîchissement du MEMC externe. Comparer le premier accès après modification et la visibilité des DMA son et vidéo. **Décision.** `WriteRegister` peut changer l’indice produit par `RamIndexUncached`. Le MEMC externe et celui de l’ARM250 ont des propriétaires distincts. |

### 6.10 Réseau et modem

| Dossier dans C et fichiers de départ | Sources | Circuit ou usage | Travail et condition de validité |
|---|---:|---|---|
| `Network/Motorola/M6800` · [Mc6854.Clock.cs](../src/RetroMediaLab.Chips/Network/Motorola/M6800/6854/Services/Mc6854.Clock.cs), [Mc6854.Crc.cs](../src/RetroMediaLab.Chips/Network/Motorola/M6800/6854/Services/Mc6854.Crc.cs) | 17 | Econet avec MC6854 | Exploiter les intervalles inactifs du MC6854. Vérifier le bit final, CRC, drapeaux et IRQ lors d’une trame Econet reçue. **Décision.** `CanAdvanceStableIdle` borne les intervalles inactifs. La réception conserve les drapeaux et la progression du CRC. |
| `Network/Realtek/RTL8139` · [Rtl8139.Receive.Ring.cs](../src/RetroMediaLab.Chips/Network/Realtek/RTL8139/Services/Receive/Rtl8139.Receive.Ring.cs), [Rtl8139.Transmit.Descriptor.cs](../src/RetroMediaLab.Chips/Network/Realtek/RTL8139/Services/Transmit/Rtl8139.Transmit.Descriptor.cs) | 61 | Dreamcast avec adaptateur haut débit | Borner les copies par descripteur et retour de l’anneau RTL8139. Vérifier débordement, interruption et lecture PCI. **Décision.** Le tampon circulaire de réception et `TransmitOne` n’ont pas le même producteur. Traiter le rebouclage avant de publier le paquet. |
| `Network/Rockwell/R6785` · [R6785.Dsp.Memory.cs](../src/RetroMediaLab.Chips/Network/Rockwell/R6785/Services/Dsp/R6785.Dsp.Memory.cs), [R6785.Fifo.Receive.cs](../src/RetroMediaLab.Chips/Network/Rockwell/R6785/Services/Fifo/R6785.Fifo.Receive.cs), [R6785.Interrupt.cs](../src/RetroMediaLab.Chips/Network/Rockwell/R6785/Services/Interrupts/R6785.Interrupt.cs) | 30 | Dreamcast avec modem | Séparer transferts, FIFO, mémoire DSP et statut modem. Ne déduire aucune exécution native du seul nom d’un registre. Contrôler la première IRQ et son acquittement. **Décision.** `WriteDspMemory` est une transaction avec le modem. L’existence de cette mémoire ne constitue pas un jeu d’instructions à traduire. |

### 6.11 Horloges et calendrier

| Dossier dans C et fichiers de départ | Sources | Circuit ou usage | Travail et condition de validité |
|---|---:|---|---|
| `Timers/Hitachi/HD1468xx` · [Hd146818.Clock.cs](../src/RetroMediaLab.Chips/Timers/Hitachi/HD1468xx/HD146818/Services/Hd146818.Clock.cs), [Hd146818.Calendar.cs](../src/RetroMediaLab.Chips/Timers/Hitachi/HD1468xx/HD146818/Services/Hd146818.Calendar.cs) | 10 | Horloge des Master concernés | Rejoindre la prochaine échéance calendaire ou périodique du HD146818. Vérifier alarme, changement de jour et effet de lecture du statut. **Décision.** `NextOscillatorEvent` borne les demi-périodes. La sortie d’horloge et le passage du calendrier sont deux observations distinctes. |
| `Timers/Philips/PCF85xx` · [Pcf8583.Clock.cs](../src/RetroMediaLab.Chips/Timers/Philips/PCF85xx/PCF8583/Services/Pcf8583.Clock.cs) | 6 | RTC des cartes ARM | Mettre à jour le PCF8583 selon l’horloge émulée. Conserver les retenues, l’alarme et le contenu pendant une transaction série. **Décision.** Le déclenchement de l’alarme dépend de la valeur atteinte par `CountHundredth` ou `CountEvent`. Le temps hôte ne remplace pas ces entrées. |

### 6.12 Vidéo et sorties associées

| Dossier dans C et fichiers de départ | Sources | Circuit ou usage | Travail et condition de validité |
|---|---:|---|---|
| `Video/Acorn/BbcMicro` · [BbcVideoUla.Clock.cs](../src/RetroMediaLab.Chips/Video/Acorn/BbcMicro/VideoULA/Services/BbcVideoUla.Clock.cs), [BbcVideoUla.Output.cs](../src/RetroMediaLab.Chips/Video/Acorn/BbcMicro/VideoULA/Services/BbcVideoUla.Output.cs) | 7 | ULA vidéo BBC | Rendre un segment stable de l’ULA vidéo BBC jusqu’à écriture de mode ou palette. Comparer le pixel autour du changement. **Décision.** `CreatePackedLogicalPixels` forme les pixels groupés. `ClockMasterPeriods` conserve l’instant d’application d’une nouvelle palette. |
| `Video/Motorola/M6845` · [Crtc6845.LinearCharacters.cs](../src/RetroMediaLab.Chips/Video/Motorola/M6845/6845/Services/Crtc6845.LinearCharacters.cs), [Crtc6845.Timing.cs](../src/RetroMediaLab.Chips/Video/Motorola/M6845/6845/Services/Crtc6845.Timing.cs) | 14 | CRTC 6845, cartes Acorn concernées | Exploiter les caractères linéaires du 6845 jusqu’au prochain front de synchronisation. Éprouver curseur, rebouclage et changement de registre. **Décision.** `AdvanceLinearCharacters` est borné par `UpdateSynchronizations` et la fin de ligne. Aucune avance sur la ligne suivante avec les paramètres précédents. |
| `Video/Motorola/M6847` · [Mc6847.StableClocks.cs](../src/RetroMediaLab.Chips/Video/Motorola/M6847/6847/Services/Mc6847.StableClocks.cs), [Mc6847.Output.cs](../src/RetroMediaLab.Chips/Video/Motorola/M6847/6847/Services/Mc6847.Output.cs) | 16 | Atom, MC6847 | Réunir les horloges stables du MC6847. Vérifier le bord de ligne et les transitions de mode et de couleur. **Décision.** `TryAdvanceStableHalfClocks` s’arrête au premier changement de niveau nécessaire à la sortie du MC6847. |
| `Video/Philips/SAA50xx` · [Teletext.Saa5050.cs](../src/RetroMediaLab.Chips/Video/Philips/SAA50xx/SAA5050/Services/Teletext.Saa5050.cs), [Teletext.Saa5050.Glyphs.cs](../src/RetroMediaLab.Chips/Video/Philips/SAA50xx/SAA5050/Services/Teletext.Saa5050.Glyphs.cs) | 12 | Télétexte BBC et System | Réutiliser les glyphes du SAA5050. Préserver les attributs de contrôle, le changement de hauteur et la phase de clignotement. **Décision.** `BeginLine` remet en place les attributs avant `BuildGlyph`. Les mosaïques et caractères de contrôle doivent rester dans leur ordre d’entrée. |
| `Video/Sega/VDP` · [Vdp.Background.Tms.cs](../src/RetroMediaLab.Chips/Video/Sega/VDP/Vdp.Background.Tms.cs), [Vdp.Rendering.cs](../src/RetroMediaLab.Chips/Video/Sega/VDP/Vdp.Rendering.cs), [Psg.Timing.cs](../src/RetroMediaLab.Chips/Video/Sega/VDP/Modules/PSG/Services/Psg.Timing.cs) | 30 | VDP Sega et PSG intégré | Segmenter la production VDP Sega au changement de VRAM, de palette ou de registre. Contrôler interruption, sprites et son du PSG interne par l’API du VDP. **Décision.** Les routines de fond spécialisées par mode travaillent avec la palette active. Le PSG intégré reste synchronisé par le VDP pendant la production de ligne. |
| `Video/Sega/VDP1` · [Vdp1.cs](../src/RetroMediaLab.Chips/Video/Sega/VDP1/Vdp1.cs) | 2 | Saturn | Respecter le parcours des commandes VDP1 et les écritures framebuffer. Vérifier fin de dessin et visibilité pour la composition. **Décision.** `DrawCommands` traite la liste avec ses sauts et sa terminaison. Le nombre de commandes ne constitue pas un budget d’instructions SH‑2. |
| `Video/Sega/VDP2` · [Vdp2.cs](../src/RetroMediaLab.Chips/Video/Sega/VDP2/Vdp2.cs) | 2 | Saturn | Décrire la configuration VDP2 applicable à chaque segment, puis transmettre les changements au moteur de rendu de la carte. Vérifier priorités et mélange. **Décision.** Les écritures VDP2 de `WriteWord` gardent leurs effets. C’est la publication du champ déjà composé par la carte Saturn qui change en 8.2. |
| `Video/Sega/VDP32X` · [Vdp32X.cs](../src/RetroMediaLab.Chips/Video/Sega/VDP32X/Vdp32X.cs) | 2 | 32X, `RenderLine` | Grouper les pixels de même mode du VDP 32X. Contrôler bascule de banque, transparence, priorité et résultat de la composition avec le VDP de base. **Décision.** `RenderLine` consomme la banque visible. `WriteFrame16` doit atteindre la banque sélectionnée à l’écriture. Contrôle des deux montages en 8.2. |
| `Video/TexasInstruments/TMS99xx` · [Tms9918A.Raster.cs](../src/RetroMediaLab.Chips/Video/TexasInstruments/TMS99xx/TMS9918A/Services/Tms9918A.Raster.cs), [Tms9918A.Sprites.cs](../src/RetroMediaLab.Chips/Video/TexasInstruments/TMS99xx/TMS9918A/Services/Tms9918A.Sprites.cs), [Tms9918A.Vram.cs](../src/RetroMediaLab.Chips/Video/TexasInstruments/TMS99xx/TMS9918A/Services/Tms9918A.Vram.cs) | 64 | TMS9918A autonome | Réutiliser les données TMS9918A sans franchir une écriture VRAM. Vérifier collision de sprites, dépassement et drapeaux après lecture. **Décision.** `SelectVramSlot` décide de l’accès avant `LoadSpriteByte` et `ProduceRasterPixel`. Respecter les créneaux partagés entre sprite, fond et CPU. |
| `Video/VLSI/VL86C310` · [Vl86C310.Fifo.cs](../src/RetroMediaLab.Chips/Video/VLSI/VL86C310/Services/Vl86C310.Fifo.cs), [Vl86C310.Video.cs](../src/RetroMediaLab.Chips/Video/VLSI/VL86C310/Services/Vl86C310.Video.cs), [Vl86C310.Sound.cs](../src/RetroMediaLab.Chips/Video/VLSI/VL86C310/Services/Vl86C310.Sound.cs) | 11 | VIDC externe, Archimedes et A3000 | Avancer le VIDC externe jusqu’à la prochaine demande de données. Comparer FIFO, DMA, position du faisceau et échantillons stéréo. **Décision.** `Supply` et `TryTake` délimitent le contenu de la FIFO. `PixelClock` et `SampleSound` en consomment les données selon leurs horloges respectives. |

<a id="realisation"></a>
## 7. Ordre de réalisation

Une case cochée constate uniquement la modification indiquée et ses contrôles décrits en section 8. La validation d’un composant ne vaut pas validation d’une machine. Les modifications susceptibles d’affecter un chemin critique commencent avec sa référence identifiée. Pour chaque lot, l’action sur les fichiers cités inclut les limites et les contrôles des sections 3 à 6. Si la reconstruction justifie exactement le code présent, consigner le résultat et l’invariant dans ce document sans réécriture artificielle.

- [ ] **Obtenir une exécution fonctionnelle et un gain reproductible sur tout le périmètre**
  - [x] **Séparer les diagnostics et le lancement public des trois bancs Sega étudiés**
    - [x] Modifier `C/Common/Dynarec/Diagnostics/Dynarec.Native.Counters.cs` pour distinguer entrées, sorties et compilations en diagnostic.
    - [x] Modifier `S/Services/Managed.Core.cs`, `S/Contracts/MachineResources.cs` et `S/Functions/CpuConfigurationFunctions.cs` pour transmettre les choix des unités montées séparément.
    - [x] Modifier les trois fichiers `artifacts/Tests_Machines/Sega/Saturn/Benchmarks/Saturn.Fps.Reference.cs`, `artifacts/Tests_Machines/Sega/Dreamcast/Benchmarks/Dreamcast.Fps.Reference.cs`, `artifacts/Tests_Machines/Sega/SF7000/Benchmarks/Sf7000.Fps.Reference.cs`, pour séparer rejeu, contrôles et débit.
  - [x] **Corriger les premières divergences reproduites**
    - [x] Modifier `C/CPU/Hitachi/SH2/Common/Services/Sh2.Instructions.cs` et `C/CPU/Hitachi/SH2/Common/Services/Sh2.Instruction.Set.cs` pour la durée des branches et des opérations identifiées en section 8.
    - [x] Modifier `C/CPU/Hitachi/SH4/Sh4.Cycles.cs`, `C/CPU/Hitachi/SH4/Sh4.Decoder.cs`, `C/CPU/Hitachi/SH4/Services/Dynarec/Sh4.Compilation.Compiler.cs`, `C/CPU/Hitachi/SH4/Sh4.Ssa.Optimizer.cs` et `C/CPU/Hitachi/SH4/Services/Dynarec/Sh4.Compilation.Floating.Conversions.cs` pour conserver la chronologie, les valeurs de reprise et la conversion flottante.
    - [x] Modifier `C/Audio/Yamaha/AICA/Modules/ARM/ARM7DI/Services/Dynarec/Arm7Di.Dynarec.Execution.cs` et `C/Audio/Yamaha/AICA/Modules/Dsp/Services/Aica.Dsp.Compilation.Program.cs` pour borner les séquences et tenir compte des données du programme DSP.
  - [x] **Reconstruire les chemins de compilation et de validité**
    - [x] Modifier `C/Common/Dynarec/Runtime/Dynarec.Binding.Domain.cs` et `C/Common/Dynarec/Runtime/Execution/Dynarec.Native.Translation.cs` pour limiter les retraits de capacité et les purges de plages creuses.
    - [x] Modifier `C/CPU/Hitachi/SH2/Common/Services/Dynarec/Sh2.Dynarec.State.cs` et `C/CPU/Hitachi/SH2/Common/Services/Dynarec/Sh2.Dynarec.Execution.cs` pour réutiliser un corps unitaire indépendant du PC, puis enchaîner les mots réellement lus. L’étape suivante remplace le retour géré par instruction.
    - [x] **Éliminer le travail répété à chaque instruction sur Saturn** (accès directs et suites de registres définis ci-dessous)
      - [x] Modifier `S/Machines/Saturn/Hardware/Memory/Services/Saturn.Cpu.External.Bus.cs` et `S/Machines/Saturn/Hardware/Memory/Services/Saturn.Memory.Mapping.External.Cpu.cs` pour définir la source des instructions, ses limites, ses alias et sa validité dans les deux sens.
      - [x] Conserver `C/CPU/Hitachi/SH2/Common/Memory/Sh2.Read.Page.Map.cs` pour les données et modifier `C/CPU/Hitachi/SH7095/Services/Compilation/Sh7095.Compilation.Mapping.cs` pour que le chargement direct respecte le stockage, le cache et les observations de bus.
      - [x] Modifier `C/CPU/Hitachi/SH2/Common/Services/Dynarec/Sh2.Compilation.Compiler.cs`, `C/CPU/Hitachi/SH2/Common/Services/Dynarec/Sh2.Compilation.Builder.cs` et `C/CPU/Hitachi/SH2/Common/Services/Dynarec/Sh2.Dynarec.Execution.cs` pour produire des suites natives avec sorties aux frontières de SAT.2. Les suites de registres se terminent avant une opération de contrôle ou de bus.
      - [x] Modifier `C/CPU/Hitachi/SH7095/Services/Bus/Sh7095.Bus.Cpu.Timing.cs`, `C/CPU/Hitachi/SH2/Common/Services/Sh2.Polling.cs` et les deux entrées d’exécution pour traiter les attentes de SAT.3 avec les limites calculées par chaque propriétaire.
      - [x] Compléter `tests/RetroMediaLab.Chips.Tests/CPU/Hitachi/Sh2.Dynarec.Cache.Tests.cs` pour les mutations du code, les limites de budget et les reprises avec slot.
      - [x] Compléter `docs/Asrta6.3-correction.md` avec l’accord des événements et les coûts de SAT.2 et SAT.3 à trames fixes, puis le débit après chauffe.
    - [x] **Distinguer code et mode d’exécution dans les autres producteurs**
      - [x] Modifier `C/CPU/Hitachi/SH1/SH7034/Modules/SH1/Services/Dynarec/Sh1.Dynarec.State.cs` pour valider l’instruction réellement chargée et sa reprise dans le module SH‑1.
      - [x] Modifier `C/CPU/Motorola/M68000/Services/Dynarec/C68k.Dynarec.State.cs` pour préserver mot et biais sans table par valeur du mot.
      - [x] Modifier `C/CPU/Motorola/M68000/Execution/Services/Dynarec/M68000.Dynarec.State.cs` pour séparer la validation du code de l’identité d’une reprise du groupe en cours.
      - [x] Modifier `C/CPU/ARM/Common/ARM26/Services/Execution/Dynarec/Arm26.Dynarec.State.cs` pour vérifier les mots du pipeline à l’entrée suivant la vue et le privilège.
      - [x] Modifier `C/Common/Dynarec/Runtime/Dynarec.Binding.Domain.cs` et `C/Common/Dynarec/Runtime/Execution/Dynarec.Native.Translation.cs` pour retirer les domaines vides et références secondaires au point sûr.
      - [x] Compléter `tests/RetroMediaLab.Chips.Tests/Common/Dynarec/Dynarec.Cache.Corrections.Tests.cs` sur les dépendances traversant deux pages et les propriétaires distincts.
  - [x] **Rendre les échanges Saturn et 32X proportionnels aux événements**
    - [x] Modifier `S/Machines/Saturn/Saturn.Machine.cs`, `S/Machines/Saturn/Saturn.Scsp.Host.Sound.Cpu.cs` et `C/CPU/Motorola/M68000/Services/Dynarec/C68k.Dynarec.Execution.cs` pour grouper l’avancement des deux SH7095, du 68000, du son et du CD entre les événements de SAT.4.
    - [x] Compléter `C/CPU/Hitachi/SH2/Common/Services/Dynarec/Sh2.Compilation.Control.cs` et `C/CPU/Hitachi/SH2/Common/Services/Dynarec/Sh2.Compilation.Transfers.cs` pour enchaîner les calculs avec leur branchement et les accès directs prouvés sans matérialiser une sortie entre eux. Contrôler le coût de compilation, les changements de page, l’IRQ et le slot sur les deux cartes.
    - [x] Modifier `S/Machines/ThirtyTwoX/Hardware/Mega32X.Bus.cs` et `S/Machines/ThirtyTwoX/Hardware/Mega32X.Scheduling.cs` pour décrire les limites propres au 32X et contrôler le montage combiné avec le CD. Le calcul des deux limites est conservé pour les raisons détaillées en 8.2.
    - [x] Compléter `docs/Asrta6.3-correction.md` avec les durées par unité, les traces d’échanges et le rapport au débit interprété de chaque montage.
  - [x] **Reprendre la famille Mega Drive**
    - [x] Modifier `C/CPU/Motorola/M68000/Execution/Services/Cpu68000.cs` et `C/CPU/Motorola/M68000/Execution/Services/Dynarec/M68000.Compilation.Compiler.cs` pour exécuter des suites sans réexporter l’état complet entre instructions.
    - [x] Modifier `S/Machines/MegaDrive/Scheduling/MegaDrive.Frame.MegaDrive.cs`, `S/Machines/MegaDrive/Scheduling/MegaDriveII.Frame.MegaDrive.cs`, `S/Machines/Pico/Scheduling/Pico.Frame.MegaDrive.cs` et `C/Controllers/Sega/SVP/Modules/Samsung/SSP1601/Services/Dynarec/Ssp1601.Compilation.Block.cs` selon les unités montées et les effets décrits en 4.4.
    - [x] Modifier `S/Machines/MegaCd/Hardware/Scd.Cpu.Worker.cs`, `S/Machines/MegaCd/Hardware/Scd.Mce.Bus.cs` et `S/Machines/MegaCd/Hardware/Scd.Cdc.Binding.cs` pour synchroniser les transferts au prochain changement de propriété ou de commande.
    - [x] Compléter `docs/Asrta6.3-correction.md` avec les coûts du CPU principal, du secondaire, du Z80 et des extensions effectivement actives.
  - [x] **Reprendre Acorn 8 bits et ses coprocesseurs**
    - [x] Modifier `C/CPU/MOS/MCS6500/6502/Services/Execution/Dynarec/Mos.6502.Compilation.Capture.cs` et `C/CPU/MOS/MCS6500/6502/Services/Execution/Dynarec/Mos.6502.Dynarec.Frontend.cs` avec les plages des fichiers `A/Machines/AcornSystem/*/Services/*.Board.Bus.cs`, `A/Machines/AcornAtom/Services/Atom.Board.Bus.cs` et `A/Machines/AcornElectron/Services/Electron.Board.Bus.cs` pour les tranches de 5.2.
    - [x] Modifier `C/CPU/Motorola/M6800/6809/Services/Execution/Dynarec/Motorola.6809.Dynarec.Frontend.cs` et `A/Machines/AcornSystem/System5/Services/Acorn.System5.Cpu.Bus.cs` pour les deux parcours distincts du 6809 et des périodes privées du System 5.
    - [x] Modifier les `A/Machines/BbcMicro/*/Services/*.Board.Code.cs` et `A/Machines/BbcMaster/*/Services/*.Board.Code.cs` pour décrire les vues du modèle sans lecture d’E/S anticipée.
    - [x] Modifier `A/Machines/BbcMaster/Master512/Services/BbcMaster.512.Board.Worker.cs`, `A/Machines/BbcMaster/Turbo/Services/BbcMaster.Turbo.Board.Worker.cs` et `C/CPU/Intel/MCS80x86/80186/Services/Execution/Dynarec/Cpu.80186.Dynarec.Frontend.cs` pour borner le travail par les échanges Tube.
    - [x] Compléter `docs/Asrta6.3-correction.md` avec les phases, programmes actifs et résultats des variantes de 5.2 et 5.3.
  - [x] **Reprendre les suites ARM26 et Z80**
    - [x] Modifier `C/CPU/ARM/Common/ARM26/Services/Execution/Dynarec/Arm26.Dynarec.Translation.cs` et `C/CPU/ARM/Common/ARM26/Services/Execution/Dynarec/Arm26.Dynarec.Services.cs` pour publier une seule copie utile et invalider les dépendances touchées.
    - [x] Modifier `C/CPU/Zilog/Z80/Instruction/Services/Execution/Dynarec/Z80.Compilation.Instructions.cs`, `C/CPU/Zilog/Z80/Instruction/Services/Execution/Dynarec/Z80.Compilation.Builder.cs` et `C/CPU/Zilog/Z80/Instruction/Services/Execution/Dynarec/Z80.Dynarec.Memory.Windows.cs` pour conserver les suites valides entre préfixes et changements de fenêtre.
    - [x] Compléter `docs/Asrta6.3-correction.md` avec les allocations par suite ARM et les motifs de sortie Z80 sur les modèles de 4.3 et 5.4.
  - [x] **Reconstruire le passage entre domaines SH‑4 et les autres étapes communes**
    - [x] Modifier `C/CPU/Hitachi/SH4/Services/Dynarec/Sh4.Dynarec.State.cs`, `C/CPU/Hitachi/SH4/Services/Dynarec/Sh4.Compilation.Compiler.cs` et `C/CPU/Hitachi/SH4/Services/Dynarec/Sh4.Dynarec.Frontend.cs` pour maintenir la facturation Issue tout en supprimant les recherches répétées de code connu.
    - [x] Modifier `C/Common/Dynarec/Runtime/Execution/Dynarec.Native.Execution.cs` et `C/Common/Dynarec/Runtime/Dispatch/Dynarec.Native.Address.Table.cs` pour les liaisons génériques dont les conditions de validité sont établies en 3.2.
    - [x] Modifier `C/Common/Multithreading/Services/Execution.Worker.Dispatch.cs`, `S/Services/Managed.Core.cs` et `A/Services/Emulator.Core.cs` aux frontières de remise de travail et de sortie décrites en 3.4.
    - [x] Compléter `docs/Asrta6.3-correction.md` pour chaque ligne de la section 6 avec le changement précis de son fichier lié ou la démonstration justifiant une solution identique.
  - [ ] **Valider par machine et par moteur**
    - [x] Compléter `docs/Asrta6.3-correction.md` des contrôles de la section 8 dans l’ordre des lots, y compris les écarts non résolus et les essais écartés.
    - [x] Compléter `docs/project/emulations/Tests.Machines.FPS.Reference.md` avec les seules mesures comparables et fidèles, sans écraser les références précédentes.
    - [ ] Compléter `docs/Asrta6.3-correction.md`, section 8.5, avec les comparaisons de jeu qui manquent et la résolution des divergences signalées avant de conclure à un gain reproductible sur chaque machine.

<a id="references"></a>
## 8. Références de mesure et conditions de validation

### 8.1 Historique par machine

[Tableau des six configurations et scénarios](project/emulations/Tests.Machines.FPS.Reference.md). Les lignes ci-dessous conservent les repères Release du diagnostic initial. I et D désignent le débit en FPS des deux moteurs, D/I leur rapport. Chaque base Git peut comporter des modifications locales. Il s’agit de résultats historiques, distincts des contrôles instrumentés de la refonte.

| Machine | Ligne | Base | I | D | D/I | Famille |
|---|---|---|---:|---:|---:|---|
| BbcMicroModelA | Blocs 16 | `4d2393fa5` | 320,705 | 278,451 | 0,868 | BBC |
| BbcMicroModelB | MultiThread | `8c0115b814` | 308,538 | 104,140 | 0,338 | BBC |
| BbcMicroModelBPlus | Référence | `36107b1f9` | 343,505 | 56,749 | 0,165 | BBC |
| BbcMaster128 | Référence | `36107b1f9` | 318,022 | 42,474 | 0,134 | BBC |
| BbcMaster512 | Référence | `36107b1f9` | 149,145 | 6,650 | 0,045 | BBC |
| BbcMasterTurbo | Référence | `36107b1f9` | 203,860 | 14,745 | 0,072 | BBC |
| BbcMicroModelBPlus128 | Référence | `36107b1f9` | 342,228 | 47,211 | 0,138 | BBC |
| BbcMasterET | Référence | `36107b1f9` | 278,940 | 70,234 | 0,252 | BBC |
| BbcMasterCompact | Référence | `36107b1f9` | 296,008 | 80,129 | 0,271 | BBC |
| AcornSystem1 | Référence | `36107b1f9` | N/A | N/A | — | SYS |
| AcornSystem2 | Référence | `36107b1f9` | — | — | — | SYS |
| AcornSystem3 | Référence | `36107b1f9` | 704,117 | 70,538 | 0,100 | SYS |
| AcornSystem4 | Référence | `36107b1f9` | 625,501 | 70,591 | 0,113 | SYS |
| AcornSystem5 | Référence | `36107b1f9` | 287,505 | 39,451 | 0,137 | SYS |
| AcornAtom | Référence | `36107b1f9` | 874,716 | 73,645 | 0,084 | 8A |
| AcornElectron | Référence | `36107b1f9` | 303,096 | 60,822 | 0,201 | 8A |
| AcornArchimedes | Référence | `36107b1f9` | 178,761 | 95,695 | 0,535 | ARM |
| AcornA3000 | Référence | `36107b1f9` | 178,322 | 97,629 | 0,547 | ARM |
| AcornA3010 | Référence | `36107b1f9` | 91,788 | 55,156 | 0,601 | ARM |
| AcornA3020 | Référence | `36107b1f9` | 75,818 | 52,627 | 0,694 | ARM |
| AcornA4000 | Référence | `36107b1f9` | 88,258 | 55,897 | 0,633 | ARM |
| Sg1000 | Référence | `36107b1f9` | 3458,579 | 141,410 | 0,041 | Z80 |
| Sc3000 | Référence | `36107b1f9` | 3842,501 | 146,217 | 0,038 | Z80 |
| MarkIII | Référence | `36107b1f9` | 3634,817 | 265,441 | 0,073 | Z80 |
| MasterSystem | Blocs 32 | `4d2393fa5` | 4206,172 | 1953,800 | 0,465 | Z80 |
| MasterSystemII | Référence | `36107b1f9` | 3840,102 | 241,621 | 0,063 | Z80 |
| GameGear | Référence | `36107b1f9` | 5004,113 | 251,724 | 0,050 | Z80 |
| MegaDrive | Référence | `36107b1f9` | 361,396 | 79,956 | 0,221 | MD |
| MegaDriveII | Référence | `36107b1f9` | 321,592 | 75,110 | 0,234 | MD |
| MegaCd | Référence | `36107b1f9` | 306,162 | 45,435 | 0,148 | CD |
| MegaCdII | Référence | `36107b1f9` | 301,769 | 44,692 | 0,148 | CD |
| Pico | Référence | `36107b1f9` | 460,716 | 177,679 | 0,386 | MD |
| ThirtyTwoX | Référence | `36107b1f9` | 88,472 | 7,238 | 0,082 | 32X |
| MegaCdThirtyTwoX | Référence | `36107b1f9` | 89,554 | 6,989 | 0,078 | CD + 32X |
| Saturn | Refonte chip | `2b2cb4b93e` | 43,322 | 0,336 | 0,008 | SAT |
| Sf7000 | Refonte chip | `2b2cb4b93e` | 4693,273 | 2203,469 | 0,469 | Z80 |
| Dreamcast | Refonte chip ×8 | `2b2cb4b93e` | 87,605 | 288,721 | 3,296 | DC |
| Dreamcast | Refonte chip ×1 | `2b2cb4b93e` | 20,993 | 81,566 | 3,885 | DC |

Pour les 35 machines disposant d’une paire de mesures, le moteur natif était derrière sur 34. Sur Dreamcast, des défauts de rendu interdisent de retenir le rapport comme gain fonctionnel. System 1 a un afficheur à chiffres et System 2 n’a pas de référence de débit. La longueur des blocs d’un essai ne fixe pas le réglage de la machine.

[Campagne de référence Sega](project/chips/Controllers/Hitachi/SMPC.md). Les temps ci-dessous viennent des durées et des nombres de trames avant arrondi.

| Cas | I, trames / secondes | D, trames / secondes | I → D en ms/trame | Lecture |
|---|---|---|---:|---|
| Saturn, NiGHTS PAL | 1 300 / 30,008 | 11 / 32,755 | 23,083 → 2 977,703 | Environ 129 fois plus long en D. Les deux modes divergent déjà de la référence historique avant le changement de moteur. |
| SF7000, BOMBER | 140 799 / 30,000 | 66 105 / 30,000 | 0,213 → 0,454 | Surcoût global de 0,241 ms. Restauration identique, progression étudiée séparément. |
| Dreamcast, Mortal Kombat Gold ×1 | 630 / 30,010 | 2 447 / 30,000 | 47,635 → 12,260 | Personnages déformés en D. Le ratio identique n’établit pas l’équivalence d’exécution. |
| Dreamcast, même jeu ×8 | 2 629 / 30,010 | 8 662 / 30,001 | 11,415 → 3,464 | Déformation également visible. Garder cette série distincte du ×1. |

À 150 FPS, une trame dispose de 6,667 ms. À 400 FPS, elle dispose de 2,500 ms. Sur les 12,260 ms du diagnostic Dreamcast ×1, il aurait fallu retirer respectivement 5,593 et 9,760 ms à progression identique. Ce calcul ne prédit pas la cadence du moteur corrigé.

### 8.2 Saturn, SF‑7000 et cache commun

**État initial.** `36107b1f9` avec modifications locales, empreinte SHA‑256 Chips `E0064A0FF32E5CAC747A4ADEFCCF271D8B44870C87BDE9AE1553FB4F218A2FE7`, donnait `EAEC753A…` à la trame 2 731. La série initiale de la refonte donnait `52076101…`. Avant correction, INTBACK arrivait à 26 contre 32 et l’activation du secondaire à 430 contre 436, avec le CD encore au secteur 150 au premier écart. La correction des branches et de DT/BF a rétabli INTBACK à 32. Les contrôles de durée SH‑2 sont passés de 8 à 16 réussites sur les branches puis à 29 avec les cas longs. Références conservées pour les [branches SH‑2, sections 6.1.6, 6.1.7 et tables BT et DT](https://www.renesas.com/en/document/mas/sh-1sh-2sh-dsp-software-manual?r=1054706#page=153), les [calculs longs](https://www.renesas.com/en/document/mas/sh-1sh-2sh-dsp-software-manual?r=1054686#page=116), les [opérations logiques en mémoire](https://www.renesas.com/ja/document/mas/sh-1sh-2sh-dsp-software-manual?language=en&r=1055076#page=118) et les [transferts de contrôle](https://www.renesas.com/en/document/mas/sh-1sh-2sh-dsp-software-manual?r=1054636#page=122).

**Après correction.** L’activation revient à 436. Face à l’ancienne version, les entrées concordent pendant 2 731 trames, 2 205 images et 2 342 trames de PCM sont identiques. Premier écart 68000 à 84, PCM à 125, image à 1 779. L’image finale `BE16C008…` diffère sur 12 629 pixels. L’ancienne exécution ne débitait pas les cinq cycles du chemin d’IRQ actuel. Il reste à départager les autres différences. Entre moteurs actuels, sur la série `Latency`, les 120 trames contrôlées concordent pour les relevés des deux SH‑2, du 68000, de la SCU et du SCSP, l’image et le PCM. Ni ce contrôle ni le précédent ne prouve à lui seul la conformité matérielle.

**Avant la séparation des clés.** Sur `Domains`, les douze trames commencent après 2 731 trames de rejeu. Les tailles ne comprennent pas les entrées propres au runtime.

| Processeur | Domaines actifs / vides | Domaines à une entrée | Entrées / maximum par domaine | Tables | Octets des tables | Octets de code | Accès servis | Compilations |
|---|---:|---:|---:|---:|---:|---:|---:|---:|
| SH‑2 principal | 1 702 / 1 663 | 1 066 | 4 096 / 168 | 29 342 | 60 092 416 | 3 500 856 | 4 466 428 | 105 239 |
| SH‑2 secondaire | 991 / 0 | 656 | 1 841 / 33 | 7 366 | 15 085 568 | 1 571 432 | 5 448 936 | 1 841 |
| C68k | 425 / 0 | 268 | 825 / 27 | 3 186 | 6 524 928 | 1 401 376 | 269 916 | 825 |

Le maître avait retiré 101 143 propriétaires au plafond de 4 096, sans saturation de l’arène ni invalidation explicite durant la fenêtre. Les douze purges CCR du secondaire ne demandaient pas de vidage natif. Avec `Opcode`, chaque SH‑2 utilise un domaine et les tables mesurent respectivement 436 224 et 366 592 octets. Les séries `BeforeCache` et `Cache` portaient les empreintes `8CAE642AB618` et `5600682804F5`. Les résultats par trame figurent en section 1.

**Mesures intrinsèques historiques sur x64.** Les durées ci-dessous sont des médianes de sept lots pour chaque série. Chaque paire a son propre protocole. Elles ne s’additionnent pas.

| Opération | Release avant → après | Debug avant → après | Périmètre et limites |
|---|---:|---:|---|
| Retrait ciblé, 64 parmi 1 024 domaines | 294,13 → 20,51 µs | — | Hors compilation. Étendues 243,11–335,27 puis 19,56–23,70 µs. Aucune allocation gérée mesurée pendant le retrait. |
| Purge de 2³² octets, deux racines | 14,03 ms → 34,0 µs | 54,26 ms → 45,9 µs | Deux chauffes. Étendues Release 9,87–67,84 ms puis 31–79 µs. |
| Écriture de deux octets au même endroit | 47,9 → 42,7 µs | 44,2 → 35,3 µs | Séries chevauchantes. |
| Restauration 6502, 64 racines | 960,6 → 677,7 µs | 999,5 → 1 070 µs | 536 → 0 octet géré. Debug +7,1 % en médiane avec recouvrement, 731–1 294 puis 615–1 685 µs. [Contrôles NMOS et CMOS](../tests/RetroMediaLab.Chips.Tests/CPU/MOS/MCS6500/6502/Mos.6502.Dynarec.Cache.Tests.cs). |
| Retrait de capacité, SH‑2 | 339,72 → 192,02 µs | 302,65 → 284,56 µs | Par instruction sur 512 PC inédits, cache plein, 256 racines. Recouvrement en Debug. |
| Retrait de capacité, C68k | 201,66 → 198,71 µs | 516,82 → 313,40 µs | Même charge avec 4 096 racines. Recouvrement en Release. |
| Sélection par mot SH‑2 | 315,41 → 1,12 µs | 329,80 → 2,01 µs | Par instruction, 512 PC et 64 MOV. Release 55 347 → 0 octet par instruction. Boucle déjà en cache moins rapide en Release, 1,24 → 1,44 µs. |
| Enchaînement SH‑2, 512 MOV | 1 121,48 → 179,10 ns | 2 014,26 → 262,30 ns | Par instruction, sans allocation mesurée. |
| Enchaînement SH‑2, boucle déjà en cache | 1 439,06 → 201,56 ns | 2 003,12 → 309,38 ns | Boucle de 64 mots. [Changement de mot, purge et reprise](../tests/RetroMediaLab.Chips.Tests/CPU/Hitachi/Sh2.Dynarec.Cache.Tests.cs). 38 cas ciblés dans chaque configuration. |

**Bancs Sega.** Sur SF‑7000, Bomber, l’état rechargé concorde et les 120 trames présentent 81 images distinctes, mêmes registres Z80, images et PCM. La série comporte 31 440 appels et 134 sorties `CodeMissing`. Les 32 cas ciblés d’intégration Sega, dont huit sélections indépendantes, ont été exécutés isolément. L’ancienne compilation globale de `RetroMediaLab.LocalEmulationTests` échouait notamment sur les contrats Holly, SH7034 et AIC010. Le résultat ciblé ne couvre pas l’ensemble du projet.

#### Réutilisation des corps par instruction acquise

Le mot acquis sélectionne le calcul SH‑1. Le profil de l’unité et la phase réelle distinguent les exécutions. À la sortie, le PC et l’adresse du slot proviennent de l’état invité. Le [contrôle SH‑1](../tests/RetroMediaLab.Chips.Tests/CPU/Hitachi/SH1/Sh1.Dynarec.Cache.Tests.cs) rejoue un même branchement à deux adresses puis réécrit le slot. Les deux moteurs lisent chaque mot une fois et livrent trois cycles au DMA après le slot.

Mesures locales en ns par instruction, sept lots après deux lots de chauffe, allocation médiane en octets gérés par instruction. Le cas des nouvelles adresses présente 256 mots par lot parmi 64 `MOV` déjà rencontrés. Le premier relevé sur 4 096 adresses chaudes variait de 1 011 à 4 437 ns après modification en Release. Pour contrôler le risque de régression, chaque lot de la seconde série répète les 4 096 adresses 32 fois avec une passe supplémentaire avant la chauffe, en inversant l’ordre des versions. La dispersion empêche de donner un facteur durable à chaud. Le gain net concerne la réutilisation à une nouvelle adresse. Le SH‑1 du contrôleur CD bas niveau n’est pas à l’origine du débit Saturn mesuré en section 1.

| Unité et série | Médiane avant → après | Écart | Moyenne avant → après | Étendue avant → après | Octets alloués avant → après |
|---|---:|---:|---:|---:|---:|
| SH‑1, nouvelles adresses Release | 293 119,53 → 1 124,22 | -99,62 % | 295 879,46 → 1 045,53 | 278 584,38–317 844,14 → 900,78–1 158,98 | 71 459,75 → 0,00 |
| SH‑1, nouvelles adresses Debug | 317 954,30 → 1 419,53 | -99,55 % | 318 038,39 → 1 394,47 | 278 323,05–362 604,30 → 1 182,42–1 557,81 | 71 603,75 → 0,00 |
| SH‑1, mêmes adresses Release | 814,50 → 198,20 | -75,67 % | 711,00 → 238,25 | 214,43–1 098,81 → 156,04–539,63 | 0,00 → 0,00 |
| SH‑1, mêmes adresses Debug | 999,86 → 957,67 | -4,22 % | 1 003,93 → 1 001,03 | 978,05–1 051,20 → 941,71–1 142,95 | 0,00 → 0,00 |
| 68000 audio, nouvelles adresses Release | 353 615,23 → 1 251,95 | -99,65 % | 353 697,55 → 1 253,74 | 330 530,86–376 973,44 → 1 226,56–1 292,97 | 98 372,88 → 0,00 |
| 68000 audio, nouvelles adresses Debug | 407 000,78 → 1 091,02 | -99,73 % | 404 975,84 → 1 085,72 | 371 042,58–444 366,80 → 1 071,48–1 098,83 | 98 516,88 → 0,00 |
| 68000 audio, première série à chaud Release | 949,37 → 1 104,91 | 16,38 % | 830,08 → 944,11 | 189,17–1 435,87 → 187,10–1 378,89 | 0,00 → 0,00 |
| 68000 audio, première série à chaud Debug | 1 111,66 → 1 040,40 | -6,41 % | 1 138,90 → 1 036,77 | 1 100,28–1 226,60 → 956,43–1 158,45 | 0,00 → 0,00 |
| 68000 audio, chauffe prolongée Release | 226,21 → 180,16 | -20,36 % | 225,50 → 186,93 | 194,34–246,83 → 162,66–209,90 | 0,00 → 0,00 |
| 68000 audio, chauffe prolongée Debug | 1 255,69 → 1 061,97 | -15,43 % | 1 270,15 → 1 062,46 | 1 116,81–1 577,32 → 994,47–1 120,57 | 0,00 → 0,00 |
| 68000 sans prélecture, nouvelles adresses Release | 443 046,88 → 2 100,39 | -99,53 % | 442 692,08 → 2 047,16 | 425 279,69–468 501,56 → 1 803,91–2 207,81 | 113 506,56 → 0,00 |
| 68000 sans prélecture, nouvelles adresses Debug | 472 078,12 → 1 598,05 | -99,66 % | 469 947,77 → 1 610,77 | 429 799,22–521 424,22 → 1 525,00–1 752,73 | 113 650,56 → 0,00 |
| 68000 sans prélecture, à chaud Release | 340,42 → 265,21 | -22,09 % | 506,24 → 257,98 | 283,39–996,30 → 226,10–282,39 | 0,00 → 0,00 |
| 68000 sans prélecture, à chaud Debug | 1 647,14 → 1 560,02 | -5,29 % | 1 646,21 → 1 563,68 | 1 601,60–1 710,95 → 1 538,64–1 597,87 | 0,00 → 0,00 |
| 68000 avec prélecture, nouvelles adresses Release | 132 967,19 → 215,23 | -99,84 % | 134 331,81 → 214,01 | 107 994,14–154 687,50 → 205,47–217,97 | 113 506,56 → 0,00 |
| 68000 avec prélecture, nouvelles adresses Debug | 427 931,64 → 1 289,06 | -99,70 % | 425 639,90 → 1 293,03 | 403 630,47–461 182,03 → 1 281,64–1 316,02 | 113 650,56 → 0,00 |
| 68000 avec prélecture, à chaud Release | 270,40 → 276,91 | 2,41 % | 273,01 → 279,59 | 257,56–291,49 → 244,84–313,28 | 0,00 → 0,00 |
| 68000 avec prélecture, à chaud Debug | 1 691,05 → 1 588,85 | -6,04 % | 1 697,09 → 1 561,89 | 1 615,90–1 814,65 → 1 441,70–1 632,38 | 0,00 → 0,00 |
| ARM2, nouveaux couples Release | 291 442,19 → 278 968,75 | -4,28 % | 293 259,15 → 277 558,71 | 264 814,06–328 291,41 → 259 556,25–301 642,19 | 93 126,25 → 88 329,75 |
| ARM2, nouveaux couples Debug | 372 915,62 → 328 789,84 | -11,83 % | 368 725,56 → 341 370,53 | 322 763,28–403 494,53 → 304 874,22–445 378,12 | 93 198,25 → 88 404,69 |
| ARM2, boucle à chaud Release | 226,05 → 35,46 | -84,31 % | 236,50 → 35,45 | 207,36–281,97 → 31,54–41,72 | 0,00 → 0,00 |
| ARM2, boucle à chaud Debug | 537,95 → 185,91 | -65,44 % | 560,63 → 189,27 | 476,57–654,32 → 158,81–231,48 | 0,00 → 0,00 |

Le [contrôle 68000 audio](../tests/RetroMediaLab.Chips.Tests/CPU/Motorola/M68000/C68k.Dynarec.Cache.Tests.cs) couvre la sélection de banque, le changement de mot et d’extension, ainsi que l’unicité des lectures. Le mot chargé sélectionne le calcul. La banque et le PC réels déterminent les extensions et la reprise. Même protocole que pour le SH‑1 avec 64 valeurs de `MOVEQ`. La première série à chaud varie d’un facteur supérieur à sept en Release. Après cinq passes de 32 × 4 096 instructions avant les deux lots de chauffe, ordre après puis avant, les médianes baissent dans les deux configurations.

**Saturn, 12 trames de contrôle Release, de Poll à C68.** Les domaines du 68000 passent de 425 à un seul, les compilations de 825 à 425, les tables de 6 524 928 à 258 048 octets et le code de 1 401 376 à 646 236 octets. Aucun écart sur les neuf contrôles par trame. Avec la compilation initiale, 3,5333 → 3,5621 s (+0,81 % sur une paire). Le gain de mémoire est confirmé. Les 270 741 entrées du 68000 persistent. Le regroupement des instructions et des accès reste nécessaire.

Le [68000 de la famille Mega Drive](../tests/RetroMediaLab.Chips.Tests/CPU/Motorola/M68000/M68000.Dynarec.Cache.Tests.cs) lit ses opérandes dans IR et son PC dans l’état propre au processeur. Trois `MOVEQ` avec des registres et immédiats différents puis un `ADDQ.L` à la première adresse produisent deux corps. Les lectures du bus et le contexte final concordent avec l’interpréteur, avec et sans prélecture. Même protocole local et unités que pour le 68000 audio, cinq passes avant la chauffe des adresses répétées. La première série sans prélecture inclut la montée en régime du code hôte. Comparer les versions au sein de chaque ligne. La médiane Release à chaud avec prélecture varie de +2,41 %, dans des étendues qui se recouvrent. Le bénéfice établi est la suppression des compilations par adresse pour un calcul identique. Ce contrôle ne mesure ni les transferts de la carte ni les FPS.

Sur [ARM2, ARM3 et ARM250](../tests/RetroMediaLab.Chips.Tests/CPU/ARM/Common/ARM26/Arm26.Dynarec.Block.Tests.cs), le mode et le modèle identifient le domaine. Les mots préchargés proviennent du pipeline du processeur, y compris après un changement de mémoire. À chaque instruction, l’adresse et le mot attendu sont contrôlés avant l’accès suivant. Si le mot diffère, les blocs dépendants sont retirés après le retour du code natif. Aucun accès n’est rejoué. Les 13 contrôles ciblés passent dans les deux configurations, dont la réécriture du premier et du second mot après prélecture, les interruptions, les abandons et la restauration du cache ARM3.

Mesure locale ARM2 sur 1 152 additions immédiates puis retour au début. Sept lots de 128 instructions après deux lots de chauffe aux adresses nouvelles. À chaud, cinq passes puis deux lots de chauffe et sept lots de 80 tours complets. La permission et la lecture restent à la charge du bus. Le débit mesuré ici exclut le reste de la carte Acorn.

**Durée de vie des tables communes.** Un seul abonnement à la mémoire par moteur avertit ses domaines. La dernière entrée retirée entraîne la libération de la table. Si du code natif en utilise encore l’adresse, la table reste vivante jusqu’à la sortie de l’appel. Une installation dans le même domaine peut réutiliser sa table. Le [contrôle de l’API native actuelle](../tests/RetroMediaLab.Chips.Tests/Common/Dynarec/Dynarec.Cache.Corrections.Tests.cs) couvre capacité, seconde page, alias, propriétaires distincts et révocation pendant un service natif. Avec les producteurs concernés, 27 cas passent en Debug et en Release, en dehors des mesures. Les anciennes suites `Jit` ciblent une API antérieure.

Temps en ns par opération, sept lots après deux lots de chauffe, octets gérés par opération. Huit corps maximum et 288 modes successifs avec deux entrées par corps. Mesurer d’abord par lots de 32 installations, puis 65 536 entrées déjà compilées ou 4 096 invalidations du mot voisin. La médiane de remplacement hors fermeture monte de 52,94 % en Release, dans une série très dispersée. La nouvelle version libère les tables pendant ce parcours. L’ancienne en reporte le coût à la fermeture. En inversant l’ordre des versions et en incluant quatre vies complètes de 288 modes par lot, la médiane Release baisse de 21,65 %. Les deux mesures décrivent des coûts distincts. Aucune extrapolation à la cadence d’une machine.

| Opération | Médiane avant → après | Écart | Moyenne avant → après | Étendue avant → après | Octets alloués avant → après |
|---|---:|---:|---:|---:|---:|
| Installation, fermeture exclue Release | 85 956,25 → 131 465,62 | 52,94 % | 111 774,11 → 138 303,12 | 76 868,75–249 409,38 → 75 443,75–270 943,75 | 17 720,75 → 17 600,00 |
| Installation, fermeture exclue Debug | 115 496,88 → 175 612,50 | 52,05 % | 127 323,66 → 206 289,73 | 99 990,62–220 681,25 → 121 521,88–312 703,12 | 17 864,75 → 17 744,00 |
| Entrée déjà compilée Release | 268,14 → 159,54 | -40,50 % | 276,11 → 171,29 | 157,65–537,03 → 150,23–214,58 | 0,00 → 0,00 |
| Entrée déjà compilée Debug | 761,93 → 756,68 | -0,69 % | 765,01 → 764,24 | 714,72–811,71 → 711,57–844,26 | 0,00 → 0,00 |
| Invalidation voisine Release | 3 016,89 → 2 688,43 | -10,89 % | 4 610,62 → 2 699,56 | 2 749,05–13 378,39 → 2 211,89–3 282,84 | 0,00 → 0,00 |
| Invalidation voisine Debug | 11 623,02 → 2 849,29 | -75,49 % | 11 655,46 → 2 951,84 | 11 003,64–12 429,98 → 2 700,78–3 409,69 | 0,00 → 0,00 |
| Installation, cycle complet Release | 110 563,72 → 86 623,52 | -21,65 % | 103 246,14 → 86 643,81 | 82 487,24–118 996,18 → 65 820,49–108 689,84 | 17 871,83 → 17 650,39 |
| Installation, cycle complet Debug | 95 407,90 → 88 118,58 | -7,64 % | 98 488,77 → 95 024,32 | 85 574,57–122 597,48 → 77 125,09–144 287,59 | 18 016,92 → 17 795,47 |

#### SH‑2, contrôle et accès en fin de séquence

Le traducteur admet un préfixe de calculs sur registres, puis un seul transfert ou branchement. Il place le PC sur cette dernière instruction avant qu’elle ne lise la mémoire ou ne calcule la destination. Le mot suivant un saut différé conserve sa propre date. Le bus doit déjà fournir la fenêtre de code. Chaque mot consomme son attente, y compris pour le 32X en gros-boutiste. Les lectures avec attente conditionnelle restent individuelles. Une limite de page, une observation, une IRQ recevable ou une échéance coupe la suite. Les plafonds explicites de la carte restent prioritaires. Le défaut de 4 096 liaisons était inférieur au nombre de corps du premier rejeu. Le nouveau plafond par défaut correspond à l’espace d’opcodes 16 bits, avec une arène native toujours limitée à 16 Mio par instance.

Contrôle local sur sept lots de 16 384 tours après sept lots de chauffe. La première boucle enchaîne `MOV`, `ADD`, `CMP/EQ` et `BF`. La seconde ajoute deux fois un à une adresse, lit un octet à cette adresse et revient par `BRA` et `NOP`. Vérifications par lot du compteur de cycles, du PC et de R0. Temps en ns par tour, allocation en octets gérés par tour. La lecture en Debug varie dans des intervalles qui se recouvrent. La dispersion du premier lot Release empêche de généraliser son gain.

| Boucle et mode | Médiane avant → après | Écart | Moyenne avant → après | Min–max avant → après | Allocation avant → après |
|---|---:|---:|---:|---:|---:|
| Branche dynarec Release | 409,87 → 369,09 | -9,95 % | 410,29 → 377,27 | 396,30–434,28 → 337,73–458,37 | 0,00 → 0,00 |
| Branche dynarec Debug | 536,99 → 405,45 | -24,50 % | 567,56 → 422,41 | 496,40–826,09 → 402,70–458,97 | 0,00 → 0,00 |
| Branche interpréteur Release | 79,79 → 76,53 | -4,09 % | 86,69 → 86,63 | 77,01–119,46 → 73,10–116,19 | 0,00 → 0,00 |
| Branche interpréteur Debug | 385,74 → 361,64 | -6,25 % | 391,76 → 371,46 | 362,55–436,68 → 342,93–429,91 | 0,00 → 0,00 |
| Lecture dynarec Release | 1 557,09 → 166,91 | -89,28 % | 1 557,00 → 252,19 | 1 507,52–1 637,10 → 140,83–777,29 | 0,00 → 0,00 |
| Lecture dynarec Debug | 1 010,23 → 1 037,99 | 2,75 % | 1 023,17 → 1 042,81 | 979,30–1 076,11 → 900,63–1 317,31 | 0,00 → 0,00 |
| Lecture interpréteur Release | 150,96 → 141,42 | -6,32 % | 160,22 → 146,90 | 148,76–194,07 → 140,33–178,72 | 0,00 → 0,00 |
| Lecture interpréteur Debug | 657,76 → 617,44 | -6,13 % | 647,66 → 618,29 | 585,58–702,87 → 578,81–658,15 | 0,00 → 0,00 |

Les 57 contrôles ciblés passent dans les deux configurations. [Le contrôle SH‑2](../tests/RetroMediaLab.Chips.Tests/CPU/Hitachi/Sh2.Dynarec.Cache.Tests.cs) suit aussi le changement de page, la base relative au PC, le saut pris ou non, le créneau de retard et les événements. **Saturn**, séquence froide des douze trames après rejeu, même protocole sous compteurs. `BeforeControl` (puces `77C2699211B2`) donne 3,352799 s, `Control` (`24A21E22AF2E`) 3,205200 s, soit −4,40 % en un passage. L’interpréteur sur la seconde version prend 0,119010 s. Les neuf champs de chaque trame concordent entre versions et entre moteurs. Le nombre de corps compilés monte de 3 806 à 4 475 sur le maître et de 1 115 à 1 314 sur l’esclave. Le 68000 continue d’entrer 270 741 fois.

**32X** en Release. Faute des trois BIOS du scénario Space Harrier aux emplacements de référence, utilisation du programme du [test d’intégration de la cartouche](../tests/RetroMediaLab.LocalEmulationTests/Emulation/Sega/SegaEmu/Mega32XIntegrationTests.cs), chargé sur la carte de production. Les deux SH7095 écrivent `0011` et `0022`. À chaque trame sont relevés image, PCM, PC, cycles, SR et les seize registres de chaque processeur. Même empreinte cumulée sur cinq trames (`C4926EBF31AC322B`) en interpréteur et en dynarec, avant et après. Les durées à froid varient de 161,89 à 107,15 ms en interpréteur et de 331,75 à 393,01 ms en dynarec. Un seul démarrage par cas, sans conclusion de débit en jeu. Le programme entre immédiatement dans une boucle `BRA` avec créneau vide que seul l’interpréteur regroupait.

**Saturn après chauffe.** Sous les compteurs et la collecte EventPipe de la section 1.1, `Control` termine 1 260 trames en 30,016 s après 314 trames de chauffe, soit **41,98 FPS** contre 28,06 pour `Poll` (+49,6 % de débit observé). Les points de fin diffèrent. Aucune attribution à la seule taille du cache, les changements G1 et les nouvelles séquences sont également présents. Sur le maître, 895 compilations, aucun retrait de capacité ou d’arène, aucune invalidation et 9 867 828 octets natifs en fin de fenêtre. L’esclave compile 74 corps. Le son effectue 28 977 810 entrées et autant d’unités. Sur le fil principal, les piles qui passent par `Sh7095.Execute` couvrent 70,32 % des échantillons pondérés et `C68k.Execute` 25,28 %. Les échantillons à la frontière native ne distinguent pas le coût de chaque opération émise. Ce débit reste inférieur à celui de l’interpréteur sur `Poll`.

#### Attente SH‑2 sur les deux cartes

L’ancien interpréteur relisait le ou les mots voisins par le bus pour reconnaître les boucles `BRA / NOP` et `NOP / BRA / NOP`. Le dynarec déroulait chaque tour. La nouvelle entrée commune regarde les mots de la fenêtre déjà mappée. Pour une vue dont les attentes dépendent du bus, `ISh2NativeIdleBus` doit certifier la durée. L’algorithme tient compte des créneaux, de la prochaine échéance et du budget, dans l’esprit des limites de Kronos et de beebjit (section 2). Une interruption recevable, une observation, une commande en attente ou un mot hors fenêtre impose l’exécution ordinaire. Le premier essai traitait uniquement l’entrée par `BRA`. Sur la boucle longue, l’interpréteur Release est alors passé de 243,26 à 461,04 ns. Prendre aussi l’entrée par `NOP` supprime les tours partiels. La vérification compare les deux entrées à l’interprétation sans regroupement, avec zéro ou deux attentes et un événement qui réécrit le créneau.

Sept lots de 1 024 tranches de 96 cycles après sept de chauffe. Temps en ns et octets gérés par tranche. Les valeurs extrêmes influencent fortement les moyennes du premier cas interprété. 63 contrôles ciblés passent en Debug et en Release, dont deux pour les mesures. Les calculs anticipés de durée concernent uniquement ces boucles sans effet, hors observation.

| Boucle et mode | Médiane avant → après | Écart | Moyenne avant → après | Min–max avant → après | Allocation avant → après |
|---|---:|---:|---:|---:|---:|
| BRA / NOP dynarec Release | 9 346,19 → 283,69 | -96,96 % | 9 247,06 → 293,83 | 9 002,64–9 429,98 → 243,36–368,65 | 0,00 → 0,00 |
| BRA / NOP dynarec Debug | 13 935,16 → 449,41 | -96,77 % | 15 777,35 → 451,20 | 13 280,08–21 905,86 → 443,46–461,91 | 0,00 → 0,00 |
| BRA / NOP interpréteur Release | 190,53 → 152,64 | -19,89 % | 2 648,74 → 2 689,27 | 184,28–17 344,43 → 135,25–17 932,03 | 0,00 → 0,00 |
| BRA / NOP interpréteur Debug | 322,85 → 243,36 | -24,62 % | 323,84 → 229,23 | 310,84–349,51 → 196,68–265,62 | 0,00 → 0,00 |
| NOP / BRA / NOP dynarec Release | 11 944,34 → 361,13 | -96,98 % | 10 600,11 → 348,39 | 3 262,30–18 967,58 → 289,45–393,55 | 0,00 → 0,00 |
| NOP / BRA / NOP dynarec Debug | 16 499,12 → 534,96 | -96,76 % | 16 431,31 → 559,93 | 15 657,91–17 063,48 → 467,87–721,58 | 0,00 → 0,00 |
| NOP / BRA / NOP interpréteur Release | 243,26 → 123,93 | -49,05 % | 244,34 → 127,48 | 240,82–249,51 → 120,12–150,49 | 0,00 → 0,00 |
| NOP / BRA / NOP interpréteur Debug | 439,94 → 225,10 | -48,83 % | 674,26 → 225,28 | 416,99–1 932,13 → 214,75–230,37 | 0,00 → 0,00 |

Sur 32X, les cinq trames du même programme après la correction prennent 114,56 ms en interpréteur et 234,33 ms en dynarec. Avec la carte `MegaCdThirtyTwoXMachine` (MCE1, LC8951, programme synthétique comme BIOS CD), 57,28 et 88,69 ms dans le même processus, après la première carte. L’essai initial avec le mauvais constructeur et sans révision CD échouait dans l’initialisation du banc. Le second utilise la carte dédiée et la configuration du modèle. L’empreinte des quatre exécutions reste `C4926EBF31AC322B`, les PC `06000206` et `06000214` et les signaux `0011` et `0022`. Ces durées incluent le coût initial. Ce scénario vérifie le montage et les échanges, sans accès au disque ni mesure de débit de jeu.

Sur Saturn, `Idle` (puces `3F0473140554`) et son second passage sous le même binaire prennent 3,904218 et 3,531263 s contre 3,205200 s sur `Control` pour douze trames à froid. Les deux valeurs sont supérieures de 21,81 % et 10,17 %. L’interpréteur varie aussi de 0,119010 à 0,139699 s. Les contrôles par trame concordent avec les deux moteurs. Tous les compteurs natifs du maître, de l’esclave et du son restent identiques à `Control`, y compris les 2 045 445, 1 496 029 et 270 741 unités. Le programme ne retire donc pas de travail natif mesurable de ces boucles sur cette séquence. La dispersion entre démarrages ne permet pas d’isoler le surcoût. Le gain du banc SH‑2 ne constitue pas un gain Saturn.

#### 68000, tranches audio et accès au bus

Dans la référence Yabause (`c68kexec.c`, lignes 166–271), le processeur reste dans son exécution tant que la tranche le permet. Dans SegaEmu, le SCSP fournit déjà une date de synchronisation et garde le reliquat de cycles. C’est le 68000 qui réentrait dans le moteur natif après chaque mot. `Ret` débite désormais les cycles et, si la tranche continue, publie le temps restant avant l’accès, lit le mot au PC courant, avance le PC et enchaîne par ce mot. Une absence de code traduit conserve le mot déjà consommé. Les sorties qui demandent un contrôle d’interruption ou l’arrêt gardent leur point de sortie. L’état du bus et la fenêtre de lecture sont réévalués lors des changements de banque.

[Banc de contrôle](../tests/RetroMediaLab.Chips.Tests/CPU/Motorola/M68000/C68k.Dynarec.Cache.Tests.cs) et cache commun, 16 cas passés dans chaque configuration, dont deux pour la mesure. L’IRQ 7 pendant `MOVE.W (A0),D0` empile `00010004`, le vecteur 31 est lu une seule fois et l’exécution s’arrête à `00020000`. Un autre scénario réécrit le mot suivant pendant la lecture de données et vérifie que le budget n’entraîne aucune anticipation. Le mot suivant doit être choisi après cette lecture.

Sept lots après sept de chauffe, 16 384 `MOVEQ #7,D0` par lot, 16 instructions par appel de 64 cycles. Contrôle du PC, du résultat, du débit de cycles et du nombre de lectures de bus. Un mot mappé ne doit déclencher aucune lecture externe. Mesure en ns par instruction et octets gérés par instruction.

| Chemin et mode | Médiane avant → après | Écart | Moyenne avant → après | Min–max avant → après | Allocation avant → après |
|---|---:|---:|---:|---:|---:|
| Mémoire directe dynarec Release | 1 616,26 → 82,09 | -94,92 % | 1 626,58 → 93,18 | 1 491,24–1 750,87 → 75,61–161,09 | 0,00 → 0,00 |
| Mémoire directe dynarec Debug | 1 616,92 → 125,79 | -92,22 % | 1 655,56 → 120,75 | 1 285,59–1 904,15 → 100,16–132,46 | 0,00 → 0,00 |
| Mémoire directe interpréteur Release | 55,36 → 38,39 | -30,65 % | 55,61 → 38,60 | 50,82–63,82 → 38,04–39,78 | 0,00 → 0,00 |
| Mémoire directe interpréteur Debug | 76,72 → 55,58 | -27,55 % | 75,31 → 59,48 | 65,12–82,27 → 51,52–74,38 | 0,00 → 0,00 |
| Bus dynarec Release | 1 353,61 → 125,91 | -90,70 % | 1 305,61 → 129,81 | 1 023,97–1 451,11 → 114,88–162,23 | 0,00 → 0,00 |
| Bus dynarec Debug | 1 537,81 → 191,19 | -87,57 % | 1 513,05 → 181,30 | 1 265,58–1 647,17 → 139,61–206,10 | 0,00 → 0,00 |
| Bus interpréteur Release | 47,77 → 33,41 | -30,06 % | 48,25 → 35,89 | 47,06–51,47 → 32,62–46,09 | 0,00 → 0,00 |
| Bus interpréteur Debug | 64,65 → 64,61 | -0,06 % | 64,58 → 57,62 | 63,84–65,47 → 37,38–66,72 | 0,00 → 0,00 |

Sur les douze trames Saturn sous compteurs, `IdleRepeat` et `Sound` (`EAE9670EDBD3`) exécutent exactement 270 741 unités audio. Les entrées natives du 68000 passent de 270 741 à 37 378 (−86,19 %). Les 425 corps occupent 991 236 octets contre 646 236. La séquence complète passe de 3,531263 à 3,371634 s (−4,52 % sur ce passage). L’interpréteur sur la même version prend 0,134473 s. Les neuf comparaisons par trame concordent entre versions et moteurs. À froid, la variation entre démarrages de la même version dépasse cet écart.

**Régime établi sur la même version.** Après 10 s de chauffe et avec une collecte de 10 s dans une fenêtre de 30 s, sous compteurs, `Sound` fournit 3 996 trames en 30,0078 s (133,17 FPS) en interpréteur et 1 255 en 30,0035 s (41,83 FPS) en dynarec. Le rapport D/I vaut 0,314. Les trames finales diffèrent par construction. L’égalité fonctionnelle décrite plus haut est celle des trames communes contrôlées. L’écart de débit dynarec de −0,36 % face à `Control` ne démontre aucun gain global. Les 28 861 644 instructions du 68000 demandent 3 906 559 entrées natives sur cette fenêtre. Les piles de ce processeur passent de 25,28 à 12,04 % du temps échantillonné du fil principal. Celles du SH7095 passent de 70,32 à 81,17 %. Les deux SH‑2 exécutent 386 057 998 unités sur 7 291 038 entrées du moteur. Ces entrées incluent de nombreux retours intermédiaires vers des services gérés. La trace d’échantillonnage ne dénombre pas ces retours.

**Échéances conservées sur Saturn.** Dans `Saturn.Machine.cs`, le couple reçoit déjà la tranche entière entre deux rendez-vous, avec coupure à HBlank en mode ligne. Le chemin par dixièmes de ligne déclenche HBlank au neuvième. La SCU, le SMPC et le CD reçoivent leurs budgets dans cet ordre. `Saturn.Cpu.Signals.cs` reporte les cycles consommés en excès. `Saturn.Scsp.Host.Sound.Cpu.cs` garde le reliquat de son processeur et borne la tranche SCSP2 au prochain échantillon. Dépasser ces points pourrait déplacer l’ordre des échanges. La réduction du nombre d’entrées du 68000 repose sur le traitement de cette tranche à l’intérieur de la puce. Ces dates ne sont pas modifiées.

#### Où les deux SH‑2 rompent les suites

Sur le même rejeu de douze trames, la collecte temporaire `EdgeCounts` mémorise par processeur l’adresse d’entrée, les mots exécutés, la longueur, le créneau de retard, la présence de la vue de code en mots et l’adresse suivante. Elle n’utilise aucun temps mesuré pendant cette collecte. Les neuf comparaisons par trame concordent avec `Sound`. Une transition exige une entrée suivante, la dernière entrée de chaque processeur est donc exclue. Les transitions peuvent aussi traverser une échéance.

| Processeur | Transitions | Une instruction | Deux | Trois | Quatre | Suite à l’adresse contiguë | Créneau de retard |
|---|---:|---:|---:|---:|---:|---:|---:|
| Maître | 1 416 808 | 1 004 933 | 272 351 | 62 287 | 77 237 | 1 181 589 | 88 113 |
| Esclave | 1 117 390 | 837 547 | 206 454 | 47 984 | 25 405 | 960 673 | 101 176 |

Sur 2 534 198 transitions, 72,70 % partent d’une seule instruction et 84,53 % rejoignent le mot contigu. Toutes ont une vue de code en mots. Le couple adresse et contenu avec son état de branchement n’a qu’une seule cible observée dans 87,16 % des transitions. Cela permet d’orienter la reconstruction, sans présumer que cette cible est immuable. Le choix du PC reste celui de l’instruction.

Parmi les corps isolés, `STS MACH` apparaît 108 790 fois, `DMULS` 84 882 fois et `DT` 119 014 fois. Les deux premiers ne demandent aucun accès au bus et demandent respectivement un et deux cycles de base sur ce chemin. `DT` peut aussi accélérer une boucle et modifie son état de suivi. `MAC.L`, isolé 71 541 fois sur le maître, lit deux opérandes mémoire. On ne peut pas lui appliquer la seule règle des opérations sur registres. Les 512 entrées les plus fréquentes couvrent 1 094 946 transitions sur le maître et 1 047 136 sur l’esclave. Ces observations motivent la construction d’une suite selon ses effets et ses cycles, à la manière du découpage de beebjit et des sorties sur événement de PCSX2. Aucun PC de jeu n’intervient dans sa sélection.

#### Suites SH‑2 à coûts variables et branchement retardé

`Traces` étend les suites aux multiplications, décalages, transferts internes, calculs sur les indicateurs et écritures terminales. Le décodeur compte les cycles de chaque mot et les attentes de lecture. Il réserve le temps du chemin pris avant d’accepter un créneau de retard. Le branchement débite ce supplément seulement s’il est pris. Le dernier mot voit le PC de sa propre instruction. L’exécution séparée reste nécessaire pour une observation, une échéance, une attente ou une interruption au milieu de la suite.

Sur 7 passages de 16 384 tours après 7 passages de chauffe par cas, chaque tour effectue quatre instructions en cinq cycles ou huit instructions en dix cycles. Les mesures portent sur les frais de la boucle entière, y compris les transitions vers la suivante. 67 cas réussis dans chaque configuration, dont les créneaux pris et non pris face à chaque échéance, avec zéro ou deux cycles d’attente. Les deux contrôles de durée vérifient également cycles, PC et résultat. Les temps de la seconde boucle Release restent dispersés.

| Séquence | Médiane avant → après (ns/tour) | Écart | Moyenne (ns/tour) | Min–max (ns/tour) | Allocation médiane (o/tour) |
|---|---:|---:|---:|---:|---:|
| DT, BF/S et créneau, natif Release | 851,96 → 517,97 | -39,20 % | 850,98 → 555,93 | 829,61–861,44 → 478,81–770,09 | 0,00 → 0,00 |
| DT, BF/S et créneau, natif Debug | 768,15 → 712,38 | -7,26 % | 766,27 → 736,91 | 738,64–793,40 → 681,04–834,73 | 0,00 → 0,00 |
| Même boucle, interpréteur Release | 133,35 → 82,60 | -38,06 % | 117,94 → 85,48 | 85,66–147,60 → 76,42–96,83 | 0,00 → 0,00 |
| Même boucle, interpréteur Debug | 448,81 → 584,56 | 30,25 % | 479,38 → 551,36 | 400,51–560,81 → 481,97–599,45 | 0,00 → 0,00 |
| Multiplication, STS, décalage et BRA, natif Release | 1 532,37 → 346,51 | -77,39 % | 1 503,18 → 485,09 | 1 358,44–1 594,15 → 158,91–1 219,17 | 0,00 → 0,00 |
| Multiplication, STS, décalage et BRA, natif Debug | 1 498,10 → 1 124,55 | -24,93 % | 1 686,97 → 1 201,89 | 1 424,41–2 099,14 → 1 048,90–1 702,91 | 0,00 → 0,00 |
| Même calcul, interpréteur Release | 227,07 → 117,85 | -48,10 % | 225,27 → 122,67 | 208,48–231,32 → 112,54–144,76 | 0,00 → 0,00 |
| Même calcul, interpréteur Debug | 953,88 → 1 099,41 | 15,26 % | 996,78 → 1 058,73 | 754,87–1 221,43 → 776,53–1 251,52 | 0,00 → 0,00 |

NiGHTS, douze trames après rejeu, même état initial, neuf contrôles par trame identiques à `Sound`. La durée augmente de **3,3716 à 4,0006 s (+18,66 %)**. Le maître compile 5 148 corps au lieu de 4 475, l’esclave 1 526 au lieu de 1 314. Le nombre d’entrées reste 32 819 et 36 742, respectivement. Les 425 corps du 68000 restent inchangés. Cette régression du passage avec compilation impose de revoir le coût de traduction, même si les boucles isolées s’exécutent plus vite.

Après 10 s de chauffe, `Traces` produit 1 339 trames en 30,0137 s, soit 44,61 FPS sous compteurs et collecte de 10 s, contre 41,83 pour `Sound` (+6,65 % sur ces passages). Dans le relevé EventPipe, la chaîne `Sh2.PortableFrontend.ExecuteSequence` apparaît dans 75,75 % des échantillons du thread principal. Les écritures et lectures de R0 à R15 sont encore émises sous forme d’accès à la mémoire invitée à cette étape, alors que leur emplacement est connu dès la traduction.

#### Registres des deux SH‑2

L’ancienne traduction de chaque accès à R0–R15 créait une opération mémoire et deux descriptions de reprise. L’emplacement de ces seize valeurs est pourtant invariant pendant l’exécution d’une instance. Le principe de publication des registres au point d’observation vu dans PPSSPP s’applique ici à l’état déjà consulté par les appels de bus. Un champ d’état correspond à un registre. Le contexte de 136 octets conserve son ordre et ses valeurs. Il n’y a ni miroir à recopier, ni table de pages dédiée, ni épinglage séparé des registres.

La première implantation utilisait une structure imbriquée dans le type générique du CPU. En Release, les médianes de l’interpréteur passaient de 70,95 à 192,58 et de 114,46 à 277,43 ns. Sur `ADDI`, le JIT initial x64 générait 336 octets, dont deux résolutions de type et deux constructions de vue. Sortir la structure du type générique laissait 168 octets et les deux constructions. La version retenue pour le contrôle accède aux opérandes par référence. Le décodeur est l’unique appelant de ces méthodes privées et masque chaque indice sur quatre bits avant l’appel. Le même registre source et destination reste un seul emplacement. Le code initial de `ADDI` occupe 78 octets sans appel.

Le comparatif ci-dessous conserve la compilation hôte par paliers, avec 32 passages de chauffe de 32 768 tours puis sept mesures. La colonne avant correspond à `Traces`. Les valeurs dépendent du moment où le JIT change de palier. Ces deux boucles servent à détecter une régression locale, le débit d’une machine est mesuré séparément.

| Séquence | Médiane avant → après (ns/tour) | Écart | Moyenne (ns/tour) | Min–max (ns/tour) | Allocation médiane (o/tour) |
|---|---:|---:|---:|---:|---:|
| Branchement natif Release | 99,55 → 90,68 | -8,91 % | 98,18 → 93,32 | 90,79–111,90 → 88,96–104,91 | 0,00 → 0,00 |
| Branchement natif Debug | 397,50 → 578,77 | 45,60 % | 431,18 → 574,56 | 385,52–582,26 → 438,08–689,32 | 0,00 → 0,00 |
| Branchement interprété Release | 70,95 → 101,41 | 42,93 % | 73,31 → 104,56 | 69,50–87,05 → 100,79–114,95 | 0,00 → 0,00 |
| Branchement interprété Debug | 554,72 → 431,41 | -22,23 % | 525,33 → 432,25 | 424,23–565,52 → 420,83–446,37 | 0,00 → 0,00 |
| Calcul natif Release | 132,44 → 156,04 | 17,82 % | 127,69 → 156,10 | 96,86–164,63 → 154,97–157,91 | 0,00 → 0,00 |
| Calcul natif Debug | 775,35 → 799,86 | 3,16 % | 866,57 → 796,78 | 739,97–1 215,55 → 739,54–867,36 | 0,00 → 0,00 |
| Calcul interprété Release | 114,46 → 99,89 | -12,73 % | 118,73 → 103,90 | 112,02–129,88 → 97,09–124,94 | 0,00 → 0,00 |
| Calcul interprété Debug | 800,91 → 834,69 | 4,22 % | 809,75 → 881,40 | 734,92–1 007,55 → 791,51–1 119,68 | 0,00 → 0,00 |

Avec les compteurs du banc et la compilation par paliers désactivée pour ce processus Release, le branchement natif passe de 67,17 à 104,16 ns, le calcul natif de 121,16 à 107,27 ns. L’interpréteur passe de 39,84 à 40,43 ns et de 176,10 à 105,59 ns. En présence du JIT par paliers, le calcul natif final donne également 86,02 ns dans le relevé de désassemblage, contre 156,04 ns dans le tableau. La dispersion et les hausses visibles dans plusieurs cas interdisent de conclure à un gain systématique. Les 69 contrôles Debug et Release incluent l’observation des registres par le bus, la mutation d’un registre pendant une lecture et sa restauration avec les quinze autres.

**Saturn en Release x64, version `Registers` (`06577E8958C2`).** Le rejeu fixe de douze trames demande 0,1308 s en interpréteur et 3,5211 s en natif avec les premières traductions. Les neuf comparaisons par trame concordent entre moteurs et avec `Traces`. Les deux SH‑2 compilent exactement les mêmes 5 148 et 1 526 corps et les sollicitent aux mêmes frontières. Le code du maître passe de 8 397 952 à 4 182 668 octets, celui de l’esclave de 2 488 232 à 1 232 280. La réduction totale vaut **50,26 %**. Le temps avec compilation baisse de 11,99 % face à `Traces` mais reste 4,43 % au-dessus de `Sound`, qui traduit moins de suites.

Après chauffe, l’interpréteur produit 4 088 trames en 30,0043 s (**136,25 FPS**). Le dynarec produit 1 421 trames en 30,0026 s (**47,36 FPS**, +6,16 % face à `Traces`, +13,23 % face à `Sound`). Le rapport D/I vaut **0,348**. Même chauffe de 10 s et collecte EventPipe de 10 s pendant les 30 s. Les deux moteurs couvrent des durées de jeu différentes sur cette mesure. Le fil principal traverse le chemin SH‑2 natif dans 74,42 % des échantillons, le chemin 68000 natif dans 9,01 %. Ces fractions incluent les appels qu’ils effectuent. Elles ne donnent pas la part du seul code machine.

| Unité | Entrées natives | Unités exécutées | Unités par entrée | Compilations pendant la mesure |
|---|---:|---:|---:|---:|
| SH‑2 maître | 3 904 347 | 258 090 522 | 66,10 | 1 581 |
| SH‑2 esclave | 4 352 778 | 181 728 234 | 41,75 | 161 |
| 68000 son | 4 422 929 | 32 642 849 | 7,38 | 195 |

Une entrée peut encore appeler plusieurs fois le service d’avancement. Le gain de place sur les registres ne retire pas ces appels. À 47,36 FPS, il faut passer de 21,11 ms à moins de 7,34 ms par trame pour dépasser l’interpréteur sur cette scène.

**Contrôle 32X après intégration des registres.** Les quatre exécutions du programme à cinq trames conservent l’empreinte `C4926EBF31AC322B01DA790305B4A35782A156845C45AF8AF4DCC771D11748CF` des registres, cycles, images et PCM. Les PC restent `06000206` et `06000214`, les messages `0011` et `0022`. Le 32X seul prend 162,98 et 336,46 ms (interpréteur, natif), le montage avec CD 72,82 et 144,55 ms. Les quatre durées sont supérieures aux passages antérieurs. Ces démarrages courts, sensibles à la compilation et à l’ordre des cartes, ne montrent aucun gain de débit.

La carte découpe à la première des limites du 68000, de la vidéo, du PWM ou de la tranche de 588 ticks maître. La conversion existante donne exactement 252 cycles SH‑2 pour une tranche entière. Le calcul à partir des dates absolues conserve le reste des tranches partielles. `Mega32X.Bus.cs` expose la ROM, la cartouche et, en exécution série, la SDRAM avec leurs attentes distinctes de 0, 6 et 2 cycles. La SDRAM partagée reste hors de la vue directe en présence de propriétaires concurrents. Le chemin de registre synchronise le second processeur et le PWM avance à leur temps commun. Ces limites justifient le maintien du découpage de `Mega32X.Scheduling.cs` pour ce scénario. La cartouche de contrôle ne couvre pas une collision simultanée entre DMA CD, changement de banque et interruption SH‑2.

**Durées observées et limites des comparaisons.** Les durées ci-dessous sont les poids temporels des piles inclusives pendant la collecte de dix secondes. Les échantillons couvrent 8 931 ms et 9 772 ms du fil principal. La ligne maître est obtenue par différence sur le couple et comprend la coordination. Les callbacks et les attentes peuvent figurer dans ces piles. Les fenêtres couvrent des nombres de trames différents.

| Chemin Saturn | Interpréteur, ms échantillonnées | Natif, ms échantillonnées |
|---|---:|---:|
| SH7095 maître et coordination | ≈ 727 | ≈ 4 338 |
| SH7095 esclave | ≈ 3 624 | ≈ 3 459 |
| 68000 son et appels imbriqués | ≈ 3 111 | ≈ 1 220 |

Pour les cinq trames de démarrage, le rapport de débit natif/interprété vaut 0,484 sur 32X et 0,504 sur Mega‑CD 32X. Cette comparaison inclut la compilation des premières instructions. Le programme transmet les deux messages puis attend. Il contrôle la communication et l’attente, sans représenter une partie de Space Harrier ou de Corpse Killer. Ces résultats ne remplacent aucune ligne des références publiques. La levée du coût des retours entre blocs et la validation en jeu restent dans les lots communs et la validation finale.

#### Mega Drive, Pico et Mega‑CD, processeur principal

Le chemin `Cpu68000.Run` appelait le moteur avec un budget d’une instruction à chaque tour, y compris si la prochaine traduction était déjà dans la table. Le nouveau chemin enchaîne les groupes de traitement par l’opcode réellement lu. Yabause fournit le principe de la tranche du 68000, Ryubing celui de la table de traductions, PCSX2 celui de la sortie sur événement. L’état et les horloges sont propres au 68000 de cette famille. La carte continue à choisir l’échéance.

Le nombre d’instructions autorisées borne le moteur. Seuls les cycles facturés par la puce déterminent la date émulée. Le bus voit le compteur précédent déjà débité lors du prochain accès. La dernière instruction est facturée par la boucle appelante. L’IRQ retardée reste une instruction isolée. La prélecture, le suivi du PC antérieur et le rafraîchissement utilisent les mêmes opérations dans les deux moteurs. Avec un changement de fenêtre signalé en cours d’accès, les accès directs cessent jusqu’à la remise en place des vues au point sûr.

**Premier relevé.** 4 096 `MOVEQ` avec immédiats variables, PC remis à zéro, prélecture remise à une adresse distincte, bus du test [M68000DynarecCacheTests](../tests/RetroMediaLab.Chips.Tests/CPU/Motorola/M68000/M68000.Dynarec.Cache.Tests.cs). 32 parcours de chauffe puis sept observations de huit parcours. Le nombre de sorties mesuré sur un parcours séparé avec profilage passe de **4 096 à 1** avec ou sans prélecture. Il subsiste un appel au service d’avancement à chaque instruction.

| Chemin | Médiane avant → après (ns/inst.) | Écart | Moyenne (ns/inst.) | Min–max (ns/inst.) | Allocation médiane (o/inst.) |
|---|---:|---:|---:|---:|---:|
| Sans prélecture, natif Release | 1 844,66 → 177,98 | -90,35 % | 1 795,17 → 176,48 | 1 454,08–1 910,43 → 169,60–181,75 | 0,00 → 0,00 |
| Sans prélecture, natif Debug | 1 903,41 → 240,01 | -87,39 % | 1 981,59 → 255,02 | 1 714,05–2 434,66 → 177,03–337,37 | 0,00 → 0,00 |
| Avec prélecture, natif Release | 2 109,48 → 152,13 | -92,79 % | 2 090,76 → 164,78 | 1 843,33–2 497,97 → 133,84–235,96 | 0,00 → 0,00 |
| Avec prélecture, natif Debug | 2 293,03 → 234,01 | -89,79 % | 2 258,36 → 233,15 | 1 956,44–2 497,82 → 202,89–288,17 | 0,00 → 0,00 |
| Sans prélecture, interprété Release | 81,09 → 117,44 | 44,83 % | 85,34 → 109,09 | 64,04–104,82 → 91,64–122,82 | 0,00 → 0,00 |
| Sans prélecture, interprété Debug | 202,08 → 215,13 | 6,46 % | 197,75 → 210,86 | 138,75–246,58 → 147,08–299,22 | 0,00 → 0,00 |
| Avec prélecture, interprété Release | 112,57 → 106,95 | -4,99 % | 111,15 → 112,58 | 100,98–118,41 → 93,00–136,83 | 0,00 → 0,00 |
| Avec prélecture, interprété Debug | 291,30 → 301,03 | 3,34 % | 289,32 → 301,90 | 274,52–293,77 → 284,61–321,21 | 0,00 → 0,00 |

**Contrôle de la version retenue.** Le premier écart de l’interpréteur a motivé un examen du code x64. La sélection du moteur intégrée de force à la boucle et la variante avec une référence conservée sur l’état ont été retirées. Cette dernière produisait 516 octets sans avantage démontré. Le chemin retenu consomme l’échéance déjà enregistrée, garde l’appel d’origine et factorise la mise à l’échelle des cycles. Le JIT produit à nouveau 613 octets pour la boucle Release. Les comparaisons entre processus séparés restaient dispersées, avec des hausses de médiane de 24 et 54 % en interprétation lors du dernier couple de séries.

Même processus Release x64 .NET 10, compilation par niveaux désactivée pour ce contrôle uniquement, compteurs du moteur disponibles, profilage individuel coupé. DLL témoin `06577E8958C2…` chargée dans un contexte distinct. Les mêmes fonctions et le même bus mesurent les deux versions. Après un premier passage de chaque version, sept groupes A/B/B/A donnent quatorze valeurs par colonne. Chaque passage traite 256 fois 4 096 instructions en interpréteur ou 32 fois en dynarec. Chaque série exige le PC final 8 192, D0 à 127, 16 384 cycles et aucune instruction de repli.

| Chemin | Médiane avant → après (ns/inst.) | Écart | Moyenne (ns/inst.) | Min–max (ns/inst.) | Allocation médiane (o/inst.) |
|---|---:|---:|---:|---:|---:|
| Sans prélecture, natif Release | 316,43 → 23,79 | -92,48 % | 334,29 → 26,10 | 295,75–404,27 → 23,01–41,39 | 0,00 → 0,00 |
| Avec prélecture, natif Release | 308,32 → 26,35 | -91,45 % | 310,17 → 28,06 | 299,45–333,91 → 24,31–38,81 | 0,00 → 0,00 |
| Sans prélecture, interprété Release | 13,74 → 13,06 | -4,99 % | 15,10 → 14,40 | 12,88–23,52 → 12,24–21,77 | 0,00 → 0,00 |
| Avec prélecture, interprété Release | 14,60 → 14,16 | -2,98 % | 14,79 → 14,24 | 14,24–15,62 → 13,87–14,78 | 0,00 → 0,00 |

La hausse de l’interpréteur ne se reproduit pas dans cette comparaison appariée. Le natif reste plus lent que l’interpréteur sur ces opérations courtes. L’appel d’avancement et la recherche du groupe suivant restent payés à chaque mot. Aucune extrapolation aux FPS des machines. Les huit cas ciblés passent dans les deux configurations, dont deux mesures temporaires. Les six cas permanents vérifient en particulier l’ordre des accès, le changement de groupe, la limite de tranche, le rafraîchissement, la demande de sortie pendant la lecture, l’IRQ retardée et la restauration des registres.

#### SVP et programme du SSP1601

La traduction de [Ssp1601.Compilation.Block.cs](../src/RetroMediaLab.Chips/Controllers/Sega/SVP/Modules/Samsung/SSP1601/Services/Dynarec/Ssp1601.Compilation.Block.cs) connaît déjà chaque mot d’opcode et lit les opérandes immédiats à l’exécution. La perte venait du retrait de toutes les traductions sur chaque écriture du port PM4, même à valeur identique. Le SVP continue d’appliquer le miroir de sa RAM et d’avancer PMAC. Le SSP1601 compare la valeur seulement si une traduction peut exister. Une écriture différente retire les dépendances des octets touchés après achèvement de l’instruction. La réinitialisation et la restauration couvrent le programme complet. L’adresse de mot est convertie en octets une seule fois.

[Contrôle du SVP](../tests/RetroMediaLab.Chips.Tests/Controllers/Sega/SVP/Svp.Dynarec.Tests.cs). Le programme entre à 0x400, rejoint la RAM au mot zéro et remplace au mot 9 un NOP par le chargement immédiat de la boîte d’échange. Les deux modes publient 0x2468 et les mêmes contextes, y compris si l’écriture et l’exécution du nouveau mot se suivent sans retour à la machine. Les six premiers cycles sont aussi contrôlés séparément. La dernière adresse miroir, l’acquittement, la restauration et l’écriture interprétée entre deux passages natifs sont couverts.

Après onze cycles, sept passages de huit tours de neuf cycles. Le premier passage inclut la compilation des blocs encore absents. Médianes des sept mesures par tour et allocations du thread mesuré. Les résultats d’un passage court en interprétation sont sensibles à la résolution de l’horloge et au JIT.

| Chemin | Médiane avant → après (ns/tour) | Écart | Moyenne (ns/tour) | Min–max (ns/tour) | Allocation médiane (o/tour) |
|---|---:|---:|---:|---:|---:|
| Natif Release | 3 313 837,50 → 2 412,50 | -99,93 % | 3 881 512,50 → 43 660,71 | 2 720 425,00–7 917 212,50 → 2 387,50–289 787,50 | 1 216 134,00 → 0,00 |
| Natif Debug | 3 339 825,00 → 3 162,50 | -99,91 % | 3 235 555,36 → 50 350,00 | 2 691 450,00–3 899 087,50 → 3 037,50–332 637,50 | 1 216 390,00 → 0,00 |
| Interprété Release | 1 750,00 → 1 537,50 | -12,14 % | 1 782,14 → 1 551,79 | 1 662,50–1 937,50 → 1 512,50–1 625,00 | 0,00 → 0,00 |
| Interprété Debug | 1 925,00 → 2 337,50 | 21,43 % | 1 978,57 → 2 353,57 | 1 900,00–2 275,00 → 2 200,00–2 487,50 | 0,00 → 0,00 |

Avant correction, les sept passages natifs recompilaient. Après correction seul le premier passage alloue sur ce banc. En Release, la première variante contrôlait aussi le mot sans traducteur et demandait 2 150 ns en interprétation. Elle a été retirée. Le dernier relevé Debug interprété est en hausse de 21,43 %. Le coût de l’appel de contrôle par instruction et la supériorité du dynarec sur un programme normal restent à traiter. Neuf cas passent en Debug et en Release, dont deux relevés temporaires.

#### Mega Drive, Mega Drive II, Pico, Mega CD et Mega CD II

**Comparaison des deux 68000 avant intervention sur le worker.** Banc de trames Release x64, compilation par niveaux désactivée pour ces deux processus. Même module Sega. L’ancienne bibliothèque Chips est identifiée par son empreinte `06577E8958C2…` et la méthode privée `RunInterpreted`. La nouvelle utilise `RunToDeadline` et la bibliothèque de la compilation locale. Un premier essai chargeait deux fois la bibliothèque courante. Il est écarté. Les deux passages ci-dessous contrôlent le type chargé, chaque moteur actif et les entrées natives.

Le programme de [Sega.Machine.Integration.Tests.cs](../tests/RetroMediaLab.LocalEmulationTests/Emulation/Sega/SegaEmu/Sega.Machine.Integration.Tests.cs) incrémente un octet à 0xFF0000. Le Z80 libéré incrémente sa RAM à 0x100 et revient sur l’incrément. Sur Mega CD, un BIOS synthétique démarre la même boucle principale. Le 68000 secondaire exécute en RAM programme les mots 0x5280 et 0x60FC à 0x200. Le contrôle utilise les cartes réelles du projet, 44 100 Hz et une surface 1 024 × 626, sans sauter la vidéo. Sur 25 trames par passage, les 10 premières chauffent et les 15 suivantes mesurent `RunFrame`. Les empreintes incluent les 25 images, les tampons audio et les nombres d’échantillons, puis un état de fin indépendant. Les durées excluent la prise d’empreinte et la sérialisation.

I active tous les interpréteurs. M, S et Z activent séparément le 68000 principal, le secondaire et le Z80 en dynarec. D active les trois unités présentes ou le sous-ensemble installé. Les écarts isolent le coût de changer le moteur d’une unité dans la trame complète. Aucun chiffre n’est le temps exclusif d’une puce. La colonne mémoire concerne le thread appelant.

| Carte | Mode | Médiane (ms/trame) | Écart | Moyenne (ms/trame) | Min–max (ms/trame) | Octets/trame |
|---|---|---:|---:|---:|---:|---:|
| Mega Drive | I | 0,4541 → 0,4602 | 1,34 % | 0,4800 → 0,4992 | 0,4519–0,7197 → 0,4547–0,7097 | 0 → 0 |
| Mega Drive | M | 3,2164 → 0,8429 | -73,79 % | 3,4371 → 0,8952 | 3,1543–4,4865 → 0,8347–1,0587 | 0 → 0 |
| Mega Drive | Z | 0,5673 → 0,5662 | -0,19 % | 0,6038 → 0,6085 | 0,5621–0,8769 → 0,5601–0,9441 | 0 → 0 |
| Mega Drive | D | 3,4156 → 0,9810 | -71,28 % | 3,6475 → 1,0314 | 3,2904–4,4706 → 0,9711–1,3956 | 0 → 0 |
| Mega Drive II | I | 0,4589 → 0,4666 | 1,68 % | 0,4977 → 0,5280 | 0,4536–0,7523 → 0,4604–0,9637 | 0 → 0 |
| Mega Drive II | M | 3,4777 → 0,8420 | -75,79 % | 3,5066 → 0,8952 | 3,1719–4,4357 → 0,8364–1,1881 | 0 → 0 |
| Mega Drive II | Z | 0,5656 → 0,6294 | 11,28 % | 0,6044 → 0,6643 | 0,5596–0,7507 → 0,5624–0,9087 | 0 → 0 |
| Mega Drive II | D | 3,5577 → 0,9553 | -73,15 % | 3,5704 → 1,0706 | 3,3190–4,0708 → 0,9434–1,6105 | 0 → 0 |
| Pico | I | 0,3060 → 0,3114 | 1,76 % | 0,3352 → 0,3615 | 0,3040–0,4448 → 0,3059–0,6233 | 0 → 0 |
| Pico | D | 3,0934 → 0,7022 | -77,30 % | 3,5392 → 0,7800 | 3,0225–6,8717 → 0,6941–1,1631 | 0 → 0 |
| Mega CD | I | 1,0839 → 0,9785 | -9,72 % | 1,1426 → 1,0791 | 1,0399–1,5330 → 0,9685–1,4801 | 0 → 0 |
| Mega CD | M | 4,2526 → 1,4264 | -66,46 % | 4,4880 → 1,5495 | 3,7178–6,3565 → 1,4054–2,2085 | 0 → 0 |
| Mega CD | S | 8,9991 → 1,5315 | -82,98 % | 9,1374 → 1,6878 | 8,2541–12,2914 → 1,4993–2,0686 | 0 → 0 |
| Mega CD | Z | 1,1065 → 1,1550 | 4,38 % | 1,2040 → 1,3467 | 1,0884–1,7000 → 1,0797–2,9212 | 0 → 0 |
| Mega CD | D | 15,8670 → 2,0674 | -86,97 % | 14,7712 → 2,2305 | 11,2882–18,2679 → 2,0430–2,8458 | 0 → 0 |
| Mega CD II | I | 1,0460 → 0,9830 | -6,02 % | 1,0738 → 1,0234 | 0,9798–1,2939 → 0,9672–1,3621 | 0 → 0 |
| Mega CD II | M | 4,0426 → 1,3789 | -65,89 % | 4,2518 → 1,4953 | 3,7205–5,4208 → 1,3656–2,0813 | 0 → 0 |
| Mega CD II | S | 15,2453 → 1,5257 | -89,99 % | 14,0958 → 1,6146 | 8,5673–16,0502 → 1,5042–2,1619 | 0 → 0 |
| Mega CD II | Z | 1,5477 → 1,0800 | -30,22 % | 1,5135 → 1,1821 | 1,0920–1,9688 → 1,0725–1,6836 | 0 → 0 |
| Mega CD II | D | 17,0989 → 2,1574 | -87,38 % | 17,6645 → 2,4230 | 13,2678–21,8775 → 2,0249–3,7141 | 0 → 0 |

Les 30 cas, y compris les deux séries de cinq avec worker détaillées ensuite, reproduisent les mêmes empreintes par carte et les mêmes entrées natives avant et après. Selon le moteur choisi, 202 867 entrées natives du 68000 principal, 579 303 du secondaire et 74 867 du Z80 ou zéro en interprétation. Empreinte audiovisuelle tronquée `D3C23E7AFA15E25A`, sauf Pico `BD1862F5962D5AA7`. États de fin `346D2E18504E0AA9` sur les deux Mega Drive, `F4A1F948707A89A4` sur Pico, `768BFEF488470A6A` sur Mega CD et `CDF37A043136BE7B` sur Mega CD II. Les temps de l’interpréteur fluctuent, notamment sur les changements isolés de moteur. Les gains mesurés sur le 68000 ne rendent pas le mode D plus rapide que I. Ce programme ne sollicite ni un vrai jeu ni un disque.

**Décision sur les trois ordonnanceurs.** Les deux `*.Frame.MegaDrive.cs` des Mega Drive lancent le Z80 uniquement avec `zstate == 1`. Les changements de bus et de reset de `*.Board.Initialization.cs` exécutent d’abord la tranche du propriétaire précédent puis ajustent la carte mémoire ou le compteur. Une tranche prolongée au-delà de ces écritures décalerait le programme Z80 et les interruptions. La synchronisation optionnelle est choisie à la création de l’ordonnanceur après `Configure32X`. Sur Pico la construction du 315‑5641 précède cette création. Son signal d’IRQ et les lectures de FIFO rendent les appels à `Update` utiles. La trame Pico n’appelle aucun Z80 et le contrôle relève zéro entrée. Le SVP n’est exécuté que si la cartouche en fournit un. Ces échéances restent identiques. La limite artificielle à une instruction était dans le moteur, commune à ces cartes.

#### Mega CD, synchronisations entre les deux 68000

**Effet du seul changement des tranches natives avec le worker déjà actif.** Même relevé et mêmes modes que ci-dessus, première paire de bibliothèques. Le nombre d’octets alloués sur le thread principal ne change pas.

| Carte | Mode | Médiane (ms/trame) | Écart | Moyenne (ms/trame) | Min–max (ms/trame) | Octets/trame |
|---|---|---:|---:|---:|---:|---:|
| Mega CD (worker) | I | 10,1228 → 9,5615 | -5,54 % | 9,9863 → 9,8370 | 7,7220–12,4039 → 7,9578–11,7645 | 69536 → 69536 |
| Mega CD (worker) | M | 13,7755 → 10,5186 | -23,64 % | 14,4109 → 10,5645 | 12,5729–18,0630 → 9,3689–12,6781 | 69536 → 69536 |
| Mega CD (worker) | S | 20,6900 → 10,2871 | -50,28 % | 21,6529 → 10,6230 | 18,3921–26,1825 → 9,1951–12,2343 | 69536 → 69536 |
| Mega CD (worker) | Z | 10,2125 → 9,7803 | -4,23 % | 10,4588 → 9,7189 | 8,4639–16,4521 → 8,2892–10,8961 | 69536 → 69536 |
| Mega CD (worker) | D | 22,3320 → 11,4212 | -48,86 % | 22,2619 → 11,5595 | 20,6197–24,0569 → 10,3207–13,2579 | 69536 → 69536 |
| Mega CD II (worker) | I | 10,1508 → 8,8113 | -13,20 % | 10,3314 → 8,8675 | 8,8103–13,3564 → 7,9059–10,5471 | 69536 → 69536 |
| Mega CD II (worker) | M | 13,3625 → 10,2943 | -22,96 % | 13,2733 → 10,4485 | 11,5036–14,7149 → 8,6221–13,8367 | 69536 → 69536 |
| Mega CD II (worker) | S | 18,2133 → 9,9041 | -45,62 % | 18,2371 → 9,9452 | 17,0681–20,0794 → 8,9118–12,1936 | 69536 → 69536 |
| Mega CD II (worker) | Z | 9,1014 → 9,4243 | 3,55 % | 9,1783 → 9,4137 | 8,3376–10,2502 → 8,0545–11,2310 | 69536 → 69536 |
| Mega CD II (worker) | D | 24,1946 → 10,5513 | -56,39 % | 25,1327 → 10,6753 | 20,7944–30,5210 → 9,6873–12,1496 | 69536 → 69536 |

**Effet propre du changement de synchronisation.** Bibliothèque Chips identique. Dans `Scd.Operations.cs`, chaque intervalle se terminait par l’envoi de la commande d’exécution et un nouvel aller-retour pour savoir si le secondaire avait atteint sa date. Dans `Scd.Cpu.Worker.cs` et `Scd.Cpu.Ports.cs`, le propriétaire publie son compteur avant le signal de fin. La carte ne réutilise cette information qu’une fois le travail terminé, sur son propre thread. Pendant une commande réentrante, les requêtes réciproques continuent à être traitées par les deux propriétaires.

Avec cette seule modification, les médianes I et D passent à 5,3595 et 7,5264 ms sur Mega CD, à 5,6666 et 7,4491 ms sur Mega CD II. Il reste alors 208 octets par trame. Le passage suivant groupe la remise à l’origine du compteur avec la date de scrutation, et transmet les commandes à argument entier sans créer de fermeture. Les appels MCE de `Scd.Mce.Bus.cs` portent une demande unique au propriétaire principal, avec contrôle du masque de suspension et de la tranche en cours. `Scd.Cdc.Binding.cs` effectue le contrôle du DMA, l’éventuel rattrapage de l’horloge et la levée de suspension sur le propriétaire secondaire. La carte garde la main sur le changement de banque, Word RAM, l’échéance du décodeur, le timer et la fin de transfert. La remise de travail reste synchrone.

| Carte | Mode | Médiane (ms/trame) | Écart | Moyenne (ms/trame) | Min–max (ms/trame) | Octets/trame |
|---|---|---:|---:|---:|---:|---:|
| Mega CD (worker) | I | 9,5615 → 5,2940 | -44,63 % | 9,8370 → 5,5841 | 7,9578–11,7645 → 4,5277–7,6483 | 69536 → 0 |
| Mega CD (worker) | M | 10,5186 → 6,2171 | -40,89 % | 10,5645 → 6,3872 | 9,3689–12,6781 → 5,5081–7,1754 | 69536 → 0 |
| Mega CD (worker) | S | 10,2871 → 6,6688 | -35,17 % | 10,6230 → 6,8213 | 9,1951–12,2343 → 5,6622–8,1787 | 69536 → 0 |
| Mega CD (worker) | Z | 9,7803 → 5,7838 | -40,86 % | 9,7189 → 5,7559 | 8,2892–10,8961 → 5,0040–7,2767 | 69536 → 0 |
| Mega CD (worker) | D | 11,4212 → 7,2145 | -36,83 % | 11,5595 → 7,2688 | 10,3207–13,2579 → 6,3202–8,7987 | 69536 → 0 |
| Mega CD II (worker) | I | 8,8113 → 5,2249 | -40,70 % | 8,8675 → 5,6216 | 7,9059–10,5471 → 4,9246–8,2128 | 69536 → 0 |
| Mega CD II (worker) | M | 10,2943 → 6,3355 | -38,46 % | 10,4485 → 6,5340 | 8,6221–13,8367 → 5,4622–8,0416 | 69536 → 0 |
| Mega CD II (worker) | S | 9,9041 → 6,4070 | -35,31 % | 9,9452 → 6,5248 | 8,9118–12,1936 → 5,8768–7,8382 | 69536 → 0 |
| Mega CD II (worker) | Z | 9,4243 → 5,5019 | -41,62 % | 9,4137 → 5,7222 | 8,0545–11,2310 → 4,9198–7,2471 | 69536 → 0 |
| Mega CD II (worker) | D | 10,5513 → 6,8846 | -34,75 % | 10,6753 → 7,0589 | 9,6873–12,1496 → 5,9671–8,5463 | 69536 → 0 |

**Contrôles des deux variantes.** Les 20 cas gardent les mêmes signatures, PC secondaire et nombres d’entrées natives. Contrôles supplémentaires après la mesure sur les 20 cas, puis en ordre inverse des cartes. Le transfert sans DMA conserve la suspension. La fin de DMA avance le compteur de 333 à 399 quand la fin tombe à 399, sans le faire reculer si elle tombe à 300. La synchronisation du principal déjà en cours ne réentre pas. La demande sur le bit 2 ramène les deux masques de scrutation de 7 à 5. Une demande réciproque du principal pendant la tranche du secondaire conserve son compteur. La remise à l’origine de 200 cycles laisse 199 et efface sa date de scrutation.

En ordre inverse, D avec worker demande 6,9976 et 7,9020 ms sur Mega CD et Mega CD II. En mono, le premier relevé Mega CD D passe de 2,0674 à 3,3186 ms. En inversant l’ordre on retrouve 2,0475 ms. Sur Mega CD II, 2,1574 puis 2,1026 et 2,0474 ms. Cette dispersion interdit de revendiquer un gain en mono pour le changement de synchronisation. Le mode à deux threads reste plus lent sur ce montage. Le programme contrôle les horloges et les commandes, sans mesurer le débit d’un lecteur ou la fidélité d’une plage audio CD. Les deux montages 32X ont leur contrôle distinct dans la section précédente.

#### Acorn System, Atom et Electron

Le programme de contrôle 6502 fait INX, STX et LDA en page zéro, EOR immédiat, STA à $8000 puis JMP en boucle. Le 6809 alterne INCA, STA et LDA en adressage direct puis BRA. Le programme réside en ROM. Pour le System 5 programmé, les seize registres CRTC reprennent la séquence de `AcornEmu.System.Disk.Transfer.Tests.cs`. Compilation x64 .NET 10, compilation par niveaux désactivée. Chaque moteur exécute deux intervalles de chauffe puis neuf chronométrés. Les médianes concernent `RunFrame`, hors vidage audio et calcul d’empreinte. Pour le System 1, il s’agit d’un intervalle de présentation du clavier et de l’afficheur. Les cycles concernent les onze intervalles.

| Carte | Mode | Interpréteur (ms) | Dynarec (ms) | Écart dynarec | Cycles | Empreinte |
|---|---|---:|---:|---:|---:|---|
| System 1 | Release | 0,787 → 0,491 | 10,000 → 0,614 | -93,9 % | 220008 | 188C6CC4 |
| System 1 | Debug | 2,092 → 2,067 | 36,178 → 2,369 | -93,5 % | 220008 | 188C6CC4 |
| System 2 | Release | 1,495 → 1,526 | 11,331 → 2,180 | -80,8 % | 220014 | 49117E56 |
| System 2 | Debug | 7,486 → 6,728 | 46,435 → 7,142 | -84,6 % | 220014 | 49117E56 |
| System 3 | Release | 1,695 → 2,086 | 11,503 → 1,849 | -83,9 % | 220014 | 49117E56 |
| System 3 | Debug | 10,140 → 8,152 | 59,654 → 8,183 | -86,3 % | 220014 | 49117E56 |
| System 3 6809 | Release | 2,170 → 1,913 | 6,599 → 3,028 | -54,1 % | 220014 | B2693E22 |
| System 3 6809 | Debug | 12,153 → 9,487 | 33,208 → 14,456 | -56,5 % | 220014 | B2693E22 |
| System 4 | Release | 1,739 → 1,717 | 11,858 → 1,921 | -83,8 % | 220014 | 49117E56 |
| System 4 | Debug | 8,150 → 8,233 | 48,086 → 8,085 | -83,2 % | 220014 | 49117E56 |
| System 5 sans programmation CRTC | Release | 20,200 → 18,249 | 51,746 → 38,979 | -24,7 % | 440009 | 77965C09 |
| System 5 sans programmation CRTC | Debug | 90,602 → 91,677 | 244,672 → 171,069 | -30,1 % | 440009 | 77965C09 |
| System 5 avec CRTC | Release | 3,546 → 3,742 | 39,691 → 22,485 | -43,3 % | 427785 | C4A17CF9 |
| System 5 avec CRTC | Debug | 17,433 → 17,591 | 160,358 → 90,629 | -43,5 % | 427785 | C4A17CF9 |
| Atom | Release | 2,220 → 2,634 | 19,473 → 4,028 | -79,3 % | 183572 | 7DB8FBD1 |
| Atom | Debug | 13,887 → 14,580 | 73,319 → 23,897 | -67,4 % | 183572 | 7DB8FBD1 |
| Electron | Release | 5,970 → 5,540 | 17,091 → 8,618 | -49,6 % | 211066 | E2026C20 |
| Electron | Debug | 26,636 → 28,429 | 62,454 → 44,340 | -29,0 % | 211066 | E2026C20 |

Les valeurs des registres contrôlés et les cycles concordent entre moteurs et avec le départ. L’empreinte FNV-1a cumulée des sorties vidéo, du PCM et de la RAM de carte exposée au banc est calculée après chaque intervalle. Les médianes d’allocation de la boucle mesurée sont nulles sur le thread appelant. La variation de l’interpréteur est à distinguer du changement de chemin natif. Un second passage Release sans recompilation donne 1,833 ms sur System 3 et 2,208 ms sur Atom pour l’interpréteur. Les écarts ne suffisent pas à établir une accélération de ce moteur. Aucun de ces programmes synthétiques ne remplace un jeu ou une session disque.

- Les System 1 à 4 et Atom prêtent uniquement des pages fixes de RAM du processeur et de ROM. Les transferts et les interruptions restent échantillonnés. Electron conserve les attentes ULA et offre au traducteur la ROM sélectionnée. L’admissibilité est vérifiée avant tout accès anticipé. La capture 6502 réutilise sa liste, s’arrête à la première instruction incompatible avec les lectures directes et ne construit plus de tableau d’octets sans lecteur. Les dépendances restent dans la région émise.
- Le 6809 indexe une traduction par la phase et les octets déjà acquis, tout en conservant le PC vivant pour les transferts. Le dernier cycle d’une instruction décide si l’échéance permet de poursuivre. `Step` conserve sa sortie individuelle.
- Sur System 5, `Acorn.System5.Cpu.Bus.cs` vérifie chaque adresse préparée et `Acorn.System5.Board.Private.Clock.cs` limite déjà la tranche par la ligne et le prochain événement du disque. L’option de regroupement par ligne est déjà active. La reconstruction donne les mêmes deux fichiers. Avec CRTC, les **427 776** périodes privées restent identiques. La présentation des broches du 6502 se fait sans passage natif supplémentaire. La phase de transfert compilée prend le PC dans l’état courant. Une horloge externe impose toujours une frontière à chaque transfert.
- En Debug et en Release, 91 contrôles 6809 et 6502 passent sur la première modification. Les 12 contrôles ciblés après le changement d’horloge comprennent six cas déjà comptés et la tenue des données, RDY et RESET en phase haute sur les deux moteurs. Le fichier `Mos.6502.Dynarec.Corrections.Tests.cs` exige les anciennes API `Jit` et `Native` absentes. Le projet ciblé exécute les fichiers autonomes actuels, sans modifier ce fichier ni compter ses tests.

#### BBC Micro et Master

Même protocole que pour System, avec ROM de contrôle en $F000. À chaque tour, INX, sélection ROMSEL en $FE30, lecture $8000, écriture de X masqué à 4 bits sur $FE34, écriture et relecture $3000 puis retour en $F000. L’empreinte cumule images, PCM et RAM principale quand le champ est disponible. Les registres et cycles sont contrôlés séparément. Les deux colonnes de temps désignent le processeur principal. M512I et M512D sélectionnent respectivement l’interpréteur et le dynarec du 80186 dont le programme fait INC AX puis JMP court en boucle.

**Accès au code.** Les Model A et B servent de témoins. Sur B+ et B+ 128, les pages directes couvrent la RAM fixe sous $3000 et les pages MOS sans E/S quand les extensions le permettent. Les Master exposent les octets de code sans déclencher d’E/S, suivant les banques de la carte. Le 65C12 ne diffère aucun cycle de lecture. Le Turbo exclut aussi les accès Tube qui retirent la ROM.

| Carte | Mode | Interpréteur (ms) | Dynarec (ms) | Écart dynarec | Cycles | Empreinte |
|---|---|---:|---:|---:|---:|---|
| A | Release | 3,817 → 3,835 | 4,898 → 6,066 | 23,8 % | 439298 | 69DF9F63 |
| A | Debug | 15,935 → 15,552 | 18,724 → 18,907 | 1,0 % | 439298 | 69DF9F63 |
| B | Release | 3,827 → 5,263 | 5,143 → 4,704 | -8,5 % | 439298 | 632F9F63 |
| B | Debug | 16,139 → 15,672 | 19,381 → 19,718 | 1,7 % | 439298 | 632F9F63 |
| Plus | Release | 3,737 → 4,001 | 14,503 → 8,069 | -44,4 % | 439298 | 696FA2D0 |
| Plus | Debug | 16,288 → 15,967 | 55,263 → 28,036 | -49,3 % | 439298 | 696FA2D0 |
| Plus128 | Release | 3,994 → 3,689 | 14,111 → 8,083 | -42,7 % | 439298 | 68C2971F |
| Plus128 | Debug | 16,372 → 16,739 | 52,935 → 27,039 | -48,9 % | 439298 | 68C2971F |
| M128 | Release | 4,162 → 5,577 | 14,881 → 10,481 | -29,6 % | 439297 | 8506B66E |
| M128 | Debug | 17,376 → 18,463 | 53,592 → 34,322 | -36,0 % | 439297 | 8506B66E |
| Compact | Release | 4,191 → 4,760 | 14,722 → 14,390 | -2,3 % | 439297 | 8506B66E |
| Compact | Debug | 19,088 → 17,547 | 56,936 → 34,184 | -40,0 % | 439297 | 8506B66E |
| ET | Release | 3,942 → 4,115 | 14,482 → 11,436 | -21,0 % | 439297 | 8506B66E |
| ET | Debug | 17,885 → 17,634 | 53,690 → 34,198 | -36,3 % | 439297 | 8506B66E |
| M512I | Release | 6,667 → 8,974 | 17,362 → 15,245 | -12,2 % | 439297 | 8506B66E |
| M512I | Debug | 32,290 → 32,308 | 68,674 → 67,455 | -1,8 % | 439297 | 8506B66E |
| Turbo | Release | 7,108 → 8,170 | 47,549 → 39,222 | -17,5 % | 439297 | 8506B66E |
| Turbo | Debug | 28,129 → 37,982 | 176,424 → 139,228 | -21,1 % | 439297 | 8506B66E |
| M512D | Release | 29,555 → 31,343 | 40,751 → 36,188 | -11,2 % | 439297 | 8506B66E |
| M512D | Debug | 127,343 → 119,889 | 159,781 → 133,185 | -16,6 % | 439297 | 8506B66E |

Le témoin A évolue de 4,898 à 6,066 ms en natif Release puis revient à 4,871 ms au contrôle. La dispersion interdit d’attribuer tous les écarts aux seules pages de code.

**Échanges Tube.** W désigne l’option worker. La carte regroupe les cycles déjà écoulés jusqu’au contrôle périodique existant, à un échange Tube ou à la fin de la trame. Dès que la commande du Tube autorise une IRQ vers l’hôte, la carte rejoint le worker et repart de façon synchrone. Les cas TIo échangent sur le canal 1, TIrq arme l’IRQ et TIrq4 écrit effectivement sur le canal 4. Le contrôle vérifie l’existence du worker hors IRQ et compare aussi l’état sérialisé du Tube et les registres du coprocesseur. Deux trames de chauffe puis trois chronométrées pour W et les cas TI, neuf chronométrées sinon. Les empreintes sont comparables au sein de chaque ligne.

| Carte | Mode | Interpréteur (ms) | Dynarec (ms) | Écart dynarec | Cycles | Empreinte |
|---|---|---:|---:|---:|---:|---|
| Turbo | Release | 7,845 → 6,234 | 39,915 → 22,148 | -44,5 % | 439297 | 8506B66E |
| Turbo | Debug | 29,967 → 26,198 | 146,914 → 109,415 | -25,5 % | 439297 | 8506B66E |
| TurboW | Release | 544,892 → 8,003 | 685,109 → 26,916 | -96,1 % | 199681 | BE2E5544 |
| TurboW | Debug | 681,629 → 28,271 | 923,663 → 74,967 | -91,9 % | 199681 | BE2E5544 |
| M512D | Release | 31,364 → 37,640 | 39,466 → 46,654 | 18,2 % | 439297 | 8506B66E |
| M512D | Debug | 118,887 → 112,055 | 135,903 → 133,703 | -1,6 % | 439297 | 8506B66E |
| M512WD | Release | 721,031 → 42,702 | 700,932 → 44,641 | -93,6 % | 199681 | BE2E5544 |
| M512WD | Debug | 808,899 → 115,238 | 876,295 → 129,420 | -85,2 % | 199681 | BE2E5544 |
| TIo | Release | 6,607 → 6,274 | 41,908 → 30,911 | -26,2 % | 199681 | 76AD47DB |
| TIo | Debug | 35,673 → 29,338 | 154,447 → 126,154 | -18,3 % | 199681 | 76AD47DB |
| TIrq4 | Release | 7,143 → 6,056 | 45,025 → 42,294 | -6,1 % | 199681 | 92EFD03A |
| TIrq4 | Debug | 29,917 → 29,742 | 187,225 → 158,505 | -15,3 % | 199681 | 92EFD03A |
| TIoW | Release | 576,753 → 26,898 | 737,729 → 59,449 | -91,9 % | 199681 | 76AD47DB |
| TIrq | Release | 10,220 → 6,340 | 46,801 → 41,160 | -12,1 % | 199681 | 76AD47DB |
| TIrqW | Release | 554,365 → 7,903 | 680,883 → 42,528 | -93,8 % | 199681 | 76AD47DB |
| TIrq4W | Release | 543,328 → 6,605 | 683,103 → 43,569 | -93,6 % | 199681 | 92EFD03A |

La hausse de 39,466 à 46,654 ms en mono sur M512D natif Release ne se reproduit pas à binaire identique (32,504 ms). La variante worker reste moins rapide que le traitement local dans plusieurs cas.

**80186.** La phase, l’opcode et les seuls opérandes spécialisés identifient la traduction. CS, IP et les octets préchargés restent des données de l’instance. `RunUntil` enchaîne les instructions jusqu’à la cible absolue de la carte, en réévaluant les signaux après chaque instruction. Les attentes de bus, les horloges, la prélecture, les temporisateurs et la prise des interruptions restent effectifs. Les appels mémoire continuent de synchroniser les données matérielles.

| Carte | Mode | Interpréteur (ms) | Dynarec (ms) | Écart dynarec | Cycles | Empreinte |
|---|---|---:|---:|---:|---:|---|
| M512I | Release | 5,608 → 6,156 | 10,893 → 10,836 | -0,5 % | 439297 | 8506B66E |
| M512I | Debug | 30,567 → 29,022 | 47,328 → 45,869 | -3,1 % | 439297 | 8506B66E |
| M512D | Release | 37,640 → 11,871 | 46,654 → 18,186 | -61,0 % | 439297 | 8506B66E |
| M512D | Debug | 112,055 → 48,557 | 133,703 → 62,953 | -52,9 % | 439297 | 8506B66E |
| M512WD | Release | 42,702 → 16,712 | 44,641 → 18,759 | -58,0 % | 199681 | BE2E5544 |
| M512WD | Debug | 115,238 → 51,268 | 129,420 → 59,743 | -53,8 % | 199681 | BE2E5544 |

Au second passage Release, les deux processeurs interprétés donnent 6,147 → 6,200 ms. Avec les deux moteurs natifs, 32,504 → 17,222 ms en mono et 40,971 → 20,641 ms avec worker. La combinaison hôte natif, 80186 interprété varie de 10,222 à 13,523 ms au contrôle, contre 10,893 à 10,837 ms au premier passage. La route native complète demeure derrière les deux interpréteurs. Les allocations médianes de `RunFrame` sur le thread appelant restent comprises entre 655 384 et 655 656 octets pour le Master 512. Les temps portent sur ce programme de contrôle, hors chargement de jeu.

Les 140 contrôles ciblés du 80186 passent en Debug et en Release. Les deux cas ajoutés dans `80186Tests.cs` comparent le pas interprété au lot natif pour sept échéances, avec NMI ou RESET depuis le rappel des horloges, y compris les lectures préchargées, les écritures et les registres. Les fichiers de mesure temporaires ont été retirés.

#### ARM26, observations et entrées d’instruction

L’observation historique ne suivait que les instructions interprétées hors du chemin normal, notamment au remplissage initial. La traduction ne relisait son tableau que lorsque sa longueur dépassait les deux mots en vol. Le parcours ordinaire n’y ajoutait aucun mot. Il restait déjà à zéro octet alloué à chaud. Le traducteur lit désormais les mots du pipeline sur place, avec une dépendance et une garde pour chaque mot. Les changements de code constatés retirent uniquement les traductions dépendantes du mot changé. Une remise à zéro de la vue invalide toujours l’ensemble. La longueur utile reste limitée aux deux mots disponibles. Les arrêts liés à R15 restent locaux au décodeur comme dans le principe étudié chez RPCEmu, sans prélecture spéculative via le bus des cartes.

Auparavant l’entrée native interrogeait FIQ et IRQ avant que `TryBeginInstruction` ne les relise. La même routine que le pas interprété échantillonne à présent ces signaux et prend l’exception, y compris un abandon de prélecture. Le nouveau contrôle sur 32 instructions vérifie exactement 32 lectures de chaque signal et 16 additions. Les 94 cas ciblés passent en Debug et en Release, banc temporaire inclus. Ils comprennent les modifications après prélecture, les accès séquentiels, le cache ARM3, les exceptions, les privilèges et la restauration.

**Temps par instruction en ns.** Release x64 .NET 10, compilation par niveaux désactivée, compteurs disponibles dans les deux versions. Quinze ADD immédiats puis branchement au début, bus du test ARM26 avec listes préallouées. Sur deux séries séparées B/A/A/B de sept lots chronométrés après deux de chauffe, les médianes natives donnent ARM2 36,59 → 33,31, ARM3 35,82 → 34,06 et ARM250 34,68 → 37,22. L’interpréteur ARM250 inchangé évolue de 22,90 à 34,96. Cette variabilité impose une comparaison appariée.

Même processus, référence `06577E8958C2` et version `F7926554A657` dans deux contextes de chargement distincts. Deux tours de chauffe puis sept tours A/B/B/A. Chaque passage traite 65 536 instructions, la valeur d’un tour regroupe ses deux passages par version. Contextes égaux à chaque tour et entre moteurs à la fin, zéro octet alloué dans les lots chauds. Les durées incluent les callbacks du bus. Les médianes natives restent supérieures aux durées interprétées sur les trois unités.

| Unité | Médiane avant → après | Écart | Moyenne avant → après | Étendues avant → après |
|---|---:|---:|---:|---:|
| ARM2 interprété | 22,72 → 22,84 | 0,53 % | 24,07 → 23,58 | 22,43–27,77 → 22,34–28,42 |
| ARM2 natif | 42,55 → 33,05 | -22,33 % | 44,46 → 35,96 | 40,86–56,50 → 31,22–50,34 |
| ARM3 interprété | 22,55 → 23,34 | 3,50 % | 24,16 → 23,37 | 22,30–27,52 → 22,33–24,33 |
| ARM3 natif | 47,30 → 32,82 | -30,61 % | 48,66 → 32,67 | 45,01–57,75 → 31,91–34,05 |
| ARM250 interprété | 26,52 → 28,19 | 6,30 % | 28,54 → 29,37 | 22,67–41,76 → 22,40–39,29 |
| ARM250 natif | 43,99 → 34,53 | -21,50 % | 54,98 → 35,29 | 42,90–111,55 → 31,44–41,44 |

Ce contrôle utilise le processeur commun et un bus de test. Il ne chiffre ni les sept cartes, ni leurs périphériques, ni le débit d’un jeu.

#### Z80 des cartes Sega, du saut au changement de banque

Sur SF‑7000, avec le programme Bomber de The Complete Arcade Pack Collection, l’état de départ `6EA488A82272…` et le firmware `FAC1A436…`, les 120 trames contrôlées ont toutes les mêmes entrées, CPU, image et PCM que l’interpréteur. Les 31 440 appels exécutent 897 833 instructions. Durées à froid avec contrôles et compteurs x64 Release. Les FPS mesurés séparément portent sur 30 s après 10 s de chauffe, sur une autre partie du programme.

| Version de Chips | Entrées logiques | Compilations | Code (octets) | Durée des 120 trames (s) | FPS après chauffe |
|---|---:|---:|---:|---:|---:|
| Interpréteur initial | — | — | — | 0,1982 | 4 838,85 |
| ZBase `F7926554A657` | 298 041 | 140 | 1 777 864 | 1,3482 | 2 327,10 |
| ZCount `A6BA915ECDB4` | 298 041 | 140 | 1 763 900 | 1,2965 | — |
| ZFlow `E9BF2A71E025` | 211 488 | 99 | 1 775 916 | 1,1456 | 2 218,83 |
| ZLoop `26ED106F8F2A` | 216 108 | 99 | 1 776 000 | 1,1574 | 2 445,87 |
| ZWindows `A5663212E2A8` | 216 108 | 99 | 1 776 000 | 1,1828 | 2 355,07 |

Sur le contrôle, les 278 359 fins d’instruction classées contiennent 46 295 sauts conditionnels, 47 267 retours et 299 appels **non pris**. Les autres motifs dominants sont 54 777 sauts conditionnels pris, 89 199 sauts directs, 17 676 retours et 19 982 appels. À chaud, la sonde a relevé 89 592 312 sauts conditionnels pris pour 447 961 563 instructions. Les sondes ont été retirées. Les compteurs de continuations utilisent maintenant le solde d’exécution renvoyé au frontal. Ils incluent les retours locaux aux contrôles de budget. Une entrée logique ne signifie donc pas un retour en C#.

Le compilateur suit la suite séquentielle des conditions non prises et les instructions ED ordinaires. Il relie un JP local seulement si la destination réellement lue correspond. Les contrôles d’opcode, d’interruption et d’échéance restent sur la boucle. Une nouvelle vue mémoire est demandée avant de repartir si nécessaire. Sur un bus sans version, une tranche sans rappel ne demande plus deux parcours complets de 64 pages. L’appel au port qui change la banque interdit aussitôt la vue périmée. Les accès suivants passent par le bus jusqu’à la nouvelle publication. Sur le contrôle complet, −27,49 % d’entrées et −29,29 % de compilations. Le relevé à chaud final est inférieur de 3,71 % à ZLoop et supérieur de 1,20 % à ZBase. Ces passages uniques ne suffisent pas à établir un gain de débit durable.

**Contrôles par montage.** `Z80.Dynarec.Block.Tests.cs` vérifie les deux types de bus, le JP modifié et le préfixe ED. Dans `Sega.Machine.Integration.Tests.cs`, les deux vérifications qui accédaient aux champs de la Mega Drive sur Master System et Game Gear ciblent désormais les délégués de leur cartouche et la fenêtre exposée sur leur bus. Rejeu du contexte et du PCM sur SG‑1000, SG‑1000 II avec et sans extension, SC‑3000, Mark III, Master System, Master System II et Game Gear, dans les deux moteurs. Les miroirs RAM sont contrôlés séparément. La série d’intégration inclut aussi Mega Drive I et II, Pico et Mega‑CD I et II. Par configuration Debug et Release, 4 cas CPU et 47 cas d’intégration réussis. Seul le SF‑7000 a une ventilation mesurée des motifs de sortie sur un jeu dans cette série.

#### Coordination du travail entre les cartes et les threads

**Remise aux threads.** Dans `Execution.Worker.Dispatch.cs`, une séquence identifie un seul résultat consommable. `WaitCompletion` rend le verrou pendant l’attente et refuse le thread chargé de produire ce résultat. `CancelPending` rend le travail annulé comme tel. La commande sur le propriétaire, la pause et l’arrêt doivent pouvoir réveiller des attentes différentes sous ce même verrou. `Execution.Worker.Execution.cs` libère sur le propriétaire avant la jonction dans `Execution.Worker.cs`. Ces opérations restent identiques. La Saturn transmet des cycles pour ses SH‑2 actifs. Le 32X publie ses deux échéances avant la demande, le Mega CD transmet l’opération au secondaire et continue de servir les requêtes du bus, la Dreamcast transmet une génération. Leur `Dispatch(1)` désigne une demande, sans rapport avec le nombre d’instructions. Les Master 512 et Turbo publient le temps réellement écoulé jusqu’à l’échange suivant. C’est à ces deux frontières et à celle du Mega CD que les remises ont été regroupées et mesurées en 8.2.

#### Code natif déjà disponible

Les références Dolphin et DuckStation distinguent l’entrée qui relie deux blocs du code qu’elle désigne. Dans RML, `Dynarec.Dispatch.Geometry.cs` reçoit la table du domaine pour la compilation. Les émetteurs x64, x86 et Arm64 chargent la cible constante depuis sa case stable. Le retrait rétablit dans cette case la sortie vers le runtime avant de rendre le code. Une cible calculée garde sa recherche. `Dynarec.Native.Execution.cs` reprend le dernier domaine quand tous les champs de la clé concordent. La destruction ou le retrait révoque aussi cette référence.

Mesure x64 .NET 10, compilation par niveaux désactivée sur le processus du banc, sept séries. Les trois premières paires mesurent en ns une transition entre deux destinations constantes de la même instance. Les paires suivantes mesurent un appel au runtime. Pour la dernière, l’état et le service sont soit acquis à chaque appel, soit détenus pendant la durée du moteur. Les deux parcours ont été alternés dans le même processus.

| Parcours | Médiane avant → après | Durée relative | Moyenne avant → après | Min–max avant → après | Octets alloués avant → après |
|---|---:|---:|---:|---:|---:|
| 9 bits Release | 0,96 → 0,65 | -32,46 % | 0,89 → 0,93 | 0,46–1,20 → 0,45–2,35 | 0,00 → 0,00 |
| 9 bits Debug | 0,94 → 1,20 | 28,02 % | 0,91 → 1,20 | 0,46–1,26 → 1,14–1,23 | 0,00 → 0,00 |
| 32 bits Release | 0,85 → 0,97 | 14,56 % | 0,94 → 0,92 | 0,67–1,25 → 0,45–1,76 | 0,00 → 0,00 |
| 32 bits Debug | 0,76 → 1,23 | 61,34 % | 0,77 → 1,19 | 0,70–0,99 → 1,03–1,29 | 0,00 → 0,00 |
| 52 bits Release | 1,65 → 0,44 | -73,32 % | 1,54 → 0,48 | 1,21–1,71 → 0,44–0,71 | 0,00 → 0,00 |
| 52 bits Debug | 1,72 → 1,22 | -29,11 % | 1,64 → 1,20 | 1,28–1,79 → 1,08–1,24 | 0,00 → 0,00 |
| Un appel Release | 240,80 → 192,01 | -20,26 % | 255,66 → 217,86 | 204,97–338,80 → 180,99–296,91 | 0,00 → 0,00 |
| Un appel Debug | 771,33 → 786,54 | 1,97 % | 790,22 → 803,72 | 762,64–885,13 → 762,50–953,47 | 0,00 → 0,00 |
| Alternance Release | 213,03 → 201,88 | -5,23 % | 215,48 → 206,17 | 208,46–229,84 → 191,13–228,14 | 0,00 → 0,00 |
| Alternance Debug | 781,25 → 813,29 | 4,10 % | 785,54 → 817,88 | 766,69–822,28 → 784,88–880,03 | 0,00 → 0,00 |
| État fixe Release | 211,11 → 185,66 | -12,05 % | 216,44 → 185,00 | 202,38–265,00 → 178,20–194,38 | 0,00 → 0,00 |
| État fixe Debug | 880,68 → 706,75 | -19,75 % | 862,08 → 788,24 | 736,99–997,77 → 693,29–933,98 | 0,00 → 0,00 |

Sur 52 bits, la seule liaison donnait 1,18 ns en Release. Les variations sur les tables courtes et la hausse en Debug à 9 et 32 bits interdisent de généraliser ce gain. En Debug le coût médian augmente aussi pour une entrée simple et pour l’alternance. Ces mesures n’incluent ni un programme complet ni le coût de sa compilation. Arm64 et x86 n’ont pas été exécutés sur cet hôte x64.

**Propriété de l’état.** Protection acquise une fois pour ARM7DI, SSP1601, ARM26, SH‑4, 80186, 6502, 6809, 68000 principal et les deux voies Z80. La tentative de l’étendre au SH‑2 a échoué sur un branchement retardé dans `PollingMatchesIndividualInstructionsOnBothSidesOfEveryBoundary`. Le handle conserve son identité mais son adresse change à la fin de la portée épinglée. Cette première tentative a été retirée. La correction pour ces trois CPU figure plus bas dans « État mobile entre deux entrées natives ». Conservation des protections par exécution sur les DSP à état réaffectable.

**Contrôles.** Révocation locale, autre instance inchangée, nouveau chargement après retrait et refus du mauvais propriétaire avant exécution avec `DYN0006`. Sur la sélection de 38 fichiers de tests et de support compilée contre les API actuelles, 1 666 cas réussis en Release et 1 666 en Debug. Les anciens tests liés à `Jit`, `Sh2NativeDispatch`, `UseCompiledBlocks`, à l’ancien compilateur ARM26 et à l’ancien espace de noms de Holly ne compilent pas tels quels. Ils n’ont pas été assimilés à des réussites.

#### Sortie de la machine

**Saturn.** `VideoFrame` expose une mémoire que l’appelant peut conserver. `PublishSaturnVideo` garde la propriété d’un nouveau tableau par image. Il remplit chaque octet par permutation de quatre pixels à la fois, puis traite la fin de ligne éventuelle. Conversion seule en µs, sept séries de 96 publications, y compris le stockage de l’image, même source déterministe de graine 717. Contrôle indépendant de chaque pixel, du pas et de la conservation de la publication précédente sur les quatre largeurs, trois hauteurs et trois cas de champ, soit 36 combinaisons par configuration.

| Parcours | Médiane avant → après | Durée relative | Moyenne avant → après | Min–max avant → après | Octets alloués avant → après |
|---|---:|---:|---:|---:|---:|
| 320 × 224 Release | 126,69 → 68,69 | -45,78 % | 128,21 → 64,49 | 96,25–147,34 → 41,21–95,78 | 286872 → 286906 |
| 320 × 224 Debug | 785,93 → 117,96 | -84,99 % | 778,95 → 116,56 | 736,40–817,94 → 91,57–134,96 | 286872 → 286872 |
| 704 × 256 Release | 292,99 → 78,05 | -73,36 % | 270,32 → 87,24 | 202,13–317,83 → 63,51–155,37 | 721048 → 721049 |
| 704 × 256 Debug | 2 006,05 → 273,38 | -86,37 % | 2 003,36 → 286,77 | 1 927,77–2 065,16 → 265,84–362,99 | 721048 → 721048 |
| 704 × 256 impair Release | 226,27 → 108,59 | -52,01 % | 240,26 → 98,10 | 214,51–322,18 → 75,96–112,79 | 721048 → 721130 |
| 704 × 256 impair Debug | 1 969,60 → 233,59 | -88,14 % | 1 985,22 → 232,19 | 1 930,02–2 104,98 → 215,18–245,35 | 721048 → 721048 |

**Cassette Acorn.** `Emulator.Core.cs` demande `DrainAudio(discard: true)` uniquement pour les images intermédiaires déjà écartées en mode accéléré. Les 24 cartes implémentent la même opération. `Audio.cs` des BBC termine les horloges en attente avant de vider la liste. La trame publiée garde son PCM. Sur les 17 cartes à cassette, après trois vidages, le nombre d’échantillons et les empreintes de l’image et du PCM de la quatrième trame concordent avec les anciennes sorties en Debug et Release. Le coût isolé ci-dessous est en ns sur sept séries de 4 096 vidages d’une liste déjà dimensionnée. Le remplissage du banc fixe le nombre d’échantillons, sans décoder de signal cassette. Le contrôle porte sur l’opération appelée pendant l’accélération.

| Parcours | Médiane avant → après | Durée relative | Moyenne avant → après | Min–max avant → après | Octets alloués avant → après |
|---|---:|---:|---:|---:|---:|
| BBC Model A Release | 101,93 → 6,74 | -93,39 % | 190,70 → 6,75 | 68,68–588,40 → 6,74–6,76 | 1792 → 0 |
| BBC Model A Debug | 153,00 → 10,45 | -93,17 % | 246,54 → 10,71 | 82,45–747,05 → 10,33–12,08 | 1792 → 0 |
| System 2 Release | 125,88 → 6,69 | -94,69 % | 126,37 → 6,69 | 96,85–156,32 → 6,42–7,08 | 1944 → 0 |
| System 2 Debug | 107,18 → 8,79 | -91,80 % | 124,68 → 9,66 | 77,27–176,07 → 7,79–12,77 | 1944 → 0 |
| Atom Release | 112,30 → 4,44 | -96,05 % | 116,06 → 5,47 | 75,37–151,27 → 4,42–9,13 | 1632 → 0 |
| Atom Debug | 139,43 → 11,33 | -91,87 % | 140,34 → 11,28 | 120,97–162,55 → 7,74–14,11 | 1632 → 0 |
| Electron Release | 100,73 → 4,10 | -95,93 % | 104,58 → 4,55 | 76,42–166,11 → 4,10–5,37 | 1952 → 0 |
| Electron Debug | 101,07 → 8,37 | -91,72 % | 108,74 → 11,25 | 70,80–177,51 → 8,03–20,19 | 1952 → 0 |

**Saturn complète.** NiGHTS PAL, Release x64, rejeu identique de 2 731 trames, 10 s de chauffe, mesure 30 s dont 10 s sous EventPipe, compteurs actifs. `Links` combine les changements du runtime et de la publication. Le contrôle distinct sur douze trames après rejeu compare image, son, numéro, deux SH‑2, CPU son, SCU, SCSP et temps. Les neuf comparaisons concordent avec `Registers` et entre moteurs. Cette fenêtre comporte les compilations à froid. Sa durée augmente, de 3,5211 à 3,7860 s en dynarec (+7,52 %) et de 0,1308 à 0,1410 s en interpréteur. La nouvelle durée n’est pas attribuable à la seule copie d’image.

| Version de Chips | Interpréteur | Dynarec | D/I |
|---|---:|---:|---:|
| `Registers` · `06577E8958C2` | 4 088 / 30,004 s · 136,25 FPS | 1 421 / 30,003 s · 47,36 FPS | 0,348 |
| `Links` · `F43E9D1D085F` | 4 229 / 30,008 s · 140,93 FPS | 1 440 / 30,025 s · 47,96 FPS | 0,340 |

Une seule mesure par moteur, +3,44 % en interpréteur et +1,26 % en natif. Le natif prend 20,85 ms par trame, contre 7,10 ms pour l’interpréteur. Sur 1 440 trames il entre 3 957 228 fois pour le maître, 4 411 340 pour l’esclave et 4 481 995 pour le son. Seulement 1 065, 97 et 161 sorties respectives signalent du code manquant. Les piles du thread principal contiennent `ExecuteCpuPair` dans 80,08 % des échantillons et `NativeRuntime.Invoke` dans 82,83 %. Ces piles se recouvrent. La préparation de la prochaine suite et les services appelés depuis le code natif restent compris dans cette durée. Le comptage des entrées dans le runtime ne compte pas les appels de service.

#### Lectures de mots sur le bus externe des SH‑2

La vue d’instructions de la carte ne suffit pas aux données. Les miroirs de RAM haute diffèrent et le bus présente les mots de 16 bits dans l’ordre de l’hôte. `Saturn.Memory.Mapping.External.Cpu.cs` déclare uniquement le BIOS et les deux RAM sans attente en mode mono. `Sh7095.Compilation.Mapping.cs` ajoute l’alias non caché. `Sh2.Dynarec.Memory.cs` emprunte ces régions à la carte via `GuestMemory`. `Sh2.Compilation.Read.Fast.cs` rétablit l’ordre des octets et des demi-mots. À la limite d’une vue, sur un périphérique ou à une échéance, le bus conserve l’adresse et la valeur d’origine. Les écritures gardent leurs effets. Aucune page directe en présence de bus physique, cache matériel actif, observation d’instructions ou partage du bus entre workers.

Les 65 cas de `Sh2.Dynarec.Cache.Tests.cs` et `Sh2.Branch.Timing.Tests.cs` passent en Debug et Release x64. Ils comprennent les deux parités d’octets, les mots et doubles mots, la modification du contenu, le changement de mode et les lectures hors vue sur les deux alias. Sur NiGHTS, les neuf contrôles concordent sur les douze trames entre moteurs et avec `Links`. La compilation et le passage initial coûtent davantage. La taille cumulée du code des deux SH‑2 passe de 5 414 948 à 6 077 948 octets (+12,24 %).

| Release x64, mêmes paramètres que `Links` | 12 trames I / D (s) | I après chauffe | D après chauffe | D/I |
|---|---:|---:|---:|---:|
| `Links`, `F43E9D1D085F` | 0,1410 / 3,7860 | 140,93 FPS | 47,96 FPS | 0,340 |
| `WordData`, `0700A4F21DBD` | 0,1365 / 3,9654 | 4 129 / 30,007 s · 137,60 FPS | 1 553 / 30,003 s · 51,76 FPS | 0,376 |
| Écart relatif | −3,19 % / +4,74 % | −2,36 % | +7,93 % | |

La lecture native intervient en D. Les deux processus parcourent des durées de jeu différentes sur la fenêtre chronométrée. Une mesure par cas, compteurs actifs et collecte de 10 s. Le temps à froid et la variation du témoin interprété interdisent de généraliser ce gain. Le couple SH‑2 est présent dans 79,10 % des échantillons du fil principal en D. La signature de départ du scénario officiel diverge toujours.

#### Passage direct entre suites SH‑2

Le coût déterminant d’une suite déjà traduite est la préparation de la suivante. YabaSanshiro associe les cibles aux zones de code, Kronos tient compte de la visibilité des écritures pour chaque SH‑2 et beebjit examine les effets et la durée de la boucle. Ici chaque processeur possède ses propres entrées et relit les mots réellement exécutés. Une écriture reste visible au prochain passage.

`Sh2.Dynarec.Frontend.cs` ne publie une suite que si la fenêtre d’instructions et la vue de données désignent exactement la même mémoire. Elle doit rester valide jusqu’à l’invalidation, sans attente de lecture. L’index est borné à 32 768 entrées de 16 octets par SH‑2 éligible. Deux adresses du même index se distinguent par leur adresse complète. À chaque invalidation le propriétaire retire les entrées. Le coût des deux tables sur Saturn est de 1 Mio, en plus du code émis et des tables de pages.

Le bloc de [Sh2.Compilation.Advance.cs](../src/RetroMediaLab.Chips/CPU/Hitachi/SH2/Common/Services/Dynarec/Sh2.Compilation.Advance.cs) vérifie la destination, les mots vivants, le délai de branchement, les requêtes d’arrêt, le niveau d’interruption et la marge avant la fin de tranche ou l’événement. Il ne valide le PC, le compteur de cycles et le prochain corps qu’après ces contrôles. Sinon `AdvanceThroughBus` laisse le CPU effectuer la transition habituelle. Le moteur commun ignore les opcodes et les zones de la Saturn.

**Essai écarté.** `NextWords` mémorisait aussi les préfixes exécutés au bord d’une tranche. À l’adresse d’une suite de quatre mots, une tranche courte pouvait laisser une entrée à deux mots et imposer au tour suivant une deuxième traduction à mi-chemin. Sur douze trames, 354 corps supplémentaires, aucune éviction de capacité ou d’arène, aucune invalidation. `FullWords` exécute ce préfixe mais garde la suite complète pour le prochain budget. Les 352 corps supplémentaires ont disparu. Restent les deux blocs de progression, un par processeur.

**Test de la puce.** Hôte Windows x64, .NET 10, compilation par niveaux désactivée. `Sh2.Dynarec.Cache.Tests.cs` et `Sh2.Branch.Timing.Tests.cs` donnent 69 cas fonctionnels réussis dans chaque configuration. Les comparaisons portent notamment sur le contexte après modification d’un mot, interruption, demande de sortie, purge et budgets alternés. Pour la mesure isolée, un tour de neuf cycles exécute les mots `7101 7202 7301 7401 7502 7601 AFF8 7701` en hexadécimal. Sept séries après chauffe de 4 096 tours par passage, dans l’ordre service, liaison, interpréteur, liaison, service. Même processus, mêmes registres contrôlés et même durée invitée. Maximum observé de zéro octet alloué sur le fil mesuré. Les résultats incluent la dispersion des passages.

| Configuration, temps hôte en ns par tour | Passages | Minimum | Moyenne | Médiane | Maximum |
|---|---:|---:|---:|---:|---:|
| Debug · dynarec avec retour au service | 14 | 988,574 | 1330,505 | 1276,318 | 1834,204 |
| Debug · dynarec avec liaison | 14 | 107,764 | 163,913 | 168,897 | 190,869 |
| Debug · interpréteur | 7 | 941,602 | 1070,640 | 1077,417 | 1236,060 |
| Release · dynarec avec retour au service | 14 | 108,301 | 250,317 | 205,798 | 1206,616 |
| Release · dynarec avec liaison | 14 | 50,049 | 68,382 | 72,766 | 78,833 |
| Release · interpréteur | 7 | 120,825 | 154,551 | 148,657 | 187,402 |

**Saturn.** Même protocole instrumenté que `Links`. Douze trames après le même rejeu. Les neuf comparaisons concordent avant et après chaque modification et entre les deux moteurs. Les deux SH‑2 exécutent respectivement 2 045 445 et 1 496 029 unités sur ce contrôle. La colonne « Code » additionne leurs octets natifs. Les deux dernières colonnes sont des mesures séparées après chauffe.

| Binaire Chips | Durée I / D, 12 trames (s) | Corps maître / esclave | Code (octets) | Débit I (FPS) | Débit D (FPS) |
|---|---:|---:|---:|---:|---:|
| `WordData` · `0700A4F21DBD` | 0,1365 / 3,9654 | 5 148 / 1 526 | 6 077 948 | 137,60 | 51,76 |
| `NextWords` · `14DF92B67AD5` | 0,1258 / 3,7487 | 5 385 / 1 643 | 6 816 584 | 139,65 | 54,83 |
| `FullWords` · `DA1C8B671EE0` | 0,1396 / 3,4513 | 5 149 / 1 527 | 6 526 740 | 142,85 | 63,22 |

Sur la boucle isolée, la médiane Release passe de 205,798 à 72,766 ns, contre 148,657 ns en interpréteur. La comparaison de la machine entière donne un autre résultat. En Release x64, après chauffe, le dynarec calcule 1 897 trames en 30,009 s, soit **63,22 FPS** (+22,13 % sur `WordData`). L’interpréteur en calcule 4 286 en 30,003 s, soit **142,85 FPS**. Il manque un facteur 2,26 au dynarec pour égaler l’interpréteur. Le contrôle initial de douze trames coûte 12,96 % de moins au dynarec, avec 7,38 % de code SH‑2 en plus.

La trace de dix secondes attribue 74,45 % des échantillons du fil principal à `ExecuteCpuPair`, 16,47 % à `C68k.Execute` et 5,67 % à `CompleteVideoFrame`. Les pourcentages incluent les appels descendants. Les compteurs de la fenêtre complète donnent 5 206 167 entrées maître, 5 810 208 esclave et 5 904 049 audio. Même quand la boucle native est rapide, les passages entre unités coûtent encore du temps. Le temps des appels individuels ne se déduit pas de ces compteurs.

Un seul passage à chaud par version et par moteur. Les contrôles fixes concordent entre moteurs et avec le point de départ du lot. L’image initiale du rejeu diffère toujours de la référence historique. Ces mesures instrumentées restent des diagnostics, sans extrapolation au 32X ni aux autres hôtes.

#### Saturn depuis l’allumage, sans profileur

Même banc `Saturn.Fps.Reference.cs` recompilé en Release x64 dans `Current/Release`, sans `RmlDynarecCounters`. Bibliothèque Chips `66AEB8D516D9…`, .NET 10. Les réglages publics de chaque moteur s’appliquent avant la première trame (`RML_FPS_PUBLIC_START=1`). Aucun changement de moteur au cours du test. Le mode diagnostic permet d’inscrire l’écart d’image historique dans le résultat. Les compteurs détaillés sont absents au début et à la fin de la mesure. Le script de commandes, la sauvegarde initiale, le BIOS et le support ont les mêmes empreintes dans les deux cas.

**À l’issue du rejeu de 2 731 trames**, les deux moteurs donnent les mêmes empreintes SHA‑256, abrégées ici. Maître `A9900DF2C40A`, esclave `FF7B82CAE900`, 68000 `CF28CB2EEBD0`, SCU `3E93F4CF752E`, DSP du SCSP `444FE03E6916`, agrégat `94E420AEB745`, image `BE16C0087997`. Les options correspondent aux moteurs demandés. Le dernier contexte natif indique une exécution pour les deux SH‑2, le 68000 et la SCU. Il donne zéro pour le DSP sonore. Cette photographie finale ne compte pas les appels de toute la partie. Le contrôle porte sur l’état obtenu au terme du rejeu. Il ne prouve pas l’identité de chaque transition intermédiaire.

| Moteur | Trames de chauffe en 10 s | Trames mesurées | Secondes | FPS | ms/trame |
|---|---:|---:|---:|---:|---:|
| Interpréteur | 1 042 | 4 242 | 30,0035 | 141,384 | 7,073 |
| Dynarec | 656 | 1 948 | 30,0059 | 64,921 | 15,403 |

Un passage par moteur. Les fenêtres de chauffe et de mesure ont une durée imposée. Elles couvrent donc des nombres de trames différents et les captures finales représentent des instants distincts du jeu. L’écart pour atteindre la parité est de **8,330 ms/trame**, soit 54,08 % du temps natif observé. Pour atteindre 150 FPS, il faudrait retirer 8,737 ms/trame. Pour 400 FPS, 12,903 ms/trame. Il ne suffit donc pas d’éliminer les compteurs. Le débit historique de 0,336 FPS ne fournit pas un dénominateur comparable à ce démarrage. La divergence avec l’image historique `EAEC753A1A42` est conservée. Les rapports `Saturn.Asrta63.FullSpeed.Release.{Interpreter,Dynarec}.Startup.json` indiquent tous deux `ValidForReference=false`.

#### Saturn, passages du natif aux services SH‑2

`Crossings` recompte les appels dans les services eux-mêmes en Release x64. Même entrée après le rejeu, même séquence de 120 trames. Les neuf contrôles de chaque trame concordent avec les deux moteurs de `Latency` et, sur les douze premières, avec `FullWords`. Les sondes ajoutent du travail et ont été retirées. Aucune durée tirée de ce passage. Le comptage englobe les appels effectués pendant l’exécution native, y compris les opérations internes à une invocation de `NativeRuntime.Run`.

| Motif | Maître | Esclave | Ensemble |
|---|---:|---:|---:|
| Débit de cycles supplémentaires, branches et DT | 2 374 309 | 1 524 092 | 3 898 401 |
| Écriture sur le bus | 1 439 471 | 1 409 053 | 2 848 524 |
| Préparation de la suite et fin de tranche | 1 175 012 | 1 118 849 | 2 293 861 |
| Lecture sur le bus | 102 247 | 1 576 622 | 1 678 869 |
| Recherche de boucle DT | 35 353 | 6 612 | 41 965 |

**10 761 620 appels**, soit 89 680 en moyenne par trame pour 35 446 085 instructions SH‑2 comptabilisées sur les 120 trames. Le compteur de cycles supplémentaires couvre aussi les tours accélérés de DT. Un appel de ce type peut suivre chacune des 41 965 recherches de boucle au maximum. Il y a donc au moins 3 856 436 appels pour les branches. L’ajout local des cycles est admissible quand le bus accepte de reporter l’avance de l’horloge et que la prochaine échéance ne sera pas atteinte.

Les écritures dans les pages de 1 Mio commençant à `06000000`, `26000000` et `00200000` totalisent 1 645 749 appels. Le secondaire adresse la zone `C00xxxxx` pour 1 260 404 lectures et 717 044 écritures. La première famille relève du raccordement de RAM, la seconde des règles internes du SH7095, notamment les versions du code et les alias. Elles appellent des solutions distinctes.

Sur les 2 293 861 retours de progression, 647 929 atteignent la fin de la tranche, 597 267 concernent sa marge, 518 211 une entrée absente, 351 669 un créneau de retard, 138 379 une collision de destination, 39 924 une marge d’événement et 482 une interruption prête. Quand plusieurs conditions coexistent, le relevé examine successivement l’inactivité, la fin, les demandes de sortie, les IRQ, le créneau, la présence de la cible puis les marges de tranche et d’événement. Les motifs expliquent le nombre d’appels, leur coût individuel reste distinct.

#### Saturn, cycles supplémentaires des branches

Dans `Sh2.Compilation.Builder.cs`, une branche peut débiter ses cycles sur place si le bus accepte une avance différée et si le dernier cycle précède strictement le prochain événement. Au cycle exact, le bus conserve la main. Le profil de compilation distingue les deux contrats. Les cinq nouveaux cas couvrent BT, BF, leurs variantes à retard et BRA, avec interruption, adresse de retour et créneau de retard. Les 74 contrôles fonctionnels passent en Debug et en Release.

Boucle de huit instructions de `FullWords` sur x64, sept séries avec le même protocole. Durées en ns par tour, minimum / moyenne / médiane / maximum. Aucune allocation du thread pendant les boucles.

| Configuration et voie | Avant, `ChargeBase` | Après, `BranchClock` | Écart des médianes |
|---|---:|---:|---:|
| Release avec retour | 119,58 / 248,16 / 220,57 / 897,44 | 99,76 / 165,95 / 187,21 / 197,31 | -15,13 % |
| Release enchaîné | 63,35 / 76,08 / 76,48 / 81,93 | 35,18 / 51,16 / 54,37 / 59,06 | -28,91 % |
| Release interprété | 138,75 / 168,62 / 176,90 / 184,25 | 103,81 / 165,75 / 175,88 / 179,49 | -0,58 % |
| Debug avec retour | 868,70 / 1140,25 / 1152,54 / 1608,72 | 713,45 / 965,32 / 1075,05 / 1177,83 | -6,72 % |
| Debug enchaîné | 127,15 / 168,27 / 169,53 / 232,37 | 37,48 / 53,82 / 57,59 / 76,20 | -66,03 % |
| Debug interprété | 879,78 / 988,40 / 1013,97 / 1067,43 | 745,92 / 1095,30 / 1092,65 / 1555,10 | +7,76 % |

Sur NiGHTS, les neuf contrôles concordent sur 120 trames avec les deux moteurs de `Latency`. Les deux SH‑2 exécutent 35 446 085 instructions, compilent 8 278 corps et n’en retirent aucun par manque de place. Le code passe de 8 007 148 à 8 127 088 octets (+1,50 %). Le binaire de contrôle porte le préfixe `E5A650CB37B1`.

En démarrage public, Release sans compteurs, même état initial après 2 731 trames puis chauffe de 10 s. Le dynarec atteint 1 959 trames en 30,009 s, **65,28 FPS** contre **64,92** (+0,55 % sur un passage). L’interpréteur de `FullSpeed` atteint 141,38 FPS. Le bénéfice local sur les branches justifie ce chemin court. La variation de débit en jeu reste trop faible pour conclure sur ce seul passage. L’image initiale reste différente de l’ancienne référence.

#### Saturn, écritures directes des SH‑2

La carte accorde le droit d’écriture dans `Saturn.Memory.Mapping.External.Cpu.cs` aux seules RAM de travail déjà exposées sans concurrence ni attente. Les deux vues du BIOS restent en lecture seule. La puce relaie les alias et désactive la voie directe en mode cache, avec un bus physique ou sous observation incompatible. Le compilateur SH‑2 utilise les permissions de `GuestMemory`. Hors page, sur une adresse de périphérique ou à l’échéance, le bus reçoit l’adresse, la largeur et la valeur d’origine une fois. Le contrôle des mots à la prochaine entrée conserve la visibilité des modifications de code.

Sur x64, 79 contrôles fonctionnels réussis dans chaque configuration. Les cinq nouveaux cas couvrent les deux positions de l’octet, les mots et les longs, les alias, la ROM, un accès débordant, le mode cache et une instruction réécrite pendant l’exécution. La boucle mesure 4 096 tours de MOV.L, ADD, BRA et ADD en créneau de retard. Vérification du résultat en mémoire et des cinq cycles par tour. Sept séries, ordre bus / RAM / interpréteur / RAM / bus. Durées en ns par tour, minimum / moyenne / médiane / maximum. Avant raccordement, les deux variantes natives passent par le bus.

| Configuration et voie | Avant, `WriteBase` | Après, `WordWrites` | Écart des médianes |
|---|---:|---:|---:|
| Release bus | 58,30 / 81,00 / 75,59 / 183,30 | 58,03 / 87,50 / 100,89 / 109,20 | +33,48 % |
| Release RAM | 59,03 / 96,95 / 63,97 / 445,78 | 35,72 / 47,26 / 50,84 / 58,98 | -20,52 % |
| Release interprété | 50,95 / 68,74 / 63,38 / 112,87 | 89,92 / 102,35 / 93,14 / 121,31 | +46,96 % |
| Debug bus | 128,76 / 174,48 / 132,79 / 528,20 | 134,94 / 208,23 / 218,93 / 286,18 | +64,87 % |
| Debug RAM | 131,37 / 149,31 / 138,89 / 211,43 | 38,04 / 112,92 / 59,45 / 847,90 | -57,20 % |
| Debug interprété | 386,94 / 440,29 / 417,19 / 526,42 | 477,20 / 630,08 / 644,46 / 732,59 | +54,48 % |

Les temps des témoins varient entre les deux séries. Dans la même série après raccordement, le trajet RAM est plus rapide que le trajet bus dans chacune des 14 paires Release. Aucune allocation en Release. En Debug, le tour de mesure à 847,90 ns de moyenne est aussi le seul avec 272 octets alloués sur le fil de la voie RAM.

Sur NiGHTS, le binaire instrumenté `03A63C2B847B` conserve les neuf résultats des 120 trames de `Latency` et de `BranchClock`, les 35 446 085 instructions, les 8 278 compilations et les 696 009 entrées des deux SH‑2. Les corps occupent 8 478 024 octets (+4,32 %), sans retrait de capacité. Démarrage public, Release sans compteurs, `52F4B1B9AE3F`, même entrée après les 2 731 trames puis 10 s de chauffe. **2 364 trames en 30,007 s, 78,78 FPS** contre 65,28 (+20,68 % sur ce passage), soit 12,693 ms/trame contre 15,319. Il reste 5,620 ms/trame d’écart avec l’interpréteur `FullSpeed`. Les fenêtres de débit finissent à des trames différentes.

#### Saturn, essai retiré sur le tableau de données du SH7095

La voie expérimentale prêtait les 4 Kio big-endian du SH7095 en lecture seule au compilateur. Elle distinguait la zone 6 à chaque lecture en mode direct. Les écritures continuaient d’actualiser les versions de ligne et les mots de code. Les quatre contrôles ajoutés vérifient les lectures après écriture sur les miroirs, le dernier octet, les deux derniers mots et le changement de mode. Les 83 contrôles fonctionnels ont réussi avant et après en Debug et en Release. Les neuf comparaisons par trame concordent avec `WordWrites` et les deux moteurs de `Latency` sur 120 trames. La compilation des deux CPU occupe 9 115 420 octets contre 8 478 024 (+7,52 %).

Boucle de 4 096 tours sur le SH7095, MOV.L dans le dernier long du miroir, ADD, BRA, ADD en créneau de retard. Cinq cycles et résultat contrôlé, sept séries alternées. Minimum / moyenne / médiane / maximum en ns par tour. La version sans liaison des suites bénéficie aussi de la nouvelle lecture. Aucun octet alloué dans la boucle enchaînée. Un relevé sans liaison en Release comporte 272 octets.

| Voie | Avant, `ArrayBase` | Après, `ArrayReads` | Écart des médianes |
|---|---:|---:|---:|
| Release sans liaison | 107,20 / 189,68 / 198,91 / 289,28 | 87,50 / 214,94 / 177,19 / 836,55 | -10,92 % |
| Release enchaîné | 54,10 / 92,41 / 96,94 / 124,83 | 36,69 / 54,79 / 53,00 / 71,78 | -45,32 % |
| Release interprété | 57,96 / 115,94 / 118,26 / 147,66 | 53,10 / 93,58 / 76,59 / 148,41 | -35,24 % |
| Debug sans liaison | 701,83 / 983,69 / 985,12 / 1619,31 | 666,26 / 832,90 / 858,15 / 903,49 | -12,89 % |
| Debug enchaîné | 169,82 / 235,66 / 244,73 / 303,81 | 38,48 / 55,29 / 57,59 / 62,74 | -76,47 % |
| Debug interprété | 489,62 / 641,49 / 698,02 / 780,71 | 571,29 / 741,35 / 705,32 / 1224,15 | +1,05 % |

Même démarrage public de NiGHTS, Release x64, 10 s puis 30 s, sans instrumentation, mêmes entrées et mêmes contrôles à la trame 2 731. Chaque paire retrouve la même empreinte du binaire.

| Ordre | SHA-256 de Chips, préfixe | Trames | Durée (s) | FPS |
|---|---|---:|---:|---:|
| `WordWrites` | `52F4B1B9AE3F` | 2364 | 30,0069 | 78,782 |
| `ArrayReads` | `CC33387A8ECC` | 1973 | 30,0014 | 65,764 |
| `ArrayReturn` | `CC33387A8ECC` | 1817 | 30,0138 | 60,539 |
| `WordReturn` | `52F4B1B9AE3F` | 1986 | 30,0066 | 66,185 |

**Décision.** Retrait de la lecture supplémentaire, maintien des tests. La voie expérimentale atteint 63,15 FPS en moyenne contre 72,48 pour les deux témoins (−12,88 %). La dispersion des témoins limite la précision de l’écart. La voie directe apporte un avantage sur la boucle ciblée et ajoute des instructions sur les autres lectures, y compris celles du maître. Ces relevés ne permettent pas d’en attribuer la cause exacte. Le passage à 78,78 FPS de `WordWrites` ne constitue pas un débit reproductible. Les écritures en RAM demeurent autorisées sur les seules vues explicites.

#### Saturn, où les deux moteurs passent le temps d’une trame

`Routes`, Release x64, assembly Chips `52F4B1B9AE3F`, sans compteurs détaillés. Le banc effectue le rejeu standard de 2 731 trames puis sélectionne le moteur pour les cinq unités. Il applique les mêmes commandes sur 1 200 trames, dont 600 pour chauffer les moteurs, puis mesure les cinq groupes suivants de 120. Aucun écart sur les neuf contrôles des 1 200 trames, ni avec les 120 premières de `WordWrites`. Même image finale `0F3CE90F5DE8`. Ces mesures ne valident pas l’image de départ historique.

Les sondes temporaires encadrent `ExecuteMasterCpu` et `ExecuteSlaveCpu` dans `Saturn.Cpu.Signals.cs`, l’exécution du 68000 dans `Saturn.Scsp.Host.Sound.Cpu.cs` et les appels de `ExecuteFrame` dans `Saturn.Machine.cs`. Le temps du 68000 est soustrait de celui de l’hôte SCSP. Le banc chronomètre la trame de la pose des entrées au retrait des blocs audio avec accumulation du PCM. Les neuf comparaisons et les écritures de résultats se font hors de ce total. Les durées incluent le coût des sondes et des appels imbriqués. Le reste comprend notamment le traitement des entrées, la préparation de la sortie et les étapes non chronométrées de la carte. Les quatre sources ont été rétablies après collecte.

| Route | Interpréteur (ms/trame) | Dynarec (ms/trame) | Écart (ms/trame) | Écart relatif |
|---|---:|---:|---:|---:|
| SH‑2 maître et ses signaux | 3,9197 | 5,8129 | +1,8932 | +48,30 % |
| SH‑2 esclave et ses signaux | 2,9318 | 4,7852 | +1,8534 | +63,22 % |
| 68000 sonore | 0,6245 | 2,0642 | +1,4397 | +230,54 % |
| Autres appels SCSP et synchronisation | 0,4445 | 0,4377 | -0,0068 | -1,53 % |
| VDP2, passages HBlank et VBlank | 2,2206 | 1,6873 | -0,5333 | -24,02 % |
| SCU | 0,0735 | 0,0733 | -0,0002 | -0,27 % |
| SMPC | 0,0971 | 0,1009 | +0,0038 | +3,91 % |
| Bloc CD | 0,0864 | 0,0872 | +0,0008 | +0,93 % |
| Reste de la trame et du banc | 0,6385 | 0,6448 | +0,0063 | +0,99 % |
| **Total par trame** | 11,0364 | 15,6935 | +4,6571 | +42,20 % |

Les cinq moyennes de 120 trames vont de 10,4882 à 11,8519 ms en interpréteur (médiane 10,9524) et de 14,8651 à 16,2870 ms en dynarec (médiane 15,9433). Même charge sur les deux moteurs, 1 878 000 appels et 341 250 000 cycles pour chacun des deux SH‑2, 1 856 986 appels et 135 591 596 cycles pour le 68000. L’écart cumulé de ces trois routes s’élève à 5,1863 ms par trame. Les écarts sur les autres routes le compensent partiellement. La différence vidéo n’est pas attribuable à un changement de VDP sur ce seul couple.

Les allocations du fil principal sur les 600 trames sont de 265 406 168 octets en interpréteur et de 401 483 280 en dynarec. Les 136 077 112 octets supplémentaires représentent environ 24 octets par appel des trois CPU si on les répartit uniformément. Cette moyenne donne une piste de recherche. Pour localiser les allocations, distinguer les entrées dans le moteur, les retours aux services et les coûts propres à la machine.

#### Domaines indexés des SH‑2 et du 68000 sonore

Le 68000 désigne un corps par le mot acquis. Les SH‑2 ajoutent des suites et une entrée pour préparer l’instruction suivante. Ces indices denses tiennent respectivement dans 65 536 et 131 073 cases. `Dynarec.Dispatch.Geometry.cs` reçoit ce nombre du propriétaire. La table garde des cases stables et révocables, une seule lecture indirecte remplace quatre lectures dépendantes. La vérification de l’alignement et des bornes précède l’accès, y compris pour le dernier indice SH‑2. Les adresses de bus gardent leurs propres limites. Les autres domaines restent paginés.

**Coût isolé en ns par liaison dynamique.** x64, compilation par niveaux désactivée sur le banc. Même corps, même destination lue dans l’état, un million de transitions par mesure, 13 séries dans l’ordre paginé / direct / direct / paginé. Zéro octet alloué pendant les mesures. Minimum / moyenne / médiane / maximum.

| Configuration et cases | Paginé, 32 bits | Indexé | Variation médiane | Paires plus rapides |
|---|---:|---:|---:|---:|
| Release 65 536 | 1,666 / 2,022 / 1,840 / 3,186 | 0,721 / 0,950 / 0,866 / 1,976 | −52,93 % | 26/26 |
| Release 131 073 | 1,668 / 2,039 / 1,868 / 3,361 | 0,755 / 1,019 / 0,867 / 2,412 | −53,59 % | 25/26 |
| Debug 65 536 | 1,658 / 1,902 / 1,712 / 3,170 | 0,719 / 0,862 / 0,751 / 1,451 | −56,13 % | 26/26 |
| Debug 131 073 | 1,657 / 1,942 / 1,763 / 3,283 | 0,755 / 0,931 / 0,863 / 1,899 | −51,05 % | 26/26 |

**CPU complets, ns par tour.** SH‑2, 4 480 tours de MOV.L, ADD, BRA, ADD en RAM. 68000, 4 096 tours de deux MOVEQ et BRA. Onze séries, deux passages natifs par série et un témoin interprété. Le témoin varie fortement entre processus. Ces chiffres ne suffisent donc pas à attribuer un gain aux petites tranches. Toutes les médianes d’allocation sont nulles, maximum ponctuel de 272 octets sur la voie courte SH‑2 en Release.

| Configuration et tranche | Avant, `IndexBase` | Après, `Indices` | Variation médiane |
|---|---:|---:|---:|
| Release 68000, 72 cycles | 68,97 / 82,15 / 72,14 / 137,84 | 65,45 / 106,66 / 71,55 / 742,94 | -0,83 % |
| Release 68000, 73 728 cycles | 16,94 / 19,95 / 17,59 / 28,39 | 11,38 / 13,25 / 12,05 / 23,39 | -31,50 % |
| Release 68000, interprété 72 | 14,94 / 17,89 / 15,19 / 29,88 | 15,14 / 19,83 / 20,02 / 28,08 | +31,83 % |
| Release SH‑2, 175 cycles | 49,98 / 93,54 / 54,85 / 786,03 | 50,36 / 124,43 / 74,22 / 1049,26 | +35,30 % |
| Release SH‑2, 22 400 cycles | 35,71 / 42,15 / 38,40 / 69,42 | 35,47 / 52,44 / 50,64 / 103,68 | +31,85 % |
| Release SH‑2, interprété 175 | 52,25 / 72,93 / 57,99 / 176,16 | 52,61 / 89,64 / 81,34 / 133,24 | +40,26 % |
| Debug SH‑2, 175 cycles | 101,23 / 173,20 / 116,85 / 1002,77 | 101,94 / 138,41 / 130,75 / 207,63 | +11,89 % |
| Debug SH‑2, 22 400 cycles | 39,49 / 53,85 / 51,21 / 83,59 | 35,31 / 63,32 / 43,46 / 333,77 | -15,13 % |
| Debug SH‑2, interprété 175 | 421,94 / 518,98 / 517,59 / 694,15 | 435,25 / 677,13 / 545,60 / 1718,62 | +5,41 % |
| Debug 68000, 72 cycles | 296,58 / 518,90 / 329,70 / 3401,76 | 289,75 / 637,73 / 556,69 / 1699,71 | +68,85 % |
| Debug 68000, 73 728 cycles | 16,50 / 23,24 / 21,56 / 35,50 | 11,74 / 48,35 / 21,36 / 546,97 | -0,90 % |
| Debug 68000, interprété 72 | 151,32 / 187,66 / 171,73 / 254,05 | 186,84 / 284,40 / 272,61 / 429,61 | +58,74 % |

**NiGHTS.** `Indices` retrouve les neuf résultats des 120 trames de `Latency` dans les deux moteurs et de `WordWrites`, ainsi que les douze trames de `FullWords`. Même nombre d’entrées, d’unités exécutées et de compilations. Les trois tables occupent 2 621 456 octets contre 1 077 248 pour les 526 tables précédentes. Les corps passent de 9 504 844 à 8 850 340 octets. Coût net sur ces deux postes réunis, +889 704 octets. Les 110 cas ciblés réussissent en Debug et en Release, notamment le dernier indice, l’alignement, la révocation et l’indépendance des propriétaires. Seul x64 a été exécuté.

Démarrage public, Release sans compteurs, même état initial, 10 s puis 30 s, Chips `AD271926F2A2`. **2 598 trames en 30,005 s, 86,586 FPS**, +9,91 % par rapport à `WordWrites` et +30,82 % par rapport à `WordReturn`. Le débit reste inférieur de 38,76 % à celui de l’interpréteur `FullSpeed`. Conservation de l’accès direct pour ces deux plages au vu du coût de liaison apparié et de la fidélité. Le passage unique sur jeu ne chiffre pas un gain reproductible sur l’ensemble de la Saturn.

#### État mobile entre deux entrées natives

La protection de la durée de vie garde les deux objets en vie. L’adresse de l’état n’est valide que pendant l’exécution dans la portée épinglée. `Dynarec.Native.References.cs` conserve les propriétaires et `Dynarec.Native.Execution.cs` vérifie les identités et reprend les adresses à chaque entrée. Les trois utilisateurs SH‑1, SH‑2 et 68000 sonore peuvent ainsi garder les propriétaires entre deux tranches. Le test change l’adresse d’un même objet, retire son adresse puis rétablit la première et vérifie les destinations lues par le code natif. Le test du créneau de retard qui avait révélé l’erreur précédente passe également. 113 cas réussis dans chaque configuration x64.

**Comparaison appariée, ns par entrée.** 32 768 appels par série, 13 alternances A/B/B/A, compilation par niveaux désactivée sur le processus. Aucune allocation dans ces mesures. Minimum / moyenne / médiane / maximum.

| Configuration | Protection par appel | Protection par propriétaire | Médiane | Paires plus rapides |
|---|---:|---:|---:|---:|
| Release | 161,27 / 205,72 / 184,29 / 302,03 | 149,20 / 166,93 / 161,81 / 217,69 | −12,20 % | 20/26 |
| Debug | 687,36 / 827,07 / 819,72 / 1 140,61 | 662,72 / 788,29 / 778,82 / 937,32 | −4,99 % | 16/26 |

Reprise des boucles d’`Indices`, 32 répétitions par mesure, neuf séries au lieu de onze pour les deux versions, ns par tour. Médianes d’allocation nulles, maxima ponctuels de 272 octets en Release et en Debug. Les variations des témoins, y compris les boucles longues qui sollicitent très peu cette protection, interdisent d’attribuer tous les écarts à celle-ci.

| Configuration et tranche | Avant, `BoundBase` | Après, `BoundRun` | Variation médiane |
|---|---:|---:|---:|
| Release 68000, 72 cycles | 73,08 / 96,33 / 98,49 / 141,28 | 65,75 / 94,52 / 87,27 / 152,22 | -11,39 % |
| Release 68000, 73 728 cycles | 11,34 / 14,91 / 12,36 / 32,96 | 11,57 / 20,60 / 14,88 / 95,90 | +20,41 % |
| Release 68000, interprété 72 | 15,44 / 18,13 / 16,68 / 23,39 | 15,45 / 23,16 / 21,54 / 37,01 | +29,18 % |
| Release SH‑2, 175 cycles | 47,89 / 57,22 / 54,57 / 76,15 | 47,21 / 63,20 / 62,81 / 109,32 | +15,12 % |
| Release SH‑2, 22 400 cycles | 33,38 / 43,10 / 38,31 / 79,29 | 35,00 / 52,05 / 42,22 / 111,11 | +10,21 % |
| Release SH‑2, interprété 175 | 59,46 / 81,03 / 77,48 / 126,19 | 63,09 / 84,62 / 78,48 / 122,30 | +1,28 % |
| Debug 68000, 72 cycles | 288,21 / 334,39 / 326,51 / 417,57 | 293,93 / 367,67 / 371,02 / 440,69 | +13,63 % |
| Debug 68000, 73 728 cycles | 11,79 / 15,63 / 12,62 / 26,10 | 12,55 / 18,11 / 16,72 / 29,95 | +32,54 % |
| Debug 68000, interprété 72 | 159,96 / 181,51 / 174,23 / 216,93 | 158,57 / 193,94 / 196,94 / 229,04 | +13,04 % |
| Debug SH‑2, 175 cycles | 99,85 / 121,80 / 109,79 / 233,11 | 108,70 / 135,86 / 127,51 / 280,75 | +16,14 % |
| Debug SH‑2, 22 400 cycles | 33,94 / 41,93 / 40,73 / 58,44 | 36,43 / 47,13 / 44,19 / 63,64 | +8,49 % |
| Debug SH‑2, interprété 175 | 460,80 / 512,34 / 481,07 / 610,93 | 479,77 / 539,00 / 546,95 / 568,95 | +13,70 % |

**NiGHTS.** Même point d’entrée public et mêmes neuf résultats par trame sur les 120 trames contrôlées avec les deux moteurs de `Latency` et avec `Indices`. Aucune variation des compilations, tailles de code, appels ou instructions comptées sur les trois CPU. Sans instrumentation, Release, Chips `84E972F57AEE`, **2 785 trames en 30,0045 s, 92,819 FPS**, +7,20 % sur le passage précédent et −34,35 % face à l’interpréteur de `FullSpeed`. La comparaison appariée justifie la conservation de la protection par propriétaire. 22,48 ns économisées sur chacune des 1 069 850 entrées représenteraient 0,20 ms par trame sur cette charge. Ce calcul ne suffit pas à expliquer tout l’écart entre les deux passages de jeu.

#### SF‑7000, activité à chaud des ports du Z80

Le témoin sans entrées utilisateur de BOMBER reste sur la boucle de scrutation du clavier. Sur les quatre groupes consécutifs de 4 096 trames, chaque PC échantillonné en fin de trame correspond à l'une de ses cinq instructions. Le programme charge A, écrit sur DF, lit DC, compare et saute si la condition est satisfaite. Même distribution des PC entre moteurs. Les quatre contrôles CPU concordent (`58E9D0CE`, `52738EA5`, `40F8B590`, `509B03D1`). L’image `9595286F` reste fixe. Il s’agit d’une attente active, distincte du scénario de 120 trames avec commandes. Le code de la carte dans `Sf7000.Board.Hardware.cs` et `SF7000.Board.Hardware.cs` mène au 8255 sur ces ports. Le contrôleur de disquette utilise E0 et E1.

Le compteur de la puce donne 106 382 025 instructions, 42 552 810 accès au bus depuis les services natifs, 25 569 013 entrées logiques et 4 292 608 appels externes au moteur. La fenêtre débute après restauration et première trame. Les sondes ont été retirées. En Release x64, `WindowBase`, Chips `84E972F57AEE`, dix secondes de chauffe et trente secondes sans sondes, 140 564 trames à 4 685,449 FPS en interpréteur et 67 549 à 2 251,620 FPS en dynarec. L’écart atteint 0,231 ms par trame. Les deux contrôles avec commandes retrouvent les 120 images, données CPU, entrées et PCM du témoin.

Dans les sources de 2.3, `B-em/src/z80.c` (3323, 3408) et `Mednafen/src/hw_cpu/z80-fuse/opcodes_base.c` (845, 892) effectuent les accès en utilisant les registres courants. Le calendrier du port appartient à chaque implémentation. Dans RML, chaque accès du Z80 natif importe puis exporte 27 mots dont les paires, les cycles, l’adresse effective et le dernier octet lu. La correction doit donner aux services et au code natif le même état pendant la tranche, maintenir les 42 552 810 accès dans l’ordre et préserver les changements de banque et les interruptions.

#### Z80, registres visibles pendant les entrées et sorties

Dans `Instruction/State/Z80.Execution.State.cs`, les registres de la puce forment le début de l’état lu et écrit par le code natif. L’instance garde ses propres raccordements d’interruption. `Z80.Dynarec.Control.cs` épingle l’état pendant l’appel et retire l’adresse en sortie, y compris si un service échoue. `Z80.Dynarec.Services.cs` accède directement à ces registres. Les copies dans les deux sens et les trois anciens services sans consommateur ont été retirés. Le contexte sérialisé conserve son format. Les 12 contrôles passent en Debug et en Release, dont le cycle d’écriture du port, l’interruption et la restauration dans une autre instance.

**Coût de cinq instructions en ns**, minimum / moyenne / médiane / maximum. 65 536 tours par mesure, 7 séries interpréteur, natif, natif continu, natif, interpréteur après chauffe. 2 048 tranches de 32 tours ou une seule en continu. Chaque tour doit effectuer une lecture et une écriture et consommer 46 cycles. Aucun octet alloué sur le thread mesuré.

| Configuration | Copie des registres | État commun à la puce | Écart de médiane |
|---|---:|---:|---:|
| Release interprété, tranches | 47,84 / 63,76 / 58,05 / 99,25 | 46,43 / 52,80 / 50,06 / 74,24 | -13,76 % |
| Release natif, tranches | 178,70 / 252,87 / 229,75 / 613,04 | 121,51 / 159,41 / 145,64 / 235,60 | -36,61 % |
| Release natif, continu | 171,27 / 231,02 / 218,90 / 327,10 | 115,13 / 132,23 / 128,22 / 170,62 | -41,42 % |
| Debug interprété, tranches | 821,99 / 869,55 / 862,82 / 908,58 | 860,63 / 919,79 / 912,33 / 1041,46 | +5,74 % |
| Debug natif, tranches | 575,70 / 627,24 / 625,21 / 703,38 | 283,42 / 325,76 / 320,37 / 389,24 | -48,76 % |
| Debug natif, continu | 569,53 / 603,70 / 587,04 / 664,01 | 249,80 / 294,09 / 294,14 / 348,84 | -49,89 % |

En Debug interprété, une propriété de retour par référence ajoutait 33,64 % à la médiane initiale, puis l’accès direct seul 13,69 %. L’écriture directe du dernier octet lu ramène ce surcoût à 5,74 %. Cette régression locale reste visible. En Release, le natif en tranches reste plus lent que l’interpréteur sur les ports, même après suppression des copies.

Sur SF‑7000, les 120 trames avec commandes sont identiques au témoin `WindowBase` dans les deux moteurs, CPU, entrées, vidéo et son inclus. Dans le parcours à chaud sur 16 384 trames, les quatre groupes retrouvent chacun leurs PC, leur image, leur empreinte CPU, le nombre d’instructions, d’appels au moteur et d’accès au bus. Les 42 552 810 accès de départ sont tous présents.

Après retrait des sondes, sur les mêmes durées de 10 et 30 secondes en Release x64, `Registers`, Chips `F326C849166E`, donne 140 829 trames à 4 694,245 FPS en interpréteur (+0,19 %) et 76 001 à 2 533,337 FPS en dynarec (+12,51 %). L’écart passe de 0,231 à 0,182 ms par trame. Un passage par version, en attente clavier. Le gain local du service est mesuré, la variation sur un jeu actif reste à distinguer du bruit.

#### Six cartes Z80 en jeu, sélection par la configuration

Dans chaque banc `<machine>.Fps.Reference.cs`, `RML_Z80_COMPARE=Registers` distingue ces mesures des anciennes séries FPS. L’option `segaemu_z80_cpu` sélectionne le moteur à la création. Le banc contrôle sa valeur sur la carte avant et après restauration. Les cartouches, les contextes et les premières images et empreintes CPU sont comparés aux témoins historiques. Les deux BIOS Master System et le BIOS Game Gear ont été retrouvés par leur empreinte complète et passés par `RML_Z80_BIOS`. La Game Gear utilise le contexte existant de Lemmings en région NTSC-U.

Sur chaque machine, une trame initiale puis 120 trames contrôlées, droite aux trames 41 à 52, gauche de 71 à 82. Vérification des entrées envoyées, du CPU, de l’image et du PCM à chaque trame. Ensuite 600 trames sans entrée et cinq fenêtres consécutives de 240 trames. Les empreintes de fin de fenêtre incluent l’état sérialisé. Toutes les empreintes sont calculées hors chronométrage. La vidéo et la vidange du son restent actives. Les fenêtres couvrent des scènes successives, la moyenne est le débit global de 1 200 trames. Les allocations sont les octets cumulés sur le thread appelant, y compris les compilations tardives, sans les confondre avec la mémoire retenue.

Release x64, Chips `F326C849166E`, Sega `1D399DEFB8DD`. « Images » compte les images distinctes parmi les 120 de contrôle. Les débits indiquent minimum / moyenne / médiane / maximum en FPS. La dernière colonne donne les allocations supplémentaires du natif par rapport à l’interprété, en Mo décimaux.

| Carte | Jeu | Images | Interpréteur | Dynarec | D/I | Entrées logiques natives | Δ Mo |
|---|---|---:|---|---|---:|---:|---:|
| SG1000 | Safari Hunting | 11 | 3856,49 / 4289,49 / 4185,12 / 4785,75 | 389,56 / 1127,94 / 1940,74 / 2574,97 | 0,26 | 13 654 610 | 270,70 |
| SC3000 | Safari Hunting | 11 | 3464,87 / 3777,58 / 3806,97 / 4340,45 | 502,81 / 1284,73 / 2198,06 / 2561,89 | 0,34 | 13 654 610 | 270,71 |
| MarkIII | Space Harrier | 73 | 2518,12 / 2900,01 / 3104,84 / 3278,10 | 923,32 / 1259,33 / 1516,46 / 1583,58 | 0,43 | 2 231 505 | 364,01 |
| MasterSystem | Space Harrier | 74 | 2327,58 / 2647,87 / 2607,07 / 3162,01 | 828,99 / 1152,02 / 1370,81 / 1591,36 | 0,44 | 3 010 122 | 369,86 |
| MasterSystemII | Space Harrier | 62 | 2958,73 / 3176,73 / 3230,90 / 3260,67 | 617,87 / 1207,36 / 1562,14 / 1701,20 | 0,38 | 3 882 489 | 370,01 |
| GameGear | Lemmings | 77 | 3708,33 / 4205,22 / 4249,12 / 4574,93 | 1103,12 / 1565,43 / 1938,25 / 2298,05 | 0,37 | 2 400 104 | 304,21 |

Pour les six cartes, concordance des témoins de départ, des 720 trames contrôlées et des 30 contrôles de fin de fenêtre entre moteurs. Cette campagne ne garantit aucune identité image par image entre les contrôles de fin de fenêtre. La compilation des chemins nouveaux et le coût de leur réutilisation doivent être séparés. Le rapport D/I reste inférieur à 0,45 sur les six scénarios.

#### Mark III, premier passage et réemploi des blocs

`MarkIII.Asrta63.Windows.Release`, mêmes références que `Registers`. Le banc sauvegarde le point après les 600 trames de chauffe, mesure 1 200 trames, restaure ce point sur la même instance, contrôle l’identité de l’état puis répète les fenêtres. Les contrôles coïncident avec ceux de la campagne précédente.

| Moteur et passage | FPS moyens | Compilations par fenêtre | Entrées natives | Accès via services | Mo alloués |
|---|---:|---|---:|---:|---:|
| Interprété, premier | 2 213,79 | 0 | 0 | 0 | 240,356 |
| Interprété, rejeu | 3 380,28 | 0 | 0 | 0 | 240,361 |
| Natif, premier | 1 243,80 | 16 / 35 / 7 / 0 / 5 | 2 231 505 | 671 506 | 604,577 |
| Natif, rejeu | 1 996,07 | 0 | 2 231 505 | 671 506 | 245,296 |

346 blocs en fin des deux passages natifs, aucun retrait. La différence de 359,282 Mo entre passages natifs représente environ 5,70 Mo par compilation supplémentaire. C’est une différence agrégée, les compteurs ne distinguent pas les allocations du traducteur, de l’optimiseur et du générateur de code. Le débit interprété change également avec le rejeu. En réemploi, le natif prend encore 0,205 ms de plus par trame. Les compteurs de services sont spécifiques au natif, le zéro de l’interpréteur ne mesure pas ses interactions avec la carte.

#### Compilation x64, répartition de la mémoire allouée

Sur la même scène de Mark III, les 63 dernières installations sont les 63 compilations des cinq fenêtres. Il n’y en a aucune au rejeu. Les compteurs de `GC.GetAllocatedBytesForCurrentThread` entourent les étapes de `Dynarec.Native.Translation.cs`, `Dynarec.X64.Compiler.cs` et `Dynarec.Optimizer.cs`. Même trace de contrôle, mêmes fins de fenêtre, accès, compilations et compteurs d’entrées que sans instrumentation. Les sondes ont été retirées. Comme pour le premier niveau de traduction de Ryubing et la spécialisation des boucles de beebjit en 2.3, distinguer la construction d’une région de son usage dans une boucle.

| Étape | Mo pour 63 compilations |
|---|---:|
| Construction de la région par le traducteur | 43,852 |
| Empreinte et accès au cache avant compilation | 0,028 |
| Graphe initial et vérification des valeurs | 4,254 |
| Propagation de l’état et des expressions | 51,972 |
| Calcul des constantes, reconstruction et élimination des chemins inaccessibles | 37,856 |
| Valeurs mortes, prédicats, graphe et vérification | 127,702 |
| Déplacement des expressions de sortie et vérification | 9,721 |
| Services et budget | 18,353 |
| Allocation de registres et préservation autour des appels | 31,055 |
| Émission x64 | 30,510 |
| Publication et installation | 3,753 |
| **Ensemble** | **359,054** |

11 859 blocs de représentation intermédiaire et 99 004 valeurs à l’entrée. Le groupe de passes d’optimisation cumule 64,48 % des allocations. Cela explique la quasi-totalité de l’écart d’allocations observé entre premier passage et rejeu. Le temps par étape et le débit à chaud ne se déduisent pas de ces pourcentages.

#### Sorties partagées des régions Z80

Le décodeur construisait le calcul complet de la prochaine adresse, du préfixe et de la phase pour chaque branche de contrôle. Dans `Z80.Compilation.Builder.cs`, `Z80.Compilation.Compiler.cs` et `Z80.Compilation.Instructions.cs`, une région émet ce calcul à la sortie, avec au plus une destination dynamique pour l’arrêt et une pour la poursuite. Les liens directs, les reprises avant et après un effet de bus et la lecture effective de l’opcode demeurent distincts. Révision du traducteur 7. Le nouveau contrôle remplace `LD IX,0040h` par `LD IX,(0040h)` au second tour. Il vérifie la valeur lue, le PC et le contexte face à l’interprétation. Les 13 contrôles ciblés passent avant et après en Debug et en Release.

Boucle de ports, 65 536 tours, mêmes règles que pour les registres. Minimum / moyenne / médiane / maximum en ns par tour. La compilation par niveaux crée une forte dispersion sur ces séries courtes en Release. Les trois premières lignes utilisent `DOTNET_TieredCompilation=0` exclusivement dans le processus de mesure locale.

| Configuration | Sorties distinctes | Sorties partagées | Δ médiane |
|---|---:|---:|---:|
| Release interprété, tranches | 46,44 / 56,18 / 55,04 / 81,85 | 46,52 / 59,57 / 53,86 / 105,15 | -2,15 % |
| Release natif, tranches | 118,17 / 134,28 / 127,73 / 185,48 | 100,82 / 119,50 / 112,75 / 154,67 | -11,73 % |
| Release natif, continu | 106,75 / 131,30 / 134,87 / 149,96 | 93,02 / 132,18 / 108,38 / 199,04 | -19,64 % |
| Debug interprété, tranches | 866,19 / 952,90 / 945,01 / 1069,45 | 796,13 / 875,10 / 856,96 / 1043,49 | -9,32 % |
| Debug natif, tranches | 298,22 / 358,60 / 346,43 / 430,39 | 289,57 / 343,62 / 334,03 / 472,53 | -3,58 % |
| Debug natif, continu | 262,13 / 298,87 / 290,42 / 371,08 | 266,20 / 296,65 / 296,21 / 318,51 | +1,99 % |

Mark III, même Space Harrier et mêmes fenêtres. L’application de test utilise les options de compilation normales. État de départ, 120 trames contrôlées et cinq états de chaque passage et du rejeu identiques entre `Windows` et `Exits`. Le nombre de compilations (63 puis zéro), les 671 506 accès et les 2 231 505 entrées natives par passage sont inchangés.

| Moteur | Passage | FPS avant | FPS après | Δ débit | Mo avant / après |
|---|---|---:|---:|---:|---:|
| Release interprété | Premier | 2213,79 | 2699,02 | +21,92 % | 240,356 / 240,346 |
| Release interprété | Rejeu | 3380,28 | 3556,09 | +5,20 % | 240,361 / 240,376 |
| Release natif | Premier | 1243,80 | 1329,94 | +6,93 % | 604,577 / 474,618 |
| Release natif | Rejeu | 1996,07 | 2136,93 | +7,06 % | 245,296 / 245,328 |
| Debug interprété | Premier | 379,10 | 379,23 | +0,03 % | 280,877 / 280,882 |
| Debug interprété | Rejeu | 385,87 | 379,12 | -1,75 % | 280,885 / 280,906 |
| Debug natif | Premier | 424,15 | 446,33 | +5,23 % | 645,581 / 515,919 |
| Debug natif | Rejeu | 544,67 | 534,31 | -1,90 % | 286,534 / 286,530 |

La différence d’allocations entre premier passage et rejeu tombe de 359,28 à 229,29 Mo en Release (−36,18 %) et de 359,05 à 229,39 Mo en Debug. C’est le motif de conservation. Le témoin interprété varie de +21,92 % sur le premier passage Release. Au rejeu Debug les deux débits baissent, de 1,75 % et 1,90 %. Ces passages isolés ne prouvent pas de gain global.

#### Dynarec commun, coût des copies lors de la compilation

Dans `Dynarec.Region.Builder.cs`, les constructeurs de blocs et de régions prennent leur copie depuis la liste active. `Dynarec.State.Forwarding.cs` compacte sa copie privée et partage les blocs vides sans condition. `Dynarec.Optimizer.cs`, `Dynarec.Dead.Values.cs`, `Dynarec.Exit.Expressions.cs` et `Dynarec.Reachability.cs` réemploient les blocs immuables intacts. Le décompte des utilisations détermine quelles valeurs pures supprimer. Les entrées secondaires restent accessibles et chaque fusion tient compte des branches supprimées. `Dynarec.Boolean.Predicates.cs` utilise une tranche du bloc source par segment et ajoute, si nécessaire, une comparaison. Les tests de `Dynarec.Region.Rewrite.Tests.cs` vérifient les deux sorties successives, la fusion avec un prédécesseur retiré, le partage et l’immutabilité.

x64, `DOTNET_TieredCompilation=0`, création et optimisation d’une région par itération. Un bloc charge deux champs, calcule une constante et une addition utile, stocke le résultat et laisse une addition inutilisée. La variante avec sortie teste deux comparaisons réunies par OU et prévoit une valeur supplémentaire à restaurer. Trois séries de chauffe et neuf séries mesurées de 1 024, 24, 64 et 12 itérations selon la ligne. Les durées en µs indiquent minimum / moyenne / médiane / maximum. Les quatre allocations médianes en ko décimaux indiquent le départ, les listes, le réemploi des blocs puis les segments de prédicats. Même empreinte avant et après chaque étape sur les quatre graphes, valeurs, fusions, instructions, fins de bloc et liaisons de sortie. Au dernier passage, 89 contrôles sur 89 en Release et autant en Debug, dont les quatre graphes.

| Blocs | µs avant | µs après | Δ médiane | ko par étape | Δ ko |
|---|---|---|---:|---|---:|
| Release · 1 simple | 5,38 / 6,71 / 5,92 / 10,88 | 4,73 / 6,04 / 5,55 / 9,15 | -6,31 % | 17,1 / 15,3 / 14,4 / 14,4 | -15,46 % |
| Release · 96 simples | 223,72 / 287,72 / 263,11 / 515,89 | 209,18 / 273,01 / 280,05 / 408,45 | +6,44 % | 997,4 / 839,2 / 643,9 / 643,9 | -35,44 % |
| Release · 16 avec sorties | 131,92 / 170,34 / 147,86 / 231,29 | 103,87 / 159,94 / 146,71 / 230,24 | -0,77 % | 574,0 / 532,0 / 348,6 / 299,6 | -47,80 % |
| Release · 96 avec sorties | 792,42 / 1403,52 / 1375,19 / 2331,58 | 709,61 / 1246,28 / 1102,05 / 2208,17 | -19,86 % | 3383,9 / 3132,4 / 2009,6 / 1710,1 | -49,46 % |
| Debug · 1 simple | 25,69 / 28,87 / 28,90 / 31,69 | 23,97 / 27,01 / 27,68 / 28,89 | -4,20 % | 17,1 / 15,3 / 14,4 / 14,4 | -15,46 % |
| Debug · 96 simples | 1281,58 / 1440,80 / 1429,85 / 1589,56 | 1288,70 / 1391,48 / 1384,57 / 1606,28 | -3,17 % | 997,4 / 839,2 / 643,9 / 643,9 | -35,44 % |
| Debug · 16 avec sorties | 686,66 / 734,30 / 703,04 / 816,10 | 691,45 / 732,08 / 733,05 / 760,65 | +4,27 % | 574,0 / 532,0 / 348,6 / 299,6 | -47,80 % |
| Debug · 96 avec sorties | 4040,33 / 4827,74 / 5087,48 / 5532,32 | 3747,87 / 4413,59 / 4456,55 / 5370,14 | -12,40 % | 3383,9 / 3132,4 / 2009,6 / 1710,1 | -49,46 % |

Mark III, même protocole Space Harrier que ci-dessus, paramètres JIT du banc normal, `Exits` puis `Regions`. Les 120 trames contrôlées et les états de fin des cinq fenêtres coïncident au premier passage et au rejeu. Même nombre d’entrées et d’accès, 63 compilations puis zéro.

| Parcours | FPS avant / après | Δ FPS | Mo avant / après | Δ Mo |
|---|---:|---:|---:|---:|
| Release interprété · premier | 2699,02 / 2609,67 | -3,31 % | 240,346 / 240,363 | +0,01 % |
| Release interprété · rejeu | 3556,09 / 3316,97 | -6,72 % | 240,376 / 240,352 | -0,01 % |
| Release natif · premier | 1329,94 / 1687,48 | +26,88 % | 474,618 / 373,161 | -21,38 % |
| Release natif · rejeu | 2136,93 / 2296,70 | +7,48 % | 245,328 / 245,325 | ≈ 0 % |
| Debug interprété · premier | 379,23 / 359,72 | -5,14 % | 280,882 / 280,886 | ≈ 0 % |
| Debug interprété · rejeu | 379,12 / 391,07 | +3,15 % | 280,906 / 280,900 | ≈ 0 % |
| Debug natif · premier | 446,33 / 462,80 | +3,69 % | 515,919 / 414,397 | -19,68 % |
| Debug natif · rejeu | 534,31 / 567,68 | +6,25 % | 286,530 / 286,520 | ≈ 0 % |

Pour les cinq autres machines, comparaison de `Registers` avec `Regions`, bibliothèque Chips `351DD9644E0B` en Release. Ces écarts incluent le changement des sorties Z80. Les deux moteurs retrouvent les contrôles historiques de début de scène, les 120 trames du témoin et les cinq états, images et CPU. Le compte des entrées natives reste identique par fenêtre.

| Carte | Interprété avant / après, FPS | Natif avant / après, FPS | Δ natif | Natif avant / après, Mo | Δ Mo |
|---|---:|---:|---:|---:|---:|
| SG1000 | 4289,49 / 4375,40 | 1127,94 / 1123,31 | -0,41 % | 511,797 / 338,063 | -33,95 % |
| SC3000 | 3777,58 / 3242,66 | 1284,73 / 1242,60 | -3,28 % | 511,792 / 338,098 | -33,94 % |
| MasterSystem | 2647,87 / 2479,27 | 1152,02 / 1375,56 | +19,40 % | 610,946 / 375,763 | -38,50 % |
| MasterSystemII | 3176,73 / 2779,63 | 1207,36 / 1566,59 | +29,75 % | 611,104 / 375,930 | -38,48 % |
| GameGear | 4205,22 / 4378,91 | 1565,43 / 1741,04 | +11,22 % | 419,246 / 226,929 | -45,87 % |

Sur Mark III, le surplus d’allocations du premier passage par rapport au rejeu passe de 229,29 à 127,84 Mo en Release et de 229,39 à 127,88 Mo en Debug. Les allocations de compilation diminuent dans chaque cas. La médiane de durée augmente pour 96 blocs simples en Release et 16 avec sorties en Debug. Les plages se chevauchent. Les passages uniques sur SG1000 et SC3000 baissent aussi en FPS. Les compteurs de code et le contrôle de l’interpréteur ne permettent pas d’attribuer chaque variation de débit à cette passe. En Release, les six cartes gardent un coût important dans l’exécution des blocs déjà compilés.

#### Famille 68000, contrôle du moteur réellement sélectionné

Release x64, base `40bec9730f` modifiée, Chips `ADAC35E8047A`, Sega `1D399DEFB8DD` puis `3C34CC53C275` à partir de Pico. Résultats `<machine>.Asrta63.Bus.Release.<moteur>.json` sous `artifacts/Tests_Machines/Sega/<machine>/Results`, série `BusR7` pour MegaDrive. Le banc fixe les options des unités présentes avant l’initialisation. Il vérifie le moteur après restauration, les empreintes des fichiers, le retour à l’état sauvegardé et la première image avec son CPU. Les scènes sont Sonic, Comix Zone, Sonic Gameworld et Final Fight CD sur chacune des deux révisions.

- Sur Sonic, la traduction échouait avant exécution. Le chemin des registres fixes en mémoire prenait une valeur IR absente comme index. Dans `M68000.Compilation.Builder.cs`, l’adresse fixe provient maintenant du numéro de registre. Révision 7. Le rejet concernait 207 des 1 701 groupes avec fenêtre de registres. Après correction, les 1 701 groupes passent dans les deux modes en Debug et Release. Douze contrôles réussis dans chaque configuration, dont RTS et MOVEM avec ordre des lectures. Aucun débit antérieur comparable sur ce parcours.
- Pico charge l’état d’origine de 388 149 octets et le format compact de 180 789 octets. `Sound.Unit.Output.Context.cs` vérifie le nombre de mots avant restauration. `Pico.Board.State.cs` utilise la taille validée pour retrouver les données suivantes. Les 51 840 mots optionnels sont conservés sans activer de FM. Quatre relectures alternées identiques octet par octet. Cinq tailles illégales et une troncature refusées sans mutation.
- Les deux témoins Final Fight de `36107b1f9` précèdent l’en-tête RFPC de 16 octets. En mode de comparaison, le banc vérifie l’empreinte originale et insère en mémoire l’en-tête que produit le RF5C164 de la carte. La phase est nulle à cette frontière de trame, après `Rf5c164.Update`. Le reste des octets est repris tel quel. Le résultat identifie aussi l’état effectivement chargé. Aucun changement de fichier de référence ou de validation du lecteur Mega‑CD.

Les deux moteurs retrouvent les mêmes empreintes CPU, vidéo, état et PCM sur chacune des 120 trames contrôlées par carte. Puis 120 trames supplémentaires et cinq fenêtres de 60 trames, rejouées au même point avec le cache conservé. Les contrôles de fin de chaque fenêtre concordent pour le CPU, l’image et l’état. Le PCM des fenêtres chronométrées est consommé sans calcul de son empreinte. Débits en FPS, minimum / moyenne globale / médiane / maximum. Écart du dynarec par rapport à l’interpréteur. Les compteurs de compilations suivent le 68000 principal, le secondaire et le Z80. Les allocations sont cumulées sur le thread appelant, en Mo.

| Carte et passage | Interpréteur | Dynarec | Écart | Compilations | Mo I / D |
|---|---|---|---:|---|---:|
| MegaDrive · premier | 311,70 / 445,19 / 511,13 / 660,34 | 467,11 / 475,54 / 471,97 / 486,72 | 6,82 % | 4 / — / 0 | 87,63 / 88,50 |
| MegaDrive · rejeu | 680,43 / 723,87 / 711,66 / 791,43 | 491,82 / 503,39 / 506,16 / 515,40 | -30,46 % | 0 / — / 0 | 87,63 / 87,63 |
| MegaDriveII · premier | 594,74 / 689,37 / 698,87 / 747,50 | 284,08 / 380,75 / 418,79 / 459,93 | -44,77 % | 45 / — / 13 | 87,64 / 113,78 |
| MegaDriveII · rejeu | 626,34 / 699,06 / 746,74 / 760,23 | 459,59 / 477,19 / 471,05 / 504,11 | -31,74 % | 0 / — / 0 | 87,64 / 87,64 |
| Pico · premier | 287,59 / 419,40 / 462,88 / 683,56 | 624,82 / 808,40 / 826,42 / 1002,03 | 92,75 % | 37 / — / — | 70,08 / 77,35 |
| Pico · rejeu | 463,23 / 775,09 / 1230,05 / 1491,78 | 882,05 / 933,92 / 947,96 / 988,65 | 20,49 % | 0 / — / — | 70,08 / 70,10 |
| MegaCd · premier | 261,04 / 299,85 / 279,61 / 430,91 | 117,09 / 126,01 / 129,74 / 133,72 | -57,97 % | 10 / 1 / 0 | 87,80 / 237,97 |
| MegaCd · rejeu | 433,50 / 463,65 / 466,50 / 494,32 | 101,18 / 119,91 / 123,77 / 132,72 | -74,14 % | 0 / 0 / 0 | 87,80 / 235,73 |
| MegaCdII · premier | 336,51 / 361,51 / 370,59 / 384,53 | 110,29 / 120,26 / 120,92 / 126,50 | -66,73 % | 10 / 1 / 0 | 87,80 / 237,96 |
| MegaCdII · rejeu | 433,43 / 485,60 / 491,08 / 518,49 | 117,77 / 121,38 / 121,07 / 124,88 | -75,00 % | 0 / 0 / 0 | 87,80 / 235,72 |

Sans nouvelle compilation, Sonic totalise 4 184 238 entrées du 68000 et 893 952 du Z80. Final Fight sur Mega‑CD I en totalise 3 628 183, 5 546 657 et 756 794 sur les trois processeurs. Aucun repli du 68000 relevé. La différence de 147,94 Mo au rejeu sur cette carte subsiste sans compilation. Le débit de l’interpréteur sur Pico varie fortement et le classement par médiane est l’inverse du classement par moyenne. Un seul passage ne démontre aucun avantage reproductible sur cette carte.

#### 68000, fin d’instruction et prélecture en code natif

Dans `M68000.Compilation.Advance.cs`, le code enchaîné lit le mot en mémoire, sélectionne le groupe et impute ses cycles tant que les conditions de l’accès direct tiennent. Le budget, les échéances, l’arrêt demandé par le bus, le rafraîchissement et la file de prélecture restent observables. Les opérandes d’horloge variables et les accès surveillés passent par le traitement complet. La table de décodage décrit les 65 536 mots. Elle ne contient aucune adresse invitée supposée immuable. Révision du traducteur 8. Repères de conception dans les références du §2, boucle de `c68kexec.c` de Yabause, optimisation des accès de `jit_optimizer.c` de beebjit et table du traducteur de Ryubing.

Boucle de sept MOVEQ et un BRA court sur un bus versionné, 65 536 instructions par mesure, x64, compilation par niveaux désactivée. Quatre passages de chauffe par processus puis neuf mesures, ordre A/B/B/A. Minimum, moyenne, médiane et maximum en ns par instruction. Avant, 65 536 lectures par callback sans prélecture et 73 728 avec. Une première version laissait 16 384 rappels pour le remplissage. Après correction il en reste respectivement un et deux par tranche. Zéro octet alloué par le dynarec pendant ces mesures. Contextes binaires identiques à chaque échéance.

| Configuration | Prélecture | I avant | D avant | I après | D après | Variation médiane D |
|---|---|---|---|---|---|---:|
| Release | oui | 13,70 / 16,62 / 14,07 / 29,19 | 28,70 / 35,87 / 31,02 / 63,29 | 14,10 / 19,70 / 17,47 / 33,48 | 9,51 / 12,81 / 11,53 / 25,18 | -62,84 % |
| Release | non | 13,27 / 15,72 / 13,77 / 30,82 | 26,56 / 32,04 / 30,23 / 48,94 | 13,76 / 15,60 / 14,22 / 24,76 | 12,17 / 14,34 / 12,52 / 23,38 | -58,59 % |
| Debug | oui | 198,33 / 236,53 / 227,63 / 414,80 | 235,09 / 261,19 / 259,80 / 338,09 | 215,32 / 250,83 / 250,46 / 296,45 | 10,04 / 12,64 / 11,58 / 20,88 | -95,54 % |
| Debug | non | 156,88 / 182,05 / 179,64 / 229,07 | 189,81 / 217,40 / 213,63 / 254,49 | 180,57 / 204,91 / 201,92 / 246,28 | 15,46 / 17,47 / 15,96 / 23,64 | -92,53 % |

La première série montre aussi une hausse du coût de l’interpréteur. La demande d’arrêt est partagée avec le code natif. Dans `Cpu68000.cs`, sa référence est désormais prise à l’entrée de la tranche, avec lecture volatile à chaque instruction. Nouvelle alternance sur 262 144 instructions par mesure. Le bénéfice concerne surtout Debug. La dispersion ne permet pas de conclure à un gain systématique en Release. Les 15 contrôles permanents et les deux boucles réussissent en Debug et Release, y compris arrêt, rafraîchissement, code modifié, changement de banque pendant une recharge et IRQ.

| Configuration | Prélecture | I avant | D avant | I après | D après | Variation médiane I |
|---|---|---|---|---|---|---:|
| Release | oui | 14,35 / 18,94 / 15,60 / 36,08 | 9,57 / 10,67 / 9,78 / 16,90 | 14,39 / 17,66 / 15,52 / 35,40 | 9,67 / 11,48 / 10,62 / 23,98 | -0,51 % |
| Release | non | 14,05 / 17,28 / 15,87 / 23,18 | 12,27 / 16,71 / 16,26 / 23,99 | 14,06 / 17,35 / 14,73 / 32,54 | 11,83 / 16,07 / 15,41 / 23,54 | -7,21 % |
| Debug | oui | 236,57 / 253,85 / 250,96 / 292,47 | 9,67 / 10,77 / 10,11 / 15,18 | 208,60 / 235,94 / 234,15 / 271,87 | 9,85 / 11,16 / 10,10 / 17,61 | -6,70 % |
| Debug | non | 182,76 / 213,83 / 215,60 / 248,39 | 15,29 / 17,13 / 16,35 / 25,93 | 170,79 / 190,05 / 185,95 / 226,67 | 15,37 / 18,01 / 17,01 / 29,25 | -13,76 % |

Passage machine `Advance` antérieur à la prise de référence par tranche, Chips `ACBC2B341D2C`, Sega `3C34CC53C275`, Release x64. Même protocole et mêmes témoins que `Bus` ci-dessus. Pour Final Fight CD, les deux fichiers `Input.Mcd{I,II}.FinalFight.Reference.json` demandent 100 % (×1). Saut d’image désactivé. Les 120 trames contrôlées et les fins de fenêtre concordent sur les cinq cartes, y compris avec la série antérieure. FPS minimum / global / médian / maximum et évolution du débit global par moteur.

| Carte et passage | Interpréteur | Écart I | Dynarec | Écart D | Mo I / D |
|---|---|---:|---|---:|---:|
| MegaDrive · premier | 398,92 / 505,00 / 552,20 / 702,82 | 13,44 % | 540,76 / 553,86 / 554,21 / 574,17 | 16,47 % | 87,63 / 89,07 |
| MegaDrive · rejeu | 671,39 / 723,23 / 722,87 / 797,85 | -0,09 % | 549,91 / 578,00 / 575,61 / 606,44 | 14,82 % | 87,63 / 87,63 |
| MegaDriveII · premier | 502,99 / 590,82 / 610,58 / 651,06 | -14,29 % | 219,25 / 344,89 / 434,84 / 499,38 | -9,42 % | 87,64 / 120,02 |
| MegaDriveII · rejeu | 589,54 / 633,26 / 595,47 / 754,75 | -9,41 % | 480,17 / 501,53 / 491,64 / 542,45 | 5,10 % | 87,65 / 87,64 |
| Pico · premier | 319,07 / 715,51 / 1023,98 / 1300,15 | 70,60 % | 471,83 / 927,49 / 1186,93 / 1375,29 | 14,73 % | 70,08 / 82,57 |
| Pico · rejeu | 978,64 / 1221,72 / 1261,94 / 1450,68 | 57,62 % | 1150,19 / 1243,80 / 1240,38 / 1366,14 | 33,18 % | 70,08 / 70,10 |
| MegaCd · premier | 288,72 / 392,23 / 456,79 / 485,17 | 30,81 % | 126,73 / 133,21 / 135,13 / 135,61 | 5,71 % | 87,80 / 239,42 |
| MegaCd · rejeu | 450,66 / 496,27 / 503,53 / 522,47 | 7,03 % | 125,74 / 130,59 / 130,96 / 134,66 | 8,90 % | 87,80 / 235,72 |
| MegaCdII · premier | 455,40 / 469,85 / 464,59 / 486,80 | 29,97 % | 132,00 / 135,23 / 134,84 / 137,86 | 12,45 % | 87,79 / 239,41 |
| MegaCdII · rejeu | 444,80 / 516,51 / 531,77 / 546,79 | 6,37 % | 130,92 / 133,31 / 132,72 / 136,93 | 9,83 % | 87,80 / 235,73 |

Sur Comix Zone, le premier passage baisse dans les deux modes. Les compilations tardives consomment 6,24 Mo de plus en dynarec. Au rejeu, la tendance s’inverse pour le dynarec. La variation de l’interpréteur et la dispersion imposent de séparer cette observation du gain local. Sur Pico, la médiane de l’interpréteur reste supérieure. Sur Mega‑CD, aucune nouvelle compilation au rejeu et pourtant 147,92 Mo supplémentaires sur 300 trames.

#### Mega‑CD, changement de banque des deux 68000

Sur Final Fight CD à ×1, les compteurs temporaires de la version `Advance` isolent au rejeu 2,272 s pour 300 trames sur Mega‑CD I. Le tableau donne des temps inclusifs. La somme du temps natif et du temps de projection est comprise dans le temps de tranche. Les empreintes de contrôle sont inchangées.

| 68000 | Tranches | Durée des tranches | Dans Run | Changements de version | Lecture / écriture / code remappés | Temps de projection | Octets de projection |
|---|---:|---:|---:|---:|---:|---:|---:|
| Principal | 95 694 | 573,79 ms | 311,07 ms | 2 471 | 1 200 / 1 200 / 1 200 | 248,20 ms | 16 935 832 |
| Secondaire | 93 622 | 1 416,66 ms | 340,50 ms | 1 965 | 19 200 / 19 200 / 1 200 | 1 060,51 ms | 130 988 696 |

Le bus fournit des banques de 64 Kio. Chaque modification reconstruisait jusqu’à 64 pages de 1 Kio par vue et conservait aussi un second propriétaire du pointeur. Le principe d’une entrée par banque se retrouve dans Yabause, `yabause/src/c68k/c68k.h:66–71` et `c68k.c:217–224`. RML garde ses propres contrats de bus. Révision 9 du traducteur. Les trois vues sont indépendantes dans `M68000.Dynarec.Memory.Windows.cs`. La mémoire commune du dynarec garde la référence et la libère au retrait. Quand une banque n’est que partiellement accessible en écriture, le bus vérifie la destination de chaque mot. Les changements de données seuls ne rescannent plus le code et réciproquement.

Alternance A/B/B/A, compilation par niveaux désactivée, 4 séries de chauffe et 9 séries de 512 permutations par passage. Chaque permutation comprend un MOVE.L en écriture et un en lecture. Contrôle du registre lu et des deux mémoires. Durées en ns par permutation, minimum / moyenne / médiane / maximum. Allocations médianes en octets. Les 16 cas de `M68000.Dynarec.Cache.Tests.cs` et la mesure passent dans les deux configurations. Le contrôle ajouté couvre une écriture partiellement protégée, le retrait du mapping, la commutation de la RAM sans changement du code et un long à cheval sur deux banques.

| Configuration | Avant | Octets | Après | Octets | Écart médian |
|---|---|---:|---|---:|---:|
| Release | 107315,20 / 125480,32 / 122682,10 / 147059,80 | 10944 | 4429,90 / 5975,66 / 4852,15 / 11132,20 | 168 | -96,04 % |
| Debug | 241281,80 / 269175,11 / 268793,75 / 296230,90 | 12992 | 18388,50 / 22832,69 / 21320,10 / 29857,40 | 200 | -92,07 % |

Sur les cinq cartes, `Banked` (Chips `6EDB56FD7248`, Sega `3C34CC53C275`, base `40bec9730f` modifiée), Release x64. Même protocole que `Advance`, sans la sonde, avec la référence d’arrêt prise par tranche en interpréteur. La série mesure les deux moteurs, en FPS minimum / global / médian / maximum. Les colonnes d’écart comparent le débit global de chaque moteur à sa propre référence `Advance`.

| Carte et passage | Interpréteur | Écart I | Dynarec | Écart D | Mo I / D |
|---|---|---:|---|---:|---:|
| MegaDrive · premier | 228,75 / 430,80 / 466,56 / 762,59 | -14,69 % | 513,84 / 530,48 / 522,42 / 564,14 | -4,22 % | 87,63 / 89,07 |
| MegaDrive · rejeu | 722,43 / 775,72 / 792,01 / 831,81 | 7,26 % | 551,99 / 576,66 / 572,74 / 609,64 | -0,23 % | 87,63 / 87,63 |
| MegaDriveII · premier | 512,41 / 597,91 / 618,78 / 704,33 | 1,20 % | 322,63 / 446,67 / 491,54 / 534,76 | 29,51 % | 87,64 / 119,99 |
| MegaDriveII · rejeu | 646,98 / 691,54 / 680,60 / 796,90 | 9,20 % | 427,99 / 491,67 / 500,82 / 540,09 | -1,97 % | 87,63 / 87,64 |
| Pico · premier | 280,30 / 401,47 / 437,35 / 644,51 | -43,89 % | 467,86 / 948,83 / 1290,68 / 1388,59 | 2,30 % | 70,07 / 82,50 |
| Pico · rejeu | 520,88 / 1041,84 / 1306,45 / 1539,19 | -14,72 % | 1126,26 / 1269,69 / 1256,69 / 1397,79 | 2,08 % | 70,08 / 70,09 |
| MegaCd · premier | 282,24 / 313,54 / 298,90 / 371,82 | -20,06 % | 248,74 / 265,08 / 268,41 / 280,40 | 98,99 % | 87,80 / 93,80 |
| MegaCd · rejeu | 404,19 / 465,04 / 476,45 / 521,38 | -6,29 % | 294,46 / 302,15 / 300,69 / 316,70 | 131,37 % | 87,80 / 90,05 |
| MegaCdII · premier | 254,83 / 357,11 / 384,77 / 449,02 | -24,00 % | 247,23 / 262,81 / 259,32 / 282,67 | 94,34 % | 87,80 / 93,82 |
| MegaCdII · rejeu | 413,30 / 496,40 / 517,60 / 558,80 | -3,89 % | 283,82 / 296,33 / 297,37 / 307,29 | 122,28 % | 87,80 / 90,05 |

Tous les contrôles de la série précédente concordent, y compris au rejeu sans compilation. En dynarec, les deux cartes CD dépassent le double du débit à chaud. Le surplus d’allocations du modèle I baisse de 147,92 à 2,25 Mo. L’interpréteur est encore plus rapide. Sur Sonic et Comix Zone les moyennes natives au rejeu baissent de 0,23 et 1,97 %, les plages se recoupent, et la médiane de Comix Zone monte. L’effet est propre aux changements de banque fréquents. Sur Pico, la médiane de l’interpréteur reste supérieure et le premier passage de cet interpréteur varie de −43,89 %. Le travail de projection ne s’exécute pas en interpréteur. La durée du premier passage ne permet pas de lui attribuer cette variation.

#### 68000, appels au code géré pendant une instruction

La sonde temporaire placée sur les services de chaque CPU a compté 10 652 539 appels sur 9 174 840 instructions à chaud (Final Fight CD, Mega‑CD I, ×1, 300 trames, même état que `Banked`). Les compteurs de la version de mesure `A6C9A2D9B6E6` sont retirés. Une lecture conditionnelle peut consulter la condition et s’arrêter sans lire le bus. Le nombre d’appels n’est donc pas le nombre de lectures physiques.

| Processeur | Total | Extension 16 bits | Extension 32 bits | Extension conditionnelle | Ajustement des cycles | Écritures de mots par service |
|---|---:|---:|---:|---:|---:|---:|
| Principal | 4 099 832 | 2 086 952 | 61 750 | 362 122 | 1 001 486 | 24 053 |
| Secondaire | 6 552 707 | 2 966 081 | 8 044 | 29 368 | 1 351 398 | 2 041 711 |

Les deux corrections suivantes sont mesurées séparément. Yabause `c68kexec.c:215–319` maintient le compteur dans la boucle et lit en accès direct. Kronos, dans Musashi `m68kcpu.h:1002`, traite la prélecture des extensions. La largeur de sa file diffère de celle du modèle RML. Le 68000 de RML garde sa prélecture d’un mot, ses lectures observées et l’ordre de modification du PC. Les accès au-delà de la vue valide passent par le bus.

Même boucle MOVE.W immédiat, MOVE.L immédiat et BNE.W pris, 32 768 tours par mesure, mêmes quatre chauffes et neuf mesures en A/B/B/A, compilation par niveaux désactivée. État de chaque processeur comparé à chaque tranche. Durées en ns par instruction, minimum / moyenne / médiane / maximum. Aucune allocation à chaud.

**Lecture directe des extensions.** Révision 10, `M68000.Compilation.Memory.cs`, `M68000.Compilation.Builder.cs` et `M68000.Compilation.Control.cs`. Sur les banques directes de la boucle, les appels de lecture passent de 98 304 à zéro. 26 contrôles réussis dans chaque construction, dont la permutation entre deux mots, les branches prises ou non et le PC visible.

| Construction | Prélecture | I avant | D avant | I après | D après | Variation médiane D |
|---|---|---|---|---|---|---:|
| Release | oui | 24,17 / 27,95 / 25,72 / 39,30 | 43,85 / 51,10 / 48,59 / 73,22 | 23,58 / 30,26 / 28,01 / 58,95 | 20,43 / 24,17 / 22,38 / 38,65 | -53,95 % |
| Release | non | 19,42 / 25,04 / 20,85 / 40,03 | 41,38 / 47,50 / 44,90 / 73,69 | 19,53 / 22,80 / 19,64 / 36,25 | 20,59 / 23,43 / 20,72 / 32,60 | -53,85 % |
| Debug | oui | 318,17 / 349,22 / 340,76 / 437,51 | 240,75 / 258,31 / 258,39 / 276,57 | 329,10 / 365,67 / 352,69 / 553,50 | 50,66 / 59,75 / 57,77 / 82,19 | -77,64 % |
| Debug | non | 229,32 / 265,27 / 259,74 / 328,18 | 208,46 / 230,56 / 228,93 / 263,47 | 234,37 / 260,49 / 260,78 / 295,67 | 49,01 / 55,36 / 52,53 / 69,75 | -77,05 % |

**Coût variable des instructions.** Révision 11, `M68000.Compilation.Builder.cs`. L’ajustement signé est ajouté en natif au rapport nominal. Le rapport est lu à l’exécution et la conversion complète est conservée dès qu’il change. Les 32 768 appels de facturation disparaissent de la boucle. Les 28 contrôles passent en Debug et Release avec un cas de branche courte et un cas de branche longue de 16 bits à rapport variable sur le même bloc.

| Construction | Prélecture | I avant | D avant | I après | D après | Variation médiane D |
|---|---|---|---|---|---|---:|
| Release | oui | 23,93 / 29,49 / 26,42 / 54,34 | 20,20 / 23,29 / 21,63 / 34,04 | 23,64 / 28,24 / 26,03 / 49,50 | 15,32 / 19,23 / 17,51 / 32,03 | -19,04 % |
| Release | non | 19,42 / 24,65 / 24,14 / 36,28 | 20,57 / 24,37 / 22,64 / 41,07 | 19,39 / 28,24 / 23,43 / 50,88 | 14,07 / 16,12 / 15,65 / 20,00 | -30,88 % |
| Debug | oui | 324,05 / 346,50 / 344,54 / 372,22 | 49,76 / 54,17 / 53,59 / 66,09 | 346,17 / 379,17 / 377,59 / 449,90 | 15,47 / 21,61 / 17,14 / 49,91 | -68,02 % |
| Debug | non | 232,44 / 256,37 / 259,24 / 293,01 | 49,04 / 55,70 / 53,04 / 84,04 | 240,55 / 273,46 / 273,46 / 314,94 | 14,44 / 18,02 / 14,77 / 59,67 | -72,16 % |

Sur Final Fight CD, Release x64, Mega‑CD I à ×1. Même rejeu comparé à `Banked`, puis à `Operands`. Le tableau sépare l’effet de chaque modification sur les deux moteurs, en FPS minimum / global / médian / maximum. Empreintes Chips `8930A3062C24` et `A8F90DDFECB0`, Sega `3C34CC53C275`, base `40bec9730f` modifiée.

| Version | Interpréteur | Écart I | Dynarec | Écart D | Mo I / D |
|---|---|---:|---|---:|---:|
| Operands · premier | 323,29 / 354,12 / 353,50 / 396,33 | 12,94 % | 296,15 / 323,91 / 326,33 / 343,07 | 22,19 % | 87,80 / 94,20 |
| Operands · rejeu | 497,41 / 508,97 / 500,25 / 530,04 | 9,45 % | 332,93 / 362,29 / 366,29 / 399,63 | 19,91 % | 87,80 / 90,06 |
| Clocks · premier | 362,25 / 380,47 / 383,01 / 396,26 | 7,44 % | 349,00 / 365,45 / 369,80 / 386,38 | 12,83 % | 87,80 / 94,27 |
| Clocks · rejeu | 395,95 / 473,25 / 492,95 / 526,25 | -7,02 % | 367,08 / 390,01 / 385,50 / 426,63 | 7,65 % | 87,80 / 90,06 |

Les contrôles des 120 trames, des cinq fenêtres et de leur rejeu concordent. Les deux modifications réduisent le temps local et le temps du rejeu natif. Le débit global après chauffe reste inférieur à celui de l’interpréteur sur cette machine. La sonde a également compté 2 075 831 accès mémoire traités par service dans la banque 0 du secondaire, où la protection des écritures peut couvrir une partie de la banque.

#### 68000, frontière de la RAM protégée

Dans la série `Banked`, une seule partie protégée oblige le 68000 à repasser par le bus pour tous les mots de cette banque de 64 Kio. Sur une banque déclarée sans autres effets, la révision 12 place le seuil de chaque banque dans la vue temporaire du processeur (état natif 5). Seuls les bus qui implémentent `ICpu68000ProtectedMemoryBus` ont cette table de 1 Kio et ce contrôle. Le format sauvegardé ne change pas. Le MCE reste propriétaire de la protection. Les accès sans projection ou après invalidation suivent le bus. Le seuil s’applique à l’octet invité avant permutation et à chacun des mots d’une écriture longue.

Boucle de trois MOVE.W suivis d’un BRA, 32 768 tours par mesure, au premier mot autorisé d’une banque à préfixe de six octets ou à la même adresse sans protection. Le bus de contrôle accepte les deux régimes. Configuration de compilation et alternance identiques à la section précédente. Résultats en ns par instruction, minimum / moyenne / médiane / maximum. 29 contrôles réussis dans les deux configurations, dont le changement du seuil sur un même tableau et la protection d’un seul octet d’un mot.

| Construction | Préfixe actif | I avant | D avant | I après | D après | Variation médiane D |
|---|---|---|---|---|---|---:|
| Release | oui | 16,51 / 22,39 / 17,74 / 34,33 | 32,32 / 38,48 / 36,92 / 54,75 | 16,57 / 24,50 / 19,69 / 52,86 | 13,84 / 16,20 / 15,83 / 23,37 | -57,13 % |
| Release | non | 16,50 / 21,13 / 19,67 / 32,91 | 13,22 / 16,12 / 14,30 / 28,67 | 16,36 / 20,57 / 19,40 / 35,07 | 13,68 / 16,73 / 16,49 / 22,76 | 15,33 % |
| Debug | oui | 194,19 / 228,77 / 216,96 / 307,15 | 115,64 / 143,36 / 143,36 / 206,13 | 199,15 / 219,60 / 221,87 / 242,32 | 14,04 / 17,64 / 16,92 / 26,03 | -88,20 % |
| Debug | non | 199,90 / 222,45 / 226,23 / 237,45 | 13,54 / 15,64 / 15,15 / 23,07 | 197,94 / 224,08 / 224,74 / 253,68 | 13,94 / 14,94 / 14,27 / 23,71 | -5,84 % |

Seconde alternance Release sur les mêmes binaires, après la hausse de 15,33 % sans préfixe.

| Construction | Préfixe actif | I avant | D avant | I après | D après | Variation médiane D |
|---|---|---|---|---|---|---:|
| Release | oui | 16,34 / 19,08 / 16,99 / 26,93 | 32,41 / 38,79 / 35,07 / 53,20 | 16,37 / 20,28 / 16,74 / 34,69 | 13,78 / 15,80 / 14,17 / 24,03 | -59,59 % |
| Release | non | 17,34 / 21,18 / 18,74 / 33,22 | 13,12 / 15,79 / 13,50 / 25,53 | 16,35 / 20,18 / 18,83 / 36,15 | 13,66 / 15,37 / 14,04 / 22,38 | 3,95 % |

Avec préfixe, les 98 304 appels d’écriture disparaissent. Sans préfixe sur un bus capable de le modifier, la médiane augmente encore de 0,54 ns, la moyenne baisse de 0,42 ns. La vérification du seuil explique le travail ajouté sur ce parcours. Les bus dépourvus de cette capacité n’émettent aucune vérification du seuil.

Sous Final Fight CD à ×1, série `Limits` en Release x64 (Chips `156853EEE95B`, Sega `3C34CC53C275`). Les mesures de la première carte sont comparées à `Clocks`. Pour la seconde, la comparaison à `Banked` cumule les opérandes, les cycles et la protection. Les FPS suivent l’ordre minimum / débit global / médiane / maximum. Les écarts portent sur le débit global.

| Carte | Interpréteur | Écart I | Dynarec | Écart D | Mo I / D |
|---|---|---:|---|---:|---:|
| MegaCd · premier | 324,29 / 369,79 / 356,92 / 475,17 | -2,81 % | 334,05 / 354,90 / 356,52 / 366,99 | -2,89 % | 87,80 / 94,26 |
| MegaCd · rejeu | 427,63 / 455,44 / 440,64 / 493,89 | -3,76 % | 382,38 / 391,74 / 386,15 / 410,35 | 0,44 % | 87,80 / 90,05 |
| MegaCdII · premier | 369,62 / 383,07 / 378,05 / 401,05 | 7,27 % | 349,97 / 369,32 / 366,63 / 394,76 | 40,53 % | 87,80 / 94,27 |
| MegaCdII · rejeu | 386,27 / 447,41 / 481,78 / 492,74 | -9,87 % | 342,69 / 381,25 / 374,84 / 434,17 | 28,66 % | 87,80 / 90,07 |

Les contrôles des processeurs, de l’image, du contexte et du PCM sur la séquence de référence concordent. Sur la première carte, +0,44 % à chaud reste dans la dispersion. Le bénéfice démontré de cette révision concerne les écritures à proximité d’une frontière protégée. Les deux cartes restent en retrait sur l’interpréteur à chaud.

#### 68000, sélection des seize registres

Les références Mednafen (`src/hw_cpu/m68k/m68k.h`), Musashi de Kronos (`m68kcpu.h`) et C68k de Yabause (`c68k.h`) organisent les deux séries de huit registres dans l’état du processeur. Le 68000 de SegaEmu possède déjà ces 64 octets en tête de son état. La révision 13 traduit les bits du mot d’instruction ou de l’extension en déplacement aligné dans ce tableau. Elle évite la projection en mémoire invitée et la recherche d’une page par opérande. L’option de diagnostic `UseNativeGuestRegisters = false` permet encore de contrôler le chemin mémoire. Le format du contexte et le PC invité restent inchangés.

Sept ADD.L de registre à registre avec dépendance, puis BRA.S. 32 768 tours par mesure, 262 144 entrées, aucune allocation sur le thread natif pendant les fenêtres. Quatre passages A/B/B/A, compilation par niveaux désactivée, 4 chauffes et 9 mesures par passage. Les 29 cas du cache et deux mesures passent en Debug et Release. Le contrôle ajouté vérifie le mot d’extension D7.W puis A4.L, deux opérandes sur D5, un PC de départ à 0x10000 et le contexte comparé à l’interpréteur. Minimum / moyenne / médiane / maximum en ns par instruction.

| Construction | Prélecture | I avant | D avant | I après | D après | Variation médiane D |
|---|---|---|---|---|---|---:|
| Release | oui | 15,71 / 18,23 / 16,87 / 30,68 | 14,15 / 15,89 / 14,74 / 27,32 | 15,93 / 18,72 / 18,61 / 23,85 | 11,67 / 14,32 / 12,49 / 19,93 | -15,31 % |
| Release | non | 15,09 / 19,23 / 16,52 / 29,84 | 15,64 / 19,40 / 18,50 / 23,60 | 15,08 / 17,80 / 16,97 / 26,68 | 13,03 / 14,06 / 13,72 / 18,50 | -25,82 % |
| Debug | oui | 230,22 / 245,97 / 244,51 / 288,15 | 14,07 / 17,05 / 15,80 / 25,73 | 230,97 / 252,32 / 250,34 / 285,20 | 11,80 / 12,70 / 12,44 / 15,12 | -21,25 % |
| Debug | non | 182,60 / 197,76 / 197,79 / 213,54 | 15,32 / 18,49 / 17,60 / 28,29 | 185,30 / 209,52 / 207,20 / 228,43 | 13,33 / 16,53 / 15,26 / 22,37 | -13,34 % |

Final Fight CD à ×1, `RegisterFile` après `Limits`. Chips `4A2884ED4967`, Sega `3C34CC53C275`, Release x64, mêmes fenêtres et mêmes contrôles.

| Carte | Interpréteur | Écart I | Dynarec | Écart D | Mo I / D |
|---|---|---:|---|---:|---:|
| MegaCd · premier | 273,96 / 423,94 / 486,74 / 525,14 | 14,65 % | 411,02 / 426,82 / 428,22 / 444,15 | 20,27 % | 87,80 / 94,54 |
| MegaCd · rejeu | 466,15 / 511,55 / 519,58 / 540,82 | 12,32 % | 372,90 / 425,45 / 437,87 / 457,16 | 8,60 % | 87,80 / 90,08 |

Sur les 300 trames rejouées, aucune compilation, les mêmes 9 174 840 entrées 68000 et 756 794 entrées Z80. Les empreintes de contrôle concordent. La réduction mesurée sur les accès aux registres justifie leur indexation directe. En jeu, la hausse relative du témoin interprété dépasse celle du natif. Le débit en jeu reste inférieur de 16,83 % sur ce rejeu.

#### BBC Micro Model A, contrôle du 6502 sur Elite

Deux passages de contrôle par moteur reproduisent les mêmes empreintes CPU, vidéo et audio, ainsi que les mêmes nombres de trames et d’instructions natives par fenêtre. Entre moteurs, les images et le PCM concordent aux 125 points contrôlés. L’état sérialisé diffère dès la première trame. Sur les 85 champs suivis depuis la reprise, quatre séries diffèrent. Les registres, le compteur de cycles et les demandes d’interruption en attente concordent.

| Champs | Première trame I / D | Utilisation |
|---|---|---|
| `ClockPhaseAdvanced` | false / true | `StepNmos` exécute directement l’instruction. La boucle native passe par `Clock` et consulte cet indicateur après le cycle. |
| `BranchIrqSample`, `BranchNmiSample` | false / null | L’interpréteur conserve les échantillons du branchement terminé. Le chargement de l’opcode suivant les efface. |
| `NmosPointer` | 2 / 2 | La différence apparaît plus tard. Le premier octet d’opérande initialise le pointeur avant son utilisation pour l’adressage indirect. |

Le premier écart survient entre deux instructions, à 81 709 056 cycles. Les contrôles gardent les quatre champs. La concordance des sorties sur cette scène ne suffit pas à valider la reprise en cours d’instruction.

#### Sept scènes BBC, 6502 et 65C12

Release x64, `40bec9730f` et modifications locales, puces `B7FBCD946D26`, compteurs actifs. Les six scènes Elite partent de leur état enregistré. Aqua Attack sur Compact part du démarrage avec les cinq ROM de référence vérifiées. Chaque passage contrôle 120 trames, puis chronomètre cinq fenêtres de 60 trames incluant le rendu et le retrait des échantillons. Le calcul des empreintes reste hors chronomètre. Les colonnes de vitesse donnent le minimum, le débit global, la médiane et le maximum des fenêtres, en FPS. Les allocations sont celles du thread mesuré pour les 300 trames. Le Turbo distingue les instructions de la carte principale et du coprocesseur.

| Modèle | SHA-256 abrégés du média / état / module Acorn | I | D | D par rapport à I | Instructions natives | Mo I / D |
|---|---|---:|---:|---:|---:|---:|
| BbcMicroModelA | EC6EBE52C259 / 5E1430095476 / 4D4720EB7624 | 271,03 / 294,61 / 299,89 / 303,02 | 184,09 / 230,90 / 245,16 / 252,02 | -21,62 % | 3874695 | 197,23 / 304,10 |
| BbcMicroModelB | EC6EBE52C259 / 5B949D44E2AD / 4D4720EB7624 | 275,52 / 281,45 / 281,16 / 290,77 | 201,55 / 229,35 / 233,69 / 256,62 | -18,51 % | 3883896 | 197,23 / 270,85 |
| BbcMicroModelBPlus | E51E75814F38 / 57B43936442E / 4D4720EB7624 | 276,25 / 311,29 / 319,92 / 328,81 | 175,22 / 184,57 / 185,40 / 196,77 | -40,71 % | 3885620 | 197,25 / 315,63 |
| BbcMaster128 | 92A86BCA8906 / 4A8C18301B14 / 4D4720EB7624 | 281,74 / 291,96 / 290,31 / 302,93 | 97,22 / 114,85 / 119,83 / 124,88 | -60,66 % | 3889430 | 197,22 / 435,55 |
| BbcMicroModelBPlus128 | E51E75814F38 / 514FE0E56598 / 4D4720EB7624 | 261,92 / 291,02 / 295,86 / 320,34 | 161,40 / 180,41 / 182,87 / 190,73 | -38,01 % | 3888597 | 197,22 / 324,06 |
| BbcMasterTurbo | 92A86BCA8906 / 777C72098018 / 4D4720EB7624 | 171,32 / 174,45 / 172,91 / 178,01 | 29,11 / 30,08 / 30,08 / 31,20 | -82,76 % | 3630315 + 7272556 | 197,18 / 258,79 |
| BbcMasterCompact | E8EA67F111C0 / démarrage / 4D4720EB7624 | 275,27 / 282,85 / 286,42 / 288,38 | 95,59 / 105,15 / 108,44 / 112,29 | -62,82 % | 3426003 | 197,26 / 415,66 |

Les sept paires concordent pour la vidéo et le PCM aux 125 points par machine. Sur le Turbo, les états du coprocesseur concordent aussi. Les quatre séries de champs du Model A diffèrent également sur B, B+ et B+ 128. Sur Master 128, Turbo et Compact, seule la série `ClockPhaseAdvanced` du processeur principal diffère. L’identité de l’état complet reste donc non vérifiée.

Les modèles A et B utilisent ZDFS 0.90 (`EA8230CF0E93` sur disque, `8DFCD97619A5` après préparation), distinct de DFS 0.9H de la série historique. Les B+ utilisent DFS 2.26 (`83D97C7170B3`). Les MOS des Master 128 et Turbo ont l’empreinte `8336C2E3CB5C`, la ROM du 65C102 `89B656A2B8BC`. Les valeurs de cette série courte ne permettent pas d’attribuer un écart avec la série de 30 secondes à un changement de code.

#### Origine des anciennes valeurs Sega et écarts par moteur

La [campagne des périphériques Sega](machines/Sega/Common/Input/Sega.Input.Audit.md) du commit `ae54dc7f9c` retient la médiane de cinq passages de 200 trames après 50 trames de chauffe. Des lignes « Ancien » du tableau FPS réunissaient des cellules de différents jeux ou périphériques. Le contrôle porte sur l’identifiant du scénario, la manette et le SHA-256 de l’état. Le rapprochement des débits ne constitue pas un essai avant/après à protocole identique.

La Mega Drive I à 2 710,530 / 2 316,622 FPS exécute Woody Pop en mode 8 bits avec le Converter I et le Paddle (`A65ADE4F00B0`). Sonic utilise une autre cartouche avec le 68000, le Z80 et la manette trois boutons. Sur Pico, les valeurs 818,83 et 944,20 proviennent de 101-piki Wan-chan. Les 681,12 et 678,28 du Mega-CD I proviennent de Batman Returns. Ces deux paires figurent dans les [autres jeux SegaEmu](project/emulations/Sega/SegaEmu/SegaEmu-tests-autres-jeux.md).

Les valeurs courantes ci-dessous reprennent les rejeux sur 300 trames de Banked, RegisterFile et Limits, puis les passages Regions de 1 200 trames sur les trois dernières cartes. I et D sont mesurés dans les mêmes conditions sur chaque ligne. Les deux Mega-CD sont à ×1. Le surcroît d’allocation couvre toute la mesure, sur le thread suivi.

| Carte | Jeu | État, SHA-256 abrégé | Ancienne médiane I / D | Débit global I / D | Écart D/I courant | Mo D − I |
|---|---|---|---:|---:|---:|---:|
| MegaDrive | Sonic | `B9B627772C56` | 397,24 / 387,00 | 775,72 / 576,66 | -25,66 % | 0,00 |
| MegaDriveII | Comix Zone | `C2424359D884` | 338,98 / 310,45 | 691,54 / 491,67 | -28,90 % | 0,01 |
| Pico | Sonic Gameworld | `7B9C618B13F7` | 482,38 / 497,64 | 1041,84 / 1269,69 | 21,87 % | 0,02 |
| MegaCd | Final Fight CD | `1E00FB15614C` | 305,26 / 270,02 | 511,55 / 425,45 | -16,83 % | 2,28 |
| MegaCdII | Final Fight CD | `68DA44A386C2` | 308,33 / 267,76 | 447,41 / 381,25 | -14,79 % | 2,27 |
| MasterSystem | Space Harrier | `FAD83D4BD04D` | 3 874,70 / 3 146,50 | 2479,27 / 1375,56 | -44,52 % | 134,67 |
| MasterSystemII | Space Harrier | `88B4356F5418` | 2 490,15 / 2 936,54 | 2779,63 / 1566,59 | -43,64 % | 134,84 |
| GameGear | Lemmings | `CF6574CC7447` | état différent | 4378,91 / 1741,04 | -60,24 % | 111,90 |

Sur les cinq rejeux à 68000, les compteurs de compilation restent à zéro. Sur Mega Drive I, 4 184 238 entrées logiques du 68000 et 893 952 du Z80 sont exécutées. Pico utilise le 68000 seul. Pour mesurer la part de chaque moteur, il faut isoler le Z80 et les 68000 dans la même scène et conserver les contrôles du bus, de l’état, de l’image et du son. Sur Master System et Game Gear, les fenêtres Regions incluent les compilations tardives. La mesure sur code déjà compilé est distincte.

Sur BBC Micro A, la ligne Blocs 16 à 320,705 / 278,451 FPS utilise le protocole de durée et DFS 0.9H. Avec ZDFS, les 300 trames donnent 294,610 / 230,904 FPS. Le parcours commun de `BbcMicro.ModelA.Board.cs` appelle le bus, la vidéo, le son et les périphériques à chaque cycle. La copie de sortie de `Video.Rendering.cs` représente 196 608 000 octets de pixels pour 300 images de 640 × 256 en 32 bits. Elle explique une grande partie du volume alloué dans les deux modes. Les 106,87 Mo supplémentaires en dynarec nécessitent une attribution séparée.

#### Mega Drive I, Sonic par moteur

Release x64, série Units, base `40bec9730f` modifiée. Chips `4A2884ED4967` et Sega `3C34CC53C275`. Les options de la machine sélectionnent les processeurs natifs avant chargement. Chaque fenêtre vérifie les compteurs d’entrée des unités actives. Les 120 trames contrôlées reproduisent les images, le PCM et les états du témoin interprété. Chaque mesure comporte cinq fenêtres de 60 trames, avec contrôle du CPU, de l’image et de l’état entre les fenêtres. Le rejeu rétablit le même état avec le cache conservé.

| Unités natives | FPS au premier passage | FPS au rejeu, min / global / médiane / max | ms par trame au rejeu | Allocations au rejeu, Mo | Compilations, premier / rejeu |
|---|---:|---|---:|---:|---:|
| Aucune | 485,04 | 807,80 / 838,85 / 839,75 / 876,66 | 1,192 | 87,64 | 0 / 0 |
| 68000 principal | 720,13 | 707,25 / 828,41 / 829,05 / 992,28 | 1,207 | 87,63 | 4 / 0 |
| Z80 | 420,94 | 840,66 / 857,87 / 846,02 / 882,89 | 1,166 | 87,63 | 0 / 0 |
| Toutes | 530,22 | 619,01 / 709,40 / 693,62 / 821,33 | 1,410 | 87,63 | 4 / 0 |

Sur les 300 trames rejouées, le débit global avec les deux moteurs natifs est inférieur de 15,43 % à celui du passage interprété. Les passages avec une seule unité native sont proches du témoin et leurs plages se chevauchent. Ces mesures ne permettent pas d’attribuer l’écart à une seule unité, ni à une compilation pendant le rejeu.

#### Mega-CD I, Final Fight CD à ×1 par moteur

Release x64, série Units, base `40bec9730f` modifiée. Chips `4A2884ED4967` et Sega `3C34CC53C275`. Les options de la machine sélectionnent les processeurs natifs avant chargement. Chaque fenêtre vérifie les compteurs d’entrée des unités actives. Les 120 trames contrôlées reproduisent les images, le PCM et les états du témoin interprété. Chaque mesure comporte cinq fenêtres de 60 trames, avec contrôle du CPU, de l’image et de l’état entre les fenêtres. Le rejeu rétablit le même état avec le cache conservé.

| Unités natives | FPS au premier passage | FPS au rejeu, min / global / médiane / max | ms par trame au rejeu | Allocations au rejeu, Mo | Compilations, premier / rejeu |
|---|---:|---|---:|---:|---:|
| Aucune | 526,69 | 529,36 / 556,09 / 565,29 / 574,97 | 1,798 | 87,79 | 0 / 0 |
| 68000 principal | 488,06 | 474,73 / 516,02 / 524,42 / 544,08 | 1,938 | 88,10 | 10 / 0 |
| 68000 secondaire | 294,31 | 504,18 / 535,23 / 541,05 / 554,64 | 1,868 | 89,83 | 1 / 0 |
| Z80 | 349,72 | 407,14 / 445,75 / 413,87 / 516,01 | 2,243 | 87,80 | 0 / 0 |
| Toutes | 437,10 | 462,64 / 490,23 / 495,20 / 511,18 | 2,040 | 90,10 | 11 / 0 |

Le Z80 seul présente le plus grand écart sur ce passage, avec 445,75 FPS contre 556,09 en interpréteur. Le débit remonte à 490,23 avec les trois processeurs natifs. Les durées des processus distincts ne sont pas additives. Cette série désigne le Z80 comme chemin à examiner aussi sur les machines 8 bits. Les compteurs excluent une nouvelle traduction pendant les cinq fenêtres du rejeu.

#### Lectures du flux d’instructions Z80

Le Z80 interprété lit les octets à travers la page courante. Sur les blocs natifs capturés, la garde du PC permet de calculer les adresses lors de la traduction, avec retour de FFFF à 0000. La révision 8 du traducteur conserve une lecture effective pour chaque opcode, préfixe et opérande. Sur bus versionné, la vérification des pages intervient à la frontière de l’instruction, après le traitement d’une interruption. Un changement de banque rend la main au moteur pour actualiser les pages avant la lecture suivante. Les données, les accès sans version et les continuations gardent leurs propres contrôles. Les fichiers concernés sont `Z80.Compilation.Builder.cs`, `Z80.Compilation.Instructions.cs`, `Z80.Compilation.Compiler.cs` et `Z80.Compilation.Constants.cs`.

Les 18 contrôles ciblés passent avant et après en Debug et Release. Le test de banque dans `Z80.Dynarec.Block.Tests.cs` compare le contexte des deux moteurs après un OUT suivi immédiatement d’un chargement sur deux pages. Il couvre aussi la fin de l’espace d’adressage avec et sans numéro de version. Les boucles locales exécutent 65 536 tours de cinq instructions par mesure, en 2 048 tranches ou en une fois. Le cas mémoire écrit puis relit la valeur à 1234h. Le cas ports écrit 55h puis lit 5Ah. La compilation par niveaux est désactivée pour ces seules boucles. Aucun octet alloué dans les séries chronométrées. Valeurs en ns par tour, minimum / moyenne / médiane / maximum.

| Boucle | Avant | Après | Δ médiane |
|---|---|---|---:|
| Release · mémoire · I | 52,85 / 56,29 / 53,53 / 63,55 | 53,02 / 56,07 / 53,35 / 68,06 | -0,34 % |
| Release · mémoire · D | 76,10 / 81,41 / 80,24 / 95,67 | 54,09 / 55,89 / 54,77 / 63,62 | -31,74 % |
| Release · mémoire · D continu | 69,59 / 73,30 / 73,11 / 79,16 | 46,42 / 48,60 / 47,12 / 53,04 | -35,55 % |
| Release · ports · I | 46,70 / 54,18 / 47,71 / 94,56 | 46,50 / 52,28 / 47,74 / 76,33 | 0,05 % |
| Release · ports · D | 100,89 / 111,15 / 110,90 / 155,23 | 86,07 / 100,69 / 94,98 / 157,31 | -14,35 % |
| Release · ports · D continu | 91,65 / 100,64 / 100,94 / 115,10 | 79,65 / 90,36 / 92,77 / 99,83 | -8,10 % |
| Debug · mémoire · I | 857,60 / 883,32 / 881,34 / 913,87 | 882,72 / 937,07 / 948,02 / 991,06 | 7,57 % |
| Debug · mémoire · D | 99,73 / 105,80 / 105,54 / 118,73 | 77,65 / 83,59 / 83,79 / 102,72 | -20,61 % |
| Debug · mémoire · D continu | 69,67 / 74,09 / 72,93 / 88,01 | 45,55 / 49,08 / 47,46 / 57,69 | -34,92 % |
| Debug · ports · I | 851,11 / 931,66 / 922,66 / 999,53 | 771,76 / 811,43 / 815,44 / 873,63 | -11,62 % |
| Debug · ports · D | 255,15 / 310,93 / 259,05 / 769,30 | 249,73 / 260,87 / 255,45 / 293,54 | -1,39 % |
| Debug · ports · D continu | 211,51 / 219,78 / 218,45 / 228,19 | 209,64 / 222,58 / 216,81 / 245,06 | -0,75 % |

Release x64, série Fetch sur `40bec9730f` modifié, Chips `D169276687F0`, Sega `3C34CC53C275`. Même protocole que Regions. Les 120 trames contrôlées par machine ont les mêmes entrées, registres, images et PCM. Les fins de fenêtre ont les mêmes états, registres et images. Les débits globaux sur 1 200 trames sont en FPS. Les volumes D incluent les compilations pendant la mesure.

| Machine | I avant / après | Δ I | D avant / après | Δ D | Mo D avant / après | D par rapport à I après |
|---|---:|---:|---:|---:|---:|---:|
| MarkIII | 2609,67 / 3085,29 | 18,23 % | 1687,48 / 1486,10 | -11,93 % | 373,16 / 340,59 | -51,83 % |
| MarkIII · rejeu | 3316,97 / 3689,45 | 11,23 % | 2296,70 / 2628,78 | 14,46 % | 245,32 / 245,33 | -28,75 % |
| MasterSystem | 2479,27 / 2646,47 | 6,74 % | 1375,56 / 1673,23 | 21,64 % | 375,76 / 342,66 | -36,78 % |
| MasterSystemII | 2779,63 / 3318,18 | 19,37 % | 1566,59 / 1846,92 | 17,89 % | 375,93 / 342,84 | -44,34 % |
| GameGear | 4378,91 / 4641,62 | 6,00 % | 1741,04 / 1803,49 | 3,59 % | 226,93 / 201,32 | -61,15 % |

Sur Mark III, la première fenêtre atteint 348,4 ms contre 145,1 ms auparavant. Avec le même binaire et les mêmes contrôles, elle revient à 130,1 ms et le débit atteint 2 006,10 FPS au premier passage, puis 2 637,43 au rejeu. Les deux relevés sont conservés. Le nombre de compilations reste à 63 puis zéro. Les accès via services passent de 671 506 à 628 050 et les entrées de 2 231 505 à 2 232 795. Les nouvelles sorties rétablissent la carte mémoire dès la prochaine instruction. La réduction des allocations et du coût local des lectures justifie cette modification. Le dynarec reste derrière l’interpréteur en jeu sur les quatre cartes.

#### BBC Micro Model A, coût d’une trame d’Elite

Release x64, `40bec9730f` et modifications en cours, ZDFS 0.90. Le mode `--sustained` du banc BBC enchaîne 120 trames contrôlées, cinq fenêtres de 60 et dix autres de 60 sans restaurer la machine. Les 900 appels à `RunFrame` produisent 300 puis 599 images complètes du CRTC. Le débit utilise le compteur matériel `Video.Frame` divisé par la durée cumulée. Les 135 contrôles vidéo, PCM et cycles concordent entre moteurs. Les quatre champs transitoires déjà identifiés diffèrent toujours. Les contrôles par moteur reproduisent les 125 premiers points de la série courte.

| Série | Moteur | Trames | Min FPS | FPS globaux | Médiane FPS | Max FPS | Alloué (Mo) | Blocs capturés | Instructions natives |
|---|---|---:|---:|---:|---:|---:|---:|---:|---:|
| Baseline | I | 300 | 294,630 | 310,851 | 311,949 | 322,462 | 197,218 | 0 | 0 |
| Baseline | D | 300 | 205,117 | 261,419 | 280,751 | 287,372 | 304,113 | 40 | 3874695 |
| Baseline | I | 599 | 283,849 | 314,913 | 322,170 | 329,285 | 394,572 | 0 | 0 |
| Baseline | D | 599 | 231,990 | 283,090 | 292,381 | 303,145 | 450,722 | 16 | 7775933 |

Sur une exécution séparée de la série courte, les piles EventPipe de `RunFrame` couvrent environ 1 603 ms en interpréteur et 4 617 ms en dynarec. En interpréteur, `BbcMicroModelABoard.Tick` représente 70,6 % des échantillons, dont 36,0 points dans `Video.Tick`. En dynarec, `NativeRuntime.Install` en représente 61,1 %, dont 41,7 points dans `CompileX64Region`. Cette trace inclut le démarrage et les contrôles. Les pourcentages inclusifs se recouvrent. Les piles ne détaillent pas le code natif généré. La suite de 599 trames conserve 16 acquisitions de blocs sans erreur d’opcode. La copie de 640 × 256 pixels sur 4 octets représente à elle seule 196,608 Mo sur 300 trames.

#### 6845, fronts de caractères sans changement de ligne

Le contrôleur réutilise les bornes de `Crtc6845.LinearCharacters.cs` entre deux changements de signal. Chaque front avance l’adresse, son retard et l’éventuel compteur de synchronisation horizontale. Les lectures RAM gardent leur instant et les sorties observées restent publiées. Une écriture, une restauration, un reset ou une demande du stylo ramènent le contrôleur au traitement des transitions. La durée prévisible est recalculable et reste hors de l’état sauvegardé.

Comparaison locale A/B/B/A x64, compilation par niveaux désactivée, 18 séries par version et par mode de 199 680 horloges après chauffe. Coût par front en ns, dans l’ordre minimum / moyenne / médiane / maximum. Aucune allocation dans la boucle.

| Configuration | Entrelacé | Avant | Après | Écart médian |
|---|---|---|---|---:|
| Release | oui | 13,92 / 18,41 / 18,60 / 23,82 | 5,50 / 6,33 / 5,61 / 10,46 | -69,83 % |
| Release | non | 13,23 / 15,00 / 14,35 / 19,39 | 5,41 / 5,90 / 5,50 / 9,18 | -61,69 % |
| Debug | oui | 51,74 / 54,51 / 54,20 / 59,79 | 20,96 / 22,32 / 21,54 / 27,64 | -60,25 % |
| Debug | non | 50,51 / 55,25 / 54,82 / 64,19 | 20,78 / 27,32 / 26,32 / 35,93 | -51,98 % |

Les 110 cas existants et les deux mesures avec témoins passent en Debug et Release. Sur MC6845 et HD6845S, les empreintes des signaux et états concordent sur 12 000 fronts par modèle et par mode avec reprogrammation, stylo, reset et restauration. Même protocole BBC A que ci-dessus, sans changer l’horloge du jeu.

| Série | Moteur | Trames | Min FPS | FPS globaux | Médiane FPS | Max FPS | Alloué (Mo) | Blocs capturés | Instructions natives |
|---|---|---:|---:|---:|---:|---:|---:|---:|---:|
| Linear | I | 300 | 294,442 | 319,116 | 307,338 | 356,714 | 197,231 | 0 | 0 |
| Linear | D | 300 | 212,737 | 257,694 | 266,858 | 288,518 | 304,097 | 40 | 3874695 |
| Linear | I | 599 | 266,692 | 332,958 | 341,556 | 359,887 | 394,644 | 0 | 0 |
| Linear | D | 599 | 275,611 | 291,764 | 293,263 | 309,045 | 450,728 | 16 | 7775933 |

Au premier passage les écarts sont de +2,66 % en interpréteur et −1,42 % en dynarec. Sur les 599 trames suivantes, ils sont respectivement de +5,73 % et +3,06 %. Les 135 contrôles reproduisent les témoins par moteur. Les deux moteurs diffèrent toujours sur les quatre champs transitoires. La dispersion des fenêtres ne permet pas de garantir un gain du dynarec sur la machine. La réduction du coût du 6845 est reproductible et justifie de conserver ce traitement.

#### 6502, traitement des arrêts dans les blocs directs

Sur les lectures, branchements, transferts, modifications et opérations de pile, chaque instruction construisait trois destinations, même en l’absence d’arrêt. La révision 23 de la traduction 6502 teste le statut une fois et calcule une destination dans le chemin de sortie. L’échéance garde la priorité sur une interruption concomitante. Le code relu en mémoire reste contrôlé à chaque instruction. Les six nouveaux cas de `Mos.6502.Dynarec.Cache.Tests.cs` vérifient les lectures directes effectives, la limite d’instruction, le vecteur NMI, les registres et la RAM à la reprise.

Comparaison x64 A/B/B/A sans compilation par niveaux. 18 séries de 163 840 instructions par variante après chauffe, temps par instruction en ns, dans l’ordre minimum / moyenne / médiane / maximum. Boucles LDA, TAX, INX, EOR, JMP et LDA, EOR, STA, INC, JMP. Les registres, 360 448 et 425 984 lectures directes respectivement et la mémoire concordent. Les douze tests et les deux boucles passent en Debug et Release. Allocation médiane nulle, 272 octets observés sur certaines séries.

| Configuration | Écritures | I avant | D avant | I après | D après | Écart médian D |
|---|---|---|---|---|---|---:|
| Release | oui | 54,28 / 61,79 / 61,46 / 79,37 | 89,55 / 95,07 / 93,65 / 117,37 | 52,41 / 58,27 / 57,87 / 67,45 | 71,25 / 78,02 / 77,09 / 84,92 | -17,69 % |
| Release | non | 38,82 / 52,22 / 50,02 / 70,81 | 54,87 / 63,96 / 58,98 / 90,92 | 39,82 / 49,50 / 46,07 / 73,60 | 42,42 / 54,62 / 47,63 / 80,79 | -19,23 % |
| Debug | oui | 198,73 / 207,44 / 206,28 / 220,74 | 282,55 / 301,11 / 302,90 / 319,41 | 202,11 / 215,92 / 216,57 / 233,25 | 296,60 / 307,71 / 303,75 / 327,97 | 0,28 % |
| Debug | non | 150,91 / 164,17 / 162,38 / 204,40 | 157,21 / 179,91 / 185,11 / 211,14 | 157,59 / 172,48 / 174,17 / 181,77 | 161,47 / 174,83 / 172,97 / 192,10 | -6,56 % |

| Série | Moteur | Trames | Min FPS | FPS globaux | Médiane FPS | Max FPS | Alloué (Mo) | Blocs capturés | Instructions natives |
|---|---|---:|---:|---:|---:|---:|---:|---:|---:|
| Status | I | 300 | 318,564 | 329,393 | 330,852 | 338,194 | 197,236 | 0 | 0 |
| Status | D | 300 | 201,176 | 279,476 | 305,907 | 320,456 | 288,454 | 40 | 3874695 |
| Status | I | 599 | 272,483 | 325,321 | 334,165 | 340,573 | 394,546 | 0 | 0 |
| Status | D | 599 | 303,155 | 319,620 | 320,498 | 331,509 | 443,227 | 16 | 7775933 |

Sur Elite, les contrôles de Linear restent identiques par moteur, y compris les quatre différences transitoires entre moteurs. Sur 300 puis 599 trames, les variations sont de +8,45 % puis +9,55 % en dynarec, de +3,22 % puis −2,29 % en interpréteur. La baisse des allocations du dynarec atteint 15,64 puis 7,50 Mo sans baisse du nombre d’instructions natives. Le traitement est retenu. L’interpréteur conserve l’avantage sur cette scène.

#### BBC Micro Model A, débit soutenu sur Elite

Le banc `artifacts/Tests_Machines/Acorn/BBC Micro Model A/Benchmarks/Bbc.Micro.Fps.Reference.cs` utilise `RML_BBC_COMPARE=Timed`, `--results-only --diagnostics`, la chauffe historique de 10 s puis 30 s de mesure au compteur CRTC. Le champ privé `_cachedCount` a disparu du moteur. Les nombres d’instructions résidentes indisponibles restent nuls au sens JSON. L’activité native est contrôlée par le nombre d’instructions terminées. Release x64, `40bec9730f` et modifications en cours, Chips `50EBA793706B`. État `5E1430095476`, SSD `EC6EBE52C259`, MOS `2D9FEA690178`, BASIC `45BD55DC0F6F`, SAA5050 `9706945B02DD`, ZDFS 0.90 préparé `8DFCD97619A5`. Les sources et l’image initiale sont les mêmes que dans le contrôle de progression à durée émulée fixe.

| Moteur | Trames CRTC | Durée (s) | FPS | Cycles | Octets alloués sur le fil |
|---|---:|---:|---:|---:|---:|
| Interpréteur | 10 079 | 30,001728 | 335,947 | 403 193 854 | 6 641 873 920 |
| Dynarec | 9 095 | 30,001631 | 303,150 | 363 777 022 | 6 364 844 912 |

Le dynarec termine 118 117 381 instructions natives, capture 175 blocs contenant 989 instructions et ne relève aucune divergence d’opcode. L’écart de débit avec l’interpréteur reste de −9,76 %. Les valeurs antérieures de Blocs 16 (320,705 / 278,451 FPS) concernent DFS 0.9H. On ne peut pas attribuer toute la différence au code.

#### Pages de lecture du dynarec x64

La longueur lisible et le pointeur de lecture sont publiés avec la page. Une page absente ou inaccessible annonce zéro octet. Le code natif contrôle la fin de chaque accès et relit la page courante. Une adresse constante permet d’intégrer son déplacement au chargement sans figer la banque. Les écritures gardent les contrôles de droits et de code observé. Le descripteur natif x64 passe de 24 à 32 octets par page. Les autres moteurs hôtes n’utilisent pas ce nouveau chemin de lecture.

Les deux nouveaux cas dans `Dynarec.Cache.Corrections.Tests.cs` passent sur les deux versions. Ils vérifient la lecture du dernier mot, le chevauchement de deux pages pour l’adresse calculée, une vue raccourcie, le changement de ROM vers RAM et le retrait de page, avec une seule compilation. 34 contrôles passent dans chaque configuration avec les deux boucles 6502.

x64 A/B/B/A, compilation par niveaux désactivée. Chaque mesure exécute 262 144 tours de 32 lectures de mots et vérifie leur somme. Les données changent entre les séries. Temps par lecture en ns, minimum / moyenne / médiane / maximum sur 18 séries par version après chauffe.

| Build | Adresse constante | Avant | Après | Écart des médianes |
|---|---|---:|---:|---:|
| Release | oui | 0,86 / 1,02 / 0,93 / 1,31 | 0,55 / 0,61 / 0,58 / 0,80 | -37,67 % |
| Release | non | 1,14 / 1,28 / 1,23 / 1,62 | 0,95 / 1,09 / 1,08 / 1,32 | -12,75 % |
| Debug | oui | 0,86 / 1,01 / 0,94 / 1,32 | 0,55 / 0,61 / 0,58 / 0,86 | -38,37 % |
| Debug | non | 1,13 / 1,33 / 1,25 / 1,91 | 0,96 / 1,14 / 1,13 / 1,48 | -9,57 % |

Pour les deux boucles 6502 de 163 840 instructions, la médiane varie de −9,11 % sans écriture et −1,50 % avec écriture en Release, de +4,74 % et +0,03 % en Debug. La dispersion et les écarts du témoin interprété empêchent d’attribuer ces variations aux lectures seules.

BBC A, Elite, passage `Pages`, bibliothèques Chips `09CCA07150F5`, même protocole que `Status`. Les 135 contrôles concordent par moteur, les quatre différences transitoires entre moteurs demeurent. Le premier passage de 300 images passe de 329,393 à 336,937 FPS en interpréteur et de 279,476 à 285,055 FPS en dynarec (+2,00 %). Sur les 599 images suivantes, l’interpréteur passe de 325,321 à 335,623 et le dynarec de 319,620 à 313,869 (−1,80 %). La réduction du coût de lecture est mesurée isolément. Aucun gain global établi sur cette scène.

#### Écritures du 6502 NMOS

Le code compilé fournit toujours les registres au bus avant l’écriture. Après une écriture qui continue le bloc, il répercute la phase, les indicateurs, l’octet modifié, le pointeur de pile, la base et le compteur ordinal. Les sorties et exceptions publient l’état complet. Quatre nouveaux cas dans `Mos.6502.Dynarec.Cache.Tests.cs` comparent les adresses, les octets, les cycles, le PC, A et S observés lors des transferts et les registres et la RAM à la reprise. Ils couvrent les deux écritures d’une modification mémoire et l’appel de sous-programme. Les 18 contrôles passent en Debug et en Release.

A/B/B/A x64 sans compilation par niveaux. Minimum / moyenne / médiane / maximum en ns par instruction sur 18 séries après chauffe. 32 768 tours de LDA, EOR, STA, INC, JMP ou de LDA, PHA, PLA, JSR, RTS, JMP. Respectivement 425 984 et 622 592 lectures directes dans chaque série, médiane des allocations nulle.

| Configuration | Boucle | Interpréteur avant | Dynarec avant | Interpréteur après | Dynarec après | Δ dynarec médian |
|---|---|---:|---:|---:|---:|---:|
| Release | STA, INC | 51,12 / 54,62 / 55,10 / 60,87 | 72,43 / 76,89 / 76,16 / 85,86 | 52,54 / 54,89 / 54,41 / 58,97 | 68,37 / 71,93 / 71,44 / 78,61 | -6,20 % |
| Release | Pile | 60,30 / 66,96 / 63,49 / 99,22 | 86,71 / 92,61 / 89,57 / 112,25 | 62,69 / 72,12 / 69,77 / 103,20 | 81,22 / 89,54 / 85,86 / 115,06 | -4,14 % |
| Debug | STA, INC | 194,41 / 204,65 / 206,64 / 228,80 | 277,54 / 280,12 / 279,71 / 288,23 | 201,00 / 206,87 / 206,40 / 212,65 | 244,35 / 253,99 / 254,26 / 268,23 | -9,10 % |
| Debug | Pile | 217,66 / 226,23 / 225,05 / 244,27 | 308,88 / 314,85 / 312,19 / 346,92 | 218,99 / 225,05 / 220,79 / 243,48 | 279,13 / 292,45 / 288,14 / 319,70 | -7,70 % |

Elite sur BBC A avec ZDFS 0.90, Release x64, `Pages` puis `Writeback`, Chips `6A3FFD28383F`. Les fenêtres de mesure suivent la même progression et les 135 points de contrôle de la version précédente pour chaque moteur. Les quatre écarts de champs transitoires entre moteurs demeurent.

| Images | Moteur | FPS avant | FPS après | Δ | Min | Médiane | Max | Alloué (Mo) | Blocs | Instructions natives |
|---:|---|---:|---:|---:|---:|---:|---:|---:|---:|---:|
| 300 | I | 336,937 | 344,801 | 2,33 % | 334,387 | 346,906 | 351,292 | 197,258 | 0 | 0 |
| 300 | D | 285,055 | 274,872 | -3,57 % | 224,799 | 290,794 | 302,070 | 288,349 | 40 | 3874695 |
| 599 | I | 335,623 | 349,559 | 4,15 % | 344,314 | 349,678 | 354,366 | 394,628 | 0 | 0 |
| 599 | D | 313,869 | 316,132 | 0,72 % | 301,898 | 314,612 | 327,932 | 443,172 | 16 | 7775933 |

Gain reproductible sur les deux boucles. L’effet sur Elite est incertain avec −3,57 % puis +0,72 % côté dynarec alors que le témoin interprété gagne 2,33 % puis 4,15 %.

#### Sorties normales du 6502

Le service direct laisse le code natif publier sa destination lors de la sortie du bloc. Un arrêt, une erreur, une interruption ou un changement de capacité impose toujours la publication côté service. Les 21 contrôles, dont les trois arrêts autour de PHP, PLP et ADC, réussissent en Debug et Release. Le résultat mémoire de 09 + 01 en décimal est 10 hexadécimal. L’addition binaire suivante de 09 donne 19 hexadécimal.

Même comparaison A/B/B/A sur les 196 608 instructions de pile et les 163 840 de lecture, respectivement 622 592 et 360 448 lectures directes. Les colonnes de temps indiquent le minimum, la moyenne, la médiane et le maximum en ns par instruction.

| Configuration | Boucle | Interpréteur avant | Dynarec avant | Interpréteur après | Dynarec après | Δ dynarec médian |
|---|---|---:|---:|---:|---:|---:|
| Release | Pile | 60,42 / 64,81 / 64,03 / 72,06 | 80,85 / 85,68 / 84,88 / 101,98 | 57,97 / 63,81 / 62,57 / 91,04 | 75,66 / 81,33 / 79,65 / 95,89 | -6,16 % |
| Release | Lectures | 38,33 / 48,80 / 42,03 / 69,09 | 40,45 / 53,38 / 52,96 / 69,10 | 37,70 / 54,87 / 49,74 / 85,39 | 35,61 / 45,40 / 42,41 / 65,55 | -19,92 % |
| Debug | Pile | 217,37 / 226,47 / 228,43 / 237,65 | 283,68 / 290,90 / 289,20 / 308,21 | 216,63 / 225,83 / 223,35 / 238,03 | 258,20 / 267,13 / 265,97 / 283,04 | -8,03 % |
| Debug | Lectures | 156,56 / 166,50 / 161,51 / 198,14 | 152,88 / 161,83 / 160,28 / 179,89 | 149,96 / 161,90 / 157,99 / 201,32 | 130,87 / 136,03 / 134,89 / 149,36 | -15,84 % |

Elite sur BBC A avec ZDFS 0.90, Release x64, `Writeback` puis `Exits`, Chips `82AD2566C559`. Les fenêtres de mesure suivent la même progression et les 135 points de contrôle de la version précédente pour chaque moteur. Les quatre écarts de champs transitoires entre moteurs demeurent.

| Images | Moteur | FPS avant | FPS après | Δ | Min | Médiane | Max | Alloué (Mo) | Blocs | Instructions natives |
|---:|---|---:|---:|---:|---:|---:|---:|---:|---:|---:|
| 300 | I | 344,801 | 323,693 | -6,12 % | 305,867 | 321,081 | 343,224 | 197,323 | 0 | 0 |
| 300 | D | 274,872 | 286,389 | 4,19 % | 220,192 | 312,335 | 321,067 | 288,341 | 40 | 3874695 |
| 599 | I | 349,559 | 342,053 | -2,15 % | 331,279 | 340,769 | 355,089 | 394,639 | 0 | 0 |
| 599 | D | 316,132 | 316,185 | 0,02 % | 301,989 | 316,320 | 331,300 | 443,143 | 16 | 7775933 |

Après 10 s de chauffe, le même état et les mêmes entrées donnent les mesures suivantes.

| Série | Moteur | Trames CRTC | Durée (s) | FPS | Δ face à TimedStatus | Cycles | Octets alloués sur le fil |
|---|---|---:|---:|---:|---:|---:|---:|
| TimedExits | Interpréteur | 9 850 | 30,001399 | 328,318 | −2,27 % | 394 008 576 | 6 490 262 136 |
| TimedExits | Dynarec | 9 107 | 30,001522 | 303,551 | +0,13 % | 364 296 190 | 6 370 709 048 |

118 282 894 instructions natives terminées, 175 blocs de 989 instructions capturés durant la mesure, zéro divergence d’opcode. Le coût local des deux boucles baisse. Aucun gain significatif de FPS en jeu sur 30 s. Le dynarec reste à −7,54 % de l’interpréteur.

#### Mesures Sega après les lectures natives x64

Série `PageRead`, Release x64, base `40bec9730f` avec les modifications locales. Empreintes SHA-256 abrégées de Chips `0E43D10A9DD2` et Sega `3C34CC53C275`. Les jeux, firmwares, paramètres et états initiaux restent ceux des séries de référence. Final Fight CD tourne à ×1. Les 120 trames contrôlées comparent CPU, image et PCM, puis les cinq fenêtres de 60 trames sur les machines 68000 ou de 240 sur les machines Z80 comparent le CPU, l’image et l’état final de chaque fenêtre. Les contrôles disponibles concordent entre moteurs et avec la référence. Le rejeu recharge le même état en conservant le code compilé.

Les valeurs I et D sont en FPS, calculées sur le temps cumulé. La dispersion et les allocations portent sur les cinq fenêtres en dynarec. `Fetch` isole le changement des lectures x64 côté Sega. Les autres comparaisons incluent selon la puce les changements du 68000 ou du Z80 intervenus depuis la référence.

| Machine | Référence | I avant | I après | Δ I | D avant | D après | Δ D | D face à I | Min / médiane / max D | Mo D | Compilations D |
|---|---|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|
| MegaCdII | Limits | 383,07 | 362,22 | -5,4 % | 369,32 | 413,82 | +12,0 % | +14,2 % | 357,15 / 420,82 / 489,88 | 94,54 | 11 |
| MegaCdII · rejeu | Limits | 447,41 | 444,09 | -0,7 % | 381,25 | 496,29 | +30,2 % | +11,8 % | 419,47 / 518,34 / 522,60 | 90,09 | 0 |
| MegaCd | Units | 526,69 | 413,41 | -21,5 % | 437,10 | 322,98 | -26,1 % | -21,9 % | 213,60 / 317,45 / 489,26 | 94,54 | 11 |
| MegaCd · rejeu | Units | 556,09 | 524,17 | -5,7 % | 490,23 | 525,28 | +7,2 % | +0,2 % | 519,19 / 527,27 / 530,75 | 90,08 | 0 |
| MegaDrive | Units | 485,04 | 422,52 | -12,9 % | 530,22 | 577,04 | +8,8 % | +36,6 % | 479,64 / 528,82 / 813,59 | 89,36 | 4 |
| MegaDrive · rejeu | Units | 838,85 | 806,80 | -3,8 % | 709,40 | 894,09 | +26,0 % | +10,8 % | 834,68 / 899,90 / 929,59 | 87,63 | 0 |
| MegaDriveII | Banked | 597,91 | 668,58 | +11,8 % | 446,67 | 592,85 | +32,7 % | -11,3 % | 398,64 / 666,04 / 715,67 | 118,65 | 58 |
| MegaDriveII · rejeu | Banked | 691,54 | 632,17 | -8,6 % | 491,67 | 710,18 | +44,4 % | +12,3 % | 642,80 / 714,43 / 766,20 | 87,64 | 0 |
| Pico | Banked | 401,47 | 368,23 | -8,3 % | 948,83 | 617,38 | -34,9 % | +67,7 % | 369,46 / 714,74 / 828,74 | 85,18 | 37 |
| Pico · rejeu | Banked | 1041,84 | 966,67 | -7,2 % | 1269,69 | 1091,32 | -14,0 % | +12,9 % | 707,71 / 1509,50 / 1750,22 | 70,10 | 0 |
| GameGear | Fetch | 4641,62 | 4844,65 | +4,4 % | 1803,49 | 2388,00 | +32,4 % | -50,7 % | 1877,08 / 2118,39 / 3413,59 | 201,16 | 0 |
| MasterSystem | Fetch | 2646,47 | 2651,65 | +0,2 % | 1673,23 | 1580,59 | -5,5 % | -40,4 % | 1054,54 / 1954,04 / 2074,17 | 342,45 | 0 |
| MasterSystemII | Fetch | 3318,18 | 3470,88 | +4,6 % | 1846,92 | 1718,40 | -7,0 % | -50,5 % | 879,72 / 2349,49 / 2460,97 | 342,61 | 0 |
| SG1000 | Regions | 4375,40 | 4784,91 | +9,4 % | 1123,31 | 1444,99 | +28,6 % | -69,8 % | 430,01 / 3389,93 / 3950,51 | 316,74 | 0 |
| SC3000 | Regions | 3242,66 | 3590,00 | +10,7 % | 1242,60 | 1441,48 | +16,0 % | -59,8 % | 429,93 / 3395,91 / 3895,51 | 316,81 | 0 |
| MarkIII | Fetch | 3085,29 | 2836,36 | -8,1 % | 1486,10 | 1411,97 | -5,0 % | -50,2 % | 544,36 / 2564,87 / 2762,67 | 340,33 | 63 |
| MarkIII · rejeu | Fetch | 3689,45 | 3828,72 | +3,8 % | 2628,78 | 2769,68 | +5,4 % | -27,7 % | 2624,90 / 2768,28 / 2922,38 | 245,32 | 0 |

Sur le rejeu, les deux Mega Drive, le Mega-CD II et Pico dépassent l’interpréteur sur cette série. L’écart de 0,2 % sur Mega-CD I ne suffit pas à départager les moteurs. Sur Pico, la médiane du rejeu monte mais le débit cumulé baisse de 14 %. Les deux Master System reculent également en dynarec. Les temps des fenêtres sont très dispersés, y compris sans compilation comptée. Sur SG‑1000 et SC‑3000, les 13 654 610 entrées natives par machine correspondent à 1 200 trames. La comparaison doit distinguer le coût du code généré, la préparation des blocs et la cadence soutenue.

#### Vérification des baisses observées sur Pico et les deux Master System

Release x64, mêmes jeux et états que `PageRead`. Le paramètre `--long` des trois bancs de comparaison étend chacune des cinq fenêtres à 1 200 trames sur Pico et 4 800 sur Master System. Le fichier d’origine et la mesure de référence restent inchangés. La version A utilise les quatre sources de lecture native précédant `PageRead`, recompilées isolément (`156E4426AE75`). B utilise le binaire courant (`0E43D10A9DD2`). Les autres sources et le module Sega sont identiques. Les 120 contrôles CPU, état, vidéo et audio, puis chaque contrôle CPU, état et vidéo en fin de fenêtre concordent. Les compteurs natifs sont identiques entre A et B. Les colonnes de débit sont en FPS.

| Machine | D avant | D après | Δ D | I après | D face à I | Min / médiane / max D après | Mo D avant / après |
|---|---:|---:|---:|---:|---:|---:|---:|
| Pico | 1497,24 | 1519,69 | +1,50 % | 1341,07 | +13,32 % | 1315,82 / 1581,90 / 1685,97 | 1420,15 / 1420,13 |
| Pico · rejeu | 1665,75 | 1574,85 | -5,46 % | 1768,62 | -10,96 % | 1334,73 / 1572,67 / 1794,44 | 1401,85 / 1401,89 |
| MasterSystem | 2324,19 | 2518,82 | +8,37 % | 3718,81 | -32,27 % | 2157,13 / 2615,73 / 2733,20 | 5528,15 / 5526,67 |
| MasterSystemII | 2457,88 | 2566,91 | +4,44 % | 4068,38 | -36,91 % | 2208,34 / 2595,74 / 2910,19 | 5528,33 / 5526,72 |

Sur Pico, les 45 compilations du premier passage disparaissent au rejeu. La baisse du rejeu reste présente sur cette série, mais les plages se recouvrent. Les premières mesures sur 300 trames ne suffisent pas à conclure à une avance durable sur l’interpréteur. Les baisses des deux Master System sur 1 200 trames ne se reproduisent pas sur 24 000. L’écart entre les moteurs subsiste. Le compteur `NativeBlockEntryCount` du Z80 additionne les unités imputées au budget du code natif, y compris les boucles liées localement. Il ne compte pas les appels C#.

#### Adressage des groupes du 68000 principal et secondaire

La clé d’exécution du 68000 pointe sur un groupe décodé. `M68000.Compilation.Instruction.Metadata.cs` en donne le nombre à partir des 1 701 descripteurs. `M68000.Dynarec.Frontend.cs` sélectionne la table indexée de `DispatchGeometry` déjà utilisée pour le SH‑2 et le 68000 sonore. Sur x64, chaque domaine demande 13 608 octets de pointeurs. La borne et l’alignement restent vérifiés. Les accès au bus et le PC complet des arrêts conservent leurs 32 bits.

Comparaison x64 A/B/B/A, sept additions de registre à registre et un branchement sur 32 768 tours, compilation par niveaux désactivée. Temps par instruction en ns, dans l’ordre minimum / moyenne / médiane / maximum sur 18 séries par version. Les 31 contrôles passent avant et après en Debug et Release. Les contextes, les lectures et les 262 144 entrées concordent, aucune compilation ni allocation pendant les fenêtres chronométrées du dynarec.

| Version | Prélecture | I avant | D avant | I après | D après | Δ médiane D |
|---|---|---:|---:|---:|---:|---:|
| Release | oui | 15,98 / 16,93 / 16,68 / 19,26 | 10,90 / 12,74 / 11,85 / 25,08 | 16,06 / 17,22 / 16,80 / 20,19 | 8,77 / 9,72 / 9,13 / 12,77 | -22,95 % |
| Release | non | 15,08 / 17,37 / 16,11 / 25,40 | 11,80 / 13,45 / 12,98 / 17,04 | 15,14 / 18,08 / 16,69 / 27,85 | 10,05 / 11,92 / 11,79 / 15,51 | -9,14 % |
| Debug | oui | 213,21 / 228,81 / 218,89 / 319,75 | 10,95 / 12,24 / 11,61 / 17,43 | 224,87 / 235,74 / 235,17 / 252,68 | 8,86 / 10,03 / 9,31 / 12,72 | -19,83 % |
| Debug | non | 178,06 / 189,09 / 184,44 / 223,06 | 12,02 / 14,66 / 14,65 / 18,15 | 192,01 / 203,47 / 203,54 / 218,12 | 9,80 / 11,20 / 11,10 / 13,22 | -24,23 % |

Release x64, `40bec9730f` et modifications locales, Sega `3C34CC53C275`, Chips `0E43D10A9DD2` (A, PageRead) puis `AA3510BCC2AD` (B, Indices). Même protocole et jeux que PageRead. Les contrôles CPU, état, image et PCM sur les 120 trames ainsi que ceux des cinq fenêtres de 60 et du rejeu concordent. Les compteurs et les contrôles du second passage D, en sens B puis A, reproduisent les premiers. Débits en FPS, moyennes sur les durées cumulées.

| Machine | D A | D B | D B2 | D A2 | D avant | D après | Δ |
|---|---:|---:|---:|---:|---:|---:|---:|
| MegaCdII | 413,82 | 418,13 | 361,70 | 387,55 | 400,25 | 387,88 | -3,09 % |
| MegaCdII · rejeu | 496,29 | 475,70 | 444,27 | 449,93 | 471,98 | 459,45 | -2,65 % |
| MegaCd | 322,98 | 414,27 | 431,58 | 419,76 | 365,06 | 422,75 | +15,80 % |
| MegaCd · rejeu | 525,28 | 457,10 | 442,76 | 431,91 | 474,04 | 449,81 | -5,11 % |
| MegaDrive | 577,04 | 798,25 | 724,66 | 710,65 | 636,91 | 759,67 | +19,27 % |
| MegaDrive · rejeu | 894,09 | 862,47 | 826,45 | 757,15 | 819,94 | 844,07 | +2,94 % |
| MegaDriveII | 592,85 | 481,79 | 491,06 | 515,71 | 551,60 | 486,38 | -11,82 % |
| MegaDriveII · rejeu | 710,18 | 616,54 | 647,54 | 626,52 | 665,73 | 631,66 | -5,12 % |

Sur les deux modèles II et Pico, le paramètre `--long` porte chaque fenêtre à 1 200 trames. Les cinq fenêtres couvrent 6 000 trames, suivies du rejeu des mêmes 6 000 trames. Les compteurs de chaque unité, l’état, l’image et le CPU concordent à chaque fenêtre entre versions. L’interpréteur a été mesuré avec le binaire B.

| Machine | D avant | D après | Δ D | I après | D face à I | Min / médiane / max D après | Compilations |
|---|---:|---:|---:|---:|---:|---:|---:|
| MegaCdII | 487,82 | 521,71 | +6,95 % | 538,02 | -3,03 % | 465,01 / 538,71 / 557,87 | 40 |
| MegaCdII · rejeu | 524,88 | 542,09 | +3,28 % | 596,94 | -9,19 % | 523,97 / 536,46 / 559,83 | 0 |
| MegaDriveII | 696,84 | 714,87 | +2,59 % | 843,90 | -15,29 % | 574,22 / 762,07 / 773,64 | 88 |
| MegaDriveII · rejeu | 739,58 | 759,65 | +2,71 % | 882,09 | -13,88 % | 729,93 / 767,24 / 788,07 | 0 |
| Pico | 1519,69 | 1564,62 | +2,96 % | 1371,77 | +14,06 % | 1323,00 / 1585,18 / 1756,77 | 45 |
| Pico · rejeu | 1574,85 | 1654,97 | +5,09 % | 1674,82 | -1,19 % | 1507,40 / 1653,82 / 1848,75 | 0 |

Les baisses sur 300 trames des deux modèles II ne se reproduisent pas sur 6 000. Sur Mega-CD I, le rejeu baisse sur le premier couple et monte sur le second. Le coût local baisse dans les quatre comparaisons de la boucle isolée et les trois séries longues progressent en dynarec. La table est conservée. Le débit soutenu reste inférieur à l’interpréteur sur les trois rejeux longs.

#### BBC A, profil d’Elite après chauffe

Mesure distincte du relevé FPS. Binaire de `TimedExits`, Chips `82AD2566C559`, même MOS, ZDFS, BASIC, caractères, disque, état et image initiale. EventPipe, `dotnet-sampled-thread-time` et `dotnet-common`. Les 24 dernières secondes finissant sur la dernière sortie de `RunFrame` excluent le démarrage et la chauffe. Les durées échantillonnées sont inclusives et se recouvrent.

| Moteur | Trames en 30 s sous profileur | Route | Temps échantillonné | Part de RunFrame |
|---|---:|---|---:|---:|
| I | 8 796 | Carte, Tick | 16 649,6 ms | 73,1 % |
| I | 8 796 | Vidéo, Tick | 7 545,6 ms | 33,1 % |
| I | 8 796 | Lecteur, Intel8271Drive.TickCore | 1 280,2 ms | 5,6 % |
| I | 8 796 | Son, FlushPendingClock | 707,2 ms | 3,1 % |
| D | 7 922 | NativeRuntime.Invoke | 22 939,8 ms | 95,6 % |
| D | 7 922 | Video.RenderCachedScanout | 763,8 ms | 3,2 % |
| D | 7 922 | CompileX64Region | 153,8 ms | 0,6 % |

Sur les 30 s, le dynarec achève 102 863 351 instructions et capture 175 blocs contenant 989 instructions, sans divergence d’opcode. La trace masque l’essentiel du détail derrière l’appel natif. Elle ne permet pas de soustraire la part des périphériques du temps natif. La mesure de compilation incluant le démarrage ne décrit pas le régime soutenu. La route du lecteur passe par `Disks.Tick` à chaque cycle, y compris entre deux échéances du contrôleur.

#### BBC A, appels des blocs natifs vers les services

Elite, Release x64, base `Exits` de 40bec9730f avec les corrections ci-dessus. Compteurs temporaires dans les 18 services du 6502. Après 120 appels de chauffe, les 15 fenêtres de 60 appels produisent 899 trames CRTC, 11 650 628 instructions natives et 11 887 692 appels de service. Les 135 points de contrôle de l’état processeur, de l’image et du son restent identiques à ceux d’`Exits` en dynarec.

| Service | Appels |
|---|---:|
| Horloges en lecture et branchement | 8 858 362 |
| Écriture | 1 673 168 |
| Lecture-modification-écriture | 917 600 |
| Pile | 173 034 |
| Autres services de phase et de bus | 265 528 |

Les quatre premières lignes couvrent 99,76 % des instructions natives. Les lectures forment 2 421 294 suites terminées par un autre service, dont 542 173 appels isolés. Une suite peut traverser une branche ou plusieurs blocs. Elle ne constitue pas un groupe directement fusionnable. Le chronométrage interne d’un appel sur 211 inclut les périphériques et exclut une partie du passage de frontière. Il ne chiffre pas le seul coût de la transition. Le temps du banc instrumenté est exclu des références FPS.

#### BBC A, essai de regroupement retiré

Sur une lecture directe, le CPU traduit l’opération en code natif puis appelle le service d’horloge de la carte. L’essai `ReadRuns` regroupait jusqu’à quatre opérations par transition. Les opérandes étaient échantillonnés à chaque frontière. Une interruption, un arrêt, une modification du code ou une erreur du bus limitait l’exécution au préfixe validé. En contrepartie, les instructions intérieures perdaient leur point d’entrée natif réutilisable.

Elite sur BBC A en Release x64, ZDFS 0.90. Comparaison A/B/B/A après 120 appels de chauffe par démarrage. Même Acorn `4D4720EB7624`, même état initial, même disque, même rythme. A correspond à `Exits` (Chips `82AD2566C559`), B à `ReadRuns` (`F5759284A919`). Les deux passages de chaque version exécutent chacun 3 874 695 puis 7 775 933 instructions natives. Aucune divergence de cycles, CPU, pixels ou PCM aux 135 contrôles **entre versions du même moteur**. Les quatre différences de champs de CPU entre moteurs demeurent.

| Passage dynarec | 300 trames, FPS | 599 images CRTC suivantes, FPS | Blocs capturés sur la suite | Mo alloués sur la suite |
|---|---:|---:|---:|---:|
| A1 | 246,274 | 282,064 | 16 | 443,193 |
| B1 | 246,630 | 279,713 | 67 | 462,339 |
| B2 | 233,505 | 274,789 | 67 | 462,346 |
| A2 | 225,781 | 280,840 | 16 | 443,200 |

Sur les deux passages cumulés, la première partie passe de 235,58 à 239,89 FPS (+1,83 %), puis la suite de 281,45 à 277,23 FPS (−1,50 %). Le témoin interprété sur la suite donne 320,283 puis 317,757 FPS. En isolant les lectures et le saut sur 163 840 instructions, la médiane Release passe de 56,46 à 64,43 ns par instruction (+14,11 %). Le témoin interprété varie de 45,83 à 64,34 ns. Une seconde mesure, sur 327 680 instructions avec comptage des cycles du thread Windows, donne 170,25 à 138,05 cycles hôte par instruction en Release (−18,91 %) et 430,52 à 471,32 en Debug (+9,48 %). Aucune allocation dans ces boucles. Dispersion élevée et absence de bénéfice soutenu sur la machine. Le code et le binaire A sont rétablis. Les huit nouveaux cas de non-régression sur les arrêts, les changements de code et de données, l’interruption et la propagation d’erreur sont conservés. Les 29 cas incluant les deux boucles réussissent en Debug et Release sur A et B.

#### Z80, instructions et entrées natives par machine

Compteurs temporaires dans `Z80.Compilation.Builder.cs` au moment où le code natif termine chaque instruction. Banc Release x64, options et fichiers de `PageRead`. Les décomptes portent sur la vie du CPU dans le banc, préparation comprise. Mark III comprend le rejeu. Les 120 contrôles initiaux et chaque fenêtre de 240 trames conservent les mêmes images, CPU, états disponibles et entrées natives que la référence. Les comptes supplémentaires ne servent pas à mesurer les FPS.

| Machine | Appels de Run natif | Continuations | Instructions | HALT | JR | JP immédiat | ED répétable | DJNZ |
|---|---:|---:|---:|---:|---:|---:|---:|---:|
| SG1000 | 601 273 | 21 818 297 | 27 971 817 | 19 707 149 | 1 642 848 | 5 759 | 8 810 | 260 941 |
| GameGear | 503 302 | 3 859 103 | 12 487 401 | 0 | 391 724 | 2 148 358 | 9 139 | 441 847 |
| MasterSystem | 601 487 | 4 930 863 | 13 822 648 | 0 | 1 987 386 | 836 922 | 7 225 | 1 477 214 |
| MasterSystemII | 601 498 | 6 605 506 | 13 714 832 | 0 | 2 044 501 | 837 711 | 7 375 | 1 435 432 |
| MarkIII | 818 101 | 5 904 178 | 19 360 871 | 0 | 2 624 122 | 1 325 172 | 11 368 | 1 039 851 |

Une continuation peut rester dans le même bloc natif. Un appel de Run peut traverser de nombreuses continuations. La colonne DJNZ inclut aussi l’itération qui termine la boucle. Sur SG-1000, HALT représente 70,45 % des instructions. Aucune des quatre autres scènes ne l’exécute. Le comptage des JR et DJNZ mesure la fréquence des instructions, sans présumer que leur destination est locale. Dans `artifacts/References/Machines/Sega/Saturn/Mednafen/include/mednafen/hw_cpu/z80-fuse/`, `opcodes_base.c`, `z80_ops.cpp` et `z80.cpp` montrent le recul de PC sur HALT, l’incrément de R au fetch et la reprise sur interruption.

#### Z80, attente HALT sur une page de code stable

Le Z80 lit le premier HALT et vérifie l’octet courant. Sur une page directe versionnée, il compte dans le bloc natif les répétitions entières nécessaires pour atteindre ou franchir la prochaine échéance. Chaque répétition conserve son coût et son incrément de R. Une IRQ acceptée après EI, une page non garantie et un risque de débordement gardent la boucle ordinaire. Le PC reste sur HALT jusqu’à la reprise. La machine conserve le choix des échéances.

Les 22 contrôles Z80 passent en Debug et Release, dont cinq rapports de cycles, une modification du code, NMI et EI suivi de HALT avec IRQ en attente. Sur 8 192 tranches de 3 420 cycles, les 466 944 passages natifs deviennent 8 192. Avec les compteurs actifs, 13 séries totalisent bien 6 070 272 instructions. Mesure x64 A/B/B/A sans compilation par niveaux, 24 observations par version, en ns par tranche (minimum / moyenne / médiane / maximum).

| Configuration | Avant | Après | Écart des médianes |
|---|---:|---:|---:|
| Release | 594,37 / 805,09 / 760,52 / 1 177,05 | 193,21 / 280,87 / 257,29 / 441,22 | −66,17 % |
| Debug | 1 338,44 / 1 491,52 / 1 428,91 / 2 150,88 | 925,34 / 1 051,07 / 994,06 / 1 449,44 | −30,43 % |

Safari Hunting, Release x64, 40bec9730f avec les changements du worktree, Sega `3C34CC53C275`. Sur les premières 1 200 trames, la comparaison avec `PageRead` donne 1 444,99 → 1 329,60 FPS sur SG‑1000 et 1 441,48 → 1 330,14 sur SC‑3000. La fenêtre initiale de 240 trames descend de 430 à 390 et 393 FPS respectivement. Sur le même exécutable avec `--long`, le témoin A utilise Chips `AA3510BCC2AD` et B `B8B1FA7F0F28`. Chaque passage comprend 120 trames contrôlées, 600 de chauffe puis cinq fenêtres de 4 800. L’interpréteur est mesuré entre B2 et A2. FPS cumulés des deux passages par version.

| Machine | A1 | B1 | B2 | A2 | A | B | Écart | Interpréteur |
|---|---:|---:|---:|---:|---:|---:|---:|---:|
| SG‑1000 | 3 275,47 | 4 383,67 | 4 305,72 | 3 223,80 | 3 249,43 | 4 344,35 | +33,70 % | 5 147,43 |
| SC‑3000 | 3 258,69 | 4 420,81 | 4 500,20 | 3 184,04 | 3 220,93 | 4 460,15 | +38,47 % | 5 665,74 |

Les 120 empreintes CPU, vidéo et PCM et les cinq états, registres et images en fin de fenêtre concordent. Les entrées natives par passage passent de 271 553 500 à 30 950 483. Les allocations restent voisines de 4 989 Mo par passage en dynarec. Gain soutenu sur ces scènes, où HALT se répète. Les scènes mesurées sur Master System, Game Gear et Mark III n’exécutent aucun HALT.

#### Elite, décodage et travail du processeur hôte

Le 6502 prépare deux tables de 256 entrées dans `Mos.6502.Compilation.Decode.Table.cs` (NMOS et CMOS). Elles décrivent l’opération, l’adressage, la longueur, les fins de bloc et l’admissibilité en lecture directe. `Mos.6502.Compilation.Capture.cs` capture jusqu’à 16 instructions par défaut. Les 175 blocs et 989 instructions capturés sur Elite donnent 5,65 instructions par bloc à la compilation. Cette moyenne ne mesure pas la longueur des suites effectivement exécutées.

`Mos.6502.Compilation.Direct.Reads.cs` réclame encore chaque octet de code séparément, puis un appel d’horloge par instruction de lecture. `Dynarec.X64.Memory.cs` résout la page de chaque accès demandé. `Dynarec.X64.Calls.cs` préserve les valeurs vivantes, appelle le service puis vérifie la sortie. Côté CPU, `CommitReadCycles` avance le matériel et échantillonne les interruptions. Ces obligations expliquent pourquoi la compilation d’un bloc entier laisse encore des appels par instruction. Le profil ne chiffre pas séparément le coût des appels et celui du matériel.

Dans `artifacts/References/Machines/Acorn/BBC Micro/beebjit/jit_compiler.c`, le compilateur lit les tables d’opcodes et cumule les cycles jusqu’aux points d’entrée de branchement. Chez RML, le contrat du bus garantit la stabilité des pages directes durant les cycles d’une instruction. Un appel de continuation peut changer l’octet suivant. Une lecture hôte élargie doit donc rester dans une page directe, conserver les entrées de `Mos.6502.Compilation.Entries.cs` et relire le code à chaque frontière observable.

#### Elite, lecture groupée des octets de code écartée

L’essai `Packed` utilisait les lectures 16 et 32 bits de Common pour récupérer l’opcode et l’opérande du 6502 dans un même mot hôte, sur une même page directe. Les entrées intérieures et les appels d’horloge étaient conservés. Les 35 contrôles et deux boucles réussissent en Debug et Release. Huit nouveaux contrôles couvrent les alignements, les changements d’opérande, le retour à l’adresse zéro et la lecture retardée du dernier octet de JSR.

Sur 18 séries par version de 163 840 instructions x64 sans compilation par niveaux, les médianes Release passent de 47,13 à 53,03 ns pour les immédiats et registres et de 93,86 à 114,19 ns pour les accès absolus. Le témoin interprété varie de +12,1 % et +23,4 %. En Debug, le dynarec passe respectivement de 176,33 à 188,34 et de 304,76 à 289,88 ns. Allocations médianes nulles.

Sur Elite en Release, ZDFS 0.90, base 40bec9730f, Acorn `4D4720EB7624`, ordre A/B/B/A (Chips `82AD2566C559` / `FEC4116890EB`). Sur 300 trames, 236,42 → 242,82 FPS. Sur les 599 trames suivantes, 264,61 / 273,62 / 257,30 / 263,79 FPS, soit 264,20 → 265,21 FPS cumulés (+0,38 %). Même nombre de blocs compilés (40 puis 16) et 443,19 → 440,53 Mo sur la suite. Les 135 contrôles concordent par moteur, les quatre différences de contexte entre moteurs demeurent. La dispersion dépasse l’écart. Les sept fichiers de production et le binaire témoin ont été rétablis.

#### BBC Micro, horloges du lecteur Intel 8271

La méthode TickCore du lecteur représentait 5,6 % des échantillons de RunFrame en interpréteur sur Elite. Dans `Disks.cs`, le BBC avance désormais jusqu’à `NextClockEvent` et rattrape le temps avant un accès, un changement de média, une remise à zéro ou une sauvegarde. Il conserve chaque horloge pendant le transfert de flux. L’échéance est reconstruite par `Disks.State.cs` avec l’horloge du lecteur et `Intel8271.Drive.State.cs` publie tout changement de groupe après restauration. Le contexte garde sa structure.

La première variante recalculait l’échéance même pendant le transfert. La médiane Release augmentait de 22,35 à 26,71 ns par cycle (+19,5 %). Le signal existant `ClockGroupingChanged` indique désormais quand reprendre le calcul. Le test `AcornEmu.Bbc.Disk.Clock.Tests.cs` compare le lecteur à un témoin avancé cycle par cycle. Les 128 octets, les fronts NMI et l’état du lecteur concordent, y compris au rechargement après 17 octets, au reset et à l’éjection.

x64, compilation par niveaux désactivée, A/B/B/A, 18 séries par version. Médianes en ns par cycle de la carte.

| Parcours | Release avant | Release après | Écart | Debug avant | Debug après | Écart |
|---|---:|---:|---:|---:|---:|---:|
| 2 000 000 cycles au repos | 8,24 | 1,66 | −79,85 % | 30,99 | 3,60 | −88,38 % |
| Lecture de 128 octets | 23,35 | 23,15 | −0,86 % | 110,06 | 109,40 | −0,60 % |

Aucune allocation au repos. Médiane de 1 303 408 octets pour la lecture avec construction de la piste en mémoire dans les deux versions. La dispersion ne permet pas de conclure à un gain en transfert.

Sur Elite en Release, ZDFS 0.90, les 120 trames contrôlées et les 15 fins de fenêtre de `DriveClock` correspondent à `Exits` pour chaque moteur. Les cycles, le PCM et la vidéo concordent entre moteurs. Les quatre différences de contexte du CPU persistent. Après 300 trames, les 599 suivantes donnent 352,054 FPS en interpréteur et 306,944 en dynarec. Les mesures de 30 secondes ci-dessous utilisent le même binaire Chips `1A93E712180D` sur la base de `40bec9730f`, Acorn `4D4720EB7624` puis `C537DBD5C405`, avec 10 secondes de chauffe.

| Moteur | Trames avant | FPS avant | Trames après | FPS après | Écart |
|---|---:|---:|---:|---:|---:|
| Interpréteur | 9058 | 301,911 | 10771 | 359,023 | +18,92 % |
| Dynarec | 8630 | 287,648 | 9672 | 322,387 | +12,08 % |

Le dynarec achève 125 624 266 instructions, avec 175 blocs capturés et 0 divergence d’opcode. Il reste à -10,20 % de l’interpréteur. Le gain reproductible concerne le lecteur au repos. La paire chronométrée seule ne permet pas de lui attribuer la totalité des variations de la machine.

#### Z80, retours dans un bloc natif

Dans `Z80.Compilation.Instructions.cs`, la révision 10 reconnaît les retours locaux de JR, DJNZ et des répétitions ED, en plus de JP. Le calcul du déplacement signé à la compilation indique une entrée possible. `Z80.Compilation.Builder.cs` vérifie le PC réellement produit par l’instruction. Une modification de l’opérande ou une condition fausse conserve sa destination. Chaque retour repasse par les contrôles du budget, des interruptions, de la fenêtre mémoire et de l’opcode. Les transferts ED gardent leurs accès un par un. Les fichiers `opcodes_base.c` et `z80_ed.c` de z80-fuse dans Mednafen montrent le décrément de B et le recul du PC de deux octets en cas de répétition.

Les 26 contrôles de `Z80.Dynarec.Block.Tests.cs` et deux boucles réussissent sur les deux versions en Debug et Release x64. Les sept nouveaux cas vérifient le déplacement modifié en RAM, les deux modes du bus, DD et FD à la limite FFFF, et les échéances en cours de LDIR. A/B/B/A sans compilation par niveaux, 18 séries de 4 096 tours par version. Médianes en ns par tour de 32 incréments, sans allocation chronométrée.

| Boucle | Release avant | Release après | Écart | Debug avant | Debug après | Écart |
|---|---:|---:|---:|---:|---:|---:|
| DEC B et JR NZ | 1 004,04 | 751,94 | −25,11 % | 1 833,20 | 1 554,82 | −15,19 % |
| DJNZ | 760,27 | 587,27 | −22,76 % | 1 591,67 | 1 416,11 | −11,03 % |

Space Harrier PAL, Release x64, base `40bec9730f`, Sega `3C34CC53C275`, Chips A `B8B1FA7F0F28`, B `193A831E9EEB`. Les 120 trames contrôlées et les cinq fins de fenêtre concordent sur chaque modèle. Après 600 trames de chauffe, cinq fenêtres de 4 800 trames par passage. L’interpréteur est mesuré entre B2 et A2. FPS cumulés sur les deux passages dynarec de chaque version.

| Machine | A1 | B1 | B2 | A2 | A | B | Écart | Interpréteur |
|---|---:|---:|---:|---:|---:|---:|---:|---:|
| MasterSystem | 2348,94 | 2497,53 | 2465,19 | 2411,85 | 2379,98 | 2481,26 | +4,26 % | 3672,64 |
| MasterSystemII | 2554,88 | 2535,36 | 2597,92 | 2602,22 | 2578,33 | 2566,26 | -0,47 % | 4073,67 |

Les deux passages B dépassent les deux passages A sur Master System I. Sur Master System II, B1 est inférieur à A1 de 0,76 % et B2 à A2 de 0,17 %. Les plages des deux versions se chevauchent. Aucun gain global mesurable sur cette scène. Les allocations dynarec passent de 5 526 à 5 525 Mo par passage sur les deux modèles. Le décompte des continuations inclut les retours locaux, même sans passage par le répartiteur. Il passe de 63 718 374 à 66 209 579 puis de 95 640 531 à 96 341 583 respectivement. Le gain isolé est reproductible. Les deux machines restent derrière leur interpréteur.

### 8.3 Dreamcast, du premier défaut à la sortie

**Chronologie des corrections sur Mortal Kombat Gold.** Sur la première série ×1 restaurée puis avancée de trois trames, divergence SH‑4 à la trame 1, image à la 2 et PCM à la 8. Le contrôle attendu à `8C02C782` avec un solde de 448 arrivait à `8C02C798` avec 439. Reconstitution de la facturation et des préfixes avant échéance, slot solidaire et SR de sortie conservé. Pour le FPSCR, reprendre les effets de [FRCHG](https://www.renesas.com/en/document/mas/sh-4-software-manual#page=294) et [LDS](https://www.shared-ptr.com/sh_insns.html). La conversion de −12 à `8C16950C` produisait `C100000C` au lieu de `C1400000`. Après normalisation, les 11 contrôles ciblés et les 17 957 transformations de la première trame concordaient. La comparaison de la RAM a ensuite isolé la valeur R1 à préserver en sortie mémoire, `8C2207E0`. Avec troncature, 1 + ¾ d’ULP doit donner `3F800000` au lieu de `3F800001`. Le mode d’arrondi de l’hôte doit être restauré à la sortie.

**Chronologie des événements.** `Clock` a isolé sept octets divergents dus au réarmement du SCIF à la restauration. À la trame 46, la 182ᵉ lecture TMU différait avec le SH‑4 natif. La première commande différente, numéro 4 727, suivait un accès mémoire et une sortie non respectée. Les arrêts forcés entre blocs masquaient le défaut. Les contrôles `Boundary` et `Entry` conservent la différence entre acceptation d’une IRQ et entrée après facturation de l’instruction. Les 50 contrôles SH‑4 ciblés ont réussi. Les images intermédiaires restent un contrôle distinct.

| Rejeu public Release x64, 120 trames | Interruptions identiques en source, retour et cycle d’entrée | Lectures TMU identiques | Trames identiques SH‑4, RAM, commandes TA, VRAM, PCM | Images identiques au pixel près |
|---|---:|---:|---:|---:|
| ×1 | 819/819 | 480/480 | 120/120 | 64/120 |
| ×8 | 521/521 | 160/160 | 120/120 | 51/120 |

**Démarrage à froid ×8.** `Saved8` et `Replay8`, rendu synchrone Direct3D 11, 22 commandes et 4 722 appels par moteur avec la même Flash de départ `7F1FFD16170A41D0`. Les 22 captures concordent et aucun reset Holly ni exception SH‑4 n’a été relevé. Sur les 25 077 interruptions, des différences d’entrée se concentrent sur 92 trames du BIOS. À la trame 347, la 471 908ᵉ lecture TMU arrive 46 192 cycles plus tôt en natif. Après la trame 605, les 623 979 lectures restantes concordent. Les empreintes RAM diffèrent 4 149 fois et la vidéo 46 fois. Les commandes TA, la VRAM et le PCM concordent pendant le rejeu. Le redémarrage signalé dans l’application reste à vérifier dans ce contexte d’utilisation.

**Coût à froid.** EventPipe, `Replay8`, 10,024 s autour des trames 1 320 à 1 385, fil d’émulation actif pendant l’introduction. Pourcentages inclusifs. Le chemin de préparation domine cette fenêtre. Au total le SH‑4 atteint 145 736 installations et 341 371 595 sorties `CodeMissing` sur le rejeu. Le coût à chaud en combat est une question différente.

| Fonction sur le thread d’émulation | Part du temps échantillonné |
|---|---:|
| `NativeRuntime.Install` | 87,69 % |
| `SharedCodeCache.Acquire` | 54,66 % |
| `CompileX64Region` | 39,80 % |
| `Fingerprint` | 29,20 % |
| `RegionOptimizer.ForwardLocals` | 16,87 % |
| `WindowsX64Unwind.Registration.RegisterX64` | 13,75 % |
| `Sh4PortableFrontend.ReleaseRetiredResumeSources` | 5,16 % |
| `NativeRuntime.Invoke` | 4,79 % |

Les séries `Exits` et `Exits8` de 4.2 se terminent chacune à 237 domaines. Avec les entrées initiales, elles comptent 6 068 et 11 412 installations. Appels de service à ×1 puis ×8, `Prefetch` 4 057 200 puis 1 352 409, `FloatTransform` 2 089 309 puis 696 710, `FloatInnerProduct` 1 449 600 puis 483 205. Aucun de ces compteurs ne donne une durée.

**Audio.** Sur `Audio`, 1 011 PC et 1 480 jeux de registres ARM7DI divergeaient parmi les 2 200 premiers échantillons, malgré un PCM identique sur 120 trames. La suite arithmétique contournait les contrôles de fin d’échantillon et de FIQ. Après correction et report commun, `AudioBound` donne zéro écart sur ces échantillons et 19/19 cas ciblés en Release. Sur 5 518 lots et 88 281 échantillons, les durées AICA instrumentées sont passées de 356,31 à 372,17 ms en interpréteur (+4,5 %) et de 159,72 à 175,14 ms en natif (+9,7 %). Un seul passage, variation du témoin comprise. Conserver la correction fonctionnelle et isoler son coût avant optimisation.

**DSP actif en isolation.** `RefreshRingBuffer` met à jour RBP et RBL sans invalider les instructions pour la seule modification du registre `2804`. Cinq lots de seize permutations entre `0` et `2001` après compilation, étape DSP et contrôle MEMS compris. Les 80 invalidations sont supprimées. Le service de lecture de `SampleUnpack` corrige `DYN0004`. Les 65 536 entrées ont été confrontées à la table et les 15 cas ciblés ont réussi sur x64. Le DSP était arrêté dans la scène de combat.

| Lot de 16 | Minimum (µs) | Moyenne (µs) | Médiane (µs) | Maximum (µs) | Allocations médianes (octets) |
|---|---:|---:|---:|---:|---:|
| Avant | 228 982,0 | 237 646,3 | 231 093,9 | 261 220,3 | 90 235 632 |
| Après | 36,5 | 47,5 | 37,8 | 81,2 | 7 168 |

**Rendu et arrêt.** `BlankFixed` et `BlankFixedThread` restent à la séquence 15 après l’arrêt au lieu de 16. Une seule écriture Flash a suivi son marquage. Sur `BlankAll`, 120 VBlank et 120 publications par moteur, séquence 123 maintenue après arrêt. L’état invité initial normalisé concorde (`AE0481B7283D0B28D8…`). Les registres, cycles, RAM et PCM concordent. 36 empreintes vidéo intermédiaires diffèrent. Sur la série distincte `Video` à ×1, les 240 comparaisons entre source et publication concordent, y compris le pas de 2 560 octets pour 640 × 480. Entre moteurs, 11 images divergent d’un niveau de rouge sur le pixel (264, 444). Ce phénomène apparaît aussi entre deux témoins interprétés. Il est visible avant publication. Sa cause interne précise reste à isoler, sans déduire qu’il explique toutes les autres différences.

#### Domaines du SH‑4 et reprise avant échéance

Flycast sépare le slot de la fin de bloc. Le SH‑4 de RML doit aussi reprendre avec son état de débit réel. Les premières sorties visaient presque toujours une instruction compilée dont seuls l’historique de débit ou le budget de préfixe différaient. `Sh4.Compilation.Constants.cs` définit l’index de traduction. Les bits 0 à 31 portent le PC invité, 32 à 36 l’historique et 37 à 51 la limite du préfixe. Seul le PC invité sert à l’adressage matériel. Les différences de statut, d’environnement flottant et de vue qui affectent le code restent contrôlées. `Sh4.Compilation.Control.cs` rejoint le préfixe admissible quand la tranche finit avant le bloc complet. La durée d’une instruction et la cadence des périphériques ne changent pas.

Mortal Kombat Gold, lancement public, Release x64, 120 trames contrôlées puis 600 trames supplémentaires. `Dreamcast.Fps.Reference.cs` conserve cette fenêtre sous `DiagnosticContinuation` sur demande explicite. Compteurs activés, empreintes avant et après en dehors du chronométrage. Une mesure par ligne, sans substitution à la référence FPS. Le nombre d’images différentes est celui des 120 contrôles par rapport à l’interpréteur du même ratio. Les sorties et compilations concernent les 600 trames suivantes.

| Ratio | Série | Durée (s) | FPS | Sorties code manquant | Compilations SH‑4 | Images différentes |
|---|---|---:|---:|---:|---:|---:|
| ×1 | Interpréteur `IssueWindow` | 28,777 | 20,85 | — | — | — |
| ×1 | Dynarec `IssueWindow` | 46,287 | 12,96 | 225 052 026 | 1 666 | 53 |
| ×1 | Dynarec `IssueIndex` | 12,649 | 47,44 | 6 944 571 | 1 666 | 13 |
| ×1 | Dynarec `IssuePrefix` | 12,384 | 48,45 | 939 038 | 1 666 | 17 |
| ×1 | Dynarec `Links` | 10,067 | 59,60 | 939 038 | 1 666 | 10 |
| ×8 | Interpréteur `IssueWindow` | 7,396 | 81,13 | — | — | — |
| ×8 | Dynarec `IssueWindow` | 13,193 | 45,48 | 31 715 571 | 2 790 | 57 |
| ×8 | Dynarec `IssueIndex` | 8,678 | 69,14 | 7 621 943 | 2 790 | 48 |
| ×8 | Dynarec `IssuePrefix` | 7,409 | 80,98 | 324 683 | 2 790 | 51 |
| ×8 | Dynarec `Links` | 6,971 | 86,07 | 324 683 | 2 790 | 51 |

Empreintes Chips dans cet ordre, `A5663212E2A8`, `8DFB4CF66890`, `92BB52A7DA35` et `F43E9D1D085F`. `IssueIndex` place l’historique dans l’index. `IssuePrefix` y ajoute la limite du préfixe. `Links` ajoute les liaisons et les protections du lot commun. À ×1, 218 107 558 sorties dues au seul historique tombent à 116. À ×8, 24 093 766 tombent à 150. Les domaines après 120 trames passent dans les deux cas de 237 à 8. La taille du code augmente de 41 264 740 à 42 456 104 octets à ×1 et de 64 586 332 à 66 302 168 à ×8. La taille des tables passe de 9 175 040 à 7 899 136 et de 12 544 000 à 11 358 208 octets. Les 51 cas SH‑4 ciblés ont réussi en Debug et Release.

**Fidélité.** Sur les 600 trames, 2 001 556 694 unités comptées à ×1 et 2 001 556 696 à ×8 dans chaque série native. L’interpréteur et les quatre séries natives ont les mêmes états invités aux deux extrémités de leur ratio, `34BE834BB463` puis `7B25FF6883E7` à ×1 et `883DAAE37224` puis `98008F600789` à ×8. Même image finale, respectivement `441C00BF5E95` et `3123CC23C9E6`. Sur les contrôles, les traces natives d’IRQ et TMU avant et après concordent, 819 et 480 à ×1, 521 et 160 à ×8. Les soldes `Cycles + Prepaid` concordent aussi entre moteurs. Le champ `Accepted` diffère entre moteurs pour 187 et 20 IRQ, déjà avant ces changements. Les contrôles par trame divergent sur la vidéo. La restauration courante est réversible mais `InitialReferenceMatches` est faux sur les dix passages. La signature antérieure reste intacte. Aucune de ces cadences n’est homologuée.

#### Dreamcast, premier pixel différent dans le rendu Direct3D 11

Sur Mortal Kombat Gold, même état Practice, rendu synchrone sans OIT, trois trames de chauffe. `Pvr.Dx11.Renderer.cs` charge les sommets et les indices avant le dessin, comme `Flycast/core/rend/dx11/dx11_renderer.cpp` (474–521). Le relevé du tampon de couleur se fait juste après les dessins, avant la présentation. Le contrôle final porte sur toutes les images rendues à l’application.

- **×1.** Sur 42 trames, deux passages interprétés diffèrent à la trame 2. Le dynarec diffère du premier témoin aux trames 7, 8 et 21. Les 45 jeux de sommets, indices et matrices concordent, chauffe comprise. Le pixel (264, 444) varie déjà sur la surface Direct3D, entre `42 4B 66 FF` et `42 4B 67 FF` en BGRA.
- **Premier dessin concerné.** La liste opaque écrit ce pixel noir avec `DrawIndexed(138, 4562, 0)`, avant les transparences. TSP `20802476`, TCW `000A5800`, ISP `8A800000`, PCW `808C000A`. Rejouer ce dessin 64 fois sur des cibles isolées avec les mêmes entrées GPU donne 64 résultats identiques. Deux séries de 45 dessins vers une cible flottante donnent les mêmes rouges multipliés par 255, soit 102,501947 puis 102,595331. L’empreinte de texture est identique. Ces expériences changent la cible ou l’ordre de soumission et ne prouvent pas la cause du dernier bit.
- **×8.** La comparaison intégrale des 147 456 000 octets par moteur retrouve 24 images différentes sur 120. Chacune diffère d’un seul octet, le rouge du même pixel, à 103 en interpréteur et 102 en dynarec. Les 41 surfaces sources ont les mêmes sommets, indices et matrices. Huit diffèrent au point observé. Les contrôles CPU, RAM, entrées d’interruption, TA, VRAM et PCM concordent.

Ce résultat concerne les passages instrumentés. Il ne permet pas de reclasser les écarts des anciennes séries, ni d’expliquer les déformations ou les redémarrages en application. Les comparaisons restent exactes, sans masque de couleur. Les sondes et leurs captures ont été retirées. Le banc Release a été reconstruit sans elles.

#### Dreamcast, ce qui diverge avant la première interruption différente

Au retour d’exception ou à l’écriture de SR, `Sh4.Interpreter.Integer.Opcodes.cs` appelle le contrôleur pendant l’instruction. `Sh4.Interpreter.Execution.cs` en décompte ensuite les cycles, dans le même ordre que `Flycast/core/hw/sh4/interpr/sh4_opcodes.cpp` (835, 1903, 1920) et `sh4_interpreter.cpp` (21–27). Le dynarec débite le bloc avant l’appel. `Accepted` date la décision du contrôleur. `Clock` date l’entrée dans le gestionnaire. Pour `IssueWindow` interprété et `Links` natif, les 187 écarts sur 819 à ×1 sont de 4 ou 5 cycles et les 20 sur 521 à ×8 sont de 32 cycles. Tous concernent la source `0x320`. Ils disparaissent à l’entrée du gestionnaire. Ce contrôle ne demande aucun décalage d’IRQ.

Au démarrage ×8 de `Saved8` et `Replay8`, 525 adresses de retour et 142 cycles d’entrée diffèrent sur 25 077 IRQ. Les premiers retours distincts surviennent à la trame 347, cycle 1 382 120 320. La première différence d’horloge d’entrée survient à la trame suivante. La source et la trame de chaque événement concordent.

**Cause antérieure à ces écarts.** Après le dernier tick commun à 1 380 817 088, le SH‑4 change de taille de transfert flottant avec `FSCHG`. L’exécution enchaînée passe au mode `0x40001`, avec une copie de contrôle encore à `0x140001`. Au cycle 1 380 828 744, l’interpréteur a chargé 1 dans FR4 avec `FLDI1` à `8C099324`. La traduction a fusionné ce chargement et la négation en une écriture ultérieure de −1. Une sortie `Stop` indue à `8C099326` précède cette écriture. FR4 vaut encore 0, puis la reprise calcule −0. Le retour forcé après chaque bloc resynchronise le mode et masque le défaut. La sonde sans rupture de chaîne reproduit l’état des deux passages initiaux. La trace de sortie indépendante confirme les deux valeurs de mode.

#### Dreamcast, mode de contrôle des blocs enchaînés

`Sh4.Compilation.Control.cs` publie sur la sortie liée les deux mots de contrôle calculés pour le répartiteur, seulement si le bloc a écrit directement un registre de contrôle. Les vérifications du successeur portent ainsi sur le mode du bloc réellement choisi. Le passage par `CommitKey` reste réservé au retour au moteur. Révision du frontend SH‑4 23. `Sh4.Resume.Registers.Tests.cs` alterne la taille de transfert, branche et contrôle les bits de −1 à chaque tour. Avant correction, 267 résultats erronés en natif et aucun en interpréteur. Après correction, zéro dans les deux cas. Les 53 cas SH‑4 passent en Debug et en Release.

À froid, mêmes 610 premières trames à ×8, avec la Flash de `Saved8`. Avant, 525 adresses de retour et 142 cycles d’entrée différaient. Après, les 3 716 entrées concordent en trame, source, PC et horloge. Les 841 195 lectures TMU concordent en trame, cycle effectif, canal et valeur. Les 610 images, les commandes TA, la VRAM et le son concordent. Les 13 écarts SH‑4 et RAM restants sont exactement aux trames 593 à 605, également différentes entre les deux témoins interprétés. La trame 347 concorde sur tous ces contrôles.

Sur l’état Practice, Release x64 avec compteurs, même protocole de 120 trames vérifiées puis 600 chronométrées que `Links`. Bibliothèque Chips `D754B68B5EBF` avant, `5130B96DF96E` après. Les lignes ci-dessous comparent les deux exécutables de cette paire, avec les mêmes moteurs AICA qu’auparavant.

| Ratio | Moteur | KeyBase, FPS | KeySync, FPS | Écart | Sorties SH‑4 Stop avant → après |
|---|---|---:|---:|---:|---:|
| ×1 | Interpréteur | 19,642 | 20,676 | +5,26 % | Sans objet |
| ×1 | Dynarec | 51,657 | 55,012 | +6,49 % | 658 875 → 600 |
| ×8 | Interpréteur | 81,285 | 82,633 | +1,66 % | Sans objet |
| ×8 | Dynarec | 72,693 | 88,560 | +21,83 % | 223 526 → 600 |

Le champ `Stop` compte une classe de sorties. Après correction, 937 372 recherches à ×1 et 321 892 à ×8 aboutissent encore à du code déjà compilé après un retour `CodeMissing`. Les empreintes invitées en début et fin des 600 trames et la dernière image concordent. Sur les 120 contrôles, seule l’image diffère entre moteurs, 8 fois à ×1 et 45 fois à ×8. Deux témoins interprétés diffèrent eux-mêmes sur 5 et 9 images. Le gain de cohérence est reproduit par le test autonome. Cette paire seule ne mesure pas un gain de vitesse reproductible.

#### Dreamcast, du démarrage à froid au combat avec des entrées identiques

`Dreamcast.Fps.Reference.cs` consigne les secondes de l’horloge AICA avant et après le démarrage contrôlé. L’option `RML_DC_BOOT_RTC` du banc permet de rejouer à froid l’heure initiale du témoin par les registres publics, puis la console avance seule. Le protocole d’écriture suit `Aica.Rtc.cs` et `Flycast/core/hw/aica/aica_if.cpp`. L’application et l’horloge hôte restent inchangées.

`BootRtc`, bibliothèque `5130B96DF96E`, Release x64, ×8, Flash initiale `7F1FFD16170A41D0`, 22 commandes. Les deux moteurs commencent à 2 429 599 533 et finissent à 2 429 599 627 secondes AICA. Les écarts SH‑4 et RAM des trames 593 à 605 disparaissent. Les 4 722 appels concordent en PC, cycles, historique des unités, état SH‑4, flottants, RAM, commandes TA, VRAM, séquence et audio. Les 25 077 entrées d’IRQ concordent y compris en PC de retour et en cycle d’entrée. Le relevé antérieur à la facturation de l’instruction diffère 6 139 fois. Les 1 465 174 lectures TMU concordent en trame, cycle effectif, canal et valeur.

Les 22 captures de fin de commande sont identiques. Les empreintes de **4 706 images sur 4 722** concordent, premier écart à la trame 4 550. Ces 16 écarts n’ont pas été comparés octet par octet. Ce banc ne reproduit aucun redémarrage ni exception, avec le rendu synchrone et sans OIT. Il ne valide pas les autres conditions d’affichage de l’application.

Le SH‑4 effectue 145 289 compilations et 5 710 222 retours `CodeMissing`, dont 5 565 148 vers du code déjà présent. L’ARM7 effectue 2 460 compilations et 93 869 retours de ce type. Aucun des deux ne remonte de faute ou d’instruction non prise en charge. Ces comptes incluent le démarrage et le changement de scène. Les empreintes par trame excluent ce passage des relevés officiels de débit.

### 8.4 Contrôles existants à réutiliser

| Domaine | Sources existantes | Ce que doit exercer la comparaison |
|---|---|---|
| Cache générique | [Dynarec.Cache.Corrections.Tests.cs](../tests/RetroMediaLab.Chips.Tests/Common/Dynarec/Dynarec.Cache.Corrections.Tests.cs) | Valider le retrait local d’un alias, les pages disjointes, les liens secondaires et la durée de vie croisée des instances. |
| SH‑2 et SH7095 | [Sh2X64BlockTests.cs](../tests/RetroMediaLab.Chips.Tests/CPU/Hitachi/Sh2X64BlockTests.cs), [Sh2InlineIdleTests.cs](../tests/RetroMediaLab.Chips.Tests/CPU/Hitachi/Sh2InlineIdleTests.cs), [Sh2MappedMemoryTests.cs](../tests/RetroMediaLab.Chips.Tests/CPU/Hitachi/Sh2MappedMemoryTests.cs), [Sh2NativeCachedReadTests.cs](../tests/RetroMediaLab.Chips.Tests/CPU/Hitachi/Sh2NativeCachedReadTests.cs) | Contrôler le code réécrit, les délais de lecture, la dernière instruction du budget et le slot avec IRQ. |
| Saturn | [Smpc.Timing.Tests.cs](../tests/RetroMediaLab.Chips.Tests/Controllers/Hitachi/SMPC/Smpc.Timing.Tests.cs), [Saturn.Sound.Cpu.Tests.cs](../tests/RetroMediaLab.LocalEmulationTests/Emulation/Sega/SegaEmu/Saturn.Sound.Cpu.Tests.cs), [Saturn.Cd.Transfer.Tests.cs](../tests/RetroMediaLab.LocalEmulationTests/Emulation/SegaEmu/Saturn.Cd.Transfer.Tests.cs) | Suivre la ligne d’IRQ et le PCM avant et après le premier écart de commande, séparément par mode CD. |
| DSP | [Scu.Dsp.Compilation.Tests.cs](../tests/RetroMediaLab.Chips.Tests/Controllers/Yamaha/SCU/Scu.Dsp.Compilation.Tests.cs), [Scsp.Hardware.Tests.cs](../tests/RetroMediaLab.Chips.Tests/SegaEmu/Scsp.Hardware.Tests.cs), [Aica.Dsp.Tests.cs](../tests/RetroMediaLab.Chips.Tests/SegaEmu/Aica.Dsp.Tests.cs) | Vérifier programme stable, écriture d’un mot, changement de tampon et reprise. |
| Dreamcast | [Sh4.Cycles.Ratio.Tests.cs](../tests/RetroMediaLab.Chips.Tests/CPU/Hitachi/SH4/Sh4.Cycles.Ratio.Tests.cs), [Dreamcast.Boot.Tests.cs](../tests/RetroMediaLab.LocalEmulationTests/Emulation/Sega/SegaEmu/Dreamcast.Boot.Tests.cs), [Dreamcast.Memory.Tests.cs](../tests/RetroMediaLab.LocalEmulationTests/Emulation/Sega/SegaEmu/Dreamcast.Memory.Tests.cs) | Rejouer les mêmes instructions continues et coupées à chaque frontière. Contrôler démarrage et rendu hors compteurs. |
| Sega 8/16 bits et 32X | [Sega.Machine.Integration.Tests.cs](../tests/RetroMediaLab.LocalEmulationTests/Emulation/Sega/SegaEmu/Sega.Machine.Integration.Tests.cs) et [Mega32XCodeWindowTests.cs](../tests/RetroMediaLab.LocalEmulationTests/Emulation/Sega/SegaEmu/Mega32XCodeWindowTests.cs) | Comparer les choix publics indépendants. Inclure fenêtre protégée et changement de banque aux frontières de bloc. |
| Acorn 8 bits | [Mos.6502.Dynarec.Corrections.Tests.cs](../tests/RetroMediaLab.Chips.Tests/CPU/MOS/MCS6500/6502/Mos.6502.Dynarec.Corrections.Tests.cs), [AcornEmu.Bbc.Interrupt.Wiring.Tests.cs](../tests/RetroMediaLab.LocalEmulationTests/Emulation/AcornEmu.Bbc.Interrupt.Wiring.Tests.cs), [AcornEmu.Master.Tests.cs](../tests/RetroMediaLab.LocalEmulationTests/Emulation/AcornEmu.Master.Tests.cs) | Contrôler la vue du code et les fronts VIA avant et après accès latéral, avec ou sans coprocesseur. |
| System 5 | [AcornEmu.System.Private.Clock.Tests.cs](../tests/RetroMediaLab.LocalEmulationTests/Emulation/AcornEmu.System.Private.Clock.Tests.cs) et [AcornEmu.System.Disk.Transfer.Tests.cs](../tests/RetroMediaLab.LocalEmulationTests/Emulation/AcornEmu.System.Disk.Transfer.Tests.cs) | Comparer transitions des périodes privées et accès au VIA avec un transfert actif. |
| ARM | [Arm26.Dynarec.Block.Tests.cs](../tests/RetroMediaLab.Chips.Tests/CPU/ARM/Common/ARM26/Arm26.Dynarec.Block.Tests.cs) et [Acorn.Emu.Archimedes.Board.Tests.cs](../tests/RetroMediaLab.LocalEmulationTests/Emulation/Acorn.Emu.Archimedes.Board.Tests.cs) | Distinguer code déjà préchargé, écriture en mémoire, état des caches et changement de page. |

#### SF‑7000, validation de la ligne Astra 6.3

BOMBER, même disquette, BIOS et contexte que le tableau de référence. Les six passages de contrôle de 120 trames concordent avec le témoin interprété pour le numéro, les touches, le CPU, l’image et le PCM. La sauvegarde immédiatement après restauration redonne les octets du contexte. Dans chaque configuration, 216 108 entrées natives pendant le contrôle dynarec et zéro en interpréteur. La mesure séparée utilise les binaires `Current` sans les compteurs détaillés, dix secondes de chauffe et trente secondes de jeu. Les empreintes des fichiers, du CPU et de la vidéo de départ sont identiques à celles du contrôle correspondant.

| Configuration | Chips | Trames I / s | FPS I | Trames D / s | FPS D | D/I |
|---|---|---:|---:|---:|---:|---:|
| Debug | `41B7FFB67FCC` | 11782 / 30,001 | 392,719 | 12099 / 30,001 | 403,283 | 1,027 |
| DebugOptimized | `5ACCA5E949D8` | 148898 / 30,000 | 4963,226 | 71515 / 30,000 | 2383,807 | 0,480 |
| Release | `3D991F99BD8E` | 141781 / 30,000 | 4726,012 | 72274 / 30,000 | 2409,110 | 0,510 |

Pour une exécution par case, le rapport est favorable en Debug uniquement. Par rapport à la ligne historique Refonte chip, écarts de débit observés en Release de +0,70 % en interpréteur et +9,33 % en dynarec. Ils ne permettent pas d’attribuer ce changement à une correction isolée. Aucun remplacement de l’état ou de l’image témoin de la Saturn et de la Dreamcast. Les séries diagnostiques de ces deux machines sont exclues du tableau.

<a id="couverture"></a>
### 8.5 Ce que les postes de coût changent pour chaque machine

Les 37 noms correspondent aux lignes de 8.1. Dreamcast compte une fois, ses deux ratios se comparent séparément. Les deux autres cartes SG‑1000 sont des variantes contrôlées en plus. Les temps proviennent des lots indiqués en 8.2 et 8.3. Les programmes de contrôle et les rejeux de jeux répondent à deux questions différentes.

| Modèles de 8.1 | Contrôle effectué | Ce qui limite encore le résultat et où intervenir |
|---|---|---|
| Saturn | NiGHTS, `Routes` sur 1 200 trames. `BoundRun` retrouve les neuf contrôles de 120 trames sur les deux moteurs de `Latency`. `Dispatch` reproduit les neuf champs sur les mêmes 120 trames sans compteurs. Sur deux passages de 30 s par version, les sauts calculés x64 portent le dynarec de 79,356 à 83,878 FPS (+5,70 %, 11,9221 ms/trame). L’interpréteur atteint 143,719 FPS sur 30 s (6,9580 ms/trame). Les deux moteurs retrouvent la même scène, différente de l’ancienne référence. | Les trois CPU expliquent 5,19 ms de surcoût sur le diagnostic initial des routes. La baisse du coût isolé des [sauts calculés](project/chips/Common/Dynarec.Performances.md) ne suffit pas à combler les 4,9641 ms/trame d’écart observées. Les quatre passages restent sous les 92,819 FPS de `BoundRun`. L’origine de cet écart reste à déterminer. Voir le [détail Saturn](project/emulations/Sega/Saturn/Saturn.Tests.FPS.md). Relever le solde aux frontières de bus et aux fins de tranche des trois CPU. Il reste à isoler l’IRQ sonore par rapport à l’ancienne référence. |
| Dreamcast | Mortal Kombat Gold, contrôles sur 4 722 trames à ×8, 25 077 entrées d’IRQ identiques. Sur les fenêtres de 600 trames en combat, rapport D/I de 2,66 à ×1 et de 1,07 à ×8. | Sur 16 trames du rejeu, seule la vidéo diffère. Comparer les cibles de rendu utilisées dans l’application et le banc. Réduire les recherches de blocs déjà présents et le coût de traduction à froid. |
| Sf7000 | BOMBER, six contrôles puis `Registers` en Release. 120 trames avec commandes et quatre groupes de 4 096 en attente. | La copie des registres est supprimée. Le natif reste à 54 % du débit interprété en attente clavier. Distinguer les transitions de service de la vérification des frontières entre deux accès. |
| Sg1000, Sc3000, MarkIII, MasterSystem, MasterSystemII, GameGear | Safari Hunting, Space Harrier et Lemmings, comparaison des six cartes à entrées et durées invitées fixes en 8.2. | Le surplus d’allocations du premier passage Mark III tombe à 127,84 Mo. Au rejeu sans compilation, 2 296,70 FPS natifs contre 3 316,97 interprétés. Isoler les services et l’enchaînement à chaud. |
| MegaDrive, MegaDriveII, Pico | Sonic, Comix Zone et Sonic Gameworld. Au rejeu Banked, 576,66, 491,67 et 1 269,69 FPS natifs. | Réduire les accès indirects aux registres et les coûts du premier passage de Comix Zone. La dispersion sur Pico nécessite une comparaison répétée. Le SVP exige une cartouche qui le monte. |
| MegaCd, MegaCdII | Final Fight CD à ×1, deux 68000 et Z80. À chaud, 425,45 FPS natifs sur la première carte avec accès direct aux registres et 381,25 sur la seconde avant ce changement. | L’interpréteur reste devant à 511,55 et 447,41 FPS. |
| ThirtyTwoX, MegaCdThirtyTwoX | Deux SH7095, même empreinte sur les cinq trames des deux cartes et des deux moteurs. | Les trois BIOS du scénario Space Harrier manquent. Remplacer le programme court par le scénario de référence pour chiffrer les changements de banque, les conflits de bus et la composition des images. |
| AcornSystem1, AcornSystem2, AcornSystem3, AcornSystem4 | Programmes ROM, RAM, cycles et sorties. Sur System 3 en Release, le 6502 natif prend 1,849 ms contre 2,086 ms en interpréteur, le 6809 prend 3,028 contre 1,913 ms. | Séparer l’effet des vues stables et celui des opérations à phases sur le bus. Le 6809 doit conserver les effets des préfixes et de l’indexation. System 1 se contrôle sur ses sorties d’affichage. |
| AcornSystem5, AcornAtom, AcornElectron | Horloges, écriture et lecture sur ROM de contrôle, avec et sans programmation du CRTC sur System 5. | Réduire la durée des séquences d’horloge privées avant le prochain accès partagé. Conserver les fronts visibles du VIA et les contraintes de l’ULA. La vitesse d’une simple suite 6502 ne couvre pas ces cartes. |
| BbcMicroModelA, BbcMicroModelB, BbcMicroModelBPlus, BbcMicroModelBPlus128 | Sélection de banque, RAM et sortie sur ROM de contrôle. Model A et B servent de témoins. | Mesurer les transitions ROMSEL et les périodes sans changement de fenêtre. La dispersion atteint aussi les témoins. Aucun gain général à déduire du B+ seul. |
| BbcMaster128, BbcMasterCompact, BbcMasterET | Sélection de banque, vues privées, phases, cycles et empreintes sur les trois modèles. | Dans les vues de 5.3, résoudre les permissions à la sélection de page. Garder la dépendance à l’adresse de l’instruction sur la RAM d’ombre. La médiane native reste supérieure à la durée interprétée. |
| BbcMaster512, BbcMasterTurbo | Comparaison locale et sur thread auxiliaire, synchronisations Tube, 80186 et 65C102. | Avancer seulement du crédit acquis avant le premier échange ou la prochaine IRQ. Comparer les quatre combinaisons de moteurs sur le programme réel. Le regroupement des échanges ne résout pas le coût des deux moteurs natifs. |
| AcornArchimedes, AcornA3000, AcornA3010, AcornA3020, AcornA4000 | ARM2, ARM3 et ARM250 contrôlés au niveau du processeur. Le relevé antérieur A3010 de 2.2 reste distinct. | Raccorder le contrôle de 5.4 à chaque carte, avec ses permissions MEMC, son DMA vidéo et ses IRQ. Mesurer la longueur des suites réellement réutilisées au-delà des deux mots en vol. Aucun nouveau débit de jeu déduit du test ARM26. |

**Ordre de grandeur à gagner.** Avec `FullWords`, le temps moyen par trame Saturn passe de 7,00 ms en interpréteur à 15,82 ms en natif. Il faut donc économiser **8,82 ms par trame** pour atteindre la parité, soit 55,75 % du temps natif. Si les 74,45 % d’échantillons du couple SH‑2 reflétaient exactement sa part du temps écoulé et si tout le reste restait fixe, il faudrait diviser son temps par environ quatre. Ce calcul indique l’ampleur du problème. Les échantillons incluent les appels de bus et de services et ne permettent pas d’en attribuer toute la durée à la traduction.

**Où placer le travail.** D’après les références de 2.3, une liaison résolue doit aller directement à sa cible tant que sa vue reste valide. La puce décrit ce qui termine une suite. La machine indique le premier événement qui peut en changer un effet. Le moteur commun assure la liaison et son retrait. Un registre lu par le logiciel, une écriture observable par l’autre CPU, une interruption acceptée ou un changement de page interdisent de prolonger la suite sans traitement de cet effet. Les opérations purement locales peuvent rester dans le code natif entre ces limites. Pour le SF‑7000, l’écart moyen en Release est de 0,2035 ms/trame, sur une boucle Z80 et un calendrier de périphériques différents. Le même seuil de longueur ou de durée appliqué à toutes les puces ne répondrait à aucun de ces deux diagnostics.

### 8.6 Conditions d’acceptation d’un lot

1. **Identifier la paire.** Consigner base Git, modifications, empreintes des binaires, hôte, architecture, mode, configuration, réglages de compilation, média, firmware, état initial et chronologie des entrées. Conserver les mêmes versions des dépendances des deux côtés. Vérifier le moteur réellement exécuté par chaque unité active.
2. **Contrôler la progression.** À nombre de trames fixé, comparer échéances, effets de bus, registres, compteurs, IRQ, images, PCM et sorties. Au premier désaccord, consigner le premier effet divergent, remonter jusqu’à son producteur et conserver l’oracle indépendant. Un écart présent chez deux témoins exige aussi une explication.
3. **Séparer les coûts.** Mesurer d’abord l’unité sur sa charge, puis son intégration et enfin la machine. Distinguer compilation à froid, état chaud, invalidations, retours de service, temps propre et attente. Relever les allocations et la taille de code. Utiliser les traces détaillées uniquement sur le chemin qui le justifie.
4. **Chronométrer les deux moteurs.** Pour la série historique de débit, 10 s de chauffe et 30 s de mesure. Conserver les contrôles fonctionnels en dehors de la fenêtre chronométrée. Pour chaque changement sensible, comparer avant et après à paramètres constants, en Debug et Release, et en DebugOptimized pour une ligne complète de machine. Alterner les passages si la dispersion empêche de conclure.
5. **Décider.** FPS = trames terminées / secondes hôte. Durée en ms = 1 000 / FPS. Accélération = débit après / débit avant. Écart relatif = 100 × (accélération − 1). Publier étendue, moyenne et médiane des séries disponibles. Le dynarec doit dépasser l’interpréteur au-delà de la dispersion, à travail équivalent et sans ralentir l’interpréteur. Réduire les coûts aux endroits effectivement mesurés. Retirer les expériences sans gain et documenter séparément les coûts nécessaires à la correction.
6. **Ne pas confondre les résultats.** Une validation sur douze trames ne démontre ni le débit durable, ni la stabilité au démarrage, ni l’absence de perte sur un programme non sollicité. Le bilan de 8.5 distingue les résultats obtenus des validations encore absentes. Le facteur ×400 reste un objectif.
