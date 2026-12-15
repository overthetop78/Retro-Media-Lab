# SCU — autonomie, corrections et dynarecs natifs

Référence avant modification : `62daebfd0`, branche `osd-support`. Après : worktree courant, sans commit. Validation locale : Windows x64, .NET 10.0.16, 14 décembre 2026.

## Réalisation

- [x] Autonomie et organisation
  - [x] Créer `Interfaces/IScu.Bus.cs` et `Saturn/Hardware/Memory/Services/Saturn.Scu.Bus.cs` ; adapter les trois consommateurs Saturn au type `Scu`.
  - [x] Déplacer et découper les membres actifs dans `Services/Dma/`, `Dsp/`, `Interrupts/`, `Timers/`, `Registers/` et `Contracts/`, avec des noms à points.
  - [x] Supprimer les anciennes implémentations Interpreter/Alternative et leurs contrats remplacés, après vérification des consommateurs ; conserver uniquement le moteur commun actif.
- [x] Corrections matérielles
  - [x] Modifier les déclenchements DMA, D2AD, l'arrêt forcé DSTP, la file événementielle et le reset.
  - [x] Modifier les timers : rechargement arrêté, valeur zéro égale à 512, comptage et sélection de ligne.
  - [x] Corriger les opérations DSP 32/48 bits, C/V/Z/S, conditions NZS, incréments parallèles et conservation des demi-cycles.
  - [x] Modifier IST pour retirer uniquement les causes acquittées ; tester une nouvelle demande de même source sans effacer les autres demandes.
  - [x] Créer les contextes explicites et les tests permanents SCU associés.
- [x] Traduction native
  - [x] Créer `Contracts/Scu.Dsp.Native.Operation.cs` et `Services/Dsp/Compilation/Scu.Dsp.Native.Translation.cs` : décodage et sémantique DSP communs, uniquement à la compilation.
  - [x] Créer les traductions `X64/Scu.Dsp.X64.Compiler.cs`, `X86/Scu.Dsp.X86.Compiler.cs` et `Arm64/Scu.Dsp.Arm64.Compiler.cs`, utilisant les émetteurs communs.
  - [x] Créer `Scu.Dsp.Native.Runtime.cs` : cache, invalidation, ABI commune, exécution et propriété des ressources natives.
  - [x] Modifier le reset et `Saturn.Machine.Dispose()` pour libérer les blocs ; compléter les tests de restauration, auto-modification, fetch antérieur au DMA et callback ENDI réinitialisant le SCU.
- [x] Validation et bilan
  - [x] Compiler Chips et SegaEmu en Debug et Release ; exécuter les seuls tests directement concernés par le DSP natif.
  - [x] Mesurer registres, avancement inactif, transfert DMA complet, IRQ/acquittement et DSP ; consolider les résultats ci-dessous.
  - [x] Supprimer `Scu.Dsp.Measurement.cs`, `Scu.Intrinsic.Measurement.cs`, les trois scripts de ce lot et les relevés consolidés après arrêt des processus de test ; conserver les deux DLL Baseline pour les comparaisons de suivi.

## Architecture et comportements

Le SCU reste dans `Chips/Controllers/Sega/SCU`. Aucun lien vers SegaEmu, MediaEngine ou une instance concrète de SH-2. L'adaptateur Saturn assemble le bus et ses signaux. `Sh2Bus.CheckWait` devient public, avec son corps conservé. Aucun service commun `Common/Dynarec` n'a été modifié.

Le décodage construit des opérations de traduction internes. Les backends émettent directement du code machine avec `X64.Emitter`, `X86.Emitter` et `Arm64.Emitter`. Aucun `DynamicMethod`, aucun rappel du décodeur de l'interpréteur. Le backend x86 réalise les opérations 64 bits avec des paires 32 bits ; le backend ARM64 emploie les opérations scalaires communes.

Le code emploie `Native.Platform`, les descripteurs ABI Windows/Linux et `Native.ExecutableMemory` existants. `X64.CodeBuffer` étant limité à Windows dans son implémentation actuelle, il n'est pas étendu ni dupliqué : le cache possède directement les allocations exécutables communes. Les blocs sont des fonctions feuilles ; seuls les registres volatils autorisés sont utilisés, ou les registres préservés sont sauvegardés/restaurés en x86. Les tableaux d'état et de données sont empruntés et épinglés pendant l'appel.

Le mode public `ScuDspExecutionMode` expose Interpreter, X64, X86 et Arm64. L'interpréteur reste sélectionné par défaut et disponible sur toutes les plateformes. Une demande de backend ne correspondant pas à l'architecture hôte est rejetée explicitement.

