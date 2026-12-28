# Référentiel FPS — AcornEmu et SegaEmu



## Méthode à réutiliser lors des prochains tests



1. Identifier le commit exact et les modèles effectivement pris en charge par les catalogues AcornEmu et SegaEmu. Créer le titre de la marque, de l’émulateur et de chaque machine avant de lancer sa mesure.

2. Une machine = un banc de test, dans son propre dossier machine. Aucun raccordement de banc entre machines. Réutiliser les bancs existants et les adapter au protocole ci-dessous si nécessaire ; ne pas prendre un ancien résultat obtenu avec une autre durée comme référence équivalente.

3. Conserver les builds de référence validés et identifiés par commit dans `artifacts/Tests_Machines/<Marque>/<Machine>/Reference/{Debug,DebugOptimized,Release}/`, les états dans `States/`, les résultats dans `Results/` et les captures dans `ScreenShots/`. Préserver les anciennes références utiles sans les écraser. Écrire les nouveaux builds dans `Current/{Debug,DebugOptimized,Release}/` du dossier de chaque machine. Réutiliser les builds compatibles sans les dupliquer ; ces références et états sont à conserver pour les futurs tests.

4. Réutiliser les états et captures existants lorsque leur scénario et leur compatibilité sont vérifiés ; conserver leurs chemins plutôt que les recréer ou les dupliquer. Utiliser directement les médias de `G:\Retro\` et les BIOS/ROM système d’AppData Retro Media Lab, sans copier ni modifier les originaux. Identifier les fichiers et leurs empreintes dans le scénario.

5. Charger les ROM BIOS/système et un logiciel externe ; privilégier un jeu lorsqu’il en existe un compatible. Une scène graphique effective est obligatoire : ni BIOS seul ni système au repos comme référence FPS. Charger le même état de référence compatible pour les six configurations. À défaut, utiliser le même démarrage et les mêmes entrées reproductibles ; conserver un état si le moteur le permet. Décrire le modèle, CPU, RAM, région, média, firmware et paramètres graphiques.

6. Après chargement du scénario, chauffer pendant **10 secondes réelles**, puis mesurer pendant **30 secondes réelles**, sans limite de FPS ni synchronisation verticale. Calculer `images réellement émulées / durée réelle mesurée`. Exclure chargement et chauffe ; ne pas compter les présentations de l’interface.

7. Mesurer un seul passage pour Debug Interpreter, Debug Dynarec, DebugOptimized Interpreter, DebugOptimized Dynarec, Release Interpreter et Release Dynarec. Répéter uniquement une mesure anormale ou incohérente. Vérifier le moteur réellement sélectionné et son activité ; signaler les replis et coprocesseurs non recompilés.

8. Écrire le résultat dans le tableau et son journal **immédiatement après chaque passage**, avant le suivant. `—` signifie non mesuré, `N/A` signifie effectivement non pris en charge ; un échec technique ne devient pas artificiellement `N/A`.

9. Pour la campagne MAJ 2, conserver la ligne Référence et remplacer la ligne `MAJ 1` par `MAJ 2` portant le commit courant. Renseigner chaque case immédiatement après son passage, dans l’ordre des colonnes. Commencer uniquement par la première machine affichée ; les suivantes attendent la décision utilisateur. Ne comparer que des protocoles et scénarios identiques.

Pour la campagne `MultiThread`, ajouter une ligne portant ce nom et le commit courant ; conserver les lignes historiques et écrire chaque résultat avant le passage suivant.



10. Fermer et libérer chaque cœur, processus et ressource possédés dans `finally`, et attendre leur arrêt effectif. Aucun commit sans autorisation.



## Hôte et version



- CPU : AMD Ryzen 7 5700X, 8 cœurs / 16 threads.

- RAM physique déclarée par Windows : 34 279 882 752 octets.

- GPU : NVIDIA GeForce RTX 4070 SUPER ; pilote 32.0.16.2140.

- Système : Windows 11 Professionnel, 10.0.26300, build 26300, hôte x64.

- SDK .NET : 10.0.401.

- Conditions de charge : charge hôte non maîtrisée, selon la consigne de poursuivre dans ces conditions. Les FPS et écarts restent indicatifs ; le gain causal des modifications ne peut pas être isolé de cette charge.

- En cas d’erreur sur une machine : suspendre la campagne, créer ou compléter un unique document Markdown portant le nom de la machine avec tous ses problèmes du code d’émulation, les diagnostics, les blocs de code avant/après et les validations successives, puis appliquer la correction avant toute reprise. Réutiliser ce même fichier pour chaque correction de la machine ; ne jamais créer un fichier par défaut ou par tentative.



Les lignes `Ancien` retiennent le meilleur relevé historique retrouvé par mode ; les scénarios et protocoles peuvent différer. Les commits indiqués sont ceux ayant enregistré ces résultats dans les documents sources liés.



## Relevés Astra 6.3

[Dynarec commun — gains, pertes et corrections](../chips/Common/Dynarec.Performances.md)

Pour chaque machine, les tableaux gardent les mesures de référence de la version retenue. Les lignes de 30 s suivent la chauffe de 10 s. Les séries à nombre de trames fixe mesurent séparément le premier passage et, lorsqu’il existe, le rejeu du même état avec le cache conservé. Comparer les moteurs sur une même ligne. Le détail des contrôles et les empreintes des bibliothèques figurent dans [Astra 6.3, section 8](../../Asrta6.3-correction.md#references).

Les deux séries Mega‑CD utilisent la vitesse normale (×1). Sur Dreamcast, les compteurs sont actifs et certaines images intermédiaires divergent. Les chiffres de cette machine restent diagnostiques. Un tiret indique une mesure absente.


## Acorn — AcornEmu



### BbcMicroModelA

[Historique des FPS et temps par circuit](Acorn/BBC%20Micro%20Model%20A/BBC.Micro.ModelA.Tests.FPS.md)



Scénario : **Elite (Acornsoft, 1984)**, BBC Micro Model A avec extension RAM 32 Kio, 6502 NMOS 2 MHz, PAL ; MOS 1.20 `os12.rom`, BASIC II `basic2.rom`, DFS 0.9H `Acorn DFS v0.9H [variant 2].rom` et caractères `saa5050` lus dans AppData. Lecteur 0 : `G:/Retro/Ordinateurs/Acorn/Acorn BBC/Disquettes/Simple Face [SSD]/Games/Elite (1984)(Acornsoft)/Elite (1984)(Acornsoft).ssd`. Chargement par le clavier émulé : `*DISC`, `*EXEC !BOOT`, choix N, Espace, lancement F0 puis vue F2 ; vol face à la planète Lave avec cockpit et étoiles. [Capture de la scène](../../../artifacts/Tests_Machines/Acorn/BBC%20Micro%20Model%20A/ScreenShots/Bbc.Micro.ModelA.Elite.Scene.F2.bmp). Contexte de départ : `States/Bbc.Micro.ModelA.Elite.json` du dossier machine.



| Tests | Commit | Debug Interpreter | Debug Dynarec | DebugOptimized Interpreter | DebugOptimized Dynarec | Release Interpreter | Release Dynarec |
|---|---|---:|---:|---:|---:|---:|---:|
| Ancien | 202e33ad6f | [59.630](../../machines/Acorn/BBC%20Micro/Model%20A/memory-extensions.md) | — | — | — | — | — |
| Référence | 36107b1f9 + worktree | 53.299 | 16.206 | 318.795 | 73.374 | 304.410 | 59.704 |
| MAJ 2 | 973acc91b | 54.324 | 21.653 | 313.658 | 138.495 | 324.398 | 132.031 |
| MultiThread | 8c0115b814 | 55.429 | 54.404 | 321.909 | 257.673 | 319.533 | 265.588 |
| Blocs 16 | 4d2393fa5 + worktree | 53.268 | 53.964 | 317.660 | 277.672 | 320.705 | 278.451 |
| Astra 6.3 · TimedDrive · ZDFS 0.90 · 10 s + 30 s | 40bec9730f + worktree | — | — | — | — | 359.023 | 322.387 |



### BbcMicroModelB

[Historique des FPS et temps par circuit](Acorn/BBC%20Micro%20Model%20B/BBC.Micro.ModelB.Tests.FPS.md)



Scénario : **Elite (Acornsoft, 1984)**, BBC Micro Model B 32 Kio, 6502 NMOS 2 MHz, PAL, VIA utilisateur et convertisseur analogique du Model B ; MOS 1.20 `os12.rom`, BASIC II `basic2.rom`, DFS 0.9H `Acorn DFS v0.9H [variant 2].rom`, caractères `saa5050` lus dans AppData. Lecteur 0 : `G:/Retro/Ordinateurs/Acorn/Acorn BBC/Disquettes/Simple Face [SSD]/Games/Elite (1984)(Acornsoft)/Elite (1984)(Acornsoft).ssd`. Chargement `*DISC`, `*EXEC !BOOT`, choix N, Espace, lancement F0 et vue F2 ; vol en vue gauche avec cockpit et étoiles. État de départ : `States/Bbc.Micro.ModelB.Elite.json`. [Capture de la scène](../../../artifacts/Tests_Machines/Acorn/BBC%20Micro%20Model%20B/ScreenShots/Bbc.Micro.ModelB.Elite.Scene.F2.bmp).



| Tests | Commit | Debug Interpreter | Debug Dynarec | DebugOptimized Interpreter | DebugOptimized Dynarec | Release Interpreter | Release Dynarec |
|---|---|---:|---:|---:|---:|---:|---:|
| Ancien | ae1840da98 | [59.380](../../chips/CPU/MOS/Mos6502/Mos6502.md) | — | — | — | [462.080](../../chips/CPU/MOS/Mos6502/Mos6502.md) | — |
| Référence | 36107b1f9 + worktree | 48.480 | 12.353 | 280.355 | 65.527 | 283.463 | 59.157 |
| MultiThread | 8c0115b814 | 54.109 | 52.343 | 307.110 | 110.073 | 308.538 | 104.140 |
| Astra 6.3 · ZDFS 0.90 · diagnostic · 300 trames | 40bec9730f + worktree | — | — | — | — | 281.450 | 229.350 |



### BbcMicroModelBPlus

[Historique des FPS et temps par circuit](Acorn/BBC%20Micro%20Model%20B%2B/BBC.Micro.ModelBPlus.Tests.FPS.md)



Scénario : **Elite (Acornsoft, 1984)**, BBC Micro Model B+ 64 Kio, 6502 NMOS 2 MHz, PAL, WD1770 et VIA utilisateur ; firmware `BBC B+ Acorn MOS v2.00 + BASIC II.rom`, `Acorn DFS v2.26 [variant 1] [1770].rom` et `saa5050` lus dans AppData. Lecteur 0 : `G:/Retro/Ordinateurs/Acorn/Acorn BBC/Disquettes/Simple Face [SSD]/Games/Elite (1984)(Acornsoft)[!BOOT]/Elite (1984)(Acornsoft)[!BOOT].ssd`. Chargement `*DISC`, `*RUN !BOOT`, choix N, Espace, lancement F0 et vue F2 ; vol en vue gauche avec cockpit et étoiles. État de départ : `States/Bbc.Micro.ModelBPlus.Elite.json`. [Capture de la scène](../../../artifacts/Tests_Machines/Acorn/BBC%20Micro%20Model%20B+/ScreenShots/Bbc.Micro.ModelBPlus.Elite.Scene.F2.bmp).



| Tests | Commit | Debug Interpreter | Debug Dynarec | DebugOptimized Interpreter | DebugOptimized Dynarec | Release Interpreter | Release Dynarec |
|---|---|---:|---:|---:|---:|---:|---:|
| Ancien | — | — | — | — | — | — | — |
| Référence | 36107b1f9 + worktree | 49.744 | 11.005 | 317.595 | 58.228 | 343.505 | 56.749 |
| Astra 6.3 · diagnostic · 300 trames | 40bec9730f + worktree | — | — | — | — | 311.292 | 184.566 |





### BbcMaster128

[Historique des FPS et temps par circuit](Acorn/BBC%20Master%20128/BBC.Master.128.Tests.FPS.md)



Scénario : **Elite (Acornsoft, 1986), édition locale [h5]**, BBC Master 128, 65C12 2 MHz, RAM 128 Kio, PAL, WD1770 ; `Acorn Master MOS 3.20 (128K).rom` et `saa5050` lus dans AppData. SSD : `G:/Retro/Ordinateurs/Acorn/Acorn BBC/Disquettes/Simple Face [SSD]/Games/Elite (1986)(Acornsoft)[h5]/Elite (1986)(Acornsoft)[h5].ssd`. Chargement `*DISC`, `*EXEC !BOOT`, choix N, Espace, lancement F0, vue gauche F2 ; cockpit et étoiles. État de départ : `States/Bbc.Master.128.Elite.json` du dossier machine, rechargé avant chaque passage, puis sélection du moteur mesuré. [Capture de la scène](../../../artifacts/Tests_Machines/Acorn/BBC%20Master%20128/ScreenShots/Bbc.Master.128.Elite.Scene.F2.bmp).



| Tests | Commit | Debug Interpreter | Debug Dynarec | DebugOptimized Interpreter | DebugOptimized Dynarec | Release Interpreter | Release Dynarec |
|---|---|---:|---:|---:|---:|---:|---:|
| Ancien | — | — | — | — | — | — | — |
| Référence | 36107b1f9 + worktree | 45.807 | 9.478 | 315.048 | 43.681 | 318.022 | 42.474 |
| Astra 6.3 · diagnostic · 300 trames | 40bec9730f + worktree | — | — | — | — | 291.956 | 114.847 |



### BbcMaster512

[Historique des FPS et temps par circuit](Acorn/BBC%20Master%20512/BBC.Master.512.Tests.FPS.md)



Scénario : Master 128 PAL, MOS 3.20/BASIC IV, carte 80186 10 MHz et 512 Kio, client Tube 1.01, WD1770 et souris Acorn. DOS Plus 2.1 (Gem Disc 1 v21.640, ADFS 640) puis GEM Paint depuis BBCMaster512-Disc2-GemApplications.img (DOS Plus 800). Tracé souris cyclique avec bouton gauche ; démarrage rejoué et calendrier initial 19/12/2026 00:00:00. Captures Paint.Stroke et Paint.Persist sous ScreenShots du banc.



| Tests | Commit | Debug Interpreter | Debug Dynarec | DebugOptimized Interpreter | DebugOptimized Dynarec | Release Interpreter | Release Dynarec |
|---|---|---:|---:|---:|---:|---:|---:|
| Ancien | — | — | — | — | — | — | — |
| Référence | 36107b1f9 + worktree | 22.667 | 2.312 | 124.552 | 7.661 | 149.145 | 6.650 |
| Astra 6.3 · contrôle hors jeu | 40bec9730f + worktree | — | — | — | — | — | — |



### BbcMasterTurbo

[Historique des FPS et temps par circuit](Acorn/BBC%20Master%20Turbo/BBC.Master.Turbo.Tests.FPS.md)



Scénario : Master 128 MOS 3.20 / BASIC IV, WD1770 et carte Turbo ADC06 (65C102 4 MHz, 64 Kio), ROM Acorn Master Turbo 65C102.rom ; Elite 1986 [h5], chargeur TubeElt, vol en vue gauche. Démarrage *DISC puis *EXEC !BOOT, reprise de la partie complète States/Bbc.Master.Turbo.Elite.json pour chaque passage ; capture ScreenShots/Bbc.Master.Turbo.Elite.Scene.F2.bmp.



| Tests | Commit | Debug Interpreter | Debug Dynarec | DebugOptimized Interpreter | DebugOptimized Dynarec | Release Interpreter | Release Dynarec |
|---|---|---:|---:|---:|---:|---:|---:|
| Ancien | — | — | — | — | — | — | — |
| Référence | 36107b1f9 + worktree | 32.158 | 2.966 | 208.977 | 14.643 | 203.860 | 14.745 |
| Astra 6.3 · diagnostic · 300 trames | 40bec9730f + worktree | — | — | — | — | 174.446 | 30.080 |



### BbcMicroModelBPlus128

[Historique des FPS et temps par circuit](Acorn/BBC%20Micro%20Model%20B%2B%20128/BBC.Micro.ModelBPlus128.Tests.FPS.md)



Scénario : B+ 128 Kio, MOS 2.00, BASIC II, DFS 2.26, WD1770 ; Elite (1984)(Acornsoft)[!BOOT].ssd, lancement *RUN !BOOT et vol en vue gauche. Partie restaurée depuis States/Bbc.Micro.ModelBPlus128.Elite.json ; capture ScreenShots/Bbc.Micro.ModelBPlus128.Elite.Scene.F2.bmp.





| Tests | Commit | Debug Interpreter | Debug Dynarec | DebugOptimized Interpreter | DebugOptimized Dynarec | Release Interpreter | Release Dynarec |
|---|---|---:|---:|---:|---:|---:|---:|
| Ancien | — | — | — | — | — | — | — |
| Référence | 36107b1f9 + worktree | 50.830 | 10.028 | 317.215 | 51.143 | 342.228 | 47.211 |
| Astra 6.3 · diagnostic · 300 trames | 40bec9730f + worktree | — | — | — | — | 291.024 | 180.407 |



### BbcMasterET

[Historique des FPS et temps par circuit](Acorn/BBC%20Master%20ET/BBC.Master.ET.Tests.FPS.md)



Scénario : **Rocket Raid (Acornsoft), conversion locale GameROM 1.10**, BBC Master ET, 65C12 2 MHz, RAM 128 Kio, PAL, Econet ; ROM originales `Acorn Master ET MOS400.rom`, `Acorn Master ET BASIC4.rom`, `Acorn Master ET Terminal.rom`, `Acorn Master ET ANFS425.rom`, `saa5050` et `RocketRaid [unofficial] [GameROM v1.10].rom` lues directement dans AppData. GameROM en banque 0 ; chargement `*ROCKET`, Espace puis vol au-dessus du terrain. Reprise commune : `States/Bbc.Master.ET.RocketRaid.json`. [Capture de la scène](../../../artifacts/Tests_Machines/Acorn/BBC%20Master%20ET/ScreenShots/Bbc.Master.ET.RocketRaid.Scene.bmp).



| Tests | Commit | Debug Interpreter | Debug Dynarec | DebugOptimized Interpreter | DebugOptimized Dynarec | Release Interpreter | Release Dynarec |
|---|---|---:|---:|---:|---:|---:|---:|
| Ancien | — | — | — | — | — | — | — |
| Référence | 36107b1f9 + worktree | 47.277 | 10.343 | 279.330 | 72.796 | 278.940 | 70.234 |
| Astra 6.3 · contrôle hors jeu | 40bec9730f + worktree | — | — | — | — | — | — |



### BbcMasterCompact

[Historique des FPS et temps par circuit](Acorn/BBC%20Master%20Compact/BBC.Master.Compact.Tests.FPS.md)



Scénario : **Aqua Attack**, BBC Master Compact, 65C12 2 MHz, RAM 128 Kio, PAL, WD1770 et lecteur 3,5 pouces ; ROM originales `Acorn Master Compact 5.10 mos.rom`, `basic4.rom`, `utils.rom`, `adfs.rom` et `saa5050` lues dans AppData. Disque `artifacts/References/Machines/Acorn/BBC Micro/b2/etc/discs/CompactWelcome.adl`, ADFS 640 Kio. Initialisation EEPROM puis reset demandé par le firmware ; `*ADFS`, `*DIR $.WELCOME.GAMES.ARCADE`, `CHAIN "ATTACK"`, Espace et 60 frames. Scène sous-marine avec sprites ; même démarrage rejoué avant chaque passage. [Capture de la scène](../../../artifacts/Tests_Machines/Acorn/BBC%20Master%20Compact/ScreenShots/Bbc.Master.Compact.AquaAttack.Scene.bmp).



| Tests | Commit | Debug Interpreter | Debug Dynarec | DebugOptimized Interpreter | DebugOptimized Dynarec | Release Interpreter | Release Dynarec |
|---|---|---:|---:|---:|---:|---:|---:|
| Ancien | — | — | — | — | — | — | — |
| Référence | 36107b1f9 + worktree | 46.704 | 10.094 | 291.528 | 79.756 | 296.008 | 80.129 |
| Astra 6.3 · diagnostic · 300 trames | 40bec9730f + worktree | — | — | — | — | 282.850 | 105.151 |



### AcornSystem1

[Historique des FPS et temps par circuit](Acorn/Acorn%20System%201/Acorn.System1.Tests.FPS.md)



Scénario : Acorn System 1, carte Keypad6502, RAM 1 Kio, moniteur 512 octets et afficheur hexadécimal à huit chiffres.



| Tests | Commit | Debug Interpreter | Debug Dynarec | DebugOptimized Interpreter | DebugOptimized Dynarec | Release Interpreter | Release Dynarec |
|---|---|---:|---:|---:|---:|---:|---:|
| Ancien | — | — | — | — | — | — | — |
| Référence | 36107b1f9 + worktree | N/A | N/A | N/A | N/A | N/A | N/A |
| Astra 6.3 · afficheur sans trame vidéo | 40bec9730f + worktree | N/A | N/A | N/A | N/A | N/A | N/A |



### AcornSystem2

[Historique des FPS et temps par circuit](Acorn/Acorn%20System%202/Acorn.System2.Tests.FPS.md)



Scénario : —.



| Tests | Commit | Debug Interpreter | Debug Dynarec | DebugOptimized Interpreter | DebugOptimized Dynarec | Release Interpreter | Release Dynarec |
|---|---|---:|---:|---:|---:|---:|---:|
| Ancien | — | — | — | — | — | — | — |
| Référence | 36107b1f9 | — | — | — | — | — | — |
| Astra 6.3 · scénario absent | 40bec9730f + worktree | — | — | — | — | — | — |



### AcornSystem3

[Historique des FPS et temps par circuit](Acorn/Acorn%20System%203/Acorn.System3.Tests.FPS.md)



Scénario : **Space Invaders (SPACEIN)** du disque `System 3 Utilities (198x)(Acorn)(GB).ssd` local sous `G:/Retro/Ordinateurs/Acorn/Acorn System/Disquettes/Utilities [SSD]/`. Carte Standard6502 1 MHz, RAM CPU 1 Kio et deux cartes 8 Kio en 2000–3FFF/C000–DFFF, VDU40 SAA5050 et Intel 8271 ; `Acorn System 3 DOS.bin` et `saa5050` lus dans AppData. Lecteur 0 ouvert en lecture seule par MediaEngine. Chargement `ATBASIC`, `*USEx`, `LOAD "SPACEIN"`, `RUN`, puis 60 champs ; même démarrage rejoué avant chaque passage. Compteur de champs CRTC. [Capture de la scène](../../../artifacts/Tests_Machines/Acorn/Acorn%20System%203/ScreenShots/Acorn.System3.SpaceInvaders.Scene.bmp).



| Tests | Commit | Debug Interpreter | Debug Dynarec | DebugOptimized Interpreter | DebugOptimized Dynarec | Release Interpreter | Release Dynarec |
|---|---|---:|---:|---:|---:|---:|---:|
| Ancien | — | — | — | — | — | — | — |
| Référence | 36107b1f9 + worktree | 82.738 | 12.873 | 697.430 | 76.290 | 704.117 | 70.538 |
| Astra 6.3 · contrôle hors jeu | 40bec9730f + worktree | — | — | — | — | — | — |



### AcornSystem4

[Historique des FPS et temps par circuit](Acorn/Acorn%20System%204/Acorn.System4.Tests.FPS.md)



Scénario : **Space Invaders (SPACEIN)** du disque `System 3 Utilities (198x)(Acorn)(GB).ssd` local sous `G:/Retro/Ordinateurs/Acorn/Acorn System/Disquettes/Utilities [SSD]/`. Profil System 4 Standard6502 1 MHz, RAM CPU 1 Kio et cartes 8 Kio en 2000–3FFF/C000–DFFF, VDU40 SAA5050 et Intel 8271 avec deux ports lecteurs ; DOS System 3 compatible avec ce profil et `saa5050` lus dans AppData. Lecteur 0 ouvert en lecture seule par MediaEngine. Chargement `ATBASIC`, `*USEx`, `LOAD "SPACEIN"`, `RUN`, puis 60 champs ; même démarrage rejoué avant chaque passage. Compteur de champs CRTC. [Capture de la scène](../../../artifacts/Tests_Machines/Acorn/Acorn%20System%204/ScreenShots/Acorn.System4.SpaceInvaders.Scene.bmp).



| Tests | Commit | Debug Interpreter | Debug Dynarec | DebugOptimized Interpreter | DebugOptimized Dynarec | Release Interpreter | Release Dynarec |
|---|---|---:|---:|---:|---:|---:|---:|
| Ancien | — | — | — | — | — | — | — |
| Référence | 36107b1f9 + worktree | 82.816 | 14.227 | 745.195 | 90.015 | 625.501 | 70.591 |
| Astra 6.3 · contrôle hors jeu | 40bec9730f + worktree | — | — | — | — | — | — |



### AcornSystem5

[Historique des FPS et temps par circuit](Acorn/Acorn%20System%205/Acorn.System5.Tests.FPS.md)



Scénario : **ZOMBY**, plateau initial avec joueur, zombies et trous, invite de déplacement. Profil Fast6502A 2 MHz, RAM CPU 1 Kio et 48 Kio en 2000–DFFF, VDU80 monochrome et Intel 8271 ; `Acorn System 5 NOS80.bin` et `Acorn System VDU80.bin` lus dans AppData. Disque `System 3 Utilities (198x)(Acorn)(GB).ssd` local sous `G:/Retro/Ordinateurs/Acorn/Acorn System/Disquettes/Utilities [SSD]/`, ouvert en lecture seule par MediaEngine. Chargement `ATBASIC`, `*USEx`, `LOAD "ZOMBY"`, graine BASIC `!8=1;?12=0`, `RUN`, puis 1500 champs ; même démarrage rejoué avant chaque passage. Compteur de champs CRTC. [Capture de la scène](../../../artifacts/Tests_Machines/Acorn/Acorn%20System%205/ScreenShots/Acorn.System5.Zomby.Scene.bmp).



| Tests | Commit | Debug Interpreter | Debug Dynarec | DebugOptimized Interpreter | DebugOptimized Dynarec | Release Interpreter | Release Dynarec |
|---|---|---:|---:|---:|---:|---:|---:|
| Ancien | — | — | — | — | — | — | — |
| Référence | 36107b1f9 + worktree | 36.892 | 4.726 | 292.978 | 37.751 | 287.505 | 39.451 |
| Astra 6.3 · contrôle hors jeu | 40bec9730f + worktree | — | — | — | — | — | — |



### AcornAtom

[Historique des FPS et temps par circuit](Acorn/Acorn%20Atom/Acorn.Atom.Tests.FPS.md)



Scénario : **Galaxians (Aardvark, 1982), 12 Kio**, partie un joueur avec aliens et vaisseau. Atom 6502 1 MHz, RAM CPU 1 Kio, texte 5 Kio et vidéo 6 Kio ; Disc Pack existant avec 8271 et RAM 3 Kio. MC6847 de base, horloge 3 579 545 Hz, 228 périodes par ligne et 262 lignes par champ. `Acorn Atom BASIC OS.bin`, `MC6847.bin` et `Acorn Atom DOS.bin` lus dans AppData. DSK originale locale `G:/Retro/Ordinateurs/Acorn/Acorn Atom/Disquettes/Games [DSK]/Galaxians (1982)(Aardvark)[12K]/Galaxians (1982)(Aardvark)[12K].dsk`, ouverte en lecture seule par MediaEngine. Chargement `*DOS`, `*RUN GALAXI`, 600 champs, touche A, puis 600 champs ; même démarrage rejoué avant chaque passage. Compteur de champs MC6847. [Capture de la scène](../../../artifacts/Tests_Machines/Acorn/Acorn%20Atom/ScreenShots/Acorn.Atom.Galaxians.Scene.bmp).



| Tests | Commit | Debug Interpreter | Debug Dynarec | DebugOptimized Interpreter | DebugOptimized Dynarec | Release Interpreter | Release Dynarec |
|---|---|---:|---:|---:|---:|---:|---:|
| Ancien | — | — | — | — | — | — | — |
| Référence | 36107b1f9 + worktree | 81.351 | 10.691 | 890.793 | 74.253 | 874.716 | 73.645 |
| Astra 6.3 · contrôle hors jeu | 40bec9730f + worktree | — | — | — | — | — | — |



### AcornElectron

[Historique des FPS et temps par circuit](Acorn/Acorn%20Electron/Acorn.Electron.Tests.FPS.md)



Scénario : **Elite (Acornsoft, 1984)**, vol en vue avant avec station et cockpit. Electron 6502A 2 MHz, RAM 32 Kio partagée avec l'ULA vidéo, PAL ; BASIC et MOS du fichier original `Acorn Electron BASIC MOS.bin` lu dans AppData. UEF originale locale `G:/Retro/Ordinateurs/Acorn/Acorn Electron/Cassettes/Games [UEF]/Elite (1984)(Acornsoft)/Elite (1984)(Acornsoft).uef`. Signal préparé par MediaEngine, cassette à vitesse 100 %, mode RealTime ; `CHAIN ""`, lecture, N, Espace puis FUNC-1 (Tab+1), 300 champs après lancement. Même démarrage rejoué avant chaque passage ; compteur de champs de la vidéo Electron. [Capture de la scène](../../../artifacts/Tests_Machines/Acorn/Acorn%20Electron/ScreenShots/Acorn.Electron.Elite.Scene.bmp).



| Tests | Commit | Debug Interpreter | Debug Dynarec | DebugOptimized Interpreter | DebugOptimized Dynarec | Release Interpreter | Release Dynarec |
|---|---|---:|---:|---:|---:|---:|---:|
| Ancien | — | — | — | — | — | — | — |
| Référence | 36107b1f9 + worktree | 42.049 | 11.287 | 285.620 | 63.489 | 303.096 | 60.822 |
| Astra 6.3 · contrôle hors jeu | 40bec9730f + worktree | — | — | — | — | — | — |



### AcornArchimedes

[Historique des FPS et temps par circuit](Acorn/Acorn%20Archimedes/Acorn.Archimedes.Tests.FPS.md)



Scénario : **Elite (Hybrid Technology, 1991)**, ARM2 8 MHz, RAM 4 Mio, MEMC1, VIDC, IOC et lecteur 0 WD177x ; RISC OS 3.11 original `Acorn Archimedes RISC OS 3.11.bin` lu dans AppData. ADF `G:/Retro/Ordinateurs/Acorn/Acorn Archimedes/Disquettes/Games [ADF]/Elite (1991)(Hybrid Technology)/Elite (1991)(Hybrid Technology).adf` en lecture seule. Date CMOS 1993-01-01 12:00 ; F12, Filer_Boot !System, Filer_Run !*lite, retour au bureau et clic Select sur le vaisseau Jameson ; saisie du mot du manuel, Espace et F1. Vol face à la planète, cockpit et étoiles ; même démarrage et mêmes entrées rejoués. [Capture de la scène](../../../artifacts/Tests_Machines/Acorn/Acorn%20Archimedes/ScreenShots/Archimedes.Elite.Scene.bmp).



| Tests | Commit | Debug Interpreter | Debug Dynarec | DebugOptimized Interpreter | DebugOptimized Dynarec | Release Interpreter | Release Dynarec |
|---|---|---:|---:|---:|---:|---:|---:|
| Ancien | — | — | — | — | — | — | — |
| Référence | 36107b1f9 + worktree | 19.235 | 10.736 | 180.375 | 103.138 | 178.761 | 95.695 |
| Astra 6.3 · contrôle hors jeu | 40bec9730f + worktree | — | — | — | — | — | — |



### AcornA3000

[Historique des FPS et temps par circuit](Acorn/Acorn%20A3000/Acorn.A3000.Tests.FPS.md)



Scénario : **Elite (Hybrid Technology, 1991)**, A3000 ARM2 8 MHz, RAM 4 Mio, MEMC1A, VIDC, IOC et lecteur 0 WD177x ; RISC OS 3.11 original `Acorn Archimedes RISC OS 3.11.bin` lu dans AppData. ADF `G:/Retro/Ordinateurs/Acorn/Acorn Archimedes/Disquettes/Games [ADF]/Elite (1991)(Hybrid Technology)/Elite (1991)(Hybrid Technology).adf` en lecture seule. Date CMOS 1993-01-01 12:00 ; F12, Filer_Boot !System, Filer_Run !*lite, retour au bureau et clic Select sur le vaisseau Jameson ; mot du manuel, Espace et F1. Vol face à la planète avec cockpit et étoiles ; même démarrage et mêmes entrées rejoués. [Capture de la scène](../../../artifacts/Tests_Machines/Acorn/Acorn%20A3000/ScreenShots/A3000.Elite.Scene.bmp).



| Tests | Commit | Debug Interpreter | Debug Dynarec | DebugOptimized Interpreter | DebugOptimized Dynarec | Release Interpreter | Release Dynarec |
|---|---|---:|---:|---:|---:|---:|---:|
| Ancien | — | — | — | — | — | — | — |
| Référence | 36107b1f9 + worktree | 18.962 | 10.545 | 185.326 | 97.030 | 178.322 | 97.629 |
| Astra 6.3 · contrôle hors jeu | 40bec9730f + worktree | — | — | — | — | — | — |
| Test courant A3000 | worktree courant | 17.480 | 14.546 | 149.278 | 124.175 | 150.813 | 127.612 |
| Corrections ARM26 et lecteur | 40ef7c0cc7 + worktree | 17.128 | 15.581 | 165.352 | 141.725 | 159.691 | 131.619 |



### AcornA3010

[Historique des FPS et temps par circuit](Acorn/Acorn%20A3010/Acorn.A3010.Tests.FPS.md)



Scénario : **Elite (Hybrid Technology, 1991)**, A3010 ARM250 12 MHz, RAM 4 Mio, MEMC/VIDC/IOC intégrés et Super I/O 82C711, lecteur 0 ; RISC OS 3.11 original `Acorn Archimedes RISC OS 3.11.bin` lu dans AppData. ADF `G:/Retro/Ordinateurs/Acorn/Acorn Archimedes/Disquettes/Games [ADF]/Elite (1991)(Hybrid Technology)/Elite (1991)(Hybrid Technology).adf` en lecture seule. Date CMOS 1993-01-01 12:00 ; lancement depuis le bureau, mot du manuel, Espace et F1. Vol face à la planète avec cockpit et étoiles, repris depuis `States/A3010.Elite.bin` du dossier machine. [Capture de la scène](../../../artifacts/Tests_Machines/Acorn/Acorn%20A3010/ScreenShots/A3010.Elite.Scene.bmp).



| Tests | Commit | Debug Interpreter | Debug Dynarec | DebugOptimized Interpreter | DebugOptimized Dynarec | Release Interpreter | Release Dynarec |
|---|---|---:|---:|---:|---:|---:|---:|
| Ancien | dffe577568 | [7.490](../../chips/Controllers/NEC/UPD765/upd765-lot5-58f0f57.md) | — | — | — | [46.800](../../chips/Controllers/NEC/UPD765/upd765-lot5-58f0f57.md) | — |
| Référence | 36107b1f9 + worktree | 8.899 | 5.858 | 85.921 | 57.835 | 91.788 | 55.156 |
| Astra 6.3 · contrôle hors jeu | 40bec9730f + worktree | — | — | — | — | — | — |



### AcornA3020

[Historique des FPS et temps par circuit](Acorn/Acorn%20A3020/Acorn.A3020.Tests.FPS.md)



Scénario : **Elite (Hybrid Technology, 1991)**, A3020 ARM250 12 MHz, RAM 4 Mio, MEMC/VIDC/IOC intégrés, Super I/O 82C711 et lecteur 0 ; RISC OS 3.11 original `Acorn Archimedes RISC OS 3.11.bin` lu dans AppData. ADF `G:/Retro/Ordinateurs/Acorn/Acorn Archimedes/Disquettes/Games [ADF]/Elite (1991)(Hybrid Technology)/Elite (1991)(Hybrid Technology).adf` en lecture seule. Date CMOS 1993-01-01 12:00 ; lancement depuis le bureau, mot du manuel, Espace et F1. Vol face à la planète avec cockpit et étoiles, repris depuis `States/A3020.Elite.bin` du dossier machine. [Capture de la scène](../../../artifacts/Tests_Machines/Acorn/Acorn%20A3020/ScreenShots/A3020.Elite.Scene.bmp).



| Tests | Commit | Debug Interpreter | Debug Dynarec | DebugOptimized Interpreter | DebugOptimized Dynarec | Release Interpreter | Release Dynarec |
|---|---|---:|---:|---:|---:|---:|---:|
| Ancien | dffe577568 | [7.360](../../chips/Controllers/NEC/UPD765/upd765-lot5-58f0f57.md) | — | — | — | [43.950](../../chips/Controllers/NEC/UPD765/upd765-lot5-58f0f57.md) | — |
| Référence | 36107b1f9 + worktree | 8.328 | 5.574 | 81.333 | 54.815 | 75.818 | 52.627 |
| Astra 6.3 · contrôle hors jeu | 40bec9730f + worktree | — | — | — | — | — | — |



### AcornA4000

[Historique des FPS et temps par circuit](Acorn/Acorn%20A4000/Acorn.A4000.Tests.FPS.md)



Scénario : **Elite (Hybrid Technology, 1991)**, A4000 ARM250 12 MHz, RAM 4 Mio, MEMC/VIDC/IOC intégrés, Super I/O 82C711 et lecteur 0 ; RISC OS 3.11 original `Acorn Archimedes RISC OS 3.11.bin` lu dans AppData. ADF `G:/Retro/Ordinateurs/Acorn/Acorn Archimedes/Disquettes/Games [ADF]/Elite (1991)(Hybrid Technology)/Elite (1991)(Hybrid Technology).adf` en lecture seule. Date CMOS 1993-01-01 12:00 ; lancement depuis le bureau, mot du manuel, Espace et F1. Vol face à la planète avec cockpit et étoiles, repris depuis `States/A4000.Elite.bin` du dossier machine. [Capture de la scène](../../../artifacts/Tests_Machines/Acorn/Acorn%20A4000/ScreenShots/A4000.Elite.Scene.bmp).



| Tests | Commit | Debug Interpreter | Debug Dynarec | DebugOptimized Interpreter | DebugOptimized Dynarec | Release Interpreter | Release Dynarec |
|---|---|---:|---:|---:|---:|---:|---:|
| Ancien | dffe577568 | [7.330](../../chips/Controllers/NEC/UPD765/upd765-lot5-58f0f57.md) | — | — | — | [44.500](../../chips/Controllers/NEC/UPD765/upd765-lot5-58f0f57.md) | — |
| Référence | 36107b1f9 + worktree | 8.359 | 5.588 | 85.027 | 55.033 | 88.258 | 55.897 |
| Astra 6.3 · contrôle hors jeu | 40bec9730f + worktree | — | — | — | — | — | — |



## Sega — SegaEmu



### Sg1000

[Historique des FPS et temps par circuit](Sega/SG1000/SG1000.Tests.FPS.md)



Scénario : **Safari Hunting (Sega, 1983)**, SG-1000 Z80, VDP 8 bits, PAL et joystick SG-1000 au port 0. Cartouche originale `G:/Retro/Consoles/SEGA/SG-1000/Safari Hunting (Japan).sg` en lecture seule. Configuration et contexte `References/Input.Sg1000.Safari.Pad.Reference.json` et `.state` du dossier machine ; terrain de chasse, joueur et animaux affichés. Reprise exacte du contexte, puis une trame commune pour publier l’image initiale avant la sélection du moteur. [Capture de la scène](../../../artifacts/Tests_Machines/Sega/SG1000/ScreenShots/SG1000.Safari.Scene.bmp).



| Tests | Commit | Debug Interpreter | Debug Dynarec | DebugOptimized Interpreter | DebugOptimized Dynarec | Release Interpreter | Release Dynarec |
|---|---|---:|---:|---:|---:|---:|---:|
| Ancien | aace0b6f89 / ae54dc7f9c | [215.283](../../machines/Sega/Common/Input/Sega.Input.Audit.md) | [335.748](../../machines/Sega/Common/Input/Sega.Input.Audit.md) | — | — | [3907.540](../../machines/Sega/Common/Input/Sega.Input.Audit.md) | [3207.830](Sega/SegaEmu/SegaEmu-tests-autres-jeux.md) |
| Référence | 36107b1f9 + worktree | 200.876 | 17.837 | 3710.715 | 144.503 | 3458.579 | 141.410 |
| Astra 6.3 · HaltLong · 24 000 trames (2 passages dynarec cumulés) | 40bec9730f + worktree | — | — | — | — | 5147.428 | 4344.347 |



### Sc3000

[Historique des FPS et temps par circuit](Sega/SC3000/SC3000.Tests.FPS.md)



Scénario : **Safari Hunting (Sega, 1983)**, SC-3000 Z80, VDP 8 bits, PAL et joystick au port 0. Cartouche originale `G:/Retro/Consoles/SEGA/SG-1000/Safari Hunting (Japan).sg` en lecture seule. Configuration et contexte `References/Input.Sc3000.Safari.Pad.Reference.json` et `.state` du dossier machine ; terrain de chasse, joueur et animaux affichés. Reprise exacte du contexte, puis une trame commune pour publier l’image initiale avant la sélection du moteur. [Capture de la scène](../../../artifacts/Tests_Machines/Sega/SC3000/ScreenShots/SC3000.Safari.Scene.bmp).



| Tests | Commit | Debug Interpreter | Debug Dynarec | DebugOptimized Interpreter | DebugOptimized Dynarec | Release Interpreter | Release Dynarec |
|---|---|---:|---:|---:|---:|---:|---:|
| Ancien | aace0b6f89 / ae54dc7f9c | [224.686](../../machines/Sega/Common/Input/Sega.Input.Audit.md) | [343.730](../../machines/Sega/Common/Input/Sega.Input.Audit.md) | — | — | [4760.500](Sega/SegaEmu/SegaEmu-tests-autres-jeux.md) | [5221.878](../../machines/Sega/Common/Input/Sega.Input.Audit.md) |
| Référence | 36107b1f9 + worktree | 201.198 | 17.357 | 3713.432 | 145.392 | 3842.501 | 146.217 |
| Astra 6.3 · HaltLong · 24 000 trames (2 passages dynarec cumulés) | 40bec9730f + worktree | — | — | — | — | 5665.743 | 4460.150 |



### MarkIII

[Historique des FPS et temps par circuit](Sega/MarkIII/MarkIII.Tests.FPS.md)



Scénario : **Space Harrier**, Mark III Z80, VDP 8 bits, NTSC-J et manette au port 0. Cartouche originale `G:/Retro/Consoles/SEGA/Master System - Mark III/Space Harrier (Japan, USA).sms` en lecture seule. Configuration et contexte `References/Input.MarkIII.SpaceHarrier.Reference.json` et `.state` du dossier machine ; personnage et ennemis sur le terrain de la première zone. Reprise exacte du contexte, puis une trame commune pour publier l’image initiale avant la sélection du moteur. [Capture de la scène](../../../artifacts/Tests_Machines/Sega/MarkIII/ScreenShots/MarkIII.SpaceHarrier.Scene.bmp).



| Tests | Commit | Debug Interpreter | Debug Dynarec | DebugOptimized Interpreter | DebugOptimized Dynarec | Release Interpreter | Release Dynarec |
|---|---|---:|---:|---:|---:|---:|---:|
| Ancien | ae54dc7f9c | [220.645](../../machines/Sega/Common/Input/Sega.Input.Audit.md) | [300.110](../../machines/Sega/Common/Input/Sega.Input.Audit.md) | — | — | [4106.523](../../machines/Sega/Common/Input/Sega.Input.Audit.md) | [3937.566](../../machines/Sega/Common/Input/Sega.Input.Audit.md) |
| Référence | 36107b1f9 + worktree | 218.207 | 36.219 | 3711.657 | 278.188 | 3634.817 | 265.441 |
| Astra 6.3 · PageRead · 1200 trames | 40bec9730f + worktree | — | — | — | — | 2836.361 | 1411.969 |
| Astra 6.3 · PageRead · rejeu 1200 trames | 40bec9730f + worktree | — | — | — | — | 3828.725 | 2769.675 |



### MasterSystem

[Historique des FPS et temps par circuit](Sega/MasterSystem/MasterSystem.Tests.FPS.md)



Scénario : **Space Harrier (Europe)**, Master System I Z80, VDP 8 bits, PAL et manette au port 0. BIOS original `SMS BIOS V2.4 + Hang On & Safari Hunt.sms` lu dans AppData ; cartouche `G:/Retro/Consoles/SEGA/Master System - Mark III/Space Harrier (Europe).sms` en lecture seule. Configuration et contexte `References/Input.SmsI.HangOnSafari.SpaceHarrier.Reference.json` et `.state` du dossier machine ; personnage et ennemis sur le terrain de la première zone. Reprise exacte du contexte, puis une trame commune pour publier l’image initiale avant la sélection du moteur. [Capture de la scène](../../../artifacts/Tests_Machines/Sega/MasterSystem/ScreenShots/MasterSystem.SpaceHarrier.Scene.bmp).



| Tests | Commit | Debug Interpreter | Debug Dynarec | DebugOptimized Interpreter | DebugOptimized Dynarec | Release Interpreter | Release Dynarec |
|---|---|---:|---:|---:|---:|---:|---:|
| Ancien · Sonic | aace0b6f89 | — | — | — | — | [4155.920](Sega/SegaEmu/SegaEmu-tests-autres-jeux.md) | — |
| Ancien · Sega Graphic Board | ae54dc7f9c | [216.416](../../machines/Sega/Common/Input/Sega.Input.Audit.md) | [294.175](../../machines/Sega/Common/Input/Sega.Input.Audit.md) | — | — | — | [3691.924](../../machines/Sega/Common/Input/Sega.Input.Audit.md) |
| Ancien · Space Harrier · manette | ae54dc7f9c | [211.122](../../machines/Sega/Common/Input/Sega.Input.Audit.md) | [285.663](../../machines/Sega/Common/Input/Sega.Input.Audit.md) | — | — | [3874.700](../../machines/Sega/Common/Input/Sega.Input.Audit.md) | [3146.504](../../machines/Sega/Common/Input/Sega.Input.Audit.md) |
| Référence | 36107b1f9 + worktree | 184.061 | 31.167 | 3599.404 | 231.565 | 3644.591 | 229.752 |
| MAJ 2 | 973acc91b | 354.106 | 31.152 | 3865.884 | 213.988 | 4006.319 | 187.378 |
| MultiThread | 8c0115b814 | 429.441 | 53.689 | 4349.786 | 264.490 | 4163.117 | 264.162 |
| Sans blocs | 4d2393fa5 + worktree | 424.016 | 377.955 | 4203.490 | 1335.327 | 4206.172 | 1331.126 |
| Blocs 1 | 4d2393fa5 + worktree | 424.016 | 368.558 | 4203.490 | 1310.824 | 4206.172 | 1328.286 |
| Blocs 4 | 4d2393fa5 + worktree | 424.016 | 542.117 | 4203.490 | 1863.691 | 4206.172 | 1899.313 |
| Blocs 8 | 4d2393fa5 + worktree | 424.016 | 531.683 | 4203.490 | 1785.283 | 4206.172 | 1915.765 |
| Blocs 16 | 4d2393fa5 + worktree | 424.016 | 575.961 | 4203.490 | 1905.113 | 4206.172 | 1917.259 |
| Blocs 32 | 4d2393fa5 + worktree | 424.016 | 548.350 | 4203.490 | 1918.040 | 4206.172 | 1953.800 |
| Astra 6.3 · Branches · 24000 trames | 40bec9730f + worktree | — | — | — | — | 3672.644 | 2481.257 |



### MasterSystemII

[Historique des FPS et temps par circuit](Sega/MasterSystemII/MasterSystemII.Tests.FPS.md)



Scénario : **Space Harrier (Europe)**, Master System II Z80, VDP 8 bits, PAL et manette au port 0. BIOS original `SMS BIOS + Alex Kidd in Miracle World.sms` lu dans AppData ; cartouche `G:/Retro/Consoles/SEGA/Master System - Mark III/Space Harrier (Europe).sms` en lecture seule. Configuration et contexte `References/Input.SmsII.AlexKidd.SpaceHarrier.Reference.json` et `.state` du dossier machine ; personnage et ennemis sur le terrain de la première zone. Reprise exacte du contexte, puis une trame commune pour publier l’image initiale avant la sélection du moteur. [Capture de la scène](../../../artifacts/Tests_Machines/Sega/MasterSystemII/ScreenShots/MasterSystemII.SpaceHarrier.Scene.bmp).



| Tests | Commit | Debug Interpreter | Debug Dynarec | DebugOptimized Interpreter | DebugOptimized Dynarec | Release Interpreter | Release Dynarec |
|---|---|---:|---:|---:|---:|---:|---:|
| Ancien · Alex Kidd intégré | ae54dc7f9c | — | [307.491](../../machines/Sega/Common/Input/Sega.Input.Audit.md) | — | — | — | — |
| Ancien · Space Harrier · Control Stick | ae54dc7f9c | — | — | — | — | [4268.579](../../machines/Sega/Common/Input/Sega.Input.Audit.md) | — |
| Ancien · Woody Pop · Paddle | ae54dc7f9c | — | — | — | — | — | [3659.733](../../machines/Sega/Common/Input/Sega.Input.Audit.md) |
| Ancien · Space Harrier · manette | ae54dc7f9c | [215.119](../../machines/Sega/Common/Input/Sega.Input.Audit.md) | [286.232](../../machines/Sega/Common/Input/Sega.Input.Audit.md) | — | — | [2490.145](../../machines/Sega/Common/Input/Sega.Input.Audit.md) | [2936.543](../../machines/Sega/Common/Input/Sega.Input.Audit.md) |
| Référence | 36107b1f9 + worktree | 213.776 | 32.458 | 3658.398 | 242.885 | 3840.102 | 241.621 |
| Astra 6.3 · Branches · 24000 trames | 40bec9730f + worktree | — | — | — | — | 4073.672 | 2566.260 |



### GameGear

[Historique des FPS et temps par circuit](Sega/GameGear/GameGear.Tests.FPS.md)



Scénario : **Lemmings (World), Just Dig**, Game Gear Z80, VDP portable à 59,922743 Hz, profil ntsc-u et commandes intégrées. BIOS original `GameGear BIOS (E-U).rom` lu dans AppData ; cartouche `G:/Retro/Consoles/SEGA/Game Gear/Lemmings (World).gg` en lecture seule. Configuration `References/Input.GameGear.Lemmings.Reference.json`, avec profil ntsc-u et contexte nominal `States/GameGear.Lemmings.Nominal.state` du dossier machine ; creuseur attribué et terrain effectivement creusé. Reprise exacte du contexte, puis une trame commune pour publier l’image initiale avant la sélection du moteur. [Capture de la scène](../../../artifacts/Tests_Machines/Sega/GameGear/ScreenShots/GameGear.Lemmings.Scene.bmp).



| Tests | Commit | Debug Interpreter | Debug Dynarec | DebugOptimized Interpreter | DebugOptimized Dynarec | Release Interpreter | Release Dynarec |
|---|---|---:|---:|---:|---:|---:|---:|
| Ancien · Sonic | aace0b6f89 | — | — | — | — | [4114.490](Sega/SegaEmu/SegaEmu-tests-autres-jeux.md) | — |
| Ancien · Lemmings · état A8A66F767FD6 | ae54dc7f9c | [286.614](../../machines/Sega/Common/Input/Sega.Input.Audit.md) | [463.915](../../machines/Sega/Common/Input/Sega.Input.Audit.md) | — | — | [3039.772](../../machines/Sega/Common/Input/Sega.Input.Audit.md) | [3259.203](../../machines/Sega/Common/Input/Sega.Input.Audit.md) |
| Référence | 36107b1f9 + worktree | 310.643 | 37.518 | 4973.338 | 251.905 | 5004.113 | 251.724 |
| Astra 6.3 · PageRead · 1200 trames | 40bec9730f + worktree | — | — | — | — | 4844.650 | 2387.998 |



### MegaDrive

[Historique des FPS et temps par circuit](Sega/MegaDrive/MegaDrive.Tests.FPS.md)



Scénario : **Sonic The Hedgehog (USA, Europe)**, Mega Drive I VA4 PAL, M68000 et Z80, manette trois boutons au port 0. Cartouche originale `G:/Retro/Consoles/SEGA/Mega Drive - Genesis/Sonic The Hedgehog (USA, Europe).md` en lecture seule. Contexte `References/Input.MdI.Sonic.Pad3.Reference.state` du dossier machine ; Green Hill Zone Act 1, TIME 0:02. Reprise exacte du contexte, puis une trame commune en interpréteur pour publier l’image initiale avant la sélection des moteurs M68000/Z80. [Capture de la scène](../../../artifacts/Tests_Machines/Sega/MegaDrive/ScreenShots/MegaDrive.Sonic.Scene.bmp).



| Tests | Commit | Debug Interpreter | Debug Dynarec | DebugOptimized Interpreter | DebugOptimized Dynarec | Release Interpreter | Release Dynarec |
|---|---|---:|---:|---:|---:|---:|---:|
| Ancien · Woody Pop · Converter I · Paddle | ae54dc7f9c | [218.883](../../machines/Sega/Common/Input/Sega.Input.Audit.md) | [308.396](../../machines/Sega/Common/Input/Sega.Input.Audit.md) | — | — | [2710.530](../../machines/Sega/Common/Input/Sega.Input.Audit.md) | [2316.622](../../machines/Sega/Common/Input/Sega.Input.Audit.md) |
| Ancien · Sonic · manette 3 boutons | ae54dc7f9c | [48.510](../../machines/Sega/Common/Input/Sega.Input.Audit.md) | [60.216](../../machines/Sega/Common/Input/Sega.Input.Audit.md) | — | — | [397.239](../../machines/Sega/Common/Input/Sega.Input.Audit.md) | [387.003](../../machines/Sega/Common/Input/Sega.Input.Audit.md) |
| Référence | 36107b1f9 + worktree | 42.624 | 12.048 | 350.051 | 87.132 | 361.396 | 79.956 |
| Astra 6.3 · Indices · 300 trames | 40bec9730f + worktree | — | — | — | — | 634.339 | 798.248 |
| Astra 6.3 · Indices · rejeu 300 trames | 40bec9730f + worktree | — | — | — | — | 630.557 | 862.469 |



### MegaDriveII

[Historique des FPS et temps par circuit](Sega/MegaDriveII/MegaDriveII.Tests.FPS.md)



Scénario : **Comix Zone (Europe)**, Mega Drive II PAL, manette six boutons ; combat de la première page contre Strigil, trois objets en inventaire. Cartouche `G:/Retro/Consoles/SEGA/Mega Drive - Genesis/Comix Zone (Europe) (En,Fr,De,Es).md`, BIOS TMSS `bios_MD.bin` original AppData (SHA-256 C2CBF9C5194FF2EB13EBFF8687222E28F16747DC6F08DB1B60134CF3EAE7957D). Contexte `References/Input.MdII.Comix.Pad6.Reference.state` (C2424359D88439E2F8AAE4B2D6DE4E7A1BE962623EC25EFEE92DEF1527284C65). [Capture](../../../artifacts/Tests_Machines/Sega/MegaDriveII/ScreenShots/MegaDriveII.ComixZone.Scene.bmp).



| Tests | Commit | Debug Interpreter | Debug Dynarec | DebugOptimized Interpreter | DebugOptimized Dynarec | Release Interpreter | Release Dynarec |
|---|---|---:|---:|---:|---:|---:|---:|
| Ancien · Comix Zone · manette 6 boutons | ae54dc7f9c | [39.814](../../machines/Sega/Common/Input/Sega.Input.Audit.md) | [44.836](../../machines/Sega/Common/Input/Sega.Input.Audit.md) | — | — | [338.983](../../machines/Sega/Common/Input/Sega.Input.Audit.md) | [310.449](../../machines/Sega/Common/Input/Sega.Input.Audit.md) |
| Référence | 36107b1f9 + worktree | 39.977 | 11.717 | 692.326 | 82.253 | 321.592 | 75.110 |
| Astra 6.3 · LongIndices · 6000 trames | 40bec9730f + worktree | — | — | — | — | 843.900 | 714.866 |
| Astra 6.3 · LongIndices · rejeu 6000 trames | 40bec9730f + worktree | — | — | — | — | 882.092 | 759.646 |



### MegaCd

[Historique des FPS et temps par circuit](Sega/MegaCd/MegaCd.Tests.FPS.md)



Scénario : **Final Fight CD (Europe)**, Mega-CD I PAL, carte 837-8015 avec MCE1 / LC8951, manette trois boutons ; Guy face à Bred dans la première rue. Disque `G:/Retro/Consoles/SEGA/Mega CD/Final Fight CD (Europe)/Final Fight CD (Europe).cue`, BIOS original AppData `eu_mcd1_9210.bin` (16735DF92FCC1D0FC6A1ECED244867E95281C5006340926082B74E363E073DC4). Contexte `References/Input.McdI.FinalFight.Reference.state` (1E00FB15614C01F9194B12E16C8384110ADAEF9ECECD22E5C363F4F947CB784A). M68000 principal, M68000 secondaire et Z80 sélectionnés selon le mode. [Capture](../../../artifacts/Tests_Machines/Sega/MegaCd/ScreenShots/MegaCd.FinalFight.Scene.bmp).



| Tests | Commit | Debug Interpreter | Debug Dynarec | DebugOptimized Interpreter | DebugOptimized Dynarec | Release Interpreter | Release Dynarec |
|---|---|---:|---:|---:|---:|---:|---:|
| Ancien · Batman Returns | aace0b6f89 | — | — | — | — | [681.120](Sega/SegaEmu/SegaEmu-tests-autres-jeux.md) | [678.280](Sega/SegaEmu/SegaEmu-tests-autres-jeux.md) |
| Ancien · Final Fight CD | ae54dc7f9c | [38.780](../../machines/Sega/Common/Input/Sega.Input.Audit.md) | [50.705](../../machines/Sega/Common/Input/Sega.Input.Audit.md) | — | — | [305.258](../../machines/Sega/Common/Input/Sega.Input.Audit.md) | [270.018](../../machines/Sega/Common/Input/Sega.Input.Audit.md) |
| Référence | 36107b1f9 + worktree | 35.924 | 7.509 | 580.728 | 48.830 | 306.162 | 45.435 |
| Astra 6.3 · Indices · 300 trames | 40bec9730f + worktree | — | — | — | — | 396.028 | 414.269 |
| Astra 6.3 · Indices · rejeu 300 trames | 40bec9730f + worktree | — | — | — | — | 469.945 | 457.101 |



### MegaCdII

[Historique des FPS et temps par circuit](Sega/MegaCdII/MegaCdII.Tests.FPS.md)



Scénario : **Final Fight CD (Europe)**, Mega-CD II PAL, carte BE2200G02A01 avec MCE2 / LC89515, manette trois boutons ; Guy face à Bred dans la première rue. Disque original `G:/Retro/Consoles/SEGA/Mega CD/Final Fight CD (Europe)/Final Fight CD (Europe).cue`, BIOS AppData `Mega CD - M2 V2.00.bin` (FE608A2A07676A23AB5FD5EEE2F53C9E2526D69A28AA16CCD85C0EC42E6933CB). Contexte existant `artifacts/Tests_Machines/Sega/MegaCd/References/Input.McdII.FinalFight.Reference.state` (68DA44A386C22AF2EDE7D35B5B3CF2041C9EB32D3A54D985D64E83FD40434826). M68000 principal, secondaire et Z80 sélectionnés selon le mode. [Capture](../../../artifacts/Tests_Machines/Sega/MegaCdII/ScreenShots/MegaCdII.FinalFight.Scene.bmp).



| Tests | Commit | Debug Interpreter | Debug Dynarec | DebugOptimized Interpreter | DebugOptimized Dynarec | Release Interpreter | Release Dynarec |
|---|---|---:|---:|---:|---:|---:|---:|
| Ancien · Final Fight CD | ae54dc7f9c | [39.132](../../../artifacts/Tests_Machines/Sega/MegaCd/Results/Input.McdII.FinalFight.Current.Debug.Interpreter.json) | [49.618](../../machines/Sega/Common/Input/Sega.Input.Audit.md) | — | — | [308.329](../../machines/Sega/Common/Input/Sega.Input.Audit.md) | [267.760](../../machines/Sega/Common/Input/Sega.Input.Audit.md) |
| Référence | 36107b1f9 + worktree | 36.123 | 7.494 | 598.812 | 49.223 | 301.769 | 44.692 |
| Astra 6.3 · LongIndices · 6000 trames | 40bec9730f + worktree | — | — | — | — | 538.024 | 521.709 |
| Astra 6.3 · LongIndices · rejeu 6000 trames | 40bec9730f + worktree | — | — | — | — | 596.938 | 542.088 |



### Pico

[Historique des FPS et temps par circuit](Sega/Pico/Pico.Tests.FPS.md)



Scénario : **Sonic The Hedgehog's Gameworld (Japan)**, Pico NTSC-J, M68000 ; page 2, mini-jeu Eggman actif avec décompte et consigne de lever le bras. Cartouche originale `G:/Retro/Consoles/SEGA/PICO/Sonic The Hedgehog's Gameworld (Japan).md`, contexte `References/Input.Pico.Sonic.Stylus.Reference.state` (7B9C618B13F710E7122E847662A3D28A6EFAE48BFE29DE5B34FC09F4760AEF98). [Capture](../../../artifacts/Tests_Machines/Sega/Pico/ScreenShots/Pico.SonicGameworld.Scene.bmp).



