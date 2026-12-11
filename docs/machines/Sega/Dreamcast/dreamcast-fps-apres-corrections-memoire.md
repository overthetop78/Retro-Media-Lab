# Cadence Dreamcast après les corrections mémoire

**Correction du 1er décembre.** Les premières sections de cette page, jusqu’au contrôle RTT inclus, ont utilisé Direct3D 11 sans OIT, en WPF synchrone. Le banc transmettait `vulkan` en minuscules. La conversion sensible à la casse dans SegaEmu a sélectionné Direct3D 11 par défaut. Les écarts avec le tableau historique Vulkan portent donc sur des backends différents et ne mesurent pas l’effet des corrections. Les sections à partir du contrôle Vulkan utilisent le backend indiqué.

Les conclusions issues d’une paire unique restent préliminaires. Les comparatifs suivants alternent A/B puis B/A. Toute variation du PCM ou de la capture finale doit être examinée avant d’interpréter l’écart de débit.

- [ ] Mesurer les dix jeux en Debug et DebugOptimized avec les deux moteurs SH-4.
  - [x] Créer `artifacts/dreamcast-memory-validation/Measure-Reference.ps1` pour rejouer les scènes retrouvées et écrire chaque résultat après son exécution.
  - [ ] Modifier `docs/emulation/dreamcast-fps-apres-corrections-memoire.md` pour identifier, par jeu, la scène et la configuration graphique de référence retrouvées.
  - [ ] Modifier `docs/emulation/dreamcast-fps-apres-corrections-memoire.md` après chaque mesure pour ajouter les FPS minimum, moyens et maximum, ainsi que leurs écarts relatifs sur les seules comparaisons à protocole identique.
  - [x] Créer `artifacts/dreamcast-catalogue/references/sonic-adventure/gameplay-candidate.state` en rejouant les entrées conservées depuis le savestate Vulkan, puis vérifier la capture.
  - [x] Créer `artifacts/dreamcast-catalogue/references/sonic-adventure/chaos-0.state` et `chaos-0-inputs.txt` à partir du combat atteint depuis le démarrage.
  - [x] Créer `artifacts/dreamcast-memory-validation/crazy-taxi-arcade/arcade-candidate.state` et des captures en rejouant le démarrage de Crazy Taxi jusqu’à la course.
  - [x] Créer `artifacts/dreamcast-catalogue/references/crazy-taxi/arcade.state` après la séquence d’entrée dans le taxi et enregistrer les entrées de reproduction.
  - [ ] Modifier `artifacts/dreamcast-memory-validation/Program.cs` pour relever la fréquence vidéo émulée en fin de chauffe et dans la fenêtre mesurée.
  - [x] Modifier `artifacts/dreamcast-memory-validation/Measure-Reference.ps1` pour transmettre la valeur `Vulkan` reconnue par SegaEmu.

La configuration graphique de référence est Vulkan sans OIT, en WPF et en rendu synchrone. Les nouveaux passages se limitent à Debug et DebugOptimized. Les fenêtres historiques et le statut PAL figurent dans le [bilan par jeu](dreamcast-fps-par-jeu.md). Les mesures avec une scène ou une fréquence différente ne permettent pas d’attribuer un écart aux corrections mémoire.

Les scènes récupérées ou reconstituées couvrent Skies of Arcadia, Sonic Adventure et Crazy Taxi. La capture Crazy Taxi montre la conduite en mode Arcade avec 49 secondes restantes. Les scènes de Grandia II, Mortal Kombat Gold, Sega Rally 2, Shenmue, Shenmue II, Space Channel 5 et Taxi 2 restent à retrouver ou à reconstituer.

## Skies of Arcadia

Scène disponible `first-battle-vulkan.state`. Mesure après 300 appels de chauffe, sur dix fenêtres de 60 appels.

Les moyennes Release historiques étaient de 60,14 FPS en interpréteur et de 151,75 FPS en dynarec. Les écarts bruts sont de +43,68 % et +43,01 %. Le savestate historique du tableau reste à identifier.

| Mode | FPS min / moy / max | Écart comparable |
| --- | ---: | --- |
| Release interpréteur | 82,19 / 86,41 / 90,70 | Savestate historique du tableau non identifié |
| Release dynarec | 185,32 / 217,01 / 231,40 | Savestate historique du tableau non identifié |
| DebugOptimized interpréteur | 68,31 / 78,76 / 82,84 | Savestate historique du tableau non identifié |
| DebugOptimized dynarec | 175,83 / 195,73 / 211,90 | Savestate historique du tableau non identifié |
| Debug interpréteur | 6,53 / 6,76 / 6,88 | Savestate historique du tableau non identifié |
| Debug dynarec | 59,38 / 66,29 / 69,42 | Savestate historique du tableau non identifié |

## Sonic Adventure — essai pilote

Scène disponible `Vulkan-boot-10800.state`. Mesure après 300 appels de chauffe, sur dix fenêtres de 60 appels. La capture DebugOptimized dynarec montre « Press Start Button ». Ce relevé pilote ne compte pas comme un passage sur une scène jouable.

Après 2 100 appels avec les entrées historiques, la capture du savestate candidat affiche encore « Press Start Button ». Cette reprise n’a pas établi que le joueur contrôlait Sonic.

| Mode | FPS min / moy / max | Écart comparable |
| --- | ---: | --- |
| DebugOptimized interpréteur | 80,32 / 92,54 / 98,67 | Savestate historique du tableau non identifié |
| DebugOptimized dynarec | 133,78 / 148,61 / 162,60 | Savestate historique du tableau non identifié |
| Debug interpréteur | 6,84 / 7,26 / 7,69 | Savestate historique du tableau non identifié |
| Debug dynarec | 65,43 / 72,66 / 77,67 | Savestate historique du tableau non identifié |

## Sonic Adventure — combat contre Chaos 0

Scène reconstituée sous Direct3D 11 WPF synchrone. La capture du savestate montre le HUD et le combat à 00:08. Les quatre passages repartent du même état.

Les captures finales Debug restent dans le combat mais montrent des progressions différentes. L’interpréteur affiche 00:05 et quatre vies. Le dynarec affiche 00:00 et deux vies. Le passage sans entrées ne garantit donc pas la même charge graphique entre les deux moteurs, même avec le même point de départ.

| Mode | FPS min / moy / max | Écart comparable |
| --- | ---: | --- |
| DebugOptimized interpréteur | 87,57 / 93,18 / 97,17 | Savestate historique du tableau non identifié |
| DebugOptimized dynarec | 120,89 / 144,01 / 157,16 | Savestate historique du tableau non identifié |
| Debug interpréteur | 7,13 / 7,65 / 8,07 | Savestate historique du tableau non identifié |
| Debug dynarec | 64,13 / 71,21 / 80,83 | Savestate historique du tableau non identifié |

## PowerVR2 — copie RTT par plages contiguës

Chaque passage reprend le même savestate que son relevé de référence, en dynarec sous Direct3D 11 sans OIT, WPF synchrone. Les écarts portent sur les moyennes et proviennent d’un passage par version.

| Jeu | Configuration dynarec | FPS min / moy / max | Écart des moyennes |
| --- | --- | ---: | ---: |
| Sonic | Debug | 51,21 / 62,91 / 79,48 | -11,66 % |
| Sonic | DebugOptimized | 122,19 / 153,49 / 178,03 | +6,58 % |
| Skies | Debug | 65,24 / 68,35 / 70,42 | +3,11 % |
| Skies | DebugOptimized | 207,75 / 212,61 / 222,10 | +8,62 % |

### Contrôle alterné sur Chaos 0 en dynarec Debug

A utilise le fichier RTT de HEAD. B utilise la copie par plages. Les deux utilisent les autres sources du worktree, le même savestate et Direct3D 11 WPF synchrone sans OIT.

| Passage | FPS min / moy / max | Images | Échantillons audio par canal | SHA-256 de la capture |
| --- | ---: | ---: | ---: | --- |
| A1 | 59,76 / 70,32 / 81,05 | 600 | 662528 | 0C5730D2BEC0476CF9F6E685E9DF1C218C564DC01A499B3EC667D47781D52113 |
| B1 | 58,56 / 66,15 / 80,31 | 600 | 662528 | 0C5730D2BEC0476CF9F6E685E9DF1C218C564DC01A499B3EC667D47781D52113 |
| A2 | 57,91 / 67,19 / 79,53 | 600 | 662528 | 0C5730D2BEC0476CF9F6E685E9DF1C218C564DC01A499B3EC667D47781D52113 |
| B2 | 59,20 / 66,74 / 75,05 | 600 | 662528 | 0C5730D2BEC0476CF9F6E685E9DF1C218C564DC01A499B3EC667D47781D52113 |

Moyennes des deux passages par variante : 68,76 FPS pour A et 66,45 FPS pour B, soit −3,36 %. Les captures finales et les quantités d’audio concordent. La modification par plages contiguës a été retirée. Le correctif RTT de référence reste en place.

## Profil managé de Chaos 0 en Debug

La trace `artifacts/dreamcast-debug-profile/chaos0.nettrace` a été capturée en Direct3D 11. Le rapport exclusif inclut les attentes des threads WPF et du pool. Il place `Sh4X64Recompiler.MainLoop` à 4,96 %, `PvrDx11Renderer.ReadVideoFrame` à 0,84 % et `Arm7Di.RunDynarec` à 0,73 %. Ces pourcentages portent sur les piles échantillonnées de tous les threads. Ils ne mesurent pas la part de temps CPU propre au code x64 généré.

## Sonic Adventure — contrôle Vulkan après correction du banc

| Mode | FPS min / moy / max | Écart comparable |
| --- | ---: | --- |
| Debug interpréteur | 7,57 / 7,73 / 7,93 | Savestate historique du tableau non identifié |
| Debug dynarec | 57,44 / 64,47 / 75,52 | Savestate historique du tableau non identifié |

## SH-4 — table de transitions du pipeline

Quatre tests ciblés passent en Debug. Ils couvrent le coût de deux boucles recompilées et la livraison temporelle d’une interruption DMA AICA dans les deux moteurs. Les mesures reprennent le même état Chaos 0 en Vulkan WPF synchrone. La table expérimentale a été retirée après cet essai sans gain observé.

| Mode | FPS min / moy / max | Écart comparable |
| --- | ---: | --- |
| Debug interpréteur | 7,47 / 7,70 / 8,09 | −0,39 % (référence 7,73 FPS) |
| Debug dynarec | 56,77 / 63,13 / 74,61 | −2,08 % (référence 64,47 FPS) |

## SH-4 — lecture directe 16 bits

Comparaison en interpréteur Debug sur Chaos 0, Vulkan sans OIT, WPF synchrone. Les deux variantes incluent la correction DMA et reprennent le même savestate. Six tests ciblés passent en Debug, couvrant le décodage de boucles, les interruptions AICA et le balayage PowerVR.

| Variante | FPS min / moy / max | Images | Échantillons audio par canal | SHA-256 de la capture |
| --- | ---: | ---: | ---: | --- |
| before | 7,38 / 7,64 / 7,88 | 600 | 662528 | 82A72736E98C4058529DC97384AC4CC79E76EF804260F8043EEDFC294C45FD3C |
| after | 6,64 / 6,87 / 7,16 | 600 | 662528 | 82A72736E98C4058529DC97384AC4CC79E76EF804260F8043EEDFC294C45FD3C |

La moyenne baisse de 10,08 % sur cette paire. La spécialisation a été retirée. La correction DMA reste en place.

## AICA — canaux inactifs et mixage

Dynarec SH-4, Vulkan sans OIT, WPF synchrone. Les deux variantes utilisent les mêmes savestates, 300 appels de chauffe et dix fenêtres de 60 appels. Le SHA-256 PCM couvre la chauffe et la mesure.

| Jeu | Configuration | Variante | FPS min / moy / max | Images | Échantillons par canal | SHA-256 PCM | SHA-256 capture |
| --- | --- | --- | ---: | ---: | ---: | --- | --- |
| Sonic Adventure | Debug | before | 49,67 / 56,41 / 66,38 | 600 | 662528 | 7EE69FB079FB47AB2C5F018866F3B6EEA48769E2E3CBC4949C14A3D5FB59E75D | 9D72A70D181D86A122828EE26726F7627679723C3321C264EDFDC1C81B170B7F |
| Sonic Adventure | Debug | after | 50,36 / 58,74 / 70,53 | 600 | 662528 | 7EE69FB079FB47AB2C5F018866F3B6EEA48769E2E3CBC4949C14A3D5FB59E75D | 9D72A70D181D86A122828EE26726F7627679723C3321C264EDFDC1C81B170B7F |
| Sonic Adventure | DebugOptimized | before | 107,85 / 124,77 / 145,92 | 600 | 662528 | 7EE69FB079FB47AB2C5F018866F3B6EEA48769E2E3CBC4949C14A3D5FB59E75D | 9D72A70D181D86A122828EE26726F7627679723C3321C264EDFDC1C81B170B7F |
| Sonic Adventure | DebugOptimized | after | 100,91 / 121,58 / 139,33 | 600 | 662528 | 7EE69FB079FB47AB2C5F018866F3B6EEA48769E2E3CBC4949C14A3D5FB59E75D | 9D72A70D181D86A122828EE26726F7627679723C3321C264EDFDC1C81B170B7F |
| Skies of Arcadia | Debug | before | 50,40 / 55,25 / 59,58 | 600 | 794112 | 5CE6160C23EB79D03EF9A4E7FCBC68C95783547F8CD569FC107B00B626F8D848 | 565DE62AB6CF30418768B8C18455DBCAC906118FD6DA51C7A4008306D5C6460C |
| Skies of Arcadia | Debug | after | 53,81 / 58,66 / 61,13 | 600 | 794112 | 5CE6160C23EB79D03EF9A4E7FCBC68C95783547F8CD569FC107B00B626F8D848 | 565DE62AB6CF30418768B8C18455DBCAC906118FD6DA51C7A4008306D5C6460C |
| Skies of Arcadia | DebugOptimized | before | 141,58 / 154,37 / 168,07 | 600 | 794112 | 5CE6160C23EB79D03EF9A4E7FCBC68C95783547F8CD569FC107B00B626F8D848 | 565DE62AB6CF30418768B8C18455DBCAC906118FD6DA51C7A4008306D5C6460C |
| Skies of Arcadia | DebugOptimized | after | 123,56 / 138,16 / 159,45 | 600 | 794112 | 5CE6160C23EB79D03EF9A4E7FCBC68C95783547F8CD569FC107B00B626F8D848 | 565DE62AB6CF30418768B8C18455DBCAC906118FD6DA51C7A4008306D5C6460C |

Les quatre paires conservent le même PCM et la même capture finale. Les moyennes gagnent 4,13 % et 6,17 % en Debug, mais baissent de 2,56 % et 10,50 % en DebugOptimized sur Sonic et Skies respectivement. La variante a été retirée après ce résultat mixte.

## AICA — ligne d’interruption ARM7 inactive

Trois tests de temporisation DMA et d’interruption Holly passent en Debug. Le raccourci s’applique uniquement si aucun bit ARM7 n’est en attente et si la ligne AICA est déjà inactive. La vérification SH-4 continue de consulter l’état de Holly.

| Jeu | Configuration | Variante | FPS min / moy / max | Images | Échantillons par canal | SHA-256 PCM | SHA-256 capture |
| --- | --- | --- | ---: | ---: | ---: | --- | --- |
| Sonic Adventure | Debug | before | 55,36 / 62,37 / 73,15 | 600 | 662528 | 7EE69FB079FB47AB2C5F018866F3B6EEA48769E2E3CBC4949C14A3D5FB59E75D | 9D72A70D181D86A122828EE26726F7627679723C3321C264EDFDC1C81B170B7F |
| Sonic Adventure | Debug | after | 51,83 / 62,12 / 73,91 | 600 | 662528 | 7EE69FB079FB47AB2C5F018866F3B6EEA48769E2E3CBC4949C14A3D5FB59E75D | 9D72A70D181D86A122828EE26726F7627679723C3321C264EDFDC1C81B170B7F |
| Skies of Arcadia | Debug | before | 62,32 / 65,15 / 66,97 | 600 | 794112 | 5CE6160C23EB79D03EF9A4E7FCBC68C95783547F8CD569FC107B00B626F8D848 | 565DE62AB6CF30418768B8C18455DBCAC906118FD6DA51C7A4008306D5C6460C |
| Skies of Arcadia | Debug | after | 58,50 / 62,51 / 66,31 | 600 | 794112 | 5CE6160C23EB79D03EF9A4E7FCBC68C95783547F8CD569FC107B00B626F8D848 | 565DE62AB6CF30418768B8C18455DBCAC906118FD6DA51C7A4008306D5C6460C |

Le PCM et les captures finales concordent dans les deux paires. Le raccourci a été retiré après une baisse mesurée de 0,40 % sur Sonic Adventure et de 4,05 % sur Skies of Arcadia en Debug.

## SH-4 — promotion directe d’une échéance du scheduler

Cinq tests d’interruption et deux tests d’ordre des échéances et de retard passent en Debug. Le comparatif utilise Vulkan sans OIT et WPF synchrone, en dynarec Debug, dans l’ordre A/B/B/A pour chaque scène.

| Jeu | Configuration | Variante | FPS min / moy / max | Images | Échantillons par canal | SHA-256 PCM | SHA-256 capture |
| --- | --- | --- | ---: | ---: | ---: | --- | --- |
| Sonic Adventure | Debug | before 1 | 50,91 / 62,02 / 72,66 | 600 | 662528 | 7EE69FB079FB47AB2C5F018866F3B6EEA48769E2E3CBC4949C14A3D5FB59E75D | 9D72A70D181D86A122828EE26726F7627679723C3321C264EDFDC1C81B170B7F |
| Sonic Adventure | Debug | after 2 | 49,30 / 58,38 / 70,31 | 600 | 662528 | 7EE69FB079FB47AB2C5F018866F3B6EEA48769E2E3CBC4949C14A3D5FB59E75D | 9D72A70D181D86A122828EE26726F7627679723C3321C264EDFDC1C81B170B7F |
| Sonic Adventure | Debug | after 3 | 53,86 / 63,50 / 74,41 | 600 | 662528 | 7EE69FB079FB47AB2C5F018866F3B6EEA48769E2E3CBC4949C14A3D5FB59E75D | 9D72A70D181D86A122828EE26726F7627679723C3321C264EDFDC1C81B170B7F |
| Sonic Adventure | Debug | before 4 | 58,21 / 65,74 / 73,74 | 600 | 662528 | 7EE69FB079FB47AB2C5F018866F3B6EEA48769E2E3CBC4949C14A3D5FB59E75D | 9D72A70D181D86A122828EE26726F7627679723C3321C264EDFDC1C81B170B7F |
| Skies of Arcadia | Debug | before 1 | 60,05 / 64,95 / 68,59 | 600 | 794112 | 5CE6160C23EB79D03EF9A4E7FCBC68C95783547F8CD569FC107B00B626F8D848 | 565DE62AB6CF30418768B8C18455DBCAC906118FD6DA51C7A4008306D5C6460C |
| Skies of Arcadia | Debug | after 2 | 61,87 / 63,68 / 65,57 | 600 | 794112 | 5CE6160C23EB79D03EF9A4E7FCBC68C95783547F8CD569FC107B00B626F8D848 | 565DE62AB6CF30418768B8C18455DBCAC906118FD6DA51C7A4008306D5C6460C |
| Skies of Arcadia | Debug | after 3 | 57,26 / 63,92 / 66,18 | 600 | 794112 | 5CE6160C23EB79D03EF9A4E7FCBC68C95783547F8CD569FC107B00B626F8D848 | 565DE62AB6CF30418768B8C18455DBCAC906118FD6DA51C7A4008306D5C6460C |
| Skies of Arcadia | Debug | before 4 | 52,11 / 61,07 / 65,48 | 600 | 794112 | 5CE6160C23EB79D03EF9A4E7FCBC68C95783547F8CD569FC107B00B626F8D848 | 565DE62AB6CF30418768B8C18455DBCAC906118FD6DA51C7A4008306D5C6460C |

Sur Sonic Adventure, la moyenne des deux passages descend de 63,88 à 60,94 FPS (−4,60 %). Sur Skies of Arcadia, elle passe de 63,01 à 63,80 FPS (+1,25 %), avec un effet de sens opposé entre les deux paires. Le PCM et la capture finale restent identiques par scène. La variante a été retirée et le test d’ordre et de retard a été conservé.

## Profil Vulkan de Chaos 0

Même état et même fenêtre de 900 images mesurées en dynarec, Vulkan sans OIT et WPF synchrone. La première capture instrumentée donne 57,96 FPS en Debug et 124,68 FPS en DebugOptimized, avec le même SHA-256 PCM.

| Méthode | Debug inclusif / exclusif | DebugOptimized inclusif / exclusif |
| --- | ---: | ---: |
| `Sh4X64Recompiler.MainLoop` | 7,26 % / 4,68 % | 7,16 % / 4,58 % |
| `PvrVulkanContext.ReadLastFrame` | 1,60 % / 1,22 % | 1,22 % / 0,96 % |
| `Buffer.MemmoveInternal` | 0,98 % / 0,98 % | 0,31 % / 0,31 % |

Ce relevé EventPipe échantillonne les piles de tous les threads et inclut les attentes WPF et ThreadPool. Les pourcentages ne mesurent ni le temps CPU propre du code natif généré ni le nombre exact d’appels.

Le JIT compile `PvrVulkanContext.ReadLastFrame` en MinOpts en Debug (4 510 octets) et en Tier0 instrumenté en DebugOptimized (4 415 octets) avant de produire un segment de boucle Tier1-OSR de 316 octets. Les 316 octets représentent le segment optimisé sur remplacement en cours d’exécution. La comparaison de tailles ne quantifie pas le temps gagné.

Une deuxième capture, avec les événements GC et contention en niveau verbeux, donne 62,48 et 131,56 FPS, avec le même PCM. Elle relève 120 et 109 débuts de GC sur l’exécution complète. Les ticks d’allocation totalisent environ 3,69 et 3,63 Go. La catégorie `System.Byte[]` représente environ 3,06 Go dans les deux modes selon le type attribué aux ticks. Cette attribution est échantillonnée et ne donne ni le compte exact par type ni la provenance de chaque tampon. Le CLR signale zéro fin de contention en Debug et une de 0,018 ms en DebugOptimized. Les attentes Vulkan et WPF échappent à ce compteur.

Les piles d’allocation attribuent environ 1,47 Go au tampon XRGB de la capture Vulkan et 1,47 Go à la conversion des pixels avant WPF dans chacun des deux modes. Sur 1 200 appels, chaque volume correspond approximativement à un tableau 640 × 480 × 4 octets par appel. La prochaine variante vise la conversion avant WPF. Le tampon publié par la capture Vulkan reste la propriété de la trame.

## Présentation directe XRGB dans WPF

Vulkan sans OIT, WPF synchrone, dynarec. Les passages A/B/B/A comparent les pixels RGB décodés de la capture et le PCM.

Les pixels RGB finaux et le PCM concordent pour les seize passages, par scène.

Sur 1 200 appels de Chaos 0 en Debug, le profil verbeux passe de 3,69 à 2,22 Go d’allocations estimées et de 120 à 78 démarrages de GC. Les piles de la conversion WPF disparaissent du relevé. La capture Vulkan reste à environ 1,47 Go.

| Jeu | Debug avant → après | DebugOptimized avant → après |
| --- | ---: | ---: |
| Sonic Adventure | 62,29 → 65,64 FPS (+5,38 %) | 129,97 → 138,29 FPS (+6,40 %) |
| Skies of Arcadia | 60,40 → 68,49 FPS (+13,39 %) | 160,85 → 183,66 FPS (+14,18 %) |

| Jeu | Configuration | Variante | FPS min / moy / max | Images | Échantillons par canal | SHA-256 PCM | SHA-256 RGB |
| --- | --- | --- | ---: | ---: | ---: | --- | --- |
| Sonic Adventure | Debug | before 1 | 50,40 / 60,50 / 70,61 | 600 | 662528 | 7EE69FB079FB47AB2C5F018866F3B6EEA48769E2E3CBC4949C14A3D5FB59E75D | 7790670623BA91AC18CB3616FA43928B3C3DBE29160D18B629687A010E35D7C8 |
| Sonic Adventure | Debug | after 2 | 54,18 / 62,56 / 73,22 | 600 | 662528 | 7EE69FB079FB47AB2C5F018866F3B6EEA48769E2E3CBC4949C14A3D5FB59E75D | 7790670623BA91AC18CB3616FA43928B3C3DBE29160D18B629687A010E35D7C8 |
| Sonic Adventure | Debug | after 3 | 62,32 / 68,72 / 75,69 | 600 | 662528 | 7EE69FB079FB47AB2C5F018866F3B6EEA48769E2E3CBC4949C14A3D5FB59E75D | 7790670623BA91AC18CB3616FA43928B3C3DBE29160D18B629687A010E35D7C8 |
| Sonic Adventure | Debug | before 4 | 57,08 / 64,08 / 71,66 | 600 | 662528 | 7EE69FB079FB47AB2C5F018866F3B6EEA48769E2E3CBC4949C14A3D5FB59E75D | 7790670623BA91AC18CB3616FA43928B3C3DBE29160D18B629687A010E35D7C8 |
| Sonic Adventure | DebugOptimized | before 1 | 110,31 / 132,15 / 152,72 | 600 | 662528 | 7EE69FB079FB47AB2C5F018866F3B6EEA48769E2E3CBC4949C14A3D5FB59E75D | 7790670623BA91AC18CB3616FA43928B3C3DBE29160D18B629687A010E35D7C8 |
| Sonic Adventure | DebugOptimized | after 2 | 110,13 / 138,24 / 177,59 | 600 | 662528 | 7EE69FB079FB47AB2C5F018866F3B6EEA48769E2E3CBC4949C14A3D5FB59E75D | 7790670623BA91AC18CB3616FA43928B3C3DBE29160D18B629687A010E35D7C8 |
| Sonic Adventure | DebugOptimized | after 3 | 108,16 / 138,33 / 168,78 | 600 | 662528 | 7EE69FB079FB47AB2C5F018866F3B6EEA48769E2E3CBC4949C14A3D5FB59E75D | 7790670623BA91AC18CB3616FA43928B3C3DBE29160D18B629687A010E35D7C8 |
| Sonic Adventure | DebugOptimized | before 4 | 102,45 / 127,79 / 160,13 | 600 | 662528 | 7EE69FB079FB47AB2C5F018866F3B6EEA48769E2E3CBC4949C14A3D5FB59E75D | 7790670623BA91AC18CB3616FA43928B3C3DBE29160D18B629687A010E35D7C8 |
| Skies of Arcadia | Debug | before 1 | 56,94 / 61,69 / 64,91 | 600 | 794112 | 5CE6160C23EB79D03EF9A4E7FCBC68C95783547F8CD569FC107B00B626F8D848 | 6A0C40E2D1766F5DAB7588E91EE919B9EDB4D7BE5A712C6E9CD93742F6EDA8F2 |
| Skies of Arcadia | Debug | after 2 | 66,07 / 69,62 / 74,07 | 600 | 794112 | 5CE6160C23EB79D03EF9A4E7FCBC68C95783547F8CD569FC107B00B626F8D848 | 6A0C40E2D1766F5DAB7588E91EE919B9EDB4D7BE5A712C6E9CD93742F6EDA8F2 |
| Skies of Arcadia | Debug | after 3 | 61,64 / 67,35 / 71,76 | 600 | 794112 | 5CE6160C23EB79D03EF9A4E7FCBC68C95783547F8CD569FC107B00B626F8D848 | 6A0C40E2D1766F5DAB7588E91EE919B9EDB4D7BE5A712C6E9CD93742F6EDA8F2 |
| Skies of Arcadia | Debug | before 4 | 50,54 / 59,11 / 64,36 | 600 | 794112 | 5CE6160C23EB79D03EF9A4E7FCBC68C95783547F8CD569FC107B00B626F8D848 | 6A0C40E2D1766F5DAB7588E91EE919B9EDB4D7BE5A712C6E9CD93742F6EDA8F2 |
| Skies of Arcadia | DebugOptimized | before 1 | 133,21 / 155,40 / 179,11 | 600 | 794112 | 5CE6160C23EB79D03EF9A4E7FCBC68C95783547F8CD569FC107B00B626F8D848 | 6A0C40E2D1766F5DAB7588E91EE919B9EDB4D7BE5A712C6E9CD93742F6EDA8F2 |
| Skies of Arcadia | DebugOptimized | after 2 | 166,15 / 182,41 / 196,02 | 600 | 794112 | 5CE6160C23EB79D03EF9A4E7FCBC68C95783547F8CD569FC107B00B626F8D848 | 6A0C40E2D1766F5DAB7588E91EE919B9EDB4D7BE5A712C6E9CD93742F6EDA8F2 |
| Skies of Arcadia | DebugOptimized | after 3 | 159,67 / 184,91 / 204,10 | 600 | 794112 | 5CE6160C23EB79D03EF9A4E7FCBC68C95783547F8CD569FC107B00B626F8D848 | 6A0C40E2D1766F5DAB7588E91EE919B9EDB4D7BE5A712C6E9CD93742F6EDA8F2 |
| Skies of Arcadia | DebugOptimized | before 4 | 142,35 / 166,29 / 180,74 | 600 | 794112 | 5CE6160C23EB79D03EF9A4E7FCBC68C95783547F8CD569FC107B00B626F8D848 | 6A0C40E2D1766F5DAB7588E91EE919B9EDB4D7BE5A712C6E9CD93742F6EDA8F2 |

## Comparaison des quatre chemins vidéo

Dynarec SH-4, rendu synchrone et sans OIT. Chaque passage reprend le même savestate pour le jeu, chauffe sur 300 appels et mesure 600 appels. Sans présentation, les FPS comptent les appels terminés et le PowerVR continue son rendu interne. En mode natif, les compteurs indiquent les images acceptées par la surface et les éventuels replis CPU. Les allocations et les pauses GC couvrent la fenêtre mesurée.

| Jeu | Configuration | Chemin | FPS min / moy / max | Appels / GPU / CPU | Allocations Mo | Pauses GC ms | SHA-256 PCM |
| --- | --- | --- | ---: | ---: | ---: | ---: | --- |
| Sonic Adventure | Debug | Vulkan sans présentation | 73,31 / 84,57 / 98,70 | 600 / 0 / 0 | 311,1 | 9,110 | 7EE69FB079FB47AB2C5F018866F3B6EEA48769E2E3CBC4949C14A3D5FB59E75D |
| Sonic Adventure | Debug | Vulkan natif | 74,17 / 83,38 / 106,19 | 600 / 600 / 0 | 310,3 | 9,053 | 7EE69FB079FB47AB2C5F018866F3B6EEA48769E2E3CBC4949C14A3D5FB59E75D |
| Sonic Adventure | Debug | Vulkan WPF | 56,65 / 68,28 / 81,46 | 600 / 0 / 600 | 1048,8 | 36,521 | 7EE69FB079FB47AB2C5F018866F3B6EEA48769E2E3CBC4949C14A3D5FB59E75D |
| Sonic Adventure | Debug | Direct3D 11 WPF | 62,58 / 72,95 / 85,90 | 600 / 0 / 600 | 874,0 | 25,878 | 7EE69FB079FB47AB2C5F018866F3B6EEA48769E2E3CBC4949C14A3D5FB59E75D |
| Sonic Adventure | DebugOptimized | Vulkan sans présentation | 140,17 / 163,16 / 188,26 | 600 / 0 / 0 | 272,5 | 9,529 | 7EE69FB079FB47AB2C5F018866F3B6EEA48769E2E3CBC4949C14A3D5FB59E75D |
| Sonic Adventure | DebugOptimized | Vulkan natif | 123,25 / 157,22 / 183,86 | 600 / 600 / 0 | 271,5 | 10,703 | 7EE69FB079FB47AB2C5F018866F3B6EEA48769E2E3CBC4949C14A3D5FB59E75D |
| Sonic Adventure | DebugOptimized | Vulkan WPF | 105,78 / 115,62 / 143,63 | 600 / 0 / 600 | 1010,0 | 37,276 | 7EE69FB079FB47AB2C5F018866F3B6EEA48769E2E3CBC4949C14A3D5FB59E75D |
| Sonic Adventure | DebugOptimized | Direct3D 11 WPF | 46,85 / 127,54 / 177,40 | 600 / 0 / 600 | 853,8 | 22,098 | 7EE69FB079FB47AB2C5F018866F3B6EEA48769E2E3CBC4949C14A3D5FB59E75D |
| Skies of Arcadia | Debug | Vulkan sans présentation | 78,97 / 84,42 / 88,31 | 600 / 0 / 0 | 69,1 | 1,095 | 5CE6160C23EB79D03EF9A4E7FCBC68C95783547F8CD569FC107B00B626F8D848 |
| Skies of Arcadia | Debug | Vulkan natif | 73,43 / 82,97 / 87,45 | 600 / 600 / 0 | 68,7 | 1,917 | 5CE6160C23EB79D03EF9A4E7FCBC68C95783547F8CD569FC107B00B626F8D848 |
| Skies of Arcadia | Debug | Vulkan WPF | 65,81 / 69,83 / 74,58 | 600 / 0 / 600 | 807,0 | 15,141 | 5CE6160C23EB79D03EF9A4E7FCBC68C95783547F8CD569FC107B00B626F8D848 |
| Skies of Arcadia | Debug | Direct3D 11 WPF | 61,42 / 71,06 / 76,28 | 600 / 0 / 600 | 765,6 | 13,309 | 5CE6160C23EB79D03EF9A4E7FCBC68C95783547F8CD569FC107B00B626F8D848 |
| Skies of Arcadia | DebugOptimized | Vulkan sans présentation | 163,80 / 178,78 / 201,24 | 600 / 0 / 0 | 64,6 | 1,010 | 5CE6160C23EB79D03EF9A4E7FCBC68C95783547F8CD569FC107B00B626F8D848 |
| Skies of Arcadia | DebugOptimized | Vulkan natif | 175,51 / 208,37 / 255,17 | 600 / 600 / 0 | 63,8 | 3,013 | 5CE6160C23EB79D03EF9A4E7FCBC68C95783547F8CD569FC107B00B626F8D848 |
| Skies of Arcadia | DebugOptimized | Vulkan WPF | 146,10 / 177,13 / 204,34 | 600 / 0 / 600 | 802,1 | 14,009 | 5CE6160C23EB79D03EF9A4E7FCBC68C95783547F8CD569FC107B00B626F8D848 |
| Skies of Arcadia | DebugOptimized | Direct3D 11 WPF | 182,37 / 211,15 / 221,47 | 600 / 0 / 600 | 764,8 | 16,297 | 5CE6160C23EB79D03EF9A4E7FCBC68C95783547F8CD569FC107B00B626F8D848 |

Les seize passages terminent et le PCM concorde par jeu. Les quatre passages natifs acceptent 600 images GPU sans repli CPU. Sur Chaos 0 en Debug, Vulkan WPF alloue 738,5 Mo de plus que Vulkan natif et cumule 27,47 ms de pauses GC supplémentaires sur environ 9 secondes. Ces pauses seules ne suffisent pas à expliquer la différence de débit. Sur Skies en DebugOptimized, la surface native dépasse même le passage sans présentation. Un seul passage par chemin indique l’ordre de grandeur, avec une dispersion qui impose des répétitions avant de conclure sur leur écart exact.

## Profil du cœur Vulkan sans présentation

Chaos 0, dynarec, 900 appels mesurés. EventPipe relève 82,66 FPS et 437,3 Mo alloués dans la fenêtre en Debug, contre 161,60 FPS et 381,9 Mo en DebugOptimized. Les deux passages produisent le même PCM. Sur les piles de tous les threads, Sh4X64Recompiler.MainLoop représente 11,99 % en inclusif et 6,86 % en exclusif en Debug, contre 11,26 % et 6,01 %. Ces échantillons comprennent des attentes et ne décomposent pas le code machine du dynarec. WPR a refusé le profilage CPU système avec 0xc5585011.

Le volume attribué aux ticks de type TaListFunction atteint 78,1 Mo en Debug et 82,4 Mo en DebugOptimized sur les 1 200 appels et l’initialisation. Les piles mènent à TaPolyData et TaMain. Le parseur recrée des délégués liés aux transitions de liste et une fermeture pour les vertices fragmentés.

## PowerVR2 — réutilisation des délégués du Tile Accelerator

Huit tests ciblés passent en Debug. Les passages A/B/B/A utilisent les mêmes savestates, en dynarec sous Vulkan sans OIT, WPF synchrone. B réutilise les délégués liés au parseur.

| Jeu | Configuration | Variante | FPS min / moy / max | Images CPU | Octets alloués | SHA-256 PCM | SHA-256 capture |
| --- | --- | --- | ---: | ---: | ---: | --- | --- |
| Sonic Adventure | Debug | A1 | 57,34 / 64,69 / 81,20 | 600 | 1048767024 | 7EE69FB079FB47AB2C5F018866F3B6EEA48769E2E3CBC4949C14A3D5FB59E75D | EDC08D886DC9748B5F7D9ABFCD1B8DCBFE11FAA0A772EBE264D6D4476803CB8D |
| Sonic Adventure | Debug | B2 | 66,75 / 73,57 / 83,12 | 600 | 983801784 | 7EE69FB079FB47AB2C5F018866F3B6EEA48769E2E3CBC4949C14A3D5FB59E75D | EDC08D886DC9748B5F7D9ABFCD1B8DCBFE11FAA0A772EBE264D6D4476803CB8D |
| Sonic Adventure | Debug | B3 | 61,60 / 71,39 / 81,56 | 600 | 983789032 | 7EE69FB079FB47AB2C5F018866F3B6EEA48769E2E3CBC4949C14A3D5FB59E75D | EDC08D886DC9748B5F7D9ABFCD1B8DCBFE11FAA0A772EBE264D6D4476803CB8D |
| Sonic Adventure | Debug | A4 | 61,00 / 70,28 / 80,49 | 600 | 1048761208 | 7EE69FB079FB47AB2C5F018866F3B6EEA48769E2E3CBC4949C14A3D5FB59E75D | EDC08D886DC9748B5F7D9ABFCD1B8DCBFE11FAA0A772EBE264D6D4476803CB8D |
| Sonic Adventure | DebugOptimized | A1 | 104,59 / 132,60 / 162,05 | 600 | 1009980848 | 7EE69FB079FB47AB2C5F018866F3B6EEA48769E2E3CBC4949C14A3D5FB59E75D | EDC08D886DC9748B5F7D9ABFCD1B8DCBFE11FAA0A772EBE264D6D4476803CB8D |
| Sonic Adventure | DebugOptimized | B2 | 110,68 / 143,35 / 176,60 | 600 | 964626880 | 7EE69FB079FB47AB2C5F018866F3B6EEA48769E2E3CBC4949C14A3D5FB59E75D | EDC08D886DC9748B5F7D9ABFCD1B8DCBFE11FAA0A772EBE264D6D4476803CB8D |
| Sonic Adventure | DebugOptimized | B3 | 111,50 / 135,98 / 162,30 | 600 | 964726456 | 7EE69FB079FB47AB2C5F018866F3B6EEA48769E2E3CBC4949C14A3D5FB59E75D | EDC08D886DC9748B5F7D9ABFCD1B8DCBFE11FAA0A772EBE264D6D4476803CB8D |
| Sonic Adventure | DebugOptimized | A4 | 101,78 / 131,54 / 166,04 | 600 | 1009983928 | 7EE69FB079FB47AB2C5F018866F3B6EEA48769E2E3CBC4949C14A3D5FB59E75D | EDC08D886DC9748B5F7D9ABFCD1B8DCBFE11FAA0A772EBE264D6D4476803CB8D |
| Skies of Arcadia | Debug | A1 | 67,93 / 70,89 / 73,15 | 600 | 806974696 | 5CE6160C23EB79D03EF9A4E7FCBC68C95783547F8CD569FC107B00B626F8D848 | 8BB07D956CF61D43316BE7029FAEDE2F4D27C245FEB7D5770C619C495A2851A0 |
| Skies of Arcadia | Debug | B2 | 52,58 / 63,78 / 72,72 | 600 | 791200208 | 5CE6160C23EB79D03EF9A4E7FCBC68C95783547F8CD569FC107B00B626F8D848 | 8BB07D956CF61D43316BE7029FAEDE2F4D27C245FEB7D5770C619C495A2851A0 |
| Skies of Arcadia | Debug | B3 | 65,63 / 70,61 / 76,15 | 600 | 791208480 | 5CE6160C23EB79D03EF9A4E7FCBC68C95783547F8CD569FC107B00B626F8D848 | 8BB07D956CF61D43316BE7029FAEDE2F4D27C245FEB7D5770C619C495A2851A0 |
| Skies of Arcadia | Debug | A4 | 60,11 / 65,49 / 69,42 | 600 | 806976640 | 5CE6160C23EB79D03EF9A4E7FCBC68C95783547F8CD569FC107B00B626F8D848 | 8BB07D956CF61D43316BE7029FAEDE2F4D27C245FEB7D5770C619C495A2851A0 |
| Skies of Arcadia | DebugOptimized | A1 | 158,87 / 189,65 / 204,85 | 600 | 801971584 | 5CE6160C23EB79D03EF9A4E7FCBC68C95783547F8CD569FC107B00B626F8D848 | 8BB07D956CF61D43316BE7029FAEDE2F4D27C245FEB7D5770C619C495A2851A0 |
| Skies of Arcadia | DebugOptimized | B2 | 153,17 / 189,95 / 209,89 | 600 | 787011656 | 5CE6160C23EB79D03EF9A4E7FCBC68C95783547F8CD569FC107B00B626F8D848 | 8BB07D956CF61D43316BE7029FAEDE2F4D27C245FEB7D5770C619C495A2851A0 |
| Skies of Arcadia | DebugOptimized | B3 | 162,85 / 184,04 / 200,99 | 600 | 786968080 | 5CE6160C23EB79D03EF9A4E7FCBC68C95783547F8CD569FC107B00B626F8D848 | 8BB07D956CF61D43316BE7029FAEDE2F4D27C245FEB7D5770C619C495A2851A0 |
| Skies of Arcadia | DebugOptimized | A4 | 158,66 / 175,88 / 191,45 | 600 | 802052424 | 5CE6160C23EB79D03EF9A4E7FCBC68C95783547F8CD569FC107B00B626F8D848 | 8BB07D956CF61D43316BE7029FAEDE2F4D27C245FEB7D5770C619C495A2851A0 |

Les seize passages ont les mêmes captures finales et le même PCM par scène. Le gain Sonic se répète avec les deux ordres, de 67,49 à 72,48 FPS en Debug et de 132,07 à 139,67 FPS en DebugOptimized. Sur Skies, les écarts de débit changent de signe selon l’ordre. Les allocations mesurées baissent pour chaque paire, d’environ 45 à 65 Mo sur Sonic et 15 à 16 Mo sur Skies. Le changement est conservé pour cette réduction reproductible.

## Vulkan — lots de descripteurs sans allocations par polygone

Les variantes partagent la correction TA. B utilise des plages de pile bornées pour la mise à jour des descripteurs. Comparatif A/B/B/A en dynarec WPF synchrone, avec et sans OIT.

| Jeu | Configuration | Variante | FPS min / moy / max | Images CPU | Octets alloués | SHA-256 PCM | SHA-256 capture |
| --- | --- | --- | ---: | ---: | ---: | --- | --- |
| Sonic Adventure | Debug Vulkan | A1 | 62,43 / 72,37 / 86,38 | 600 | 983799280 | 7EE69FB079FB47AB2C5F018866F3B6EEA48769E2E3CBC4949C14A3D5FB59E75D | EDC08D886DC9748B5F7D9ABFCD1B8DCBFE11FAA0A772EBE264D6D4476803CB8D |
| Sonic Adventure | Debug Vulkan | B2 | 49,88 / 68,54 / 80,13 | 600 | 880254064 | 7EE69FB079FB47AB2C5F018866F3B6EEA48769E2E3CBC4949C14A3D5FB59E75D | EDC08D886DC9748B5F7D9ABFCD1B8DCBFE11FAA0A772EBE264D6D4476803CB8D |
| Sonic Adventure | Debug Vulkan | B3 | 57,74 / 66,64 / 80,00 | 600 | 880272528 | 7EE69FB079FB47AB2C5F018866F3B6EEA48769E2E3CBC4949C14A3D5FB59E75D | EDC08D886DC9748B5F7D9ABFCD1B8DCBFE11FAA0A772EBE264D6D4476803CB8D |
| Sonic Adventure | Debug Vulkan | A4 | 56,55 / 68,06 / 81,61 | 600 | 983774320 | 7EE69FB079FB47AB2C5F018866F3B6EEA48769E2E3CBC4949C14A3D5FB59E75D | EDC08D886DC9748B5F7D9ABFCD1B8DCBFE11FAA0A772EBE264D6D4476803CB8D |
| Sonic Adventure | Debug VulkanOit | A1 | 61,36 / 69,04 / 80,98 | 600 | 861462464 | 7EE69FB079FB47AB2C5F018866F3B6EEA48769E2E3CBC4949C14A3D5FB59E75D | 124CF18006E5DC0FEAE273F014FC64D25E442626F2D6EBFA38D8F55CDA94CE86 |
| Sonic Adventure | Debug VulkanOit | B2 | 67,63 / 74,40 / 84,62 | 600 | 830345808 | 7EE69FB079FB47AB2C5F018866F3B6EEA48769E2E3CBC4949C14A3D5FB59E75D | 124CF18006E5DC0FEAE273F014FC64D25E442626F2D6EBFA38D8F55CDA94CE86 |
| Sonic Adventure | Debug VulkanOit | B3 | 67,98 / 74,88 / 85,13 | 600 | 830345672 | 7EE69FB079FB47AB2C5F018866F3B6EEA48769E2E3CBC4949C14A3D5FB59E75D | 124CF18006E5DC0FEAE273F014FC64D25E442626F2D6EBFA38D8F55CDA94CE86 |
| Sonic Adventure | Debug VulkanOit | A4 | 61,16 / 68,64 / 83,22 | 600 | 861457016 | 7EE69FB079FB47AB2C5F018866F3B6EEA48769E2E3CBC4949C14A3D5FB59E75D | 124CF18006E5DC0FEAE273F014FC64D25E442626F2D6EBFA38D8F55CDA94CE86 |
| Sonic Adventure | DebugOptimized Vulkan | A1 | 113,77 / 131,38 / 153,13 | 600 | 964755552 | 7EE69FB079FB47AB2C5F018866F3B6EEA48769E2E3CBC4949C14A3D5FB59E75D | EDC08D886DC9748B5F7D9ABFCD1B8DCBFE11FAA0A772EBE264D6D4476803CB8D |
| Sonic Adventure | DebugOptimized Vulkan | B2 | 107,95 / 137,04 / 166,58 | 600 | 861071368 | 7EE69FB079FB47AB2C5F018866F3B6EEA48769E2E3CBC4949C14A3D5FB59E75D | EDC08D886DC9748B5F7D9ABFCD1B8DCBFE11FAA0A772EBE264D6D4476803CB8D |
| Sonic Adventure | DebugOptimized Vulkan | B3 | 113,29 / 126,44 / 146,32 | 600 | 861086088 | 7EE69FB079FB47AB2C5F018866F3B6EEA48769E2E3CBC4949C14A3D5FB59E75D | EDC08D886DC9748B5F7D9ABFCD1B8DCBFE11FAA0A772EBE264D6D4476803CB8D |
| Sonic Adventure | DebugOptimized Vulkan | A4 | 110,36 / 128,45 / 158,57 | 600 | 964625712 | 7EE69FB079FB47AB2C5F018866F3B6EEA48769E2E3CBC4949C14A3D5FB59E75D | EDC08D886DC9748B5F7D9ABFCD1B8DCBFE11FAA0A772EBE264D6D4476803CB8D |
| Sonic Adventure | DebugOptimized VulkanOit | A1 | 122,80 / 132,84 / 150,30 | 600 | 847682616 | 7EE69FB079FB47AB2C5F018866F3B6EEA48769E2E3CBC4949C14A3D5FB59E75D | 124CF18006E5DC0FEAE273F014FC64D25E442626F2D6EBFA38D8F55CDA94CE86 |
| Sonic Adventure | DebugOptimized VulkanOit | B2 | 116,66 / 139,72 / 158,99 | 600 | 816510056 | 7EE69FB079FB47AB2C5F018866F3B6EEA48769E2E3CBC4949C14A3D5FB59E75D | 124CF18006E5DC0FEAE273F014FC64D25E442626F2D6EBFA38D8F55CDA94CE86 |
| Sonic Adventure | DebugOptimized VulkanOit | B3 | 118,39 / 145,83 / 174,58 | 600 | 816543056 | 7EE69FB079FB47AB2C5F018866F3B6EEA48769E2E3CBC4949C14A3D5FB59E75D | 124CF18006E5DC0FEAE273F014FC64D25E442626F2D6EBFA38D8F55CDA94CE86 |
| Sonic Adventure | DebugOptimized VulkanOit | A4 | 117,54 / 141,93 / 169,58 | 600 | 847706824 | 7EE69FB079FB47AB2C5F018866F3B6EEA48769E2E3CBC4949C14A3D5FB59E75D | 124CF18006E5DC0FEAE273F014FC64D25E442626F2D6EBFA38D8F55CDA94CE86 |
| Skies of Arcadia | Debug Vulkan | A1 | 65,76 / 68,73 / 70,79 | 600 | 791208480 | 5CE6160C23EB79D03EF9A4E7FCBC68C95783547F8CD569FC107B00B626F8D848 | 8BB07D956CF61D43316BE7029FAEDE2F4D27C245FEB7D5770C619C495A2851A0 |
| Skies of Arcadia | Debug Vulkan | B2 | 65,64 / 69,75 / 73,95 | 600 | 764816296 | 5CE6160C23EB79D03EF9A4E7FCBC68C95783547F8CD569FC107B00B626F8D848 | 8BB07D956CF61D43316BE7029FAEDE2F4D27C245FEB7D5770C619C495A2851A0 |
| Skies of Arcadia | Debug Vulkan | B3 | 64,61 / 66,81 / 68,95 | 600 | 764814976 | 5CE6160C23EB79D03EF9A4E7FCBC68C95783547F8CD569FC107B00B626F8D848 | 8BB07D956CF61D43316BE7029FAEDE2F4D27C245FEB7D5770C619C495A2851A0 |
| Skies of Arcadia | Debug Vulkan | A4 | 54,86 / 64,83 / 70,39 | 600 | 791208568 | 5CE6160C23EB79D03EF9A4E7FCBC68C95783547F8CD569FC107B00B626F8D848 | 8BB07D956CF61D43316BE7029FAEDE2F4D27C245FEB7D5770C619C495A2851A0 |
| Skies of Arcadia | Debug VulkanOit | A1 | 59,70 / 66,58 / 74,06 | 600 | 780412480 | 5CE6160C23EB79D03EF9A4E7FCBC68C95783547F8CD569FC107B00B626F8D848 | AEED3C257D90299E3C4FD7DAC589267FBDFE8F469516FF4BA19B6D99A49A8952 |
| Skies of Arcadia | Debug VulkanOit | B2 | 66,48 / 70,58 / 73,32 | 600 | 760601648 | 5CE6160C23EB79D03EF9A4E7FCBC68C95783547F8CD569FC107B00B626F8D848 | AEED3C257D90299E3C4FD7DAC589267FBDFE8F469516FF4BA19B6D99A49A8952 |
| Skies of Arcadia | Debug VulkanOit | B3 | 56,74 / 64,24 / 74,05 | 600 | 760601808 | 5CE6160C23EB79D03EF9A4E7FCBC68C95783547F8CD569FC107B00B626F8D848 | AEED3C257D90299E3C4FD7DAC589267FBDFE8F469516FF4BA19B6D99A49A8952 |
| Skies of Arcadia | Debug VulkanOit | A4 | 64,20 / 68,11 / 73,87 | 600 | 780412320 | 5CE6160C23EB79D03EF9A4E7FCBC68C95783547F8CD569FC107B00B626F8D848 | AEED3C257D90299E3C4FD7DAC589267FBDFE8F469516FF4BA19B6D99A49A8952 |
| Skies of Arcadia | DebugOptimized Vulkan | A1 | 163,37 / 180,14 / 203,00 | 600 | 787032136 | 5CE6160C23EB79D03EF9A4E7FCBC68C95783547F8CD569FC107B00B626F8D848 | 8BB07D956CF61D43316BE7029FAEDE2F4D27C245FEB7D5770C619C495A2851A0 |
| Skies of Arcadia | DebugOptimized Vulkan | B2 | 165,01 / 183,64 / 199,05 | 600 | 760576920 | 5CE6160C23EB79D03EF9A4E7FCBC68C95783547F8CD569FC107B00B626F8D848 | 8BB07D956CF61D43316BE7029FAEDE2F4D27C245FEB7D5770C619C495A2851A0 |
| Skies of Arcadia | DebugOptimized Vulkan | B3 | 148,37 / 185,75 / 199,38 | 600 | 760625088 | 5CE6160C23EB79D03EF9A4E7FCBC68C95783547F8CD569FC107B00B626F8D848 | 8BB07D956CF61D43316BE7029FAEDE2F4D27C245FEB7D5770C619C495A2851A0 |
| Skies of Arcadia | DebugOptimized Vulkan | A4 | 163,95 / 183,51 / 201,14 | 600 | 787000040 | 5CE6160C23EB79D03EF9A4E7FCBC68C95783547F8CD569FC107B00B626F8D848 | 8BB07D956CF61D43316BE7029FAEDE2F4D27C245FEB7D5770C619C495A2851A0 |
| Skies of Arcadia | DebugOptimized VulkanOit | A1 | 170,10 / 188,98 / 207,32 | 600 | 776211808 | 5CE6160C23EB79D03EF9A4E7FCBC68C95783547F8CD569FC107B00B626F8D848 | AEED3C257D90299E3C4FD7DAC589267FBDFE8F469516FF4BA19B6D99A49A8952 |
| Skies of Arcadia | DebugOptimized VulkanOit | B2 | 154,97 / 187,58 / 204,51 | 600 | 756414504 | 5CE6160C23EB79D03EF9A4E7FCBC68C95783547F8CD569FC107B00B626F8D848 | AEED3C257D90299E3C4FD7DAC589267FBDFE8F469516FF4BA19B6D99A49A8952 |
| Skies of Arcadia | DebugOptimized VulkanOit | B3 | 150,25 / 187,81 / 202,40 | 600 | 756410672 | 5CE6160C23EB79D03EF9A4E7FCBC68C95783547F8CD569FC107B00B626F8D848 | AEED3C257D90299E3C4FD7DAC589267FBDFE8F469516FF4BA19B6D99A49A8952 |
| Skies of Arcadia | DebugOptimized VulkanOit | A4 | 155,73 / 181,38 / 200,91 | 600 | 776202920 | 5CE6160C23EB79D03EF9A4E7FCBC68C95783547F8CD569FC107B00B626F8D848 | AEED3C257D90299E3C4FD7DAC589267FBDFE8F469516FF4BA19B6D99A49A8952 |

Les 32 passages terminent avec des captures et un PCM identiques dans chaque paire. Les allocations baissent de 31 à 104 Mo sur Sonic et de 20 à 26 Mo sur Skies. En Debug, Sonic Vulkan sans OIT passe de 70,22 à 67,59 FPS, contre 68,84 à 74,64 avec OIT. Skies passe de 66,78 à 68,28 sans OIT et de 67,35 à 67,41 avec OIT. Le changement est conservé pour la réduction mesurée des allocations. La baisse de Sonic sans OIT reste à surveiller.

## SH-4 — boucle continue de l’interpréteur

Chaos 0 sans présentation, 300 appels mesurés après 300 de chauffe. Le profil de référence donne 7,62 FPS en Debug et 102,28 en DebugOptimized, avec le même PCM. En Debug, les échantillons de tous les threads attribuent 0,77 % en exclusif à `Sh4Context.get_Data`, 0,76 % à `Sh4Cycles.CountCycles` et 0,65 % à `ReadNextOpcode`. Le profil comprend des threads en attente.

Le relevé JIT hors tiering montre en Debug et DebugOptimized, respectivement, 613 et 394 octets pour `Run`, 295 et 143 pour `ReadNextOpcode`, 381 et 184 pour `ExecuteOpcode`. Debug conserve notamment les appels aux accesseurs du PC, du contexte et du compteur à chaque itération. Onze tests ciblés passent après aplatissement de la boucle, dont les exceptions et les échéances d’interruption.

Le tableau A/B/B/A mesure l’interpréteur avec Vulkan WPF synchrone, sur 300 appels après 300 de chauffe. A conserve les appels imbriqués. B accède au même contexte et lit le gestionnaire mémoire courant à chaque instruction.

| Jeu | Configuration | Variante | FPS min / moy / max | Images CPU | Octets alloués | SHA-256 PCM | SHA-256 capture |
| --- | --- | --- | ---: | ---: | ---: | --- | --- |
| Sonic Adventure | Debug | A1 | 7,12 / 7,63 / 7,90 | 300 | 395895480 | 5B11601E425003627E8D7AE793D53A7B8CB9DDA6C0DBF92D0AC8BF2E1AF96088 | 338B3EAA7B69A53BD040DF8731BE392C5F52649B162496C4B68F45AAD7B65506 |
| Sonic Adventure | Debug | B2 | 10,86 / 10,98 / 11,07 | 300 | 395896040 | 5B11601E425003627E8D7AE793D53A7B8CB9DDA6C0DBF92D0AC8BF2E1AF96088 | 338B3EAA7B69A53BD040DF8731BE392C5F52649B162496C4B68F45AAD7B65506 |
| Sonic Adventure | Debug | B3 | 9,43 / 9,98 / 10,25 | 300 | 395885080 | 5B11601E425003627E8D7AE793D53A7B8CB9DDA6C0DBF92D0AC8BF2E1AF96088 | 338B3EAA7B69A53BD040DF8731BE392C5F52649B162496C4B68F45AAD7B65506 |
| Sonic Adventure | Debug | A4 | 7,81 / 7,92 / 8,07 | 300 | 395895200 | 5B11601E425003627E8D7AE793D53A7B8CB9DDA6C0DBF92D0AC8BF2E1AF96088 | 338B3EAA7B69A53BD040DF8731BE392C5F52649B162496C4B68F45AAD7B65506 |
| Sonic Adventure | DebugOptimized | A1 | 78,61 / 90,43 / 96,18 | 300 | 392660488 | 5B11601E425003627E8D7AE793D53A7B8CB9DDA6C0DBF92D0AC8BF2E1AF96088 | 338B3EAA7B69A53BD040DF8731BE392C5F52649B162496C4B68F45AAD7B65506 |
| Sonic Adventure | DebugOptimized | B2 | 86,47 / 96,93 / 102,70 | 300 | 392659544 | 5B11601E425003627E8D7AE793D53A7B8CB9DDA6C0DBF92D0AC8BF2E1AF96088 | 338B3EAA7B69A53BD040DF8731BE392C5F52649B162496C4B68F45AAD7B65506 |
| Sonic Adventure | DebugOptimized | B3 | 90,44 / 98,65 / 106,36 | 300 | 392659824 | 5B11601E425003627E8D7AE793D53A7B8CB9DDA6C0DBF92D0AC8BF2E1AF96088 | 338B3EAA7B69A53BD040DF8731BE392C5F52649B162496C4B68F45AAD7B65506 |
| Sonic Adventure | DebugOptimized | A4 | 84,11 / 91,11 / 95,68 | 300 | 392659768 | 5B11601E425003627E8D7AE793D53A7B8CB9DDA6C0DBF92D0AC8BF2E1AF96088 | 338B3EAA7B69A53BD040DF8731BE392C5F52649B162496C4B68F45AAD7B65506 |

En moyenne sur les paires A/B/B/A, Debug passe de 7,78 à 10,48 FPS (+34,79 %) et DebugOptimized de 90,77 à 97,79 FPS (+7,73 %). Le gain se répète dans les deux ordres, avec 300 images, le même PCM et la même capture dans les huit passages. La boucle est conservée. Elle ne modifie pas la voie native du dynarec et aucun FPS dynarec ne lui est attribué.

## SH-4 — accès aux registres généraux de l’interpréteur

Le profil de la boucle modifiée sans présentation donne 10,06 FPS en Debug sur Chaos 0. `Sh4Context.get_Registers` représente 0,91 % en exclusif sur les piles échantillonnées de tous les threads et le helper de création des vues d’inline arrays représente 0,41 %. La variante remplace la construction de ces vues dans les opcodes entiers et FPU par un accès par référence vérifié, à la même adresse native. Les quatorze tests ciblés passent en Debug.

Le comparatif A/B/B/A utilise la boucle continue dans les deux variantes, sur Chaos 0, en interpréteur Vulkan WPF synchrone. La fenêtre mesure 300 appels après 300 appels de chauffe.

| Jeu | Configuration | Variante | FPS min / moy / max | Images CPU | Octets alloués | SHA-256 PCM | SHA-256 capture |
| --- | --- | --- | ---: | ---: | ---: | --- | --- |
| Sonic Adventure | Debug | A1 | 9,45 / 10,04 / 10,68 | 300 | 395902144 | 5B11601E425003627E8D7AE793D53A7B8CB9DDA6C0DBF92D0AC8BF2E1AF96088 | 338B3EAA7B69A53BD040DF8731BE392C5F52649B162496C4B68F45AAD7B65506 |
| Sonic Adventure | Debug | B2 | 9,67 / 10,76 / 11,94 | 300 | 395886168 | 5B11601E425003627E8D7AE793D53A7B8CB9DDA6C0DBF92D0AC8BF2E1AF96088 | 338B3EAA7B69A53BD040DF8731BE392C5F52649B162496C4B68F45AAD7B65506 |
| Sonic Adventure | Debug | B3 | 10,49 / 11,36 / 11,94 | 300 | 395883384 | 5B11601E425003627E8D7AE793D53A7B8CB9DDA6C0DBF92D0AC8BF2E1AF96088 | 338B3EAA7B69A53BD040DF8731BE392C5F52649B162496C4B68F45AAD7B65506 |
| Sonic Adventure | Debug | A4 | 8,72 / 9,65 / 10,07 | 300 | 395887840 | 5B11601E425003627E8D7AE793D53A7B8CB9DDA6C0DBF92D0AC8BF2E1AF96088 | 338B3EAA7B69A53BD040DF8731BE392C5F52649B162496C4B68F45AAD7B65506 |
| Sonic Adventure | DebugOptimized | A1 | 82,56 / 92,59 / 101,10 | 300 | 392662832 | 5B11601E425003627E8D7AE793D53A7B8CB9DDA6C0DBF92D0AC8BF2E1AF96088 | 338B3EAA7B69A53BD040DF8731BE392C5F52649B162496C4B68F45AAD7B65506 |
| Sonic Adventure | DebugOptimized | B2 | 84,53 / 93,81 / 97,91 | 300 | 392659224 | 5B11601E425003627E8D7AE793D53A7B8CB9DDA6C0DBF92D0AC8BF2E1AF96088 | 338B3EAA7B69A53BD040DF8731BE392C5F52649B162496C4B68F45AAD7B65506 |
| Sonic Adventure | DebugOptimized | B3 | 86,70 / 92,72 / 98,93 | 300 | 392659000 | 5B11601E425003627E8D7AE793D53A7B8CB9DDA6C0DBF92D0AC8BF2E1AF96088 | 338B3EAA7B69A53BD040DF8731BE392C5F52649B162496C4B68F45AAD7B65506 |
| Sonic Adventure | DebugOptimized | A4 | 88,94 / 98,64 / 102,71 | 300 | 392658856 | 5B11601E425003627E8D7AE793D53A7B8CB9DDA6C0DBF92D0AC8BF2E1AF96088 | 338B3EAA7B69A53BD040DF8731BE392C5F52649B162496C4B68F45AAD7B65506 |

En Debug, les deux paires sont favorables. La moyenne passe de 9,85 à 11,06 FPS (+12,34 %). En DebugOptimized, elle passe de 95,62 à 93,27 FPS (−2,46 %), avec un effet de sens opposé entre les deux paires. Le PCM et la capture finale restent identiques. La modification est conservée à ce stade pour son gain Debug reproduit.

## SH-4 — données de décodage et calcul des cycles

Seize tests ciblés passent en Debug. Les données immuables utilisées par le dispatch et le calcul des cycles sont lues directement dans le descripteur. Le calcul conserve les règles du pipeline et le coût mémoire dépendant de l’état courant de la MMU. Les deux binaires conservent la boucle continue et l’accès direct aux registres.

| Jeu | Configuration | Variante | FPS min / moy / max | Images CPU | Octets alloués | SHA-256 PCM | SHA-256 capture |
| --- | --- | --- | ---: | ---: | ---: | --- | --- |
| Sonic Adventure | Debug | A1 | 9,97 / 11,41 / 12,22 | 300 | 395899800 | 5B11601E425003627E8D7AE793D53A7B8CB9DDA6C0DBF92D0AC8BF2E1AF96088 | 338B3EAA7B69A53BD040DF8731BE392C5F52649B162496C4B68F45AAD7B65506 |
| Sonic Adventure | Debug | B2 | 11,71 / 12,74 / 13,47 | 300 | 395889120 | 5B11601E425003627E8D7AE793D53A7B8CB9DDA6C0DBF92D0AC8BF2E1AF96088 | 338B3EAA7B69A53BD040DF8731BE392C5F52649B162496C4B68F45AAD7B65506 |
| Sonic Adventure | Debug | B3 | 13,38 / 13,61 / 13,81 | 300 | 395892184 | 5B11601E425003627E8D7AE793D53A7B8CB9DDA6C0DBF92D0AC8BF2E1AF96088 | 338B3EAA7B69A53BD040DF8731BE392C5F52649B162496C4B68F45AAD7B65506 |
| Sonic Adventure | Debug | A4 | 11,71 / 11,85 / 12,06 | 300 | 395889560 | 5B11601E425003627E8D7AE793D53A7B8CB9DDA6C0DBF92D0AC8BF2E1AF96088 | 338B3EAA7B69A53BD040DF8731BE392C5F52649B162496C4B68F45AAD7B65506 |
| Sonic Adventure | DebugOptimized | A1 | 89,46 / 96,59 / 103,22 | 300 | 392659408 | 5B11601E425003627E8D7AE793D53A7B8CB9DDA6C0DBF92D0AC8BF2E1AF96088 | 338B3EAA7B69A53BD040DF8731BE392C5F52649B162496C4B68F45AAD7B65506 |
| Sonic Adventure | DebugOptimized | B2 | 81,45 / 91,06 / 96,79 | 300 | 392659160 | 5B11601E425003627E8D7AE793D53A7B8CB9DDA6C0DBF92D0AC8BF2E1AF96088 | 338B3EAA7B69A53BD040DF8731BE392C5F52649B162496C4B68F45AAD7B65506 |
| Sonic Adventure | DebugOptimized | B3 | 79,86 / 86,16 / 91,06 | 300 | 392657936 | 5B11601E425003627E8D7AE793D53A7B8CB9DDA6C0DBF92D0AC8BF2E1AF96088 | 338B3EAA7B69A53BD040DF8731BE392C5F52649B162496C4B68F45AAD7B65506 |
| Sonic Adventure | DebugOptimized | A4 | 87,79 / 93,43 / 100,09 | 300 | 392659504 | 5B11601E425003627E8D7AE793D53A7B8CB9DDA6C0DBF92D0AC8BF2E1AF96088 | 338B3EAA7B69A53BD040DF8731BE392C5F52649B162496C4B68F45AAD7B65506 |

Les deux paires sont favorables en Debug, de 11,63 à 13,18 FPS en moyenne (+13,29 %), et défavorables en DebugOptimized, de 95,01 à 88,61 FPS (−6,74 %). Les 300 images CPU, le PCM et la capture finale concordent sur les huit essais. Variante conservée provisoirement pour profiler le chemin Debug prioritaire.

## SH-4 — accès aux registres flottants scalaires

Le profil Debug sans présentation montre le coût de la construction répétée des vues de la banque flottante. Comparatif de l’accès scalaire par référence, avec la même vérification de borne.

| Jeu | Configuration | Variante | FPS min / moy / max | Images CPU | Octets alloués | SHA-256 PCM | SHA-256 capture |
| --- | --- | --- | ---: | ---: | ---: | --- | --- |
| Sonic Adventure | Debug | A1 | 12,09 / 12,55 / 13,31 | 300 | 395892232 | 5B11601E425003627E8D7AE793D53A7B8CB9DDA6C0DBF92D0AC8BF2E1AF96088 | 338B3EAA7B69A53BD040DF8731BE392C5F52649B162496C4B68F45AAD7B65506 |
| Sonic Adventure | Debug | B2 | 12,63 / 13,78 / 14,41 | 300 | 395896072 | 5B11601E425003627E8D7AE793D53A7B8CB9DDA6C0DBF92D0AC8BF2E1AF96088 | 338B3EAA7B69A53BD040DF8731BE392C5F52649B162496C4B68F45AAD7B65506 |
| Sonic Adventure | Debug | B3 | 13,00 / 13,60 / 14,42 | 300 | 395884448 | 5B11601E425003627E8D7AE793D53A7B8CB9DDA6C0DBF92D0AC8BF2E1AF96088 | 338B3EAA7B69A53BD040DF8731BE392C5F52649B162496C4B68F45AAD7B65506 |
| Sonic Adventure | Debug | A4 | 12,46 / 12,93 / 13,93 | 300 | 395895928 | 5B11601E425003627E8D7AE793D53A7B8CB9DDA6C0DBF92D0AC8BF2E1AF96088 | 338B3EAA7B69A53BD040DF8731BE392C5F52649B162496C4B68F45AAD7B65506 |
| Sonic Adventure | DebugOptimized | A1 | 71,32 / 85,70 / 98,94 | 300 | 392659328 | 5B11601E425003627E8D7AE793D53A7B8CB9DDA6C0DBF92D0AC8BF2E1AF96088 | 338B3EAA7B69A53BD040DF8731BE392C5F52649B162496C4B68F45AAD7B65506 |
| Sonic Adventure | DebugOptimized | B2 | 78,14 / 87,51 / 95,96 | 300 | 392661712 | 5B11601E425003627E8D7AE793D53A7B8CB9DDA6C0DBF92D0AC8BF2E1AF96088 | 338B3EAA7B69A53BD040DF8731BE392C5F52649B162496C4B68F45AAD7B65506 |
| Sonic Adventure | DebugOptimized | B3 | 93,02 / 98,54 / 102,77 | 300 | 392759720 | 5B11601E425003627E8D7AE793D53A7B8CB9DDA6C0DBF92D0AC8BF2E1AF96088 | 338B3EAA7B69A53BD040DF8731BE392C5F52649B162496C4B68F45AAD7B65506 |
| Sonic Adventure | DebugOptimized | A4 | 82,06 / 88,39 / 93,85 | 300 | 392660952 | 5B11601E425003627E8D7AE793D53A7B8CB9DDA6C0DBF92D0AC8BF2E1AF96088 | 338B3EAA7B69A53BD040DF8731BE392C5F52649B162496C4B68F45AAD7B65506 |

En Debug, les deux paires progressent de 12,74 à 13,69 FPS en moyenne (+7,46 %). En DebugOptimized, la moyenne passe de 87,05 à 93,03 FPS (+6,87 %), avec une dispersion importante (85,70 à 98,54 FPS). Le nombre d’images CPU, le PCM et la capture finale concordent sur les huit essais.

## SH-4 — lecture mémoire 16 bits

La lecture des opcodes garde le mapping courant, le masque du miroir et le gestionnaire 16 bits. Le comparatif isole la lecture typée du chemin générique.

| Jeu | Configuration | Variante | FPS min / moy / max | Images CPU | Octets alloués | SHA-256 PCM | SHA-256 capture |
| --- | --- | --- | ---: | ---: | ---: | --- | --- |
| Sonic Adventure | Debug | A1 | 12,76 / 13,50 / 14,00 | 300 | 395877056 | 5B11601E425003627E8D7AE793D53A7B8CB9DDA6C0DBF92D0AC8BF2E1AF96088 | 338B3EAA7B69A53BD040DF8731BE392C5F52649B162496C4B68F45AAD7B65506 |
| Sonic Adventure | Debug | B2 | 14,20 / 14,76 / 15,16 | 300 | 395897328 | 5B11601E425003627E8D7AE793D53A7B8CB9DDA6C0DBF92D0AC8BF2E1AF96088 | 338B3EAA7B69A53BD040DF8731BE392C5F52649B162496C4B68F45AAD7B65506 |
| Sonic Adventure | Debug | B3 | 14,76 / 14,89 / 15,02 | 300 | 395898808 | 5B11601E425003627E8D7AE793D53A7B8CB9DDA6C0DBF92D0AC8BF2E1AF96088 | 338B3EAA7B69A53BD040DF8731BE392C5F52649B162496C4B68F45AAD7B65506 |
| Sonic Adventure | Debug | A4 | 12,77 / 13,93 / 14,52 | 300 | 395896544 | 5B11601E425003627E8D7AE793D53A7B8CB9DDA6C0DBF92D0AC8BF2E1AF96088 | 338B3EAA7B69A53BD040DF8731BE392C5F52649B162496C4B68F45AAD7B65506 |
| Sonic Adventure | DebugOptimized | A1 | 73,04 / 74,38 / 77,79 | 300 | 392758704 | 5B11601E425003627E8D7AE793D53A7B8CB9DDA6C0DBF92D0AC8BF2E1AF96088 | 338B3EAA7B69A53BD040DF8731BE392C5F52649B162496C4B68F45AAD7B65506 |
| Sonic Adventure | DebugOptimized | B2 | 84,86 / 96,58 / 104,67 | 300 | 392660136 | 5B11601E425003627E8D7AE793D53A7B8CB9DDA6C0DBF92D0AC8BF2E1AF96088 | 338B3EAA7B69A53BD040DF8731BE392C5F52649B162496C4B68F45AAD7B65506 |
| Sonic Adventure | DebugOptimized | B3 | 92,85 / 102,19 / 107,73 | 300 | 392759840 | 5B11601E425003627E8D7AE793D53A7B8CB9DDA6C0DBF92D0AC8BF2E1AF96088 | 338B3EAA7B69A53BD040DF8731BE392C5F52649B162496C4B68F45AAD7B65506 |
| Sonic Adventure | DebugOptimized | A4 | 86,86 / 91,96 / 95,59 | 300 | 392660808 | 5B11601E425003627E8D7AE793D53A7B8CB9DDA6C0DBF92D0AC8BF2E1AF96088 | 338B3EAA7B69A53BD040DF8731BE392C5F52649B162496C4B68F45AAD7B65506 |
| Skies of Arcadia | Debug | A1 | 10,03 / 10,45 / 11,65 | 300 | 382218800 | A83C9CB4FD3D5E820F6563575ADD49F1974265177B756E5FF4D707CBB61449DE | CF346C793F5075F23514D3F7ADDA9D5E82A6A2B281F037D5C65DFBD07C357141 |
| Skies of Arcadia | Debug | B2 | 10,57 / 11,65 / 12,52 | 300 | 382219016 | A83C9CB4FD3D5E820F6563575ADD49F1974265177B756E5FF4D707CBB61449DE | CF346C793F5075F23514D3F7ADDA9D5E82A6A2B281F037D5C65DFBD07C357141 |
| Skies of Arcadia | Debug | B3 | 12,23 / 12,60 / 12,97 | 300 | 382231408 | A83C9CB4FD3D5E820F6563575ADD49F1974265177B756E5FF4D707CBB61449DE | CF346C793F5075F23514D3F7ADDA9D5E82A6A2B281F037D5C65DFBD07C357141 |
| Skies of Arcadia | Debug | A4 | 11,40 / 11,75 / 12,09 | 300 | 382218888 | A83C9CB4FD3D5E820F6563575ADD49F1974265177B756E5FF4D707CBB61449DE | CF346C793F5075F23514D3F7ADDA9D5E82A6A2B281F037D5C65DFBD07C357141 |
| Skies of Arcadia | DebugOptimized | A1 | 76,50 / 78,30 / 80,22 | 300 | 380122056 | A83C9CB4FD3D5E820F6563575ADD49F1974265177B756E5FF4D707CBB61449DE | CF346C793F5075F23514D3F7ADDA9D5E82A6A2B281F037D5C65DFBD07C357141 |
| Skies of Arcadia | DebugOptimized | B2 | 76,71 / 83,47 / 91,25 | 300 | 380118616 | A83C9CB4FD3D5E820F6563575ADD49F1974265177B756E5FF4D707CBB61449DE | CF346C793F5075F23514D3F7ADDA9D5E82A6A2B281F037D5C65DFBD07C357141 |
| Skies of Arcadia | DebugOptimized | B3 | 79,89 / 87,04 / 91,05 | 300 | 380117896 | A83C9CB4FD3D5E820F6563575ADD49F1974265177B756E5FF4D707CBB61449DE | CF346C793F5075F23514D3F7ADDA9D5E82A6A2B281F037D5C65DFBD07C357141 |
| Skies of Arcadia | DebugOptimized | A4 | 75,37 / 80,68 / 85,25 | 300 | 380122920 | A83C9CB4FD3D5E820F6563575ADD49F1974265177B756E5FF4D707CBB61449DE | CF346C793F5075F23514D3F7ADDA9D5E82A6A2B281F037D5C65DFBD07C357141 |

| Jeu | Debug A → B | DebugOptimized A → B |
| --- | ---: | ---: |
| Sonic Adventure | 13,72 → 14,83 (+8,10 %) | 83,17 → 99,39 (+19,50 %) |
| Skies of Arcadia | 11,10 → 12,13 (+9,23 %) | 79,49 → 85,26 (+7,25 %) |

Les deux paires par configuration progressent. La référence DebugOptimized de Sonic Adventure varie fortement entre A1 et A4. Les essais valident le sens du gain sur ces scènes, avec une amplitude moins précise. Les 300 images CPU, le PCM et la capture finale concordent pour chaque jeu.

### Désassemblage DebugOptimized du changement de décodage

En FullOpts sans compilation tierée, `Sh4Interpreter.Run` passe de 682 à 679 octets. Le test du bit FPU devient une comparaison d’octet, sans changement du dispatch. `CountCycles` passe de 198 à 195 octets et lit le champ `Unit` avant le premier branchement. Le binaire de référence peut différer cette lecture jusqu’au test de l’unité ou à sa mise à jour. Aucun appel supplémentaire n’apparaît dans les deux fonctions. Ce profil explique la différence de chemin machine, sans établir la cause de la baisse de débit mesurée avec le JIT normal. La variante reste provisoire.

## Relevé rapide du jeu le plus lent par mode

Sélection par FPS moyen historique le plus faible pour chaque combinaison. Les scènes reconstituées peuvent différer du relevé historique. Chaque passage chauffe sur 30 appels, puis mesure trois fenêtres de 20 appels sans limiteur demandé par le banc. Les FPS comptent les images soumises à la surface. Le nombre d’images natives et CPU permet d’identifier les replis. Les captures finales sont sous `artifacts/dreamcast-catalogue/screenshots/releve-rapide`.

| Mode | Jeu | Backend | OIT | Présentation | Rendu | Build | SH-4 | Ancienne moyenne | FPS min / moy / max | Images GPU / CPU | Hz émulés |
| ---: | --- | --- | --- | --- | --- | --- | --- | ---: | ---: | ---: | ---: |
| 1 | Taxi 2 - Le Jeu v1.000 (2000)(Ubi Soft)(PAL)(FR)[!] | Direct3D 11 | Non | GPU native | Synchrone | Debug | interpreter | 3,55 | 5,84 / 6,04 / 6,21 | 60 / 0 | 50,000 |
| 2 | Sega Rally 2 v1.001 (1999)(Sega)(PAL)[!] | Direct3D 11 | Non | GPU native | Synchrone | Debug | dynarec | 30,60 | 26,63 / 27,26 / 27,83 | 60 / 0 | 50,000 |
| 3 | Taxi 2 - Le Jeu v1.000 (2000)(Ubi Soft)(PAL)(FR)[!] | Direct3D 11 | Non | GPU native | Synchrone | DebugOptimized | interpreter | 45,75 | 41,76 / 44,69 / 46,87 | 60 / 0 | 50,000 |
| 4 | Sega Rally 2 v1.001 (1999)(Sega)(PAL)[!] | Direct3D 11 | Non | GPU native | Synchrone | DebugOptimized | dynarec | 126,89 | 37,97 / 42,55 / 45,74 | 60 / 0 | 50,000 |
| 5 | Sega Rally 2 v1.001 (1999)(Sega)(PAL)[!] | Direct3D 11 | Non | GPU native | Synchrone | Release | interpreter | 45,63 | 42,49 / 44,95 / 48,57 | 60 / 0 | 50,000 |
| 6 | Sega Rally 2 v1.001 (1999)(Sega)(PAL)[!] | Direct3D 11 | Non | GPU native | Synchrone | Release | dynarec | 146,30 | 99,75 / 102,97 / 106,59 | 60 / 0 | 50,000 |
| 7 | Taxi 2 - Le Jeu v1.000 (2000)(Ubi Soft)(PAL)(FR)[!] | Direct3D 11 | Non | GPU native | Multithread | Debug | interpreter | 4,11 | 6,33 / 6,45 / 6,58 | 60 / 0 | 50,000 |
| 8 | Sega Rally 2 v1.001 (1999)(Sega)(PAL)[!] | Direct3D 11 | Non | GPU native | Multithread | Debug | dynarec | 29,82 | 25,69 / 27,89 / 29,69 | 60 / 0 | 50,000 |
| 9 | Taxi 2 - Le Jeu v1.000 (2000)(Ubi Soft)(PAL)(FR)[!] | Direct3D 11 | Non | GPU native | Multithread | DebugOptimized | interpreter | 45,09 | 38,43 / 39,87 / 40,99 | 60 / 0 | 50,000 |
| 10 | Sega Rally 2 v1.001 (1999)(Sega)(PAL)[!] | Direct3D 11 | Non | GPU native | Multithread | DebugOptimized | dynarec | 133,59 | 82,74 / 93,06 / 100,09 | 60 / 0 | 50,000 |
| 11 | Sega Rally 2 v1.001 (1999)(Sega)(PAL)[!] | Direct3D 11 | Non | GPU native | Multithread | Release | interpreter | 49,73 | 43,07 / 44,77 / 45,98 | 60 / 0 | 50,000 |
| 12 | Shenmue v1.001 (2000)(Sega)(PAL)(M4) | Direct3D 11 | Non | GPU native | Multithread | Release | dynarec | 137,07 | 113,06 / 114,36 / 116,66 | 60 / 0 | 50,000 |
| 13 | Taxi 2 - Le Jeu v1.000 (2000)(Ubi Soft)(PAL)(FR)[!] | Direct3D 11 | Non | WPF | Synchrone | Debug | interpreter | 4,10 | 5,44 / 5,65 / 6,03 | 0 / 60 | 50,000 |
| 14 | Sega Rally 2 v1.001 (1999)(Sega)(PAL)[!] | Direct3D 11 | Non | WPF | Synchrone | Debug | dynarec | 26,84 | 28,34 / 29,07 / 30,34 | 0 / 60 | 50,000 |
| 15 | Taxi 2 - Le Jeu v1.000 (2000)(Ubi Soft)(PAL)(FR)[!] | Direct3D 11 | Non | WPF | Synchrone | DebugOptimized | interpreter | 39,72 | 35,43 / 41,32 / 47,14 | 0 / 60 | 50,000 |
| 16 | Sega Rally 2 v1.001 (1999)(Sega)(PAL)[!] | Direct3D 11 | Non | WPF | Synchrone | DebugOptimized | dynarec | 107,51 | 34,28 / 42,25 / 51,70 | 0 / 60 | 50,000 |
| 17 | Taxi 2 - Le Jeu v1.000 (2000)(Ubi Soft)(PAL)(FR)[!] | Direct3D 11 | Non | WPF | Synchrone | Release | interpreter | 45,30 | 47,04 / 48,12 / 49,04 | 0 / 60 | 50,000 |
| 18 | Sega Rally 2 v1.001 (1999)(Sega)(PAL)[!] | Direct3D 11 | Non | WPF | Synchrone | Release | dynarec | 105,86 | 39,41 / 42,81 / 50,17 | 0 / 60 | 50,000 |
| 19 | Sega Rally 2 v1.001 (1999)(Sega)(PAL)[!] | Direct3D 11 | Non | WPF | Multithread | Debug | interpreter | 3,97 | 5,81 / 5,88 / 5,96 | 0 / 60 | 50,000 |
| 20 | Sega Rally 2 v1.001 (1999)(Sega)(PAL)[!] | Direct3D 11 | Non | WPF | Multithread | Debug | dynarec | 27,91 | 27,84 / 29,01 / 29,65 | 0 / 60 | 50,000 |
| 21 | Taxi 2 - Le Jeu v1.000 (2000)(Ubi Soft)(PAL)(FR)[!] | Direct3D 11 | Non | WPF | Multithread | DebugOptimized | interpreter | 45,28 | 41,06 / 43,75 / 47,01 | 0 / 60 | 50,000 |
| 22 | Shenmue v1.001 (2000)(Sega)(PAL)(M4) | Direct3D 11 | Non | WPF | Multithread | DebugOptimized | dynarec | 102,96 | 93,17 / 103,32 / 109,29 | 0 / 60 | 50,000 |
| 23 | Taxi 2 - Le Jeu v1.000 (2000)(Ubi Soft)(PAL)(FR)[!] | Direct3D 11 | Non | WPF | Multithread | Release | interpreter | 42,60 | 43,73 / 46,26 / 48,89 | 0 / 60 | 50,000 |
| 24 | Sega Rally 2 v1.001 (1999)(Sega)(PAL)[!] | Direct3D 11 | Non | WPF | Multithread | Release | dynarec | 113,56 | 50,01 / 75,94 / 103,78 | 0 / 60 | 50,000 |
| 25 | Sega Rally 2 v1.001 (1999)(Sega)(PAL)[!] | Direct3D 11 | Oui | GPU native | Synchrone | Debug | interpreter | 4,09 | 5,98 / 6,07 / 6,16 | 60 / 0 | 50,000 |
| 26 | Sega Rally 2 v1.001 (1999)(Sega)(PAL)[!] | Direct3D 11 | Oui | GPU native | Synchrone | Debug | dynarec | 30,06 | 29,76 / 30,35 / 31,07 | 60 / 0 | 50,000 |
| 27 | Taxi 2 - Le Jeu v1.000 (2000)(Ubi Soft)(PAL)(FR)[!] | Direct3D 11 | Oui | GPU native | Synchrone | DebugOptimized | interpreter | 43,53 | 40,67 / 43,48 / 47,84 | 60 / 0 | 50,000 |
| 28 | Sega Rally 2 v1.001 (1999)(Sega)(PAL)[!] | Direct3D 11 | Oui | GPU native | Synchrone | DebugOptimized | dynarec | 135,15 | 36,82 / 44,29 / 50,00 | 60 / 0 | 50,000 |
| 29 | Taxi 2 - Le Jeu v1.000 (2000)(Ubi Soft)(PAL)(FR)[!] | Direct3D 11 | Oui | GPU native | Synchrone | Release | interpreter | 49,89 | 45,63 / 47,56 / 49,27 | 60 / 0 | 50,000 |
| 30 | Sega Rally 2 v1.001 (1999)(Sega)(PAL)[!] | Direct3D 11 | Oui | GPU native | Synchrone | Release | dynarec | 133,13 | 58,48 / 81,43 / 107,26 | 60 / 0 | 50,000 |
| 31 | Sega Rally 2 v1.001 (1999)(Sega)(PAL)[!] | Direct3D 11 | Oui | GPU native | Multithread | Debug | interpreter | 3,87 | 5,83 / 5,87 / 5,93 | 60 / 0 | 50,000 |
| 32 | Sega Rally 2 v1.001 (1999)(Sega)(PAL)[!] | Direct3D 11 | Oui | GPU native | Multithread | Debug | dynarec | 30,49 | 27,85 / 29,79 / 31,42 | 60 / 0 | 50,000 |
| 33 | Taxi 2 - Le Jeu v1.000 (2000)(Ubi Soft)(PAL)(FR)[!] | Direct3D 11 | Oui | GPU native | Multithread | DebugOptimized | interpreter | 42,57 | 38,83 / 42,65 / 46,09 | 60 / 0 | 50,000 |
| 34 | Sega Rally 2 v1.001 (1999)(Sega)(PAL)[!] | Direct3D 11 | Oui | GPU native | Multithread | DebugOptimized | dynarec | 112,95 | 39,27 / 50,66 / 80,32 | 60 / 0 | 50,000 |
| 35 | Sega Rally 2 v1.001 (1999)(Sega)(PAL)[!] | Direct3D 11 | Oui | GPU native | Multithread | Release | interpreter | 44,49 | 41,91 / 44,53 / 50,46 | 60 / 0 | 50,000 |
| 36 | Sega Rally 2 v1.001 (1999)(Sega)(PAL)[!] | Direct3D 11 | Oui | GPU native | Multithread | Release | dynarec | 138,53 | 56,43 / 81,72 / 106,17 | 60 / 0 | 50,000 |
| 37 | Taxi 2 - Le Jeu v1.000 (2000)(Ubi Soft)(PAL)(FR)[!] | Direct3D 11 | Oui | WPF | Synchrone | Debug | interpreter | 4,25 | 5,75 / 5,91 / 6,08 | 0 / 60 | 50,000 |
| 38 | Sega Rally 2 v1.001 (1999)(Sega)(PAL)[!] | Direct3D 11 | Oui | WPF | Synchrone | Debug | dynarec | 26,25 | 26,94 / 27,74 / 28,38 | 0 / 60 | 50,000 |
| 39 | Sega Rally 2 v1.001 (1999)(Sega)(PAL)[!] | Direct3D 11 | Oui | WPF | Synchrone | DebugOptimized | interpreter | 41,08 | 39,12 / 40,59 / 41,45 | 0 / 60 | 50,000 |
| 40 | Sega Rally 2 v1.001 (1999)(Sega)(PAL)[!] | Direct3D 11 | Oui | WPF | Synchrone | DebugOptimized | dynarec | 95,51 | 34,17 / 48,27 / 83,54 | 0 / 60 | 50,000 |
| 41 | Sega Rally 2 v1.001 (1999)(Sega)(PAL)[!] | Direct3D 11 | Oui | WPF | Synchrone | Release | interpreter | 42,01 | 33,35 / 37,88 / 45,12 | 0 / 60 | 50,000 |
| 42 | Sega Rally 2 v1.001 (1999)(Sega)(PAL)[!] | Direct3D 11 | Oui | WPF | Synchrone | Release | dynarec | 101,45 | 52,72 / 57,72 / 61,25 | 0 / 60 | 50,000 |
| 43 | Sega Rally 2 v1.001 (1999)(Sega)(PAL)[!] | Direct3D 11 | Oui | WPF | Multithread | Debug | interpreter | 3,99 | 5,05 / 5,16 / 5,30 | 0 / 60 | 50,000 |
| 44 | Sega Rally 2 v1.001 (1999)(Sega)(PAL)[!] | Direct3D 11 | Oui | WPF | Multithread | Debug | dynarec | 26,37 | 27,23 / 28,47 / 30,00 | 0 / 60 | 50,000 |
| 45 | Sega Rally 2 v1.001 (1999)(Sega)(PAL)[!] | Direct3D 11 | Oui | WPF | Multithread | DebugOptimized | interpreter | 40,52 | 40,88 / 42,36 / 44,98 | 0 / 60 | 50,000 |
| 46 | Sega Rally 2 v1.001 (1999)(Sega)(PAL)[!] | Direct3D 11 | Oui | WPF | Multithread | DebugOptimized | dynarec | 115,16 | 37,29 / 45,00 / 50,77 | 0 / 60 | 50,000 |
| 47 | Sega Rally 2 v1.001 (1999)(Sega)(PAL)[!] | Direct3D 11 | Oui | WPF | Multithread | Release | interpreter | 46,07 | 40,86 / 44,10 / 47,22 | 0 / 60 | 50,000 |
| 48 | Sega Rally 2 v1.001 (1999)(Sega)(PAL)[!] | Direct3D 11 | Oui | WPF | Multithread | Release | dynarec | 105,97 | 58,74 / 82,56 / 107,52 | 0 / 60 | 50,000 |
| 49 | Sega Rally 2 v1.001 (1999)(Sega)(PAL)[!] | OpenGL | Non | GPU native | Synchrone | Debug | interpreter | 4,04 | 5,76 / 5,82 / 5,93 | 60 / 0 | 50,000 |
| 50 | Sega Rally 2 v1.001 (1999)(Sega)(PAL)[!] | OpenGL | Non | GPU native | Synchrone | Debug | dynarec | 26,12 | 28,58 / 29,11 / 29,70 | 60 / 0 | 50,000 |
| 51 | Taxi 2 - Le Jeu v1.000 (2000)(Ubi Soft)(PAL)(FR)[!] | OpenGL | Non | GPU native | Synchrone | DebugOptimized | interpreter | 43,59 | 40,70 / 41,21 / 42,01 | 60 / 0 | 50,000 |
| 52 | Crazy Taxi v1.000 (2000) (Europe) | OpenGL | Non | GPU native | Synchrone | DebugOptimized | dynarec | 103,99 | 18,77 / 37,83 / 77,22 | 60 / 0 | 50,000 |
| 53 | Taxi 2 - Le Jeu v1.000 (2000)(Ubi Soft)(PAL)(FR)[!] | OpenGL | Non | GPU native | Synchrone | Release | interpreter | 48,29 | 43,82 / 45,44 / 46,84 | 60 / 0 | 50,000 |
| 54 | Taxi 2 - Le Jeu v1.000 (2000)(Ubi Soft)(PAL)(FR)[!] | OpenGL | Non | GPU native | Synchrone | Release | dynarec | 87,19 | 49,79 / 74,04 / 101,45 | 60 / 0 | 50,000 |
| 55 | Sega Rally 2 v1.001 (1999)(Sega)(PAL)[!] | OpenGL | Non | GPU native | Multithread | Debug | interpreter | 4,13 | 5,72 / 5,86 / 5,97 | 60 / 0 | 50,000 |
| 56 | Sega Rally 2 v1.001 (1999)(Sega)(PAL)[!] | OpenGL | Non | GPU native | Multithread | Debug | dynarec | 29,10 | 27,69 / 28,31 / 29,60 | 60 / 0 | 50,000 |
| 57 | Taxi 2 - Le Jeu v1.000 (2000)(Ubi Soft)(PAL)(FR)[!] | OpenGL | Non | GPU native | Multithread | DebugOptimized | interpreter | 43,63 | 37,93 / 41,31 / 44,65 | 60 / 0 | 50,000 |
| 58 | Sega Rally 2 v1.001 (1999)(Sega)(PAL)[!] | OpenGL | Non | GPU native | Multithread | DebugOptimized | dynarec | 117,06 | 44,82 / 68,20 / 97,86 | 60 / 0 | 50,000 |
| 59 | Taxi 2 - Le Jeu v1.000 (2000)(Ubi Soft)(PAL)(FR)[!] | OpenGL | Non | GPU native | Multithread | Release | interpreter | 47,61 | 44,71 / 46,01 / 47,73 | 60 / 0 | 50,000 |
| 60 | Taxi 2 - Le Jeu v1.000 (2000)(Ubi Soft)(PAL)(FR)[!] | OpenGL | Non | GPU native | Multithread | Release | dynarec | 101,93 | 45,56 / 71,42 / 104,69 | 60 / 0 | 50,000 |
| 61 | Taxi 2 - Le Jeu v1.000 (2000)(Ubi Soft)(PAL)(FR)[!] | OpenGL | Non | WPF | Synchrone | Debug | interpreter | 3,89 | 6,11 / 6,17 / 6,24 | 0 / 60 | 50,000 |
| 62 | Sega Rally 2 v1.001 (1999)(Sega)(PAL)[!] | OpenGL | Non | WPF | Synchrone | Debug | dynarec | 25,59 | 26,06 / 27,43 / 28,69 | 0 / 60 | 50,000 |
| 63 | Taxi 2 - Le Jeu v1.000 (2000)(Ubi Soft)(PAL)(FR)[!] | OpenGL | Non | WPF | Synchrone | DebugOptimized | interpreter | 43,50 | 38,97 / 43,03 / 47,04 | 0 / 60 | 50,000 |
| 64 | Sega Rally 2 v1.001 (1999)(Sega)(PAL)[!] | OpenGL | Non | WPF | Synchrone | DebugOptimized | dynarec | 95,74 | 64,20 / 74,30 / 85,24 | 0 / 60 | 50,000 |
| 65 | Taxi 2 - Le Jeu v1.000 (2000)(Ubi Soft)(PAL)(FR)[!] | OpenGL | Non | WPF | Synchrone | Release | interpreter | 43,44 | 39,05 / 45,17 / 51,36 | 0 / 60 | 50,000 |
| 66 | Taxi 2 - Le Jeu v1.000 (2000)(Ubi Soft)(PAL)(FR)[!] | OpenGL | Non | WPF | Synchrone | Release | dynarec | 91,10 | 70,99 / 82,40 / 94,59 | 0 / 60 | 50,000 |
| 67 | Sega Rally 2 v1.001 (1999)(Sega)(PAL)[!] | OpenGL | Non | WPF | Multithread | Debug | interpreter | 4,07 | 5,47 / 5,73 / 5,89 | 0 / 60 | 50,000 |
| 68 | Sega Rally 2 v1.001 (1999)(Sega)(PAL)[!] | OpenGL | Non | WPF | Multithread | Debug | dynarec | 26,40 | 26,74 / 27,35 / 27,73 | 0 / 60 | 50,000 |
| 69 | Taxi 2 - Le Jeu v1.000 (2000)(Ubi Soft)(PAL)(FR)[!] | OpenGL | Non | WPF | Multithread | DebugOptimized | interpreter | 45,68 | 37,10 / 41,77 / 47,78 | 0 / 60 | 50,000 |
| 70 | Sega Rally 2 v1.001 (1999)(Sega)(PAL)[!] | OpenGL | Non | WPF | Multithread | DebugOptimized | dynarec | 94,68 | 75,70 / 86,77 / 96,82 | 0 / 60 | 50,000 |
| 71 | Taxi 2 - Le Jeu v1.000 (2000)(Ubi Soft)(PAL)(FR)[!] | OpenGL | Non | WPF | Multithread | Release | interpreter | 45,61 | 35,83 / 44,25 / 50,31 | 0 / 60 | 50,000 |
| 72 | Sega Rally 2 v1.001 (1999)(Sega)(PAL)[!] | OpenGL | Non | WPF | Multithread | Release | dynarec | 92,91 | 58,00 / 79,17 / 98,29 | 0 / 60 | 50,000 |
| 73 | Sega Rally 2 v1.001 (1999)(Sega)(PAL)[!] | OpenGL | Oui | GPU native | Synchrone | Debug | interpreter | 4,06 | 5,62 / 5,70 / 5,85 | 60 / 0 | 50,000 |
| 74 | Sega Rally 2 v1.001 (1999)(Sega)(PAL)[!] | OpenGL | Oui | GPU native | Synchrone | Debug | dynarec | 28,34 | 26,92 / 27,76 / 29,15 | 60 / 0 | 50,000 |
| 75 | Taxi 2 - Le Jeu v1.000 (2000)(Ubi Soft)(PAL)(FR)[!] | OpenGL | Oui | GPU native | Synchrone | DebugOptimized | interpreter | 42,88 | 39,17 / 42,65 / 44,97 | 60 / 0 | 50,000 |
| 76 | Sega Rally 2 v1.001 (1999)(Sega)(PAL)[!] | OpenGL | Oui | GPU native | Synchrone | DebugOptimized | dynarec | 98,22 | 90,00 / 93,74 / 100,38 | 60 / 0 | 50,000 |
| 77 | Taxi 2 - Le Jeu v1.000 (2000)(Ubi Soft)(PAL)(FR)[!] | OpenGL | Oui | GPU native | Synchrone | Release | interpreter | 46,86 | 44,37 / 46,00 / 49,65 | 60 / 0 | 50,000 |
| 78 | Sega Rally 2 v1.001 (1999)(Sega)(PAL)[!] | OpenGL | Oui | GPU native | Synchrone | Release | dynarec | 91,65 | 48,55 / 71,54 / 95,48 | 60 / 0 | 50,000 |
| 79 | Sega Rally 2 v1.001 (1999)(Sega)(PAL)[!] | OpenGL | Oui | GPU native | Multithread | Debug | interpreter | 3,98 | 5,62 / 5,83 / 5,98 | 60 / 0 | 50,000 |
| 80 | Sega Rally 2 v1.001 (1999)(Sega)(PAL)[!] | OpenGL | Oui | GPU native | Multithread | Debug | dynarec | 29,32 | 25,92 / 28,21 / 30,35 | 60 / 0 | 50,000 |
| 81 | Sega Rally 2 v1.001 (1999)(Sega)(PAL)[!] | OpenGL | Oui | GPU native | Multithread | DebugOptimized | interpreter | 44,66 | 39,11 / 40,97 / 44,08 | 60 / 0 | 50,000 |
| 82 | Shenmue II v1.001 (2001)(Sega)(PAL)(M4) | OpenGL | Oui | GPU native | Multithread | DebugOptimized | dynarec | 104,84 | 40,24 / 50,39 / 67,99 | 60 / 0 | 50,000 |
| 83 | Sega Rally 2 v1.001 (1999)(Sega)(PAL)[!] | OpenGL | Oui | GPU native | Multithread | Release | interpreter | 46,33 | 42,93 / 44,74 / 48,64 | 60 / 0 | 50,000 |
| 84 | Taxi 2 - Le Jeu v1.000 (2000)(Ubi Soft)(PAL)(FR)[!] | OpenGL | Oui | GPU native | Multithread | Release | dynarec | 80,27 | 43,89 / 67,67 / 94,78 | 60 / 0 | 50,000 |
| 85 | Sega Rally 2 v1.001 (1999)(Sega)(PAL)[!] | OpenGL | Oui | WPF | Synchrone | Debug | interpreter | 3,94 | 5,75 / 5,79 / 5,85 | 0 / 60 | 50,000 |
| 86 | Sega Rally 2 v1.001 (1999)(Sega)(PAL)[!] | OpenGL | Oui | WPF | Synchrone | Debug | dynarec | 25,45 | 26,63 / 27,47 / 29,05 | 0 / 60 | 50,000 |
| 87 | Taxi 2 - Le Jeu v1.000 (2000)(Ubi Soft)(PAL)(FR)[!] | OpenGL | Oui | WPF | Synchrone | DebugOptimized | interpreter | 41,51 | 38,68 / 43,41 / 46,30 | 0 / 60 | 50,000 |
| 88 | Sega Rally 2 v1.001 (1999)(Sega)(PAL)[!] | OpenGL | Oui | WPF | Synchrone | DebugOptimized | dynarec | 82,49 | 82,68 / 94,55 / 102,82 | 0 / 60 | 50,000 |
| 89 | Sega Rally 2 v1.001 (1999)(Sega)(PAL)[!] | OpenGL | Oui | WPF | Synchrone | Release | interpreter | 42,53 | 34,22 / 39,53 / 43,33 | 0 / 60 | 50,000 |
| 90 | Shenmue II v1.001 (2001)(Sega)(PAL)(M4) | OpenGL | Oui | WPF | Synchrone | Release | dynarec | 92,65 | 77,16 / 90,69 / 101,37 | 0 / 60 | 50,000 |
| 91 | Taxi 2 - Le Jeu v1.000 (2000)(Ubi Soft)(PAL)(FR)[!] | OpenGL | Oui | WPF | Multithread | Debug | interpreter | 3,65 | 6,19 / 6,33 / 6,47 | 0 / 60 | 50,000 |
| 92 | Sega Rally 2 v1.001 (1999)(Sega)(PAL)[!] | OpenGL | Oui | WPF | Multithread | Debug | dynarec | 26,85 | 26,91 / 27,98 / 29,36 | 0 / 60 | 50,000 |
| 93 | Taxi 2 - Le Jeu v1.000 (2000)(Ubi Soft)(PAL)(FR)[!] | OpenGL | Oui | WPF | Multithread | DebugOptimized | interpreter | 44,01 | 39,66 / 43,16 / 45,34 | 0 / 60 | 50,000 |
| 94 | Shenmue II v1.001 (2001)(Sega)(PAL)(M4) | OpenGL | Oui | WPF | Multithread | DebugOptimized | dynarec | 86,33 | 59,24 / 72,20 / 87,76 | 0 / 60 | 50,000 |
| 95 | Taxi 2 - Le Jeu v1.000 (2000)(Ubi Soft)(PAL)(FR)[!] | OpenGL | Oui | WPF | Multithread | Release | interpreter | 45,29 | 39,47 / 44,52 / 49,08 | 0 / 60 | 50,000 |
| 96 | Sega Rally 2 v1.001 (1999)(Sega)(PAL)[!] | OpenGL | Oui | WPF | Multithread | Release | dynarec | 93,00 | 88,91 / 91,74 / 93,86 | 0 / 60 | 50,000 |
| 97 | Taxi 2 - Le Jeu v1.000 (2000)(Ubi Soft)(PAL)(FR)[!] | Vulkan | Non | GPU native | Synchrone | Debug | interpreter | 3,77 | 5,65 / 5,92 / 6,20 | 60 / 0 | 50,000 |
| 98 | Sega Rally 2 v1.001 (1999)(Sega)(PAL)[!] | Vulkan | Non | GPU native | Synchrone | Debug | dynarec | 25,35 | 28,02 / 29,19 / 31,20 | 60 / 0 | 50,000 |
| 99 | Taxi 2 - Le Jeu v1.000 (2000)(Ubi Soft)(PAL)(FR)[!] | Vulkan | Non | GPU native | Synchrone | DebugOptimized | interpreter | 38,31 | 33,70 / 38,91 / 44,86 | 60 / 0 | 50,000 |
| 100 | Sega Rally 2 v1.001 (1999)(Sega)(PAL)[!] | Vulkan | Non | GPU native | Synchrone | DebugOptimized | dynarec | 128,61 | 70,58 / 80,37 / 92,59 | 60 / 0 | 50,000 |
| 101 | Sega Rally 2 v1.001 (1999)(Sega)(PAL)[!] | Vulkan | Non | GPU native | Synchrone | Release | interpreter | 44,73 | 36,83 / 41,15 / 45,97 | 60 / 0 | 50,000 |
| 102 | Sega Rally 2 v1.001 (1999)(Sega)(PAL)[!] | Vulkan | Non | GPU native | Synchrone | Release | dynarec | 130,48 | 42,05 / 67,55 / 98,78 | 60 / 0 | 50,000 |
| 103 | Sega Rally 2 v1.001 (1999)(Sega)(PAL)[!] | Vulkan | Non | GPU native | Multithread | Debug | interpreter | 4,21 | 5,67 / 5,85 / 6,09 | 60 / 0 | 50,000 |
| 104 | Sega Rally 2 v1.001 (1999)(Sega)(PAL)[!] | Vulkan | Non | GPU native | Multithread | Debug | dynarec | 30,32 | 28,72 / 29,31 / 30,50 | 60 / 0 | 50,000 |
| 105 | Taxi 2 - Le Jeu v1.000 (2000)(Ubi Soft)(PAL)(FR)[!] | Vulkan | Non | GPU native | Multithread | DebugOptimized | interpreter | 40,10 | 38,15 / 41,72 / 46,94 | 60 / 0 | 50,000 |
| 106 | Sega Rally 2 v1.001 (1999)(Sega)(PAL)[!] | Vulkan | Non | GPU native | Multithread | DebugOptimized | dynarec | 129,05 | 43,87 / 70,17 / 102,10 | 60 / 0 | 50,000 |
| 107 | Taxi 2 - Le Jeu v1.000 (2000)(Ubi Soft)(PAL)(FR)[!] | Vulkan | Non | GPU native | Multithread | Release | interpreter | 44,05 | 40,17 / 46,13 / 50,66 | 60 / 0 | 50,000 |
| 108 | Sega Rally 2 v1.001 (1999)(Sega)(PAL)[!] | Vulkan | Non | GPU native | Multithread | Release | dynarec | 138,21 | 85,57 / 93,42 / 103,69 | 60 / 0 | 50,000 |
| 109 | Sega Rally 2 v1.001 (1999)(Sega)(PAL)[!] | Vulkan | Non | WPF | Synchrone | Debug | interpreter | 4,06 | 5,66 / 5,80 / 5,96 | 0 / 60 | 50,000 |
| 110 | Sega Rally 2 v1.001 (1999)(Sega)(PAL)[!] | Vulkan | Non | WPF | Synchrone | Debug | dynarec | 25,45 | 24,07 / 25,98 / 28,53 | 0 / 60 | 50,000 |
| 111 | Taxi 2 - Le Jeu v1.000 (2000)(Ubi Soft)(PAL)(FR)[!] | Vulkan | Non | WPF | Synchrone | DebugOptimized | interpreter | 47,15 | 31,91 / 38,89 / 44,15 | 0 / 60 | 50,000 |
| 112 | Sega Rally 2 v1.001 (1999)(Sega)(PAL)[!] | Vulkan | Non | WPF | Synchrone | DebugOptimized | dynarec | 101,13 | 64,66 / 77,83 / 86,94 | 0 / 60 | 50,000 |
| 113 | Sega Rally 2 v1.001 (1999)(Sega)(PAL)[!] | Vulkan | Non | WPF | Synchrone | Release | interpreter | 41,15 | 31,55 / 37,86 / 44,28 | 0 / 60 | 50,000 |
| 114 | Sega Rally 2 v1.001 (1999)(Sega)(PAL)[!] | Vulkan | Non | WPF | Synchrone | Release | dynarec | 106,28 | 36,19 / 40,17 / 45,60 | 0 / 60 | 50,000 |
| 115 | Taxi 2 - Le Jeu v1.000 (2000)(Ubi Soft)(PAL)(FR)[!] | Vulkan | Non | WPF | Multithread | Debug | interpreter | 4,18 | 6,06 / 6,18 / 6,31 | 0 / 60 | 50,000 |
| 116 | Sega Rally 2 v1.001 (1999)(Sega)(PAL)[!] | Vulkan | Non | WPF | Multithread | Debug | dynarec | 27,25 | 25,68 / 27,03 / 28,14 | 0 / 60 | 50,000 |
| 117 | Taxi 2 - Le Jeu v1.000 (2000)(Ubi Soft)(PAL)(FR)[!] | Vulkan | Non | WPF | Multithread | DebugOptimized | interpreter | 49,87 | 35,55 / 39,09 / 44,11 | 0 / 60 | 50,000 |
| 118 | Shenmue II v1.001 (2001)(Sega)(PAL)(M4) | Vulkan | Non | WPF | Multithread | DebugOptimized | dynarec | 107,39 | 46,06 / 49,61 / 51,72 | 0 / 60 | 50,000 |
| 119 | Sega Rally 2 v1.001 (1999)(Sega)(PAL)[!] | Vulkan | Non | WPF | Multithread | Release | interpreter | 42,17 | 31,56 / 37,50 / 41,91 | 0 / 60 | 50,000 |
| 120 | Sega Rally 2 v1.001 (1999)(Sega)(PAL)[!] | Vulkan | Non | WPF | Multithread | Release | dynarec | 108,30 | 82,55 / 90,49 / 95,17 | 0 / 60 | 50,000 |
| 121 | Taxi 2 - Le Jeu v1.000 (2000)(Ubi Soft)(PAL)(FR)[!] | Vulkan | Oui | GPU native | Synchrone | Debug | interpreter | 4,16 | 6,46 / 6,58 / 6,73 | 60 / 0 | 50,000 |
| 122 | Sega Rally 2 v1.001 (1999)(Sega)(PAL)[!] | Vulkan | Oui | GPU native | Synchrone | Debug | dynarec | 29,07 | 26,25 / 27,33 / 29,47 | 60 / 0 | 50,000 |
| 123 | Taxi 2 - Le Jeu v1.000 (2000)(Ubi Soft)(PAL)(FR)[!] | Vulkan | Oui | GPU native | Synchrone | DebugOptimized | interpreter | 39,22 | 41,81 / 42,92 / 45,30 | 60 / 0 | 50,000 |
| 124 | Sega Rally 2 v1.001 (1999)(Sega)(PAL)[!] | Vulkan | Oui | GPU native | Synchrone | DebugOptimized | dynarec | 132,83 | 41,47 / 69,18 / 109,23 | 60 / 0 | 50,000 |
| 125 | Taxi 2 - Le Jeu v1.000 (2000)(Ubi Soft)(PAL)(FR)[!] | Vulkan | Oui | GPU native | Synchrone | Release | interpreter | 44,05 | 42,25 / 46,18 / 49,91 | 60 / 0 | 50,000 |
| 126 | Sega Rally 2 v1.001 (1999)(Sega)(PAL)[!] | Vulkan | Oui | GPU native | Synchrone | Release | dynarec | 119,53 | 47,93 / 73,44 / 106,61 | 60 / 0 | 50,000 |
| 127 | Taxi 2 - Le Jeu v1.000 (2000)(Ubi Soft)(PAL)(FR)[!] | Vulkan | Oui | GPU native | Multithread | Debug | interpreter | 4,31 | 6,40 / 6,44 / 6,50 | 60 / 0 | 50,000 |
| 128 | Sega Rally 2 v1.001 (1999)(Sega)(PAL)[!] | Vulkan | Oui | GPU native | Multithread | Debug | dynarec | 30,06 | 28,53 / 29,95 / 31,08 | 60 / 0 | 50,000 |
| 129 | Sega Rally 2 v1.001 (1999)(Sega)(PAL)[!] | Vulkan | Oui | GPU native | Multithread | DebugOptimized | interpreter | 38,97 | 40,52 / 42,06 / 45,42 | 60 / 0 | 50,000 |
| 130 | Sega Rally 2 v1.001 (1999)(Sega)(PAL)[!] | Vulkan | Oui | GPU native | Multithread | DebugOptimized | dynarec | 130,38 | 40,21 / 42,99 / 49,58 | 60 / 0 | 50,000 |
| 131 | Taxi 2 - Le Jeu v1.000 (2000)(Ubi Soft)(PAL)(FR)[!] | Vulkan | Oui | GPU native | Multithread | Release | interpreter | 44,19 | 44,87 / 46,05 / 48,59 | 60 / 0 | 50,000 |
| 132 | Sega Rally 2 v1.001 (1999)(Sega)(PAL)[!] | Vulkan | Oui | GPU native | Multithread | Release | dynarec | 139,46 | 42,12 / 42,58 / 43,11 | 60 / 0 | 50,000 |
| 133 | Sega Rally 2 v1.001 (1999)(Sega)(PAL)[!] | Vulkan | Oui | WPF | Synchrone | Debug | interpreter | 4,16 | 6,05 / 6,10 / 6,13 | 0 / 60 | 50,000 |
| 134 | Sega Rally 2 v1.001 (1999)(Sega)(PAL)[!] | Vulkan | Oui | WPF | Synchrone | Debug | dynarec | 25,49 | 27,41 / 28,18 / 28,97 | 0 / 60 | 50,000 |
| 135 | Sega Rally 2 v1.001 (1999)(Sega)(PAL)[!] | Vulkan | Oui | WPF | Synchrone | DebugOptimized | interpreter | 36,35 | 34,10 / 38,29 / 41,36 | 0 / 60 | 50,000 |
| 136 | Sega Rally 2 v1.001 (1999)(Sega)(PAL)[!] | Vulkan | Oui | WPF | Synchrone | DebugOptimized | dynarec | 96,99 | 68,79 / 75,94 / 84,66 | 0 / 60 | 50,000 |
| 137 | Taxi 2 - Le Jeu v1.000 (2000)(Ubi Soft)(PAL)(FR)[!] | Vulkan | Oui | WPF | Synchrone | Release | interpreter | 43,88 | 38,89 / 41,40 / 46,17 | 0 / 60 | 50,000 |
| 138 | Sega Rally 2 v1.001 (1999)(Sega)(PAL)[!] | Vulkan | Oui | WPF | Synchrone | Release | dynarec | 112,28 | 78,46 / 84,20 / 88,46 | 0 / 60 | 50,000 |
| 139 | Sega Rally 2 v1.001 (1999)(Sega)(PAL)[!] | Vulkan | Oui | WPF | Multithread | Debug | interpreter | 4,18 | 5,96 / 6,02 / 6,11 | 0 / 60 | 50,000 |
| 140 | Sega Rally 2 v1.001 (1999)(Sega)(PAL)[!] | Vulkan | Oui | WPF | Multithread | Debug | dynarec | 23,71 | 26,48 / 27,59 / 29,32 | 0 / 60 | 50,000 |
| 141 | Taxi 2 - Le Jeu v1.000 (2000)(Ubi Soft)(PAL)(FR)[!] | Vulkan | Oui | WPF | Multithread | DebugOptimized | interpreter | 35,24 | 31,71 / 36,51 / 41,06 | 0 / 60 | 50,000 |
| 142 | Shenmue II v1.001 (2001)(Sega)(PAL)(M4) | Vulkan | Oui | WPF | Multithread | DebugOptimized | dynarec | 107,39 | 43,22 / 48,54 / 53,06 | 0 / 60 | 50,000 |
| 143 | Sega Rally 2 v1.001 (1999)(Sega)(PAL)[!] | Vulkan | Oui | WPF | Multithread | Release | interpreter | 38,89 | 37,72 / 40,85 / 42,97 | 0 / 60 | 50,000 |
| 144 | Sega Rally 2 v1.001 (1999)(Sega)(PAL)[!] | Vulkan | Oui | WPF | Multithread | Release | dynarec | 117,28 | 87,88 / 96,99 / 102,75 | 0 / 60 | 50,000 |

Les 144 modes ont chacun soumis 60 images et confirmé une fréquence émulée de 50 Hz. Les 72 modes GPU natifs ont chacun soumis leurs 60 images par partage GPU. Les 144 captures finales sont présentes.

| Configuration | Plage des FPS moyens des 24 modes |
| --- | ---: |
| Debug interpréteur | 5,16 à 6,58 |
| Debug dynarec | 25,98 à 30,35 |
| DebugOptimized interpréteur | 36,51 à 44,69 |
| DebugOptimized dynarec | 37,83 à 103,32 |
| Release interpréteur | 37,50 à 48,12 |
| Release dynarec | 40,17 à 114,36 |

Les scènes jouables utilisées sont le départ de la course désert de Sega Rally 2, la première mission de Taxi 2, l’Arcade de Crazy Taxi, la chambre de Ryo dans Shenmue et son arrivée au port dans Shenmue II. Le relevé retient le jeu ayant la moyenne historique la plus basse pour chaque mode. La fenêtre courte et les scènes reconstituées limitent la comparaison directe avec les anciennes moyennes.

## MMU SH-4 — lecture unique de l’ASID

Sur Sega Rally 2 à 50 Hz en interpréteur Debug, le profil EventPipe sans présentation fait ressortir `LookupFast` et les recherches du TLB par taille de page. La variante lit PTEH une fois par consultation et réutilise cet ASID dans les trois recherches possibles.

| Passage | FPS min / moy / max |
| --- | ---: |
| A1 | 5,67 / 5,73 / 5,81 |
| B2 | 5,95 / 6,00 / 6,10 |
| B3 | 5,81 / 5,86 / 5,94 |
| A4 | 5,46 / 5,63 / 5,73 |

La moyenne passe de 5,68 à 5,93 FPS (+4,4 %). Chacun des quatre passages a soumis 120 images et produit le même PCM et la même capture finale. Mesure sur la course désert, Vulkan WPF synchrone, après 60 appels de chauffe.

### Traduction directe des instructions en mode MMU rapide

La référence inclut déjà la lecture unique de l’ASID. La variante rejoint directement `LookupFast` depuis la branche non stricte de `TranslateInstruction`. Même savestate PAL et même protocole que ci-dessus.

| Passage | FPS min / moy / max |
| --- | ---: |
| A1 | 5,76 / 5,82 / 5,87 |
| B2 | 5,97 / 6,21 / 6,39 |
| B3 | 5,86 / 6,00 / 6,09 |
| A4 | 5,44 / 5,61 / 5,72 |

La moyenne passe de 5,72 à 6,11 FPS (+6,8 %). Le nombre d’images, le PCM et la capture finale concordent pour les quatre passages.

## Profil des composants communs

Les profils EventPipe de Sega Rally 2 (désert) et Taxi 2 (première mission) couvrent chacun 180 appels en interpréteur SH-4 Debug à 50 Hz, sans surface de présentation. Les pourcentages comptent les échantillons de tous les threads, attentes comprises. `Sh4Scheduler.Tick` représente 2,02 % et 2,62 % en inclusif, contre 0,00 % et 0,01 % en exclusif. Les callbacks représentent 2,01 % et 2,61 % en inclusif. Les profils justifient d’examiner le travail appelé par l’ordonnanceur. Pour attribuer un coût à Holly ou au DMA, il reste à profiler une scène où leurs transferts dominent.

Les piles Speedscope de Taxi 2 attribuent 6 798 ms de temps échantillonné sous `HandleCallback` à `AicaUpdate`, contre 32 ms au balayage PowerVR2. Le profil de cette scène pointe donc vers le travail ARM7 et AICA déclenché par le callback. Ces durées sont des estimations issues des piles échantillonnées.

Un troisième profil a chargé le savestate original de la cinématique de Taxi 2, à 59,945 Hz, sur 180 appels en interpréteur SH-4 Debug. Ce profil sert à attribuer les coûts et reste indépendant des comparatifs PAL. `HollySystemBus.WriteArea0` représente 0,17 % en inclusif et `GdRomMedia.ReadSector` 0,01 %. Leur coût exclusif est sous la résolution d’affichage de ce relevé. La trace confirme l’activité du GD-ROM sur cette séquence et ne met pas en évidence de goulet d’étranglement dans son transfert.

## ARM7 — vue des registres dans la boucle interprétée

Sur la première mission de Taxi 2, le profil Debug à 50 Hz avec ARM7 interprété et SH-4 dynarec localise l’essentiel du coût ARM7 dans `RunInterpreter`. La variante réutilise la même vue de la banque de registres pour le budget courant et lit l’opcode directement dans la boucle. Le contrôle FIQ reste avant la lecture et le débit des cycles reste dans `ExecuteInstruction`.

| Passage | FPS min / moy / max |
| --- | ---: |
| A1 | 4,77 / 4,81 / 4,87 |
| B2 | 4,88 / 4,92 / 4,95 |
| B3 | 4,59 / 4,77 / 4,93 |
| A4 | 4,73 / 4,83 / 4,94 |

La moyenne passe de 4,82 à 4,85 FPS avec des écarts de sens opposé entre les deux paires. Le gain de cadence reste indémontré sur cette scène. Les quatre passages ont soumis 90 images après 30 appels de chauffe, avec le même PCM et la même capture finale. La modification simplifie le passage de l’opcode entre les deux méthodes.

### Contrôle conditionnel avant le dispatch ARM7

La variante vérifie les flags avant d’entrer dans le corps du décodage. Une condition fausse débite toujours six cycles. Le comparatif utilise la même scène PAL, le SH-4 dynarec et l’ARM7 interprété en Debug.

| Passage | FPS min / moy / max |
| --- | ---: |
| A1 | 4,53 / 4,67 / 4,78 |
| B2 | 5,03 / 5,11 / 5,17 |
| B3 | 5,05 / 5,08 / 5,13 |
| A4 | 4,81 / 4,86 / 4,89 |

La moyenne de 4,77 FPS passe à 5,10 FPS (+6,9 % sur les valeurs non arrondies). Les deux paires progressent. Chacun des quatre passages a produit 90 images, le même PCM et la même capture finale que la référence.

Le désassemblage MinOpts de la variante Debug donne 187 octets pour `ExecuteInstruction` et 813 482 octets pour `DispatchInstruction`. Le profil EventPipe attribue 8,61 % des échantillons exclusifs au premier et 0,18 % au second. Ces chiffres identifient la taille du code à découper et distinguent le coût attribué par le profil de la taille générée. Ils ne mesurent pas les défauts de cache d’instructions.

### Dispatch ARM7 par famille d’opcodes

Le premier comparatif découpe le dispatch après le contrôle conditionnel. Les trois familles conservent leurs étiquettes et leurs corps de cas. Les opcodes sans cas rejoignent le même traitement d’instruction indéfinie. Protocole inchangé sur la première mission PAL de Taxi 2.

| Passage | FPS min / moy / max |
| --- | ---: |
| A1 | 4,74 / 4,83 / 4,96 |
| B2 | 8,65 / 8,78 / 8,87 |
| B3 | 8,49 / 8,89 / 9,16 |
| A4 | 4,90 / 4,95 / 5,00 |

La moyenne de 4,89 FPS passe à 8,84 FPS (+80,7 %). Les deux paires progressent. Chacun des quatre passages a produit 90 images, le même PCM et la même capture finale que la référence.

Le désassemblage MinOpts confirme la compilation des quatre méthodes sur la scène. L’aiguillage fait 234 octets. Les familles font 483 407 octets pour le traitement de données et les transferts simples, 314 914 pour les transferts multiples et 650 pour les branchements et le système. La plus grosse méthode passe de 813 482 à 483 407 octets. Le gain de cadence est mesuré, sans attribution directe aux défauts de cache.

Le même comparatif dans le port de Shenmue II à 50 Hz reproduit le gain en Debug, ARM7 interprété et SH-4 dynarec.

| Passage | FPS min / moy / max |
| --- | ---: |
| A1 | 5,21 / 5,39 / 5,53 |
| B2 | 9,26 / 9,61 / 9,88 |
| B3 | 9,10 / 9,44 / 9,65 |
| A4 | 5,32 / 5,37 / 5,42 |

La moyenne de 5,38 FPS passe à 9,53 FPS (+77,0 %). Les 90 images soumises, le PCM et la capture finale concordent pour les quatre passages de cette scène.

### Dispatch ARM7 en DebugOptimized et Release

Taxi 2 charge le même état PAL. L’ARM7 est en interpréteur et le SH-4 en dynarec. Le banc mesure 120 images après 60 appels de chauffe, en Vulkan WPF synchrone. Les deux binaires de chaque configuration utilisent les mêmes corps de cas ARM7.

| Configuration | Variante | FPS min / moy / max |
| --- | --- | ---: |
| DebugOptimized | A1 | 19,58 / 19,84 / 20,33 |
| DebugOptimized | B2 | 23,77 / 26,98 / 31,09 |
| DebugOptimized | B3 | 31,11 / 31,73 / 32,49 |
| DebugOptimized | A4 | 18,75 / 19,19 / 19,57 |
| Release | A1 | 19,33 / 19,72 / 20,21 |
| Release | B2 | 30,33 / 31,59 / 33,27 |
| Release | B3 | 28,49 / 29,99 / 32,00 |
| Release | A4 | 19,99 / 20,65 / 21,22 |

Le découpage passe de 19,52 à 29,36 FPS en DebugOptimized (+50,4 %) et de 20,19 à 30,79 FPS en Release (+52,5 %). Les deux paires progressent dans chaque configuration. Les huit passages produisent chacun 120 images, la même capture finale et le même PCM.

Sur 1 200 appels depuis la cinématique du premier disque de Shenmue II à 59,945 Hz en dynarec Debug, `HollySystemBus.ReadArea0` représente 0,03 % des échantillons en inclusif. Le temps propre de `GdRomMedia.ReadSector` et de `Sh4Scheduler.Tick` est sous la résolution affichée du rapport. `Arm7Di.RunDynarec` représente 3,83 % en inclusif et 1,69 % en exclusif. Ce profil confirme que les callbacks liés à l’audio ressortent davantage sur cette scène que les transferts de disque.

## Taxi 2 — les quatre combinaisons CPU en Debug

Même binaire, même scène PAL, Vulkan WPF synchrone, 30 appels de chauffe et 90 images mesurées. Les modes sont contrôlés par une trace séparée.

| SH-4 | ARM7 | FPS min / moy / max | Images | SHA-256 PCM | SHA-256 capture |
| --- | --- | ---: | ---: | --- | --- |
| interpreter | interpreter | 3,75 / 3,93 / 4,09 | 90 | 90691C1EA9E60AE995B7A0BAEE0582F0AB21800AB4579F993E64A78D0A3AB06E | 39CC9C335EF271FFF9E5DCBACE5DBB575A88D5CA21F5EF9DFE51455D6071F459 |
| interpreter | dynarec | 5,38 / 5,53 / 5,67 | 90 | 90691C1EA9E60AE995B7A0BAEE0582F0AB21800AB4579F993E64A78D0A3AB06E | 39CC9C335EF271FFF9E5DCBACE5DBB575A88D5CA21F5EF9DFE51455D6071F459 |
| dynarec | interpreter | 8,29 / 8,38 / 8,43 | 90 | B2E27343C2F67B5811E9A4FB323FFB4CB1C7F94B0B50620AE2B207DA99388C25 | E551E67BED15497B27998595ACF6E4FD1E0D5A0DC1B1710789108165306A9C9E |
| dynarec | dynarec | 28,62 / 29,73 / 31,33 | 90 | B2E27343C2F67B5811E9A4FB323FFB4CB1C7F94B0B50620AE2B207DA99388C25 | E551E67BED15497B27998595ACF6E4FD1E0D5A0DC1B1710789108165306A9C9E |

Les quatre traces confirment les chemins attendus. Pour le SH-4, le banc relève `Sh4Interpreter.Run` ou `Sh4X64Recompiler.MainLoop`. Pour l’ARM7, il relève `Arm7Di.RunInterpreter` ou `Arm7Di.RunDynarec`.

À SH-4 dynarec constant, activer le dynarec ARM7 fait passer la cadence de 8,38 à 29,73 FPS (×3,55). Avec le SH-4 interprété, elle passe de 3,93 à 5,53 FPS (×1,41). L’ARM7 interprété limite fortement cette scène lorsque le SH-4 est recompilé. Les deux moteurs ARM7 donnent les mêmes signatures PCM et image pour un même moteur SH-4. Les signatures diffèrent entre les deux moteurs SH-4 sur cette fenêtre.

### Dispatch natif ARM7, deux dynarecs en Debug

La variante accède directement à la table ARM7 épinglée et teste le budget puis la FIQ avant de charger le PC. Premier comparatif sur la scène PAL de Taxi 2.

| Passage | FPS min / moy / max |
| --- | ---: |
| A1 | 29,95 / 30,98 / 32,35 |
| B2 | 29,25 / 30,24 / 31,06 |
| B3 | 29,04 / 29,73 / 30,17 |
| A4 | 27,67 / 28,73 / 30,43 |

La moyenne de 29,86 FPS passe à 29,99 FPS (+0,4 %), avec des paires de sens opposé. Sur les quatre passages, les 90 images, le PCM et la capture finale concordent.

Sur Shenmue II à 50 Hz, le second comparatif tourne dans le port avec les deux dynarecs.

| Passage | FPS min / moy / max |
| --- | ---: |
| A1 | 32,68 / 33,23 / 33,54 |
| B2 | 33,84 / 34,75 / 36,22 |
| B3 | 33,72 / 34,24 / 35,26 |
| A4 | 33,93 / 34,78 / 35,60 |

La moyenne de 34,01 FPS passe à 34,50 FPS (+1,4 %), avec des paires de sens opposé. Les 90 images, le PCM et la capture finale concordent. Les deux scènes ne démontrent pas de gain de débit reproductible. La modification retire le pointeur mutable du dispatch.

### Adressage FPCB relatif au contexte SH-4

Le chemin x64 combine le masque du PC avec l’indexation x64 et retire le chargement séparé de l’adresse de la table. À table constante, `((PC >> 1) & masque) × 8` et `(PC & (masque << 1)) × 4` sélectionnent la même entrée. Les douze tests de remappage, de réutilisation et d’invalidation passent en Debug.

| Jeu | A1 | B2 | B3 | A4 | Moyennes A → B |
| --- | ---: | ---: | ---: | ---: | ---: |
| Taxi 2 | 29,30 | 30,93 | 30,09 | 29,66 | 29,48 → 30,51 FPS |
| Sonic Adventure | 61,06 | 57,89 | 60,19 | 55,58 | 58,32 → 59,04 FPS |

Les quatre passages de chaque scène soumettent 90 images et produisent le même PCM et la même capture finale. Les deux paires progressent sur Taxi 2. Sur Sonic Adventure, la dispersion empêche de conclure à un gain.

### Reprise du protocole historique Taxi 2 au démarrage

Le code actuel mesure 48,81 et 50,48 FPS en Debug sur 720 images après 90 appels de chauffe, au démarrage sur BIOS réel à 59,945 Hz. Direct3D 11 assure le rendu et la capture, sans surface RML. Les deux dynarecs sont actifs et le DSP est désactivé. Les deux passages produisent 595 968 trames PCM stéréo, soit 2 383 872 octets, avec la même signature. Le relevé historique comparable indiquait 43,21 FPS. Le banc a évolué entre les deux relevés, donc cette reprise montre que la baisse ne se retrouve pas sur ce protocole, sans isoler le gain d’un commit précis.

## Taxi 2 — anciennes et nouvelles moyennes

Deux réglages historiques par build et moteur SH-4. Les nouveaux essais reprennent la première mission à 50 Hz, ARM7 en dynarec et DSP désactivé. Les anciennes et nouvelles fenêtres suivent des scènes et durées différentes. Les numéros correspondent aux captures de `artifacts/dreamcast-catalogue/screenshots/taxi2-extremes`.

| Nº | Build | SH-4 | Réglage graphique | Avant (FPS) | Maintenant (FPS) | Min. / max. actuels |
| ---: | --- | --- | --- | ---: | ---: | ---: |
| 1 | Debug | Interpréteur | Direct3D 11 · GPU native · sans OIT · Synchrone | 3,55 | 6,59 | 6,12 / 6,88 |
| 2 | Debug | Interpréteur | Vulkan · GPU native · OIT · Multithread | 4,31 | 6,81 | 6,60 / 6,95 |
| 3 | Debug | Dynarec | Vulkan · WPF · OIT · Multithread | 25,75 | 31,35 | 29,63 / 34,15 |
| 4 | Debug | Dynarec | Direct3D 11 · GPU native · OIT · Multithread | 34,30 | 34,61 | 31,77 / 36,69 |
| 5 | DebugOptimized | Interpréteur | Vulkan · WPF · OIT · Multithread | 35,24 | 39,55 | 36,78 / 44,36 |
| 6 | DebugOptimized | Interpréteur | Vulkan · WPF · sans OIT · Multithread | 49,87 | 38,49 | 31,52 / 43,57 |
| 7 | DebugOptimized | Dynarec | OpenGL · WPF · OIT · Synchrone | 105,52 | 45,83 | 38,60 / 53,11 |
| 8 | DebugOptimized | Dynarec | Vulkan · GPU native · sans OIT · Synchrone | 183,13 | 52,94 | 41,69 / 74,85 |
| 9 | Release | Interpréteur | Vulkan · WPF · OIT · Multithread | 41,64 | 40,30 | 35,69 / 43,78 |
| 10 | Release | Interpréteur | Direct3D 11 · GPU native · sans OIT · Multithread | 50,53 | 49,85 | 47,18 / 51,44 |
| 11 | Release | Dynarec | OpenGL · GPU native · OIT · Multithread | 80,27 | 89,81 | 81,97 / 96,98 |
| 12 | Release | Dynarec | Direct3D 11 · GPU native · sans OIT · Synchrone | 201,58 | 54,38 | 50,20 / 63,10 |

### Taxi 2 — capture seule, WPF et GPU natif en Release

Même état PAL, deux dynarecs, rendu synchrone sans OIT. 90 appels de chauffe puis 90 appels mesurés. Ordre inversé à la seconde série.

| Passe | Backend | Présentation | FPS min / moy / max | Images GPU / CPU | SHA-256 PCM |
| ---: | --- | --- | ---: | ---: | --- |
| 1 | Direct3D11 | capture | 63,65 / 74,09 / 106,54 | 0 / 90 | F0BEE057E9EAB27742586F63B282914A9336834AC56CC1F76931555F2189E0CE |
| 1 | Direct3D11 | wpf | 109,78 / 118,33 / 127,31 | 0 / 90 | F0BEE057E9EAB27742586F63B282914A9336834AC56CC1F76931555F2189E0CE |
| 1 | Direct3D11 | native | 105,33 / 110,60 / 113,61 | 90 / 0 | F0BEE057E9EAB27742586F63B282914A9336834AC56CC1F76931555F2189E0CE |
| 1 | Vulkan | capture | 98,32 / 106,10 / 113,88 | 0 / 90 | F0BEE057E9EAB27742586F63B282914A9336834AC56CC1F76931555F2189E0CE |
| 1 | Vulkan | wpf | 79,56 / 84,02 / 87,12 | 0 / 90 | F0BEE057E9EAB27742586F63B282914A9336834AC56CC1F76931555F2189E0CE |
| 1 | Vulkan | native | 116,95 / 117,56 / 118,32 | 90 / 0 | F0BEE057E9EAB27742586F63B282914A9336834AC56CC1F76931555F2189E0CE |
| 2 | Vulkan | native | 124,39 / 125,60 / 127,63 | 90 / 0 | F0BEE057E9EAB27742586F63B282914A9336834AC56CC1F76931555F2189E0CE |
| 2 | Vulkan | wpf | 108,95 / 109,02 / 109,09 | 0 / 90 | F0BEE057E9EAB27742586F63B282914A9336834AC56CC1F76931555F2189E0CE |
| 2 | Vulkan | capture | 108,78 / 110,03 / 112,21 | 0 / 90 | F0BEE057E9EAB27742586F63B282914A9336834AC56CC1F76931555F2189E0CE |
| 2 | Direct3D11 | native | 90,19 / 100,75 / 114,48 | 90 / 0 | F0BEE057E9EAB27742586F63B282914A9336834AC56CC1F76931555F2189E0CE |
| 2 | Direct3D11 | wpf | 87,98 / 99,17 / 109,90 | 0 / 90 | F0BEE057E9EAB27742586F63B282914A9336834AC56CC1F76931555F2189E0CE |
| 2 | Direct3D11 | capture | 76,27 / 101,80 / 124,28 | 0 / 90 | F0BEE057E9EAB27742586F63B282914A9336834AC56CC1F76931555F2189E0CE |

### Taxi 2 — capture seule, WPF et GPU natif en Debug

Même état PAL, deux dynarecs, rendu synchrone sans OIT. 90 appels de chauffe puis 90 appels mesurés. Ordre inversé à la seconde série.

| Passe | Backend | Présentation | FPS min / moy / max | Images GPU / CPU | SHA-256 PCM |
| ---: | --- | --- | ---: | ---: | --- |
| 1 | Direct3D11 | capture | 36,16 / 37,37 / 38,26 | 0 / 90 | F0BEE057E9EAB27742586F63B282914A9336834AC56CC1F76931555F2189E0CE |
| 1 | Direct3D11 | wpf | 33,57 / 33,89 / 34,48 | 0 / 90 | F0BEE057E9EAB27742586F63B282914A9336834AC56CC1F76931555F2189E0CE |
| 1 | Direct3D11 | native | 36,15 / 36,79 / 37,79 | 90 / 0 | F0BEE057E9EAB27742586F63B282914A9336834AC56CC1F76931555F2189E0CE |
| 1 | Vulkan | capture | 36,16 / 36,98 / 37,58 | 0 / 90 | F0BEE057E9EAB27742586F63B282914A9336834AC56CC1F76931555F2189E0CE |
| 1 | Vulkan | wpf | 28,50 / 30,68 / 33,60 | 0 / 90 | F0BEE057E9EAB27742586F63B282914A9336834AC56CC1F76931555F2189E0CE |
| 1 | Vulkan | native | 36,39 / 37,40 / 38,48 | 90 / 0 | F0BEE057E9EAB27742586F63B282914A9336834AC56CC1F76931555F2189E0CE |
| 2 | Vulkan | native | 35,37 / 36,61 / 37,29 | 90 / 0 | F0BEE057E9EAB27742586F63B282914A9336834AC56CC1F76931555F2189E0CE |
| 2 | Vulkan | wpf | 33,09 / 34,23 / 34,99 | 0 / 90 | F0BEE057E9EAB27742586F63B282914A9336834AC56CC1F76931555F2189E0CE |
| 2 | Vulkan | capture | 34,26 / 35,53 / 36,69 | 0 / 90 | F0BEE057E9EAB27742586F63B282914A9336834AC56CC1F76931555F2189E0CE |
| 2 | Direct3D11 | native | 30,84 / 33,92 / 37,56 | 90 / 0 | F0BEE057E9EAB27742586F63B282914A9336834AC56CC1F76931555F2189E0CE |
| 2 | Direct3D11 | wpf | 35,39 / 35,90 / 36,21 | 0 / 90 | F0BEE057E9EAB27742586F63B282914A9336834AC56CC1F76931555F2189E0CE |
| 2 | Direct3D11 | capture | 35,23 / 36,95 / 38,16 | 0 / 90 | F0BEE057E9EAB27742586F63B282914A9336834AC56CC1F76931555F2189E0CE |

### Taxi 2 — Direct3D 11 natif Release avant et après les changements CPU

A utilise le banc de référence `quick-Release` du relevé du dernier commit. B utilise le banc actuel `taxi2-Release`. Même état PAL, les deux dynarecs, rendu synchrone sans OIT, 90 appels de chauffe et 120 appels mesurés.

| Passe | FPS min / moy / max | SHA-256 PCM | SHA-256 capture |
| --- | ---: | --- | --- |
| quick 1 | 96,13 / 101,42 / 108,60 | 8FFB47516026C589E45D82F062243CC596C6DD78412DDFF832ABB74BFD54B890 | 7E3FD643A3B920AEB33E0EB6530CC442D066A35381A926BE112E56BA31663B18 |
| taxi2 2 | 116,09 / 120,51 / 124,08 | 8FFB47516026C589E45D82F062243CC596C6DD78412DDFF832ABB74BFD54B890 | 7E3FD643A3B920AEB33E0EB6530CC442D066A35381A926BE112E56BA31663B18 |
| taxi2 3 | 111,68 / 115,74 / 120,61 | 8FFB47516026C589E45D82F062243CC596C6DD78412DDFF832ABB74BFD54B890 | 7E3FD643A3B920AEB33E0EB6530CC442D066A35381A926BE112E56BA31663B18 |
| quick 4 | 105,45 / 110,27 / 117,71 | 8FFB47516026C589E45D82F062243CC596C6DD78412DDFF832ABB74BFD54B890 | 7E3FD643A3B920AEB33E0EB6530CC442D066A35381A926BE112E56BA31663B18 |

La référence donne 105,85 FPS en moyenne et le worktree 118,13 FPS (+11,6 %). Les deux paires progressent et les signatures PCM et image concordent. L’écart 201,58 → 54,38 FPS ne se reproduit pas en comparant ces deux binaires sur la même scène et la même fenêtre.

### Restauration groupée des chemins en baisse

Le lot restaure les accesseurs de décodage et le calcul préalable des cycles SH-4, l’accès historique aux registres généraux de l’interpréteur, et l’assemblage historique des descripteurs du pipeline Vulkan sans OIT. Les tests existants passent en Debug (70 sur 70). Ces tests couvrent les comportements SH-4 et les scénarios dynarec sélectionnés. La récupération des FPS et l’effet graphique du rétablissement Vulkan restent à mesurer après reconstruction.

## Taxi 2 — moyennes après restauration

Pour chaque build et moteur SH-4, une paire reprend la moyenne historique la plus basse puis la plus élevée. Même état de jeu à 50 Hz, ARM7 en dynarec et DSP désactivé. Mesure sur quatre fenêtres de 30 appels après 90 appels de chauffe. Captures sous `artifacts/dreamcast-catalogue/screenshots/taxi2-extremes-restauration`.

| Mode | Jeu | Backend | OIT | Présentation | Rendu | Build | SH-4 | Ancienne moyenne | FPS min / moy / max | Images GPU / CPU | Hz émulés |
| ---: | --- | --- | --- | --- | --- | --- | --- | ---: | ---: | ---: | ---: |
| 1 | Taxi 2 - Le Jeu v1.000 (2000)(Ubi Soft)(PAL)(FR)[!] | OpenGL | Oui | GPU native | Multithread | Release | dynarec | 80,27 | 80,58 / 86,74 / 96,10 | 120 / 0 | 50,000 |
| 2 | Taxi 2 - Le Jeu v1.000 (2000)(Ubi Soft)(PAL)(FR)[!] | Direct3D 11 | Non | GPU native | Synchrone | Release | dynarec | 201,58 | 107,70 / 117,83 / 125,43 | 120 / 0 | 50,000 |
| 3 | Taxi 2 - Le Jeu v1.000 (2000)(Ubi Soft)(PAL)(FR)[!] | Direct3D 11 | Non | GPU native | Synchrone | Debug | interpreter | 3,55 | 4,96 / 5,09 / 5,22 | 120 / 0 | 50,000 |
| 4 | Taxi 2 - Le Jeu v1.000 (2000)(Ubi Soft)(PAL)(FR)[!] | Vulkan | Oui | GPU native | Multithread | Debug | interpreter | 4,31 | 5,70 / 5,77 / 5,81 | 120 / 0 | 50,000 |
| 5 | Taxi 2 - Le Jeu v1.000 (2000)(Ubi Soft)(PAL)(FR)[!] | Vulkan | Oui | WPF | Multithread | Debug | dynarec | 25,75 | 34,11 / 35,82 / 36,57 | 0 / 120 | 50,000 |
| 6 | Taxi 2 - Le Jeu v1.000 (2000)(Ubi Soft)(PAL)(FR)[!] | Direct3D 11 | Oui | GPU native | Multithread | Debug | dynarec | 34,30 | 31,64 / 34,16 / 36,65 | 120 / 0 | 50,000 |
| 7 | Taxi 2 - Le Jeu v1.000 (2000)(Ubi Soft)(PAL)(FR)[!] | Vulkan | Oui | WPF | Multithread | DebugOptimized | interpreter | 35,24 | 44,91 / 49,66 / 53,20 | 0 / 120 | 50,000 |
| 8 | Taxi 2 - Le Jeu v1.000 (2000)(Ubi Soft)(PAL)(FR)[!] | Vulkan | Non | WPF | Multithread | DebugOptimized | interpreter | 49,87 | 32,97 / 37,59 / 43,90 | 0 / 120 | 50,000 |
| 9 | Taxi 2 - Le Jeu v1.000 (2000)(Ubi Soft)(PAL)(FR)[!] | OpenGL | Oui | WPF | Synchrone | DebugOptimized | dynarec | 105,52 | 80,99 / 87,73 / 96,24 | 0 / 120 | 50,000 |
| 10 | Taxi 2 - Le Jeu v1.000 (2000)(Ubi Soft)(PAL)(FR)[!] | Vulkan | Non | GPU native | Synchrone | DebugOptimized | dynarec | 183,13 | 52,88 / 65,71 / 79,20 | 120 / 0 | 50,000 |
| 11 | Taxi 2 - Le Jeu v1.000 (2000)(Ubi Soft)(PAL)(FR)[!] | Vulkan | Oui | WPF | Multithread | Release | interpreter | 41,64 | 44,94 / 50,73 / 55,28 | 0 / 120 | 50,000 |
| 12 | Taxi 2 - Le Jeu v1.000 (2000)(Ubi Soft)(PAL)(FR)[!] | Direct3D 11 | Non | GPU native | Multithread | Release | interpreter | 50,53 | 44,22 / 48,12 / 56,27 | 120 / 0 | 50,000 |

### Taxi 2 — réexécution du commit `e5f7604d4`

La moyenne historique de 201,58 FPS est dans le tableau de `e5f7604d4`. Cette cellule n’a pas le marquage PAL et le relevé d’anomalies de ce commit indique 59,945 Hz pour le savestate d’origine de Taxi 2. La comparaison ci-dessous charge la scène PAL disponible à 50 Hz dans les deux versions, avec le même banc, Direct3D 11 natif synchrone sans OIT, deux dynarecs, 90 appels de chauffe et 120 appels mesurés. Chips et SegaEmu ont été reconstruits depuis `e5f7604d4` pour A. B utilise les binaires de la restauration groupée.

| Version | Passe 1 | Passe 2 | Moyenne des deux passes |
| --- | ---: | ---: | ---: |
| `e5f7604d4` (A1, A4) | 92,48 | 97,40 | 94,94 |
| Restauration groupée (B2, B3) | 105,09 | 99,98 | 102,54 |

Les quatre passages présentent 120 images via la surface native et donnent le même SHA-256 PCM. Sur cette scène PAL, le commit du relevé historique est 8,0 % derrière la restauration groupée. Les 201,58 FPS restent à reproduire avec la scène historique.

Trois états conservés produisent 59,945 Hz avec le commit historique. Après 300 appels de chauffe, `candidate.state` ne publie aucune des 600 images attendues, `gameplay/play.state` en publie 545 à 126,10 FPS et `resume/next.state` publie les 600. Sur ce dernier, la série A/B/B/A donne 171,17 / 182,35 / 158,52 / 162,44 FPS. Les moyennes sont de 166,81 FPS pour le commit historique et 170,44 FPS pour la restauration (+2,2 %). Les deux écarts par paire sont de signes opposés. Les quatre passages ont le même SHA-256 PCM et présentent 600 images natives. Journaux et captures dans `artifacts/dreamcast-video-paths/reference-e5f7604`.

Le commit `e5f7604d4` contient la méthode de calcul et les paramètres de la campagne dans `dreamcast-fps-par-jeu.md`. Son arbre Git ne contient ni le projet du banc ni les savestates. Le banc actuel calcule la moyenne comme le total des images divisé par le total des durées des fenêtres. Avant durcissement, il comptait aussi les images CPU après un repli natif. Le protocole historique décrit uniquement les images acceptées par la surface native. Les quatre mesures à 59,945 Hz satisfont les deux définitions avec 600 images GPU et zéro image CPU chacune.

Le diff depuis `e5f7604d4` ne touche ni SegaEmu ni le chemin Direct3D 11 spécifique. Il touche le code commun PowerVR2 (TA, RTT, rendu), les protections RAM et les accès mémoire SH-4, ainsi que l’interpréteur et le dispatch x64. La gestion des pages protégées passe du mapping RAM principal à tous ses miroirs, ce qui ajoute des appels système dans le chemin de compilation et d’invalidation. Flycast protège le mapping principal par page et déprotège les miroirs lors du reset global. Cette différence est concrète, mais son coût dans la scène historique reste à isoler.

### Taxi 2 — régression à la reprise de la scène PAL en Debug

Direct3D 11 natif synchrone sans OIT, ARM7 en dynarec, état `references/taxi-2/validated/play.pal.state` à 50 Hz. La fenêtre mesure 120 appels après 90 appels de chauffe.

| SH‑4 | Référence `taxi2-Debug` (min / moy / max) | Build actuel |
| --- | ---: | --- |
| Interpréteur | 6,54 / 6,74 / 7,00 FPS | 0 image native, mesure rejetée |
| Dynarec | 35,05 / 36,64 / 38,19 FPS | 0 image native, mesure rejetée |

Sur un diagnostic de 12 appels avec les deux moteurs, le build actuel émet 12 VBlank et 10 752 échantillons stéréo (comptés en trames audio), et avance de 48 000 064 cycles. Le compteur de contextes traités par le PowerVR2 reste à sa valeur initiale, 1, et le présentateur ne reçoit aucune offre Direct3D 11. Le PC initial est `0x8C0126F0`. Il finit à `0x8C0124F2` en interpréteur et `0x8C0124F8` en dynarec. La cause reste à isoler en amont du présentateur. Les captures de la référence et les journaux sont dans `artifacts/dreamcast-video-paths`.

Avec le même exécutable de diagnostic, la référence traite un contexte PowerVR2 dès le premier VBlank et un par VBlank ensuite. Le build actuel reproduit l’absence de contexte sous Vulkan. Les cycles sont identiques à chaque VBlank. Les deux PC concordent pendant les quatre premières trames et divergent à la cinquième, donc la perte du premier contexte précède la divergence de PC échantillonnée.

Le registre normal d’interruptions Holly lu par le banc vaut `0x08` au chargement, puis `0x20` après chacun des quatre premiers appels dans les deux builds. Ce contrôle par VBlank ne permet pas de déduire l’ordre des interruptions entre deux lectures. Le PCM des douze premiers appels a la même empreinte dans les deux builds, `3C64411A79EDE4616D06D9ED7ABA5A1E6166460C75FF88430BAF4D278CA19C66`.

La trace de registre confirme que la référence écrit `TA_OL_BASE = 0x417900`, `TA_ALLOC_CTRL = 0x1100`, `TA_LIST_CONT = 0x80000000`, puis `STARTRENDER = 0xFFFFFFFF` avant son premier VBlank. Le build actuel ne trace aucune de ces écritures pendant les quatre premiers appels. Il lève trois défauts UTLB sur `0x00005BC0` avant le premier VBlank. La référence en lève un à la même adresse après avoir émis les commandes de rendu. Le lien causal entre les défauts supplémentaires et les écritures absentes reste à démontrer. Traces complètes dans `artifacts/dreamcast-video-paths/{taxi2-Debug,current-Debug}-comparison-dynarec/render-trace.log`.

Le vidage du cache Fast MMU immédiatement après chargement laisse le même défaut sur douze appels avec chacun des deux moteurs SH‑4. La trame 12 finit au même PC avec ou sans vidage pour un moteur donné. Cela exclut le seul repeuplement initial comme explication suffisante. À partir de la cinquième trame, les traces montrent également des défauts UTLB répétés autour de `0x5800`, avec des adresses différentes selon le moteur. Journaux `flush-mmu.log` dans les répertoires de comparaison du build actuel.

Une variante de diagnostic qui écarte les nouvelles gardes Fast MMU sur les lectures d’instructions et les accès de données ordinaires reproduit l’absence de `STARTRENDER` pendant les quatre premiers VBlank, en interpréteur et en dynarec. Les gardes propres aux Store Queues n’ont pas été modifiées pendant cet essai. Les sources de production ont été rétablies après compilation. Les deux traces figurent sous `artifacts/dreamcast-video-paths/mmu-protection-control`.

La variante qui reprend la gestion historique du cache Fast MMU et garde les protections d’accès actuelles rétablit `STARTRENDER` dès le premier VBlank dans les deux moteurs. En WPF elle publie quatre images sur quatre appels, avec quatre contextes traités en dynarec et deux en interpréteur. La variante conserve le format de stockage du masque de provenance mais le neutralise pour ce diagnostic. Le banc plat Direct3D 11 révèle aussi une `MissingFieldException` sur `Vortice.DXGI.AdapterDescription.VendorId` à la première offre native. Ce défaut de chargement du banc est déjà reproduit et résolu par la disposition des dépendances privées du lanceur RML, documentée en 8.4 du plan. Les sources de production du cache ont été restaurées après compilation de la variante.

La conservation des traductions synthétiques Windows CE après réutilisation de leur emplacement UTLB suffit à restaurer les commandes de rendu sans reprendre le cache historique complet. Le correctif conserve les 64 entrées matérielles et consulte les traductions retenues après la recherche UTLB, en distinguant l’ASID et en vidant ces entrées au changement de base de tables ou au flush de la MMU. Treize tests Fast MMU ciblés passent. Le projet de tests entier reste bloqué à la compilation par une référence à `RetroMediaLab.Chips.Tests.CPU.Common` dans `Upd780C1Tests.cs`. Le ciblage temporaire du fichier Dreamcast a été retiré après l’essai.

Le build corrigé présente 12 images sur 12 appels sous Direct3D 11 avec WPF dans chacun des deux moteurs SH‑4 à 50 Hz. La capture dynarec montre la scène en jeu avec la chaussée, les véhicules et le tableau de bord. Son PCM sur ces douze appels a la même empreinte que la référence dynarec. Captures dans `artifacts/dreamcast-video-paths/mmu-wince-fixed/wpf-{dynarec,interpreter}/final.png`.

Avec la disposition des dépendances du lanceur, Direct3D 11 natif accepte les 120 images mesurées après 90 appels de chauffe, sans repli CPU, dans les deux moteurs. Le PCM concorde exactement avec la référence homologue. Sur cette exécution, l’interpréteur donne **3,39 / 3,40 / 3,42 FPS** contre **6,54 / 6,74 / 7,00 FPS**. Le dynarec donne **3,32 / 3,35 / 3,40 FPS** contre **35,05 / 36,64 / 38,19 FPS**. La proximité des débits des deux moteurs justifie d’isoler le coût de présentation de celui du Fast MMU avant de l’attribuer à un seul changement. Journaux et captures dans `artifacts/dreamcast-video-paths/mmu-wince-fixed/native-{dynarec,interpreter}`.

Le contrôle alterné en dynarec donne **3,44 FPS** en capture seule, **3,46 FPS** avec la surface native et **3,46 FPS** en capture seule. Chaque mesure couvre les mêmes 30 trames après 45 appels de chauffe, produit 119 999 936 cycles mesurés et le même PCM. La perte est donc présente sans la surface RML. Le cœur et le rendu PowerVR exécuté en commun restent à départager. Relevés sous `artifacts/dreamcast-video-paths/mmu-wince-fixed/route-*`.

La détection des entrées qui se chevauchent examine désormais les buckets des quatre tailles de page au lieu des 64 slots. Les 13 tests Fast MMU ciblés passent. Le contrôle `FAST_MMU` en fin de fenêtre indique, dans les deux moteurs, que le mode de vérification des chevauchements est inactif et que la moitié basse de la table native contient zéro page. En capture seule sur 30 appels après 45 de chauffe, le dynarec donne 3,26 puis 3,50 FPS et l’interpréteur 3,50 puis 3,53 FPS. Le PCM et les cycles concordent entre les deux builds pour chaque moteur. L’ancien relevé de 3,44 à 3,46 FPS place la nouvelle mesure dynarec dans la dispersion déjà observée. Le contrôle ne démontre aucun gain attribuable aux buckets dans cette scène.

Le profil .NET du dynarec est dominé sur le fil de jeu par `Sh4X64Recompiler.MainLoop`. Il totalise environ 11,33 % des échantillons de tous les fils, contre 12,75 % pour `Program.Main`. Les autres fils attendent principalement dans le pool .NET. `LookupFast` représente 0,06 % des échantillons inclusifs du processus et `ID3D11DeviceContext.Map` 0,08 %. Le profileur .NET attribue le code x64 généré à la boucle englobante. Ces chiffres écartent un coût dominant visible dans la recherche managée ou la lecture vidéo mais ne localisent pas la faute dans le code généré. Traces et rapports sous `artifacts/dreamcast-video-paths/mmu-buckets-after`.

Le profil interpréteur attribue 5,38 % des échantillons inclusifs de tous les fils à `ReadInstruction16` et 5,31 % à `LookupFast`, pour 11,47 % sous `Sh4Interpreter.Run`. Ces valeurs se recouvrent. La recherche par taille représente 1,00 % du total en exclusif et le dictionnaire de traductions Windows CE 0,71 %. Le chemin de traduction des instructions est donc prioritaire en interpréteur. La résolution par adresse du code natif reste nécessaire pour expliquer l’écart du dynarec.

La réutilisation managée de la dernière traduction Windows CE de secours dans la même tranche de 1 Kio passe les 13 tests ciblés. Sur la même mesure en capture seule, l’interpréteur passe de 3,53 à **3,96 FPS** et le dynarec de 3,50 à **3,58 FPS**. Le PCM et les cycles concordent pour chaque moteur. Un seul passage a été réalisé par moteur sur ce changement. Le dynarec reste très en dessous de la référence et la table native basse reste vide en fin de fenêtre.

AMD uProf en échantillonnage temporel (1 ms, PID 49196) attribue 3,817 s CPU à `LookupFast`, 1,398 s à `FindEntryByPageSize`, 1,281 s à `TranslateDataFast` et 0,553 s à `LookupForDynarec`, sur 22,622 s CPU attribuées au processus. Le jeu produit les 30 images et la même empreinte PCM. Les 25 747 relevés bruts du PID comprennent 399 adresses dans le cache x64 SH‑4 et 55 dans les 499 octets de la boucle principale. Le profil .NET ne déroulait pas correctement ces transitions. Par rapport à `67d8e08da`, le code généré actuel redirige systématiquement les adresses de données hautes vers le callback. Les recherches d’instructions et les accès de données traduits restent également coûteux. Rapport et décompte brut sous `artifacts/dreamcast-video-paths/mmu-wince-recent/uprof`. [Commande de collecte AMD](https://docs.amd.com/r/en-US/57368-uProf-user-guide/9.5.5.-Examples-Windows?contentId=Sp6BAydeWluQtZKkAu0Jqg)

La voie directe P1/P2 en mode superviseur passe les 15 tests MMU du cœur actuel. En dynarec Debug, les passes A/B/B/A donnent **3,68 / 3,64 / 3,63 / 3,58 FPS** sur 30 images après 45 appels de chauffe, soit **3,63 FPS** en A et **3,64 FPS** en B à la précision du banc. Les 30 images, 119 999 936 cycles mesurés et l’empreinte PCM concordent sur les quatre passages. Cette voie directe est équivalente dans cette scène et n’explique pas l’écart historique. Les accès devant effectivement être traduits restent le prochain point à mesurer. Journaux sous `artifacts/dreamcast-video-paths/mmu-p1p2`.

Sur douze trames, le diagnostic compte **4 664 645 lectures** et **2 119 390 écritures** P0 passant par une traduction Windows CE retenue de 4 Kio, PR=3 et D=1. Le filtre de provenance excluait ces pages malgré leurs droits. Le correctif remplit la table existante pour une page entière sans mapping concurrent et la vide lors d’un changement de TTB. Les restrictions d’une entrée UTLB plus petite restent prioritaires. Les 14 tests ciblés passent, dont un scénario qui publie la page, la rend non admissible via une entrée de 1 Kio puis vérifie la purge de la table au changement de TTB.

La comparaison A/B/B/A sur Taxi 2 PAL en dynarec Debug, capture seule, donne **3,68 / 7,31 / 7,26 / 3,61 FPS**. Le correctif peuple 35 pages natives contre zéro. Chaque passage fournit 30 images, 119 999 936 cycles mesurés et la même empreinte PCM. Le débit mesuré passe d’environ **3,65 à 7,29 FPS**. Les 36,64 FPS de la référence native historique restent hors d’atteinte. Journal du diagnostic et résultats sous `artifacts/dreamcast-video-paths/mmu-p1p2`.

Le profil AMD uProf suivant, sur le même protocole, relève 0,984 s dans `LookupFast` et 0,246 s dans `FindEntryByPageSize`, contre 3,817 s et 1,398 s avant remplissage des pages de données. Le dispatch managé reste visible avec 0,513 s dans `GetCodeByVirtualAddress` et 0,278 s dans son point d’entrée natif. Le traitement FPU managé figure également parmi les fonctions les plus coûteuses. Le débit sous collecte est de 6,63 FPS et le PCM concorde. Rapport sous `artifacts/dreamcast-video-paths/mmu-p1p2/refill-uprof`.

La publication des traductions d’instructions Windows CE admissibles dans le pointeur récent permet au dispatch x64 de rejoindre directement la FPCB. La comparaison A/B/B/A isole cette publication et donne **7,03 / 9,36 / 9,40 / 7,26 FPS**, soit environ **7,15 → 9,38 FPS (+31 %)**. Les quatre passages produisent 30 images, le même PCM et 119 999 936 cycles mesurés. Les 14 tests Fast MMU ciblés passent, dont la priorité d’une entrée matérielle concurrente et l’invalidation du pointeur retenu sur changement de TTB. Journaux `instruction-*` sous `artifacts/dreamcast-video-paths/mmu-p1p2`. Ce test utilise la capture sans surface et ne rétablit pas le débit historique en présentation native.

Après publication du pointeur d’instruction, AMD uProf mesure 9,829 s CPU sur le processus. La première fonction est `CanCacheRetainedWindowsCePage` (0,638 s), devant `LookupFast` (0,371 s). Les coûts FPU comprennent `FloatingBits` (0,321 s), `AddFloatingBits` (0,306 s), `ExecuteProductOrDivision` (0,305 s) et `FiniteProductOrDivisionCauses` (0,176 s). Le premier changement vise le parcours des 64 slots de la vérification d’éligibilité, qui dispose déjà d’un index par taille de page. Profil sous `artifacts/dreamcast-video-paths/mmu-p1p2/instruction-uprof`.

La vérification de recouvrement par buckets passe les 14 tests ciblés. Les passages A/B/B/A donnent **9,42 / 9,07 / 9,65 / 9,53 FPS**. Le PCM, les 30 images publiées, les cycles et les 35 pages natives concordent. Les deux comparaisons évoluent en sens opposé et aucun gain n’est démontré sur cette scène. La recherche indexée est conservée. Journaux `overlap-*` sous `artifacts/dreamcast-video-paths/mmu-p1p2`.

La lecture unique des bits de chacun des opérandes simple précision de FADD, FSUB, FMUL et FDIV passe les 94 cas flottants ciblés. Sur Taxi 2, A/B/B/A donne **9,74 / 9,30 / 9,98 / 9,88 FPS**, avec le même PCM, les mêmes cycles et 30 images par passage. Le gain est indémontré sur ces passages. La simplification supprime la relecture des mêmes registres avant les contrôles FPSCR, qui précèdent toujours l’écriture du résultat. Journaux `fpu-operands-*` dans le même dossier.

L’accès direct borné aux bits des registres FR et XF, à disposition mémoire identique, passe séparément les 94 cas flottants du cœur actuel. En dynarec Debug, A/B/B/A donne **9,74 / 11,24 / 11,43 / 9,91 FPS**. Le débit moyen passe de **9,83 à 11,34 FPS (+15 %)** avec le même PCM, 30 images et 119 999 936 cycles mesurés à chaque passage. Journaux `fpu-registers-*` sous `artifacts/dreamcast-video-paths/mmu-p1p2`.

Le calcul des causes FPSCR de FMUL/FDIV en simple précision utilise désormais des significandes de 24 bits et des produits sur 64 bits. La double précision garde le calcul sur 128 bits. Un test différentiel sur 100 000 couples d’opérandes normaux, avec multiplication, division, les deux modes DN et des cas de dépassement vers la valeur finie maximale, concorde avec le calcul précédent. Les 94 cas flottants du cœur passent également. Sur Taxi 2, A/B/B/A donne **11,21 / 11,81 / 11,76 / 11,39 FPS**. Le débit moyen passe de **11,30 à 11,79 FPS (+4,3 %)**. Les quatre passages publient 30 images, le même PCM et 119 999 936 cycles. Journaux `fpu-significands-*` sous `artifacts/dreamcast-video-paths/mmu-p1p2`.

Le dynarec x64 regroupe de deux à quatre opérations FPU consécutives du même bloc dans un seul appel. Le nouveau test valide dans les deux moteurs une exception sur la deuxième opération, avec le résultat de la première conservé, le SPC exact et aucune progression après l’exception. Les 96 tests flottants ciblés passent. Le comparatif en capture seule A/B/B/A donne **11,77 / 11,88 / 11,85 / 11,79 FPS**, avec les mêmes 30 images publiées, le même PCM et les mêmes cycles mesurés. Les plages se recouvrent, sans gain de cadence démontré sur Taxi 2. Journaux `fpu-sequence-*` sous `artifacts/dreamcast-video-paths/mmu-p1p2`.

Le relevé cumulé Direct3D 11 natif reprend l’état PAL de Taxi 2, 90 appels de chauffe et 120 appels mesurés répartis en fenêtres de 30. Les deux moteurs présentent les 120 images via la surface native sans repli. Les captures finales sont identiques octet pour octet à celles du premier correctif de reprise pour chaque moteur. Les deux moteurs enregistrent 480 000 192 cycles pendant la mesure et le PCM concorde avec la référence homologue.

| SH‑4 en Debug | Référence `taxi2-Debug` (min / moy / max) | Reprise corrigée (moy.) | Correctifs cumulés (min / moy / max) |
|---|---:|---:|---:|
| Interpréteur | 6,54 / 6,74 / 7,00 | 3,40 | 4,09 / 4,12 / 4,19 |
| Dynarec | 35,05 / 36,64 / 38,19 | 3,35 | 12,03 / 12,20 / 12,41 |

Captures et chronométrage dans `artifacts/dreamcast-video-paths/mmu-wince-fixed/native-cumulative-{dynarec,interpreter}`.

L’interpréteur lit désormais les instructions d’une traduction Windows CE de 4 Kio admissible depuis la même entrée récente, avec contrôle d’ASID et de privilège à la lecture. Une écriture TTB ou UTLB invalide l’entrée avant la prochaine lecture. Le test vérifie les opcodes avant et après installation d’un mapping matériel de 1 Kio dans la même page. Les 14 tests Fast MMU passent. En capture seule sur Taxi 2 PAL, A/B/B/A donne **4,01 / 5,35 / 5,53 / 4,22 FPS**, soit environ **4,12 → 5,44 FPS (+32 %)**. Le PCM, les 30 images et les 119 999 936 cycles mesurés concordent. Journaux `interpreter-fetch-*` sous `artifacts/dreamcast-video-paths/mmu-p1p2`.

Les lectures et écritures interprétées en P0 consultent maintenant la table commune remplie uniquement pour les pages intégralement lisibles et inscriptibles. Le test couvre la publication sur une lecture interprétée, la réutilisation pour l’écriture et la priorité d’une entrée matérielle de 1 Kio. Les 14 tests Fast MMU passent. A/B/B/A donne **5,55 / 6,63 / 6,74 / 5,39 FPS** sur Taxi 2 PAL en capture seule. La moyenne progresse de **5,47 à 6,69 FPS (+22 %)**, avec le même PCM, 30 images et 119 999 936 cycles mesurés. Journaux `interpreter-data-*` dans le même dossier.

Avec la table commune et le dernier accès instruction, le relevé natif de 120 images donne **6,79 / 6,89 / 6,97 FPS** en interpréteur et **11,59 / 12,02 / 12,43 FPS** en dynarec. Les références étaient respectivement de 6,74 et 36,64 FPS en moyenne. Les deux moteurs présentent 120 images sans repli, aux mêmes 480 000 192 cycles et avec le PCM attendu pour leur moteur. La capture dynarec est identique au relevé cumulé précédent. La capture interpréteur diffère de deux pixels sur 938 × 664, d’une unité sur le canal rouge. Captures dans `artifacts/dreamcast-video-paths/mmu-wince-fixed/native-shared-mmu-{interpreter,dynarec}`.

### Appels FPU du dynarec x64 sur Taxi 2 PAL

Le banc Debug avec SH-4 et ARM7 en dynarec a publié 12 images sous Direct3D 11 en capture à 50 Hz. Il a exécuté 48 000 064 cycles SH-4 et compté 1 504 006 appels managés de statut FPU. Les tailles de groupe 1 à 4 apparaissent respectivement 1 215 038, 136 414, 62 867 et 89 687 fois. Aucun trap ni masque d’activation d’exception FPSCR actif. Les 2 035 215 opérations correspondent à la somme pondérée des groupes.

| Opération | Simple précision | Double précision |
| --- | ---: | ---: |
| FADD | 252 718 | 0 |
| FSUB | 356 586 | 0 |
| FMUL | 638 672 | 0 |
| FDIV | 321 403 | 0 |
| FCMP/EQ | 12 977 | 0 |
| FCMP/GT | 452 043 | 72 |
| FSQRT | 744 | 0 |

Journal brut dans `artifacts/dreamcast-video-paths/mmu-wince-fixed/fpu-counts.log`. Le débit du binaire instrumenté est exclu des comparatifs. Le relevé compte les appels sans mesurer leur coût propre.

FMUL simple est le premier candidat par fréquence. Partir du traitement exact des significandes et de ses résultats aux frontières avant de choisir les gardes du chemin natif. Préserver les causes et indicateurs FPSCR même lorsque les traps sont désactivés. Pour FCMP/GT simple, filtrer les exposants spéciaux avant d’utiliser UCOMISS sur les valeurs finies normales ou zéro signé, puis effacer uniquement les causes FPSCR et écrire SR.T. Laisser passer les dénormalisés, infinis et NaN dans le callback existant, ainsi que les modes et précisions non couverts. Conserver le PC de reprise et l’état SSA requis au point précis de l’opération. Vérifier SR.T et FPSCR pour les deux ordres des opérandes, les deux zéros, les limites normales, les dénormalisés, les infinis et les deux classes de NaN, avec les activations d’exception correspondantes.

#### FMUL natif isolé

Comparatif Debug A/B/B/A avec deux DLL Chips du même worktree, ne différant que par la sélection du chemin natif. Savestate Taxi 2 PAL, Direct3D 11 en capture, 12 appels de chauffe puis 60 images mesurées. Résultats en FPS **11,91 / 11,78 / 10,08 / 11,06**. Les quatre passages ont publié 60 images et donné les mêmes 240 000 320 cycles SH-4 et les mêmes 63 488 échantillons PCM avec empreinte identique. Ce mode du banc ne produit pas de capture finale. Les 42 tests Debug ciblant l’arithmétique flottante, FPSCR et la précision passent avec la variante.

Le chemin testé gardait le callback pour les exceptions activées et les opérandes ou résultats hors de sa plage. Il calculait le produit exact en double, l’arrondissait en simple et comparait les deux pour renseigner FPSCR. Les deux passages avec cette variante sont chacun derrière leur témoin adjacent. Cette expérience ne justifie pas de conserver l’émission spécifique. Pour une variante combinée, mesurer d’abord quelles instructions dominent les groupes mixtes et vérifier que le code émis reste plus court que l’enchaînement des gardes et callbacks. Journaux `fmul-pair-*.log` et `fmul-tests.log` sous `artifacts/dreamcast-video-paths/mmu-wince-fixed`.

### Identité de comparaison des réglages effectifs

Le banc enregistre désormais les réglages lus après restauration, dont la région, le câble, les modes SH-4, ARM7 et DSP, le backend, l’OIT, le rendu multithread et la résolution interne. Il enregistre également les indicateurs JIT des DLL chargées, les variables de configuration .NET présentes et l’empreinte du cache shader initial géré par RML lorsqu’il existe. La valeur du cache OpenGL géré par le pilote reste hors du contrôle du banc.

Le passage Debug Taxi 2 confirme région 2, PAL à 50 Hz, résolution interne de 480 lignes, D3D11 sans OIT, rendu synchrone, SH-4 et ARM7 en dynarec et DSP désactivé. En changeant uniquement la région dans le profil attendu, le banc refuse la paire avant de démarrer la mesure. Journaux `identity-effective.log` et `identity-effective-reject.log` sous `artifacts/dreamcast-video-paths/mmu-wince-fixed`.

### Compteurs de cadence et échantillons mesurés

Le PCM est désormais compté et haché sur les seuls appels chronométrés. Les bornes de FPS utilisent les fenêtres entièrement mesurées si la campagne en contient au moins une. La moyenne inclut la dernière fenêtre partielle et reste pondérée par la durée. Pour une campagne plus courte qu’une fenêtre, les trois valeurs utilisent cette seule fenêtre partielle. L’identité de comparaison distingue ce protocole des relevés précédents.

Sur Taxi 2 PAL en Debug, le diagnostic répète deux fois la lecture du framebuffer et saute la lecture sur un appel. Il rapporte **5 appels, 5 VBlank, 4 images CPU distinctes, 0 image GPU**, sur deux fenêtres de deux appels et une queue d’un appel. Le backend mal orthographié `direct3d11` est rejeté. Le mode `none` est également rejeté par le binaire standard, qui ne sait pas couper la capture vidéo. Les journaux `counter-check*.log` sont sous `artifacts/dreamcast-video-paths/mmu-wince-fixed`. L’instrumentation est retirée et le banc normal recompilé.

### Référence retenue pour Taxi 2 PAL en Debug

État jouable `artifacts/dreamcast-catalogue/references/taxi-2/validated/play.pal.state`. Direct3D 11 natif, synchrone, sans OIT, à 50 Hz. La fenêtre mesure 120 images après 90 appels de chauffe.

| Moteur SH-4 | Référence archivée, min / moy / max | Après corrections de traduction partagée, min / moy / max |
|---|---:|---:|
| Interpréteur | 6,54 / 6,74 / 7,00 | 6,79 / 6,89 / 6,97 |
| Dynarec | 35,05 / 36,64 / 38,19 | 11,59 / 12,02 / 12,43 |

Les quatre journaux confirment 120 publications natives, zéro repli CPU et la même empreinte PCM pour chaque moteur à travers les deux périodes. Les deux journaux après correction indiquent 480 000 192 cycles SH-4 mesurés. Les journaux historiques ne contiennent ni ce compteur ni le manifeste complet des DLL et des réglages. Le décalage de cadence dynarec reste un écart observé face à la référence historique. Une attribution à une modification précise exige un nouveau lot A/B/B/A avec les deux binaires caractérisés par le même protocole.

Journaux archivés dans `artifacts/dreamcast-video-paths/taxi2-Debug-comparison-{interpreter,dynarec}/cadence.log` et `artifacts/dreamcast-video-paths/mmu-wince-fixed/native-shared-mmu-{interpreter,dynarec}/cadence.log`. Les 201,58 FPS Release proviennent d’une autre fenêtre à 59,945 Hz. Les futurs comparatifs utilisent le manifeste du banc actuel et restent appariés par moteur, mode graphique et savestate.

#### Contrôle du cache et de la synchronisation du banc

Le chemin chronométré appelle directement RunFrame sans passer par le cadenceur de RML. Le relevé distingue cet appel de la synchronisation de la surface hôte et consigne VSync et FastForward du PowerVR2. Direct3D 11 et Vulkan enregistrent l’empreinte du fichier de cache applicatif avant initialisation, ou son absence. Le cache pilote OpenGL reste inconnu et le comparateur refuse de tirer une conclusion causale de cette identité. Les résultats descriptifs restent possibles.

Sur Taxi 2, le banc relève une empreinte de cache Direct3D 11 et rejette le même essai lorsqu’on présente un cache froid comme référence. Le contrôle du backend lit le type du renderer initialisé après restauration. Les journaux identity-cache-actual.log, identity-cache-reject.log et identity-backend-actual.log se trouvent dans artifacts/dreamcast-video-paths/mmu-wince-fixed.

Les DLL du banc encore présentes dans les répertoires de reprise diffèrent. Celle de taxi2-Debug a pour SHA-256 F0FC012EBBA2962938A41E4BB4275825D622A6E6ABF24B0BC837FA017856E16A. Celle de mmu-wince-fixed a pour SHA-256 1A7B9552E40CFF1B0EEC26DC2477B20365CE848060C1CB3B4638C9C0444EB580. Le journal historique ne lie pas son exécution à la DLL présente aujourd’hui. Cette référence reste descriptive et les futurs comparatifs utilisent deux binaires identifiés par le même protocole.

#### Référence Taxi 2 à 50 Hz avec le banc reconstruit

Édition française PAL, première mission, sauvegarde `taxi2-early-race-pal.state`, sans entrée. Le banc mesure dix fenêtres de 20 appels après 50 appels de chauffe, sans limiteur hôte. La fréquence émulée reste à 50 Hz pendant la mesure.

| Configuration | Historique, min. / moy. / max. | Référence actuelle, min. / moy. / max. |
| --- | ---: | ---: |
| Debug, dynarec SH‑4, Direct3D 11 WPF, sans OIT, synchrone | 29,21 / 30,71 / 31,57 | 29,38 / 31,18 / 32,60 |
| Revalidation machine complète, Debug, dynarecs SH‑4 / ARM7 / DSP AICA, Direct3D 11 WPF, sans OIT, synchrone | — | 24,78 / 27,70 / 30,90 |

Le relevé machine complète utilise le même état PAL à 50 Hz, 50 appels de chauffe et 10 fenêtres de 20 appels. Il mesure 200 VBlank, 200 images CPU et 799 999 872 cycles. Le DSP natif diffère du relevé précédent. Voir [le protocole et les journaux de revalidation](dreamcast-reference-taxi-2.md#revalidation-du-point-11-sur-la-machine-complète) et [le tableau historique par jeu](dreamcast-fps-par-jeu.md).

Le passage actuel utilise aussi le dynarec ARM7 et le DSP désactivé. Il compte 200 appels, 200 VBlank, 200 images CPU et 799 999 872 cycles SH‑4 en 6,4150573 secondes. Les valeurs historiques proviennent du [tableau par jeu](dreamcast-fps-par-jeu.md). L’écart brut est de +0,47 FPS en moyenne. La sauvegarde historique est indisponible et les résultats ne permettent pas d’isoler un changement du code.

Le journal complet se trouve dans `artifacts/emulation-cadence/session/sega/dreamcast/taxi-2/logs/reference-debug-d3d11-wpf-pal50.log`. Les futurs essais A/B/B/A partiront du même état à 50 Hz, avec les mêmes entrées et les mêmes réglages hors variable testée. Voir aussi le [relevé de préparation et de validation du banc](dreamcast-reference-taxi-2.md).

#### Point 2.2 — Appel géré de l’interpréteur SH‑4

Taxi 2, état `taxi2-early-race-pal.state` à 50 Hz, Debug interpréteur SH‑4, ARM7 dynarec, Direct3D 11 WPF synchrone. Quatre fenêtres de 12 appels après 24 appels de chauffe. A utilise les délégués après le retrait de la table inutilisée du point 2.1. B utilise les pointeurs gérés et 213 relais, dont celui du piège du firmware.

| Passage | FPS min. / moy. / max. |
| --- | ---: |
| A1 | 5,68 / 5,96 / 6,36 |
| B1 | 5,75 / 6,03 / 6,39 |
| B2 | 6,06 / 6,10 / 6,19 |
| A2 | 5,16 / 5,35 / 5,56 |

Le SHA-256 de Chips est identique entre A1 et A2, et entre B1 et B2. Le cache applicatif initial est identique dans les quatre passages. Chaque passage fournit 48 VBlank, 48 images CPU, 192 000 256 cycles SH‑4 et 41 984 trames audio. Le contenu audio et vidéo n’a pas été comparé bit à bit dans cet essai. La dispersion de A dépasse le gain de B face à A1. Les fichiers de la variante ont été restaurés et le dispatch par délégué reste en place. Journaux `sh4-dispatch-A1.log`, `sh4-dispatch-B1.log`, `sh4-dispatch-B2.log` et `sh4-dispatch-A2.log` dans `artifacts/emulation-cadence/session/sega/dreamcast/taxi-2/logs`.

#### Point 2.3 — Classification des accès mémoire SH‑4

Taxi 2 à 50 Hz, interpréteur SH‑4, dynarec ARM7, Direct3D 11 WPF synchrone. A lit la table de classification pour chaque opcode. B lit le booléen calculé à la création du descripteur. Chaque passage mesure 48 appels après 24 appels de chauffe.

| Build | A1 | B1 | B2 | A2 |
| --- | ---: | ---: | ---: | ---: |
| Debug, FPS moyens | 6,22 | 6,19 | 6,49 | 6,35 |
| DebugOptimized, FPS moyens | 43,17 | 43,61 | 41,76 | 39,68 |

Les huit passages comptent chacun 48 VBlank, 48 images CPU, 192 000 256 cycles SH‑4 et 41 984 trames audio. Les variations restent dans la dispersion de ces passages. Le test autonome valide cinq lectures avec bascules de la MMU et les transitions MT, EX et CO. Le test temporaire en pas à pas valide la lecture du slot, le PC cible et un débit de 24 cycles. Le PCM et les pixels n’ont pas été comparés bit à bit dans cette série. Les journaux `sh4-cycles-*.log`, `sh4-cycle-transitions.log` et `sh4-cycle-delay-slot.log` sont dans le même dossier que les mesures de 2.2.

Le désassemblage JIT, compilé sans tiering pour examiner MinOpts et FullOpts, confirme que `CountCycles()` passe de 387 à 339 octets en Debug et de 195 à 138 octets en DebugOptimized. La taille de `Run()` reste respectivement de 1 103 et 715 octets. Les quatre fichiers `sh4-cycles-jit-*.txt` sont dans le dossier des journaux. Le changement de 2.3 est conservé après les contrôles fonctionnels. Aucun gain de FPS reproductible n’est établi.

#### Point 2.4 — Banque de registres dans le slot de RTE

En Debug, les trois scénarios de RTE passent dans les deux moteurs SH‑4. Le slot incrémente R0 dans la banque restaurée et préserve celui du gestionnaire. Avec la MMU active, l’instruction du slot est lue en zone superviseur et charge la valeur de la page utilisateur. Avec une IRQ Holly pendante, le slot s’exécute avant l’IRQ, qui sauvegarde le PC cible de `RTE` dans SPC. Les journaux `sh4-rte-restored-bank.log`, `sh4-rte-user-data.log` et `sh4-rte-pending-interrupt.log` sont dans `artifacts/emulation-cadence/session/sega/dreamcast/taxi-2/logs`.

#### Point 2.5 — Coût de la garde FPU

Taxi 2, `taxi2-early-race-pal.state` à 50 Hz, Debug, dynarecs SH‑4 et ARM7, Direct3D 11 WPF synchrone sans OIT. Le même binaire a exécuté quatre passages. A omettait uniquement l’émission de la garde FD, B l’activait. La sonde a ensuite été retirée et le banc normal reconstruit.

| Passage | FPS min. / moy. / max. |
| --- | ---: |
| A1 | 29,98 / 31,84 / 32,45 |
| B1 | 26,78 / 31,01 / 33,23 |
| B2 | 29,89 / 31,52 / 32,36 |
| A2 | 28,90 / 30,94 / 32,41 |

Chaque passage compte 200 appels, 200 VBlank, 200 images CPU, 799 999 872 cycles SH‑4 et 176 640 trames audio. Les moyennes B se situent dans l’intervalle entre A1 et A2. Cet essai ne met pas en évidence de coût net. Les journaux `sh4-fd-measure-*.log` sont dans le dossier du jeu.

Le projet de vérification x86 compile et le test d’architecture confirme un processus x86. SegaEmu s’arrête dans `Sh4WindowsFaultHandler.InstallForEmbeddedMachine()` avant l’exécution du dynarec. Le journal est `sh4-slot-x86-rebuild.log`. Les résultats fonctionnels x64 figurent dans `sh4-illegal-delay-slot.log`, `sh4-fd-guard.log` et `sh4-slot-privilege.log`.

Le banc isolé a compilé et démarré sous le runtime .NET x86. Il a atteint l’initialisation mémoire dans Chips, qui appelle le fournisseur de flash Dreamcast avant de lancer le SH-4. Le banc doit fournir ce contrat hôte pour exécuter les deux cas de slot. Le projet temporaire a été supprimé.

#### Contrôle sous charge concurrente après les corrections Dreamcast

Taxi 2 PAL à 50 Hz, première mission, Debug, Direct3D 11 WPF synchrone sans OIT, sans limiteur hôte. Un autre jeu tournait sur le PC pendant les nouveaux passages. La suite de tests était terminée. Chaque ligne reprend sa sauvegarde, ses deux ROM, son cache applicatif initial et sa fenêtre historiques.

| SH-4 / ARM7 / DSP | Ancien min / moy / max | Actuel min / moy / max | Écart moyen brut |
| --- | ---: | ---: | ---: |
| Interpréteur / dynarec / désactivé | 5,16 / 5,35 / 5,56 | 4,73 / 4,83 / 4,93 | −9,7 % |
| Dynarec / dynarec / dynarec | 24,78 / 27,70 / 30,90 | 20,90 / 22,63 / 23,94 | −18,3 % |

Les compteurs correspondent exactement aux références respectives pour les VBlank, images, cycles SH-4 et trames audio. L’interpréteur a publié 48 images et le dynarec 200. Un seul passage par mode sous charge différente ne permet pas d’attribuer la baisse au code. Journaux sous artifacts/emulation-cadence/session/sega/dreamcast/taxi-2/logs, fichiers controle-charge-sh4-dispatch-A2.log et controle-charge-revalidation-machine-1.1.log.

#### Répétition du contrôle Taxi 2 en Debug

| Configuration SH-4 / ARM7 / DSP | Passage précédent min / moy / max | Répétition min / moy / max | Référence antérieure (moy.) |
| --- | ---: | ---: | ---: |
| Interpréteur / dynarec / désactivé | 4,73 / 4,83 / 4,93 | 5,23 / 5,33 / 5,46 | 5,35 |
| Dynarec / dynarec / dynarec | 20,90 / 22,63 / 23,94 | 25,09 / 27,20 / 27,91 | 27,70 |

Même sauvegarde, mêmes binaires, même surface WPF et mêmes fenêtres. Les empreintes PCM et les compteurs d’images, de cycles et de trames audio concordent pour chaque paire. Les journaux de répétition portent le préfixe controle-charge-reprise dans le dossier de journaux de Taxi 2. La charge externe du second passage n’a pas été mesurée.

#### Audit FPU c8c483a24 — comparaison contrôlée

Taxi 2 PAL, première mission, 50 Hz exigés ; Direct3D 11 WPF synchrone sans OIT, ARM7 dynarec, DSP désactivé. Même savestate, aucune entrée, sans limiteur hôte. Chauffe : 24 appels ; mesure : 96 appels en quatre fenêtres de 24. A reprend la FPU/SHIL/SSA de c8c483a24 en conservant les autres corrections du worktree ; B utilise les corrections FPU actuelles. Cache applicatif restauré avant chaque passage. Les empreintes et compteurs restent dans les journaux du jeu ; une divergence interdit d'attribuer l'écart à un gain à charge identique.

| Build | SH-4 | Passage | FPS min / moyen / max | Images mesurées |
| --- | --- | --- | ---: | ---: |
| Debug | interpreter | A1 | 5.34 / 5.36 / 5.39 | 96 |
| Debug | interpreter | B1 | 4.96 / 5.19 / 5.29 | 96 |
| Debug | interpreter | B2 | 5.20 / 5.31 / 5.42 | 96 |
| Debug | interpreter | A2 | 5.38 / 5.41 / 5.44 | 96 |
| Debug | dynarec | A1 | 5.11 / 5.17 / 5.19 | 96 |
| Debug | dynarec | B1 | 4.89 / 5.07 / 5.20 | 96 |
| Debug | dynarec | B2 | 5.08 / 5.18 / 5.27 | 96 |
| Debug | dynarec | A2 | 5.01 / 5.13 / 5.22 | 96 |
| DebugOptimized | interpreter | A1 | 9.64 / 10.04 / 10.22 | 96 |
| DebugOptimized | interpreter | B1 | 10.10 / 10.22 / 10.39 | 96 |
| DebugOptimized | interpreter | B2 | 9.72 / 10.14 / 10.51 | 96 |
| DebugOptimized | interpreter | A2 | 9.47 / 9.86 / 10.31 | 96 |
| DebugOptimized | dynarec | A1 | 7.64 / 7.80 / 7.96 | 96 |
| DebugOptimized | dynarec | B1 | 7.60 / 7.75 / 7.91 | 96 |
| DebugOptimized | dynarec | B2 | 7.67 / 7.78 / 7.92 | 96 |
| DebugOptimized | dynarec | A2 | 7.56 / 7.87 / 8.05 | 96 |
| Release | interpreter | A1 | 29.50 / 31.00 / 32.03 | 96 |
| Release | interpreter | B1 | 29.17 / 31.43 / 33.00 | 96 |
| Release | interpreter | B2 | 29.72 / 30.88 / 33.59 | 96 |
| Release | interpreter | A2 | 30.48 / 33.33 / 36.33 | 96 |
| Release | dynarec | A1 | 86.94 / 88.67 / 91.24 | 96 |
| Release | dynarec | B1 | 89.18 / 91.82 / 93.92 | 96 |
| Release | dynarec | B2 | 84.72 / 89.94 / 93.51 | 96 |
| Release | dynarec | A2 | 79.69 / 83.96 / 92.56 | 96 |

Moyennes pondérées par la durée des deux passages de chaque variante :

| Build | SH-4 | Avant A | Après B | Écart brut |
| --- | --- | ---: | ---: | ---: |
| Debug | interpreter | 5.39 | 5.25 | -2.58 % |
| Debug | dynarec | 5.15 | 5.13 | -0.43 % |
| DebugOptimized | interpreter | 9.95 | 10.18 | 2.3 % |
| DebugOptimized | dynarec | 7.83 | 7.76 | -0.92 % |
| Release | interpreter | 32.12 | 31.15 | -3.02 % |
| Release | dynarec | 86.25 | 90.87 | 5.36 % |

Chaque passage retrouve 96 appels, 96 VBlank, 96 images CPU, 384 000 064 cycles SH-4 et 84 480 trames audio. Les empreintes PCM et PNG concordent dans chaque groupe. Deux empreintes Chips distinctes sont présentes ; aucune autre différence d'identité n'a été relevée. Les fluctuations entre passages empêchent de conclure à un gain ou à une régression confirmés sur ce lot. Les captures sont dans artifacts/emulation-cadence/session/sega/dreamcast/taxi-2/images et les journaux dans son dossier logs. La première tentative A/A involontaire a été invalidée et n'est pas conservée comme référence de performances.

## Point 4.4 — coût du contrôle de frontière (Sonic / Chaos 0)

PAL 50 Hz, SH-4 interpréteur, ARM7 dynarec, DSP désactivé, D3D11/WPF synchrone. A : seul Sh4AddressSpace.cs revient à b895c91f6 ; B : contrôles de frontière courants. Tous les autres fichiers sont identiques. Chaque passage recharge la même sauvegarde, restaure le même cache applicatif, chauffe 120 appels et mesure 96 appels en quatre fenêtres de 24. Ces relevés servent à mesurer le coût de la correction, pas à revendiquer un gain global. La référence Skies reste à rétablir.

| Scène | Build | Passage | FPS min / moyen / max | Images | Cycles SH-4 | PCM SHA256 | PNG SHA256 |
|---|---|---|---|---:|---:|---|---|
| Sonic / Chaos 0 | Debug | A1 | 9.85 / 10.25 / 10.68 | 96 | 384000064 | CEFCDC484705B6B5502E0F3AE84591EB621792F661083451203D7D7B75DCF314 | 6BD5A93890892F72C70EFC99D34BB66E10D38B5D56542D2A2025DA723ED3CF21 |
| Sonic / Chaos 0 | Debug | B1 | 9.31 / 9.57 / 9.84 | 96 | 384000064 | CEFCDC484705B6B5502E0F3AE84591EB621792F661083451203D7D7B75DCF314 | 6BD5A93890892F72C70EFC99D34BB66E10D38B5D56542D2A2025DA723ED3CF21 |
| Sonic / Chaos 0 | Debug | B2 | 10.00 / 10.36 / 10.81 | 96 | 384000064 | CEFCDC484705B6B5502E0F3AE84591EB621792F661083451203D7D7B75DCF314 | 6BD5A93890892F72C70EFC99D34BB66E10D38B5D56542D2A2025DA723ED3CF21 |
| Sonic / Chaos 0 | Debug | A2 | 9.62 / 9.98 / 10.59 | 96 | 384000064 | CEFCDC484705B6B5502E0F3AE84591EB621792F661083451203D7D7B75DCF314 | 6BD5A93890892F72C70EFC99D34BB66E10D38B5D56542D2A2025DA723ED3CF21 |
| Sonic / Chaos 0 | DebugOptimized | A1 | 71.49 / 80.10 / 87.93 | 96 | 384000064 | CEFCDC484705B6B5502E0F3AE84591EB621792F661083451203D7D7B75DCF314 | 6BD5A93890892F72C70EFC99D34BB66E10D38B5D56542D2A2025DA723ED3CF21 |
| Sonic / Chaos 0 | DebugOptimized | B1 | 71.23 / 78.57 / 90.71 | 96 | 384000064 | CEFCDC484705B6B5502E0F3AE84591EB621792F661083451203D7D7B75DCF314 | 6BD5A93890892F72C70EFC99D34BB66E10D38B5D56542D2A2025DA723ED3CF21 |
| Sonic / Chaos 0 | DebugOptimized | B2 | 75.21 / 83.24 / 90.56 | 96 | 384000064 | CEFCDC484705B6B5502E0F3AE84591EB621792F661083451203D7D7B75DCF314 | 6BD5A93890892F72C70EFC99D34BB66E10D38B5D56542D2A2025DA723ED3CF21 |
| Sonic / Chaos 0 | DebugOptimized | A2 | 74.24 / 80.53 / 85.61 | 96 | 384000064 | CEFCDC484705B6B5502E0F3AE84591EB621792F661083451203D7D7B75DCF314 | 6BD5A93890892F72C70EFC99D34BB66E10D38B5D56542D2A2025DA723ED3CF21 |

| Build | Ancien A : min / moyen / max | Nouveau B : min / moyen / max | Écart des moyennes | Contrôle fonctionnel |
|---|---|---|---:|---|
| Debug | 9.62 / 10.12 / 10.68 | 9.31 / 9.95 / 10.81 | -1.66 % | Images, PCM, cycles concordants |
| DebugOptimized | 71.49 / 80.31 / 87.93 | 71.23 / 80.84 / 90.71 | +0.65 % | Images, PCM, cycles concordants |

## Point 4.4 — Skies / premier combat récupéré

PAL 50 Hz, SH-4 interpréteur, ARM7 dynarec, DSP désactivé, D3D11/WPF synchrone. Même état interactive-reference-stage4.state pour tous les passages ; 120 appels de chauffe puis 96 mesurés en quatre fenêtres de 24. A : seul Sh4AddressSpace.cs de b895c91f6 ; B : code courant. Cache applicatif restauré avant chaque passage. La capture de préparation confirme un combat rendu sur le pont du navire.

| Build | Passage | FPS min / moyen / max | PCM SHA256 | PNG SHA256 | Compteurs |
|---|---|---|---|---|---|
| Debug | A1 | 9.16 / 9.72 / 10.32 | FE12212059ECAAA18C81EC9C41840C6C086DF4A1EF50A2E9B5A10CB19ACBAE9D | 0B491790DE370A71A0591AD85D18078745985F7B4E4A345DC1CCD45061D1DCBD | EMULATION,appels=96,vblank=96,cycles=383999616,cpu=96,gpu=0,secondes=9.8814363,vblank/s=9.16/9.72/10.32 |
| Debug | B1 | 8.90 / 9.85 / 10.78 | FE12212059ECAAA18C81EC9C41840C6C086DF4A1EF50A2E9B5A10CB19ACBAE9D | 0B491790DE370A71A0591AD85D18078745985F7B4E4A345DC1CCD45061D1DCBD | EMULATION,appels=96,vblank=96,cycles=383999616,cpu=96,gpu=0,secondes=9.743181700000001,vblank/s=8.90/9.85/10.78 |
| Debug | B2 | 7.95 / 8.77 / 9.32 | FE12212059ECAAA18C81EC9C41840C6C086DF4A1EF50A2E9B5A10CB19ACBAE9D | 0B491790DE370A71A0591AD85D18078745985F7B4E4A345DC1CCD45061D1DCBD | EMULATION,appels=96,vblank=96,cycles=383999616,cpu=96,gpu=0,secondes=10.9433825,vblank/s=7.95/8.77/9.32 |
| Debug | A2 | 8.19 / 8.82 / 9.80 | FE12212059ECAAA18C81EC9C41840C6C086DF4A1EF50A2E9B5A10CB19ACBAE9D | 0B491790DE370A71A0591AD85D18078745985F7B4E4A345DC1CCD45061D1DCBD | EMULATION,appels=96,vblank=96,cycles=383999616,cpu=96,gpu=0,secondes=10.8883343,vblank/s=8.19/8.82/9.80 |
| DebugOptimized | A1 | 63.23 / 68.49 / 72.38 | FE12212059ECAAA18C81EC9C41840C6C086DF4A1EF50A2E9B5A10CB19ACBAE9D | 0B491790DE370A71A0591AD85D18078745985F7B4E4A345DC1CCD45061D1DCBD | EMULATION,appels=96,vblank=96,cycles=383999616,cpu=96,gpu=0,secondes=1.4016383000000001,vblank/s=63.23/68.49/72.38 |
| DebugOptimized | B1 | 60.47 / 68.61 / 73.52 | FE12212059ECAAA18C81EC9C41840C6C086DF4A1EF50A2E9B5A10CB19ACBAE9D | 0B491790DE370A71A0591AD85D18078745985F7B4E4A345DC1CCD45061D1DCBD | EMULATION,appels=96,vblank=96,cycles=383999616,cpu=96,gpu=0,secondes=1.3991415999999999,vblank/s=60.47/68.61/73.52 |
| DebugOptimized | B2 | 59.35 / 64.64 / 68.83 | FE12212059ECAAA18C81EC9C41840C6C086DF4A1EF50A2E9B5A10CB19ACBAE9D | 0B491790DE370A71A0591AD85D18078745985F7B4E4A345DC1CCD45061D1DCBD | EMULATION,appels=96,vblank=96,cycles=383999616,cpu=96,gpu=0,secondes=1.4852001,vblank/s=59.35/64.64/68.83 |
| DebugOptimized | A2 | 53.88 / 61.61 / 65.99 | FE12212059ECAAA18C81EC9C41840C6C086DF4A1EF50A2E9B5A10CB19ACBAE9D | 0B491790DE370A71A0591AD85D18078745985F7B4E4A345DC1CCD45061D1DCBD | EMULATION,appels=96,vblank=96,cycles=383999616,cpu=96,gpu=0,secondes=1.5580935,vblank/s=53.88/61.61/65.99 |

| Build | Ancien A : min / moyen / max | Nouveau B : min / moyen / max | Écart des moyennes |
|---|---|---|---:|
| Debug | 8.19 / 9.24 / 10.32 | 7.95 / 9.28 / 10.78 | 0.40 % |
| DebugOptimized | 53.88 / 64.87 / 72.38 | 59.35 / 66.57 / 73.52 | 2.61 % |

Les huit passages retrouvent le même PCM, la même capture finale et les mêmes compteurs : 96 appels, 96 VBlank, 96 images CPU et 383 999 616 cycles SH-4. Pour chaque build, seules les identités binaire et MVID de Chips varient entre A et B. Les résultats se recouvrent et la différence change selon les paires : aucun gain ou recul confirmé n'est annoncé. Les captures et les journaux sont conservés dans le dossier du jeu ; le script et les sources de comparaison temporaires ont été supprimés.

## Point 6.1 — Fusion du calcul de voix AICA

A : Channel.cs de 978556fe5 ; B : fusion courante, autres composants identiques. PAL 50 Hz, SH-4/ARM7 dynarec, DSP désactivé, Vulkan WPF synchrone. Sonic/Chaos 0 : A/B/B/A, 60 appels de chauffe puis 120 mesurés en cinq fenêtres de 24. Space Channel 5 : reprise rythmique, mêmes chauffe/fenêtres/entrées, comparaison PCM A/B sans conclusion de gain sur une seule paire. Cache applicatif restauré pour chaque passage.

| Scène | Build | Passage | FPS min / moyen / max | PCM SHA256 | PNG SHA256 | Compteurs |
|---|---|---|---|---|---|---|
| sonic-adventure | Debug | A1 | 39.86 / 43.84 / 46.64 | F18BC52E54676EAC206D8A59A9AFB47140A53A11EF86F69249074D85774204D6 | F54F27D34E114F16338F1D7426CE46B876E7DB1FD3786C2F7EE91AE26B4559A8 | EMULATION,appels=120,vblank=120,cycles=480000192,cpu=120,gpu=0,secondes=2.7369141999999993,vblank/s=39.86/43.84/46.64 |
| sonic-adventure | Debug | B1 | 41.32 / 43.36 / 45.47 | F18BC52E54676EAC206D8A59A9AFB47140A53A11EF86F69249074D85774204D6 | F54F27D34E114F16338F1D7426CE46B876E7DB1FD3786C2F7EE91AE26B4559A8 | EMULATION,appels=120,vblank=120,cycles=480000192,cpu=120,gpu=0,secondes=2.7677506999999992,vblank/s=41.32/43.36/45.47 |
| sonic-adventure | Debug | B2 | 38.94 / 42.81 / 47.68 | F18BC52E54676EAC206D8A59A9AFB47140A53A11EF86F69249074D85774204D6 | F54F27D34E114F16338F1D7426CE46B876E7DB1FD3786C2F7EE91AE26B4559A8 | EMULATION,appels=120,vblank=120,cycles=480000192,cpu=120,gpu=0,secondes=2.8033912999999995,vblank/s=38.94/42.81/47.68 |
| sonic-adventure | Debug | A2 | 41.48 / 44.81 / 47.45 | F18BC52E54676EAC206D8A59A9AFB47140A53A11EF86F69249074D85774204D6 | F54F27D34E114F16338F1D7426CE46B876E7DB1FD3786C2F7EE91AE26B4559A8 | EMULATION,appels=120,vblank=120,cycles=480000192,cpu=120,gpu=0,secondes=2.677849599999999,vblank/s=41.48/44.81/47.45 |
| sonic-adventure | DebugOptimized | A1 | 53.91 / 63.71 / 69.20 | F18BC52E54676EAC206D8A59A9AFB47140A53A11EF86F69249074D85774204D6 | F54F27D34E114F16338F1D7426CE46B876E7DB1FD3786C2F7EE91AE26B4559A8 | EMULATION,appels=120,vblank=120,cycles=480000192,cpu=120,gpu=0,secondes=1.8835039999999994,vblank/s=53.91/63.71/69.20 |
| sonic-adventure | DebugOptimized | B1 | 54.46 / 65.52 / 74.40 | F18BC52E54676EAC206D8A59A9AFB47140A53A11EF86F69249074D85774204D6 | F54F27D34E114F16338F1D7426CE46B876E7DB1FD3786C2F7EE91AE26B4559A8 | EMULATION,appels=120,vblank=120,cycles=480000192,cpu=120,gpu=0,secondes=1.8315023999999995,vblank/s=54.46/65.52/74.40 |
| sonic-adventure | DebugOptimized | B2 | 52.80 / 64.10 / 71.98 | F18BC52E54676EAC206D8A59A9AFB47140A53A11EF86F69249074D85774204D6 | F54F27D34E114F16338F1D7426CE46B876E7DB1FD3786C2F7EE91AE26B4559A8 | EMULATION,appels=120,vblank=120,cycles=480000192,cpu=120,gpu=0,secondes=1.8720198999999995,vblank/s=52.80/64.10/71.98 |
| sonic-adventure | DebugOptimized | A2 | 56.46 / 60.66 / 66.89 | F18BC52E54676EAC206D8A59A9AFB47140A53A11EF86F69249074D85774204D6 | F54F27D34E114F16338F1D7426CE46B876E7DB1FD3786C2F7EE91AE26B4559A8 | EMULATION,appels=120,vblank=120,cycles=480000192,cpu=120,gpu=0,secondes=1.9782248999999998,vblank/s=56.46/60.66/66.89 |
| space-channel-5 | Debug | Apcm | 44.77 / 47.90 / 52.96 | 9384D63106AFE2FA2390D7B9A7C5426B388A53DE1DADF5B3F4FA0AF1333658BB | 95E72792513182C72645963F8EFC7B22CC711E58FFD34D4C6D525DBF6A9A5474 | EMULATION,appels=120,vblank=120,cycles=480000192,cpu=120,gpu=0,secondes=2.5051106,vblank/s=44.77/47.90/52.96 |
| space-channel-5 | Debug | Bpcm | 45.38 / 50.07 / 53.76 | 9384D63106AFE2FA2390D7B9A7C5426B388A53DE1DADF5B3F4FA0AF1333658BB | 95E72792513182C72645963F8EFC7B22CC711E58FFD34D4C6D525DBF6A9A5474 | EMULATION,appels=120,vblank=120,cycles=480000192,cpu=120,gpu=0,secondes=2.3966519,vblank/s=45.38/50.07/53.76 |
| space-channel-5 | DebugOptimized | Apcm | 59.90 / 74.86 / 98.62 | 9384D63106AFE2FA2390D7B9A7C5426B388A53DE1DADF5B3F4FA0AF1333658BB | 95E72792513182C72645963F8EFC7B22CC711E58FFD34D4C6D525DBF6A9A5474 | EMULATION,appels=120,vblank=120,cycles=480000192,cpu=120,gpu=0,secondes=1.6030351,vblank/s=59.90/74.86/98.62 |
| space-channel-5 | DebugOptimized | Bpcm | 57.95 / 76.09 / 120.40 | 9384D63106AFE2FA2390D7B9A7C5426B388A53DE1DADF5B3F4FA0AF1333658BB | 95E72792513182C72645963F8EFC7B22CC711E58FFD34D4C6D525DBF6A9A5474 | EMULATION,appels=120,vblank=120,cycles=480000192,cpu=120,gpu=0,secondes=1.5770327000000002,vblank/s=57.95/76.09/120.40 |

| Scène | Build | Ancien A : min / moyen / max | Nouveau B : min / moyen / max | Écart brut |
|---|---|---|---|---:|
| sonic-adventure | Debug | 39.86 / 44.32 / 47.45 | 38.94 / 43.08 / 47.68 | -2.81 % |
| sonic-adventure | DebugOptimized | 53.91 / 62.15 / 69.20 | 52.80 / 64.80 / 74.40 | 4.27 % |
| space-channel-5 | Debug | 44.77 / 47.90 / 52.96 | 45.38 / 50.07 / 53.76 | 4.53 % |
| space-channel-5 | DebugOptimized | 59.90 / 74.86 / 98.62 | 57.95 / 76.09 / 120.40 | 1.65 % |

Les identités ne diffèrent, dans chaque groupe, que pour le binaire/MVID Chips. Les images, le PCM et les compteurs concordent avant/après pour les deux scènes et les deux builds. Les variations restent dans la dispersion déjà observée ; aucune amélioration globale chiffrée n'est revendiquée. Le contrôle Space Channel 5 porte sur la continuité PCM et non sur la démonstration d'un gain avec une seule paire.
### Répétition dans l'ordre inverse B/A/A/B

Même protocole, même sauvegarde et mêmes empreintes des DLL courantes avant réutilisation.

| Scène | Build | Passage | FPS min / moyen / max | PCM SHA256 | PNG SHA256 | Compteurs |
|---|---|---|---|---|---|---|
| sonic-adventure | Debug | B3 | 43.41 / 44.73 / 46.12 | F18BC52E54676EAC206D8A59A9AFB47140A53A11EF86F69249074D85774204D6 | F54F27D34E114F16338F1D7426CE46B876E7DB1FD3786C2F7EE91AE26B4559A8 | EMULATION,appels=120,vblank=120,cycles=480000192,cpu=120,gpu=0,secondes=2.683028399999999,vblank/s=43.41/44.73/46.12 |
| sonic-adventure | Debug | A3 | 41.89 / 43.30 / 46.22 | F18BC52E54676EAC206D8A59A9AFB47140A53A11EF86F69249074D85774204D6 | F54F27D34E114F16338F1D7426CE46B876E7DB1FD3786C2F7EE91AE26B4559A8 | EMULATION,appels=120,vblank=120,cycles=480000192,cpu=120,gpu=0,secondes=2.7713986999999993,vblank/s=41.89/43.30/46.22 |
| sonic-adventure | Debug | A4 | 42.06 / 43.47 / 44.52 | F18BC52E54676EAC206D8A59A9AFB47140A53A11EF86F69249074D85774204D6 | F54F27D34E114F16338F1D7426CE46B876E7DB1FD3786C2F7EE91AE26B4559A8 | EMULATION,appels=120,vblank=120,cycles=480000192,cpu=120,gpu=0,secondes=2.760485599999999,vblank/s=42.06/43.47/44.52 |
| sonic-adventure | Debug | B4 | 41.75 / 43.47 / 45.63 | F18BC52E54676EAC206D8A59A9AFB47140A53A11EF86F69249074D85774204D6 | F54F27D34E114F16338F1D7426CE46B876E7DB1FD3786C2F7EE91AE26B4559A8 | EMULATION,appels=120,vblank=120,cycles=480000192,cpu=120,gpu=0,secondes=2.760689899999999,vblank/s=41.75/43.47/45.63 |
| sonic-adventure | DebugOptimized | B3 | 59.91 / 64.83 / 69.46 | F18BC52E54676EAC206D8A59A9AFB47140A53A11EF86F69249074D85774204D6 | F54F27D34E114F16338F1D7426CE46B876E7DB1FD3786C2F7EE91AE26B4559A8 | EMULATION,appels=120,vblank=120,cycles=480000192,cpu=120,gpu=0,secondes=1.8511034999999996,vblank/s=59.91/64.83/69.46 |
| sonic-adventure | DebugOptimized | A3 | 59.97 / 63.38 / 69.00 | F18BC52E54676EAC206D8A59A9AFB47140A53A11EF86F69249074D85774204D6 | F54F27D34E114F16338F1D7426CE46B876E7DB1FD3786C2F7EE91AE26B4559A8 | EMULATION,appels=120,vblank=120,cycles=480000192,cpu=120,gpu=0,secondes=1.8933624999999996,vblank/s=59.97/63.38/69.00 |
| sonic-adventure | DebugOptimized | A4 | 55.15 / 64.10 / 70.81 | F18BC52E54676EAC206D8A59A9AFB47140A53A11EF86F69249074D85774204D6 | F54F27D34E114F16338F1D7426CE46B876E7DB1FD3786C2F7EE91AE26B4559A8 | EMULATION,appels=120,vblank=120,cycles=480000192,cpu=120,gpu=0,secondes=1.8719314999999996,vblank/s=55.15/64.10/70.81 |
| sonic-adventure | DebugOptimized | B4 | 53.89 / 61.55 / 73.77 | F18BC52E54676EAC206D8A59A9AFB47140A53A11EF86F69249074D85774204D6 | F54F27D34E114F16338F1D7426CE46B876E7DB1FD3786C2F7EE91AE26B4559A8 | EMULATION,appels=120,vblank=120,cycles=480000192,cpu=120,gpu=0,secondes=1.9497474999999995,vblank/s=53.89/61.55/73.77 |

### Sonic : huit passages par build regroupés

| Build | Ancien A : min / moyen / max | Nouveau B : min / moyen / max | Écart pondéré |
|---|---|---|---:|
| Debug | 39.86 / 43.85 / 47.45 | 38.94 / 43.58 / 47.68 | -0.62 % |
| DebugOptimized | 53.91 / 62.93 / 70.81 | 52.80 / 63.96 / 74.40 | 1.63 % |

Chaque build contient exactement deux binaires Chips et aucune autre différence d'identité ; les seize passages Sonic gardent les mêmes PCM/images/cycles. Le signe varie selon les paires et l'ordre des lots : ni gain global ni régression reproductible ne sont établis. La fusion prescrite est conservée pour supprimer l'appel et les sorties intermédiaires, sans lui attribuer un gain FPS non démontré. Les deux comparaisons PCM Space Channel 5 restent exactes. Scripts, sources et binaires temporaires supprimés ; DLL courantes reconstruites et caches restaurés.

## Point 6.3 — DSP interprété et natif, Space Channel 5

Même scène rhythm-pal-12840.state, PAL 50 Hz, Debug, SH-4/ARM7 dynarec, Vulkan WPF synchrone sans OIT, 60 appels de chauffe puis 120 mesurés. Ce contrôle compare deux moteurs DSP du code corrigé, et non les performances avant/après correction.

| DSP | FPS min / moyen / max | Images / VBlank / cycles SH-4 | Trames audio |
|---|---|---|---:|
| Interpréteur | 37,25 / 38,22 / 39,49 | 120 / 120 / 480 000 192 | 105 984 |
| Dynarec | 46,60 / 48,78 / 50,42 | 120 / 120 / 480 000 192 | 105 984 |

PCM : aucune différence parmi 211 968 échantillons 16 bits. Empreinte 8D1F1C74889E5D10C2A36852732BCF6030B7D662AD69CDF45984996EA963878A. Image finale identique : 95E72792513182C72645963F8EFC7B22CC711E58FFD34D4C6D525DBF6A9A5474. Journaux et captures dans artifacts/emulation-cadence/session/sega/dreamcast/space-channel-5 (logs/plan-6.3-interpreter.log et logs/plan-6.3-dynarec.log). Les deux fichiers PCM temporaires sont supprimés après comparaison ; les captures et sauvegardes de référence sont conservées.

## Point 7.1 — Identité des descripteurs Vulkan

Chaos 0 PAL 50 Hz, DebugOptimized, SH-4/ARM7 dynarec, DSP désactivé, WPF synchrone. A : trois fichiers Vulkan du commit 32dbd056c ; B : clé de valeurs 16.2. 60 appels de chauffe et 120 mesurés. Contrôle fonctionnel court, sans conclusion de gain.

| Backend | Variante | FPS min / moyen / max | PCM | PNG |
|---|---|---|---|---|
| Vulkan | A | 59.65 / 66.88 / 73.92 | F18BC52E54676EAC206D8A59A9AFB47140A53A11EF86F69249074D85774204D6 | F54F27D34E114F16338F1D7426CE46B876E7DB1FD3786C2F7EE91AE26B4559A8 |
| Vulkan | B | 58.76 / 67.21 / 73.99 | F18BC52E54676EAC206D8A59A9AFB47140A53A11EF86F69249074D85774204D6 | F54F27D34E114F16338F1D7426CE46B876E7DB1FD3786C2F7EE91AE26B4559A8 |
| VulkanOit | A | 63.94 / 69.55 / 75.71 | F18BC52E54676EAC206D8A59A9AFB47140A53A11EF86F69249074D85774204D6 | 7C1116917C869C04727169C7C1784E3768E501F9A7C41CCBE312D2F6454C7C2A |
| VulkanOit | B | 59.31 / 68.79 / 80.72 | F18BC52E54676EAC206D8A59A9AFB47140A53A11EF86F69249074D85774204D6 | 7C1116917C869C04727169C7C1784E3768E501F9A7C41CCBE312D2F6454C7C2A |

## Point 7.3 — Qualification et coût RTT sur Skies

Debug, dynarec SH-4/ARM7, DSP désactivé, Direct3D 11 WPF synchrone sans OIT, état interactive-reference-stage4.state PAL 50 Hz, entrées recover-dialogues-long.json. 60 appels de chauffe, 120 mesurés. Les compteurs et durées RTT couvrent tout le passage, chauffe comprise ; les FPS portent sur la fenêtre mesurée.

| Passage | FPS min / moyen / max | Requêtes / copies / pixels RTT | CopyResource ms | Map ms | Conversion ms |
|---|---|---|---:|---:|---:|

## Point 7.3 — Qualification et coût RTT sur Skies

Debug, dynarec SH-4/ARM7, DSP désactivé, Direct3D 11 WPF synchrone sans OIT, état interactive-reference-stage4.state PAL 50 Hz, entrées recover-dialogues-long.json. 60 appels de chauffe, 120 mesurés. Les compteurs et durées RTT couvrent tout le passage, chauffe comprise ; les FPS portent sur la fenêtre mesurée.

| Passage | FPS min / moyen / max | Requêtes / copies / pixels RTT | CopyResource ms | Map ms | Conversion ms |
|---|---|---|---:|---:|---:|
| qualification | 41.14 / 50.14 / 59.57 | 0 / 0 / 0 | 0.000 | 0.000 | 0.000 |

## Point 7.3 — Qualification et coût RTT sur Shenmue

Debug, dynarec SH-4/ARM7, DSP désactivé, Direct3D 11 WPF synchrone sans OIT, état play-pal.state PAL 50 Hz, entrée Start au 30e appel. 60 appels de chauffe, 120 mesurés. Les compteurs et durées RTT couvrent tout le passage, chauffe comprise ; les FPS portent sur la fenêtre mesurée.

| Passage | FPS min / moyen / max | Requêtes / copies / pixels RTT | CopyResource ms | Map ms | Conversion ms |
|---|---|---|---:|---:|---:|
| qualification | 45.10 / 45.76 / 46.85 | 0 / 0 / 0 | 0.000 | 0.000 | 0.000 |

## Point 7.3 — Qualification et coût RTT sur Shenmue

Debug, dynarec SH-4/ARM7, DSP désactivé, Direct3D 11 WPF synchrone sans OIT, état play-pal.state PAL 50 Hz, entrée Y au 30e appel. 60 appels de chauffe, 120 mesurés. Les compteurs et durées RTT couvrent tout le passage, chauffe comprise ; les FPS portent sur la fenêtre mesurée.

| Passage | FPS min / moyen / max | Requêtes / copies / pixels RTT | CopyResource ms | Map ms | Conversion ms |
|---|---|---|---:|---:|---:|
| qualification | 38.68 / 44.98 / 47.58 | 0 / 0 / 0 | 0.000 | 0.000 | 0.000 |

## Point 7.3 — Qualification et coût RTT sur Shenmue

Debug, dynarec SH-4/ARM7, DSP désactivé, Direct3D 11 WPF synchrone sans OIT, état play-pal.state PAL 50 Hz, entrée Y au 30e appel. 60 appels de chauffe, 120 mesurés. Les compteurs et durées RTT couvrent tout le passage, chauffe comprise ; les FPS portent sur la fenêtre mesurée.

| Passage | FPS min / moyen / max | Requêtes / copies / pixels RTT | CopyResource ms | Map ms | Conversion ms |
|---|---|---|---:|---:|---:|
| qualification | 42.72 / 44.70 / 48.22 | 0 / 0 / 0 | 0.000 | 0.000 | 0.000 |

## Point 7.3 — Qualification longue RTT sur Skies

DebugOptimized, dynarec SH-4/ARM7, DSP désactivé, Direct3D 11 WPF synchrone sans OIT, état interactive-reference-stage4.state PAL 50 Hz, entrées recover-dialogues-long.json. 60 appels de chauffe, 8 928 appels mesurés sur une exécution de 9 000. Les compteurs et durées RTT couvrent tout le passage, chauffe comprise ; les FPS portent sur la fenêtre mesurée.

| Passage | FPS min / moyen / max | Requêtes / copies / pixels RTT | CopyResource ms | Map ms | Conversion ms |
|---|---|---|---:|---:|---:|
| qualification | 55.40 / 129.43 / 211.09 | 0 / 0 / 0 | 0.000 | 0.000 | 0.000 |

## Point 7.3 — Préparation Grandia II et comptage RTT

DebugOptimized, dynarec SH-4/ARM7, DSP désactivé, Direct3D 11 WPF synchrone sans OIT, état new-game-confirmed.state PAL 50 Hz, aucune entrée. 3 600 appels de préparation, aucune fenêtre de FPS mesurée. Les compteurs et durées RTT couvrent tout le passage.

| Passage | FPS min / moyen / max | Requêtes / copies / pixels RTT | CopyResource ms | Map ms | Conversion ms |
|---|---|---|---:|---:|---:|
| qualification | préparation / préparation / préparation | 0 / 0 / 0 | 0.000 | 0.000 | 0.000 |

## Point 7.3 — Préparation Grandia II et comptage RTT

DebugOptimized, dynarec SH-4/ARM7, DSP désactivé, Direct3D 11 WPF synchrone sans OIT, état after-movie-pal.state PAL 50 Hz, aucune entrée. 7 200 appels de préparation, aucune fenêtre de FPS mesurée. Les compteurs et durées RTT couvrent tout le passage.

| Passage | FPS min / moyen / max | Requêtes / copies / pixels RTT | CopyResource ms | Map ms | Conversion ms |
|---|---|---|---:|---:|---:|
| qualification | préparation / préparation / préparation | 0 / 0 / 0 | 0.000 | 0.000 | 0.000 |

## Point 7.3 — Préparation Grandia II et comptage RTT

DebugOptimized, dynarec SH-4/ARM7, DSP désactivé, Direct3D 11 WPF synchrone sans OIT, état field-pal.state PAL 50 Hz, A tous les 30 appels. 1 800 appels de préparation, aucune fenêtre de FPS mesurée. Les compteurs et durées RTT couvrent tout le passage.

| Passage | FPS min / moyen / max | Requêtes / copies / pixels RTT | CopyResource ms | Map ms | Conversion ms |
|---|---|---|---:|---:|---:|
| qualification | préparation / préparation / préparation | 0 / 0 / 0 | 0.000 | 0.000 | 0.000 |

## Point 7.3 — Cutlass Fury — qualification et coût RTT

Debug, dynarec SH-4/ARM7, DSP désactivé, Direct3D 11 WPF synchrone sans OIT, état rtt-smove-queued.state PAL 50 Hz, garde Aika aux appels 100 et 130 pour déclencher Cutlass Fury. 60 appels de chauffe, 528 appels mesurés sur 600. Les compteurs et durées RTT couvrent tout le passage, chauffe comprise ; les FPS portent sur la fenêtre mesurée.

| Passage | FPS min / moyen / max | Requêtes / copies / pixels RTT | CopyResource ms | Map ms | Conversion ms |
|---|---|---|---:|---:|---:|
| qualification | 41.60 / 52.78 / 60.98 | 0 / 0 / 0 | 0.000 | 0.000 | 0.000 |

## Point 7.3 — Cutlass Fury — qualification et coût RTT

Debug, dynarec SH-4/ARM7, DSP désactivé, Direct3D 11 WPF synchrone sans OIT, état rtt-smove-queued.state PAL 50 Hz, garde Aika aux appels 100 et 130 pour déclencher Cutlass Fury. 60 appels de chauffe, 1 440 appels mesurés sur 1 500. Les compteurs et durées RTT couvrent tout le passage, chauffe comprise ; les FPS portent sur la fenêtre mesurée.

| Passage | FPS min / moyen / max | Requêtes / copies / pixels RTT | CopyResource ms | Map ms | Conversion ms |
|---|---|---|---:|---:|---:|
| qualification | 40.09 / 53.34 / 74.03 | 0 / 0 / 0 | 0.000 | 0.000 | 0.000 |

## Point 7.3 — Préparation Grandia II et comptage RTT

DebugOptimized, dynarec SH-4/ARM7, DSP désactivé, Direct3D 11 WPF synchrone sans OIT, état battle-candidate.state PAL 50 Hz, A tous les 30 appels. 6 000 appels de préparation, aucune fenêtre de FPS mesurée. Les compteurs et durées RTT couvrent tout le passage.

| Passage | FPS min / moyen / max | Requêtes / copies / pixels RTT | CopyResource ms | Map ms | Conversion ms |
|---|---|---|---:|---:|---:|
| qualification | préparation / préparation / préparation | 0 / 0 / 0 | 0.000 | 0.000 | 0.000 |

## Point 7.3 — Cutlass Fury — qualification et coût RTT

DebugOptimized, dynarec SH-4/ARM7, DSP désactivé, Direct3D 11 WPF synchrone sans OIT, état cutlass-fury-after.state PAL 50 Hz, A tous les 30 appels avant 5 500 puis Start à 5 700. 6 000 appels de préparation, aucune fenêtre de FPS mesurée. Les compteurs et durées RTT couvrent tout le passage.

| Passage | FPS min / moyen / max | Requêtes / copies / pixels RTT | CopyResource ms | Map ms | Conversion ms |
|---|---|---|---:|---:|---:|

## Point 7.3 — Cutlass Fury — qualification et coût RTT

Debug, dynarec SH-4/ARM7, DSP désactivé, Direct3D 11 WPF synchrone sans OIT, état field-menu-candidate.state PAL 50 Hz, Y au 100e appel depuis le terrain. 60 appels de chauffe, 528 appels mesurés sur 600. Les compteurs et durées RTT couvrent tout le passage, chauffe comprise ; les FPS portent sur la fenêtre mesurée.

| Passage | FPS min / moyen / max | Requêtes / copies / pixels RTT | CopyResource ms | Map ms | Conversion ms |
|---|---|---|---:|---:|---:|
| qualification | 37.33 / 55.21 / 66.01 | 0 / 0 / 0 | 0.000 | 0.000 | 0.000 |

## Point 7.3 — Cutlass Fury — qualification et coût RTT

Debug, dynarec SH-4/ARM7, DSP désactivé, Direct3D 11 WPF synchrone sans OIT, état field-menu-candidate.state PAL 50 Hz, X au 100e appel depuis le terrain. 60 appels de chauffe, 528 appels mesurés sur 600. Les compteurs et durées RTT couvrent tout le passage, chauffe comprise ; les FPS portent sur la fenêtre mesurée.

| Passage | FPS min / moyen / max | Requêtes / copies / pixels RTT | CopyResource ms | Map ms | Conversion ms |
|---|---|---|---:|---:|---:|
| qualification | 38.72 / 57.85 / 72.45 | 0 / 0 / 0 | 0.000 | 0.000 | 0.000 |

## Point 7.3 — Attaque de groupe Aika, qualification RTT

DebugOptimized, dynarec SH-4/ARM7, DSP désactivé, Direct3D 11 WPF synchrone sans OIT, état battle-smove-ready.state PAL 50 Hz, garde Vyse puis attaque spéciale Aika. 2 000 appels de préparation, aucune fenêtre de FPS mesurée. Les compteurs et durées RTT couvrent tout le passage, chauffe comprise ; les FPS portent sur la fenêtre mesurée.

| Passage | FPS min / moyen / max | Requêtes / copies / pixels RTT | CopyResource ms | Map ms | Conversion ms |
|---|---|---|---:|---:|---:|
| qualification | préparation / préparation / préparation | 0 / 0 / 0 | 0.000 | 0.000 | 0.000 |

## Point 7.3 — Qualification et coût RTT sur la carte du monde Skies

Debug, dynarec SH-4/ARM7, DSP désactivé, Direct3D 11 WPF synchrone sans OIT, état worldmap-ready.state PAL 50 Hz, sans entrée et VMU A1 activée. 60 appels de chauffe, 528 mesurés. Les compteurs et durées RTT couvrent tout le passage, chauffe comprise ; les FPS portent sur la fenêtre mesurée.

| Passage | FPS min / moyen / max | Requêtes / copies / pixels RTT | CopyResource ms | Map ms | Conversion ms |
|---|---|---|---:|---:|---:|
| qualification | 33.97 / 37.58 / 40.99 | 0 / 0 / 0 | 0.000 | 0.000 | 0.000 |

## Point 7.3 — Qualification et coût RTT sur la carte du monde Skies

Debug, dynarec SH-4/ARM7, DSP désactivé, Direct3D 11 WPF synchrone sans OIT, état worldmap-candidate.state PAL 50 Hz, confirmation A au 100e appel et VMU A1 activée. 60 appels de chauffe, 1 128 mesurés, comprenant le chargement puis la carte du monde. Les compteurs et durées RTT couvrent tout le passage, chauffe comprise ; les FPS portent sur la fenêtre mesurée.

| Passage | FPS min / moyen / max | Requêtes / copies / pixels RTT | CopyResource ms | Map ms | Conversion ms |
|---|---|---|---:|---:|---:|
| qualification | 33.00 / 50.97 / 119.21 | 0 / 0 / 0 | 0.000 | 0.000 | 0.000 |

## Point 7.3 — Qualification et coût RTT sur la carte du monde Skies

Debug, dynarec SH-4/ARM7, DSP désactivé, Direct3D 11 WPF synchrone sans OIT, état worldmap-ready.state PAL 50 Hz, avance au 100e appel puis A au 200e et VMU A1 activée. 60 appels de chauffe, 1 128 mesurés, comprenant le chargement puis la carte du monde. Les compteurs et durées RTT couvrent tout le passage, chauffe comprise ; les FPS portent sur la fenêtre mesurée.

| Passage | FPS min / moyen / max | Requêtes / copies / pixels RTT | CopyResource ms | Map ms | Conversion ms |
|---|---|---|---:|---:|---:|
| qualification | 35.84 / 39.08 / 42.73 | 0 / 0 / 0 | 0.000 | 0.000 | 0.000 |

## Point 7.3 — Qualification et coût RTT sur la carte du monde Skies

Debug, dynarec SH-4/ARM7, DSP désactivé, Direct3D 11 WPF synchrone sans OIT, état worldmap-ready.state PAL 50 Hz, manche avant aux appels 100–459 et A tous les 60 appels depuis le 200e et VMU A1 activée. 60 appels de chauffe, 1 128 mesurés, comprenant le chargement puis la carte du monde. Les compteurs et durées RTT couvrent tout le passage, chauffe comprise ; les FPS portent sur la fenêtre mesurée.

| Passage | FPS min / moyen / max | Requêtes / copies / pixels RTT | CopyResource ms | Map ms | Conversion ms |
|---|---|---|---:|---:|---:|
| qualification | 28.11 / 35.50 / 57.28 | 0 / 0 / 0 | 0.000 | 0.000 | 0.000 |

## Point 7.3 — Qualification et coût RTT sur la carte du monde Skies

Debug, dynarec SH-4/ARM7, DSP désactivé, Direct3D 11 WPF synchrone sans OIT, état worldmap-candidate.state PAL 50 Hz, confirmation A au 100e appel et VMU A1 activée. 60 appels de chauffe, 1 128 mesurés, comprenant le chargement puis la carte du monde. Les compteurs et durées RTT couvrent tout le passage, chauffe comprise ; les FPS portent sur la fenêtre mesurée.

| Passage | FPS min / moyen / max | Requêtes / copies / pixels RTT | CopyResource ms | Map ms | Conversion ms |
|---|---|---|---:|---:|---:|
| qualification | 65.22 / 105.41 / 168.37 | 0 / 0 / 0 | 0.000 | 0.000 | 0.000 |

## Point 7.3 — Qualification et coût RTT sur la carte du monde Skies

Debug, dynarec SH-4/ARM7, DSP désactivé, Direct3D 11 WPF synchrone sans OIT, état load-menu.state PAL 50 Hz, sans entrée et VMU A1 activée. Qualification de cinématique : 9 000 appels dont 8 928 mesurés après 60 appels de chauffe. Aucun comparatif du writer sans RTT non nul. Les compteurs et durées RTT couvrent tout le passage, chauffe comprise ; les FPS portent sur la fenêtre mesurée.

| Passage | FPS min / moyen / max | Requêtes / copies / pixels RTT | CopyResource ms | Map ms | Conversion ms |
|---|---|---|---:|---:|---:|
| qualification | 83.65 / 183.54 / 295.64 | 1 / 1 / 327680 | 0.001 | 3.127 | 9.614 |

## Point 7.3 — Comparatif court du writer RTT — Skies

Debug, dynarec SH-4/ARM7, DSP désactivé, Direct3D 11 WPF synchrone sans OIT, état intro-pre-rtt.state PAL 50 Hz, sans entrée et VMU A1 activée. 60 appels de chauffe, 528 mesurés. Les compteurs et durées RTT couvrent tout le passage, chauffe comprise ; les FPS portent sur la fenêtre mesurée.

| Passage | FPS min / moyen / max | Requêtes / copies / pixels RTT | CopyResource ms | Map ms | Conversion ms |
|---|---|---|---:|---:|---:|
| qualification | 26.21 / 35.44 / 46.49 | 2 / 2 / 655360 | 0.002 | 6.135 | 21.617 |
| 1-A | 26.04 / 34.65 / 45.41 | 2 / 2 / 655360 | 0.002 | 4.418 | 26.791 |
| 2-B | 25.30 / 35.50 / 47.43 | 2 / 2 / 655360 | 0.002 | 3.877 | 20.413 |
| 3-B | 25.07 / 35.60 / 48.37 | 2 / 2 / 655360 | 0.003 | 3.413 | 23.760 |
| 4-A | 25.50 / 35.62 / 48.14 | 2 / 2 / 655360 | 0.002 | 4.088 | 28.198 |

### 7.5 — Séparation TA, premier relevé courant

Skies of Arcadia, premier combat conservé, PAL 50 Hz, Debug, SH-4 et ARM7 dynarec, DSP désactivé, D3D11 WPF synchrone sans OIT. 300 appels de chauffe puis 600 mesurés.

| Variante | FPS min / moyen / max | Images / VBlank | Cycles SH-4 | Trames audio par canal |
| --- | --- | --- | --- | --- |
| Demandes texture différées avant tri | 42,62 / 46,93 / 51,68 | 600 / 600 | 2 400 000 064 | 529 408 |

État SHA256 DC4FE83EA8C62E57071471D994867CA35DB2578E892BC760FFF27138093FFDE3. PCM CC784BA979B2780BD9EF0DF7BE1E9B51BAE8032AFAD71EE1C1A319D46F128420. PNG BE68B019AD58CC83D61309ABDD65BDB1A83B34D5E0FB97ACAACAAF211CB5E8BD. Sources : artifacts/dreamcast-memory-validation/ta-skies-check/cadence.log et son dossier screenshots. Pas de comparaison causale avec les anciens chiffres du plan : identité de l’ancien état non établie, compteurs différents. La comparaison HEAD/courant prescrite reste à réaliser.

Variante TA de HEAD, mêmes autres sources et même état/fenêtre : **37,05 / 41,90 / 47,49 FPS**. PNG, PCM, images/VBlank, cycles et audio strictement identiques au relevé courant ci-dessus. Sources : artifacts/dreamcast-memory-validation/ta-skies-baseline/cadence.log. Une seule paire, sans conclusion de gain.

Relevé prescrit ta-skies-inherited : **36,45 / 40,20 / 42,33 FPS** ; mêmes PNG/PCM, compteurs vidéo, cycles et audio que HEAD sur l’état courant. Aucune conclusion de gain de performances.

### 7.5 — Sonic Chaos 0, curseur TA par contexte

Debug, D3D11 WPF synchrone sans OIT, SH-4/ARM7 dynarec, DSP désactivé ; même savestate, 300 appels de chauffe puis 600 mesurés.

| Variante TA | FPS min / moyen / max | Images / VBlank | Cycles SH-4 | Trames audio par canal |
| --- | --- | --- | --- | --- |
| HEAD | 41,48 / 44,61 / 48,19 | 600 / 600 | 2 400 000 064 | 529 408 |
| Courante, curseur par contexte | 41,65 / 46,08 / 49,25 | 600 / 600 | 2 400 000 064 | 529 408 |

PNG commun B97EB94783363FD8891A523266FE451E36A3A489097779A8DA99EDBF743F41AF ; PCM commun A64F9D7CBA9EFE20082CC98A0AA44893148CBA778C3F6D24D293E9AC9707A8E6. Relevés ta-sonic-baseline et ta-sonic-current sous artifacts/dreamcast-memory-validation. Une seule paire, sans conclusion de gain ; les valeurs historiques du plan utilisent une autre identité d’état/protocole.

7.5, champs TA par contexte, même Skies PAL : **42,03 / 45,95 / 51,77 FPS** ; PCM, PNG, 600 images/VBlank, 2 400 000 064 cycles et 529 408 trames audio par canal identiques à HEAD sur l’état disponible. Journal ta-skies-context/cadence.log.

7.5, régions et file TA finales, même Skies PAL : **47,75 / 52,66 / 56,37 FPS**, 600 images/VBlank, 2 400 000 064 cycles, 529 408 trames audio par canal. PNG et PCM identiques à la variante TA de HEAD. Source : artifacts/dreamcast-memory-validation/ta-skies-final/cadence.log. Les passages uniques et leur variation ne permettent pas d’attribuer un gain chiffré.

### 8.1 — Producteur permanent, comparaison A/B/B/A

Skies of Arcadia PAL 50 Hz, Debug, SH-4/ARM7 dynarec, DSP désactivé, D3D11 WPF multithread sans OIT. Même état disponible interactive-reference-stage4.state ; 180 appels de chauffe puis 300 mesurés. Un seul banc, mêmes DLL Chips et App, contrôlées par empreinte avant chaque passage. A = tâche par trame (Dreamcast.Emulator.cs de 997029f25), B = producteur permanent courant.

| Passage | Variante | FPS min / moyen / max | Images / VBlank | Cycles SH-4 | Trames audio par canal |
| --- | --- | --- | --- | --- | --- |
| A1 | Tâche par trame | 49,65 / 52,23 / 54,89 | 300 / 300 | 1 199 999 808 | 264 704 |
| B2 | Producteur permanent | 51,23 / 53,15 / 55,15 | 300 / 300 | 1 199 999 808 | 264 704 |
| B3 | Producteur permanent | 51,94 / 53,47 / 56,74 | 300 / 300 | 1 199 999 808 | 264 704 |
| A4 | Tâche par trame | 51,87 / 53,55 / 55,22 | 300 / 300 | 1 199 999 808 | 264 704 |

Moyennes des passages : A 52,89 FPS, B 53,31 FPS (+0,79 % observé). Cet écart est inférieur à la variation entre les références A1/A4 ; aucun gain de débit démontré. Les quatre captures PNG concordent : A341F58872EB0A94091A7C79FE06DFA3270CEAE2BA0F936F3BE8A216AA4F26C2. PCM commun : E3AE4C90161CC63EF6F23AB6E8FAB5F06CB1A2FDE0BB634A348F38D77BD20641. Cycles, images, VBlank et audio identiques. Les valeurs historiques du plan restent distinctes de ce protocole/état courant.

Journaux run.log et images final.png : artifacts/dreamcast-memory-validation/vblank-producer-ab/{A1,B2,B3,A4}. Variantes conservées sous old/new ; empreintes des trois binaires communs dans common-binaries.json. Le thread est réutilisé entre générations et joint à la pause, comme vérifié par les tests ; le code du producteur ne crée plus de Task par trame.

## Point 8.3 — WPF asynchrone propriétaire / emprunté

Skies of Arcadia PAL 50 Hz, Debug dynarec SH-4/ARM7, DSP désactivé, D3D11 sans OIT, rendu synchrone et présentation WPF asynchrone. Même binaire, même état interactive-reference-stage4.state, 180 appels de chauffe puis 300 mesurés. Une seule paire prescrite, sans conclusion de gain de débit.

| Chemin | FPS min / moyen / max | Octets alloués sur les 480 appels | Rappels empruntés acceptés |
| --- | --- | ---: | ---: |
| Propriétaire | 37,94 / 39,21 / 41,86 | 2 654 214 296 | 0 |
| Emprunté | 36,95 / 39,03 / 42,34 | 2 120 111 408 | 479 |

Économie de 534 102 888 octets (20,12 %). Les deux passages produisent 300 images/VBlank mesurés, 1 199 999 808 cycles et 264 704 trames audio par canal. PNG commun : 5534B51D75E220BB7B0D7605516A2EF8ACBE43C0749DC4DC1FF82E0D624FA287 ; PCM commun : E3AE4C90161CC63EF6F23AB6E8FAB5F06CB1A2FDE0BB634A348F38D77BD20641. Sources : artifacts/dreamcast-memory-validation/wpf-borrowed-ab/{owned,borrowed}/run.log et screenshots. Program.cs restauré après compilation, script temporaire supprimé. Ce banc consomme directement la surface ; la politique des abonnés Machine est vérifiée séparément dans le test de scanout existant.

Validation complémentaire 8.3 : 10 tests WPF réussis, dont deux résultats empruntés simultanément conservés, offset/pitch paddé et changement de taille ; capture explicite clonée/figée relue après réutilisation. Le scanout D3D11 confirme les mêmes pixels en propriétaire/emprunté, le repli sur refus, le maintien du tableau privé réutilisé et son absence dans la trame publique. Le second abonné force le chemin propriétaire puis son retrait rétablit le rappel. Détails et journaux dans dreamcast-suivi-validation.md.

## Point 8.4 — Présentation GPU native et fermeture

Skies PAL 50 Hz, Debug dynarec SH-4/ARM7, DSP désactivé, rendu synchrone sans OIT, 180 appels de chauffe puis 120 mesurés. Un refus volontaire avant consommation est vérifié pendant la chauffe ; après le snapshot, une dernière image est soumise avant la fermeture.

| Backend | FPS min / moyen / max | Images GPU / CPU mesurées | Résultat |
| --- | --- | --- | --- |
| OpenGL | 45,96 / 46,28 / 46,60 | 120 / 0 | Repli avant mesure, capture GPU et fermeture normale |
| Vulkan | 50,13 / 52,92 / 56,05 | 120 / 0 | Repli avant mesure, capture GPU et fermeture normale |
| D3D11 plat | — | — | MissingFieldException : Vortice.DXGI.AdapterDescription.VendorId ; validation avec le chargeur privé à suivre |

OpenGL/Vulkan : 479 999 744 cycles, 120 VBlank, 105 472 trames audio par canal ; PCM commun 7969A6A6CCF8102C3266A813D9CBE059EBB914F28258F7AD0868D16DD6D87C72. Sources : artifacts/dreamcast-memory-validation/gpu-native-close/{OpenGl,Vulkan,Direct3D11}/run.log et screenshots. Le banc STA OpenGL rétablit le contexte producteur après création de la fenêtre ; l’échec initial reste consigné sans modification du renderer de production. Les PNG entre API sont conservés séparément ; aucune identité visuelle inter-backends n’est affirmée à partir du seul PCM.

D3D11 avec le chargeur privé existant du lanceur : **58,79 / 58,93 / 59,07 FPS**, 120 images GPU et zéro CPU mesurée. Même PCM, mêmes 479 999 744 cycles, 120 VBlank et 105 472 trames audio par canal que les deux autres backends. Le refus pendant la chauffe donne une trame propriétaire valide, le snapshot GPU est écrit, puis une dernière image est soumise avant la fermeture normale. Source : artifacts/dreamcast-memory-validation/gpu-native-close/Direct3D11-private/run.log et screenshots. PNG : D436AE0A938CD46D7EB27B236AF47B7A06A18F4FA037BC5E97570B0B7BB3D55B. Copie temporaire supprimée dans finally après attente du processus ; banc unique reconstruit depuis sa source restaurée. L’invocation GUI initiale a été corrigée pour attendre la sortie via dotnet retromedialab.dll.

## Point 9.1 — Copie directe D3D11 contre quad

Skies PAL 50 Hz, Debug dynarec SH-4/ARM7, DSP désactivé, WPF synchrone, 180 appels de chauffe puis 120 mesurés. Un seul binaire instrumenté ; choix quad/copie fixé à la création du renderer, sources restaurées après compilation.

| Backend | Quad : min / moyen / max | Copie : min / moyen / max |
| --- | --- | --- |
| D3D11 | 43,96 / 46,36 / 49,03 | 45,51 / 46,39 / 47,31 |
| D3D11 OIT | 43,90 / 44,65 / 45,42 | 40,94 / 42,10 / 43,32 |

CAPTURE_PATH confirme la copie dans les deux cas. PNG identiques entre quad et copie pour chaque backend ; PCM commun 7969A6A6CCF8102C3266A813D9CBE059EBB914F28258F7AD0868D16DD6D87C72, 479 999 744 cycles, 120 images/VBlank et 105 472 trames audio par canal dans les quatre passages. Une paire par mode : aucun gain de débit démontré ; l’écart OIT n’est pas attribuable avec certitude à cette modification sur ce seul passage. Journaux et captures sous artifacts/dreamcast-memory-validation/d3d11-copy-ab/{Direct3D11,Direct3D11Oit}-{quad,copy}. Le dossier bin temporaire et le script ont été supprimés ; le binaire Chips non instrumenté est reconstruit.

## Point 9.1 — Lecture WPF synchrone / différée, A/B/B/A

Skies PAL 50 Hz, Debug dynarec SH-4/ARM7, DSP désactivé, D3D11 sans OIT et rendu synchrone. Même surface WPF asynchrone dans les deux modes, 180 appels de chauffe puis 120 mesurés ; même binaire avec activation explicite de la lecture différée.

| Passage | FPS min / moyen / max | Octets alloués sur la mesure | Vidéo ms/trame | Retard de séquence |
| --- | --- | ---: | ---: | --- |
| A1 synchrone | 38,31 / 38,64 / 38,97 | 444 732 520 | 3,532 | 0 |
| B2 différé | 40,25 / 41,67 / 43,20 | 418 024 840 | 2,022 | 1 |
| B3 différé | 39,11 / 40,60 / 42,21 | 427 400 928 | 2,261 | 1 |
| A4 synchrone | 36,76 / 38,22 / 39,79 | 454 889 400 | 3,553 | 0 |

Moyennes A 38,43 et B 41,135 FPS, soit +7,04 % observés ici. Même PCM 7969A6A6CCF8102C3266A813D9CBE059EBB914F28258F7AD0868D16DD6D87C72 ; 479 999 744 cycles, 120 images/VBlank, 105 472 trames audio par canal dans les quatre passages. Les PNG synchrones sont à la séquence 300, les différés à 299 : ils ne représentent pas la même image temporelle. Le test de scanout vérifie séparément les pixels et les métadonnées exactes sur refus. Résultats et captures : artifacts/dreamcast-memory-validation/wpf-deferred-ab/{A1,B2,B3,A4}. Program.cs restauré, script supprimé, banc reconstruit sans instrumentation. Ce protocole mesure la surface directe du banc, pas le présentateur complet de RML.

Validation des limites 9.1 : le scénario synthétique existant vérifie en Debug les deux champs, les quatre bordures, deux slots de dimensions différentes et leurs séquences/horodatages, le refus d’une troisième demande, deux lectures successives et le refus des lectures après destruction de la sortie avec une demande encore en file. Le MSAA est inactif sur ce chemin (SampleDescription.Count=1). Journal : artifacts/emulation-cadence/plan-9.1-boundary-tests.log. Aucun benchmark supplémentaire lancé pour ces contrôles.

## Point 9.2 — D3D11 natif, un slot contre deux

Skies PAL 50 Hz, Debug dynarec SH-4/ARM7, DSP désactivé, même surface native/adaptateur, dépendances privées du lanceur ; 180 appels de chauffe et 120 mesurés. A utilise le protocole ancien sur un slot, B les deux slots 0 → 1 → 0. B2 refuse le premier transfert de chaque slot pendant la chauffe, puis les réutilise.

| Backend | A1 min / moyen / max | B2 avec refus | B3 | A4 |
| --- | --- | --- | --- | --- |
| D3D11 | 54,28 / 55,15 / 56,05 | 53,61 / 54,92 / 56,30 | 53,39 / 55,22 / 57,19 | 53,80 / 53,83 / 53,86 |
| D3D11 OIT | 56,62 / 56,83 / 57,05 | 53,06 / 53,41 / 53,77 | 50,95 / 50,97 / 50,99 | 50,55 / 52,40 / 54,40 |

Aucun gain de débit établi ; les références OIT varient elles-mêmes de 56,83 à 52,40 FPS. Chaque passage mesure 120 images GPU, zéro CPU, 479 999 744 cycles, 120 VBlank et 105 472 trames audio par canal. Même PCM 7969A6A6CCF8102C3266A813D9CBE059EBB914F28258F7AD0868D16DD6D87C72. Captures identiques par backend. Les logs B2 montrent les deux refus puis 149/148 acceptations par slot ; B3 150/149. Tous ferment après une nouvelle soumission GPU après le snapshot. Sources restaurées, script et binaire temporaire supprimés. Résultats : artifacts/dreamcast-memory-validation/d3d11-keyed-ab/{Direct3D11,Direct3D11Oit}-{A1,B2,B3,A4}.

### Point 9.3 — OpenGL RGB / XRGB, Debug

Skies of Arcadia PAL 50 Hz, même état interactive-reference-stage4.state, dynarec SH-4/ARM7, DSP désactivé, WPF synchrone. 180 appels de chauffe, 120 mesurés ; un passage par mode, aucun gain causal conclu.

| Backend | RGB min / moy / max | XRGB min / moy / max |
| --- | ---: | ---: |
| OpenGL | 48,71 / 49,90 / 51,15 | 53,11 / 55,13 / 57,30 |
| OpenGL OIT | 43,07 / 45,79 / 48,88 | 51,22 / 51,75 / 52,29 |

Chaque passage : 120 images/VBlank, 479 999 744 cycles SH-4, 105 472 trames audio par canal ; mêmes PCM et captures dans chaque backend. Mire asymétrique correcte. Sources temporaires restaurées, binaire privé et script supprimés. Journaux et captures : artifacts/dreamcast-memory-validation/gl-xrgb-ab.

Point 9.3, contrôle PBO : la référence OpenGL WPF synchrone sur la même fenêtre donne **46,59 / 46,78 / 46,96 FPS**, 114 179 872 octets alloués sur les 300 appels. Le passage différé échoue au contrôle du retard constant (1 puis 2 appels pendant la mesure) : **pas de FPS différés validés ni de gain annoncé**. Les pixels et horodatages 220/221 concordent. Les passages OIT de ce comparatif restent à faire après résolution de ce critère. Journaux/captures sous artifacts/dreamcast-memory-validation/gl-pbo-ab ; sources temporaires restaurées et binaires privés supprimés.

### Point 9.3 — Comparaison non bloquante, deux et trois PBO

Skies PAL 50 Hz, Debug dynarec SH-4/ARM7, DSP désactivé, même état et même surface WPF synchrone. 180 appels de chauffe, 120 mesurés. Ordre sync → 2 → 3 → 3 → 2 → sync. Instrumentation identique ; pas de limiteur pour ces débits. Le compositeur n’est pas pompé dans cette série de débit ; les mesures de présentation réelle sont distinctes et suivent.

| Backend | Sync A1 | 2 PBO B2 | 3 PBO C3 | 3 PBO C4 | 2 PBO B5 | Sync A6 |
| --- | ---: | ---: | ---: | ---: | ---: | ---: |
| OpenGL | 44,75 / 46,14 / 47,62 | 46,01 / 48,79 / 51,93 | 50,63 / 52,18 / 53,84 | 46,82 / 49,22 / 51,87 | 47,20 / 49,67 / 52,40 | 44,47 / 46,16 / 47,98 |
| OpenGL OIT | 41,98 / 43,04 / 44,15 | 47,55 / 48,04 / 48,55 | 47,86 / 49,04 / 50,29 | 50,77 / 51,10 / 51,43 | 49,30 / 49,51 / 49,73 | 40,49 / 41,80 / 43,21 |

Cellules : FPS min / moyen / max. Sur les paires, débits moyens OpenGL : sync 46,15 ; deux PBO 49,23 ; trois PBO 50,70. OIT : 42,42 ; 48,78 ; 50,07. Le supplément trois contre deux reste faible devant les variations entre passages ; aucune supériorité nette du troisième slot n’est établie.

Chaque passage : 120 publications pendant la mesure, 120 VBlank, 479 999 744 cycles SH-4, 105 472 trames audio par canal, même PCM 7969A6A6CCF8102C3266A813D9CBE059EBB914F28258F7AD0868D16DD6D87C72. Après drainage final sans nouvel appel d’émulation : toutes les images réellement produites (séquences 2 à 300) sont contiguës, sans doublon. Les pixels et timestamps de chaque séquence sont identiques aux références synchrones par backend. Le premier appel ne produit pas d’image, y compris en synchrone.

Retard de récupération observé : OpenGL deux PBO 20 ms en B2, 40 ms en B5 ; trois PBO 20 ms sur C3/C4. OIT deux et trois PBO : 40 ms. Il s’agit du retard de récupération, pas du retard du compositeur ni d’une mesure acoustique. Journaux, captures et relevés par étape sous artifacts/dreamcast-memory-validation/gl-pbo-comparison.

#### Présentation WPF réelle, distincte de la récupération GPU

Même état Skies PAL, dynarec Debug, 180 appels de chauffe puis 120 mesurés. Limiteur à 50 Hz demandé pour ces contrôles, mais les passages qui restent sous 50 ne sont pas déclarés à vitesse réelle. Sortie audio WasapiAudioOutput réelle, réglage de latence 50 ms, libérée à la fermeture. Instrumentation de WritePixels dans une DLL temporaire ; aucun hook conservé en production.

Le contrôle WPF **synchrone** avec Dispatcher actif atteint seulement 13,72–14,65 publications/s suivant le backend/mode ; le traitement bitmap coûte environ 50 ms. Il ne valide donc pas une lecture audio/vidéo fluide à 50 Hz. Cette limite ne vient pas du seul retard PBO.

Le chemin WPF **asynchrone utilisé par RML** a révélé une famine : le worker jetait un résultat terminé lorsqu’une autre demande attendait. Avant correction, seuls 3 à 8 bitmaps étaient actualisés sur 300 appels. Le test autonome ajouté reproduit l’échec ; après correction du worker commun, les 12 tests HiddenMachineRenderingTests passent. Le worker publie maintenant chaque résultat terminé, puis traite la demande suivante ; la coalescence des demandes non commencées reste conservée afin de ne pas accumuler une latence sans limite.

| Backend / récupération | Publications CPU min / moy / max (par seconde) | Bitmaps effectivement mis à jour sur le passage complet | Récupération GPU (ms) | Récupération → bitmap WPF min / moy / max (ms) | Intervalle compositeur min / moy / max (ms) |
| --- | ---: | ---: | ---: | ---: | ---: |
| OpenGL synchrone | 42,84 / 43,92 / 45,06 | 191 | 0 | 50,54 / 78,95 / 167,62 | 17,03 / 52,54 / 126,67 |
| OpenGL 2 PBO | 48,52 / 48,85 / 49,19 | 177 | 20 | 58,88 / 77,40 / 162,71 | 33,95 / 53,96 / 129,08 |
| OpenGL 3 PBO | 44,50 / 45,35 / 46,23 | 179 | 20 | 52,26 / 81,22 / 154,08 | 23,30 / 55,48 / 127,97 |
| OpenGL OIT synchrone | 40,83 / 42,12 / 43,48 | 201 | 0 | 55,13 / 79,59 / 159,49 | 39,43 / 52,53 / 147,23 |
| OpenGL OIT 2 PBO | 45,58 / 47,16 / 48,85 | 183 | 40 | 51,35 / 77,41 / 135,27 | 31,53 / 51,93 / 98,84 |
| OpenGL OIT 3 PBO | 47,89 / 49,43 / 51,06 | 181 | 40 | 48,36 / 75,79 / 149,79 | 28,67 / 49,84 / 114,29 |

**Ces débits CPU ne sont pas les FPS affichés.** Les bitmaps et le compositeur sont mesurés séparément ; leurs intervalles restent irréguliers en Debug. Les demandes intermédiaires peuvent encore être coalescées par le worker WPF lorsqu’il n’arrive pas à traiter toutes les images. Il ne s’agit pas de pertes dans le flux PBO : les 299 images produites, leurs pixels et timestamps sont restitués dans l’ordre et correspondent exactement à la référence par backend. Les six passages ont le même PCM et les mêmes cycles que les séries précédentes ; les snapshots WPF finaux concordent par backend.

La récupération n’ajoute pas de dérive au timestamp invité : elle conserve celui de chaque image, avec 20 ou 40 ms de retard sur ces passages. La file audio hôte moyenne varie de 29,51 à 59,78 ms. À partir des timestamps et des frames en file, l’estimation « position audio moins image du compositeur » moyenne vaut respectivement +38,37 / +35,39 / +52,67 ms en OpenGL sync/2/3, et +40,91 / +69,78 / +57,09 ms en OIT. Cette estimation **exclut la file WASAPI/pilote/périphérique et ne mesure pas acoustiquement le son entendu**. Une synchronisation perceptive parfaite n’est donc pas certifiée ; le coût WPF et ses irrégularités restent visibles indépendamment des PBO.

Choix : conserver **deux PBO** sur le chemin WPF asynchrone déjà explicitement autorisé par le présentateur ; aucun troisième slot ajouté par défaut. Le gain de débit de capture/publication est retrouvé dans les deux sens et dans le contrôle asynchrone ; la voie synchrone reste disponible et utilisée pour les consommateurs qui n’autorisent pas la lecture différée ou les contextes incompatibles. Pas de généralisation du gain aux FPS réellement affichés.

Saturation vérifiée séparément, sans nouveau benchmark : deux ou trois slots remplis, puis une demande supplémentaire. Les trois/quatre images sont toutes restituées avec les bons pixels, timestamps et ordre, sans duplication, en OpenGL normal et OIT. Le repli synchrone n’est utilisé que si les slots sont encore tous occupés après la tentative de récupération ; il conserve alors les images derrière les requêtes GPU plus anciennes. Ce cas peut attendre dans glReadPixels, mais aucun appel d’attente systématique de fence n’a été introduit.

Résultats : artifacts/dreamcast-memory-validation/gl-pbo-comparison, préfixes throughput-, realtime-, realtime-async-, realtime-async-after- et saturation-. Les contrôles de présentation après correction ne sont pas confondus avec le comparatif de capture avant correction.

### Point 9.4 — OpenGL natif : glFinish / fence de retour

**Périmètre : Dreamcast entière exécutée par SegaEmu dans le banc, pas une puce seule ni l’interface RML complète. Compilation Debug normal ; SH-4 et ARM7 en dynarec ; DSP AICA désactivé ; Skies of Arcadia PAL à 50 Hz ; rendu synchrone ; présentation GPU native OpenGL, avec/sans OIT.** Même état interactive-reference-stage4.state. 180 appels de chauffe puis 120 mesurés, sans limiteur hôte. Ces FPS comptent les publications GPU acceptées par la surface native ; ce ne sont pas une mesure du scanout physique de l’écran.

| Backend | glFinish min / moyen / max | Fence de retour min / moyen / max |
| --- | ---: | ---: |
| OpenGL | 49,92 / 51,52 / 53,22 | 52,02 / 52,21 / 52,40 |
| OpenGL OIT | 46,41 / 48,93 / 51,73 | 51,86 / 52,22 / 52,58 |

Un passage par mode, aucun gain reproductible attribué à cette paire. Les deux modes utilisent deux textures : la variable comparée est l’achèvement consommateur par glFinish ou par fence partagée. Chaque slot refuse son premier transfert pendant la chauffe ; la capture CPU de repli restaure le contexte producteur puis les offres natives reprennent. Sur les quatre mesures : 120 publications GPU et zéro CPU, 120 VBlank, 479 999 744 cycles SH-4, 105 472 trames audio par canal, même PCM 7969A6A6CCF8102C3266A813D9CBE059EBB914F28258F7AD0868D16DD6D87C72. Captures finales identiques par backend : E635095F97AC8B08BCE3764107D9FAD02D83E1DA3EA57892619480FDFA9B9A4A en normal, 3BE3035933076A6BCF7E0AF9837345504A8D822B74D032F442F9F04823645D60 en OIT. Les slots rendent 148/149 fences dans chaque passage moderne.

Contrôle de cycle de vie séparé : le même processus ferme et ouvre OpenGL → Direct3D11 → OpenGL OIT. Chaque passage mesure 60 publications GPU, zéro CPU, 239 999 872 cycles et 52 736 trames audio par canal. PCM commun 93A23E60227BE2D1CD67BCD8D4362544EF262F95D72120375A6575CA229D08FE ; débits moyens 53,60 / 59,65 / 53,96 publications GPU/s. Les deux contextes GL consument et restituent une fence sur les deux emplacements ; fermeture de la surface au milieu de la remise de fence et réouverture validées. Aucun gain avant/après n’est déduit de ce contrôle de cycle de vie.

Journaux et captures : artifacts/dreamcast-memory-validation/gl-native-switch et gl-native-fence. Program.cs restauré après compilation ; sources et copies binaires temporaires supprimées après usage. Les modes incompatibles ou anciens gardent glFinish.

### Point 9.5 — Vulkan vers WPF, lecture synchrone / différée

**Périmètre : Dreamcast entière exécutée par SegaEmu dans le banc, pas une puce seule ni l’interface RML complète. Debug normal ; SH-4 et ARM7 en dynarec ; DSP AICA désactivé ; Skies of Arcadia PAL à 50 Hz ; rendu synchrone ; surface WPF synchrone.** Même état interactive-reference-stage4.state. 180 appels de chauffe, puis 120 appels mesurés sans limiteur hôte. Ces FPS comptent les publications CPU reçues par la surface du banc, pas les images effectivement affichées par le compositeur ou l’écran.

| Backend | Lecture synchrone min / moyen / max | Lecture différée min / moyen / max | Publications reçues pendant les 120 appels, sync / différé |
| --- | ---: | ---: | ---: |
| Vulkan | 45,20 / 45,72 / 46,25 | 47,79 / 48,35 / 48,93 | 120 / 120 |
| Vulkan OIT | 46,55 / 46,99 / 47,44 | 49,48 / 49,77 / 50,06 | 120 / 119 |

Un passage par mode : aucun gain reproductible attribué à cette paire. Dans le passage OIT différé, le débit d’émulation distinct vaut 50,19 VBlank/s, alors que celui des publications reçues vaut 49,77/s. Le retard passe de 1 à 2 appels ; une publication franchit la borne temporelle de mesure. Elle est récupérée au drainage final sans nouvel appel d’émulation : **aucune image n’est perdue et le compteur n’est pas artificiellement porté à 120**.

Les quatre passages exécutent 120 VBlank et 479 999 744 cycles SH-4 dans la fenêtre mesurée, produisent 105 472 trames audio par canal et le même PCM 7969A6A6CCF8102C3266A813D9CBE059EBB914F28258F7AD0868D16DD6D87C72. Après drainage, les deux modes rendent les mêmes **297 images réellement produites, séquences 4 à 300**, avec les mêmes pixels, dimensions et timestamps par backend, sans saut ni duplication. Les trois premiers appels ne fournissent pas encore de vue rendue dans les deux modes. La rotation activée au 40e appel puis annulée au 80e donne 640×480 → 480×640 → 640×480 aux mêmes séquences. Les captures 220/221 concordent. Les snapshots finaux concordent aussi ici, car le dernier résultat différé est drainé avant le snapshot ; les anciennes différences de séquence décrites au plan ne sont pas présentées comme reproduites.

Allocations instrumentées sur le passage complet : Vulkan 132 113 264 → 133 637 784 octets ; OIT 121 208 464 → 123 100 632. Le différé utilise davantage de ressources propres aux slots ; aucune réduction d’allocations n’est annoncée. Retard observé : 1 appel en Vulkan, 1–2 en OIT ; aucune attente artificielle de fence pour imposer un retard fixe.

Contrôle de recréation, séparé du benchmark : une capture de séquence 91 reste en file avant/après CreateSwapChain, après publication de 90. Elle est ensuite restituée à 1,82 s avec ses pixels ; le signal pouvait déjà être disponible après l’attente interne de recréation. Vulkan et OIT publient chacun 60 images pendant la mesure, 239 999 872 cycles, 52 736 trames audio par canal, même PCM 93A23E60227BE2D1CD67BCD8D4362544EF262F95D72120375A6575CA229D08FE, à 52,04 et 52,18 publications/s respectivement. Chaque sortie ferme ensuite avec une capture supplémentaire soumise et encore en file ; le propriétaire attend et libère ses ressources.

Contrôle explicite court : après l’appel 40, la capture courante SegaEmu reçoit les véritables séquence/horodatage du cœur. Elle retourne la trame 40 à 0,8 s, 480×640, avec les pixels de la référence synchrone, alors que la file différée contient encore une requête. Le nombre de requêtes reste inchangé. Aucun nouveau benchmark de 120 images n’est utilisé pour ce contrôle.

Résultats et images : artifacts/dreamcast-memory-validation/vk-readback-ab, vk-readback-recreate et vk-readback-explicit. Le premier lancement avait omis les dépendances natives vma/glslang dans la copie privée du banc : copie corrigée à partir des dépendances installées, sans modifier l’initialisation de production. Sources du banc restaurées ; copies binaires et sources temporaires supprimées après usage. La présentation de la swapchain cachée reste conservée : son traitement appartient au 9.6.

### 9.6 — Deux emplacements Vulkan natifs

Dreamcast entière SegaEmu dans le banc, Skies of Arcadia PAL 50 Hz, Debug normal, dynarec SH-4/ARM7, DSP désactivé, rendu synchrone, présentation GPU native, sans limiteur hôte. 180 appels de chauffe puis 60 mesurés ; un intervalle par backend. Aucune conclusion de gain avant/après.

| Backend | Min / Moy / Max publications GPU/s | GPU / CPU | Cycles SH-4 | Audio par canal |
|---|---:|---:|---:|---:|
| Vulkan | 60,01 / 60,01 / 60,01 | 60 / 0 | 239 999 872 | 52 736 |
| Vulkan OIT | 62,30 / 62,30 / 62,30 | 60 / 0 | 239 999 872 | 52 736 |

Chaque slot reprend après son premier refus et refuse une ancienne génération sans consommer la vraie offre. Imports autonomes confirmés, même PCM 93A23E60227BE2D1CD67BCD8D4362544EF262F95D72120375A6575CA229D08FE. Journaux et captures dans artifacts/dreamcast-memory-validation/vk-shared-slots. Les débits comptent les publications acceptées, pas la fréquence de l’écran ; la machine émulée reste à 50 Hz. L’essai initial chargé avec une ancienne DLL SegaEmu n’est pas un relevé de performances et a été écarté.

### 9.6 — Sortie Vulkan hors swapchain, premier comparatif

Même scène Skies PAL 50 Hz, Debug normal, dynarec SH-4/ARM7, DSP désactivé, rendu synchrone et surface native du banc. 180 appels de chauffe, 120 mesurés, fenêtres de 60. Un passage par mode ; comparaison répétée encore à effectuer avant conclusion de gain/régression.

| Backend | Voie cachée : Min / Moy / Max | Hors swapchain : Min / Moy / Max |
|---|---:|---:|
| Vulkan | 60,95 / 61,40 / 61,87 | 62,14 / 62,78 / 63,43 |
| Vulkan OIT | 60,26 / 60,94 / 61,63 | 54,88 / 56,81 / 58,88 |

Unités : publications GPU/s, pas FPS du moniteur. Les quatre passages publient 120 GPU, zéro CPU pendant la mesure, mêmes 479 999 744 cycles, 105 472 trames audio par canal et PCM. PNG finaux et captures CPU après refus identiques par backend. 297 offres hors swapchain et zéro variation d’index WSI, contre zéro/148 pour les témoins. Journaux et images : artifacts/dreamcast-memory-validation/vk-offscreen-ab. La baisse OIT de ce passage reste explicitement visible dans le relevé.

### 9.6 — A/B/B/A et attente CPU du producteur

Skies PAL, Debug normal, dynarec SH-4/ARM7, DSP désactivé, surface native, rendu synchrone. 120 chauffe + 120 mesurés. A=caché, B=hors swapchain. Cache initial identique par backend.

| Backend | A1 Min/Moy/Max | B2 Min/Moy/Max | B3 Min/Moy/Max | A4 Min/Moy/Max | Débit agrégé A→B | Attente CPU A→B, µs/trame |
|---|---:|---:|---:|---:|---:|---:|
| Vulkan | 48,05 / 53,12 / 59,38 | 53,59 / 58,25 / 63,80 | 55,89 / 57,97 / 60,21 | 51,54 / 55,71 / 60,61 | 54,38 → 58,11 | 13,41 → 9,93 |
| Vulkan OIT | 53,28 / 53,99 / 54,72 | 53,79 / 56,50 / 59,49 | 55,48 / 57,26 / 59,17 | 55,51 / 57,99 / 60,70 | 55,92 → 56,88 | 12,41 → 9,22 |

Publications GPU/s, débits agrégés calculés sur la somme des durées. Huit fois 120 GPU/zéro CPU, cycles et PCM identiques, captures identiques par backend. La baisse OIT du passage unique précédent n’est pas reproduite. L’attente ne couvre que AcquireNextImage et les fences du producteur ; elle exclut les autres attentes CPU et les temps GPU. Sources : artifacts/dreamcast-memory-validation/vk-offscreen-abba. Couche Khronos absente dans vulkaninfo ; aucune certification par cette couche.

### 9.6 — Timestamps des commandes GPU

Même protocole à 120 chauffe/120 mesurés. Instrumentation temporaire, retirée après usage ; 64 bits valides, période de 1 ns. Mesure des commandes du producteur uniquement, hors WSI et RML.

| Backend / voie | Passes cachées / durée moyenne µs | Passes partagées / durée moyenne µs | Min / Moy / Max publications GPU/s instrumentées |
|---|---:|---:|---:|
| Vulkan caché | 60 / 20,43 | 120 / 22,54 | 57,28 / 60,25 / 63,53 |
| Vulkan hors swapchain | 0 / — | 120 / 24,01 | 57,29 / 59,14 / 61,10 |
| Vulkan OIT caché | 60 / 24,81 | 120 / 28,00 | 57,49 / 59,85 / 62,40 |
| Vulkan OIT hors swapchain | 0 / — | 120 / 26,72 | 56,89 / 59,51 / 62,37 |

120 GPU/zéro CPU, cycles et PCM identiques dans les quatre passages, captures identiques par backend au lot A/B/B/A. Ces mesures instrumentées uniques ne remplacent pas ce lot répété pour juger la cadence. Sources : artifacts/dreamcast-memory-validation/vk-offscreen-gpu. Aucun diagnostic par couche Khronos absente n’est revendiqué.

### 9.7 — Diagnostic du compteur OpenGL OIT

Skies PAL 50 Hz, Dreamcast entière SegaEmu, Debug normal, SH-4/ARM7 dynarec, DSP désactivé, GL natif, rendu synchrone ; 180 chauffe + 60 mesurés. Un intervalle par passage, sans conclusion de gain/régression.

| Passage | Min / Moy / Max publications GPU/s | GPU / CPU | Compteur |
|---|---:|---:|---|
| Référence sans diagnostic | 53,07 / 53,07 / 53,07 | 60 / 0 | Lecture absente, référence du code 9.6 |
| Diagnostic, capacité normale | 48,32 / 48,32 / 48,32 | 60 / 0 | Aucun dépassement signalé |
| Diagnostic, 1 Kio | 55,22 / 55,22 / 55,22 | 60 / 0 | 118 débordements ; maximum 216 283, capacité 64 |

Même PCM, 239 999 872 cycles et 52 736 trames audio par canal ; PNG identique entre référence et diagnostic normal. Capture limitée différente, attendue pour cette saturation forcée. Le maximum historique 824 082 n’est pas reproduit sur l’état actuel et n’est pas présenté comme mesuré. Journaux et captures : artifacts/dreamcast-memory-validation/gl-oit-overflow.

### 9.7 — Diagnostic du compteur Direct3D 11 OIT

Même scène/protocole PAL Debug, dynarec SH-4/ARM7, DSP désactivé, rendu synchrone et D3D11 OIT natif ; 180 chauffe + 60 mesurés. Publications GPU/s, un intervalle par mode.

| Passage | Min / Moy / Max | GPU / CPU | Compteur |
|---|---:|---:|---|
| Référence | 58,40 / 58,40 / 58,40 | 60 / 0 | Lecture absente |
| Diagnostic normal | 57,00 / 57,00 / 57,00 | 60 / 0 | Aucun dépassement signalé |
| Diagnostic 1 Kio | 58,53 / 58,53 / 58,53 | 60 / 0 | 118 débordements ; maximum 216 282, capacité 64 |

Même PCM, 239 999 872 cycles et 52 736 trames audio par canal. PNG normal identique ; image limitée différente comme attendu. Pas de conclusion de gain/régression sur un seul passage. La valeur historique 824 082 ne décrit pas ce relevé actuel. Sources : artifacts/dreamcast-memory-validation/d3d11-oit-overflow.

### 9.7 — Diagnostic du compteur Vulkan OIT

Skies PAL, Debug normal, SH-4/ARM7 dynarec, DSP désactivé, Vulkan OIT natif synchrone ; 180 chauffe + 60 mesurés. Un intervalle par mode.

| Passage | Min / Moy / Max publications GPU/s | GPU / CPU | Compteur |
|---|---:|---:|---|
| Référence | 61,38 / 61,38 / 61,38 | 60 / 0 | Lecture absente |
| Diagnostic normal | 62,48 / 62,48 / 62,48 | 60 / 0 | Aucun dépassement signalé, 512 Mio alloués |
| Diagnostic 1 Kio | 64,84 / 64,84 / 64,84 | 60 / 0 | Maximum 216 283, capacité 64 ; 120 dépassements après fermeture |

Même PCM, 239 999 872 cycles et 52 736 trames audio par canal. PNG normal identique avec/sans diagnostic et au relevé natif de 9.6. Les deux dernières lectures sont restituées à l’arrêt après achèvement, portant le compteur de 118 à 120 sans avancer l’émulation. Pas de conclusion de gain sur ces essais uniques ; la valeur historique 824 082 ne décrit pas cette sauvegarde actuelle. Sources : artifacts/dreamcast-memory-validation/vk-oit-overflow.

### Point 9.8 — contrôle des descripteurs Vulkan

Skies of Arcadia PAL 50 Hz, scène stage4 conservée, SH-4 et ARM7 dynarec, DSP désactivé, GPU natif, rendu synchrone. Contrôles instrumentés, 180 appels de chauffe et une fenêtre de 60 publications. Machine SegaEmu complète avec surface VideoPresentation du banc, hors interface RML complète et hors cadence physique du moniteur.

| Configuration | Min / moyen / max (publications/s) | GPU / VBlank | Cycles SH-4 | Trames audio |
| --- | ---: | ---: | ---: | ---: |
| Debug, Vulkan | 64,92 / 64,92 / 64,92 | 60 / 60 | 239 999 872 | 52 736 |
| Debug, Vulkan OIT | 64,55 / 64,55 / 64,55 | 60 / 60 | 239 999 872 | 52 736 |
| Chips DebugOptimized, reste Debug, Vulkan | 186,68 / 186,68 / 186,68 | 60 / 60 | 239 999 872 | 52 736 |

Une seule fenêtre par passage : minimum et maximum sont donc identiques à la moyenne. Même PCM 93A23E60227BE2D1CD67BCD8D4362544EF262F95D72120375A6575CA229D08FE. Capture OIT identique au contrôle 9.7. Ces passages vérifient les sept tailles de mises à jour prescrites ; ils ne démontrent aucun gain de FPS. Sources : artifacts/dreamcast-memory-validation/vk-descriptor-write/*/run.log.

Contrôle complémentaire 17.2 (pas un benchmark comparatif) : même scène, Debug, Vulkan normal/OIT natif synchrone, 12 appels de chauffe puis une fenêtre de 12. Min / moyen / max : Vulkan 44,34 / 44,34 / 44,34 ; OIT 35,63 / 35,63 / 35,63 publications/s. Les deux passages conservent 48 000 064 cycles, 12 GPU/VBlank et PCM 2EFE5C76952E7614D27754C6E359B3AD9213B48E1842C9CD7D5385B9DD6594AB. Fenêtre différente du 9.8, aucune comparaison causale. Journaux : artifacts/dreamcast-memory-validation/vk-descriptor-write/point17.2.

### Relevé demandé le 3 décembre — Debug dynarec après audit

- [x] Créer le journal artifacts/emulation-cadence/session/sega/dreamcast/taxi-2/logs/apres-audit-debug-dynarec.log en exécutant le banc existant sur taxi2-early-race-pal.state : 180 appels de chauffe, puis trois fenêtres de 60 appels, Direct3D11 WPF synchrone, SH-4/ARM7/DSP dynarec, PAL 50 Hz sans limiteur.
- [x] Modifier ce relevé avec les FPS min/moy/max, les compteurs effectifs et le chemin des captures produits par cet essai.


| Jeu / scène | Build | Moteurs | Vidéo | FPS min / moyen / max |
| --- | --- | --- | --- | ---: |
| Taxi 2, taxi2-early-race-pal.state | Debug normal, optimisations JIT désactivées | SH-4, ARM7 et DSP dynarec | D3D11 WPF, synchrone, sans OIT | **17,15 / 17,22 / 17,35** |

Relevé du 3 décembre, vers 22 h 49 (Paris). DLL reconstruites depuis le worktree actuel ; configurations Debug et backend effectif PvrDx11Renderer confirmés dans BENCHMARK_IDENTITY. Signal invité 50 Hz confirmé, aucun limiteur hôte. 180 appels de chauffe, puis trois fenêtres de 60 : 180 VBlank, 180 images CPU publiées, 720 000 064 cycles SH-4 et 159 232 trames audio par canal, en 10,4543518 s. Machine SegaEmu complète avec surface VideoPresentation du banc, hors interface complète RML ; ce débit ne désigne pas le SH-4 seul ni la cadence physique du moniteur. Pas de comparaison causale avant/après sur cet essai unique.

Journal : `artifacts/emulation-cadence/session/sega/dreamcast/taxi-2/logs/apres-audit-debug-dynarec.log`. Capture vérifiée visuellement : `artifacts/emulation-cadence/session/sega/dreamcast/taxi-2/screenshots/taxi2-early-race-pal-Debug-dynarec-dynarec-dynarec-Direct3D11-wpf-disabled-360-final.png` : voiture, route, bâtiments et HUD visibles. Le banc termine avec le code 0 et libère cœur, surface et fenêtre dans finally. Aucune modification du code d’émulation pour cet essai.

### Comparaison Taxi 2 à protocole historique identique

- [x] Créer les trois journaux `artifacts/emulation-cadence/session/sega/dreamcast/taxi-2/logs/protocole-identique-dsp-{dynarec,interpreter,disabled}.log` : Debug normal, dynarec SH-4/ARM7, D3D11 WPF synchrone sans OIT, même état PAL et mêmes entrées, 50 appels de chauffe puis 200 mesurés en dix fenêtres de vingt.
- [x] Modifier ce relevé avec les identités effectives, les compteurs, les trois résultats et la comparaison avec la référence historique.
- [ ] Si la baisse est confirmée, créer les journaux des comparaisons dichotomiques dans le même dossier en conservant le worktree et sans changer le code de production ; consigner le premier changement responsable dans ce relevé.
- [ ] Si un changement responsable est identifié, créer le profil d’exécution des fonctions concernées et consigner son analyse dans ce relevé, sans appliquer de correctif.

| Protocole identique, Debug normal | Min / moyen / max FPS | Écart brut moyen / ancien 27,20 |
| --- | ---: | ---: |
| Référence historique, DSP dynarec | 25,09 / 27,20 / 27,91 | — |
| Worktree actuel, DSP dynarec | 18,06 / 19,16 / 19,75 | −29,6 % |
| Worktree actuel, DSP interprété | 16,01 / 16,58 / 17,14 | −39,0 % |
| Worktree actuel, DSP désactivé | 17,57 / 18,35 / 19,50 | −32,5 % |

Même empreinte de sauvegarde C3BA83193D4EA5C282F733B1879A4E2CDCE3DC4ACF29BC79C7DFDC64F56DF942, mêmes entrées relâchées, même cache applicatif initial, mêmes ROM/disque, 50 chauffe puis 200 mesurés en dix fenêtres de vingt. Les trois modes effectifs du DSP et les deux dynarecs CPU sont confirmés par BENCHMARK_IDENTITY. Dans les trois passages, 200 VBlank/images CPU, 799 999 872 cycles et 176 640 trames audio par canal ; PCM identique à la référence historique : 0A3784E044A8157A37C7FE1D0F24654855613B88649A5FC9F28A62B780A8359B. La baisse face au relevé historique est reproduite, mais l’ancienne version doit encore être rejouée sous la charge actuelle avant attribution à un commit. Pas de modification de production.

- [ ] Créer le script temporaire artifacts/emulation-cadence/Compare-Revisions.py et ses extractions sous references/diagnostic-revisions pour compiler et mesurer les révisions sans toucher au worktree.
- [ ] Supprimer ce script et les extractions temporaires après la recherche ; conserver les journaux et conclusions dans ce relevé.

Recherche de régression, premiers points rejoués dans la même session et avec le même banc/protocole :

| Sources compilées en Debug | FPS min / moyen / max | PCM / compteurs |
| --- | ---: | --- |
| Worktree actuel | 18,06 / 19,16 / 19,75 | Identiques à l’ancien relevé |
| HEAD 85f66713e (3 décembre) | 16,94 / 18,50 / 19,29 | Identiques |
| 0fe03ae096db (2 décembre, révision proche de la date du relevé) | 22,64 / 25,74 / 27,93 | Identiques |

Le commit 0fe03ae est le dernier commit antérieur à l’horodatage du journal historique, pas une identification certaine du worktree historique non commité. Rejoué maintenant, il reste nettement devant HEAD : intervalle de 41 commits retenu pour la dichotomie. Les extractions réutilisent un seul dossier temporaire, préservent les fichiers inchangés pour la compilation incrémentale et ne modifient pas le dépôt de travail. Journaux revision-<sha>-build.log et revision-<sha>-dynarec.log dans le même dossier de logs. Aucun correctif appliqué.

Consigne complémentaire : examiner les 41 transitions individuellement, car l’intervalle n’est pas monotone. Séparer 79238f5 (première rupture), c8c483a (corrections de correspondance), e966940 (récupération partielle éventuelle) et le coût restant ; conserver les corrections matérielles et ne pas appliquer de correctif avant identification/profilage.

Dichotomie déjà mesurée, même état/entrées et compteurs : dc8c1f6d9=18,95 FPS ; e78a6d4a3=18,43 ; a9887bda4=18,27 ; c8c483a24=6,06 ; 79238f576=5,90 ; son parent d7e1e694f=25,62. Le PCM de 79238f5/c8c483a vaut 0B662646DE10164ACC2F641E93EF44E04AF76B54AE9802C4A0D48232D02E4861, distinct de la référence et des versions après récupération. Cela démontre une divergence, sans identifier encore si elle est incorrecte matériellement. Les révisions intermédiaires ont un cache initial C1A555183099ECFDF5B27B830C8557F83DEA1553B790B9838EC8B9E90F369323 ; le premier passage HEAD utilisait EDE267… comme le worktree et l’ancien relevé. Ne pas prétendre que ces deux états de cache sont identiques. Les comparaisons de transition seront faites à cache initial figé commun.

- [ ] Modifier le script temporaire de comparaison pour figer/restaurer le même cache initial et conserver chaque journal de répétition et capture sous le SHA concerné.
- [ ] Créer les journaux des transitions restantes de l’intervalle et compléter ce relevé commit par commit, sans modifier les sources de production.

Révision `b895c91f6ad9` — Termine le point 4.3 et corrige le remplacement UTLB de Windows CE : **15.68 / 17.36 / 18.31** FPS min/moy/max ; PCM `0A3784E044A8157A37C7FE1D0F24654855613B88649A5FC9F28A62B780A8359B` ; cache initial `C1A555183099ECFDF5B27B830C8557F83DEA1553B790B9838EC8B9E90F369323` ; journal `revision-b895c91f6ad9-dynarec.log`.

### Correction ciblée de la régression MMU `79238f5`

La campagne des 41 transitions est abandonnée conformément à la consigne : aucun nouveau benchmark historique ne sera lancé. Le passage déjà engagé de b895c91f6 est terminé (17,36 FPS, PCM de référence retrouvé).

- [ ] Corriger la confusion entre remplacement logiciel Windows CE et invalidation matérielle.
  - [ ] Modifier `src/RetroMediaLab.Chips/CPU/Hitachi/SH4/Sh4.FastMmu.cs`, `SynchronizeUnifiedFastCore` : conserver la traduction logicielle précédente lors d'un remplissage Windows CE ; conserver son invalidation pour une écriture UTLB matérielle. Ne changer ni les permissions, ni le multi-hit, ni la pénalité de 164 cycles par résolution.
  - [ ] Modifier ce relevé avec le résultat du même protocole Taxi 2 (50 chauffe, 200 mesurées, fenêtres de 20), PCM et cycles ; annuler uniquement cette modification si elle dégrade le résultat ou le fonctionnement.

Premier candidat annulé : conservation de l'ancienne traduction lors des remplissages Windows CE, 14,04 / 15,68 / 16,57 FPS. PCM identique (0A3784E0…), 799 999 872 cycles, 200 VBlank et publications. Aucun gain observé ; le garde conditionnel a été retiré exactement, sans modifier les autres travaux. Journal : mmu-wince-refill-candidate.log. Ce résultat seul ne démontre pas une baisse causale, mais ne justifie pas de conserver le candidat.

- [x] Réduire le parcours matériel avant la recherche logicielle.
  - [x] Modifier `src/RetroMediaLab.Chips/CPU/Hitachi/SH4/Sh4.FastMmu.cs` : maintenir un masque des emplacements UTLB matériels valides lors de la synchronisation, de la reconstruction et du vidage ; dans FindEntry, ne parcourir que ces emplacements, dans le même ordre. Conserver Match, les priorités, le contrôle multi-hit et toutes les invalidations.
  - [x] Modifier ce relevé avec le contrôle du même protocole et retirer ce candidat sans bénéfice validé.

Contrôle de fréquence demandé :
- [x] Modifier temporairement `Sh4.FastMmu.cs` pour compter les appels à FindEntry et le nombre d'emplacements qu'aurait visités son parcours original ; modifier temporairement `artifacts/emulation-cadence/Program.cs` pour remettre ces compteurs à zéro après chauffe et les publier après les 200 appels mesurés.
- [x] Restaurer ces deux fichiers depuis leurs copies exactes après le comptage et supprimer les copies ; les FPS de ce passage instrumenté ne serviront pas de validation de performance.
- [x] Modifier ce relevé avec le comptage et le contrôle de performance sans instrumentation.

Contrôle du parcours, journal `mmu-lookup-count.log` : 12 023 613 appels à FindEntry et 769 490 688 emplacements matériels visités sur 200 images (exactement 64 par appel ; aucune traduction matérielle trouvée). Soit 60 118,065 appels et 3 847 453,44 emplacements par image. 315 796 appels au résolveur Windows CE. PCM de référence et 799 999 872 cycles conservés. Les compteurs et les modifications temporaires du banc ont été retirés ; les copies de comptage sont supprimées. Les FPS instrumentés ne servent pas à conclure.

Contrôle non instrumenté dans la session actuelle : témoin sans index UTLB 15,39 / 16,55 / 17,58 FPS ; candidat 19,24 / 21,37 / 22,74 FPS. Deux passages, pas une campagne statistique ; gain brut moyen +29,12 %. Dans les deux cas, PCM 0A3784E0…, 200 images/VBlank, 799 999 872 cycles et 176 640 trames audio. Journaux mmu-hardware-slots-control.log et mmu-hardware-slots-candidate.log. La restauration complète des performances historiques n'est pas acquise.

- [x] Examiner et corriger l'état de détection des recouvrements matériels.
  - [x] Modifier `Sh4.FastMmu.cs` : recalculer la détection des recouvrements lors du remplacement d'une entrée matérielle plutôt que conserver indéfiniment un indicateur ancien ; ne compter que les entrées matérielles encore valides. Conserver la détection multi-hit pour chaque accès concerné.
  - [x] Modifier ce relevé après les tests MMU existants et le contrôle Taxi 2, conserver seulement si correct et bénéfique.

- [x] Modifier `tests/RetroMediaLab.Chips.Tests/SegaEmu/Dreamcast.Memory.Tests.cs`, test existant `FastTlbDuplicateHardwareTranslationsRetainTheirPhysicalSlots` : vérifier que le drapeau de recouvrement est actif avec les deux entrées identiques, puis effacé après invalidation de l'une. Relancer uniquement le groupe FastTlb existant et le contrôle Taxi 2.

Après recalcul des recouvrements : 19,17 / 22,43 / 23,38 FPS ; PCM 0A3784E0…, 799 999 872 cycles, 200 VBlank/images et 176 640 trames audio, code de sortie 0. Journal mmu-overlap-candidate.log. Les 42 tests FastTlb passent avec l'assertion de disparition du recouvrement. Le gain supplémentaire sur l'index seul reste dans une dispersion possible ; le drapeau périmé est, lui, établi par le code et couvert par le test.

- [ ] Traiter le repli natif inutile des pages privilégiées.
  - [ ] Modifier `src/RetroMediaLab.Chips/CPU/Hitachi/SH4/Sh4.X64Recompiler.MainLoop.cs`, EmitRecentInstructionTranslation : conserver V, ASID, SH, masque et région ; autoriser une page PR privilégiée uniquement si SR.MD est actif, comme TranslateInstruction. Le code actuel renvoie systématiquement au résolveur pour PR<2, même en superviseur. Ne pas supprimer la vérification des droits.
  - [ ] Modifier ce relevé après contrôle PCM/cycles/FPS ; annuler ce candidat si aucun bénéfice validé.

Candidat de permission native retiré : 21,78 / 22,67 / 23,25 FPS, PCM/cycles conservés ; +1,1 % sur le précédent passage, insuffisant pour démontrer un bénéfice. Le fichier MainLoop est remis exactement dans son état initial.

- [ ] Réduire les décodages C# redondants du prédicat MMU commun.
  - [ ] Modifier `src/RetroMediaLab.Chips/CPU/Hitachi/SH4/Sh4.MmuCore.cs`, Match : lire les mots Data/Address de l'entrée directement, appliquer les mêmes masques V, taille, VPN, SH et ASID. Supprimer uniquement les appels successifs aux accesseurs triviaux de Sh4TlbEntry dans ce chemin très fréquent, sans changer l'ordre logique des contrôles ni MD/SV.
  - [ ] Modifier ce relevé avec les tests FastTlb et le même contrôle Taxi 2 ; retirer cette modification si elle ne bénéficie pas au Debug ou change le PCM/cycles.

Candidat de décodage direct dans Match retiré : 19,06 / 21,49 / 22,83 FPS, PCM et cycles identiques ; aucun bénéfice démontré face aux 22,43 FPS précédents. `Sh4.MmuCore.cs` est revenu exactement à son contenu initial. Les seules modifications MMU conservées sont l'index des emplacements matériels et la remise à jour du drapeau de recouvrement, avec le test autonome existant renforcé. La référence historique de 25,62 FPS n'est pas encore retrouvée ; aucune déclaration de résolution complète.

- [x] Supprimer `artifacts/emulation-cadence/Compare-Revisions.py` et le dossier temporaire `artifacts/emulation-cadence/references/diagnostic-revisions` après vérification de leur périmètre ; conserver les journaux, captures et savestate de la session.
- [x] Reconstruire `artifacts/emulation-cadence/Cadence.csproj` en Debug avec uniquement les corrections conservées, et consigner son résultat dans ce relevé.

Bilan de cette intervention :

| Taxi 2 PAL, Debug normal, SH-4/ARM7/DSP dynarec, D3D11 WPF synchrone sans OIT | Min / moyen / max FPS |
| --- | ---: |
| Témoin actuel sans correction MMU | 15,39 / 16,55 / 17,58 |
| Index des seuls emplacements matériels | 19,24 / 21,37 / 22,74 |
| Index et recalcul des recouvrements (code conservé) | 19,17 / 22,43 / 23,38 |

Ces passages gardent le PCM de référence, 799 999 872 cycles, 200 VBlank/images et 176 640 trames audio. La compilation finale Debug réussit sans erreur (`mmu-final-build.log`). Les 42 tests FastTlb réussissent (`mmu-fasttlb-tests.log`). Le comptage temporaire a nécessité de corriger un accès à un type interne dans le banc ; toute cette instrumentation est retirée. Les candidats de conservation de traduction, de permission native et de décodage direct sont annulés, leurs lignes précédentes restent non cochées pour ne pas les présenter comme des corrections conservées.

Le script historique et son dossier d'extraction diagnostic-revisions ont été supprimés ; journaux, captures, sources de référence Flycast et sauvegarde jouable conservés. Aucun changement dans le plan d'optimisation, aucun commit et aucun agent local actif. La récupération complète de la référence historique reste non validée ; ces résultats ne sont pas un bilan de l'application entière ni d'autres configurations.

### Surcoût MMU restant — diagnostic du cache logiciel

- [ ] Examiner la cause des 315 796 résolutions Windows CE déjà observées.
  - [ ] Modifier temporairement `artifacts/emulation-cadence/Program.cs`, dans le diagnostic MMU_CHAINS existant, pour publier après mesure le nombre de traductions logicielles actives valides/invalides ; exécuter uniquement Taxi 2 sur le protocole conservé et enregistrer le journal `mmu-software-cache.log`.
  - [ ] Restaurer exactement Program.cs et supprimer sa copie temporaire après l'essai.
  - [ ] Modifier ce relevé avec le résultat et la cause établie avant d'appliquer une correction supplémentaire.

Diagnostic logiciel terminé : `MMU_CHAINS,entries=64,buckets=64,max=1,invalid=0`. Il ne s'agit pas d'une saturation à 65 536 entrées ni de chaînes de hachage longues. Passage : 22,20 / 22,84 / 23,53 FPS, PCM et cycles de référence ; journal mmu-software-cache.log. Program.cs restauré exactement et copie temporaire supprimée.

- [ ] Vérifier l'éviction logicielle avec le parcours UTLB corrigé.
  - [ ] Modifier `Sh4.FastMmu.cs`, SynchronizeUnifiedFastCore : ne pas retirer l'ancienne identité logicielle pour un remplissage Windows CE ; conserver le retrait de l'identité entrante et toutes les invalidations matérielles. Ce candidat est réexaminé avec mesure du contenu du cache, car le premier essai était dominé par le parcours intégral désormais corrigé.
  - [ ] Modifier temporairement Program.cs pour publier la taille et la validité du cache après mesure ; restaurer le fichier et supprimer sa copie dans finally.
  - [ ] Modifier ce relevé avec le résultat et conserver uniquement si le fonctionnement et le bénéfice sont validés.

Candidat d'éviction annulé : cache logiciel passé à 442 entrées, 391 seaux occupés, chaîne maximale 4, aucune entrée invalide ; 19,09 / 20,06 / 20,86 FPS, PCM/cycles conservés. Le retrait systématique de l'ancienne identité a été restauré. Journal mmu-software-eviction.log ; Program.cs restauré dans finally.

- [ ] Réduire le coût de la mise à jour URC sans modifier son comportement.
  - [ ] Modifier `src/RetroMediaLab.Chips/CPU/Hitachi/SH4/Sh4.CacheAndTlbController.Contracts.cs` : exposer en interne une référence au mot MMUCR du tableau Registers existant, via GetRegisterIndex(MmuControlAddress), sans nouvelle copie ni cache.
  - [ ] Modifier `Sh4.MmuCore.cs`, LookupFull : obtenir cette référence une fois, lire le mot, calculer URC/URB avec le code inchangé puis écrire au même emplacement. GetValue/SetValue ne font actuellement que cet accès au tableau (Sh4.HardwareRegisters.cs, lignes 249–253) ; conserver tous les autres chemins et effets de l'écriture invitée WriteMmuControl.
  - [ ] Exécuter le groupe FastTlb existant et le même protocole Taxi 2 ; écrire les résultats ici, retirer le candidat s'il n'est pas bénéfique ou change PCM/cycles.

### Report ciblé des corrections validées sur les versions intermédiaires

- [x] Vérifier l'applicabilité : Sh4.FastMmu.cs est identique entre b895c91 et HEAD avant les corrections locales ; les deux corrections validées s'y reportent directement. Dans 79238f5, il n'existe ni parcours UTLB matériel dans FindEntry ni indicateur de recouvrement : le report n'est pas applicable. Remplacer son architecture par celle de 4.3 ne serait pas le même correctif. Aucun benchmark de patch vide ne sera lancé.
- [x] Créer une extraction temporaire b895c91 sous artifacts/emulation-cadence/references/targeted-mmu, y appliquer uniquement le diff validé Sh4.FastMmu.cs ; compiler et enregistrer le relevé dans la session Taxi 2 existante sans modifier les sources du worktree.
- [x] Compléter ce relevé avec FPS/PCM/cycles et conclusions, puis supprimer le script et l'extraction temporaires.

Contrôle b895c91 non corrigé (report initial ignoré par git apply depuis le sous-dossier ; erreur détectée par comparaison du fichier avant conclusion) :

```text
PCM,0A3784E044A8157A37C7FE1D0F24654855613B88649A5FC9F28A62B780A8359B
FPS,17.89,18.34,18.66,200,176640
EMULATION,appels=200,vblank=200,cycles=799999872,cpu=200,gpu=0,secondes=10.906865,vblank/s=17.89/18.34/18.66
```

Résultat b895c91 + corrections validées uniquement :

```text
PCM,0A3784E044A8157A37C7FE1D0F24654855613B88649A5FC9F28A62B780A8359B
FPS,20.78,22.07,23.17,200,176640
EMULATION,appels=200,vblank=200,cycles=799999872,cpu=200,gpu=0,secondes=9.0628981,vblank/s=20.78/22.07/23.17
```

Comparaison ciblée terminée (Debug normal, SH-4/ARM7/DSP dynarec, D3D11 WPF synchrone sans OIT, Taxi 2 PAL 50 Hz, même état/entrées, 50 chauffe puis 200 mesurées en dix fenêtres de vingt) :

| Sources | Avant correction, FPS moyens | Avec les deux corrections validées, min / moyen / max |
| --- | ---: | ---: |
| 79238f5 | 5,90 (historique) | Non applicable : ni parcours UTLB matériel dans FindEntry ni drapeau de recouvrement dans cette version |
| b895c91 | 17,36 (historique) ; **18,34** (témoin de cette session) | **20,78 / 22,07 / 23,17** |
| Worktree actuel | 19,16 (historique) ; 16,55 (témoin de l'intervention précédente) | **19,17 / 22,43 / 23,38** (relevé déjà disponible, non relancé) |

Le vrai report sur b895c91 produit un gain brut de 20,34 % face au témoin contemporain. PCM 0A3784E044A8157A37C7FE1D0F24654855613B88649A5FC9F28A62B780A8359B, 799 999 872 cycles, 200 VBlank et publications CPU, 176 640 trames audio par canal, sortie 0. Cache applicatif initial identique C1A555… pour les deux nouveaux passages. Le fichier corrigé de l'extraction a été comparé octet par octet avant la seconde compilation et après l'essai : SHA-256 325FD69C2CAFBA61D1266E22FC11374A985AB81AE464E75E4B1251218EA30CAA, identique au FastMmu validé du worktree. Les autres sources proviennent exclusivement de b895c91. Le candidat URC non validé n'a pas été reporté.

Conclusion limitée : b895c91 corrigé ne retrouve pas 25–27 FPS et rejoint les résultats actuels (22,07 contre 22,43, écart d'environ 1,6 %, dans la dispersion déjà constatée). Ces mesures ne montrent pas une baisse due aux changements postérieurs à b895c91 une fois ces deux corrections appliquées. La condition demandant une recherche des changements ultérieurs si l'ancienne version corrigée retrouvait 25–27 FPS n'est pas satisfaite : aucune campagne supplémentaire ni correctif de production ajouté. Le surcoût restant demeure à expliquer ; il n'est pas attribué arbitrairement à un autre composant.

Journaux conservés : b895-mmu-control.log, b895-mmu-corrected-build.log et b895-mmu-corrected.log. Le premier report ignoré par git apply a été détecté et reclassé en témoin ; ses chiffres ne sont pas présentés comme une correction. Aucune source du worktree ni tâche du plan original n'a été modifiée pendant cette comparaison.

### Analyse demandée — d7e1e694f (25,62 FPS) → b895c91 corrigé

- [ ] Documenter les différences FPU natives/interprétées et leurs coûts dans cette section, avec fichiers et méthodes.
- [ ] Documenter les changements SHIL/SSA et leurs conséquences sur le code généré, sans supprimer les effets FPSCR.
- [ ] Documenter les changements MMU, scheduler et chemins communs de l'intervalle ; distinguer corrections matérielles et coûts évitables.
- [ ] Classer les causes établies dans le code et les hypothèses restant à profiler ; ne lancer aucun benchmark ni appliquer de correctif pendant cette analyse.

Constats source avant mesure vectorielle :
- `Sh4.X64Recompiler.cs/GenerateTypedFloatingOpcode` conserve une émission native scalaire avec branches exceptionnelles ; il n'y a pas de repli systématique de toutes les opérations FPU. Les rechargements `ReloadAfterProtectedCall` sont après le callback exceptionnel et sautés par le chemin normal.
- `Sh4.ShilCanonical.cs/Execute_fipr, Execute_ftrv` étaient déjà des callbacks avant e966940, comme les callbacks canoniques Flycast (`core/hw/sh4/dyna/shil_canonical.h`, sections fipr/ftrv). Leur contenu devient cependant beaucoup plus lourd : classification DN/NaN/Inf de huit opérandes par produit scalaire, quatre appels pour FTRV, publication FPSCR. Ne pas décrire ce changement comme le remplacement d'un FTRV natif auparavant présent.
- `Sh4.XbyakBaseCompiler.cs/GenerateTypedFloating` ajoute contrôles d'opérandes et publication MXCSR/FPSCR sur le chemin normal. `EmitScalarInstructionWithStatus` possède déjà avant e966940 un traitement MXCSR pour les anciens chemins protégés : son coût ne peut pas être imputé intégralement à e966940. Flycast xbyak_base.h émet directement addss/subss/mulss/divss ; cette simplicité ne remplace pas la correction des indicateurs matériels manquants.
- `Sh4.SsaOptimizer.cs` traite maintenant HasFpscrEffects comme barrière dans propagation, élimination des morts et alias ; `Sh4.SsaRegisterAllocator.cs/NeedsWriteBack` force la matérialisation avant ces opérations. Coût potentiel dans les stores générés, distinct du travail de compilation. Supprimer ces barrières sans reconstruire l'état architectural des exceptions serait incorrect.
- `Sh4.Scheduler.cs/HandleCallback,Tick` ajoute copies d'Entry, génération et protection de réentrance pour éviter une référence invalidée par la croissance de List pendant le callback. Coût possible, correction mémoire à conserver. `AicaSoundGenerator.Mixer.cs/ReadCddaSample` ajoute un appel par sample ; RTT remplace au contraire les écritures virtuelles/masquées par des segments contigus, donc aucune preuve source d'une régression RTT systématique.

- [ ] Mesurer la fréquence et le temps cumulé vectoriels en un seul passage.
  - [ ] Modifier temporairement `Sh4.ShilCanonical.cs` et `Sh4.Interpreter.Fpu.cs` pour compter et chronométrer FIPR/FTRV canoniques et protégés ; modifier temporairement Program.cs pour remettre les compteurs à zéro après chauffe et publier appels/temps après mesure. Copier les versions exactes avant modification.
  - [ ] Créer le journal `session/sega/dreamcast/taxi-2/logs/fpu-vector-cost.log` avec le protocole Taxi 2 conservé, sans comparer ses FPS instrumentés aux benchmarks normaux.
  - [ ] Restaurer les trois sources dans finally, reconstruire le banc sans instrumentation, supprimer les copies temporaires, puis consigner les temps et décider si une optimisation vectorielle se justifie.

Mesure vectorielle demandée :

```text
VECTOR_COST,frequency=10000000,VectorFiprCalls=0,VectorFiprTicks=0,VectorFtrvCalls=325423,VectorFtrvTicks=3052364,ProtectedFiprCalls=0,ProtectedFiprTicks=0,ProtectedFtrvCalls=0,ProtectedFtrvTicks=0
PCM,0A3784E044A8157A37C7FE1D0F24654855613B88649A5FC9F28A62B780A8359B
EMULATION,appels=200,vblank=200,cycles=799999872,cpu=200,gpu=0,secondes=8.994670900000001,vblank/s=20.99/22.24/23.18
```

Résultat vectoriel exploitable : FIPR=0 ; FTRV canonique=325 423 appels (1 627,115/image), 3 052 364 ticks à 10 MHz = 305,2364 ms, soit 1,526182 ms/image et 3,39 % des 8,9946709 s mesurées. Aucun appel protégé/interprété de FIPR ou FTRV. Les temps comprennent le chronométrage et les éventuelles désordonnancements hôte ; ils ne sont pas un temps CPU exclusif. Même une suppression irréaliste de tout ce temps ne suffirait pas à combler 12–14 %. Pas de modification SIMD sur ce constat. Les trois sources sont restaurées et le banc est reconstruit sans instrumentation (fpu-vector-cost-restored-build.log).

Contrôles FPU : les bits d'activation FPSCR sont stables entre écritures explicites, mais ne figurent pas dans un contrat de spécialisation de bloc déjà vérifié ici. Hoister un test en supprimant simplement les suivants serait incorrect si le bloc est réutilisé avec d'autres activations. De même, un opérande peut emprunter le chemin protégé sans lever d'exception ; ses gardes suivantes ne peuvent pas être supprimées sur la seule foi du premier passage. Aucune suppression de garde ni de barrière SSA sur ces hypothèses.

- [ ] Identifier le poids des chemins FPU scalaires avant modification.
  - [ ] Créer un profil d'échantillonnage du banc existant dans `session/sega/dreamcast/taxi-2/logs/fpu-current.nettrace`, avec le même protocole ; écrire ses rapports inclusif/exclusif dans les fichiers fpu-current-top-*.txt. Ne pas utiliser les FPS instrumentés comme un gain.
  - [ ] Modifier cette section avec les fonctions effectivement coûteuses et les limites de l'attribution du code natif généré ; retirer la trace brute après conservation des rapports.

Complément sur les sauvegardes : `Sh4.X64Recompiler.Registers.cs/SaveXmmRegisters,RestoreXmmRegisters` retournent déjà immédiatement sous Windows ; aucune sauvegarde complète XMM par callback à retirer sur la configuration mesurée. `BeginOperation` n'émet une écriture FPSCR que si ce registre est effectivement alloué ; son test en C# est réalisé lors de la compilation du bloc. Ne pas l'assimiler à un coût d'appel managé par instruction exécutée.

Le profil .NET demandé est conservé sous forme de rapports `fpu-current-top-exclusive.txt` et `fpu-current-top-inclusive.txt`. Limite : échantillonnage de temps mural de tous les threads, attentes incluses ; le code dynarec reste majoritairement attribué à MainLoop sans ventilation des instructions natives. Les pourcentages globaux de threads en attente ne sont donc pas des pourcentages CPU du SH-4, et ne prouvent pas que les gardes FPU ou SSA sont la cause des 12–14 %. Aucune suppression de garde ni de restauration architecturale n'est justifiée par ce profil. La trace brute est retirée après conservation de ces rapports.

Le diff confirme une différence concrète supplémentaire entre d7e1e694f et b895c91 : LookupFull incrémente maintenant URC même en FastMmu (correction nécessaire pour Windows CE). Le candidat d'accès direct au même registre MMUCR, déjà présent avant cette analyse et couvert par les 42 tests FastTlb, n'a toujours pas de validation FPS non instrumentée. Sa validation suit maintenant les constats FPU ; aucune autre modification n'est ajoutée.

Candidat URC évalué puis retiré : 18,86 / 21,77 / 23,92 FPS, PCM/cycles conservés, aucun gain établi face aux contrôles précédents. Les deux fichiers MMUCR sont restaurés ; aucune optimisation MMU expérimentale supplémentaire n'est conservée.

### SSA — report borné des publications sur le chemin protégé

- [ ] Modifier `Sh4.SsaRegisterAllocator.cs` : capturer les allocations sales avant l'opération suivante d'une séquence FPU scalaire ; émettre leurs écritures sur le chemin protégé sans modifier la métadonnée du chemin normal ; ne pas réutiliser les allocations déjà évincées. Permettre le report de EndOperation uniquement dans ces séquences, sans retirer les barrières de NeedsWriteBack ni celles de l'optimiseur.
- [ ] Modifier `Sh4.X64Recompiler.cs` : activer ce report seulement entre deux opérations scalaires HasFpscrEffects consécutives, jamais pour FIPR/FTRV ; publier le point de reprise avant le callback protégé. À la fin de la séquence, conserver la publication normale existante.
- [ ] Ajouter temporairement dans `Dreamcast.Boot.Tests.Current.Core.cs` un test machine synthétique des effets antérieurs : opération native suivie d'un repli non piégeant (subnormal DN=1) puis d'une faute FPU activée ; comparer interpréteur/dynarec et les registres de faute. Exécuter également les tests FPU préexistants ciblés.
- [ ] Mesurer Taxi 2 sur le même protocole et documenter PCM/cycles/FPS ; annuler entièrement ce candidat sans bénéfice validé.
- [ ] Supprimer le test temporaire et ses copies sources après validation ; reconstruire le banc sans instrumentation. Conserver les tests préexistants et les journaux.

Candidat SSA annulé : 14 cas ciblés réussis, PCM/cycles conservés sur Taxi 2, mais 18,73 / 19,65 / 20,48 FPS contre 19,03 / 21,21 / 22,23 pour le témoin immédiatement restauré. Aucune amélioration démontrée ; les deux sources sont revenues exactement aux copies précédant ce candidat, ainsi que le fichier de tests. Les journaux ssa-cold-tests.log, ssa-cold-candidate.log et ssa-cold-control.log sont conservés.

- [ ] Créer un profil CPU natif AMD uProf du même banc sous `session/sega/dreamcast/taxi-2/logs/uprof-fpu-current` en utilisant la commande collect --config tbp documentée dans l'installation AMD (bin/Help/text/AMDuProf_Collect_Help.txt). Ne profiler que le processus lancé, pas tout le système.
- [ ] Générer le rapport natif détaillé et consigner les fonctions/limites observées avant toute nouvelle optimisation ; nettoyer les copies SSA temporaires et reconstruire le projet de tests sans le test temporaire.

Profil CPU natif obtenu avec AMD uProf 6.0 : après correction de l'élévation requise et des arguments contenant des espaces, le banc exécute bien 200 images avec PCM/cycles de référence. Rapport `uprof-fpu-current/AMDuProf-dotnet-TBP_Dec-04-2026_00-38-24/report.csv`. Temps CPU échantillonnés sur toute l'exécution, démarrage compris : FindEntryByPageSize 0,600 s, LookupFast 0,465 s, GetCodeByVirtualAddress 0,344 s, Match 0,281 s, get__registers 0,230 s, CalculateInnerProduct 0,216 s, LookupFull 0,211 s. Pas de callstack : ne pas les présenter comme des coûts inclusifs de la fenêtre seule. Le premier profil lancé avec chemins tronqués n'a pas exécuté le banc et reste exclu des conclusions.

### Invalidation Windows CE — traduction native et logicielle conjointes

Le premier candidat ne préservait que le cache logiciel : la page native de l'ancienne identité était toujours effacée. La tentative n'avait donc pas traité les deux structures liées. Le nouveau candidat ne préserve l'ancienne identité que si elle provenait déjà du résolveur Windows CE, jamais lorsqu'une véritable entrée matérielle est remplacée. L'identité entrante reste invalidée avant publication ; TI/reset/restauration/ASID et les protections restent inchangés.

- [ ] Modifier `Sh4.FastMmu.cs/SynchronizeUnifiedFastCore` : lire la provenance de l'ancienne case avant de la remplacer ; conserver ensemble son cache logiciel et sa traduction native uniquement pour un remplissage logiciel remplaçant une ancienne entrée logicielle. Préserver toutes les invalidations matérielles et de l'identité entrante.
- [ ] Exécuter les tests FastTlb existants puis le contrôle Taxi 2, conserver seulement si PCM/cycles et bénéfice validés ; sinon restaurer uniquement ce candidat.
- [ ] Consigner le résultat et retirer les copies expérimentales SSA restantes ; reconstruire le projet de tests sans test temporaire.

Candidat de conservation conjointe annulé : 16,43 / 16,93 / 17,49 FPS, PCM/cycles conservés ; aucun gain. Les invalidations précédentes sont restaurées. Le profil cible maintenant une différence de politique identifiable dans `LookupForDynarec` : depuis e966940, le cache natif n'admet que PR=3 et D=1. Les autres lectures pourtant autorisées repassent systématiquement par le résolveur. La table historique ne stockait que la page physique ; les contrôles matériels ajoutés ont donc réduit sa couverture.

### Cache natif — conserver les droits au lieu d'exclure les pages

- [ ] Créer `Sh4.NativeTranslation.Constants.cs` avec les indicateurs internes valides/utilisateur/écriture dans les bits libres d'une page physique alignée sur 4 Kio ; aucun nouveau tableau ni état sérialisé.
- [ ] Modifier `Sh4.Mmu.Contracts.cs/LookupForDynarec` pour publier ces droits après traduction autorisée, et `Sh4.MmuCore.cs/Initialize` pour marquer les pages directes P1/P2 comme réservées au superviseur. Conserver l'exclusion des pages 1 Kio, ASID/SH et toutes les invalidations.
- [ ] Modifier `Sh4.X64Recompiler.Memory.cs/GenerateMmuLookup` et `Sh4.X86Compiler.Opcodes.cs/GenerateMmuLookup` pour vérifier l'accès demandé et SR.MD sur un hit, puis retirer les indicateurs avant de former l'adresse physique. Sur refus, reprendre le résolveur existant afin de produire la faute matérielle exacte.
- [ ] Modifier le test autonome existant FastTlbWritesRespectProtectionAndDirty pour vérifier les indicateurs représentés en plus des mêmes permissions et erreurs ; ajouter temporairement au test machine synthétique des accès natifs primés avant un changement de privilège, des écritures RO et dirty=0, comparer interpréteur/dynarec.
- [ ] Exécuter uniquement ces tests et le protocole Taxi 2 conservé ; mesurer le bénéfice et PCM/cycles, annuler ce candidat sinon. Supprimer le test temporaire et les copies après utilisation ; garder les tests autonomes sans fichiers externes.

Précaution nécessaire avant validation du cache à droits : les pages nouvellement admises passaient auparavant par LookupFull, qui avance URC. Le chemin natif doit conserver cet effet pour ces pages. Ajouter un indicateur interne AdvanceUrc pour ces seules admissions (y compris une page physique zéro qui n'était pas représentable par l'ancien zéro sentinelle), et émettre exactement le calcul URC/URB de LookupFull sur leur hit. Les anciennes admissions PR=3/D=1 conservent leur chemin existant. Les adresses P1/P2 directes ne font pas de recherche UTLB et ne portent pas cet indicateur.

- [ ] Compléter `Sh4.NativeTranslation.Constants.cs` avec AdvanceUrc, `Sh4.CacheAndTlbController.Contracts.cs` avec le pointeur du MMUCR existant, et `Sh4.XbyakBaseCompiler.cs` avec l'émission native commune du calcul URC/URB ; conserver les registres hôtes autour de ce calcul sans callback.
- [ ] Appeler ce calcul dans les deux émetteurs après autorisation d'un hit portant AdvanceUrc ; utiliser des sauts relatifs longs dans la séquence de lookup agrandie pour éviter un dépassement de déplacement court.

- [ ] Ajouter le test autonome `FastTlbPermissionChangeDropsNativeCacheRights` dans `Dreamcast.Memory.Tests.cs` : mettre en cache une page RW, modifier la même entrée en RO, vérifier l'effacement de la cache puis la nouvelle admission sans droit d'écriture ; invalider V et vérifier disparition et TlbMiss. Il couvre explicitement le changement de permissions demandé, sans ROM/fichier/DLL externe.

Premier passage du cache à droits : 19,92 / 21,66 / 22,66 FPS, PCM de référence, 799 999 872 cycles, 200 images/VBlank, 176 640 trames audio. Les 43 tests FastTlb et 10 cas machine passent, mais aucun gain démontré sur ce passage. Le candidat reste non validé, pas présenté comme acquis.

- [ ] Modifier temporairement `Sh4.Mmu.Contracts.cs/LookupForDynarec` pour compter les résolutions par région virtuelle et Program.cs pour publier les comptes après les 200 images ; remettre à zéro après chauffe, restaurer les deux fichiers dans finally et reconstruire le banc.
- [ ] Enregistrer les comptes dans `native-access-cache-regions.log` et les interpréter avant tout élargissement de couverture P3 ; ne pas utiliser les FPS instrumentés comme un gain.

Instrumentation consolidée demandée : partitionner les appels mémoire au résolveur (région P3/P4 exclue, case native vide, droit d'écriture refusé, privilège refusé, autre), compter les pages 1 Kio rencontrées pendant ces appels, admissions refusées faute de récente/ASID et les invalidations (UTLB, ASID, purge). Compter séparément les recherches de code par VA et les motifs du raccourci d'instruction manqué. Les motifs de non-admission et invalidations sont des compteurs complémentaires, pas des catégories exclusives des appels mémoire. Un seul passage, puis restauration exacte des sources et du banc dans finally.

Compteurs consolidés demandés (200 images, exécution instrumentée) :

```json
{
  "MemCalls": 2568891,
  "MemRegion0": 421346,
  "MemRegion1": 0,
  "MemRegion2": 2009,
  "MemRegion3": 0,
  "MemRegion4": 0,
  "MemRegion5": 0,
  "MemRegion6": 0,
  "MemRegion7": 2145536,
  "MemP3Excluded": 0,
  "MemP4Excluded": 2145536,
  "MemEmptyCache": 423355,
  "MemWriteDenied": 0,
  "MemModeDenied": 0,
  "MemOther": 0,
  "MemOneKiB": 0,
  "AdmissionNoRecent": 210515,
  "AdmissionOneKiB": 0,
  "AdmissionWrongPage": 26792,
  "AdmissionAsid": 0,
  "AdmissionEligible": 2331574,
  "UtlbInvalidateCalls": 631718,
  "UtlbInvalidatePages": 2487503,
  "UtlbInvalidateNonzero": 117622,
  "SoftwareNodesRemoved": 315841,
  "NativeFlushFull": 0,
  "NativeFlushAsid": 9602,
  "WinCeResolved": 315841,
  "CodeCalls": 10093794,
  "CodeRegion0": 10070191,
  "CodeRegion1": 0,
  "CodeRegion2": 0,
  "CodeRegion3": 0,
  "CodeRegion4": 0,
  "CodeRegion5": 0,
  "CodeRegion6": 0,
  "CodeRegion7": 23603,
  "CodeOtherRegion": 23603,
  "CodeNoRecent": 186057,
  "CodeWrongPage": 9884134,
  "CodeInvalid": 0,
  "CodeSupervisorGuard": 0,
  "CodeAsid": 0,
  "CodeOther": 0
}
```

Interprétation du passage consolidé :
- Mémoire : 2 568 891 appels, dont P4 2 145 536 (83,52 %) et cases natives vides 423 355 ; aucun P3, aucun refus permission/privilège, aucune page 1 Kio. Ne pas élargir P3.
- Instructions : 10 093 794 recherches de code par VA, dont 9 884 134 sur une page différente de la récente et 186 057 sans récente. Les appels mémoire et les recherches d'instructions ne sont pas interchangeables.
- Invalidations : 631 718 appels UTLB, 2 487 503 cases visées, 117 622 non nulles ; 9 602 purges ASID et aucune purge complète.
- Le passage e966940 a remplacé, dans FlushAddressLookupTable(false), l'effacement de 8 192 cases (32 Mio de VA) par 524 288 cases (2 Gio de VA) : 9 602 × 524 288 × 4 = 20 136 853 504 octets écrits (18,75 Gio), au lieu d'environ 300 Mio auparavant. Conserver la correction de couverture, éviter l'effacement des cases jamais publiées.

Le candidat de permissions n'ayant pas de gain établi, il est retiré avant cette modification distincte. Les 53 cas réussis et le profil restent consignés ; aucune nouvelle couverture P3 n'est implémentée.

- [ ] Restaurer les fichiers du candidat native-access-cache depuis leurs copies exactes, retirer son fichier de constantes et le test temporaire ; conserver les autres modifications validées.
- [ ] Modifier `Sh4.FastMmu.cs` avec deux bornes de la plage de cases natives effectivement publiées, sans second cache ni allocation ; modifier LookupForDynarec pour mettre à jour ces bornes lors d'une publication.
- [ ] Modifier FlushAddressLookupTable : en purge ASID, effacer la plage bornée entière puis réinitialiser ses bornes ; en purge complète/reset/restauration, conserver l'effacement intégral des 2 Gio de VA. Toute invalidation ponctuelle conserve des bornes éventuellement trop larges, jamais trop étroites.
- [ ] Modifier le test autonome FastTlbAsidFlushIncludesTranslationsAboveThirtyTwoMiB pour remplir la table par le véritable chemin LookupForDynarec, notamment au-dessus de 32 Mio, puis vérifier leur disparition et la conservation des régions directes. Ne pas injecter artificiellement une case hors du mécanisme de publication désormais suivi.
- [ ] Exécuter les tests MMU existants et mesurer Taxi 2 sur le protocole identique ; documenter le gain ou annuler uniquement cette modification.

Précision demandée sur la dispersion : utiliser un bitmap des indices publiés et un tableau des seuls groupes non vides, plutôt que les bornes min/max. Deux pages éloignées provoquent deux effacements, pas celui de l'intervalle. Les tableaux sont alloués une fois au premier remplissage ; aucun objet ni allocation par purge. Les invalidations ponctuelles peuvent laisser un bit conservateur jusqu'à la purge ASID, mais aucune case publiée n'est oubliée.

- [x] Créer `Sh4.NativeTranslationInvalidation.cs` : bitmap de publication, indices des groupes actifs, enregistrement sans doublon et purge des seules cases enregistrées. Les groupes utilisent la largeur native de ulong (64 bits), sans valeur de temporisation ou de matériel inventée.
- [x] Raccorder ce suivi à LookupForDynarec et FlushAddressLookupTable ; maintenir la purge complète intégrale et la conservation des régions directes.

### Purge ASID des seules entrées publiées — premier contrôle

- [x] Créer `Sh4.NativeTranslationInvalidation.cs` et raccorder le suivi par bitmap et groupes actifs.
- [x] Modifier le test existant pour publier réellement trois pages dispersées, vérifier la purge ASID et préserver les régions directes. Les 42 tests FastTlb passent.
- [x] Mesurer le candidat : Debug normal, SH-4/ARM7/DSP dynarec, Direct3D 11 WPF synchrone, sans OIT, Taxi 2 PAL, même état, 50 appels de chauffe puis 200 mesurés en dix fenêtres de 20.

| Passage | FPS min / moyen / max | PCM | Cycles SH-4 |
|---|---|---|---|
| Purge des entrées publiées | 22,80 / 24,37 / 25,32 | 0A3784E044A8157A37C7FE1D0F24654855613B88649A5FC9F28A62B780A8359B | 799999872 |

200 VBlank et 200 publications CPU, 176640 trames audio par canal. Capture finale : B7167F26D98C91A4B47CD6ADF6B5A5DE9D9E958E1B9CD9705CF04549B9B69E5A. Journal `asid-published-pages-candidate.log`. Comparaison immédiate encore nécessaire ; ce passage seul ne démontre pas le gain.

- [x] Modifier temporairement `Sh4.Mmu.Contracts.cs` pour restaurer son contenu exact antérieur au candidat, construire le banc et consigner le contrôle dans `asid-published-pages-control.log` ; restaurer le candidat dans finally.
- [x] Reconstruire le banc avec le candidat restauré, mesurer une seconde fois dans `asid-published-pages-repeat.log`, puis consigner la comparaison et la décision.

Contrôle immédiat avec le fichier `Sh4.Mmu.Contracts.cs` antérieur restauré temporairement : **19,66 / 21,20 / 22,38 FPS**, journal `asid-published-pages-control.log`. Le premier candidat est 14,95 % plus rapide en moyenne que ce contrôle. Même PCM, même capture finale B7167F26…, mêmes cycles et mêmes compteurs. Le fichier candidat est restauré après le contrôle ; une seconde mesure est en cours. Les bornes min/max initialement proposées ci-dessus sont abandonnées au profit du suivi précis des pages dispersées demandé par l'utilisateur.

### Résultat de la comparaison immédiate

| Configuration de purge ASID | FPS minimum | FPS moyen | FPS maximum |
|---|---:|---:|---:|
| Entrées publiées, premier passage | 22,80 | 24,37 | 25,32 |
| Effacement complet antérieur, contrôle intercalé | 19,66 | 21,20 | 22,38 |
| Entrées publiées, second passage | 21,72 | 24,36 | 25,67 |

Les deux passages du candidat encadrent le contrôle : +14,95 % et +14,91 % en moyenne. La modification est conservée. Ce sont les FPS de la machine Dreamcast complète SegaEmu avec présentation RML WPF dans le banc, Debug normal, dynarecs SH-4/ARM7/DSP, D3D11 synchrone sans OIT, pas les FPS du seul SH-4 ni ceux de l'interface RML complète.

Les trois passages ont exactement les mêmes empreintes PCM et PNG, 799999872 cycles SH-4, 200 VBlank, 200 images CPU et 176640 trames audio par canal. Journaux `asid-published-pages-{candidate,control,repeat}.log`. Les ressources de cache shaders initiales sont restaurées dans finally après chaque passage. Le banc est finalement reconstruit avec le candidat.

Précautions conservées : aucune permission retirée, aucune couverture MMU réduite, aucune modification P3, purge intégrale lors du reset/restauration, suivi conservateur des invalidations ponctuelles. Aucune allocation par purge ; deux tableaux alloués une fois au premier remplissage. Les 42 tests FastTlb passent.

La moyenne historique de 25,62 FPS n'est pas encore retrouvée dans ces passages (24,36–24,37). Ne pas présenter la récupération complète comme acquise. Le fichier du plan d'optimisation n'a pas été modifié.