Le cache appartient à chaque SCU. Une génération invalide le programme après écriture hôte, DMA vers la RAM programme ou restauration ; les blocs remplacés sont libérés. Reset et Dispose libèrent les allocations. Le cache et le mode hôte ne font pas partie du contexte invité. Les blocs chaînent leurs branches internes connues et respectent les budgets, les slots différés et les opérations parallèles. Un DMA actif ou un breakpoint limite l'exécution au pas requis par le scheduler commun. Les opérations DMA réutilisent les mêmes fonctions matérielles, sélectionnées lors de la compilation. ENDI est publié avant la mise à jour finale du PC, y compris si son callback réinitialise le SCU.

Le contexte version 1 conserve les registres, RAM DSP, opérations DMA occupées, interruptions en attente, timers et phase d'horloge. Les configurations de débogage et le code compilé restent hors contexte. La valeur VER 4 est celle du moteur historique ; aucune association avec une révision physique n'est inventée.

## Validation fonctionnelle

Les 62 cas interpréteur/DMA/timers/contextes déjà réussis en Debug et Release restent acquis. Les validations DMA et timers inchangées n'ont pas été relancées. Les 35 nouveaux cas ciblés passent en Debug et Release : ALU et transferts parallèles, conditions, branches différées, boucles, END/ENDI, huit formes DMA dans les deux modes temporels existants, budgets impairs, isolation, cache, restauration, acquittement sélectif et réarmement d'une source.

Les comparaisons portent sur le contexte binaire complet, les RAM et les interruptions après chaque budget. Les tests de blocs chauds et les mesures n'observent aucune allocation durant l'exécution stabilisée. Le test de DMA vers la RAM programme injecte une opération interne existante : il valide l'invalidation et l'instruction déjà lue, sans constituer une vérification exhaustive du décodage matériel de toutes les commandes DMA DSP.

| Cible | Implémentation | Validation d'exécution |
| --- | --- | --- |
| Windows x64 | Réalisée | Tests Debug/Release et mesures locales |
| Linux x64 | Réalisée, ABI System V | Reportée sous WSL par l'utilisateur |
| Windows/Linux x86 | Réalisée, ABI cdecl | Reportée sur un hôte adapté |
| Windows/Linux ARM64 | Réalisée, ABI correspondante | Reportée sur un hôte adapté |

Compilation Chips/SegaEmu : zéro erreur et zéro avertissement en Debug et Release. Le complément FPS Saturn ci-dessous est en cours ; les premières mesures antérieures ne comprenaient pas cette validation machine. Les traductions x86/ARM64 compilent comme code C#, mais leur code machine n'a pas été exécuté ici.

## Protocole des mesures

Même processus de test, mêmes données et même configuration pour chaque paire. Les DLL avant/après sont identifiées et vérifiées en Release ; la référence est chargée dans un contexte collectible libéré en finally. Les relevés instables réalisés pendant la montée en optimisation ont été écartés. Le protocole retenu fixe `DOTNET_TieredCompilation=0` et `DOTNET_TieredPGO=0` pour les processus de mesure uniquement, sans changement de production ni réglage système permanent.

Intrinsèques généraux : cinq passages A/B/B/A, dix valeurs par version, 1 024 opérations de chauffe ; un million d'opérations par échantillon pour registres/IRQ, 10 000 pour l'avancement inactif et 4 096 transferts de 2 048 octets pour le DMA. Les appels avant/après utilisent des délégués préparés. Le transfert complet inclut les écritures de registres et l'acquittement ; les mémoires finales sont comparées intégralement. Le bus de test est équivalent pour les deux versions ; les résultats concernent ce bus synthétique.

DSP : quatre programmes déterministes de 256 mots (NOP, alternance ADD/SUB/AD2 avec retour ALU vers AC, opérations parallèles sur MD, boucle LPS avec branche). Sept passages A/B/B/A, quatorze valeurs par moteur ; chaque valeur couvre 64 appels de 65 536 cycles, soit 2 097 152 instructions. Échauffement et remplissage du cache avant les mesures chaudes. L'exécution du bloc initial et sa compilation sont mesurées séparément. Les mesures de compilation sont des observations uniques, sensibles au premier JIT des fonctions du compilateur ; elles ne sont pas des médianes de campagne.

Les tableaux donnent médiane avant → après et variation du temps `(après/avant − 1) × 100` ; une valeur négative indique un temps gagné. Les distributions min/moyenne/médiane/max sont conservées dans le même document ci-dessous.

### Intrinsèques généraux