| Tests | Commit | Debug Interpreter | Debug Dynarec | DebugOptimized Interpreter | DebugOptimized Dynarec | Release Interpreter | Release Dynarec |
|---|---|---:|---:|---:|---:|---:|---:|
| Ancien · 101-piki Wan-chan | aace0b6f89 | — | — | — | — | [818.830](Sega/SegaEmu/SegaEmu-tests-autres-jeux.md) | [944.200](Sega/SegaEmu/SegaEmu-tests-autres-jeux.md) |
| Ancien · Sonic Gameworld · stylet | ae54dc7f9c | [56.204](../../machines/Sega/Common/Input/Sega.Input.Audit.md) | [65.586](../../machines/Sega/Common/Input/Sega.Input.Audit.md) | — | — | [482.376](../../machines/Sega/Common/Input/Sega.Input.Audit.md) | [497.643](../../machines/Sega/Common/Input/Sega.Input.Audit.md) |
| Référence | 36107b1f9 + worktree | 62.895 | 24.224 | 484.673 | 176.156 | 460.716 | 177.679 |
| Astra 6.3 · LongIndices · 6000 trames | 40bec9730f + worktree | — | — | — | — | 1371.772 | 1564.623 |
| Astra 6.3 · LongIndices · rejeu 6000 trames | 40bec9730f + worktree | — | — | — | — | 1674.815 | 1654.968 |



