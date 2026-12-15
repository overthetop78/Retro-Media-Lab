# Virtua Cop 2 PAL : attente SCDQ et validation du pistolet

Relevé consolidé le 15 décembre 2026. Référence Git : `6c5da781f97bb04f61b70b503a30b0ab01f0aebf`, puis worktree de finalisation SMPC avec la correction limitée de `CheckIdle()`. Aucun ajustement de période SCDQ ou de coût CS2 appliqué.

## État du problème

Virtua Cop 2 PAL retourne au lecteur CD du BIOS sans atteindre une scène jouable. Ce défaut était déjà documenté dans `ae54dc7f9`, avant les modifications SMPC. Il n'est pas attribué au latch externe ni corrigé dans le lot SMPC.

Le code Saturn exécuté utilise `CPU/Hitachi/SH2/Sh2Core` et `Sh2Interpreter`, et non directement le moteur réorganisé dans `CPU/Hitachi/SH7095`.

## Reproduction

- Image : `G:\Retro\Consoles\SEGA\Saturn\Virtua Cop 2 v1.000 (1996)(Sega)(PAL)[!]\Virtua Cop 2 v1.000 (1996)(Sega)(PAL)[!].cue`.
- BIOS EUR original : `C:\Users\overt\AppData\Roaming\Retro Media Lab\Emulation\Machines\sega\Firmware\Sega Saturn BIOS (EUR).bin`, SHA-256 `96E106F740AB448CF89F0DD49DFBAC7FE5391CB6BD6E14AD5E3061C13330266F`. Aucun BIOS copié.
- BRAM initiale : référence du banc Saturn `Input.Saturn.VirtuaCop2.Gun.Initial.Backup.bin`.
- Séquence initiale : 300 images neutres, Return pendant 12 images, puis neutre. La cinquième attente échoue vers l'image 580. La séquence complète antérieure confirme le retour au BIOS ; aucun FPS de ce jeu n'est retenu.
- Piste de données MODE1/2048, signature Saturn et région E reconnues. Les 277 secteurs observés dans la trace initiale correspondent aux données utiles source, sans erreur de lecture. Ce contrôle ne certifie pas l'intégrité de toute l'image.

## Résultat de la trace

La routine `0x060491C4` lit HIRQ à `0x25890008` via `0x06042DFE`, attend `HIRQ & 0x0400` à `0x060491D8`, puis décide l'expiration à `0x060491F2`. R1 vaut `0x5F33` : le compteur atteint 24 372 tours avant le retour d'échec R0=1.

Les paramètres et réponses des commandes observées sont :

| Commande | CR1–CR4 écrits | CR1–CR4 retournés | HIRQ réponse |
| - | - | - | - |
| GetStatus | `0000 0000 0000 0000` | `0100 4101 0100 00AA` | `0x0BD1` |
| GetBufferSize | `5000 0000 0000 0000` | `0100 00C8 1800 00C8` | `0x0BD1` |
| GetSectorNumber | `5100 0000 0000 0000` | `0100 0000 0000 0000` | `0x0BD3` |

SCDQ est réellement généré, puis acquitté par une écriture SH-2 maître de `0xFBFF`, instruction `0x06042E36`. Aucun effacement prématuré n'est observé pendant l'attente défaillante.

| Cinquième attente | Avant correction CheckIdle | Après |
| - | -: | -: |
| Tours | 24 372 | 24 372 |
| Cycles entrée → décision | 465 992 | 463 431 |
| Durée calculée à 28 437 500 Hz | 16 386,532 µs | 16 296,475 µs |
| Horloge contrôleur à l'entrée | 11 586 363 µs | 11 586 363 µs |
| Horloge contrôleur à l'expiration | 11 602 746 µs | 11 602 657 µs |
| Prochain SCDQ observé | 11 602 772 µs | 11 602 772 µs |
| Expiration avant cet événement | 26 µs | 115 µs |

Les horloges contrôleur sont quantifiées par tranches. Les 16 639 µs initialement comparées à la période étaient l'intervalle depuis le précédent événement/acquittement, et non la durée de la nouvelle boucle seule. La différence de 2 561 cycles correspond exactement au cycle excédentaire des branches retardées prises par `CheckIdle()`. Sa suppression ne débloque pas le jeu.