| Configuration | Opération | Avant (ns) | Après (ns) | Δ temps | Allocations après |
| --- | --- | ---: | ---: | ---: | ---: |
| Debug | RegisterRead | 5,751 | 5,582 | -2,92 % | 0 octet |
| Debug | Idle512Cycles | 760,030 | 18,920 | -97,51 % | 0 octet |
| Debug | Dma2048Bytes | 19 467,651 | 15 366,296 | -21,07 % | 0 octet |
| Debug | MaskedIrqAcknowledge | 26,189 | 43,588 | +66,44 % | 0 octet |
| Release | RegisterRead | 3,485 | 3,301 | -5,27 % | 0 octet |
| Release | Idle512Cycles | 230,705 | 4,540 | -98,03 % | 0 octet |
| Release | Dma2048Bytes | 2 918,848 | 1 783,667 | -38,89 % | 0 octet |
| Release | MaskedIrqAcknowledge | 8,678 | 14,037 | +61,75 % | 0 octet |

L'acquittement IRQ coûte davantage : la version corrigée retire effectivement les demandes de la file ; l'ancienne ne le faisait pas. Aucun coût de traduction ni construction de chaîne dans ces chemins.

### DSP chaud : interpréteur → natif x64

| Configuration | Programme | Interpréteur (ns/instr.) | Natif (ns/instr.) | Δ temps | Allocations natives chaudes |
| --- | --- | ---: | ---: | ---: | ---: |
| Debug | NOP | 23,555 | 8,050 | -65,82 % | 0 octet |
| Debug | ALU | 83,725 | 13,547 | -83,82 % | 0 octet |
| Debug | Parallel | 149,213 | 27,659 | -81,46 % | 0 octet |
| Debug | Loop | 49,271 | 5,197 | -89,45 % | 0 octet |
| Release | NOP | 6,881 | 5,428 | -21,11 % | 0 octet |
| Release | ALU | 17,461 | 10,998 | -37,01 % | 0 octet |
| Release | Parallel | 24,152 | 28,244 | +16,94 % | 0 octet |
| Release | Loop | 7,329 | 5,253 | -28,32 % | 0 octet |

Le programme parallèle Release reste plus coûteux en natif sur cette charge synthétique. Le gain n'est donc pas universel ; l'interpréteur reste le choix par défaut. Les premiers chemins CIL ont été abandonnés et leurs mesures ne sont pas présentées comme celles du backend natif.

### Compilation et premier appel

| Configuration | Programme | Compilation d'un bloc (µs) | Allocation gérée de compilation | Premier appel avec remplissage (µs) |
| --- | --- | ---: | ---: | ---: |
| Debug | NOP | 44 081,3 | 289 568 octets | 53 284,5 |
| Debug | ALU | 11 082,9 | 593 560 octets | 77 624,2 |
| Debug | Parallel | 43 294,8 | 1 199 328 octets | 350 710,2 |
| Debug | Loop | 10 095,8 | 297 304 octets | 8 125,9 |
| Release | NOP | 62 642,2 | 289 200 octets | 19 504,0 |
| Release | ALU | 2 902,0 | 593 336 octets | 11 193,3 |
| Release | Parallel | 12 914,8 | 1 199 104 octets | 39 468,0 |
| Release | Loop | 2 728,9 | 297 080 octets | 1 101,4 |

L'allocation gérée à la compilation est distincte de l'allocation exécutable commune. Le premier appel traite 256 instructions et peut remplir plusieurs blocs ; sa mesure intervient après la compilation isolée, sans réutiliser ce bloc isolé. Les coûts initiaux ne doivent pas être mélangés au coût des blocs déjà compilés.

### Distributions complètes des échantillons