### ThirtyTwoX

[Historique des FPS et temps par circuit](Sega/32X/ThirtyTwoX.Tests.FPS.md)



Scénario : **Space Harrier 32X (Europe)**, montage ThirtyTwoX PAL et manette trois boutons ; stage 1, score 1210, personnage en vol. Cartouche originale `G:/Retro/Consoles/SEGA/32X/Space Harrier (32X) (E) [!].32x`, trois BIOS AppData `32X_G_BIOS.BIN`, `32X_M_BIOS.BIN`, `32X_S_BIOS.BIN` contrôlés selon le manifeste. Contexte `References/Input.32X.SpaceHarrier.Reference.state` (2606F9603EF7842D04D867F0BA08E1D7EF65B97F8B0399B1F1704AA9842C3257). M68000, Z80 et deux SH7095 sélectionnés selon le mode. [Capture](../../../artifacts/Tests_Machines/Sega/32X/ScreenShots/ThirtyTwoX.SpaceHarrier.Scene.bmp).



| Tests | Commit | Debug Interpreter | Debug Dynarec | DebugOptimized Interpreter | DebugOptimized Dynarec | Release Interpreter | Release Dynarec |
|---|---|---:|---:|---:|---:|---:|---:|
| Ancien | aace0b6f89 | [21.880](Sega/SegaEmu/SegaEmu-tests-autres-jeux.md) | [17.820](Sega/SegaEmu/SegaEmu-tests-autres-jeux.md) | — | — | [191.250](Sega/SegaEmu/SegaEmu-tests-autres-jeux.md) | [98.470](Sega/SegaEmu/SegaEmu-tests-autres-jeux.md) |
| Référence | 36107b1f9 + worktree | 9.260 | 1.255 | 97.735 | 7.497 | 88.472 | 7.238 |
| Astra 6.3 · BIOS 32X manquants | 40bec9730f + worktree | — | — | — | — | — | — |