Après correction : HIRQ=`0x0BD3`, masque d'interruption=`0xFFFF`, pause, FAD interne 171, piste 1/index 1, authentification 4, compteur périodique 49 655/50 000 à l'expiration. Le rapport Q initial observé est `410101000014000000AA`, avec FAD rapporté 170 distinct du FAD interne.

## Points établis et questions réservées à l'audit complet

- La pause utilise `PeriodicTiming=50000` et un incrément `timing*3`, soit 16 666,667 µs. Cela est compatible avec la limite normale de 16,7 ms des autres états du lecteur décrite dans les [corrections Sega de la section 3.3](https://antime.kapsi.fi/sega/files/Sattechs.pdf). Ne pas raccourcir cette période pour ce jeu.
- Le scheduler PAL transmet environ 6,390 µs par déciligne ; ses fractions sont conservées. L'arrondi calculé, environ −0,020 µs par seconde, n'explique pas l'expiration.
- Les 24 372 lectures HIRQ sont comptées comme des MOV.W d'un cycle, sans attente externe supplémentaire dans le chemin HLE observé. Les valeurs BCR1=`0x03F1`, BCR2=`0x00FC`, WCR=`0x5555`, ASR0=ASR1=`0x1FF01FF0` sont stockées ; leur présence ne prouve pas l'application de leurs délais.
- Le coût matériel complet dépend du bus externe, de son raccordement SCU/CD et des contraintes du pipeline. Aucune valeur de remplacement n'est déduite arbitrairement de l'écart de 115 µs.
- Pendant une commande/réponse, le code continue à mettre à jour Q et à publier SCDQ à l'échéance, tout en suspendant la réponse périodique CR1–CR4 jusqu'à une échéance ultérieure après lecture CR4. Ce comportement est décrit, pas certifié cycle par cycle.

Chemins à reprendre :

- `src/RetroMediaLab.Chips/CPU/Hitachi/SH2/Sh2.Interpreter.cs` : `Movwl()`, branches retardées et coûts de base.
- `src/RetroMediaLab.Chips/CPU/Hitachi/SH2/Sh2.Idle.cs` : correction des deux branches prises appliquée ; autres mécanismes hors de ce lot.
- `src/RetroMediaLab.Chips/CPU/Hitachi/SH2/Sh2.Bus.cs` : `Read16()`, `MappedMemoryReadWordNocache()` et `CheckWait()`.
- `src/RetroMediaLab.Emulation.Sega/Emulators/SegaEmu/Machines/Saturn/Hardware/Memory/Services/Saturn.Memory.Mapping.SH2.cs` : CS2 direct vers le bloc CD HLE, ou YGR lorsqu'il est présent.
- `src/RetroMediaLab.Emulation.Sega/Emulators/SegaEmu/Machines/Saturn/Hardware/CD/Block/Services/Saturn.Cd.Block.Timing.cs` : `Execute()`, `SetTiming()`, `GetTimeToNextSector()` (sans appelant dans src).
- Dans ce même dossier : `Saturn.Cd.Block.Command.cs`, `Saturn.Cd.Block.Register.Read.cs`, `Saturn.Cd.Block.Register.Write.cs` et `Saturn.Cd.Block.Subchannel.cs`.
- `src/RetroMediaLab.Emulation.Sega/Emulators/SegaEmu/Machines/Saturn/Saturn.Machine.cs` : `ChangeTiming()` et `ExecuteFrame()`.

Le détail du désassemblage, des budgets et des premiers relevés est conservé dans `docs/chips/Controllers/Hitachi/SMPC/Smpc.Organization.Validation.md`. Les DLL et traces de référence antérieures sont préservées pendant le diagnostic ouvert.

## Pistolet : validation restant à réaliser

Les tests isolés Debug/Release vérifient les paquets, les autorisations EXLE/DDR/IOSEL, le routage des deux ports et les compteurs/flag du VDP2. Ils ne constituent pas une validation en jeu.

Après résolution générique du démarrage, reprendre Virtua Cop 2 PAL avec des affectations explicites d'une souris hôte vers le pistolet émulé : calibration, précision de visée, tir/appui-relâchement, rechargement et deux joueurs sur les deux ports. Conserver plusieurs captures de véritable gameplay. L'ordre des impulsions de deux pistolets et la précision raster du latch restent également à vérifier.

Aucune scène jouable, calibration, acquisition physique complète ou session à deux joueurs n'est déclarée validée. Ce reste à faire n'autorise aucune correction spécifique au jeu dans le lot SMPC.