| Configuration | Charge | Version | Minimum | Moyenne | Médiane | Maximum | Unité |
| --- | --- | --- | ---: | ---: | ---: | ---: | --- |
| Debug | RegisterRead | Avant | 5,575 | 6,654 | 5,751 | 11,415 | ns/opération |
| Debug | RegisterRead | Après | 5,521 | 6,202 | 5,582 | 10,508 | ns/opération |
| Debug | Idle512Cycles | Avant | 745,610 | 760,684 | 760,030 | 777,630 | ns/opération |
| Debug | Idle512Cycles | Après | 18,210 | 18,833 | 18,920 | 19,430 | ns/opération |
| Debug | Dma2048Bytes | Avant | 19 353,247 | 19 550,137 | 19 467,651 | 20 036,475 | ns/opération |
| Debug | Dma2048Bytes | Après | 15 183,008 | 15 446,392 | 15 366,296 | 15 860,889 | ns/opération |
| Debug | MaskedIrqAcknowledge | Avant | 25,616 | 26,178 | 26,189 | 27,437 | ns/opération |
| Debug | MaskedIrqAcknowledge | Après | 42,771 | 44,128 | 43,588 | 46,162 | ns/opération |
| Debug | NOP | Interpréteur | 23,001 | 24,444 | 23,555 | 30,098 | ns/instruction |
| Debug | NOP | Natif | 7,729 | 8,430 | 8,050 | 11,737 | ns/instruction |
| Debug | ALU | Interpréteur | 82,355 | 84,902 | 83,725 | 92,573 | ns/instruction |
| Debug | ALU | Natif | 13,241 | 13,713 | 13,547 | 14,928 | ns/instruction |
| Debug | Parallel | Interpréteur | 146,473 | 149,459 | 149,213 | 153,198 | ns/instruction |
| Debug | Parallel | Natif | 27,015 | 28,335 | 27,659 | 34,511 | ns/instruction |
| Debug | Loop | Interpréteur | 48,009 | 49,848 | 49,271 | 57,869 | ns/instruction |
| Debug | Loop | Natif | 5,031 | 5,324 | 5,197 | 7,103 | ns/instruction |
| Release | RegisterRead | Avant | 3,087 | 3,471 | 3,485 | 3,871 | ns/opération |
| Release | RegisterRead | Après | 3,235 | 3,489 | 3,301 | 4,026 | ns/opération |
| Release | Idle512Cycles | Avant | 229,950 | 235,764 | 230,705 | 254,050 | ns/opération |
| Release | Idle512Cycles | Après | 4,530 | 4,566 | 4,540 | 4,820 | ns/opération |
| Release | Dma2048Bytes | Avant | 2 775,781 | 3 154,739 | 2 918,848 | 3 805,322 | ns/opération |
| Release | Dma2048Bytes | Après | 1 716,504 | 1 941,104 | 1 783,667 | 2 510,205 | ns/opération |
| Release | MaskedIrqAcknowledge | Avant | 8,379 | 8,799 | 8,678 | 9,398 | ns/opération |
| Release | MaskedIrqAcknowledge | Après | 13,656 | 14,094 | 14,037 | 14,554 | ns/opération |
| Release | NOP | Interpréteur | 6,385 | 6,880 | 6,881 | 7,248 | ns/instruction |
| Release | NOP | Natif | 5,069 | 5,432 | 5,428 | 5,780 | ns/instruction |
| Release | ALU | Interpréteur | 15,818 | 17,378 | 17,461 | 19,080 | ns/instruction |
| Release | ALU | Natif | 10,699 | 11,753 | 10,998 | 15,644 | ns/instruction |
| Release | Parallel | Interpréteur | 22,324 | 25,482 | 24,152 | 34,425 | ns/instruction |
| Release | Parallel | Natif | 24,213 | 29,478 | 28,244 | 36,877 | ns/instruction |
| Release | Loop | Interpréteur | 7,177 | 7,872 | 7,329 | 11,686 | ns/instruction |
| Release | Loop | Natif | 5,088 | 5,598 | 5,253 | 7,600 | ns/instruction |

## Références et limites

Les anciennes mesures de registre restent historiques : Debug 4,727 → 4,361 ns ; Release 1,743 → 2,461 ns (+41,18 % de temps). Leur protocole n'est pas reconstruit uniquement pour les reproduire ; elles ne sont pas fusionnées avec le nouveau banc.