### MegaCdThirtyTwoX

[Historique des FPS et temps par circuit](Sega/MegaCdThirtyTwoX/MegaCdThirtyTwoX.Tests.FPS.md)



Scénario : **Corpse Killer (Europe, Mega-CD 32X)**, montage Mega-CD I + 32X PAL, carte CD 837-8015 MCE1/LC8951, manette trois boutons ; scène Airstrip, ennemi devant le réticule et santé 99. Disque original `G:/Retro/Consoles/SEGA/Mega CD/Corpse Killer (Europe) (Mega-CD 32X)/Corpse Killer (Europe) (Mega-CD 32X).cue`, BIOS AppData `eu_mcd1_9210.bin` et trois BIOS 32X contrôlés selon le manifeste. Contexte `States/MegaCdThirtyTwoX.CorpseKiller.Reference.state` (37DB6122943317ACE893E80C202901B7A727FBC2AB6F3A36ED0C24685F7144DF), créé par démarrage et entrées manette normales. Deux M68000, Z80 et deux SH7095 sélectionnés selon le mode. [Capture](../../../artifacts/Tests_Machines/Sega/MegaCdThirtyTwoX/ScreenShots/MegaCdThirtyTwoX.CorpseKiller.Scene.bmp).



| Tests | Commit | Debug Interpreter | Debug Dynarec | DebugOptimized Interpreter | DebugOptimized Dynarec | Release Interpreter | Release Dynarec |
|---|---|---:|---:|---:|---:|---:|---:|
| Ancien | aace0b6f89 | [30.770](Sega/SegaEmu/SegaEmu-tests-autres-jeux.md) | [33.500](Sega/SegaEmu/SegaEmu-tests-autres-jeux.md) | — | — | [224.240](Sega/SegaEmu/SegaEmu-tests-autres-jeux.md) | [127.550](Sega/SegaEmu/SegaEmu-tests-autres-jeux.md) |
| Référence | 36107b1f9 + worktree | 9.736 | 1.159 | 97.810 | 6.953 | 89.554 | 6.989 |
| Astra 6.3 · BIOS 32X manquants | 40bec9730f + worktree | — | — | — | — | — | — |



### Saturn

[Historique des FPS et temps par circuit](Sega/Saturn/Saturn.Tests.FPS.md)



Scénario : **NiGHTS Into Dreams PAL v1.001**, Saturn PAL, deux SH-2, RAM système 2 Mio, SCSP Legacy, bloc CD HLE, manette 3D ; Spring Valley, Claris face à la structure centrale. BIOS original AppData `Sega Saturn BIOS (EUR).bin` (96E106F740AB448CF89F0DD49DFBAC7FE5391CB6BD6E14AD5E3061C13330266F), disque original `G:/Retro/Consoles/SEGA/Saturn/Nights Into Dreams... v1.001 (1995)(Sega)(PAL)[!]/Nights Into Dreams... v1.001 (1995)(Sega)(PAL)[!].cue`. Rejeu calibré `References/Saturn.Nights.Fps.Reference.Commands.json` : 2731 trames, backup initial d'origine et pause de 305 trames liée à CKCHG352. Point de départ courant EAEC753A1A42C75C7D0EFB27682AB97DC815C850280D1F374267F68CE51E1AB3. Chauffe neutre ; mouvements analogiques X à ±40 % sur les phases 40–51 et 70–81 d'un cycle de 120 trames pendant la mesure. [Capture](../../../artifacts/Tests_Machines/Sega/Saturn/ScreenShots/Saturn.Nights.Scene.png).