Sources : [manuel Sega SCU ST-097-R5-072694](https://antime.kapsi.fi/sega/files/ST-097-R5-072694.pdf), [bulletins techniques DSP](https://antime.kapsi.fi/sega/files/Sattechs.pdf), [errata ST-210-110194](https://docs.exodusemulator.com/Archives/SegaDTSMirror/antime/docs/ST-210-110194.pdf), implémentations locales Yabause et Mednafen dans les références Saturn. Le Timer1 ne se recharge sur HBlank que lorsqu'il est arrêté ; la phase sous-diviseur est réinitialisée au chargement. Cette précision ne constitue pas une reproduction électrique de tous les signaux internes.

Les résultats valident les cas effectivement testés, sans certification exhaustive de toutes les instructions/révisions matérielles ni des plateformes différées. Les timings DMA existants restent partagés entre les moteurs. Aucun parseur optique, moteur graphique ou scheduler SH-2 n'a été réécrit pour ce chantier.

## Complément demandé : FPS Saturn avant décision du moteur

- [ ] Référence avant SCU
  - [x] Créer dans `artifacts/Tests_Machines/Sega/Saturn/Temporary/` les trois sources Sega du commit `62daebfd0` et un projet de compilation ciblé utilisant les DLL Chips Baseline existantes ; produire les assemblies de référence dans `Baseline/Debug` et `Baseline/Release`.
- [ ] Extension du banc Saturn existant
  - [x] Ajouter `Benchmarks/Saturn.Scu.Performance.cs` au projet existant et une entrée dédiée dans `Saturn.Input.Runner.cs` ; rejouer la séquence Sega Rally PAL conservée, mesurer 50 images de chauffe puis trois blocs de 200 images avec mêmes entrées, et publier vidéo/PCM/états CPU/cache DSP.
  - [x] Créer les résultats sous `Results/` pour Baseline interpréteur et Current interpréteur/natif en Debug et Release ; conserver les 35 tests acquis, sans les relancer.
- [ ] Décision et clôture
  - [x] Compléter ce Markdown avec le tableau DSP intrinsèque existant et les FPS mesurés ; décider du moteur par défaut sur ces résultats.
  - [ ] Supprimer uniquement les sources/projets temporaires de compilation de référence après usage, sans toucher aux références de test préexistantes.

### Premiers résultats Saturn (complément en cours)

Sega Rally PAL : séquence de course conservée, 3 372 images rejouées, 50 images de chauffe, puis trois segments successifs de 200 images, mêmes entrées. Le processus démarre avec tiering/PGO désactivés dans les deux versions. Assemblies chargées dans le contexte normal, dans des processus distincts. Référence Sega recompilée avec les trois sources d'assemblage du commit `62daebfd0` et les DLL Chips de référence déjà conservées. Compilation ciblée Debug/Release de cette référence : zéro erreur et zéro avertissement.

Premières médianes Release : référence interpréteur 133,237 FPS ; SCU courant interpréteur 139,159 FPS ; natif x64 sélectionné 142,643 FPS. Les vidéos initiales, les fins de segments et le PCM concordent avec la référence. Cependant, le cache natif reste vide sur cette séquence : ces mesures ne démontrent pas un gain d'exécution DSP. La dispersion entre passages ne doit pas être attribuée au dynarec inactif.

Les jeux documentés comme candidats DSP (Sonic R, Quake, Burning Rangers) ne sont pas présents dans le dossier Saturn consulté. Leur emplacement est demandé pour compléter un scénario qui sollicite réellement le DSP ; l'exécution devra le confirmer. Piste de sélection : [discussion de développeurs sur l'utilisation du DSP](https://segaxtreme.net/threads/scu-dsp-for-matrix-transformation.24242/). Cette piste n'est pas une validation dans SegaEmu.

### Mesures Sega Rally PAL terminées

Le jeu, le BIOS EUR, la séquence de commandes, la mémoire initiale et le moteur audio sont les mêmes pour toutes les cellules. SH-2 interprété, CD Block HLE, SCSP Legacy et DSP SCSP interprété ; seul le moteur DSP du SCU est sélectionné différemment dans les deux cellules courantes. Aucun limiteur/VSync d'interface graphique ; mesure directe des appels RunFrame du banc existant.

Les trois segments correspondent aux mêmes intervalles invités dans chaque processus, après le même rejeu. Ce sont trois fenêtres successives d'une même course, et non trois redémarrages indépendants. Les médianes et gains ci-dessous restent des observations sur ce scénario ; ils ne constituent pas une preuve d'accélération du DSP.

| Configuration | Référence avant SCU (FPS) | Après, DSP interpréteur (FPS) | Δ FPS | Après, natif x64 sélectionné (FPS) | Δ FPS |
| --- | ---: | ---: | ---: | ---: | ---: |
| Debug | 26,574 | 26,548 | -0,10 % | 27,228 | +2,46 % |
| Release | 133,237 | 139,159 | +4,45 % | 142,643 | +7,06 % |

Retour à la référence Release après les autres passages : 133,433 / 134,101 / 134,024 FPS, médiane 134,024 (+0,59 % par rapport aux 133,237 initiaux). Ce contrôle montre une dérive limitée de la référence ; les différences entre les deux modes courants ne sont pas attribuables à un DSP dont aucun bloc compilé n'est conservé sur cette séquence.

| Version | Configuration | Moteur sélectionné | Segment 0 | Segment 1 | Segment 2 |
| --- | --- | --- | ---: | ---: | ---: |
| Baseline | Debug | Interpreter | 27,640 | 26,574 | 26,195 |
| Current | Debug | Interpreter | 27,509 | 26,548 | 26,092 |
| Current | Debug | X64 | 27,771 | 27,228 | 26,327 |
| Baseline | Release | Interpreter | 131,984 | 133,237 | 134,480 |
| Current | Release | Interpreter | 143,771 | 139,159 | 135,428 |
| Current | Release | X64 | 145,128 | 142,643 | 141,330 |

Fidélité : pour les six cellules et le retour à la référence, les images initiales, les débuts/fins des trois segments, l'image finale et le PCM concordent. Les champs CPU finaux comparables (PC, PR, GBR, VBR, MACH, MACL) concordent. Les relevés les plus récents incluent aussi les champs internes : nombre d'interruptions 1, délai 0, cycles résiduels 0, IsIdle=false, instruction 8232. Les deux premiers relevés Release n'avaient pas inclus ces champs internes : aucune identité de compteur cumulatif n'est déduite des FPS ou du compteur résiduel.

Empreintes communes :
- Commandes : `0CF33BF8A699A73FB2AE9B2B0BC9947C86D5149EC8013BCAA181E88E2AFF91B9`.
- Vidéo initiale de course : `B3A3787E754548BCF7F37186B74EEE881AC235D48BE365EEBAA93A2531B7F398`.
- Segment 0, début : `FE23FD69DA72CD43C0280969BC64361077DE338DD955492AB715CF32B78754C0` ; fin : `57EF3C19CD7F342B6727AF158CFB3E5562F00E385CE723F9CFF1415D316FA0C5`.
- Segment 1, début : `57EF3C19CD7F342B6727AF158CFB3E5562F00E385CE723F9CFF1415D316FA0C5` ; fin : `2B040904E6AA4B819C36B4F69BC5E19FA5E8EE912B68E7173E98219D92879F1F`.
- Segment 2, début : `2B040904E6AA4B819C36B4F69BC5E19FA5E8EE912B68E7173E98219D92879F1F` ; fin : `DD0F5E5A0DEC7AAC7FB82051504CB6256BAD170E1CC24DA0B56F1EAA8EB0BB2F`.
- Vidéo finale : `688419B9EA6DE59F33D532E344F88A519B76126B56B41DB0678CB2DB8C5B28D8`.
- PCM : `A85CBFF8C276172E7054AD71313F38CEE4F76502BBAF161AF6F9B0F16BE8604A`.

| Configuration | DLL Chips avant (SHA-256) | DLL Chips après (SHA-256) |
| --- | --- | --- |
| Debug | `4406CD96D8943045D006CBE79656B8BE0414A84931EF545DB69F9531CC043B6F` | `02D263BAE096361E9C1D4EA90DD03C8BEB21BCD47BC2B917ACAEFE0ABA9E3312` |
| Release | `B326A68D21149E1249AB5A0EF155B2CC10168E0701AFC9FDE7C58FA01A4F15DD` | `F3F2D22E9F70F1600FD6A9B7DD99D09DD75A9B75D9C066318507110B95749210` |

### Décision restant à consolider

Le mode par défaut reste provisoirement **Interpreter**. Le natif gagne sur plusieurs charges intrinsèques, mais la charge parallèle Release coûte +16,94 % et la course Sega Rally ne démontre aucun bénéfice DSP : le cache est vide dans les deux cellules natives. Aucun changement de production n'est effectué pour transformer cette absence d'exécution en résultat favorable.

Cette réserve sur le DSP actif est levée par le contrôle Sonic R du 15 décembre ci-dessous. La décision du moteur pour le périmètre Windows x64 est également consignée ci-dessous. Linux, x86 et ARM64 restent reportés. Les 35 tests n'ont pas été relancés pendant ce complément FPS. Aucun commit.

## Contrôle NiGHTS demandé avant benchmark

- [ ] Comptage préalable en jeu
  - [x] Créer dans `artifacts/Tests_Machines/Sega/Saturn/Temporary/Scu.Probe/` une copie instrumentée de `Scu.Dsp.Interpreter.cs` et un compteur temporaire ; compiler une DLL de diagnostic sans modifier les sources de production.
  - [x] Modifier `Benchmarks/Saturn.Scu.Performance.cs` pour choisir la référence NiGHTS existante et enregistrer séparément les instructions du rejeu, de la chauffe et de 600 images de jeu, sans annoncer de FPS avec cette DLL instrumentée.
  - [x] Enregistrer les résultats NiGHTS dans ce Markdown, puis supprimer les sources et la DLL instrumentées et rétablir les DLL normales du banc.
- [ ] Suite conditionnelle
  - [x] Si le DSP exécute des instructions pendant le jeu, produire les mesures FPS Debug/Release × interpréteur/natif avec les DLL non instrumentées et les références avant SCU ; sinon documenter le compteur nul sans lancer ces quatre benchmarks.

### NiGHTS — comptage réel avant benchmarks

Contrôle du 14 décembre 2026, Release interpréteur, image NiGHTS PAL v1.001 déjà utilisée pour le ThreeDPad, BIOS EUR d'origine et mémoire initiale de 65 536 octets conservée. Séquence de référence : Spring Valley, Claris contrôlable. Une copie temporaire de l'interpréteur incrémente un compteur entier une fois par instruction réellement exécutée ; la production n'est pas instrumentée. Aucun FPS n'est mesuré avec cette DLL.

Le contrôle positif, dans une instance SCU distincte sans accès mémoire externe, exécute MVI puis END et retourne exactement **2 instructions**. Le compteur de l'instance du jeu est indépendant. Deux rejeux diagnostiques retrouvent les mêmes totaux ; le second localise les images actives.

| Phase | Images | Instructions DSP exécutées |
| --- | ---: | ---: |
| Initialisation du cœur | avant le rejeu | 0 |
| Rejeu complet jusqu'à la scène de référence | 2 790 | 23 058 |
| Intervalle où ces instructions sont exécutées | 90 à 196 | 23 058 |
| Chauffe après la scène | 50 | 0 |
| Séquence de jeu supplémentaire | 600 | 0 |

La capture de la dernière image active (196) a été ouverte et inspectée : elle montre le **logo Sega Saturn du BIOS**, pas NiGHTS en jeu. Le compteur ne progresse plus après cette phase sur le scénario contrôlé. L'image de départ en jeu correspond exactement à la référence `A0488E4AF000DB5A3276C3682C35CB56EBD227144E5A33FF295831ED179B1570` ; après les 600 images supplémentaires, elle vaut `5FA6BF81AEF0BA1CF8B6575EC547419FFDC6A3A8C0F30C131A9D390BC2EA03C1`.

Conclusion limitée à cette séquence : **aucune instruction DSP SCU observée pendant le jeu**. Les 23 058 instructions du BIOS ne sont pas attribuées au moteur géométrique de NiGHTS. Cela ne démontre pas une absence d'usage du DSP dans toutes les scènes du titre.

Les quatre benchmarks FPS NiGHTS ne sont donc pas lancés. Les 35 tests restent acquis et ne sont pas relancés. Le prochain contrôle pourra porter sur Sonic R lorsque son image sera disponible ; son activité devra également être constatée avant les mesures. Le chantier SCU reste ouvert et aucun commit n'est créé.

## Contrôle Sonic R demandé le 15 décembre

- [ ] Préparation du contrôle
  - [x] Ajouter Sonic R au banc Saturn existant et modifier `Saturn.Input.Games.cs` pour afficher le compteur diagnostic entre les séquences ; créer une copie instrumentée temporaire de l'interpréteur sous `Temporary/Scu.Probe/`, sans changer la production.
  - [x] Enregistrer une séquence de jeu Sonic R contrôlée visuellement, puis mesurer les instructions pendant 600 images de jeu ; garder séparée l'activité BIOS.
- [ ] Suite et conservation
  - [x] Si le DSP est actif en jeu, réutiliser cette scène pour les mesures FPS non instrumentées demandées ; sinon documenter ce contrôle avant toute autre campagne.
  - [x] Consolider les résultats dans ce document, rétablir les DLL normales et supprimer les sources/DLL de diagnostic temporaires après usage.

### Sonic R — activité DSP confirmée en course

Image Sonic R Europe nouvellement disponible dans le corpus Saturn, BIOS EUR d'origine, manette Saturn standard. Le banc existant a permis d'entrer en Grand Prix, Sonic, Resort Island, sans sauvegarde du jeu. La scène de départ est vérifiée visuellement : Sonic sur la piste, concurrents et chronomètre 00:02.40. La séquence de 3 690 images est conservée dans la référence Sonic R du banc, avec sa mémoire initiale.

La DLL de diagnostic exécute le même interpréteur avec un compteur exact par instruction. Le compteur passe de **20 518 084** à **25 738 773** pendant **600 images entièrement en course**, soit **5 220 689 instructions DSP**. Sonic avance dans le circuit pendant cette fenêtre (chronomètre final 00:14.40) ; les deux captures ont été ouvertes et inspectées. Ces instructions ne sont pas celles du logo BIOS.

Référence vidéo au départ : `5FD2016C5C84B447461FC886C63D6A194FA58A4EC14905EE75FB42C4137CF475`. Le compteur est isolé dans une DLL temporaire ; les FPS doivent être mesurés après restauration des DLL normales. Le contrôle Sonic R suffit pour sélectionner un candidat réellement actif : aucun essai Doom supplémentaire n'est nécessaire pour cette sélection.

### Sonic R — FPS avec DSP réellement actif

Protocole identique au complément Saturn : rejeu des 3 690 images de référence, 50 images de chauffe, puis trois fenêtres successives de 200 images. Sonic avance, avec de brèves directions droite/gauche identiques dans chaque cellule. Les fenêtres couvrent les mêmes intervalles invités et ne sont pas trois redémarrages indépendants. Les médianes caractérisent cette scène uniquement.

Les DLL de diagnostic sont retirées avant mesure. Le tiering/PGO .NET reste désactivé pour tous les processus, sans changement de production. Référence avant SCU : `62daebfd0`, assemblages Sega correspondants et DLL Chips Baseline conservées. SH-2 interprété, CD Block HLE, SCSP Legacy et DSP SCSP interprété identiques partout ; seule la sélection du DSP SCU change entre les deux moteurs courants. Linux, x86 et ARM64 restent reportés.

| Configuration | Avant SCU (FPS) | Après interpréteur (FPS) | Gain vs avant | Après natif x64 (FPS) | Gain vs avant | Natif vs interpréteur courant |
| --- | ---: | ---: | ---: | ---: | ---: | ---: |
| Debug | 26,139 | 25,660 | -1,83 % | 26,905 | +2,93 % | +4,85 % |
| Release | 130,686 | 135,739 | +3,87 % | 133,431 | +2,10 % | -1,70 % |

| Version | Configuration | DSP | Fenêtre 0 | Fenêtre 1 | Fenêtre 2 |
| --- | --- | --- | ---: | ---: | ---: |
| Baseline | Debug | Interpreter | 21,842 | 26,139 | 28,938 |
| Current | Debug | Interpreter | 21,448 | 25,660 | 29,132 |
| Current | Debug | X64 | 22,657 | 26,905 | 30,186 |
| Baseline | Release | Interpreter | 110,979 | 130,686 | 143,532 |
| Current | Release | Interpreter | 114,173 | 135,739 | 150,560 |
| Current | Release | X64 | 111,893 | 133,431 | 148,625 |

Contrairement à Sega Rally, le DSP SCU est sollicité en course dans Sonic R : le contrôle séparé compte 5 220 689 instructions en 600 images et les deux passages natifs se terminent avec 117 entrées compilées en cache. Ce nombre d'entrées n'est pas présenté comme un compteur d'instructions.

Fidélité : pour les six cellules, les images initiales, les débuts/fins des trois fenêtres, l'image finale et le PCM concordent. Tous les champs CPU primitifs relevés concordent également : PC, PR, GBR, VBR, MACH, MACL, nombre d'interruptions, délai, cycles résiduels, IsIdle et instruction. Les cycles résiduels valent 3 ; cela ne constitue pas un compteur cumulatif d'instructions SH-2.

Les écarts faibles restent des observations sur une séquence et trois fenêtres appariées, pas une preuve universelle de gain/régression. En particulier, le coût des corrections SCU, la compilation éventuelle de blocs et le coût de leur exécution ne doivent pas être confondus. Aucune optimisation de production n'est ajoutée pour améliorer artificiellement ce banc.

Empreintes communes de la campagne Sonic R :
- Commandes : `1F75B1C290E094127FBD2F4427AC2560D82C99AF34C09904AA8BA77D2CDB566B`.
- Vidéo initiale : `5FD2016C5C84B447461FC886C63D6A194FA58A4EC14905EE75FB42C4137CF475`.
- Fenêtre 0, début : `B1ED27412DA8394D6D75B87D9C95B667B6DCE25C9E1B848DBA9E5F6EF030EFFA` ; fin : `8FCD4795F3726142FAA48E2686377E2DDD2E5C853162FD5F1B4C75F27CF4CD5A`.
- Fenêtre 1, début : `8FCD4795F3726142FAA48E2686377E2DDD2E5C853162FD5F1B4C75F27CF4CD5A` ; fin : `F56A071DD0680ABC04C6EB76AEF89D98D223C77A1F58608B5DE76A636A94E357`.
- Fenêtre 2, début : `F56A071DD0680ABC04C6EB76AEF89D98D223C77A1F58608B5DE76A636A94E357` ; fin : `8075DB9A0B2487BB3162C8532D429943CD88C7507E93DC5B3FF7CC166F5959F4`.
- Vidéo finale : `4C2730FF7110CB98B8746A35DBF0CFEFED2C5D8B11CA9320A9F5C07BF6443DBF`.
- PCM : `BCF6650A38E122A720BD65768C1C975535E39A0F98369BEFE771A0CBDBCB710B`.

### Décision pour le moteur par défaut

**Maintien d'Interpreter par défaut.** Le natif x64 est fonctionnel et fidèle sur ce scénario, et gagne 4,85 % face à l'interpréteur courant en Debug ; il perd 1,70 % dans le même comparatif Release. La charge parallèle intrinsèque Release présente également un surcoût. Aucun bénéfice global Release ne justifie donc de remplacer le défaut actuel. Le natif reste disponible explicitement ; les autres plateformes ne sont pas déclarées validées.

Le contrôle d'activité puis les quatre mesures courantes demandées et leurs deux références avant SCU sont effectués. Les 35 tests permanents acquis n'ont pas été relancés. Aucun commit n'est créé dans ce complément.