| Tests | Commit | Debug Interpreter | Debug Dynarec | DebugOptimized Interpreter | DebugOptimized Dynarec | Release Interpreter | Release Dynarec |
|---|---|---:|---:|---:|---:|---:|---:|
| Ancien | ae54dc7f9c | [33.465](../../machines/Sega/Common/Input/Sega.Input.Audit.md) | — | — | — | [150.190](../../machines/Sega/Common/Input/Sega.Input.Audit.md) | — |
| Référence | 36107b1f9 + worktree | 16.513 | 1.512 | 134.087 | 7.131 | 132.018 | 7.459 |
| Refonte chip | 2b2cb4b93e + worktree | 3.998 | 0.123 | 40.455 | 0.334 | 43.322 | 0.336 |
| Astra 6.3 · Dispatch · I 30 s · D 2 × 30 s | 40bec9730f + worktree | — | — | — | — | 143.719 | 83.878 |



### Sf7000

[Historique des FPS et temps par circuit](Sega/Sf7000/Sf7000.Tests.FPS.md)



Scénario : **BOMBER**, mission 1 en vol, sol et cibles visibles, SC-3000 avec extension SF-7000 et Z80 ; région ntsc-j. Disquette originale `G:/Retro/Consoles/SEGA/SG-1000/Complete Arcade Pack Collection, The (New Zealand) (SF-7000).sf`, BIOS AppData `sf7000.rom` (FAC1A4367C7FC67BDFAB2ECFB2C59E37283B564E04BFFCDB6717478A6C613AFA). Contexte `References/Input.Sf7000.Arcade.Reference.state` (6EA488A82272D37E8A1F2C53E953A1C8F18F647DC4612F0BA7F6822A1FD88928). [Capture](../../../artifacts/Tests_Machines/Sega/SF7000/ScreenShots/Sf7000.Bomber.Scene.bmp).



| Tests | Commit | Debug Interpreter | Debug Dynarec | DebugOptimized Interpreter | DebugOptimized Dynarec | Release Interpreter | Release Dynarec |
|---|---|---:|---:|---:|---:|---:|---:|
| Ancien | ae54dc7f9c | [216.574](../../machines/Sega/Common/Input/Sega.Input.Audit.md) | [289.151](../../machines/Sega/Common/Input/Sega.Input.Audit.md) | — | — | [3340.036](../../machines/Sega/Common/Input/Sega.Input.Audit.md) | [3704.692](../../machines/Sega/Common/Input/Sega.Input.Audit.md) |
| Référence | 36107b1f9 + worktree | 216.093 | 36.674 | 4421.199 | 304.139 | 4371.828 | 301.137 |
| Refonte chip | 2b2cb4b93e + worktree | 391.767 | 388.661 | 4701.190 | 2199.309 | 4693.273 | 2203.469 |
| Astra 6.3 | 40bec9730f + worktree | 392.719 | 403.283 | 4963.226 | 2383.807 | 4726.012 | 2409.110 |
| Astra 6.3 · Registers · 30 s | 40bec9730f + worktree | — | — | — | — | 4694.245 | 2533.337 |



### Dreamcast

[Historique des FPS et temps par circuit](Sega/Dreamcast/Dreamcast.Tests.FPS.md)



Scénario : Dreamcast PAL, SH-4 200 MHz, RAM 16 Mio ; Mortal Kombat Gold Europe v1.006, mode Practice, Cyrax contre Baraka dans Church ; contexte V65 obtenu par rejeu des menus, BIOS dc_boot.bin et dc_flash.bin originaux, manette Dreamcast au port 1, bouton A maintenu, rendu Direct3D11 synchrone 640 × 480. Reprise commune de trois appels interprétés, chauffe de 10 s puis mesure de 30 s ; SH-4, ARM7DI et DSP AICA sélectionnés selon le mode. État et capture : artifacts/Tests_Machines/Sega/Dreamcast/States/ et ScreenShots/.



| Tests | Commit | Debug Interpreter | Debug Dynarec | DebugOptimized Interpreter | DebugOptimized Dynarec | Release Interpreter | Release Dynarec |
|---|---|---:|---:|---:|---:|---:|---:|
| Ancien | ae54dc7f9c | [14.243](../../machines/Sega/Common/Input/Sega.Input.Audit.md) | [94.884](../../machines/Sega/Common/Input/Sega.Input.Audit.md) | — | — | [136.230](../../machines/Sega/Common/Input/Sega.Input.Audit.md) | [156.732](../../machines/Sega/Common/Input/Sega.Input.Audit.md) |
| Référence | 36107b1f9 + worktree | 6.310 | 1.248 | 34.074 | 7.716 | 34.239 | 5.829 |
| Blocs 16 | 7192486ef + worktree | 9.732 | 20.292 | 84.706 | 58.869 | 87.378 | 57.022 |
| Optimisation 1 | af521cc5b + worktree | 10.683 | 30.671 | 85.509 | 84.398 | 90.802 | 90.864 |
| Refonte ×1 | 7bded0dc77 + worktree | 2.373 | 30.123 | 25.652 | 94.977 | 24.615 | 99.356 |
| Refonte ×8 | 7bded0dc77 + worktree | 10.763 | 104.586 | 96.871 | 348.631 | 96.838 | 353.188 |
| Refonte chip | 2b2cb4b93e + worktree | 10.164 | 91.862 | 87.524 | 272.720 | 87.605 | 288.721 |
| Refonte chip ×1 | 2b2cb4b93e + worktree | 1.986 | 24.982 | 20.759 | 80.048 | 20.993 | 81.566 |
| Astra 6.3 · KeySync ×1 · diagnostic 600 trames | 40bec9730f + worktree | — | — | — | — | 20.676 | 55.012 |
| Astra 6.3 · KeySync ×8 · diagnostic 600 trames | 40bec9730f + worktree | — | — | — | — | 82.633 | 88.560 |
