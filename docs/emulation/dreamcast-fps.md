# Dreamcast — essais de cadence SegaEmu

Essais sous Windows x64 avec le module SegaEmu et Direct3D 11. Le banc appelle `ManagedCore.RunFrame()` et chronomètre 300 trames après 90 trames de chauffe, avec les traces hors console. Il compte les images publiées et vérifie la présence de plusieurs couleurs sur une image toutes les 30 trames. Les essais avec disque utilisent le démarrage HLE et l’image GDI européenne de Sonic Adventure dans `G:\Retro`.

| Configuration | Exécution SH-4 | Disque | Images publiées | Durée | FPS | Images multicolores sur 10 |
| --- | --- | --- | ---: | ---: | ---: | ---: |
| Debug | Interpréteur | Sonic Adventure | 300 | 41,521 s | 7,23 | 9 |
| Debug | Dynarec | Sonic Adventure | 300 | 149,314 s | 2,01 | 4 |
| Release | Interpréteur | Sonic Adventure | 300 | 3,465 s | 86,57 | 9 |
| Release | Dynarec | Sonic Adventure | 300 | 14,139 s | 21,22 | 4 |
| Debug | Interpréteur | Aucun | — | — | BIOS requis | — |
| Debug | Dynarec | Aucun | — | — | BIOS requis | — |
| Release | Interpréteur | Aucun | — | — | BIOS requis | — |
| Release | Dynarec | Aucun | — | — | BIOS requis | — |

La cadence émulée en fin d’essai est de 59,945 Hz. La mesure inclut les images publiées dont le contenu peut se répéter. La dernière image du dynarec est uniforme dans les deux configurations. La dernière image de l’interpréteur contient 42 couleurs. La scène affichée et la progression du jeu divergent entre les modes.

Les quatre tentatives sans disque s’arrêtent au démarrage sur `No BIOS file found`. SegaEmu recherche notamment `dc/dc_boot.bin` dans le dossier système de la session.

Un essai avec deux fichiers synthétiques a confirmé que les champs de firmware SegaEmu copient les données vers `system/dc/dc_boot.bin` et `system/dc/dc_flash.bin`. Le chargeur retrouve ces fichiers et donne la priorité à `saves/dc_nvmem.bin` lorsque la machine a déjà sauvegardé sa flash. Les quatre mesures sans disque nécessitent encore un véritable BIOS Dreamcast de 2 Mio.

## Mesures après le raccordement à l’API publique de Chips

SegaEmu compile en Debug et en Release après suppression de l’accès aux types internes de Chips. Les mesures ci-dessous reprennent Direct3D 11, le même GDI européen, 90 trames de chauffe et 300 appels à `RunFrame()` chronométrés. Le temps de comptage des couleurs est exclu.

| Configuration | Exécution SH-4 | Disque | Images publiées | Durée | FPS | Images multicolores sur 10 |
| --- | --- | --- | ---: | ---: | ---: | ---: |
| Debug | Interpréteur | Sonic Adventure | 300 | 47,983 s | 6,25 | 9 |
| Debug | Dynarec | Sonic Adventure | 300 | 88,723 s | 3,38 | 4 |
| Release | Interpréteur | Sonic Adventure | 300 | 3,405 s | 88,10 | 9 |
| Release | Dynarec | Sonic Adventure | 300 | 16,202 s | 18,52 | 4 |
| Debug | Interpréteur | Aucun | — | — | BIOS requis | — |
| Debug | Dynarec | Aucun | — | — | BIOS requis | — |
| Release | Interpréteur | Aucun | — | — | BIOS requis | — |
| Release | Dynarec | Aucun | — | — | BIOS requis | — |

Les deux builds dynarec produisent une image à 42 couleurs au contrôle de la trame 210, puis une image uniforme à chacun des contrôles de la trame 240 à la trame 390. La dernière image de l’interpréteur contient 42 couleurs dans les deux builds. La cadence émulée affichée est de 59,945 Hz dans les quatre essais avec disque. Les quatre essais sans disque se terminent sur `No BIOS file found` avant la première trame.

### Comparaison de la séquence vidéo en Release

Un essai distinct a enregistré le CRC de 720 trames par mode. Les trames 39 à 299 du dynarec ont exactement les mêmes CRC que les trames 340 à 600 de l’interpréteur, dans le même ordre. Ensuite, les séquences divergent. L’image uniforme de CRC `96337654` est présente de la trame 530 à 600 en interpréteur et de la trame 229 à 509 en dynarec. Le dynarec publie une autre image à la trame 510. L’image uniforme de la trame 390 des essais précédents correspond donc à une transition plus longue dans ce mode.

Les FPS de la série de 300 trames incluent des phases de la scène différentes pour chaque moteur. La part du coût attribuable au dynarec SH-4 et la cause de l’écart de progression restent à déterminer.

### Profil Release sur la même séquence

Les deux modes ont été chronométrés sur les 261 images communes, trames 340 à 600 pour l’interpréteur et 39 à 299 pour le dynarec. Le CRC de la séquence de CRC d’images était `fd24d5b3` dans les deux modes.

| Mode | Durée des 261 appels à `RunFrame()` | FPS |
| --- | ---: | ---: |
| Interpréteur | 2,810 s | 92,89 |
| Dynarec | 12,892 s | 20,25 |

Le dynarec prend environ 4,6 fois plus de temps pour produire cette séquence. Une trace .NET distincte donne 20,24 FPS. La boucle `Sh4X64Recompiler.MainLoop` domine les piles échantillonnées du thread appelant `RunFrame()`. Les attentes des threads système dominent le profil global. Le profil .NET ne résout pas les blocs x64 émis à l’exécution. Il localise le coût dans la boucle, où le code généré appelle notamment le gestionnaire de blocs C# depuis le code natif, mais ne chiffre pas le coût de chacune de ces opérations.

Un build temporaire instrumenté a produit les mêmes 261 trames du dynarec en 12,926 s (20,19 FPS). Il a compté 862 189 420 appels au gestionnaire de blocs depuis la boucle x64, tous sans traduction MMU, 3 143 entrées dans la compilation de blocs, 1 943 736 fins de tranche et aucun appel au gestionnaire de chaînage.

La boucle x64 de la source appelle `bm_GetCodeByVAddr` en C++ natif. Le port C# fait ce même appel à travers un point d’entrée .NET `UnmanagedCallersOnly`, puis charge le pointeur du bloc. Les compteurs établissent la fréquence du passage entre code natif et C#. Un essai comparatif supprimant ce passage sur les accès sans MMU serait nécessaire pour mesurer sa part dans le ralentissement.

### Accès direct à la FPCB en x64

Sonic Adventure, Windows x64, Release, Direct3D 11. Le même banc a exécuté 38 trames de chauffe, puis chronométré les appels à `RunFrame()` des trames 39 à 299. Le calcul des empreintes est exclu du temps mesuré.

| Dynarec x64 | Durée | FPS |
| --- | ---: | ---: |
| Avant, recherche de bloc via .NET | 11,926 s | 21,89 |
| Après, lecture directe de la FPCB lorsque la MMU est désactivée | 6,324 s | 41,27 |

Le débit augmente de 88,5 %. Les deux séquences ont la même empreinte SHA-256 des pixels, `91e21177d97c88a0a95017620ce8b1b6ef66f6fe8c342b5ff2a290a144b590fb`. Le calcul des cycles est identique dans les deux builds. Le code émis relit l’état MMU à chaque recherche. La traduction d’adresse conserve le chemin existant lorsque la MMU est active, un cas que ces 261 trames ne couvrent pas.

### Correction du calcul des cycles SH-4

Le décodeur Flycast normalise le coût des blocs avec `config::Sh4Clock`, en MHz. Le port utilisait la fréquence matérielle exprimée en Hz. À 200 MHz, le mauvais diviseur ramenait le coût des blocs du jeu à un cycle après arrondi et application du minimum. Le décodeur lit maintenant le réglage en MHz. L’essai dynarec utilise également l’accès natif à la FPCB.

| Release, Direct3D 11 | Trames chronométrées | Durée | FPS |
| --- | ---: | ---: | ---: |
| Interpréteur standard | 91 à 390 | 3,582 s | 83,76 |
| Dynarec, cycles corrigés | 91 à 390 | 2,743 s | 109,39 |

Sur 720 trames relevées par moteur, les pixels sont identiques pour 216 images au même numéro de trame. Le meilleur rapprochement dans la plage de ±350 trames donne 421 images identiques avec 164 trames d’avance pour le dynarec. Les FPS ci-dessus utilisent les mêmes numéros de trame, avec des progressions différentes.

### Comparaison à facteur de cycles égal

Flycast applique en mode standard un facteur de 8 aux cycles de l’interpréteur et un facteur de 1 à ceux du décodeur dynarec. Un build temporaire a utilisé un facteur de 1 pour les deux moteurs, avec les autres réglages identiques. Il a mesuré 15,68 FPS en interpréteur et 117,97 FPS en dynarec sur les trames 91 à 390. Ce build sert au diagnostic temporel.

Avec ce facteur égal, 103 images correspondent au même numéro de trame. Le premier écart vidéo est à la trame 2. L’interpréteur publie sa première image à 9 979 200 cycles et s’arrête au PC `8C0084F8`. Le dynarec ne publie sa première image qu’à la trame 3. À la fin de la trame 2, il atteint 9 980 544 cycles au PC `8C008348`. Le facteur explique une partie du décalage de progression. La première divergence d’instructions reste à isoler.

Un contrôle du code machine a écarté une erreur d’adressage des lectures signées 8 et 16 bits. Lorsque le mappage rapide est actif, le dynarec émet `0F BE 04 08` et `0F BF 04 08`, qui utilisent tous deux `[rax + rcx]`, comme la source. Le nouvel essai Release standard reproduit 216 images identiques sur 720 au même numéro et un premier écart à la trame 3. Les trames 91 à 390 donnent 82,10 FPS en interpréteur et 111,23 FPS en dynarec.

### Trace du démarrage à facteur égal

La trace des registres généraux et de PR correspond aux 37 957 premières entrées de bloc comparables. Au quatrième bloc, au PC `8C0083C0`, le budget de la tranche vaut déjà 328 cycles en interpréteur et 326 en dynarec. Le premier écart de registres en alignant les entrées de bloc apparaît dans la boucle à `8C00909A`.

Le code invité charge `A05F6900` et attend le bit 3 de `SB_ISTNRM`, correspondant à `ScanInt1`. Une itération répétée coûte 2 cycles à l’interpréteur et 7 au bloc compilé dans la trace à facteur égal. Le code Flycast réinitialise le calcul d’émission parallèle et de latence mémoire à chaque bloc du décodeur, tandis que l’interpréteur conserve cet état entre les instructions.

Le premier changement de statut observé dans la boucle produit `R0 = 0x10` à l’horloge du planificateur 267 008 dans les deux moteurs. La boucle se termine au PC `8C0090A2` avec `R0 = 0x18` et l’horloge 3 304 896 dans les deux modes. Les budgets résiduels sont de 446 cycles en interpréteur et 439 en dynarec. Les 471 753 lectures observées en dynarec et les 524 288 premières enregistrées en interpréteur montrent que le nombre de tours de boucle diffère. Le premier désaccord de la trace alignée par nombre d’instructions ne démontre donc pas un écart du moment où Holly signale l’événement. L’écart de progression vidéo reste à localiser après cette boucle.

### Première image du framebuffer à facteur égal

Après la sortie de la boucle Holly, les empreintes des registres généraux et de PR correspondent sur les 65 536 entrées de bloc dynarec relevées, jusqu’au cycle de planificateur 3 569 216 du dynarec. Un premier décalage de tranche est visible au 26ᵉ bloc, à `8C0091AC`. Les registres relevés correspondent, alors que les horloges du planificateur diffèrent de 448 cycles.

| Événement | Interpréteur | Dynarec |
| --- | ---: | ---: |
| Première écriture de `0x00000000` à `FB_R_CTRL` | 3 304 896 cycles | 3 304 896 cycles |
| Écriture de `0x0000000D` à `FB_R_CTRL` | 8 295 168 cycles | 11 632 768 cycles |
| Première publication du framebuffer | VBlank 2 | VBlank 3 |

Au deuxième VBlank, la même zone VRAM est surveillée et marquée modifiée dans les deux modes. Le bit `fb_enable` est à 1 en interpréteur et encore à 0 en dynarec. Aucun rendu TA ne précède cette première publication. L’écriture qui active la lecture du framebuffer arrive 3 337 600 cycles plus tard en dynarec. L’écart se situe donc en amont de la publication dans RML. La séquence d’exécution qui retarde cette écriture reste à isoler.

### Copie du logo d’amorçage à facteur égal

L’image de démarrage exécute à `8C008348` une boucle qui lit un mot de 32 bits avec post-incrément, l’écrit en VRAM avec pré-décrément, décrémente son compteur et revient au début. Les deux moteurs partent du même compteur de 307 200 mots et terminent à `8C008350` avec `R4 = 0x8D000000`, `R1 = 0xA5200000` et `R7 = 0`. Le premier tour dynarec fait partie du bloc d’entrée, puis 307 199 entrées sont relevées au PC de la boucle.

| Point de la séquence | Interpréteur | Dynarec |
| --- | ---: | ---: |
| Début de la copie ou premier retour à la boucle | 6 575 744 cycles | 8 889 664 cycles |
| Sortie de la copie | 7 190 400 cycles | 11 040 512 cycles |
| Sortie de l’attente suivante sur `SB_ISTNRM` | 8 295 168 cycles | 11 632 768 cycles |

Les valeurs sont celles de l’horloge du planificateur aux points relevés. La copie débite environ 2 cycles par mot en interpréteur et 7 en dynarec. Un retard était déjà présent dans la préparation du logo, où les deux moteurs exécutent 26 063 passages par `8C008EE4`. Le registre vidéo est activé à la même étape du programme invité, après la copie puis l’attente sur `SB_ISTNRM`. Le dynarec atteint cette attente trop tard pour l’événement observé par l’interpréteur à 8 295 168 cycles. Celui qu’il observe arrive 3 337 600 cycles plus tard. Ce test relie la première image décalée à la comptabilisation des cycles en amont, sans établir un écart entre le port et Flycast sur ces instructions.

Les entrées des quatre opcodes dans `sh4_opcode_list.cpp` et dans le port ont les mêmes classes et coûts d’émission. En mode standard sans MMU, le calcul Flycast ajoute deux cycles aux premiers accès mémoire après réinitialisation. Le décodeur réinitialise ce compteur pour chaque bloc. Dans la boucle, le chargement et l’écriture coûtent alors trois cycles chacun, `DT` s’exécute en parallèle et `BF` coûte un cycle. On retrouve les sept cycles mesurés. Dans l’interpréteur à facteur 1, le quota de pénalités a déjà été consommé et le calcul d’émission parallèle se poursuit d’un tour au suivant. La boucle stabilisée coûte deux cycles. Ces coûts correspondent au modèle de la source pour ce cas précis.

La boucle x64 et l’interpréteur utilisent, comme la source, des tranches de 448 cycles. Ils déclenchent le planificateur lorsque son compteur passe sous zéro et traitent ensuite les interruptions en attente. Les traces du logo établissent le retard de l’écriture de `FB_R_CTRL` dans SegaEmu. L’écart résiduel entre SegaEmu et Flycast demande une comparaison par moteur au même instant émulé.

Le saut de contrôle des blocs x64 avec MMU active calcule désormais son déplacement depuis l’adresse exécutable, comme le contrôle du code invité qui suit. Cette correction vise le cas où les adresses d’écriture et d’exécution du cache diffèrent. `RetroMediaLab.Chips` compile en Release avec zéro erreur. Le démarrage du logo tracé ci-dessus utilise la MMU désactivée et ne couvre pas ce saut.

## Matrice après les corrections SH-4

Windows x64, Direct3D 11, profils standard. Chaque essai avec disque exécute Sonic Adventure (Europe) depuis son image GDI dans `G:\Retro`. Après 90 trames de chauffe, le chronomètre couvre 300 appels à `RunFrame()`, chacun produisant un nouveau numéro de séquence vidéo. Les quatre essais avec disque avancent de 1 000 912 640 cycles du planificateur. Les FPS indiquent le débit du banc. Les scènes des deux moteurs peuvent différer à un même numéro de trame.

| Build | Moteur SH-4 | Avec disque | Durée | Sans disque |
| --- | --- | ---: | ---: | --- |
| Debug | Interpréteur | 7,14 FPS | 42,040 s | BIOS absent, aucune trame |
| Debug | Dynarec | 44,50 FPS | 6,741 s | BIOS absent, aucune trame |
| Release | Interpréteur | 82,95 FPS | 3,617 s | BIOS absent, aucune trame |
| Release | Dynarec | 109,56 FPS | 2,738 s | BIOS absent, aucune trame |

Les quatre démarrages sans disque retournent `No BIOS file found`. Ces essais utilisent un dossier de session neuf, sans fichier `dc_boot.bin`.

### Nouvel essai après raccordement des X76F100

Windows x64, Direct3D 11, 90 trames de chauffe et 300 appels à `RunFrame()` chronométrés par mode. Chaque essai Sonic Adventure a publié 300 nouveaux numéros de séquence et avancé de 1 000 912 640 cycles du planificateur.

| Build | SH-4 | Avec disque | Durée | Sans disque |
| --- | --- | ---: | ---: | --- |
| Debug | Interpréteur | 6,35 FPS | 47,210 s | BIOS absent, aucune trame |
| Debug | Dynarec | 27,88 FPS | 10,761 s | BIOS absent, aucune trame |
| Release | Interpréteur | 86,87 FPS | 3,453 s | BIOS absent, aucune trame |
| Release | Dynarec | 115,24 FPS | 2,603 s | BIOS absent, aucune trame |

Les quatre exécutions sans disque se terminent avant la première trame, avec le message `No BIOS file found`. Chaque exécution part d’un dossier de session neuf.

Trois répétitions en Debug dynarec sur le même GDI ont donné **27,39 FPS**, **27,52 FPS** et **25,09 FPS**, avec 300 trames et 1 000 912 640 cycles émulés à chaque essai. Le processus a consommé respectivement 10,984 s, 10,938 s et 12,297 s de temps CPU cumulé. La baisse par rapport au relevé de 44,50 FPS se reproduit. Sa cause reste à isoler.

### Boucle de dispatch x64

La boucle conserve la lecture de l’état MMU avant chaque bloc. Quand la MMU est désactivée, le chargement dans la FPCB enchaîne directement sur l’appel du bloc. Le contrôle des cycles se fait en mémoire, avec la même borne de tranche et les mêmes appels d’interruption.

Avec le commit `01bdd9d38` comme référence, le banc a mesuré 7,15 et 9,32 FPS en Debug puis 29,81 et 31,65 FPS en Release. L’essai Release avec la nouvelle boucle a mesuré 36,55 FPS. Ces passages ont eu lieu avec un jeu concurrent actif. Un relevé de deux secondes a compté 26,44 secondes CPU pour son processus. Le banc Release a consommé 7,16 et 7,38 secondes CPU avant la modification et 7,23 après. Ces relevés ne permettent pas d’attribuer un gain à la modification.

Les cinq passages ont publié 300 trames et avancé de 1 000 912 640 cycles chacun. Les empreintes SHA-256 de la séquence de pixels concordent. Ce GDI couvre le chemin FPCB avec la MMU désactivée.

### Comparaison Release après reprise

Sonic Adventure (GDI Europe), Windows x64, Direct3D 11, dynarec, rendu multithread désactivé. Les deux binaires utilisent le même banc, une session neuve par passage et le démarrage HLE. Chaque mesure couvre 300 appels à `RunFrame()` après 90 appels de chauffe. Le calcul des empreintes est hors chronomètre. Le processus concurrent `tlou-i` était absent au contrôle avant la série.

La référence est reconstruite à partir de `81b14bb72` avec les cinq fichiers SH-4 modifiés lors du relevé à 109,56 FPS, repris dans leur version enregistrée par `01bdd9d38`. Le binaire exact du relevé historique n’a pas été conservé. L’état actuel inclut les modifications locales de la boucle x64.

| Ordre | Version | FPS | Durée | Temps CPU du processus |
| ---: | --- | ---: | ---: | ---: |
| 1 | Référence reconstruite | 114,97 | 2,609 s | 3,438 s |
| 2 | Actuelle | 109,65 | 2,736 s | 3,781 s |
| 3 | Actuelle | 117,16 | 2,561 s | 3,453 s |
| 4 | Référence reconstruite | 98,57 | 3,043 s | 4,219 s |
| 5 | Référence reconstruite | 107,11 | 2,801 s | 4,047 s |
| 6 | Actuelle | 106,25 | 2,823 s | 3,969 s |

Les six passages ont publié 300 images, avancé de 1 000 912 640 cycles et produit la même empreinte SHA-256 des images, `A2BDD29C8687F73ACD059666A3332EBC66988F89BFBC22BCED2107D40860FC4A`. Les médianes de 107,11 FPS pour la référence reconstruite et 109,65 FPS pour la version actuelle se situent dans des plages qui se recouvrent. La baisse Release ne se reproduit pas dans cette comparaison.

### Comparaison Debug après reprise

Même banc et mêmes réglages que la comparaison Release, avec les deux binaires compilés en Debug.

| Ordre | Version | FPS | Durée | Temps CPU du processus |
| ---: | --- | ---: | ---: | ---: |
| 1 | Référence reconstruite | 46,50 | 6,452 s | 6,922 s |
| 2 | Actuelle | 46,66 | 6,430 s | 7,047 s |
| 3 | Actuelle | 47,18 | 6,359 s | 6,969 s |
| 4 | Référence reconstruite | 46,35 | 6,473 s | 7,078 s |

Les quatre passages ont publié 300 images, avancé de 1 000 912 640 cycles et produit la même empreinte SHA-256 que les passages Release. La baisse historique à 27,88 FPS ne se reproduit pas. La comparaison ne permet pas d’associer ce relevé historique à une modification précise du SH-4.

### Démarrage sur le BIOS sans disque

Les quatre configurations démarrent avec `dc_boot.bin` et `dc_flash.bin` depuis `%APPDATA%\Retro Media Lab\Emulation\Machines\sega\Firmware`. Le banc les passe via les champs de firmware SegaEmu. Chaque essai utilise une session neuve et mesure 300 appels à `RunFrame()` après 90 trames de chauffe, en Direct3D 11. Le calcul des empreintes est exclu du chronométrage.

| Build | SH-4 | Images publiées | Durée | FPS publiées | Appels RunFrame/s |
| --- | --- | ---: | ---: | ---: | ---: |
| Debug | Interpréteur | 252 | 108,161 s | 2,33 | 2,77 |
| Debug | Dynarec | 300 | 7,768 s | 38,62 | 38,62 |
| Release | Interpréteur | 252 | 13,436 s | 18,76 | 22,33 |
| Release | Dynarec | 300 | 6,468 s | 46,38 | 46,38 |

Chaque essai a avancé de 1 000 912 192 cycles émulés sur le passage chronométré. Les empreintes des images publiées correspondent entre Debug et Release pour un même moteur. L’interpréteur publie 252 nouvelles images pour 300 appels. Le débit est indiqué séparément pour éviter de compter les appels sans nouvelle image comme des images publiées. Ces mesures sur le BIOS n’établissent pas le débit de Sonic Adventure.

### Comparaison des chemins de démarrage avant activation du rendu multithread

Même version de SegaEmu et même machine hôte, après 90 appels de chauffe. Le chronomètre couvre 120 appels. Le démarrage HLE monte le GDI sans firmware externe. Les deux autres essais fournissent le BIOS réel. Les FPS comptent les nouvelles images. Le temps CPU cumulé inclut les autres fils du processus et le calcul des empreintes. Un relevé de 2,04 s pendant la série montre 23,89 s CPU pour le jeu actif sur le PC.

| Build | SH-4 | Démarrage | Images publiées | FPS | Temps CPU |
| --- | --- | --- | ---: | ---: | ---: |
| Debug | Dynarec | HLE + GDI | 120 | 8,88 | 12,547 s |
| Debug | Dynarec | BIOS sans disque | 120 | 32,26 | 2,703 s |
| Debug | Dynarec | BIOS + GDI | 120 | 17,40 | 2,406 s |
| Debug | Interpréteur | HLE + GDI | 120 | 1,32 | 32,906 s |
| Debug | Interpréteur | BIOS sans disque | 72 | 0,81 | 32,672 s |
| Debug | Interpréteur | BIOS + GDI | 72 | 0,95 | 32,281 s |
| Release | Dynarec | HLE + GDI | 120 | 18,85 | 3,266 s |
| Release | Dynarec | BIOS sans disque | 120 | 95,68 | 1,625 s |
| Release | Dynarec | BIOS + GDI | 120 | 93,69 | 1,625 s |
| Release | Interpréteur | HLE + GDI | 120 | 37,87 | 2,312 s |
| Release | Interpréteur | BIOS sans disque | 72 | 12,29 | 4,016 s |
| Release | Interpréteur | BIOS + GDI | 72 | 14,45 | 3,859 s |

Chaque passage avance d’environ 400,36 millions de cycles émulés. Les deux démarrages sur BIOS réel en dynarec publient la même séquence d’images dans cette fenêtre, avec et sans GDI. En Debug, l’interpréteur consomme environ 32 à 33 s CPU dans les trois cas. La différence de débit publié tient en partie aux 48 appels sans nouvelle image sur le BIOS. La dispersion des durées murales sous charge empêche de conclure à une régression du code avec ces seules mesures.


## BIOS réel avec et sans Sonic Adventure

Relevé du 28 novembre 2026 sur le worktree actuel, avec SegaEmu sous Windows x64 et Direct3D 11. Les huit sessions utilisent `dc_boot.bin` et `dc_flash.bin`. Les essais avec disque montent le GDI de Sonic Adventure (Europe) sous `G:\Retro`. Chaque processus effectue 90 appels de chauffe, puis chronomètre 120 appels à `RunFrame()`. Les FPS comptent chaque nouveau numéro de séquence vidéo.

| Build | SH‑4 | Disque | Images | Durée | FPS publiées | Appels/s |
| --- | --- | --- | ---: | ---: | ---: | ---: |
| Debug | Interpréteur | Aucun | 72 | 14,802 s | 4,86 | 8,11 |
| Debug | Interpréteur | Sonic Adventure | 72 | 14,769 s | 4,88 | 8,13 |
| Debug | Dynarec | Aucun | 120 | 1,144 s | 104,92 | 104,92 |
| Debug | Dynarec | Sonic Adventure | 120 | 1,137 s | 105,56 | 105,56 |
| Release | Interpréteur | Aucun | 72 | 1,533 s | 46,96 | 78,26 |
| Release | Interpréteur | Sonic Adventure | 72 | 1,577 s | 45,64 | 76,07 |
| Release | Dynarec | Aucun | 120 | 0,670 s | 179,06 | 179,06 |
| Release | Dynarec | Sonic Adventure | 120 | 0,683 s | 175,74 | 175,74 |

Les valeurs concernent la phase de démarrage avec le BIOS et le disque monté le cas échéant. La fenêtre mesurée ne valide pas le débit en jeu. Sur cette fenêtre, l’interpréteur publie 72 images distinctes pour 120 appels. Le banc n’a pas comparé les pixels ni les cycles entre moteurs.

## Raccordement

Le démarrage avec le GDI a exercé le chargement par le lecteur GD-ROM, le firmware HLE, l’exécution SH-4 et le chemin de présentation Direct3D 11. L’archive de la police HLE est présente dans la DLL principale et son entrée `biosfont.bin` de 519 984 octets est lisible. Les écritures directes de Reios et du lecteur HLE passent par le chemin d’invalidation du cache de blocs SH-4.

Le lecteur GD-ROM conserve les 96 octets de sous-canal d’un secteur d’image qui les fournit. Un test sur des secteurs synthétiques a vérifié la copie des 96 octets et leur effacement après une lecture manquante ou sans sous-canal.

Holly adresse les registres du BBA ou du modem suivant la configuration de la machine. SegaEmu lit les options `segaemu_emulate_bba` et `segaemu_dcnet_server` au démarrage. Les deux contrôleurs passent par le répartiteur réseau de la session Dreamcast.

Un essai sur le décodeur d’adresses Holly de la DLL Release a vérifié les deux identifiants du modem à `0x00600000` et `0x00600004` ainsi que la lecture et l’écriture en RAM BBA à `0x01840002`. Chaque périphérique répond uniquement dans le mode qui le sélectionne.

Un essai en Release a réinitialisé le modem via le registre Holly `0x00600480`. Il a lu la somme de contrôle du contrôleur `0xea3c`, puis celle du DSP `0xf083` après 50 ms émulées. Après 100 ms, le registre de configuration est revenu à sa valeur normale `0x76`.

Un démarrage de Sonic Adventure en Release, avec le BBA activé et le SH-4 en interpréteur, a vérifié la signature GAPS, le pointeur des capacités PCI du RTL8139 et le masquage du modem. Une écriture G2 DMA avec un décalage de `0x7ffe` s’est poursuivie au début de la RAM après la fin de la zone. SegaEmu a publié une image pendant les 90 trames de cet essai.

Un essai sur `127.0.0.1` a vérifié l’envoi et la réception d’octets PPP pour le modem. Pour le BBA, il a vérifié le prologue DCNet, les trames sortantes, le réassemblage d’une trame reçue en plusieurs lectures TCP et l’arrêt sur DHCP Release.

Un essai UDP local en Release a remplacé uniquement le nom du serveur dans une copie temporaire du module. Le module a envoyé une requête de découverte de 5 octets et décodé deux points d’accès. Il a émis des paquets PING de 13 octets vers chacun, relancé les deux points restés silencieux après 521 ms mesurées, puis sélectionné celui qui a retourné cinq réponses PONG. Le transport PicoTCP reste à porter.

SegaEmu expose `SaveState` et `LoadState` pour la Dreamcast lorsque les conditions de `CanSave()` sont remplies. Le sérialiseur appelle les deux puces X76F100 dans l’ordre de la source puis écrit les champs de la section système présents en mode console. Le fournisseur des autres périphériques Naomi et de la cartouche reste nécessaire en mode arcade.

Le premier essai de reprise après 90 trames de Sonic Adventure a révélé un décalage d’environ 16,69 millions de cycles dès la première trame. Les sept sections du planificateur pointaient toutes vers l’événement zéro. Elles utilisent désormais leurs identifiants d’enregistrement respectifs, dans l’ordre de la source.

Après correction, les deux moteurs Release ont écrit et relu 27 785 294 octets. L’horloge SH-4 retrouve sa valeur au chargement. Chacune des cinq trames suivantes a la même horloge et la même empreinte des pixels que la séquence sans chargement, au sein de chaque moteur. Le même résultat a été obtenu en Release via `ManagedCore.SaveState()` et `ManagedCore.LoadState()`.

## Matrice du 29 novembre 2026

Builds x64 correspondant au commit `3dbb0a8ec`, avec Direct3D 11 et le BIOS Dreamcast réel. Chaque session démarre dans un profil neuf, avec ou sans le GDI européen de Sonic Adventure sous `G:\Retro`. Le banc effectue 90 appels de chauffe, puis chronomètre 600 appels à `RunFrame()`. Les FPS comptent uniquement les nouveaux numéros de séquence vidéo.

| Build | SH-4 | Disque | Images publiées | Durée | FPS publiées | Appels/s |
| --- | --- | --- | ---: | ---: | ---: | ---: |
| Debug | Interpréteur | Aucun | 552 | 81,717 s | 6,76 | 7,34 |
| Debug | Interpréteur | Sonic Adventure | 552 | 76,535 s | 7,21 | 7,84 |
| Debug | Dynarec | Aucun | 600 | 11,786 s | 50,91 | 50,91 |
| Debug | Dynarec | Sonic Adventure | 600 | 14,473 s | 41,46 | 41,46 |
| Release | Interpréteur | Aucun | 552 | 6,852 s | 80,56 | 87,56 |
| Release | Interpréteur | Sonic Adventure | 552 | 6,972 s | 79,17 | 86,06 |
| Release | Dynarec | Aucun | 600 | 3,379 s | 177,58 | 177,58 |
| Release | Dynarec | Sonic Adventure | 600 | 4,181 s | 143,51 | 143,51 |

Les huit essais ont terminé sans plantage. La fenêtre chronométrée couvre le démarrage et le chargement initial. Le décor noir observé ensuite contre Chaos 0 demeure et ces mesures ne valident pas le débit en jeu avec un rendu complet.

### Après correction de FMOV 64 bits

Même BIOS, GDI, réglages et fenêtre de mesure, avec la restitution des deux mots de `FMOV` corrigée dans le dynarec x64.

| Build | SH-4 | Disque | Images publiées | Durée | FPS publiées | Appels/s |
| --- | --- | --- | ---: | ---: | ---: | ---: |
| Debug | Interpréteur | Aucun | 552 | 80,850 s | 6,83 | 7,42 |
| Debug | Interpréteur | Sonic Adventure | 552 | 73,065 s | 7,55 | 8,21 |
| Debug | Dynarec | Aucun | 600 | 11,645 s | 51,53 | 51,53 |
| Debug | Dynarec | Sonic Adventure | 600 | 14,612 s | 41,06 | 41,06 |
| Release | Interpréteur | Aucun | 552 | 6,893 s | 80,08 | 87,05 |
| Release | Interpréteur | Sonic Adventure | 552 | 6,843 s | 80,67 | 87,69 |
| Release | Dynarec | Aucun | 600 | 3,612 s | 166,09 | 166,09 |
| Release | Dynarec | Sonic Adventure | 600 | 4,161 s | 144,19 | 144,19 |

Les huit essais ont terminé sans plantage. Un essai distinct avec des commandes de manette, en dynarec Release et Direct3D 11, a terminé 9 000 appels. À la trame 7 200, 86,43 % des pixels dépassent le seuil de luminosité du banc, contre 1,82 % avant correction. Le débit sur les 1 800 appels suivants atteint 157,34 FPS. Ce relevé de gameplay utilise une fenêtre différente des huit essais de démarrage.

## Sonic Adventure sur les cinq backends

Chaque essai prolongé exécute 18 000 appels. Le tableau donne les FPS des images effectivement publiées sur les 1 800 derniers appels. Les essais Release démarrent à froid et les deux moteurs peuvent atteindre des scènes différentes. Les essais Debug démarrent depuis la sauvegarde française.

| Backend | Release interpréteur | Release dynarec | Debug interpréteur | Debug dynarec |
| --- | ---: | ---: | ---: | ---: |
| Direct3D 9 | 96,06 | 101,78 | 12,93 | 59,32 |
| Direct3D 11 | 115,44 | 158,31 | 13,08 | 57,90 |
| Direct3D 11 OIT | 86,68 | 161,10 | 12,74 | 56,02 |
| OpenGL | 113,40 | 176,13 | 13,32 | 54,85 |
| Vulkan | 94,22 | 93,59 | 9,98 | 33,37 |

Le [relevé CSV](../../artifacts/dreamcast-diagnostic/sonic-adventure/matrice.csv) indique aussi le débit global, le nombre d’images publiées et le nombre de captures de chaque essai. Les captures se trouvent dans [le dossier du banc](../../artifacts/dreamcast-diagnostic/sonic-adventure/).

### Combat contre Chaos 0

Les essais partent de la même sauvegarde française et couvrent 1 800 appels. Les valeurs correspondent aux FPS des images publiées. Vulkan en publie environ 1 350 sur ce passage, contre 1 799 pour OpenGL et Direct3D 11 avec ou sans OIT.

| Backend | Release interpréteur | Release dynarec | Debug interpréteur | Debug dynarec |
| --- | ---: | ---: | ---: | ---: |
| Direct3D 9 | 63,00 | 112,19 | 6,64 | 49,03 |
| Direct3D 11 | 66,84 | 129,47 | 6,53 | 51,51 |
| Direct3D 11 OIT | 66,44 | 125,46 | 6,63 | 48,45 |
| OpenGL | 68,68 | 143,48 | 6,68 | 53,20 |
| Vulkan | 48,65 | 96,49 | 3,96 | 37,63 |

Les 20 essais partent du cycle SH‑4 35 533 401 344 et atteignent le cycle 41 538 876 288, avec le PC à `8C00FA00` aux deux bornes. Les 40 paires de fichiers BMP appariées par configuration, backend et numéro d’appel diffèrent entre interpréteur et dynarec. Le compteur commun établit la durée émulée de l’essai. La fidélité du rendu entre les deux moteurs reste à établir. Les mesures Direct3D 9 ont été relancées avec la sélection automatique des adaptateurs après l’échec de création du périphérique sur l’adaptateur par défaut. [Journaux et captures du combat](../../artifacts/dreamcast-diagnostic/sonic-adventure/chaos0/)

### Comparatifs du dynarec x64

Un essai diagnostique a ramené uniquement le ratio de cycles de l’interpréteur de 8 à 1, sans changer les autres options du mode strict. Sur la sauvegarde de Chaos 0, 13 des 15 captures appariées en Release sous Direct3D 11 sont alors identiques à celles du dynarec, dont celle à 1 800 appels. Aux appels 4 et 5, trois pixels sur 307 200 diffèrent par image, avec un écart maximal d’un niveau sur un canal RGB. Le ratio normal a été rétabli. [Captures du test](../../artifacts/dreamcast-diagnostic/sonic-adventure/chaos0-premier-ecart/)

Chaque comparatif alterne les deux variantes sur trois paires en Release avec Direct3D 11, depuis la même sauvegarde. Les FPS ci-dessous portent sur les 1 800 derniers appels de chaque essai.

| Comparatif | Référence, FPS médians | Variante, FPS médians |
| --- | ---: | ---: |
| Vérification du code recompilé | Scalaire 153,63 | SIMD 149,26 |
| Résolution des blocs statiques | FPCB 152,44 | Chaînage direct 151,20 |

Les deux variantes testées ont produit des gains ponctuels. Les trois paires ne montrent pas de gain reproductible sur cette fenêtre. Pour chaque comparatif, les 12 captures appariées sont identiques octet pour octet et les six essais atteignent le même compteur de cycles SH‑4. [Mesures SIMD](../../artifacts/dreamcast-diagnostic/simd-comparatif/mesures.csv) · [Mesures du chaînage](../../artifacts/dreamcast-diagnostic/chainage-direct/comparatif/mesures.csv)
## Autres jeux Dreamcast en dynarec Release

Essais Direct3D 11 depuis un démarrage à froid, avec 7 200 appels par disque. Les FPS mesurent les images publiées. La dernière fenêtre couvre 1 800 appels et peut correspondre à un menu, une démo ou une scène de jeu selon le disque.

| Jeu | FPS moyens | FPS dernière fenêtre | Captures |
| --- | ---: | ---: | ---: |
| Crazy Taxi | 172,02 | 215,52 | 10 |
| Grandia II | 118,35 | 113,91 | 10 |
| Mortal Kombat Gold | 140,71 | 172,04 | 10 |
| Sega Rally 2 | — | — | 2 |
| Skies of Arcadia, disque 1 | 130,38 | 119,90 | 10 |
| Skies of Arcadia, disque 2 | 163,10 | 213,78 | 10 |
| Space Channel 5 | 118,40 | 129,72 | 10 |
| Taxi 2 – Le Jeu | — | — | 2 |

Sega Rally 2 et Taxi 2 se sont arrêtés avec une violation d’accès (`0xC0000005`) après le point de contrôle des 480 appels. Les [captures PNG et journaux](../../artifacts/dreamcast-diagnostic/jeux-release-dynarec/) incluent les images publiées avant ces arrêts.

### Revalidation après correction de la reprise MMU x64

Même protocole Release, dynarec et Direct3D 11. Le banc commence par Sega Rally 2, enchaîne avec Taxi 2 et s’arrête au premier échec. Les huit disques ont terminé les 7 200 appels.

| Jeu | FPS moyens avant | FPS moyens après | FPS après sur la dernière fenêtre |
| --- | ---: | ---: | ---: |
| Sega Rally 2 | Plantage | 92,52 | 104,37 |
| Taxi 2 – Le Jeu | Plantage | 113,89 | 132,20 |
| Crazy Taxi | 172,02 | 172,13 | 236,58 |
| Grandia II | 118,35 | 135,25 | 127,71 |
| Mortal Kombat Gold | 140,71 | 154,79 | 188,65 |
| Skies of Arcadia, disque 1 | 130,38 | 144,06 | 136,60 |
| Skies of Arcadia, disque 2 | 163,10 | 186,46 | 221,38 |
| Space Channel 5 | 118,40 | 133,73 | 141,37 |

Le plantage de Sega Rally 2 a été localisé au bloc SH‑4 8C012510, sur une lecture relative au registre R15 alors nul. La reprise x64 rétablit le pointeur de contexte. Lors d’une exception MMU, le saut vers cette reprise intervient désormais après le retour du callback .NET. Les écarts de débit proviennent de deux séries distinctes. Ils ne mesurent pas le gain propre au correctif. [Captures et journaux de revalidation](../../artifacts/dreamcast-diagnostic/jeux-release-dynarec/revalidation/)

## Références historiques pour la comparaison Dreamcast

| Scénario Direct3D 11 | Fenêtre du banc SegaEmu | Dynarec Debug | Interpréteur Release |
| --- | --- | ---: | ---: |
| BIOS réel sans disque | 120 appels après 90 appels de chauffe | 104,92 FPS | 46,96 FPS |
| BIOS réel avec Sonic Adventure monté | 120 appels après 90 appels de chauffe | 105,56 FPS | 45,64 FPS |
| Sonic Adventure, démarrage, après correction FMOV | 600 appels après 90 appels de chauffe | 41,06 FPS | 80,67 FPS |
| Sonic Adventure, essai prolongé | 1 800 derniers appels sur 18 000 | 57,90 FPS | 115,44 FPS |

Ces mesures comptent les images publiées par le banc SegaEmu. La fenêtre courte mesure surtout le démarrage. L’essai prolongé démarre depuis une sauvegarde française en Debug et à froid en Release. Le relevé historique précis à 80 FPS en dynarec Debug reste à retrouver. Les mesures Taxi 2 sous RML ne permettent pas de qualifier une régression face à ces chiffres Sonic Adventure. La comparaison de versions doit reprendre le même BIOS, le même disque, la même scène, la même fenêtre, le même moteur vidéo et la même méthode de comptage.

### Sélection des moteurs ARM7 et DSP AICA

Le chemin normal AICA appelle `Arm7Di.Run(1)` et le générateur sonore appelle `AicaDsp.Step()`. Les symboles du projet Chips ne désactivent ni le dynarec ARM7 ni le dynarec DSP. Le choix interpréteur/dynarec du SH-4 ne constitue donc pas à lui seul un comparatif de ces deux moteurs audio.

Dans la copie locale de Flycast, `core/build.h` définit `FEAT_AREC` et `FEAT_DSPREC` séparément. Le port C# lie les deux dans ses directives de compilation DSP : désactiver le dynarec ARM7 sélectionne aussi le DSP interprété. Pour mesurer leur contribution propre, il faudra isoler les deux sélections, conserver le même SH-4 et comparer la sortie PCM sur la même fenêtre. La lecture des points d’appel établit le raccordement, pas encore la fréquence d’exécution ni les gains.

Les quatre combinaisons ARM7/DSP compilent en Release dans Chips avec zéro erreur après séparation des directives de compilation. Il s’agit d’une vérification de compilation du composant. La mesure en jeu et la comparaison PCM restent ouvertes.

### Taxi 2 avec moteurs audio isolés

Banc SegaEmu Windows x64 Release, SH-4 dynarec, Direct3D 11, BIOS réel, 90 appels de chauffe et 720 appels mesurés par passage. Le chronométrage couvre RunFrame. La comparaison a été exécutée dans l’ordre du tableau, puis dans l’ordre inverse. Chaque passage publie 720 images et 529 920 trames PCM.

| ARM7 | DSP compilé dans Chips | FPS aller / retour | SHA-256 PCM (préfixe) |
| --- | --- | ---: | --- |
| Dynarec | Dynarec | 168,45 / 161,99 | B1AB94889EF0EC91 |
| Interpréteur | Dynarec | 25,68 / 24,67 | D92A994371E25DA3 |
| Dynarec | Interpréteur | 169,86 / 180,00 | B1AB94889EF0EC91 |
| Interpréteur | Interpréteur | 24,63 / 25,71 | D92A994371E25DA3 |

Les images sont identiques sur les huit passages (SHA-256 concaténé 499FED27AD952B13ADD2286EEBEC1C039C578CC73F7B512714798F19C4B08502). Le dynarec ARM7 fournit 6,56 fois le débit de l’interpréteur avec la même variante DSP, mais le PCM diverge. L’origine de cette divergence et le moteur fidèle restent à établir. Le DSP est désactivé dans le chemin SegaEmu testé. Aucun appelant ne renseigne AicaConfiguration.DspEnabled dans src, et AicaSoundGenerator ne fait avancer le DSP que sous cette garde. Les deux compilations DSP n’établissent donc aucun gain de son moteur.

Flycast déclare `aica.DSPEnabled` à `false` par défaut dans `core/cfg/option.cpp`. La case « Enable DSP » dans `core/ui/settings_audio.cpp` commande la garde utilisée par le mixeur. SegaEmu reproduit donc la valeur par défaut. L’écart établi est l’absence de réglage dans son intégration. Les deux tests DSP existants dans DreamcastBootTests instancient directement DreamcastMachine, qui crée DreamcastAica. Le banc SegaEmu passe par ManagedCore et le générateur AICA porté. Pour mesurer le moteur utilisé en jeu, le banc doit donc activer le DSP et établir qu’un microprogramme non vide est exécuté.

### Exécution du DSP dans SegaEmu

DSP autorisé dans le banc, BIOS réel et 720 appels mesurés : le compteur du DSP reste inactif au démarrage de Taxi 2 et de Sonic Adventure. Une injection après les 90 appels de chauffe dans Taxi 2 fait avancer le compteur sur chacun des 720 appels, avec les deux variantes DSP. Le dynarec atteint 171,13 / 162,00 FPS et l’interpréteur 166,66 / 163,99 FPS. Les plages se recouvrent. Les images et 529 920 trames PCM sont identiques aux passages sans injection. Le microprogramme minimal démontre que SegaEmu exécute bien le recompilateur DSP AICA, mais il ne produit aucune différence audible dans ce montage. La fidélité audio demande un programme dont la sortie contribue effectivement au mixage.

### Première comparaison de l’interpréteur ARM7

Flycast et Chips donnent chacun 512 cycles ARM7 par échantillon et ajoutent six cycles de base avant le décodage. Les deux lisent l’opcode en RAM AICA avec le masque de cette RAM et dérivent le même index de dispatch. Le C++ choisit à la compilation si le corps lit l’opcode. Le C# passe un booléen par instruction au même corps pour la boucle interprétée et le repli dynarec. C’est un écart de structure vérifiable, sans lien établi avec le PCM ni avec l’ensemble de la différence de débit.

La capture du PCM dès le démarrage de Taxi 2 localise le premier écart au 59e appel de RunFrame, à la trame stéréo 42 701 (index commençant à zéro), canal gauche. Le dynarec ARM7 produit 0 et l’interpréteur 15. Les octets précédents sont identiques et chacun produit 2 383 872 octets sur 810 appels. Le SH-4 reste en dynarec, le DSP désactivé et les 720 images mesurées ont la même empreinte. Ce point permet de réduire la fenêtre de trace ARM7/AICA. Il ne désigne pas encore le moteur fidèle.

### Essai de lecture directe de l’opcode ARM7

Taxi 2, ARM7 interprété, SH-4 dynarec, DSP désactivé, Direct3D 11 et Release. Sur 720 images, ordre référence, candidat, candidat, référence : 24,92 / 25,13 / 23,69 / 25,97 FPS. Les empreintes vidéo et PCM sont identiques dans les quatre passages. Le retrait du booléen n’apporte aucun gain mesuré et la variante n’est pas conservée. Une compilation des DLL de trace a coïncidé avec une partie de cette série. Elle limite la précision du comparatif. Gemma n’a pas fourni de patch exploitable pour cette variante.

La trace avant le mixage localise le premier écart de PC ARM7 à l’échantillon AICA 2 430, dès l’activation de l’ARM7. Le dynarec est à 0x180, l’interpréteur à 0x158. À cet instant, l’empreinte des registres 0x0000–0x27ff reste identique. Elle diverge pour la première fois à l’échantillon AICA 35 576 et se rejoint à 35 577. Ces indices de trace AICA sont distincts des indices du PCM publié. La compilation par blocs de 32 opérations au maximum est commune au port et à Flycast. Il faut comparer le premier écart côté Flycast pour savoir si cette différence de progression est inhérente aux deux moteurs ou propre au port.

### Référence Flycast ARM7 sur Taxi 2

Le cœur libretro instrumenté, issu de Flycast 12a7f18, termine 120 appels avec le même GDI et le même BIOS. À son premier échantillon ARM7 actif (2 429), le PC vaut 0x180, comme dans SegaEmu dynarec à l’échantillon 2 430. Les deux suivants donnent 0x300 puis 0x400. Alignées avec ce décalage d’un échantillon, les empreintes des registres 0x0000–0x27ff correspondent jusqu’à la fin du relevé (43 000 échantillons), y compris au point où diverge l’interpréteur SegaEmu. L’état d’activation et le PC ne restent pas identiques sur toute la fenêtre. Le premier écart après alignement est à l’échantillon Flycast 2 432, où il exécute encore l’ARM7 alors que SegaEmu le désactive à l’échantillon 2 433.

Les deux dynarecs ajoutent 512 cycles par échantillon, débitent le total au début du bloc, sortent avant le bloc suivant si le budget est épuisé et traitent le FIQ avant de reprendre le dispatch si le budget reste positif. Un bloc engagé peut finir après l’épuisement de la tranche. Le mixage intervient après le retour de l’ARM7 dans les deux sources. La valeur 0x180 à la première tranche correspond donc bien à l’amont compilé. Il reste à exécuter Flycast avec l’ARM7 interprété pour qualifier l’écart PCM entre les modes.

### Flycast reproduit l’écart temporel entre les moteurs ARM7

Flycast 12a7f18, même BIOS et même GDI, atteint 0x158 à la première tranche ARM7 en interpréteur et 0x180 en dynarec. Le premier écart des registres avant mixage se produit à l’échantillon Flycast 35 575 : 964F0F2A en interpréteur et 9567FDC5 en dynarec. Les empreintes se rejoignent au suivant. SegaEmu reproduit ces valeurs aux échantillons 35 576 et 35 577. Après alignement, les empreintes des registres 0x0000–0x27ff correspondent à Flycast dans chaque mode jusqu’à l’échantillon Flycast 42 999. Le PCM reste à comparer directement entre les deux émulateurs.

### Vérification PCM directe sur Taxi 2

Même BIOS et même GDI dans les deux émulateurs, SH-4 dynarec, DSP désactivé. Le PCM stéréo de Flycast 12a7f18 et de SegaEmu est identique octet pour octet après alignement d’une trame stéréo, pour chacun des deux moteurs ARM7. Fenêtres communes vérifiées : 123 671 trames en dynarec et 123 694 en interpréteur. Le premier signal non nul apparaît dans Flycast aux indices 42 700 (interpréteur) et 42 703 (dynarec), et dans SegaEmu aux indices 42 701 et 42 704. Sur les 123 668 trames communes après alignement de trois trames stéréo, Flycast produit des valeurs PCM identiques dans les deux modes. Le retard de trois échantillons, environ 68 µs à 44,1 kHz, reproduit l’écart entre les modes de la référence. Le décalage supplémentaire d’un échantillon propre à SegaEmu subsiste. La comparaison couvre le début de Taxi 2 avec DSP désactivé.

Le choix ARM7 est désormais lu dans la configuration SegaEmu. Un seul build Release de Chips et SegaEmu a exécuté Taxi 2 avec chaque valeur du réglage, SH-4 dynarec inchangé. Les 720 images sont identiques. Le PCM de chaque mode correspond octet pour octet à sa référence compilée séparément (2 383 872 octets, 810 appels). Les deux passages donnent 145,85 FPS et 24,58 FPS. Ils valident le routage du réglage, sans établir un nouveau gain de performance.

Avec un microprogramme qui multiplie MEMS[0] par 0,5 et route EFREG[0] uniquement à gauche, le même build SegaEmu Release donne 512 trames (8192, 0) pour chaque moteur DSP, contre 512 trames (0, 0) avec le DSP désactivé. Les deux moteurs ont un PCM identique sur ce signal. Cet essai confirme le routage et le mixage de ce microprogramme. Il ne mesure pas un gain de débit.

Le catalogue SegaEmu expose les trois choix avec leurs valeurs par défaut et résout les libellés ARM7 et DSP AICA dans le catalogue commun du module. Un profil isolé a enregistré puis relu deux combinaisons indépendantes, directement dans machine.json et via le catalogue rechargé. Ce contrôle valide l’aller-retour par le service utilisé par RML. L’interaction dans la fenêtre RML reste à vérifier.

### Profil Debug de Taxi 2

Machine Dreamcast SegaEmu hors interface RML, BIOS réel, Direct3D 11, dynarecs SH-4 et ARM7, DSP désactivé. Après 90 appels de chauffe, les 720 images atteignent 24,21 FPS en Debug et 152,81 FPS en Release sous EventPipe, avec empreintes vidéo et PCM identiques. Les piles RunFrame couvrent 34,69 s en Debug. La trace des lectures Holly figure sur 13,62 s de ces piles, environ 39 %. TraceInternal.WriteLine, tous appelants confondus, figure sur 15,34 s. Ces temps sont inclusifs. Le profil Release retrouve notamment 0,55 s dans TryMapFrame et 0,38 s dans AicaUpdate. EventPipe ne désassemble pas le code natif généré ni le temps propre du GPU.

### Gain Debug après mise en option des traces Holly

Taxi 2, build Debug, Direct3D 11, SH-4 et ARM7 en dynarec, DSP désactivé. Même banc et même module SegaEmu. Seule la DLL Chips change. Les quatre passages non instrumentés alternent référence, candidat, candidat, référence, avec 90 appels de chauffe et 720 images mesurées. La référence donne 26,59 / 27,12 FPS, le candidat 43,12 / 43,30 FPS, soit 26,85 à 43,21 FPS en moyenne (+60,9 %). Chaque passage exécute 2 703 471 232 cycles SH-4 sur 810 appels. Les 720 images et les 2 383 872 octets de PCM ont les mêmes empreintes à chaque passage. Le journal détaillé reste disponible en définissant HOLLY_REGISTER_TRACE dans un build Debug de Chips.

### Reprise du premier protocole Sonic Adventure

Même GDI européen, amorçage HLE sans dc_boot.bin installé, Direct3D 11, 90 appels de chauffe puis 300 appels mesurés. Les quatre passages produisent 300 images et les dix contrôles sont multicolores.

| Build | SH-4 | Relevé initial | Worktree actuel |
| --- | --- | ---: | ---: |
| Debug | Interpréteur | 7,23 FPS | 9,27 FPS |
| Debug | Dynarec | 2,01 FPS | 48,07 FPS |
| Release | Interpréteur | 86,57 FPS | 116,28 FPS |
| Release | Dynarec | 21,22 FPS | 157,65 FPS |

Le relevé initial en dynarec avait un défaut d’image et une progression différente. Le tableau compare les débits constatés sous le même protocole de mesure et ne mesure pas une accélération à charge émulée identique. En Debug, le dynarec actuel reste sous 60 FPS dans cette fenêtre, comme sur la fenêtre Taxi 2 mesurée séparément.

### Démarrage OpenGL OIT et Vulkan OIT

Les chemins hébergés utilisent les moteurs OIT du PowerVR2 existants. Taxi 2, BIOS réel, Release et dynarecs SH-4/ARM7 : 120 appels terminés, 30 images mesurées après chauffe. OpenGL OIT donne 176,90 FPS et Vulkan OIT 136,77 FPS. Les deux passages avancent de 401 372 608 cycles SH-4 et émettent le même PCM. Cette fenêtre courte valide l’initialisation et la publication d’images. Elle ne valide ni une scène à transparences complexes ni un gain face au mode standard. Le choix indépendant de l’OIT dans RML reste à raccorder.

Le réglage OIT est séparé du choix Direct3D 11, OpenGL ou Vulkan dans la section Rendu. Dans le catalogue, une ancienne sélection Direct3D11Oit apparaît en Direct3D 11 avec OIT activé. Le banc Release Taxi 2 a terminé 120 appels et publié 30 nouvelles images après chauffe pour chacune des trois API avec OIT, ainsi que pour la configuration historique. L’empreinte des images de la configuration historique Direct3D11Oit et de Direct3D 11 avec OIT activé est identique.

### Comparaison des sorties de blocs x64

Flycast 12a7f18 revient au dispatch après chaque bloc SH-4 x64 et vérifie le compteur avant de traiter scheduler et interruptions. nullDC-v1 1611c3c réécrit certaines sorties x86 pour joindre leurs successeurs et rétablit les stubs lorsqu’un successeur est invalidé. Le port SegaEmu actuel dispose déjà d’un chemin de chaînage statique x64 sur les sorties prises en charge. Il vérifie les cycles et la MMU, puis peut sauter vers un successeur connu ou lire le FPCB. DiscardReferences retire le lien et repatche la sortie. Aucune absence de chaînage statique n’est établie dans le code actuel. Une extension aux autres sorties demanderait des mesures de couverture et une vérification de l’invalidation, des exceptions et des échéances.

### Profil Debug après Holly

Taxi 2, même banc et mêmes moteurs. Les 720 images mesurées sous EventPipe donnent 39,38 FPS et la séquence complète conserve 2 703 471 232 cycles. Sur 20,66 s de piles RunFrame, les coûts inclusifs identifiés comprennent WriteLine (1,97 s, tous appelants), la lecture vidéo D3D11 (1,66 s), les mises à jour scheduler/interruptions (1,53 s), la recherche des blocs manquants et leur compilation (1,36 s), et la tranche ARM7 (1,32 s, incluse dans le scheduler). BeginOperation de l’allocateur SSA représente 0,88 s, incluse dans le coût de compilation. Ces valeurs ne s’additionnent pas. Le temps restant dans la boucle x64 ne peut pas être attribué au code émis ou aux transitions natives avec cette trace seule.

WPF reçoit une image déjà composée. WpfVideoSurface transforme et affiche cette image via WriteableBitmap. Le tri OIT des primitives translucides se fait en amont dans le renderer PowerVR2. Pour vérifier la combinaison avec WPF, il faut présenter les images d’un renderer OIT dans cette surface sans remplacer le choix du renderer de la puce.

### Coût Debug du SH-4 interprété

Taxi 2, BIOS réel, Direct3D 11, ARM7 en dynarec, 90 appels de chauffe et 300 appels mesurés sous EventPipe. L’interpréteur SH-4 donne 7,08 FPS en Debug et 86,68 FPS en Release. Les deux passages ont publié 252 images sur la fenêtre mesurée et exécuté 1 302 451 584 cycles sur les 390 appels. Images et PCM ont des empreintes identiques entre configurations.

Sur 46,37 s échantillonnées dans la pile Debug de RunFrame, les méthodes les plus coûteuses en temps propre incluent l’accès à Registers (4,20 s), à Data (2,68 s), ReadNextOpcode (2,67 s), Sh4AddressSpace.Read (2,60 s), ExecuteOpcode (2,59 s), CountCycles (2,54 s) et l’accès à NativeAddress (1,84 s). RunDynarec de l’ARM7 totalise 7,40 s en temps propre sur cette même pile. Les accesseurs de contexte, le dispatch et le comptage des cycles du SH-4 constituent une piste distincte des sorties de blocs x64.

Flycast 12a7f18 lit le mot d’instruction via IReadMem16 et appelle OpPtr[op] avec un pointeur de contexte natif. Le C# conserve ce dispatch indexé et passe par les propriétés de Sh4Context pour accéder aux données natives. nullDC 1611c3c utilise également IReadMem16 et OpPtr dans sa boucle x86, avec un budget par tranche et un décompte différent de celui de Flycast. Le profil ne justifie pas de transposer ce décompte dans SegaEmu.

Sur le profil dynarec Debug après Holly, les plus gros appelants directs de WriteLine sont WriteP4Register (0,83 s) et les traces de l’allocateur SSA (0,97 s cumulée pour BeginOperation, WriteBackRegister, AllocateDestination et AllocateSource). L’ensemble des traces représente environ 9,5 % du temps inclusif RunFrame sur ce passage.

### Traces détaillées SSA en Debug

Taxi 2, BIOS réel, Direct3D 11, SH-4 et ARM7 en dynarec, 90 appels de chauffe puis 720 images. Ordre A/B/B/A. Référence : 42,31 et 43,16 FPS. Traces détaillées désactivées : 43,98 et 44,24 FPS. La moyenne passe de 42,73 à 44,11 FPS (+3,2 %). Les quatre passages exécutent 2 703 471 232 cycles, publient les mêmes 720 images et produisent le même PCM. Le diagnostic d’allocation sous-optimale reste actif en Debug. Le symbole SH4_SSA_TRACE réactive les traces détaillées dans cette configuration.

### Présentation WPF des images PowerVR2 avec OIT

Taxi 2, BIOS réel, Release, SH-4 et ARM7 en dynarec. Deux passages indépendants de 900 appels ont transmis à la surface WpfVideoSurface de RML les images Direct3D 11 standard et OIT aux appels 300, 600 et 900. Dans les six contrôles, le WriteableBitmap WPF de 640 × 480 reproduit exactement les octets BGRA de la trame SegaEmu. Avec et sans OIT, les images diffèrent à l’appel 300 et coïncident aux appels 600 et 900. Ce test valide le transfert jusqu’au bitmap WPF à taille native. Il utilise la présentation synchrone et ne couvre ni la fenêtre RML complète, ni la présentation asynchrone, ni une comparaison visuelle avec Flycast.

### Présentation WPF asynchrone en fenêtre

Taxi 2, Release, Direct3D 11 standard puis OIT, 900 appels par mode. La vraie surface WPF de RML, hébergée dans une fenêtre avec Application.Current actif, a présenté les six trames contrôlées. Aux appels 300, 600 et 900, les bitmaps 640 × 480 correspondent octet pour octet aux trames SegaEmu et aux empreintes de l’essai synchrone. La différence entre standard et OIT au premier point est préservée. Les deux processus sont sortis avec le code 0. Le parcours dans les menus et le redémarrage depuis un profil enregistré restent à vérifier.

### Optimisation du code C# dans le build Debug

Taxi 2, BIOS réel, Direct3D 11, ARM7 en dynarec. Deux builds du même code en Debug, avec Optimize comme seule différence. Sur 720 images en dynarec SH-4, ordre A/B/B/A, le build standard donne 42,70 et 43,54 FPS, le build avec Optimize donne 125,68 et 130,54 FPS, soit 43,12 à 128,11 FPS en moyenne. Sur 390 appels en interpréteur SH-4, dont 90 de chauffe, le débit des 252 images passe de 8,23 à 69,00 FPS. À moteur SH-4 identique, cycles et empreintes vidéo et PCM sont identiques. Cette expérience mesure l'effet global du réglage compilateur. Aucun réglage de build du dépôt n’a été modifié.

### Sélection et persistance de WPF avec OIT dans RML

La page Vidéo masquait le sélecteur de présentation hôte lorsqu’un module exposait un champ dans la section Renderer. Les champs PowerVR2 et OIT de SegaEmu restent dans les réglages natifs de la page Vidéo, et le sélecteur hôte est disponible séparément. Le contrôle Release a enregistré WPF, Vulkan et OIT activé via EmulationModuleConfigurationSession et SegaEmulationModule dans un dossier isolé. Une nouvelle instance des deux stockages a rechargé les trois valeurs. Réappliquer WPF conserve Vulkan et OIT. Ce contrôle couvre les services réellement utilisés par la page et la condition de visibilité dans son code, sans automatisation des clics.

### Optimisation Debug limitée à Chips

Même code, Taxi 2 et Direct3D 11. MSBuild confirme Optimize=true pour Chips et false pour SegaEmu dans le candidat. En dynarec SH-4, 720 images, l’alternance A/B/B/A donne 42,74 / 130,20 / 141,13 / 43,24 FPS. En interpréteur SH-4, 252 images, le débit passe de 8,38 à 71,86 FPS. Cycles, empreintes vidéo et PCM sont identiques pour les passages comparables. Le gain principal est donc déjà obtenu quand seul Chips est compilé avec optimisation.

### Configuration DebugOptimized

DebugOptimized est disponible dans la solution et via scripts/local-building.cmd. MSBuild active Optimize, DEBUG, les assertions et les PDB portables dans cette configuration. Debug conserve les optimisations désactivées, Release conserve ses réglages habituels. La publication DebugOptimized de RML avec Sega et Example a réussi. Le banc SegaEmu en DebugOptimized donne 122,22 FPS en dynarec (720 images) et 68,01 FPS en interpréteur (252 images) sur Taxi 2. Pour chaque moteur, les cycles et les empreintes vidéo et PCM correspondent aux références Debug mesurées précédemment. Ces débits mesurent le banc SegaEmu et non la présentation dans la fenêtre complète.

### Traces des registres P4

Flycast sh4_mmr.cpp utilise DEBUG_LOG avec un seuil de compilation qui peut éliminer le formatage. SegaEmu conditionne les neuf traces ordinaires P4 au symbole SH4_P4_TRACE dans les builds avec DEBUG. Les diagnostics Trace des accès anormaux et la logique des registres restent en place.

Taxi 2, BIOS réel, Direct3D 11, Debug standard, SH-4 et ARM7 en dynarec. L’alternance A/B/B/A sur 720 images donne 41,63 / 42,85 / 42,88 / 40,62 FPS, soit 41,12 à 42,86 FPS (+4,2 %). Les quatre passages exécutent 2 703 471 232 cycles et ont les mêmes empreintes vidéo et PCM.

### Vérification des blocs recompilés x64

Flycast 12a7f18 compare le code invité par mots de 2, 4 ou 8 octets. SegaEmu sélectionne déjà AVX-512F, AVX2, SSE2 ou le chemin scalaire à la compilation du bloc. Les lectures SIMD nécessitent un pointeur couvrant la plage entière, puis les octets restants passent au chemin scalaire. La comparaison d’adresse virtuelle sous MMU précède ce choix.

Taxi 2, Release, Direct3D 11, 720 images : 141,91 FPS avec les capacités normales, 138,67 FPS avec DOTNET_EnableAVX=0 et 145,35 FPS avec DOTNET_EnableAVX=0 et DOTNET_EnableSSE2=0. Les trois essais donnent 2 703 471 232 cycles et les mêmes empreintes vidéo et PCM. Les variables affectent aussi le JIT et les autres chemins utilisant les intrinsics. Ce contrôle n’isole donc pas le débit de CheckBlock, ne prouve pas que les trois branches ont été empruntées et ne couvre pas AVX-512 sur cet hôte. Aucun changement de l’émetteur sur la base de ces mesures.

### Parcours des échéances du scheduler SH-4

Flycast 12a7f18 balaie les emplacements dans l’ordre, les callbacks peuvent reprogrammer des événements, puis le scheduler recalcule la prochaine échéance. Le candidat C# lit seulement End dans les parcours au lieu de transmettre Entry par valeur, sans changer cet ordre. Taxi 2 en DebugOptimized, Direct3D 11, deux dynarecs, 720 images : référence 135,97 et 144,51 FPS, candidat 157,90 et 141,42 FPS. Les cycles et empreintes vidéo et PCM sont identiques. Les débits se recouvrent. Le code antérieur a été rétabli.

### Sortie XRGB directe de Vulkan

SegaEmu utilisait la capture RGB de Vulkan puis recréait un tableau XRGB. Le chemin temps réel convertit maintenant directement le tampon Vulkan mappé en XRGB opaque, pour le rendu standard et OIT. Le format de la cible, le rendu du quad, la synchronisation GPU et la présentation de la chaîne Vulkan suivent le même chemin. La capture RGB reste disponible.

Taxi 2, dynarec Release, 90 appels de chauffe et 720 images, alternance A/B/B/A par mode. Vulkan standard passe de 120,36 à 125,10 FPS (+3,9 %), avec un recouvrement entre répétitions. Vulkan OIT passe de 129,49 à 140,31 FPS (+8,4 %), les deux passages candidats dépassant les deux références. Dans chaque mode, les quatre passages produisent les mêmes 720 images, le même PCM et 2 703 471 232 cycles SH-4. Les dimensions utilisent la même logique de calcul et n’ont pas été relevées séparément dans le banc.

### Essai de sortie XRGB directe OpenGL

Taxi 2, dynarec Release, 720 images, ordre A/B/B/A pour chaque moteur. OpenGL standard passe de 150,93 à 143,58 FPS en moyenne. OpenGL OIT passe de 155,03 à 142,94 FPS. Cycles, pixels et PCM concordent entre référence et candidat pour chaque mode. La lecture BGRA directe a été retirée après ce comparatif. Vulkan conserve sa sortie XRGB directe.

### Position du décalage audio initial

La relecture des captures brutes confirme 43 000 entrées avant mixage par moteur et par émulateur. L’ARM7 devient actif à l’entrée 2 429 de Flycast et 2 430 de SegaEmu, avec le même PC et la même empreinte des registres à moteur identique. Le décalage d’une trame est donc observable en amont de la publication PCM. Après alignement, les 123 671 trames communes du dynarec et les 123 694 de l’interpréteur sont identiques. Les trois trames d’écart entre modes ARM7 existent également chez Flycast. L’ordre du reset SH-4, de la programmation AICA et de TimeStep est le même à la lecture des sources. Les captures ne donnent pas le cycle du premier callback AICA. Toute correction de phase doit partir de ce relevé, avec l’intervalle et la gigue des premiers appels.

### Premières échéances AICA de Taxi 2

Flycast 12a7f18 et SegaEmu, démarrage avec BIOS réel. Les douze premiers callbacks AICA concordent en cycle SH-4, intervalle et gigue. Premier appel au cycle 4 928, intervalle 4 535, gigue 393. Douzième au cycle 54 656, intervalle 4 244, gigue 236. L’initialisation du scheduler ne décale donc pas ces premiers appels. Le prochain relevé doit couvrir le premier changement d’état du reset ARM7 et les échéances AICA autour des entrées 2 429–2 430. Les sondes ont été retirées des sources après l’essai.

### Première libération du reset ARM7 de Taxi 2

Les échéances AICA 2 424 à 2 435 coïncident toutes en cycles SH-4. Flycast écrit ARMRST=0 au cycle 11 014 976, avant le callback 2 429 au cycle 11 015 872. SegaEmu effectue cette écriture 896 cycles plus tard, après ce même callback au cycle 11 015 872. SegaEmu exécute donc pour la première fois l’ARM7 au callback 2 430, à 11 020 352 cycles. La remise en reset est également plus tardive de 896 cycles. Le décalage audio vient de la position de l’écriture SH-4 par rapport au callback, et le prochain point à isoler est la première divergence d’exécution SH-4 précédant cette écriture.

### Premier écart SH-4 échantillonné avant ARMRST

Sur Taxi 2 avec BIOS réel et les deux SH-4 en dynarec, les relevés avant les 737 premiers callbacks AICA concordent. Au callback 738, cycle 3 347 008, les deux PC valent 0x8C0000E8, mais le compteur de tranche vaut 448 dans SegaEmu et 447 dans Flycast. Le premier PC différent observé à une échéance AICA apparaît au callback 2 428, cycle 11 011 392, avant la libération du reset ARM7 : 0x8C00B864 dans SegaEmu contre 0x8C00B860 dans Flycast. Les échéances AICA elles-mêmes coïncident. Le contrôle échantillonne l’état aux callbacks et ne désigne pas encore le bloc qui introduit l’écart d’un cycle. Les deux sondes ont été retirées après l’essai.

### Coût de la boucle BIOS avant le premier écart SH-4

Sur Taxi 2, les 12 blocs compilés distincts relevés dans les 512 premiers octets de RAM sous leurs alias virtuels 0x8C et 0xAC concordent entre SegaEmu et Flycast. La comparaison porte sur le PC, le coût, le nombre d’opcodes et les deux cibles de sortie. Le bloc 0x8C0000E0 coûte 13 cycles pour 9 opcodes. La boucle 0x8C0000E8 coûte 7 cycles pour 5 opcodes dans les deux moteurs. Le débit statique de ces blocs n’explique pas l’écart d’un cycle observé à l’échéance AICA 738. Il reste à comparer le budget d’exécution à l’entrée de la boucle. Les sondes ont été retirées.

### Chaînage direct x64 et phase ARM7

Sur Taxi 2, le candidat sans chaînage direct des sauts et appels statiques conserve exactement les sept écritures ARMRST de SegaEmu pendant les 120 premiers appels. La première se produit au cycle 11 015 872 dans les deux versions. Les 401 372 608 cycles SH-4, les 30 images mesurées et le PCM concordent également. Le chaînage testé peut donc être écarté comme origine du retard par rapport à Flycast. L’appel a été remis en place après la compilation du candidat.

### Chemin rapide du scheduler x64 et phase ARM7

Le candidat force UpdateSystemInterrupts à chaque renouvellement de tranche dans la boucle x64, comme Flycast. Sur Taxi 2 et 120 appels, la 738e échéance AICA reste au cycle 3 347 008, PC 0x8C0000E8 et compteur 448, comme la référence SegaEmu. Les deux sorties PCM ont la même empreinte et les deux exécutions comptent 401 372 608 cycles. La soustraction native rapide de l’échéance n’explique pas l’écart avec Flycast sur cet essai. Le chemin d’origine est restauré.

### Budget à l’entrée initiale de la boucle BIOS

Sur Taxi 2, SegaEmu et Flycast entrent pour la première fois dans le bloc 0x8C0000E0 avec 278 cycles restants. Les sept entrées suivantes, dans 0x8C0000E8, donnent 265, 258, 251, 244, 237, 230 et 223 dans les deux moteurs. Ces entrées précèdent la première mise à jour du scheduler. Ce relevé valide le débit initial et laisse à examiner le budget à la reprise de la boucle, autour du cycle 3 347 008.

### Reprises de la boucle BIOS à l’approche du premier écart

Sur Taxi 2, aux cinq reprises du bloc 0x8C0000E8 entre les cycles 3 345 216 et 3 347 008, SegaEmu démarre chaque tranche avec 448 cycles et Flycast avec 447. Les deux débitent ensuite 7 cycles par entrée. L’écart est ainsi déjà présent avant le callback AICA 738 et persiste dans la boucle. À la tranche 3 346 560, Flycast produit une entrée de moins dans ce bloc, alors que les premiers et derniers budgets observés conservent le même décalage. La fenêtre ne localise pas encore l’opération qui introduit la différence. Les sondes sont retirées.

### Frontière de tranche à la première divergence SH-4

La trace de tous les blocs entre les cycles 3 342 000 et 3 347 100 concorde jusqu’à l’entrée dans 0x8C0000E8 au cycle 3 342 976 avec 6 cycles restants. À la reprise suivante, 3 343 424, SegaEmu entre avec 0 cycle et Flycast avec 447. SegaEmu revient au cycle 3 343 872 avec 441. Ce comportement est compatible avec un arrêt entre tranches : Stop remet le compteur à zéro dans les deux sources, et SegaEmu active VblankPacing alors que le banc Flycast le désactive par défaut.

Un premier essai Flycast avec VblankPacing forcé ne permet pas de conclure à partir du son publié. Le premier signal non nul apparaît à la trame PCM 2 794 dans le candidat, contre 5 282 dans le Flycast reconstruit sans cet ajustement et 42 704 dans SegaEmu, sur 120 appels hôtes. Le Flycast reconstruit ne reproduit donc pas le démarrage PCM du Flycast instrumenté antérieurement. Pour juger du rôle du cadencement, il faut comparer les écritures ARMRST et le PC aux mêmes cycles invités, avec exactement le même contenu et les mêmes réglages de démarrage.

### Effet causal du cadencement VBlank sur le PCM

Même SegaEmu, BIOS, GDI Taxi 2 et dynarecs, deux démarrages de 120 appels. Avec VblankPacing actif, ARMRST est libéré au cycle 11 015 872 et réasserté à 11 032 896. Sans cette option, les deux écritures ont lieu à 11 014 976 et 11 032 000, exactement comme dans le Flycast instrumenté de référence. Les écritures ultérieures ne concordent pas toutes en cycles. Le premier signal non nul passe de la trame stéréo 42 704 à 42 703. Sans cadencement VBlank, les 114 176 trames PCM communes concordent octet pour octet avec la capture Flycast archivée, sans réalignement. Le nombre de cycles sur 120 appels hôtes augmente de 401 372 608 à 519 797 824, ce qui confirme que les appels hôtes ont une granularité différente. Le réglage SegaEmu a été restauré pour conserver le cadencement RML.

### Accès au bit FD dans l’interpréteur SH-4

Le prédicat lit d’abord la classe de l’opcode et ne lit FD dans le contexte natif que pour les instructions flottantes. Le handler, l’exception et le décompte des cycles conservent leur ordre d’exécution.

Taxi 2, Debug standard, SH-4 interprété, ARM7 dynarec, Direct3D 11. Après 90 appels de chauffe, 132 images sont publiées dans les 180 appels mesurés. En A/B/B/A : 6,40 / 7,79 / 7,84 / 7,58 FPS. Les deux candidats sont plus rapides, mais l’écart entre références rend l’estimation du gain incertaine. Les quatre passages ont les mêmes images et PCM et exécutent 902 086 976 cycles sur 270 appels.

### Table compacte de dispatch SH-4

Le candidat utilise un index par opcode sur 16 bits et une table compacte par définition contenant le handler, le bit FPU et les données de cycles. La table existante du décodeur et du dynarec reste nécessaire. Taxi 2, Release, SH-4 interprété, ARM7 dynarec, Direct3D 11, ordre A/B/B/A : 106,70 / 108,86 / 106,96 / 108,12 FPS. Les 672 images mesurées, le PCM et les 2 703 729 280 cycles sont identiques. Les débits se recouvrent et le candidat a été retiré. Le changement préalable de lecture du bit FD est commun aux deux versions.

### Contexte SH-4 relatif à R15 dans le dynarec

La boucle x64 charge déjà le contexte SH-4 dans R15, registre conservé par l’ABI et réservé dans les blocs. La génération du chargement du PC et des contrôles de cycles, scheduler et interruptions utilise désormais des déplacements relatifs. Le débit des cycles dans le prologue des blocs et le test de chaînage statique font de même. La lecture de l’état MMU et la recherche FPCB restent identiques.

Taxi 2, Direct3D 11, Release, SH-4 et ARM7 dynarecs, 720 images, ordre A/B/B/A : 155,94 / 184,60 / 171,69 / 173,67 FPS. Les moyennes sont de 164,81 et 178,15 FPS, avec recouvrement des répétitions. Les images, le PCM et les 2 703 471 232 cycles concordent sur tous les passages. La réduction du nombre d’instructions émises est conservée, avec un gain de débit encore à confirmer sur d’autres séquences.

### Sortie commune PowerVR2

PvrFrameOutput est désormais dans le dossier PowerVr2 commun. Direct3D 11, OpenGL et Vulkan conservent chacun leurs chemins de capture. Après le déplacement, le build SegaEmu Release réussit et Taxi 2 publie 30 images après chauffe pour chacune des six combinaisons API et OIT. Les six passages terminent 120 appels avec 401 372 608 cycles et le même PCM. Le contrôle porte sur le raccordement des moteurs et ne compare pas leur débit.

### File MIDI AICA

Le port suit les opérations FIFO du deque Flycast avec Queue<byte>. La lecture de MIBUF garde sa condition de disponibilité. Les sauvegardes écrivent toujours le même compteur 32 bits puis les octets dans le même ordre. SegaEmu compile en Release après le changement. Aucun débit MIDI ou gain FPS n’a été mesuré.

### Découpage du générateur AICA

Le générateur est réparti entre canaux, enveloppes, LFO, ADPCM, mixage, tables et sonnerie VMU. Le constructeur statique et les sauvegardes restent dans AicaSoundGenerator.cs. Sur Taxi 2 en Release, les deux builds avant/après ont produit les mêmes 720 images, le même PCM et 2 703 471 232 cycles. Le contrôle valide cette séquence audio et vidéo. Avec un seul passage par build, il ne permet pas d’attribuer un écart de débit au découpage.

### Découpage de ManagedCore.Dreamcast

Le code SegaEmu est réparti en Lifecycle, Configuration, Input, Network, Audio et Video. La configuration réseau du transport précède le chargement du jeu et la configuration IP qui en dépend suit le chargement comme auparavant. Le build Release et le comparatif Taxi 2 réussissent, avec 720 images, le même PCM et 2 703 471 232 cycles avant et après. Le banc couvre le démarrage et la disposition du cœur mais ne valide pas une session réseau active. Un passage par version ne mesure pas l’effet du découpage sur les FPS.

### Conversion OpenGL RGB vers XRGB par SSSE3

Sur Taxi 2 en dynarec Release, après 90 appels de chauffe et sur 720 images en OpenGL standard, l’ordre A/B/B/A donne 161,19 / 173,43 / 169,75 / 179,83 FPS. Le PCM, les pixels et les 2 703 471 232 cycles SH-4 concordent. Les plages de débit se recouvrent. La conversion scalaire a été restaurée. Le tampon XRGB publié reste propre à chaque image et la réutilisation des allocations de sortie reste à étudier.

### Réutilisation des pixels et priorité des interruptions AICA

VideoFrame expose une ReadOnlyMemory sans retour de propriété au producteur. Le protocole hôte et la présentation ont leur propre rythme. Le tableau RGB intermédiaire d’OpenGL est déjà réutilisé avant publication. Les sorties XRGB restent indépendantes tant que la durée de lecture des images publiées n’est pas bornée par un contrat.

Le niveau ARM7 est désormais sélectionné avec TrailingZeroCount et la limite de 11 sources. Le masque pending complet continue d’être transmis à l’ARM7. Le choix de la source concorde avec le balayage précédent sur les 2 048 combinaisons de bits bas et quatre variantes de bits hauts. Sur Taxi 2 en Release, les deux versions produisent les mêmes 720 images, le même PCM et 2 703 471 232 cycles. Un seul passage par version ne permet pas d’attribuer une variation de FPS à cette modification.

### Canaux inactifs au mixage AICA

La routine Step signale déjà les canaux inactifs et renvoie trois zéros. Le mixage exploite ce résultat pour éviter les additions et l’écriture MIXS correspondantes. L’ordre des 64 canaux et le mixage actif sont conservés.

Taxi 2, dynarec Release, Direct3D 11, 720 images en A/B/B/A : 166,94 / 170,64 / 179,91 / 176,42 FPS. Même PCM, mêmes images et 2 703 471 232 cycles SH-4. Les plages se recouvrent. Le changement élimine les écritures sans effet pour les canaux désactivés sans établir de gain FPS reproductible.

### Masque des canaux actifs AICA

Taxi 2, Release, SH-4 et ARM7 dynarec, Direct3D 11, 90 appels de chauffe et 720 images mesurées. Ordre A/B/B/A : 184,17 / 184,09 / 182,87 / 173,47 FPS. Les quatre passages ont produit le même PCM, les mêmes 720 images et 2 703 471 232 cycles SH-4. Les plages se recouvrent et le meilleur débit appartient à la référence. Le masque expérimental a été retiré.

### Spécialisation du format AICA

Taxi 2, Release, SH-4 et ARM7 dynarec, Direct3D 11, 90 appels de chauffe et 720 images mesurées. Ordre A/B/B/A : 160,51 / 165,49 / 180,37 / 182,94 FPS. Les quatre passages ont produit les mêmes 720 images, le même PCM et 2 703 471 232 cycles SH-4. Les plages se recouvrent. La spécialisation générique expérimentale du format a été retirée.

### Traces de bouclage AICA

Taxi 2, Debug, même protocole de 720 images. Ordre A/B/B/A : 50,33 / 49,23 / 50,06 / 51,34 FPS. Images, PCM et cycles SH-4 identiques. Le réglage expérimental des traces a été retiré, la comparaison ne montrant aucun gain sur cette séquence.

### Cache des coefficients FEG AICA

Taxi 2, Release, Direct3D 11, dynarecs SH-4 et ARM7, 720 images mesurées par passage. Ordre A/B/B/A : 176,31 / 177,07 / 186,98 / 189,70 FPS. Images, PCM et cycles identiques. Aucun gain reproductible.

Space Channel 5 PAL, même configuration sur 3 600 appels sans entrée manette. Référence : 186,43 FPS. Candidat : 160,08 FPS. Les 3 510 images mesurées, les échantillons PCM et les 12 011 957 440 cycles SH-4 sont identiques. Un passage par variante ne suffit pas à isoler une perte de débit. Ce contrôle couvre le démarrage sans manette. La synchronisation pendant une partie reste à mesurer. Candidat retiré.

### Sauvegardes XMM du dynarec SH-4 x64

Sous Windows, les appels émis par GenerateCall ne sauvegardent aucun XMM. Le prologue et l'épilogue de la boucle principale préservent XMM6 à XMM15, que les blocs compilés à la volée peuvent tous utiliser. La table d'unwind décrit ces sauvegardes. La vivacité d'un bloc ne permet pas de réduire le prologue commun. Sous System V, seuls XMM8 à XMM11 sont alloués. Le port sauvegarde uniquement les registres mappés à l'appel, comme Flycast. Aucune variante Windows à mesurer sur cette piste et aucune validation d'une optimisation Linux.

### Rendu multithread et cadencement VBlank

Space Channel 5 PAL, Release, Direct3D 11, dynarecs SH-4 et ARM7, 810 appels, sans entrée manette. Avec VblankPacing actif dans les deux essais, le réglage actuel publie 720 images mesurées à 148,15 FPS, avec 2 703 471 232 cycles SH-4 et 2 383 872 octets PCM. Avec ThreadedRendering seul activé, 720 images mesurées à 115,57 FPS, avec 3 763 261 376 cycles SH-4 et 2 819 840 octets PCM. Les empreintes vidéo et PCM divergent. Les débits ne sont pas comparables à durée émulée identique.

Dans DreamcastEmulator, VBlank arrête l'exécuteur SH-4 en mode synchrone. En mode multithread, le worker continue à exécuter le SH-4 et Render attend une image via PvrMachineLink.SingleFrame(true). Activer ce mode ne conserve donc pas le contrat de progression de RunFrame. Le réglage de production est restauré. Le raccordement multithread exige de synchroniser le worker sur les limites VBlank de SegaEmu.

### Découpage du recompilateur SH-4 x64

Compilation Release réussie. Taxi 2, Direct3D 11 et dynarecs SH-4 et ARM7 : 168,45 FPS sur 720 images, 2 703 471 232 cycles. Les empreintes vidéo et PCM correspondent à la référence du banc avant découpage. Contrôle de fidélité sur cette séquence, sans conclusion de performance.

### Space Channel 5 PAL avec entrées manette

Release, Direct3D 11, SH-4 et ARM7 dynarec, mode synchrone. Les 9 600 appels ont terminé sans erreur. Les 9 510 images après chauffe donnent un débit de banc de 142,93 FPS. Le banc a reçu 9 600 blocs audio et 28 250 112 octets PCM. Les 9 548 appels qui publient une image ont également publié un bloc audio portant le même horodatage. Cette égalité vérifie le marquage des sorties par SegaEmu. Elle ne mesure pas le décalage entre le contenu sonore et les actions affichées.

Les captures 07201 à 09361 montrent la scène du spatioport puis Ulala et son vaisseau. L'automatisation a déclenché la séquence d'introduction après le menu. Les captures examinées ne confirment pas encore une réponse interactive pendant une séquence rythmique. Le banc est conservé pour la comparaison multithread et le contrôle des lectures GD-ROM.

### Space Channel 5, premier échange rythmique

Direct3D 11, Release, même suite de boutons sur 14 400 appels depuis le BIOS, ARM7 dynarec dans les deux cas. SH-4 dynarec : 149,76 FPS sur 14 310 images après chauffe. SH-4 interpréteur : 107,04 FPS sur 14 262 images. La capture dynarec 13801 montre Ulala et les cœurs du premier échange.

Sur les appels 12 841 à 14 400, les deux modes livrent chacun 1 560 paires audio/vidéo et 1 147 392 échantillons stéréo, avec un écart nul entre les horodatages publiés pour un même appel. Les 26 captures échantillonnées diffèrent entre moteurs. Dans cinq fenêtres PCM d'une seconde, la meilleure corrélation des signaux dans une plage de décalage de ±1 s est inférieure à 0,09. La comparaison depuis deux démarrages ne permet donc pas de mesurer un retard audio/vidéo à contenu égal. Le banc prépare une comparaison depuis un état commun à l'appel 12 840.

#### Reprise depuis une sauvegarde commune

Savestate pris après l'appel 12 840 avec le dynarec, puis relu avec chaque moteur lors de deux nouvelles sessions. Les deux reprises exécutent 1 560 appels, 5 204 745 280 cycles SH-4 et produisent 1 559 images et 1 147 392 échantillons stéréo. Débit du banc : 156,02 FPS en dynarec et 87,36 FPS en interpréteur. Les empreintes vidéo diffèrent. Aucune des 25 captures PNG comparées n'est identique octet à octet.

Recherche par corrélation PCM sur le canal gauche, par fenêtres d'une seconde. À 2 s et 7 s, le meilleur alignement est à 0 ms, avec une corrélation arrondie à 1,0000. À 12 s, 17 s et 22 s, le meilleur alignement décale l'interpréteur de +11,97 ms, +11,97 ms et +11,95 ms relativement au dynarec (corrélations 0,807, 0,978 et 0,923). C'est un écart PCM entre moteurs à partir du même état, pas une mesure du retard de la sortie sonore par rapport à l'action à l'écran. Sauvegarde : artifacts/dreamcast-arm7-ab/space-channel-rhythm.state.

### Prototype multithread borné au VBlank

Le producteur SH-4 exécute le budget de l'appel courant. La file PowerVR2 est consommée pendant ce budget, et le producteur réveille le consommateur même sans présentation. Les attentes RenderEnd et de rollback VRAM restent en place. L'activation reste interne au banc.

Reprise Space Channel 5 PAL depuis l'état commun, Release, SH-4 et ARM7 dynarec, 240 appels par variante. Dans chacune des six paires, le mode synchrone et le prototype donnent 800 730 112 cycles SH-4, le même PCM et la même empreinte vidéo pour le backend considéré.

| Backend | Images par essai | Synchrone | Multithread |
| --- | ---: | ---: | ---: |
| Direct3D 11 | 239 | 78,54 FPS | 94,60 FPS |
| Direct3D 11 OIT | 239 | 75,16 FPS | 77,19 FPS |
| OpenGL | 239 | 82,75 FPS | 91,49 FPS |
| OpenGL OIT | 239 | 85,20 FPS | 80,16 FPS |
| Vulkan | 237 | 68,23 FPS | 83,56 FPS |
| Vulkan OIT | 237 | 74,89 FPS | 84,75 FPS |

Le passage Direct3D 11 de 1 560 appels a également produit le même PCM, les mêmes 1 559 images et 5 204 745 280 cycles dans les deux modes. Débits de 138,11 et 142,12 FPS. Un passage par mode ne suffit pas à établir les gains. Il reste à vérifier le démarrage sans savestate, les arrêts et reprises, ainsi que les erreurs du consommateur.

### Démarrage à froid et reprises du prototype multithread

Space Channel 5 PAL, Release, dynarecs SH-4 et ARM7. Douze démarrages depuis le BIOS, 810 appels par passage. Pour chaque paire synchrone et multithread, les 720 images mesurées, le PCM, les chronologies par appel et les 2 703 471 232 cycles SH-4 correspondent. Les débits isolés varient, sans gain établi pour l'ensemble des backends.

L'arrêt du mode borné suit désormais le chemin synchrone. Il ne réveille pas les barrières VRAM ni n'injecte le message Stop de la boucle continue. Après ce changement, deux passages Direct3D 11 depuis le même état, avec deux sauvegardes et rechargements en cours de partie, donnent 299 images mesurées et 1 000 912 640 cycles dans les deux modes, avec des empreintes PCM et vidéo identiques. La gestion des erreurs de rendu reste à éprouver.

### Erreurs du rendu multithread

Une exception injectée au retrait d'un message Render sous Direct3D 11 est remontée à RunFrame sans dépasser le délai de surveillance de 20 s. Le chemin d'erreur marque la machine en état Error, arrête le SH-4, débloque les attentes du PowerVR et rejoint le producteur dans finally. Une seconde injection, avec une exception de chaque côté et une capture explicite dans le banc, a récupéré les deux causes dans AggregateException. Les sondes ont été retirées.

### Réglage vidéo RML et divergence Direct3D 11

SegaEmu publie le réglage Rendu multithread dans Video et lit la valeur enregistrée dans les options de la machine. Le banc a vérifié que la description de la machine expose l’option avec redémarrage requis et que les valeurs Activé et Désactivé commandent le mode PowerVR. Le réglage est désactivé par défaut.

Space Channel 5, comparaison A/B/B/A depuis le savestate, 720 appels. Direct3D 11 : 111,18 / 128,86 / 120,23 / 117,75 FPS. OpenGL OIT : 110,59 / 109,83 / 110,86 / 110,88 FPS. Vulkan : 107,03 / 118,81 / 113,69 / 98,28 FPS. Les cycles, le PCM et la chronologie par appel concordent. Une passe multithread Direct3D 11 a une empreinte vidéo différente. Dans la capture 13501 de cette passe, 242 pixels de la dernière colonne diffèrent.

En rejouant via le réglage de production, une passe multithread sur trois reproduit un écart. Dans la fenêtre avec empreinte par image, le premier écart est à l’appel 13 478, suivi de 82 autres images. La comparaison ne retrouve aucune de ces empreintes à plus ou moins quatre appels dans la référence. La cause reste à isoler dans la préparation du rendu ou la capture.

### Localisation de la divergence Direct3D 11 et publication VRAM

La divergence réapparaît à l'appel 13 478 sous le banc instrumenté. Sur les premières captures divergentes, 99 pixels changent, tous dans la colonne x=639. Les rectangles de découpe enregistrés par appel sont identiques entre les deux passages, et la seule allocation de la cible précède la séquence et est accompagnée d'un effacement. Une passe synchrone a ensuite reproduit une variation dans la même colonne. Le défaut n'est donc pas exclusif au mode multithread. Reste à comparer la texture couleur avant la passe de capture et les pixels produits par cette passe.

Le diagnostic décalant temporairement RenderEnd a déclenché une NullReferenceException dans PrepareManagedWrite. La table _vramLocks était publiée avant que toutes les listes de pages soient créées. Elle est désormais initialisée localement puis publiée par écriture volatile. Sur quatre reprises Direct3D 11 avec cette correction, les 720 appels se sont terminés avec les mêmes cycles SH-4, sans exception. L'écart de pixels demeure. Le déplacement temporaire de RenderEnd a été retiré.

### Texture couleur Direct3D 11 et fin de rendu

La lecture directe de la texture couleur, à taille et format identiques, reproduit la divergence au même appel 13 478 dans deux des quatre reprises multithread. À l'appel 13 501, seuls des pixels de x=639 diffèrent (96 et 245 pixels selon le passage). Les deux reprises synchrones ont donné l'empreinte de référence. Le rééchantillonnage de la capture n'est donc pas nécessaire au défaut.

Avec la table VRAM correctement publiée, cinq reprises multithread supplémentaires ont terminé après déplacement temporaire de RenderEnd derrière Render. Quatre ont produit l'empreinte de référence et une a divergé. Les cinq ont exécuté 2 402 190 336 cycles SH-4. Le déplacement de RenderEnd et le chemin de capture directe ont été retirés. La recherche reste centrée sur la production de la texture couleur Direct3D 11.

### Données géométriques Direct3D 11

Cinq reprises de 720 appels avec empreintes des sommets, indices, triangles de volumes modificateurs et constantes de matrice au moment de leur envoi au GPU. Les empreintes sont identiques à chaque appel dans les cinq traces, y compris lors de l'écart qui commence à 13 478. Le passage synchrone a également reproduit l'écart. Le prochain contrôle porte sur les constantes des pixels, les états de dessin et les textures.

### Correction de la dernière colonne Direct3D 11

Les états de dessin, les constantes pixel significatives et la table de brouillard concordent. À l'appel 13 478, les passages qui divergent transmettent une texture YUV planaire à pas variable dont les octets varient (TCW 1E064900, TSP 2091A4F5). La conversion n'écrit que les pixels correspondant au pas et à la hauteur lisible en VRAM. La texture est néanmoins envoyée dans ses dimensions complètes. Les zones non écrites lisaient le contenu résiduel du tampon natif.

Les conversions 16 et 32 bits initialisent les marges non écrites avant conversion et mise à disposition de la texture. Après correction, six reprises Direct3D 11 (deux synchrones et quatre multithread) depuis le même savestate ont produit les mêmes 719 images, le même PCM, la même chronologie et 2 402 190 336 cycles SH-4 sur 720 appels. L'empreinte vidéo est celle des passages de référence. Le multithread reste désactivé par défaut dans RML Video.

### Validation multithread après correction des textures planaires

Space Channel 5 PAL, même savestate, Release, SH-4 et ARM7 dynarec. 720 appels par passage. Les cycles SH-4 (2 402 190 336), les empreintes PCM et vidéo et la chronologie par appel sont identiques dans chaque paire. Les empreintes individuelles relevées à partir de l'appel 13 301 concordent également, y compris à l'ancien point de divergence 13 478.

| Backend | Images | Synchrone | Multithread |
| --- | ---: | ---: | ---: |
| Direct3D 11 | 719 | 119,75 FPS | 123,59 FPS |
| Direct3D 11 OIT | 719 | 108,61 FPS | 99,75 FPS |
| OpenGL | 719 | 114,58 FPS | 111,59 FPS |
| OpenGL OIT | 719 | 105,69 FPS | 105,59 FPS |
| Vulkan | 717 | 91,06 FPS | 109,16 FPS |
| Vulkan OIT | 717 | 107,09 FPS | 118,05 FPS |

Une paire par backend. Ces relevés documentent le débit de cette séquence et ne suffisent pas pour généraliser un gain. Les captures sont sous artifacts/dreamcast-arm7-ab/thread-final-*. Le réglage reste désactivé par défaut.

### Premier écart PCM de Space Channel 5

Depuis le savestate commun à l'appel 12 840, le premier échantillon stéréo différent est à l'index 18 112 (base zéro), soit 410,70 ms. Il est publié à l'appel 12 866, à l'index 192 du bloc remis par SegaEmu. Dynarec (1983, 1218), interpréteur (1983, 1219). Une différence supérieure à 256 unités apparaît à l'appel 13 076. Le banc court instrumenté a reproduit l'index et les valeurs du premier échantillon divergent.

Dans la fenêtre 42 900 000 000 à 42 927 500 000 cycles, les 6 064 appels de production d'échantillon AICA ont exactement les mêmes cycles SH-4. Les 3 264 écritures AICA par moteur ont les mêmes compteurs par adresse. Parmi elles, le registre 0x280D, qui sélectionne le canal surveillé, reçoit des valeurs différentes. Quatre écritures de 0x8000 à 0x1F80 déclenchent KYONEX pour tous les canaux. Leurs valeurs correspondent mais leurs échéances diffèrent. Dans cette fenêtre, la troisième intervient à 42 919 444 288 cycles en dynarec et 42 915 457 984 en interpréteur. L'écart de date ne prouve pas encore qu'un canal change effectivement d'état. Le diagnostic suivant doit relever les transitions KeyOn/KeyOff et leur source.

### Transitions des canaux AICA dans Space Channel 5

Reprise de 238 appels depuis le même état avec ARM7 dynarec dans les deux passages. Les 119 exécutions de KYONEX observées à l'adresse 0x1F80 viennent toutes du chemin d'écriture ARM7. Deux seulement déclenchent des transitions effectives. Le canal 50 part à 43 626 623 040 cycles en dynarec SH-4 et à 43 629 824 896 en interpréteur, soit 16,01 ms plus tard. Le canal 51 part à 43 626 659 328 et 43 630 595 904, soit 19,68 ms plus tard. Aucun KeyOff effectif n'a été observé dans cette fenêtre.

Ces deux déclenchements arrivent bien après le premier écart PCM d'une unité à l'appel 12 866 et à proximité de la divergence plus forte à l'appel 13 076. Ils localisent une différence de livraison ou de traitement des commandes audio, sans expliquer le premier écart PCM. Les sondes ont été retirées.

### Livraison des commandes audio en RAM AICA

Sur 238 appels depuis le savestate, le SH-4 remplit une file à partir de l'offset ARAM 0x012200 et écrit 1 à 0x012400. L'ARM7 efface les premiers octets des entrées après lecture. Le dernier paquet avant les départs observés des canaux 50 et 51 contient la valeur 0x0302FF11 à 0x012280 dans les deux modes. En dynarec, la valeur est écrite à 43 626 490 880 cycles et la file signalée à 43 626 493 120. En interpréteur, les cycles correspondants sont 43 629 154 240 et 43 629 457 088. Le mot 0x0C03FF11 est dans le même paquet en dynarec (0x012290) et dans le paquet suivant en interpréteur (0x012200, écrit à 43 630 225 856 puis signalé à 43 630 236 160). La composition et la date des paquets divergent avant la réception des déclenchements AICA. Les sondes RAM ont été retirées. Le premier point où le SH-4 prend un chemin différent dans la production de ces paquets reste à tracer.

### Première publication de la file audio après le savestate

Sur 238 appels, les deux modes publient 119 paquets. Les 117 premiers contiennent les mêmes commandes actives dans le même ordre. Le premier est signalé à 42 845 626 432 cycles en dynarec et à 42 848 279 936 en interpréteur, soit 13,27 ms plus tard. Il est publié pendant l'appel 12 842 dans le premier cas et 12 843 dans le second. Au paquet 118, une commande de plus est groupée avec les autres en dynarec puis transmise dans le paquet suivant en interpréteur. Les suites aplaties des commandes actives coïncident sur leur longueur commune.

Les deux moteurs reprennent le même PC (0x8C0F4954) au même cycle (42 840 062 272). Leurs PC sont déjà différents à la fin du premier RunFrame, au cycle commun 42 843 398 976 : 0x8C08CCD4 en dynarec et 0x8C00FA00 en interpréteur. L'écart précède donc la première publication de la file. Il reste à établir si le PC interprété correspond à une prise d'interruption au VBlank et à comparer son cycle et son SPC au chemin dynarec avant d'intervenir.

### Interruptions SH-4 au premier VBlank de Space Channel 5

Reprise du savestate commun au cycle 42 840 062 272. La première interruption prise est 0x0320 (IRL9), au vecteur 0x8C00FA00 et avec le même SPC 0x8C0F3EC0 dans les deux moteurs. Elle est prise à 42 840 064 064 en dynarec, contre 42 840 072 128 en interpréteur, soit 8 064 cycles (40,32 µs) plus tard. L'écart est donc déjà présent avant le premier VBlank. À la fin du premier RunFrame, les deux moteurs prennent 0x0320 au même cycle 42 843 398 976, mais avec des SPC différents : 0x8C08CCE6 et 0x8C0F45C4.

La sélection d'interruption par priorité et la mise à jour de SPC, SSR et du vecteur dans Sh4.Interrupts.cs suivent sh4_interrupts.cpp de Flycast. Les boucles interpréteur et dynarec traitent aussi les échéances en fin de tranche dans la référence. Cette comparaison ne tranche pas entre un écart de budget, d'instruction ou de masquage avant la première interruption. L'intervalle à tracer est réduit aux 9 856 premiers cycles depuis la reprise. La sonde a été retirée.

### Trace du budget SH-4 et chargement du savestate dans Flycast

Sur le premier appel SegaEmu, le compteur de cycles est nul au chargement. L'interpréteur commence par une instruction à 0x8C0F4954, puis recharge la tranche. Le dynarec rencontre une entrée FPCB manquante, compile, puis entre dans le premier bloc au cycle 42 840 062 720 avec 448 cycles au compteur. Le bloc est facturé 39 cycles. Dans la trace interprétée, une répétition de la boucle ramène le compteur de 320 à 64 (256 cycles). Flycast x64 utilise également un traitement du bloc absent qui peut revenir à la boucle avant d'exécuter le code compilé. Le décodeur Flycast réinitialise son calculateur par bloc et le CPU_RATIO de l'interpréteur est 8 hors mode strict. Ces écarts inter-moteurs ne suffisent pas à diagnostiquer une anomalie de portage.

Le savestate SegaEmu de 27 631 532 octets est accepté par retro_unserialize dans les deux DLL Flycast libretro disponibles, et chacune produit ensuite quatre images. La taille annoncée pour une sauvegarde native via libretro est 37 748 736 octets. Cette première vérification établit que le même fichier peut servir au comparatif. Le PCM fourni par quatre appels libretro n'est pas directement comparable par appel à SegaEmu tant que le cadencement VBlank, le mode de rendu et le moteur actif de chaque DLL ne sont pas établis. Les sondes SegaEmu et le changement temporaire du banc ont été retirés.

#### Interruptions Flycast à la reprise de Space Channel 5

Le même savestate a été chargé dans Flycast 12a7f18, avec le cadencement VBlank activé, le rendu multithread désactivé et deux builds distingués par la valeur de `DynarecEnabled`. La première interruption IRL9 (INTEVT 0x0320) donne les mêmes valeurs dans chaque paire.

| Moteur | Cycle SegaEmu | Cycle Flycast | SPC | Vecteur |
| --- | ---: | ---: | --- | --- |
| Interpréteur | 42 840 072 128 | 42 840 072 128 | 0x8C0F3EC0 | 0x8C00FA00 |
| Dynarec | 42 840 064 064 | 42 840 064 064 | 0x8C0F3EC0 | 0x8C00FA00 |

L'écart de 8 064 cycles (40,32 µs à 200 MHz) est donc déjà présent dans Flycast à cette interruption. Ces mesures portent sur le début de la reprise. La conformité PCM pendant la séquence rythmique reste à établir par moteur.

#### PCM Flycast après chargement

Sur 260 images par moteur depuis le savestate commun, Flycast fournit 383 992 échantillons stéréo en dynarec et 386 936 en interpréteur. Les derniers échantillons non nuls se trouvent aux indices 19 448 et 22 616 respectivement. SegaEmu fournit du son sur toute cette fenêtre. Un recalage ne suffit pas à comparer la séquence rythmique. Les captures sont sous artifacts/dreamcast-arm7-ab (flycast-pcm-aligned).

#### Contrôle de la reprise audio avec une sauvegarde native Flycast

Avec Flycast interpréteur déjà lancé, la capture continue contient 384 210 échantillons stéréo et la reprise de sa sauvegarde native en contient 382 732. Quatre fenêtres de 4 096 échantillons stéréo sont identiques bit à bit, sans décalage, aux indices 4 096, 44 100, 176 400 et 308 700. En chargeant ensuite la sauvegarde SegaEmu dans cette même session Flycast, 850 469 des 850 526 échantillons stéréo sont non nuls sur 260 appels. Le silence mesuré en chargeant la sauvegarde commune avant le premier appel ne se reproduit donc pas dans cette session déjà lancée. Le nombre d’échantillons par appel diffère encore et empêche une comparaison calée sur les appels RunFrame. Les trois captures sont sous artifacts/dreamcast-arm7-ab (flycast-native-resume).

Dans libretro, retro_unserialize redémarre le cœur si le premier retro_run a déjà eu lieu. Lors du chargement à froid, ce démarrage est différé au premier retro_run. Le contrôle réalisé distingue les deux conditions de chargement sans établir quelle transition provoque le silence.

#### Comparaison PCM par moteur après un appel de démarrage Flycast

Un seul appel de démarrage avant chargement du savestate commun suffit à éviter le silence en interpréteur. Sur quatre sessions indépendantes avec 0, 1, 30 et 521 appels préalables, le PCM contient respectivement 20 935, 383 993, 382 522 et 382 522 échantillons stéréo non nuls. Le dynarec produit 383 992 échantillons stéréo non nuls avec un appel préalable.

La comparaison des flux stéréo dans leur ordre de production, sans décalage ni rééchantillonnage, donne les résultats suivants sur la portion commune.

| Moteur | Échantillons stéréo comparés | Positions différentes | Premier indice différent | Écart maximal par canal |
| --- | ---: | ---: | ---: | ---: |
| Dynarec | 383 992 | 0 | — | 0 |
| Interpréteur | 383 993 | 122 | 27 729 | 3 unités PCM 16 bits |

Le dynarec est identique bit à bit sur cette capture. En interpréteur, les 122 différences résiduelles restent à expliquer. Les captures Flycast sont dans artifacts/dreamcast-arm7-ab (flycast-warm), et celles de SegaEmu dans space-channel-resume-dynarec et space-channel-resume-interpreter.

Les trois reprises Flycast en interpréteur avec 1, 30 et 521 appels préalables donnent les mêmes 122 différences face à SegaEmu sur leur portion commune. Elles se concentrent dans deux fenêtres. Les indices PCM 27 729 à 27 930 contiennent 42 positions différentes, toutes publiées par SegaEmu à l’appel 12 879. Les indices 112 304 à 112 676 en contiennent 80, toutes publiées à l’appel 12 994. Le reste de la portion commune est identique. Cette distribution permet de cibler les écritures et l’état du mixeur AICA autour de ces deux fenêtres.

#### Contrôle du moteur ARM7 sur la fenêtre PCM

Depuis le même savestate, SH-4 interprété et Direct3D 11 synchrone, SegaEmu termine 260 appels avec 867 457 472 cycles SH-4 et la même empreinte vidéo dans les deux modes ARM7. Le PCM contient 190 976 échantillons stéréo par passage. Avec ARM7 dynarec, il reproduit les 122 différences face à Flycast SH-4 interprété, avec le même premier indice 27 729 et un maximum de 3 unités. En changeant uniquement le moteur ARM7 de SegaEmu, 29 968 positions PCM changent dès l’indice 16 747, avec un écart maximal de 6 895 unités. Ce contrôle met en évidence une divergence ARM7 antérieure aux deux petites fenêtres. Les captures et journaux sont dans artifacts/dreamcast-arm7-ab (pcm-arm7-control).

#### Comparaison ARM7 avec le même moteur dans Flycast

Flycast a été recompilé avec SH-4 interprété et FEAT_AREC désactivé. Une trace dans runInterpreter confirme l’exécution de l’interpréteur ARM7 pendant la reprise du savestate. Sur les 190 976 échantillons stéréo communs aux deux interpréteurs ARM7, 53 positions diffèrent, à partir de l’indice 112 416, avec un écart maximal de 2 unités PCM par canal. La divergence à l’indice 16 747 apparaît également lorsque seul le mode ARM7 change dans Flycast. Les grandes différences entre moteurs ARM7 ne démontrent donc pas un défaut de portage à elles seules. Les 53 écarts résiduels de la comparaison entre homologues restent à isoler. Capture flycast-arm7-interpreter-verified.pcm sous artifacts/dreamcast-arm7-ab. Les sources Flycast ont été restaurées.

#### Alignement des sondes du mixeur AICA

Les sondes temporaires par canal ont été compilées et exécutées dans les deux interpréteurs. Le compteur du mixeur SegaEmu correspond à l’indice PCM de la reprise dans la fenêtre mesurée. Celui de Flycast inclut 21 736 échantillons antérieurs à la capture. La somme des contributions gauche des canaux Flycast aux compteurs 112 400 à 112 459 est corrélée à 1,0 au PCM des indices 90 664 à 90 723. Comparer les deux traces au même compteur associerait donc deux portions audio différentes. Pour examiner la différence à l’indice 112 416, la fenêtre native doit être centrée autour du compteur 134 152, ou le compteur doit être remis à zéro au chargement. Les deux fichiers source ont été restaurés. Les traces sont dans artifacts/dreamcast-arm7-ab/pcm-mix-flycast.log et pcm-mix-sega/run.log.

Le décalage du compteur Flycast avant reprise varie avec le démarrage. La sonde le remet désormais à zéro dans le désérialiseur pour le diagnostic. Sur les 60 échantillons alignés à partir de 112 400, seuls les canaux AICA 56 et 57 divergent, à 28 et 10 positions respectivement. À 112 416, le canal 56 fournit 161 à gauche dans SegaEmu et 160 dans Flycast. Les canaux 57 et 58 concordent à cet instant. Le premier écart se trouve donc dans la contribution du canal 56, avant le mixage final ou la sortie libretro. La sonde a été retirée des sources. Traces sous artifacts/dreamcast-arm7-ab/pcm-mix-flycast-reset.log et pcm-mix-sega/run.log.

La sonde détaillée du canal 56 localise la première différence dans S1, à l’indice 112 415 : SegaEmu a 161 et Flycast 160. S0 vaut 45 des deux côtés et la fraction d’interpolation vaut zéro, donc cette différence devient audible à l’échantillon suivant lorsque S1 devient S0. À 112 416, le filtre laisse passer respectivement 2 576 et 2 560 sans modification. L’atténuation et le coefficient de volume sont identiques. Le filtre et le mixage appliquent ainsi le même calcul à deux échantillons source différents. Les traces sont dans artifacts/dreamcast-arm7-ab/pcm-detail-flycast.log et pcm-detail-sega/run.log. Les sondes ont été retirées.

Le canal 56 est en PCM16 au premier écart. Les deux moteurs lisent la même base ARAM (0x1FBFC0) et le même indice suivant (6 304), soit l’adresse 0x1FF100. À l’appel du décodeur d’échantillon 112 414, le mot courant vaut 45 dans les deux moteurs, mais le mot suivant vaut 161 dans SegaEmu et 160 dans Flycast. Le quantificateur ADPCM n’intervient pas en PCM16. Les valeurs des mots suivants divergent également d’une unité. La piste est donc le contenu ARAM avant la lecture. Les traces pcm-decode-flycast.log et pcm-decode-sega/run.log sont dans artifacts/dreamcast-arm7-ab. Les sondes ont été retirées.

Le premier écart PCM16 est déjà présent dans le mot ARAM 0x1FF100 lu par les deux moteurs. Pour cet échantillon, l’interpolation, le filtre et le coefficient de volume donnent les mêmes résultats à entrée égale. La recherche du producteur de ce mot reste ouverte et passe après la revue générale. Le comportement ARM7 commun à Flycast et SegaEmu est conservé.

#### Retour de RunFrame en rendu multithread

Flycast lance le producteur SH-4 séparément, puis Emulator::render consomme la file jusqu’à une présentation. En mode multithread, son VBlank ne stoppe pas le SH-4 hors GGPO. Dans SegaEmu avec VblankPacing, DreamcastEmulator.RenderVblankBudget lance Run sur une tâche. VBlank stoppe le SH-4. Le thread appelant termine les messages déjà en file et rejoint la tâche dans le finally. ManagedCore.RunFrame publie ensuite l’audio, invoque le callback hôte, puis effectue la capture vidéo avant de rendre la main. Arrêter le SH-4 au VBlank borne bien le temps émulé. Le coût du rendu restant et celui de la capture restent dans la durée murale de RunFrame. Le retour Flycast au point de présentation et le retour SegaEmu au VBlank suivi de la capture ont donc des contrats différents. La comparaison ne suffit pas à attribuer la perte à la création de la tâche, à la file ou à la capture.

#### Temps avant et après le callback de capture

Space Channel 5, Release, dynarecs SH-4 et ARM7, 360 appels par passage depuis le même savestate. Ordre synchrone, multithread, multithread, synchrone. Les moyennes ci-dessous excluent les 30 premiers appels. Le callback marque le début de la capture vidéo. La colonne avant capture comprend également l’émulation, le traitement de la file PowerVR et la publication audio.

| Backend | Mode | Avant capture, ms/appel | Capture, ms/appel | FPS publiés sur tout le passage |
| --- | --- | --- | --- | --- |
| Direct3D 11 OIT | Synchrone | 7,830 / 7,955 | 0,932 / 0,917 | 90,15 / 92,08 |
| Direct3D 11 OIT | Multithread | 7,841 / 7,720 | 0,890 / 0,848 | 95,99 / 97,36 |
| Vulkan | Synchrone | 7,892 / 8,244 | 1,280 / 1,221 | 84,58 / 86,10 |
| Vulkan | Multithread | 7,307 / 7,218 | 1,336 / 1,376 | 97,24 / 96,15 |

Les huit essais ont les mêmes cycles SH-4 (1 201 095 168) et le même PCM. Les empreintes vidéo concordent dans chaque backend. Sur Vulkan, le gain observé est avant la capture. La capture dure légèrement plus longtemps en multithread. Sur Direct3D 11 OIT, les temps avant capture se recouvrent et le ralentissement du relevé précédent ne se reproduit pas sur ce savestate. Le banc a été restauré. Les traces et captures sont dans artifacts/dreamcast-arm7-ab/render-phase-*.

#### Chemin de capture Vulkan dans SegaEmu

DreamcastVideoOutput.Capture appelle PvrFrameOutput.ReadVideoFrame à chaque RunFrame. Pour Vulkan et Vulkan OIT, ce chemin réutilise ReadLastFrame, issu de la capture d’écran Flycast. Chaque lecture teste le format RGB8, crée une cible, une passe, un framebuffer, un pipeline quad, un tampon de commandes et une fence. Elle dessine un quad, copie le résultat dans le tampon CPU, attend la fence, convertit les pixels en XRGB et présente la swapchain cachée avant de retourner. La mesure de capture inclut donc aussi la présentation. Le chemin Flycast de présentation normale passe par VulkanContext::Present, tandis que VulkanContext::GetLastFrame sert à lire une image. La première correction à chiffrer est la réutilisation des ressources de lecture à dimensions, format et rotation constants. La fence et la présentation restent nécessaires au chemin actuel et leur coût doit être relevé séparément.

#### Ventilation de la capture Vulkan

Space Channel 5, Release, 360 appels par passage depuis le même savestate. Moyennes en millisecondes après les 30 premières lectures.

| Backend | Mode | Préparation | Soumission et fence | Map, conversion et unmap | Présentation |
| --- | --- | ---: | ---: | ---: | ---: |
| Vulkan | Synchrone | 0,219 | 0,685 | 0,772 | 0,117 |
| Vulkan | Multithread | 0,211 | 0,517 | 0,697 | 0,105 |
| Vulkan OIT | Synchrone | 0,227 | 0,409 | 0,711 | 0,111 |
| Vulkan OIT | Multithread | 0,233 | 0,478 | 0,716 | 0,112 |

Les quatre passages ont les mêmes cycles et le même PCM. Les images concordent entre modes dans chaque backend. La préparation est mesurable et la conversion avec map/unmap est le poste le plus coûteux dans ces passages. Les sondes ont été retirées. D3D11 réutilise déjà ses textures, mais redessine et effectue un Map bloquant. OpenGL passe par GetLastFrame et glReadPixels, puis SegaEmu convertit RGB en XRGB. Les traces sont dans artifacts/dreamcast-arm7-ab/vulkan-phases-*.

#### Réutilisation des ressources de capture Vulkan

La capture garde maintenant la cible et son transfert, la passe, le framebuffer, le pipeline, le drawer, le pool privé, le tampon de commandes et la fence. Le contexte les recrée si les dimensions ou la rotation changent. Il les libère avant les descripteurs et le device. La fence est attendue avant la lecture CPU et le tampon de commandes est réinitialisé dans son propre pool.

Sur le même savestate Space Channel 5, les quatre passages Release de 360 appels retrouvent les empreintes vidéo précédentes pour chaque backend et le même PCM, avec 1 201 095 168 cycles SH-4. Débits observés : Vulkan 78,84 FPS en synchrone et 88,16 FPS en multithread. Vulkan OIT 91,40 et 94,39 FPS. Le relevé précédent était instrumenté. Il ne constitue pas une référence équivalente pour attribuer un gain à cette modification. Captures dans artifacts/dreamcast-arm7-ab/vulkan-reuse-*.

#### Mesure A/B sans instrumentation du cache de capture Vulkan

Space Channel 5, Release, même savestate, 360 appels par passage. Chaque ligne suit l’ordre référence, cache, cache, référence.

| Configuration | Référence, FPS | Cache, FPS | Écart des moyennes |
| --- | ---: | ---: | ---: |
| Vulkan synchrone | 79,17 / 81,64 | 94,29 / 87,62 | +13,1 % |
| Vulkan multithread | 95,13 / 100,17 | 101,35 / 99,09 | +2,6 % |
| Vulkan OIT synchrone | 94,79 / 91,19 | 92,53 / 96,44 | +1,6 % |
| Vulkan OIT multithread | 97,37 / 94,13 | 100,82 / 98,24 | +3,9 % |

Les 16 passages ont le même PCM et 1 201 095 168 cycles SH-4. Chaque backend retrouve ses 357 images et son empreinte vidéo à chaque passage. Le gain est le plus net sur Vulkan synchrone. Les plages se recouvrent en Vulkan multithread et Vulkan OIT synchrone. Captures dans artifacts/dreamcast-arm7-ab/vulkan-ab-*.

#### Copie directe de la cible Vulkan

Les cibles écran Vulkan et Vulkan OIT autorisent une copie de transfert sans tampon CPU individuel. La capture utilise le tampon partagé quand la cible RGBA couvre exactement la surface demandée, sans rotation et hors émulation du framebuffer. Elle rétablit ensuite le layout de lecture du shader. Les autres cas gardent le rendu quad. La présentation de la swapchain reste active.

Sur Space Channel 5, chacune des 357 lectures par backend a pris le chemin direct à 640 × 480. Les empreintes des images, le PCM et les 1 201 095 168 cycles SH-4 concordent avec les références. Ces passages synchrones étaient instrumentés pour compter les copies directes. Ils ne mesurent pas le gain. Captures dans artifacts/dreamcast-arm7-ab/vulkan-direct-*.

#### Mesure A/B de la copie directe Vulkan

Space Channel 5, Release, même savestate, 360 appels par passage. La référence réutilise déjà les ressources de capture. Deux passages par variante, en ordre alterné A/B/B/A.

| Configuration | Ressources réutilisées, FPS moyens | Copie directe, FPS moyens |
| --- | ---: | ---: |
| Vulkan synchrone | 92,48 | 80,01 |
| Vulkan multithread | 102,33 | 97,03 |
| Vulkan OIT synchrone | 94,85 | 95,33 |
| Vulkan OIT multithread | 95,05 | 98,15 |

Les 16 passages ont le même PCM et les mêmes cycles SH-4, avec des images identiques par backend. La copie directe est retirée à cause de la régression en Vulkan synchrone et des mesures qui se recouvrent en OIT. Le cache de ressources est conservé. Captures dans artifacts/dreamcast-arm7-ab/vulkan-copy-ab-*.

#### Essai sans présentation Vulkan vers la fenêtre cachée

Space Channel 5, Release, même savestate, 360 appels par passage. Ordre référence, sans présentation, sans présentation, référence. Ollama a confirmé zéro modèle chargé pendant le comparatif.

| Configuration | Référence, FPS moyens | Sans présentation, FPS moyens |
| --- | ---: | ---: |
| Vulkan synchrone | 88,14 | 92,31 |
| Vulkan multithread | 99,51 | 98,95 |
| Vulkan OIT synchrone | 93,12 | 89,06 |
| Vulkan OIT multithread | 101,79 | 95,28 |

Les 16 passages ont le même PCM, les mêmes cycles et les mêmes images par backend. La variante supprime la présentation, mais conserve la capture vers le CPU. Les résultats varient selon le mode et la variante a été retirée. Captures dans artifacts/dreamcast-arm7-ab/vulkan-wsi-ab-*.

Le flux RML est aujourd’hui déclaré sous forme de pixels CPU par VideoFrame. VeldridVideoSurface téléverse ces pixels via UpdateTexture et OpenGlVideoSurface via glTexImage2D. WpfVideoSurface les copie dans un WriteableBitmap. Une présentation GPU doit donc traverser le contrat d’émulation et arriver jusqu’à la surface hôte avant le traitement de pixels CPU. La capture et les effets logiciels nécessitent toujours ce chemin CPU.

#### Frontière du partage GPU avec RML

SegaEmu est créé directement par MachineFactory dans le processus hôte. ProcessCore et la mémoire mappée concernent les cœurs externes. La première intégration GPU SegaEmu peut donc garder le protocole interprocessus actuel. Le contrat VideoFrame expose uniquement les pixels CPU. MachineVideoPresenter met les images en attente, peut remplacer une image en attente et conserve la dernière image terminée. Une texture exposée au présentateur doit donc rester valide jusqu’à ce que la surface GPU ait fini de la lire. Sa durée de vie doit aussi couvrir le remplacement de file, la fermeture et le changement de backend.

Veldrid expose le périphérique D3D11 et permet de créer une Texture à partir d’un objet ID3D11Texture2D. Le pointeur de la texture du PowerVR reste associé à son périphérique d’origine. Pour deux périphériques, la surface doit ouvrir une ressource partagée sur son propre périphérique avant de la transmettre à Veldrid. La file Vulkan et le groupe de partage OpenGL imposent chacun leur propre contrat de partage. Ces chemins ne doivent pas traiter un VkImage ou un nom OpenGL d’une autre instance comme une texture locale. WPF, les captures et les traitements logiciels restent consommateurs de pixels CPU.

#### Validation du partage D3D11

Deux périphériques matériels ont ouvert la même texture BGRA8 via IDXGIResource.SharedHandle et ID3D11Device.OpenSharedResource. Le producteur a alterné rouge et bleu sous la clé 0, puis le consommateur a acquis la clé 1. Les 32 actualisations et les 8 192 pixels ont été vérifiés. La lecture CPU servait uniquement à vérifier le résultat du banc. Le prototype a été retiré. Le paquet Vortice utilisé expose AcquireSync sans résultat. Le raccordement hôte doit distinguer une acquisition réelle d’un délai dépassé avant de lire ou recycler un emplacement.

#### Durée de vie des images et choix du chemin CPU

Le chemin public IEmulationVideo expose LatestFrame et un événement FrameReady. Le présentateur peut remplacer _pendingGpuFrame sous _gpuFrameGate avant le réveil du worker. Il peut aussi ignorer une image d’une ancienne génération de présentation. Les statistiques et la dernière image terminée continuent alors de vivre indépendamment de la file. Ces points empêchent d’associer le recyclage de la texture au simple retour de FrameReady.

VeldridVideoSurface applique actuellement des opérations CPU avant UpdateTexture, dont le détramé et le traitement de la connexion vidéo. L’entrée GPU doit être négociée avant RunFrame pour supprimer la lecture systématique dans SegaEmu. Une surface ou un réglage qui requiert ces opérations garde la sortie CPU. Pour le chemin GPU, le producteur doit garder un emplacement disponible jusqu’à libération de la texture par la surface. Le remplacement de la file et le changement de génération doivent rendre l’emplacement même si la surface ne dessine jamais l’image.

#### Import D3D11 dans Veldrid

Le périphérique du producteur et celui de Veldrid utilisent la RTX 4070 SUPER. Le test ouvre le handle DXGI sur le périphérique Veldrid, importe le pointeur local comme Texture et crée une TextureView. Après 32 écritures alternées, le contrôle natif et la copie enregistrée par Veldrid retrouvent les couleurs de référence. Les 8 192 pixels lus par Veldrid concordent et les acquisitions des clés 0 et 1 renvoient toutes S_OK. La lecture staging servait au contrôle. Le banc temporaire a été supprimé et le résultat est dans artifacts/dreamcast-arm7-ab/veldrid-import-result.log.

Veldrid 4.9.0 construit un wrapper autour du pointeur ID3D11Texture2D fourni et libère la référence native à sa destruction. Son fence D3D11 est signalée après ExecuteCommandList, avant une preuve de fin GPU. L’intégration devra respecter la propriété de cette référence et conserver la synchronisation DXGI pendant la consommation.

#### Négociation de la sortie D3D11 dans SegaEmu

SegaEmu propose le handle DXGI au consommateur synchrone avant toute capture. Si celui-ci accepte, ManagedCore ne produit pas de VideoFrame CPU pour cet appel. S’il refuse, la capture existante prend le relais. Dans le banc Space Channel 5, Direct3D 11 et Direct3D 11 OIT ont offert chacun 59 handles en 60 appels, avec 30 captures CPU de repli quand le consommateur de test refuse une image sur deux. Le test vérifie les dimensions, le handle non nul et l’absence de VideoFrame CPU après acceptation. Il ne dessine pas la texture. Les deux modes ont parcouru 200 182 528 cycles SH-4. Le banc a été restauré.

#### Validation de la surface D3D11 de RML

La surface Veldrid de RML, avec les dépendances isolées comme dans le lanceur, a affiché les images de SegaEmu dans une fenêtre de contrôle. Sur 32 appels depuis le savestate Space Channel 5, chaque backend D3D11 et D3D11 OIT a offert 31 textures. Le consommateur a refusé une image sur cinq et les six replis CPU attendus ont été affichés. Pour deux images par backend, les 307 200 pixels RGB lus à la demande dans Veldrid égalent ceux de la capture CPU du même appel. Les quatre PNG et les journaux sont dans artifacts/dreamcast-arm7-ab/host-d3d11-captures. Le banc a exercé la surface réelle dans une fenêtre de contrôle, sans traverser le présentateur de la session RML complète.

#### Basculement D3D11 et WPF en pause

Le banc exécute la machine SegaEmu et le présentateur RML dans une fenêtre de contrôle. Pour chacun des renderers internes Direct3D 11 et Direct3D 11 OIT, il attend 15 notifications d’images GPU, met la Dreamcast en pause, capture la surface D3D11, bascule sur WPF et capture une image à 640 × 480 pendant la pause. La capture D3D11 est à 966 × 724. Une fois ramenée à la taille WPF, 99,42 % des pixels RGB concordent en Direct3D 11 et 99,47 % en OIT. Le retour à Direct3D 11 suivi de la reprise donne six nouvelles notifications GPU par passage. Les quatre PNG et les journaux sont dans artifacts/dreamcast-arm7-ab/presenter-switch-captures. La fenêtre, le présentateur et la machine ont été fermés. Le banc temporaire a été retiré.

#### Essai OpenGL BGRA

Space Channel 5, Release, même savestate et 360 appels par passage. La lecture BGRA directe remplace temporairement la lecture RGB et la conversion SegaEmu. OpenGL donne 83,65 et 99,36 FPS en référence, contre 82,81 et 95,11 avec BGRA. OpenGL OIT donne 102,62 et 96,81 FPS en référence, contre 96,14 et 89,97 avec BGRA. Les huit captures ont le même PCM, 1 201 095 168 cycles et la même empreinte par backend sur 359 images. La variante BGRA a été retirée.

SegaEmu crée son contexte OpenGL dans DreamcastWindowsVideoSurface. La surface RML crée son contexte WGL et deux textures dès BuildWindowCore. Les deux fenêtres choisissent actuellement leur format de pixels séparément. Pour partager les textures, le nouveau contexte doit rejoindre le groupe WGL avant de créer ses ressources, avec le même format de pixels que le contexte source. La sélection du contexte et le maintien de la texture jusqu’à la consommation restent à valider.

#### Formats et remplacement de contexte WGL

Sur la RTX 4070 SUPER, les descripteurs actuels de SegaEmu et de RML sélectionnent respectivement les formats WGL 3 et 9. Un banc a imposé le format 9 des deux côtés et partagé la texture RGBA du producteur avec deux contextes consommateurs successifs. Les quatre pixels étaient identiques dans les deux lectures, y compris après destruction du premier consommateur. Cette propriété permet de reconstruire la surface RML tout en gardant le contexte producteur. Le banc a fermé ses contextes et fenêtres, puis a été supprimé. Journal dans artifacts/dreamcast-arm7-ab/wgl-share-probe.log.

SegaEmu demande désormais le même type de format WGL que la fenêtre OpenGL de RML : RGBA 32 bits, double tampon, sans imposer de profondeur ni de stencil au framebuffer de la fenêtre. Sur la reprise de Space Channel 5, OpenGL et OpenGL OIT produisent chacun 359 images, les mêmes empreintes par backend et 1 201 095 168 cycles SH-4, avec PCM identique à la référence. Les captures sont dans artifacts/dreamcast-arm7-ab/gl-matched-format-*. En dehors du banc WGL, la texture SegaEmu n’est pas encore consommée par le contexte RML.

SegaEmu transmet au consommateur synchrone le contexte WGL, le format de pixels, la texture et la fence. La lecture CPU est sautée si le consommateur accepte. Dans le banc Space Channel 5, OpenGL et OpenGL OIT proposent chacun 59 textures en 60 appels, au format WGL 9 et à 640 × 480. Le refus d’une image sur deux donne 30 captures CPU par passage. Le premier essai a montré que la cible de capture CPU était un renderbuffer. Le chemin partagé crée maintenant une cible texturée avant de transmettre son identifiant. Le banc vérifie la négociation, sans lire la texture dans un deuxième contexte. Il a été restauré. Journaux sous artifacts/dreamcast-arm7-ab/gl-share-route-*.

### Présentation OpenGL native dans une fenêtre RML

Space Channel 5, savestate commun, dynarec Release. Sur 32 appels, la surface OpenGL de RML a affiché les 31 textures proposées dans chacun des modes OpenGL et OpenGL OIT. Le banc a également demandé une capture CPU sur six de ces images par mode. Les 307 200 pixels RGB des six paires par mode sont identiques. La première copie échouait avant le réglage du filtre de minification de la texture de destination. Le filtre est maintenant configuré avant la copie. Captures et journaux dans artifacts/dreamcast-arm7-ab/host-gl-OpenGl et host-gl-OpenGlOit. Ce contrôle exerce la surface OpenGL de production dans une fenêtre WPF. Le passage par le présentateur complet, le basculement de surface et le débit restent à mesurer.

Le présentateur de production a également été vérifié avec la machine SegaEmu dans une fenêtre RML. Depuis le même état Space Channel 5, OpenGL et OpenGL OIT ont chacun présenté 12 images GPU avant la pause. Pour chaque mode, les pixels RGB de la dernière image source (640 × 480) et de l’image transférée vers WPF sont identiques. Après retour à OpenGL et reprise, six nouvelles images GPU ont été présentées par mode. Captures et journaux dans artifacts/dreamcast-arm7-ab/presenter-gl. Ce test contrôle le basculement et la reprise.

### Débit OpenGL avec la surface RML

Space Channel 5, même état initial, dynarec Release, rendu synchrone, 30 appels de chauffe puis 360 images mesurées. Chaque variante inclut le dessin et la présentation dans la même surface OpenGL de production. Le banc tourne sans limiteur de cadence et restaure le contexte SegaEmu après chaque présentation CPU. Aucun modèle Ollama chargé pendant le contrôle.

| Mode | CPU A1 / A2 | GPU B1 / B2 | Gain sur les moyennes |
| --- | ---: | ---: | ---: |
| OpenGL | 90,39 / 96,37 FPS | 98,74 / 102,32 FPS | +7,7 % |
| OpenGL OIT | 92,60 / 94,22 FPS | 100,15 / 93,89 FPS | +3,9 % |

Ordre A/B/B/A. Les huit passages donnent 360 images, 1 201 095 168 cycles et le même PCM. Chaque passage GPU a utilisé le partage pour les 389 images disponibles, chauffe comprise. Les PNG finaux et les journaux sont dans artifacts/dreamcast-arm7-ab/gl-throughput. Pour OpenGL OIT, les plages de débit se recouvrent.

### Capacités du partage Vulkan sous Windows

Sur la RTX 4070 SUPER, le pilote accepte l’import et l’export Win32 opaque des images RGBA8 et BGRA8 en tiling optimal avec les usages transfert source et destination, échantillonnage et cible couleur. Le sémaphore binaire Win32 opaque est également importable et exportable. Résultats de l’interrogation Vulkan dans artifacts/dreamcast-arm7-ab/vulkan-external/run.log.

PowerVR2 et Veldrid créent deux périphériques logiques. La surface peut envelopper un VkImage créé sur son propre périphérique via ResourceFactory.CreateTexture. Il faut donc importer la mémoire dans une image de destination sur le périphérique Veldrid, contrôler les UUID du périphérique physique et du pilote, et synchroniser le passage de propriété entre les deux files. Fermer les handles Win32 après import et conserver la lecture CPU en cas d’incompatibilité. Le contrôle des capacités ne valide aucun transfert d’image.

Sources primaires : [mémoire externe Win32](https://docs.vulkan.org/refpages/latest/refpages/source/VK_KHR_external_memory_win32.html) et [identité Vulkan](https://docs.vulkan.org/refpages/latest/refpages/source/VkPhysicalDeviceIDProperties.html).

### Transfert Vulkan entre deux périphériques

Un périphérique Vulkan a exporté une image RGBA8 et un sémaphore Win32. Le périphérique Vulkan de Veldrid a importé les deux handles, acquis l’image et effectué sa propre copie avec une commande Veldrid. La lecture de contrôle a retrouvé exactement les 1 024 pixels attendus pour deux images successives, rouge puis verte. Le producteur a réutilisé la même mémoire. Le banc attend la file Veldrid avant de rendre l’image au producteur. Cette attente sert au contrôle des pixels et ne mesure aucune performance. Journal dans artifacts/dreamcast-arm7-ab/vulkan-external/transfer.log.

### Repli de la présentation Vulkan dans SegaEmu

Space Channel 5, même état initial, dynarec Release. Sur 60 appels, Vulkan et Vulkan OIT ont chacun émis 57 offres valides, toutes refusées par le banc. Dans les deux modes, les 57 images CPU ont la même empreinte que leur référence sans consommateur. Les quatre passages ont le même PCM et 200 182 528 cycles SH-4. Le test couvre la réutilisation après refus et la fermeture. Journaux sous artifacts/dreamcast-arm7-ab/vulkan-external.

### Présentation Vulkan native dans la surface RML

Space Channel 5, même savestate, dynarec Release. Sur 25 appels par passage, Vulkan et Vulkan OIT ont chacun donné 22 images. La surface Veldrid de production a présenté 18 textures partagées et le banc a forcé quatre refus pour vérifier la capture CPU puis la reprise du partage. Pour chacun des deux modes, les 22 empreintes RGB par numéro d’appel sont identiques à celles du chemin CPU de référence. Deux PNG par passage et les empreintes sont conservés dans artifacts/dreamcast-arm7-ab/vulkan-external/surface-*. Les lectures de contrôle sont effectuées à la demande. Ce passage ne mesure pas les FPS et ne traverse pas le présentateur de session.

### Basculement Vulkan, WPF et retour dans RML

La machine SegaEmu et le présentateur de production ont repris le même savestate de Space Channel 5 en dynarec Release. Vulkan et Vulkan OIT ont chacun présenté 12 images GPU avant la pause. Pour chacun, les 307 200 pixels RGB de la dernière image source sont restés identiques dans WPF. Au retour à Vulkan, chaque mode a présenté six nouvelles images GPU. Captures et journaux dans artifacts/dreamcast-arm7-ab/vulkan-external/presenter-Vulkan et presenter-VulkanOit.

### Débit Vulkan avec la surface RML

Space Channel 5, même savestate, dynarec Release et rendu synchrone. La surface Veldrid de production présente les images dans les deux variantes. Mesures sans limiteur de cadence, 30 appels de chauffe et 360 images par passage, dans l’ordre CPU/GPU/GPU/CPU. La durée inclut la récupération finale de l’image dans la variante native. Aucun modèle Ollama chargé.

| Mode | CPU A1 / A2 | GPU B1 / B2 | Gain sur les moyennes |
| --- | ---: | ---: | ---: |
| Vulkan | 96,62 / 86,88 FPS | 96,06 / 103,99 FPS | +9,0 % |
| Vulkan OIT | 92,76 / 93,99 FPS | 105,37 / 107,54 FPS | +14,0 % |

Les huit passages ont produit 360 images mesurées, le même PCM et 1 201 095 168 cycles SH-4. Les quatre PNG finaux sont identiques pour chaque mode. Le partage a réussi pour les 387 images disponibles par passage natif, sans repli. La dispersion se recouvre légèrement en Vulkan standard. Captures et journaux dans artifacts/dreamcast-arm7-ab/vulkan-external/throughput-*.

### Recréation de l’allocation Vulkan

Vulkan et Vulkan OIT ont chacun démarré deux cœurs SegaEmu successifs dans la même surface RML, depuis le même état Space Channel 5 en Release. Les deux cœurs ont présenté chacun 22 images GPU en 25 appels. Les identifiants d’allocation ont changé et la dernière image est identique avant et après redémarrage pour chaque mode. Windows n’a pas réutilisé les handles de mémoire pendant ces essais. Captures et journaux dans artifacts/dreamcast-arm7-ab/vulkan-external/restart-Vulkan et restart-VulkanOit.

L’acquisition, la copie GPU et la restitution Vulkan passent désormais dans une seule soumission. Sur Space Channel 5 en Release, Vulkan et Vulkan OIT ont chacun présenté 21 images GPU en 24 appels. L’empreinte RGB finale de chaque mode égale sa référence CPU. Captures dans artifacts/dreamcast-arm7-ab/vulkan-external/atomic-Vulkan et atomic-VulkanOit. Les FPS ont été relevés avant ce changement.

### Débit Vulkan après regroupement des commandes

Même protocole Space Channel 5 que le relevé Vulkan précédent, dynarec Release, surface Veldrid, sans limiteur et sans modèle Ollama chargé. La référence CPU et le partage GPU sont rejoués dans la même version, dans l’ordre CPU/GPU/GPU/CPU.

| Mode | CPU A1 / A2 | GPU B1 / B2 | Gain sur les moyennes |
| --- | ---: | ---: | ---: |
| Vulkan | 92,15 / 91,74 FPS | 103,47 / 100,01 FPS | +10,7 % |
| Vulkan OIT | 92,39 / 89,22 FPS | 102,20 / 100,65 FPS | +11,7 % |

Les huit passages ont présenté 360 images mesurées, le même PCM et 1 201 095 168 cycles SH-4. Chaque passage GPU a utilisé le partage pour les 387 images disponibles. La capture finale concorde dans chacun des deux modes. Captures dans artifacts/dreamcast-arm7-ab/vulkan-external/grouped-*. Ces chiffres comparent les deux chemins de présentation dans la version actuelle. Ils ne mesurent pas isolément le coût des anciennes soumissions.

### Débit Direct3D 11 dans la surface RML

Space Channel 5, même savestate, dynarec Release, 30 appels de chauffe puis 360 images mesurées sans limiteur dans la surface Veldrid. Ordre CPU/GPU/GPU/CPU.

| Mode | CPU A1 / A2 | GPU B1 / B2 | Écart des moyennes |
| --- | ---: | ---: | ---: |
| Direct3D 11 | 109,21 / 117,74 FPS | 108,50 / 118,69 FPS | +0,1 % |
| Direct3D 11 OIT | 94,27 / 99,03 FPS | 118,37 / 108,95 FPS | +17,6 % |

Les huit passages ont produit le même PCM et 1 201 095 168 cycles SH-4. Le PNG final concorde dans chacun des deux modes. Les passages natifs ont présenté les 389 images disponibles sur le GPU. Captures et journaux dans artifacts/dreamcast-arm7-ab/d3d11-throughput.

### Comparaison Vulkan avec la version fd19ea87c

Space Channel 5, même savestate, dynarec Release, rendu synchrone, même chemin CPU dans la surface Veldrid de RML. 30 appels de chauffe puis 360 images, ordre référence/actuel/actuel/référence. La référence est compilée depuis les sources du commit fd19ea87c avec le même SDK.

| Mode | Référence, FPS A1 / A2 | Actuel, FPS B1 / B2 | RunFrame moyen référence / actuel | Surface moyenne référence / actuel |
| --- | ---: | ---: | ---: | ---: |
| Vulkan | 96,33 / 88,65 | 95,15 / 87,86 | 10,384 / 10,511 ms | 0,440 / 0,427 ms |
| Vulkan OIT | 92,12 / 94,99 | 93,99 / 95,25 | 10,272 / 10,145 ms | 0,411 / 0,416 ms |

Les moyennes de débit varient de −1,1 % en Vulkan et +1,1 % en Vulkan OIT. Les passages se recouvrent pour les deux modes. Sur ce protocole, plus de 95 % du temps est dans RunFrame, qui inclut la capture et ses attentes GPU. Les huit passages ont les mêmes cycles et PCM, et le PNG final concorde dans chacun des deux modes. Captures et journaux dans artifacts/dreamcast-arm7-ab/vulkan-performance.

### Temps par phase de présentation Vulkan

Space Channel 5, même savestate, dynarec Release. 30 appels de chauffe, puis un passage de 360 images par combinaison. Temps moyen par image, en ms, au chronomètre CPU. L’exécution inclut le SH‑4, l’audio et le travail PowerVR2 effectué avant la publication. La colonne publication inclut les éventuelles attentes du producteur, hors appel à la surface. Les colonnes ne mesurent pas le temps propre du GPU.

| Mode | Rendu | Sortie | Exécution | Publication | Surface RML |
| --- | --- | --- | ---: | ---: | ---: |
| Vulkan | Synchrone | CPU | 8,616 | 1,312 | 0,420 |
| Vulkan | Synchrone | GPU | 9,482 | 0,178 | 0,387 |
| Vulkan | Multithread | CPU | 8,562 | 1,286 | 0,422 |
| Vulkan | Multithread | GPU | 8,300 | 0,138 | 0,335 |
| Vulkan OIT | Synchrone | CPU | 9,187 | 1,236 | 0,404 |
| Vulkan OIT | Synchrone | GPU | 8,904 | 0,135 | 0,314 |
| Vulkan OIT | Multithread | CPU | 8,582 | 1,257 | 0,423 |
| Vulkan OIT | Multithread | GPU | 8,278 | 0,162 | 0,354 |

La publication avec partage GPU prend entre 0,135 et 0,178 ms sur ces passages. La phase avant publication reste entre 8,278 et 9,482 ms. PCM, cycles SH‑4 et captures finales concordent dans chaque backend, y compris entre rendu synchrone et multithread. Les traces et PNG sont dans artifacts/dreamcast-arm7-ab/vulkan-performance/profile-*.

### Piles par thread avant publication Vulkan

Space Channel 5, dynarec Release, Vulkan, sortie CPU, sans surface RML, même savestate et 900 appels. EventPipe échantillonne les piles .NET. Les deux passages produisent 897 images avec la même empreinte, le même PCM et 3 002 737 472 cycles SH-4. Débit sous trace de 103,91 FPS en synchrone et 120,48 FPS en multithread.

En synchrone, les 8,60 s inclusives de RunFrame contiennent 7,43 s sous Sh4X64Recompiler et 1,04 s dans ReadLastFrame. AicaUpdate apparaît sur 0,64 s et PvrVulkanRenderer sur 0,38 s. En multithread, le thread appelant présente 7,45 s inclusives sous RunFrame, dont 1,05 s dans ReadLastFrame et 3,91 s dans ExecuteUntilProducerStops. Sur le principal thread producteur distinct, 6,20 s apparaissent sous Sh4X64Recompiler et 0,61 s sous AicaUpdate. Ces temps se chevauchent entre composants et entre threads. Les piles ne donnent ni le temps propre du code machine généré ni le temps propre du GPU. Traces Speedscope dans artifacts/dreamcast-arm7-ab/vulkan-thread-profile.

### Premier comparatif avec Flycast natif libretro

Space Channel 5, même savestate, builds Release, OpenGL et rendu synchrone, hors surface RML. Flycast utilise la DLL d’origine conservée sous artifacts/dreamcast-arm7-ab/flycast-original.dll. Avec 360 appels mesurés de chaque côté, Flycast fournit 529 700 échantillons stéréo, contre 264 704 pour SegaEmu. Les FPS bruts portent donc sur des durées émulées différentes.

Le banc a ensuite pris 180 appels Flycast après 15 appels de chauffe et 360 appels SegaEmu après 30 appels de chauffe, en ordre alterné. Flycast fournit 264 850 échantillons en 2,75 / 2,70 s et SegaEmu 264 704 en 3,15 / 3,12 s. À durée audio quasiment égale, le débit d’émulation Flycast est environ 15 % supérieur sur ce test. Les deux moteurs publient du 640 × 480. Les empreintes PCM et les captures finales diffèrent entre moteurs. Le test ne relève pas les cycles Flycast et ne permet pas d’attribuer l’écart au dynarec seul. Captures et journaux sous artifacts/dreamcast-arm7-ab/native-comparison.

### Comparaison Flycast / SegaEmu à budget SH-4 égal

Space Channel 5, OpenGL synchrone, Release, hors interface RML. Une DLL Flycast de mesure exporte seulement le compteur de cycles SH-4. Chargement du même état à 42 840 062 272 cycles. Après la chauffe, le début Flycast précède celui de SegaEmu de 1 683 136 cycles (8,42 ms émulées). Les deux moteurs exécutent ensuite exactement 1 201 095 168 cycles, en 180 appels Flycast et 360 appels SegaEmu.

Flycast exécute ce budget en 2,822 et 2,685 s, SegaEmu en 2,940 et 3,101 s, soit un débit de cycles supérieur de 9,7 % en moyenne côté Flycast sur ces passages. Les résultats se répètent par moteur. Les PCM et images finales diffèrent entre moteurs. La chauffe définit des bornes absolues décalées, et l’hôte libretro récupère les images différemment. Cette mesure ne permet donc pas d’attribuer l’écart au code x64 seul. Captures et journaux sous artifacts/dreamcast-arm7-ab/native-comparison/cycles-*.

### Accès relatifs aux registres SHIL non alloués

Space Channel 5, même savestate, Vulkan multithread, dynarec Release. Sur 897 images, la référence donne 113,04 et 124,14 FPS, le candidat R15 donne 114,34 et 120,38 FPS. Les empreintes vidéo et PCM et les 3 002 737 472 cycles SH-4 concordent. Le candidat ne montre pas de gain moyen et le fichier a été rétabli. Captures et journaux sous artifacts/dreamcast-arm7-ab/context-addressing.

### Thread producteur persistant pour les budgets VBlank

Space Channel 5, même savestate, Vulkan multithread, dynarec Release. Un thread producteur persistant remplace la tâche .NET créée à chaque trame, avec la même frontière VBlank. En ordre A/B/B/A, la référence donne 109,79 et 123,93 FPS, le candidat 112,25 et 123,08 FPS. Les quatre passages produisent les mêmes 897 images, le même PCM et 3 002 737 472 cycles SH-4, puis se ferment normalement. L’écart de moyenne est inférieur à 1 % et les plages se recouvrent. Le candidat a été retiré. Captures et journaux sous artifacts/dreamcast-arm7-ab/vblank-worker.

### Attentes SH-4 et PowerVR2 dans le profil Vulkan

Dans la trace multithread Space Channel 5 sur 900 appels, le thread appelant passe 3,05 s sous Dequeue, dont 2,86 s dans ResetEvent.Wait. Sur le principal thread producteur, le chemin EndRender/ResetEvent.Wait ne représente que 35 ms échantillonnées. Le thread appelant attend donc surtout des messages pendant que le SH-4 continue, avec peu d’attente inverse détectée à EndRender. Sur le thread appelant, WaitForFences et QueuePresent représentent respectivement 86 et 37 ms inclusives, contre 99 et 52 ms en synchrone. Les estimations viennent des piles EventPipe et ne couvrent pas les attentes noyau invisibles aux piles managées. Le test du thread producteur persistant séparé a montré un écart inférieur à 1 %.

### Chaînage indirect nullDC et dépendances matérielles

Dans nullDC rec_v1, RewriteBasicBlockGuess_TTG relie le premier PC cible d’une branche indirecte et enregistre le prédécesseur pour pouvoir retirer le lien à l’invalidation. Un changement de cible fait repasser la sortie vers le dispatch rapide via RewriteBasicBlockGuess_FLUT. Dans SegaEmu x64, les sauts, appels et retours dynamiques écrivent le PC puis reviennent au dispatch natif FPCB. Le chaînage existant des sauts et appels statiques contrôle déjà le budget de cycles et l’état MMU. Toute variante pour les sorties dynamiques doit préserver ces contrôles, le contrôle du PC au point d’entrée et les règles d’invalidation. La fréquence des branches indirectes et la stabilité de leurs cibles restent à mesurer.

AICA exécute ARM7 à une échéance du scheduler SH-4, et la progression audio met à jour les timers et les interruptions des deux CPU. Déplacer en parallèle l’ensemble de la tranche AICA changerait l’ordre observable des accès aux registres et à la RAM audio. Le rendu PowerVR2 peut déjà avancer en parallèle après la mise en file d’un contexte TA. Le profil de Space Channel 5 situe l’essentiel de l’attente sur le consommateur de cette file, pendant que le SH-4 produit ses commandes.

### AMD uProf sur Space Channel 5

Dynarec SH-4 et ARM7 sélectionnés, Release, Vulkan multithread, même savestate. Les 900 appels donnent 897 images, 3 002 737 472 cycles et les mêmes empreintes vidéo BBE986FC et PCM F7748199 que la référence. Le débit sous profilage est de 83,94 FPS. PID 45552, plage x64 du cache [0x7FFD48600000, 0x7FFD49100000).

AMD uProf 6.0 refuse le profil CPI avec WSL2 activé et autorise le profil temporel à 1 ms. Sur 7,664 s CPU échantillonnées pour le processus, les symboles visibles incluent FTRV (102 ms), NativeUpdateStatusRegister (78 ms), ExecuteInstruction ARM7 (59 ms), NativeUpdateSystemInterrupts (50 ms), Channel.Step AICA (48 ms) et WriteStoreQueueMappedNative (45 ms). Le rapport inclut le démarrage, le JIT et les sorties du banc. Il ne donne ni total fiable pour le cache x64 anonyme ni attribution des coûts inclusifs de PowerVR2. Rapport brut dans artifacts/dreamcast-arm7-ab/native-comparison/uprof/AMDuProf-dotnet-TBP_Nov-30-2026_21-10-39/report.csv.
La base DuckDB `cpu.db` de cette capture contient 7 656 lignes pour le PID 45552, totalisant 7 664 échantillons pondérés. Toutes les lignes sont associées à un module, leurs adresses sont exprimées en RVA, et aucune entrée `JITInstance` n'enregistre une adresse de chargement dans la plage SH-4. Le jeu de données traduit ne permet donc pas de déduire le temps du dynarec à partir de cette plage. L’absence de lignes attribuées au cache ne mesure pas un coût CPU nul.
Le profil temporel Windows complémentaire n’a produit aucune trace. `xperf` a refusé les indicateurs du logger noyau (0x3ec) et `wpr -start CPU -filemode` n’a pas pu activer la stratégie de profilage système (0xc5585011). WPR confirme qu’aucune session ne tourne. Ces résultats ne permettent pas d’attribuer les adresses du cache x64.
Le fichier brut `.prd` de la même capture conserve les adresses absolues. Dans ce fichier, 14 075 enregistrements alignés sur 16 octets portent le marqueur `0x00300045` et sont précédés du PID 45552. Parmi eux, 3 679 (26,1 %) tombent dans la plage exécutable SH-4. Tous les mots de 64 bits trouvés dans cette plage correspondent à ce même format d’enregistrement. La première page concentre 1 741 échantillons, soit 47,3 % de ceux du cache. C’est une mesure temporelle sur la capture entière, démarrage inclus. La première page peut contenir plusieurs chemins natifs, et son poids ne constitue pas un coût isolé du dispatch. Le dénominateur brut inclut les enregistrements que la traduction uProf ne restitue pas.
Un second passage du même banc, hors profileur, exporte la première page exécutable après le dernier appel. Il atteint 118,39 FPS et reproduit les cycles, le PCM et les images de la capture. Le désassemblage de cette page situe la boucle principale entre les offsets 0x000 et 0x1cb. En reportant les offsets relatifs du premier profil, la boucle reçoit 686 relevés (4,9 % du processus), dont 384 au `call rax` de dispatch. Les routines à partir de 0x22e reçoivent 1 055 relevés sur cette page (7,5 % du processus). Les retours des chemins directs de lecture 8 bits, lecture 32 bits et écriture 32 bits en concentrent 120, 240 et 114 respectivement. Ces relevés sont des adresses échantillonnées, sans ventilation des latences entre le retour et les instructions adjacentes. Désassemblage sous artifacts/dreamcast-arm7-ab/native-comparison/uprof/code-page/sh4-code-page.asm.

### Sorties indirectes vers la FPCB native

Space Channel 5 depuis le même savestate, dynarec Release, Vulkan multithread, 900 appels. Le candidat conserve le retour natif du dispatch initial et rejoint la cible FPCB par un saut, après les contrôles du budget et de la MMU. En ordre A/B/B/A, les références donnent 120,47 et 123,74 FPS, les candidats 113,16 et 124,70 FPS. Moyennes de 122,11 et 118,93 FPS, soit -2,6 %. Les quatre passages produisent les mêmes 897 images, le même PCM et 3 002 737 472 cycles SH-4. Le candidat a été retiré. Relevés sous artifacts/dreamcast-arm7-ab/indirect-dispatch.

### FTRV en AVX

Space Channel 5, même savestate, dynarec Release, Vulkan multithread. Le candidat calcule les quatre composantes en parallèle, avec les mêmes produits et additions en double précision dans le même ordre, la conversion simple précision et FixNaN. Les quatre passages produisent les mêmes 897 images, le même PCM et 3 002 737 472 cycles. En ordre A/B/B/A, les références donnent 123,77 et 128,11 FPS, les candidats 112,48 et 126,64 FPS. Les plages se recouvrent et la moyenne du candidat est inférieure de 5,1 %. Le candidat a été retiré. Relevés sous artifacts/dreamcast-arm7-ab/ftrv-avx.

### Indexation FPCB depuis R15

Space Channel 5, même savestate, dynarec Release, Vulkan multithread. Le candidat charge la même entrée FPCB avec un déplacement depuis R15, sans charger l’adresse de base dans RDX. En ordre A/B/B/A, les références donnent 125,39 et 127,47 FPS, les candidats 114,19 et 124,26 FPS. Les images, le PCM et les 3 002 737 472 cycles concordent. La moyenne baisse de 5,7 %. Le candidat a été retiré. Relevés sous artifacts/dreamcast-arm7-ab/fpcb-relative.

### AMD uProf avec sorties de diagnostic allégées

Même scène et même budget de 900 appels. Le banc écrit le PCM complet et une image finale, sans hacher chaque trame ni journaliser chaque bloc PCM sur la console. Il produit 897 images et 3 002 737 472 cycles. Les empreintes PCM F7748199 et de la dernière image 2A939398 concordent avec le passage détaillé. Débit sous uProf de 88,64 FPS. Dans le fichier brut, 3 463 des 12 361 relevés du PID 33280 tombent dans le cache SH-4 (28,0 %), dont 627 dans la boucle principale (5,1 % du processus) et 939 dans la zone des routines qui suivent sur la première page (7,6 %). Le démarrage reste compris dans la collecte. Capture et relevé sous artifacts/dreamcast-arm7-ab/native-comparison/uprof/steady.

### Accès RAM x64 sous Windows

Space Channel 5, même savestate, dynarec Release, Vulkan multithread. Le candidat calcule une seule fois l’offset RAM et place le repli après le retour du chemin direct. Les quatre passages produisent les mêmes 897 images, le même PCM et 3 002 737 472 cycles. En ordre A/B/B/A, les références donnent 123,04 et 128,80 FPS, les candidats 118,91 et 129,46 FPS. Les plages se recouvrent, avec -1,4 % en moyenne pour le candidat. Le candidat a été retiré. Relevés sous artifacts/dreamcast-arm7-ab/ram-fastpath.
La base traduite du profil allégé totalise 6 347 échantillons pondérés pour le PID 33280. Le regroupement des fonctions par symbole attribue 458 au SH-4, 161 à l’AICA, 130 à l’ARM7 et 81 au PowerVR2. Le pilote graphique et le chargeur Vulkan en reçoivent 328. Le JIT et le runtime .NET en reçoivent respectivement 2 048 et 2 098 sur la capture entière. Ces coûts sont exclusifs et ne permettent pas d’attribuer les échantillons .NET à leurs appelants. Le cache SH-4 est chiffré séparément à partir du fichier brut. Tableau dans artifacts/dreamcast-arm7-ab/native-comparison/uprof/steady/components.tsv.

### Replis ARM7 dans le profil uProf

Le banc sélectionne le dynarec ARM7 par `segaemu_dreamcast_arm7`, transmis à `AicaMachine.ConfigureArm7`. Dans cette configuration, `EmitFallback` appelle `InterpretEntry`, qui atteint `ExecuteInstruction` avec l’opcode déjà lu. Les huit sites de repli du décodeur C# ont leurs correspondants dans `arm7_rec.cpp` de Flycast, dont MUL/MLA/SWP, les écritures conditionnelles ou avec mise à jour des drapeaux dans PC, et certains accès mémoire à base ou offset PC. Les 86 ms échantillonnées dans `ExecuteInstruction` montrent le coût propre du décodeur pour la capture. Sans piles ni ventilation par opcode, elles ne permettent pas de choisir un repli à recompiler en priorité.
Sur 900 appels, le compteur temporaire à l’entrée du repli ARM7 dénombre 434 263 exécutions, réparties sur 26 opcodes. Parmi celles-ci, 382 571 (88,1 %) appartiennent à MUL ou MLA. Un seul MLA, E0252190, représente 321 974 appels (74,1 %). Le passage reproduit les cycles, le PCM et la dernière image. Le compteur a été retiré du module et le résultat n’est pas utilisé comme mesure FPS. Histogramme sous artifacts/dreamcast-arm7-ab/arm7-fallback/fallback.csv.

### Recompilation x64 des MUL et MLA ARM7

Space Channel 5, même savestate, dynarec SH-4 et ARM7 en Release, Vulkan multithread. Le candidat élimine l’appel au décodeur pour les variantes inconditionnelles sans drapeaux et hors PC. Il reproduit les cycles de base et le coût dépendant du multiplicateur. En ordre A/B/B/A, les références donnent 125,71 et 124,91 FPS, les candidats 118,41 et 130,48 FPS. Les images, le PCM et les 3 002 737 472 cycles SH-4 concordent. Les moyennes diffèrent de -0,7 % et les plages ne démontrent aucun gain. Le candidat a été retiré. Relevés sous artifacts/dreamcast-arm7-ab/arm7-multiply.

### Synchronisation du partage Vulkan natif

Dans le chemin GPU de RML, `TryPresentSharedFrame` attend la fence du slot producteur avant de réutiliser son pool. Il soumet le dessin vers l’image partagée, puis attend au GPU le signal Released de l’importateur lors de la réutilisation suivante. `VulkanSharedVideoFrame.CopyTo` attend de son côté la fence de son pool avant de soumettre la copie GPU vers la texture RML. La copie et la présentation sont ordonnées sur la même file graphique du consommateur. La réutilisation repose sur un seul slot de chaque côté.

Sur 360 appels Vulkan multithread dans RML, les relevés existants donnent 0,138 ms de publication hors surface et 0,335 ms dans la surface, contre 1,286 et 0,422 ms avec lecture CPU. Les cycles (1 201 095 168) et le PCM concordent. Les 0,473 ms CPU exposées après exécution avec partage ne suffisent pas à expliquer les 3,77 ms par image qui séparent ce passage du budget de 5 ms. Cette mesure ne quantifie pas le temps GPU du transfert ni son éventuel effet en amont. Pour évaluer un deuxième slot, il faut mesurer ces dépendances avec le partage activé, car la trace d’attentes précédente utilisait la sortie CPU.

### Cadence actuelle en DebugOptimized et Release

Space Channel 5, même savestate, dynarec SH-4 et ARM7, multithread, récupération vidéo CPU via SegaEmu hors fenêtre RML. Une passe de 900 appels par combinaison.

| Backend | DebugOptimized | Release |
| --- | ---: | ---: |
| Vulkan | 114,23 FPS | 118,21 FPS |
| Direct3D 11 | 124,55 FPS | 139,86 FPS |

Les quatre passages exécutent 3 002 737 472 cycles et produisent le même PCM. L’empreinte de la dernière image et le nombre d’images publiées concordent entre configurations pour chaque backend (897 en Vulkan, 899 en Direct3D 11). Relevés et captures finales sous artifacts/dreamcast-arm7-ab/configuration-throughput.

### Trace comparative Direct3D 11 et Vulkan

Sur le même état Space Channel 5, en Release avec les dynarecs et le multithread, EventPipe donne 123,07 FPS pour Vulkan et 127,84 FPS pour Direct3D 11 sur les 900 appels. Les cycles et le PCM concordent. Les deux images supplémentaires Direct3D 11 proviennent des deux premiers appels qui publient une image avant Vulkan après le chargement. Une fois Vulkan démarré, les deux backends publient une image à chaque appel.

La pile du thread appelant contient Capture sur 1 057,6 ms en Vulkan et 730,7 ms en Direct3D 11, soit environ 0,36 ms d’écart par appel. La pile du producteur contient le dynarec SH-4 sur 6 099 et 6 216 ms respectivement. Vulkan ne montre donc pas un temps SH-4 supérieur dans cette paire. Les temps sont inclusifs sur chacun des threads et ne s’additionnent pas. Ces profils concernent la sortie CPU hors RML. Traces et captures sous artifacts/dreamcast-arm7-ab/backend-traces.

### Tri des triangles translucides en place

Space Channel 5 depuis le même savestate, Direct3D 11 multithread et dynarecs Release. Le candidat remplace le tri LINQ par un tri en place pour les profondeurs sans NaN, avec un numéro d’ordre préservant les égalités. En ordre A/B/B/A, les références donnent 133,76 et 133,25 FPS, les candidats 125,01 et 136,74 FPS. Les images, le PCM et les 3 002 737 472 cycles concordent. Les plages se recouvrent, avec -2,0 % en moyenne pour le candidat. Le candidat a été retiré. Relevés sous artifacts/dreamcast-arm7-ab/triangle-sort.

### Recalcul de l’ordonnanceur après les callbacks

Space Channel 5, même savestate, Direct3D 11 multithread et dynarecs Release. Le candidat applique chaque reprogrammation à son emplacement immédiatement, puis recalcule la prochaine échéance après le balayage des callbacks. En ordre A/B/B/A, les références donnent 128,80 et 136,53 FPS, les candidats 123,05 et 124,13 FPS. Les images, le PCM et les 3 002 737 472 cycles concordent. La moyenne baisse de 6,8 %. Le candidat a été retiré. Relevés sous artifacts/dreamcast-arm7-ab/scheduler-batch.

### Contrôle A/A du banc de cadence

Deux copies de la même compilation ont été vérifiées par SHA-256 pour tous les fichiers. En ordre A/B/B/A, depuis le même savestate de Space Channel 5, Direct3D 11 multithread et dynarecs Release, elles donnent 125,03 / 134,86 / 136,04 / 128,65 FPS. Les images, le PCM et les cycles concordent. Les moyennes diffèrent de 6,8 % avec un binaire identique. Ce contrôle confirme que quatre passages suffisent à éliminer un gros gain, mais ne permettent pas d’attribuer un écart de quelques pourcents à un changement de code dans ces conditions. Ce passage ne reproduit pas de baisse propre au premier passage de B. Manifestes, captures et relevés sous artifacts/dreamcast-arm7-ab/ab-control.

### Taxi 2 sur le worktree actuel

Direct3D 11 synchrone, BIOS réel, dynarecs SH-4 et ARM7, 90 appels de chauffe puis 720 images mesurées. Un passage par configuration donne 159,06 FPS en DebugOptimized et 155,51 FPS en Release. Les deux passages exécutent 2 703 471 232 cycles, produisent le même PCM (8B9B814D) et la même dernière image (58354270). La meilleure mesure historique sur cette fenêtre dépassait 180 FPS. La mesure actuelle est plus basse, mais il manque un contrôle de l’ancienne compilation pendant la même session pour attribuer cette baisse à une régression. L’ordre observé entre configurations reste dans la dispersion constatée avec une compilation identique. Relevés et captures finales sous artifacts/dreamcast-arm7-ab/taxi-current.

### Taxi 2, référence fd19ea87c et worktree dans la même session

Le premier commit qui contient les relevés historiques supérieurs à 180 FPS est fd19ea87c. Il a été recompilé et exécuté avec le même banc que le worktree actuel. En ordre A/B/B/A, Release, Direct3D 11 synchrone et dynarecs SH-4 et ARM7, la référence donne 155,72 et 173,35 FPS, le worktree 155,64 et 176,88 FPS. Les plages se recouvrent, avec +1,0 % en moyenne côté worktree. Les quatre passages produisent les mêmes 720 images publiées, les mêmes cycles, le même PCM et la même dernière image. La baisse par rapport au relevé historique supérieur à 180 FPS ne se reproduit pas en comparant ces deux compilations dans la même session. Le commit fd19ea87c contient ces anciens résultats mais leur présence ne certifie pas qu’il était exactement le binaire essayé à l’époque. Relevés sous artifacts/dreamcast-arm7-ab/taxi-history.

### Allocations pendant la publication CPU

Space Channel 5, même reprise, dynarecs Release, multithread et 900 appels. Le banc relève les allocations globales .NET et les collections GC, après chargement du savestate et avant export du cache x64.

| Backend | Octets alloués | Collections gen. 2 | Octets de pixels publiés à 640 × 480 |
| --- | ---: | ---: | ---: |
| Direct3D 11 | 1 326 715 576 | 19 | 1 104 691 200 |
| OpenGL | 1 327 688 728 | 18 | 1 104 691 200 |
| Vulkan | 1 399 436 000 | 21 | 1 102 233 600 |

Les tableaux de pixels publiés représentent environ 79 à 83 % du volume total alloué. La mesure inclut l’émulation et les sorties du banc. Elle n’attribue pas la durée des pauses GC à la capture. Toute réutilisation doit respecter la durée de vie de VideoFrame chez les consommateurs RML. Cycles et PCM identiques pour les trois passages. Relevés sous artifacts/dreamcast-arm7-ab/video-allocations.

### Durée des pauses GC pendant la publication CPU

Space Channel 5, même savestate, 900 appels, Release multithread et dynarecs. Les pauses .NET cumulées valent 47,59 ms en Direct3D 11 et 52,67 ms en Vulkan, soit 0,053 et 0,059 ms par appel. Les volumes alloués restent proches de 1,33 et 1,40 Go. Les cycles, le PCM et la dernière image de chaque backend concordent avec les contrôles antérieurs. Cette mesure couvre les pauses du processus, sans mesurer le temps GC en arrière-plan ni isoler les allocations de chaque appelant. La suppression des pauses observées, prise seule, reste loin des plusieurs millisecondes par image nécessaires à la cible de 200 FPS. Relevés sous artifacts/dreamcast-arm7-ab/video-gc-pauses.

### Lecture directe de la texture finale Direct3D 11

Space Channel 5, même savestate, dynarecs Release, multithread et sortie CPU. Le candidat évite le redessin lorsque les dimensions de la texture et de la sortie concordent, sans rotation. Moyennes A/B/B/A : 124,56 à 128,86 FPS en Direct3D 11 (+3,5 %) et 121,88 à 122,31 FPS en OIT (+0,4 %). Pour chaque backend, les quatre passages donnent les mêmes 899 images, le même PCM et 3 002 737 472 cycles. Les écarts restent sous la dispersion du contrôle à binaire identique. Le candidat a été retiré. Relevés sous artifacts/dreamcast-arm7-ab/dx11-direct-readback.

### Compilation .NET par paliers

Même binaire, Space Channel 5 sur 900 appels, dynarecs Release, multithread et sortie CPU. DOTNET_TieredCompilation=0 est limité au processus du banc. En Direct3D 11 (A/B/B/A), le défaut donne 133,28 et 128,67 FPS, contre 139,30 et 141,81 FPS sans paliers (+7,3 % en moyenne). En Vulkan (B/A/A/B), le défaut donne 127,10 et 124,61 FPS, contre 127,21 et 129,13 FPS sans paliers (+1,8 %). Pour chaque backend, les empreintes des images et du PCM et les 3 002 737 472 cycles concordent. Les gains diffèrent selon le backend et sont proches de la dispersion du contrôle à binaire identique. Ce test inclut la montée en régime du code .NET après chargement du savestate. Aucune modification du réglage de RML. Relevés sous artifacts/dreamcast-arm7-ab/jit-tiering.

### Compilation .NET par paliers après chauffe

Space Channel 5, Direct3D 11 multithread et dynarecs Release. Le banc charge le même savestate, exécute 900 appels de chauffe puis mesure les 900 suivants. En ordre B/A/A/B, la configuration par défaut donne 223,50 et 236,09 FPS, contre 187,11 et 210,91 FPS sans paliers. Moyennes 229,80 et 199,01 FPS. Les quatre passages publient 900 images dans la fenêtre mesurée, terminent aux mêmes cycles et reproduisent le PCM et la dernière image. La désactivation n’est pas retenue. La fenêtre tardive diffère de la fenêtre initiale et le test utilise la sortie CPU hors RML. Relevés sous artifacts/dreamcast-arm7-ab/jit-tiering-warm.
En DebugOptimized avec les mêmes paramètres et la même fenêtre tardive, les deux répétitions atteignent 224,89 et 227,57 FPS (226,23 FPS en moyenne). Les 900 images publiées dans la fenêtre mesurée, le PCM intégral, les cycles et l’empreinte de la dernière image concordent avec les deux passages Release par défaut. Cette fenêtre dépasse 200 FPS dans les deux configurations, mais le gain Release face à DebugOptimized se limite à 1,6 %. La première fenêtre et la présentation RML restent à distinguer de ce résultat. Relevés sous artifacts/dreamcast-arm7-ab/debug-optimized-warm.

### Reprise directe au début de la fenêtre tardive

Space Channel 5, Direct3D 11 multithread et dynarecs Release. Le banc enregistre l’état avant l’appel 13 741. La continuation dans le même processus donne 189,77 FPS sur les 900 appels suivants. Deux reprises directes de cet état dans des processus neufs donnent 161,52 et 160,90 FPS. Les cycles de cette fenêtre et la dernière image concordent. Les reprises publient une image de moins. À position brute égale, le PCM diffère. Après retrait des 109 premières trames stéréo de la portion continue, les 661 907 trames stéréo communes correspondent bit pour bit. Le chargement déclenche AicaAudioOutput.Reset et écarte le bloc hôte partiellement rempli, ce qui explique le décalage de 436 octets (2,47 ms à 44,1 kHz). Le débit observé après reprise est inférieur sur cette fenêtre, avec une collection neuve de blocs compilés et une image initiale manquante. Le PCM de la continuation complète reste identique au passage précédent sans sauvegarde. L’état, les captures et les journaux sont conservés sous artifacts/dreamcast-arm7-ab/late-scene-cold.

### Phases après reprise directe de la fenêtre tardive

Direct3D 11 multithread et dynarecs Release, 900 appels. Sur les deux premières tranches de 150 appels, le temps avant capture après reprise atteint 11,70 puis 6,69 ms par appel, contre 3,74 puis 3,70 ms en lecture continue. Sur les 600 appels suivants, les valeurs avant capture sont comprises entre 3,56 et 3,99 ms après reprise, et entre 3,72 et 3,82 ms en lecture continue. La capture elle-même est plus rapide après reprise dans ce passage (0,67 à 0,78 ms contre 1,31 à 1,38 ms). Le surcoût transitoire se trouve en amont de la capture. Ce chronomètre n’attribue pas le surcoût à la seule recompilation des blocs. Les cycles de la fenêtre, l’image finale et le PCM aligné sur 109 trames concordent. Relevés sous artifacts/dreamcast-arm7-ab/late-scene-phases.

### Piles des 300 premiers appels après reprise

La trace EventPipe du redémarrage au même savestate donne 101,33 FPS. Sur le thread producteur principal, 2 745,0 ms sont échantillonnées sous le dynarec SH-4, dont 180,7 ms sous l’émetteur de blocs x64, 325,0 ms sous AicaUpdate et 15,0 ms sous la compilation ARM7. Sur le thread appelant, 2 951,4 ms sont sous RunFrame, dont 2 767,0 ms sous l’attente du producteur et 175,3 ms sous la capture vidéo. Les durées sont inclusives et se recouvrent. La seule émission des blocs SH-4 ne représente qu’une fraction du surcoût transitoire mesuré auparavant. La trace managée ne sépare pas le temps du code émis et le coût complet du JIT .NET concurrent. Traces sous artifacts/dreamcast-arm7-ab/late-scene-startup-trace.

### Effet des paliers .NET sur la reprise directe

Même binaire, même sauvegarde tardive, Direct3D 11 multithread et dynarecs Release. En A/B/B/A, les références donnent 152,49 et 159,86 FPS, les passages sans paliers 172,91 et 177,51 FPS. Le temps avant capture tombe de 11,38–12,51 à 7,21–7,48 ms par appel sur la première tranche de 150, et de 6,62–7,51 à 4,86–4,96 ms sur la deuxième. Au terme du passage, le temps avant capture est en revanche plus élevé sans paliers (4,48–4,49 ms contre 3,93–4,19 ms). Les cycles, le PCM et la dernière image concordent. L’essai confirme un coût lié au mode du JIT après reprise et un compromis avec le débit après chauffe. Le réglage global de RML reste inchangé. Relevés sous artifacts/dreamcast-arm7-ab/late-scene-jit.

### PGO dynamique après reprise directe

Même binaire et même état tardif, Direct3D 11 multithread et dynarecs Release. Le banc désactive uniquement le PGO dynamique par DOTNET_TieredPGO=0. En ordre A/B/B/A, les références donnent 154,08 et 171,02 FPS, les passages sans PGO dynamique 170,35 et 177,33 FPS. Sur les 150 premiers appels, le temps avant capture tombe de 11,16–11,66 à 8,92–9,06 ms. Sur les 150 derniers, il est de 3,87–4,39 ms par défaut et de 4,28–4,41 ms sans PGO. Les cycles, le PCM et la dernière image concordent. L’écart se concentre au démarrage et le réglage de RML reste inchangé. Relevés sous artifacts/dreamcast-arm7-ab/late-scene-pgo.

### ReadyToRun après reprise directe

Même publication ReadyToRun, même état tardif, Direct3D 11 multithread et dynarecs Release. En A/B/B/A, avec ReadyToRun activé le banc donne 155,14 et 162,53 FPS, contre 161,21 et 156,63 lorsque DOTNET_ReadyToRun=0. Les deux moyennes sont proches de 159 FPS. La première tranche avant capture est plus rapide avec ReadyToRun (7,21–8,40 ms contre 11,38–11,95 ms), mais cet avantage ne se maintient pas sur la fenêtre entière. Les cycles, le PCM et la dernière image concordent. La variable désactive également les images ReadyToRun du runtime, donc le test ne permet pas d’attribuer l’effet initial aux seules DLL d’émulation. Aucune modification du packaging de RML. Relevés sous artifacts/dreamcast-arm7-ab/late-scene-r2r.

### Blocs x64 chauds de Space Channel 5

Le profil AMD uProf et la carte des blocs proviennent du même processus (PID 32300). Le relevé par adresse associe 1 655 des 2 994 échantillons du cache aux blocs encore présents à la fin de la capture. Les autres incluent les routines communes et éventuellement des blocs invalidés. Parmi les blocs associés, 8C0640D8 et 8C0640F4 ont 55 et 53 échantillons. Ils émettent respectivement 122 octets pour 5 opcodes invités et 104 octets pour 3. Le premier peut rejoindre le PC du second et matérialise SR.T en mémoire, relit la condition et écrit le PC avant de retourner au dispatch. Le bloc 8C075130 (38 échantillons) fait 978 octets pour 49 opcodes invités. Le profil de fin de capture ne mesure pas directement le nombre de prises de chaque branche. Carte, CSV et désassemblages sous artifacts/dreamcast-arm7-ab/native-comparison/uprof/hot-blocks.

### Désassemblages homologues SegaEmu et Flycast x64

Cinq PC de la capture uProf ont été retrouvés dans Flycast après chargement du savestate Space Channel 5. Les valeurs sont des comptages statiques du désassemblage x64.

| PC invité | Instructions SegaEmu | Instructions Flycast | Appels SegaEmu / Flycast |
| --- | ---: | ---: | ---: |
| 8C0640D8 | 25 | 30 | 1 / 1 |
| 8C0640F4 | 19 | 25 | 0 / 0 |
| 8C066036 | 22 | 27 | 1 / 1 |
| 8C075130 | 208 | 225 | 28 / 28 |
| 8C0F4396 | 288 | 332 | 17 / 17 |

Les déplacements depuis R15 évitent des chargements d’adresses absolues dans SegaEmu. Dans 8C0640D8 et 8C0640F4, les deux moteurs stockent SR.T, le relisent pour choisir le PC et reviennent au dispatch. Dans ces deux blocs SegaEmu, les instructions entre la matérialisation de T et le test de sortie préservent les drapeaux x64. Le backend rec_v1 de nullDC est x86 et sert de référence pour le chaînage et l’invalidation. Désassemblages dans artifacts/dreamcast-arm7-ab/native-comparison/uprof/hot-blocks et son sous-dossier flycast.

### Sorties conditionnelles et drapeaux x64

Le candidat reprend les drapeaux de la dernière comparaison quand elle écrit SR.T, hors condition capturée avant un delay slot. Les écritures architecturales de T et le choix du PC sont préservés. Sur Space Channel 5, les blocs 8C0640D8 et 8C0640F4 passent de 122 à 108 et de 104 à 90 octets. En Vulkan multithread et dynarecs Release, les passages A/B/B/A donnent 110,63 / 119,87 / 106,63 / 106,83 FPS. Les cycles, le PCM et les 897 images concordent. La moyenne progresse de 4,2 %, dans la dispersion constatée. Le candidat a été retiré. Relevés sous artifacts/dreamcast-arm7-ab/sh4-conditional-flags.

### Chaînage des branches conditionnelles prises

Le candidat réutilise le chaînage des sauts statiques pour les branches conditionnelles prises. Le PC cible est écrit avant le test de budget et de MMU. L’invalidation repatche les liens existants et la sortie non prise conserve le retour au dispatch. Space Channel 5, même savestate, Vulkan multithread et dynarecs Release, 900 appels. En A/B/B/A, les références donnent 115,03 et 126,08 FPS, les candidats 115,10 et 130,34 FPS, soit +1,8 % en moyenne. Les plages se recouvrent. Les 897 images, le PCM et les cycles concordent. Faute de gain reproductible sur ce passage, le candidat est retiré. Relevés sous artifacts/dreamcast-arm7-ab/sh4-conditional-chain.

### Blocs, shaders et textures sur les 300 premiers appels

Dans la trace Direct3D 11 multithread de la reprise, le producteur passe 263,66 ms sous CompileProgramCounter, dont 180,66 ms sous l’émetteur x64. Le thread appelant présente 152,52 ms de compilation des shaders avant RunFrame et 19,44 ms pendant les 300 appels. Le même thread passe 39,04 ms dans la recherche et la mise à jour des textures, dont 22,51 ms dans la reconstruction et 5,62 ms dans l’envoi au GPU. Ces estimations sont inclusives, certaines étant imbriquées, et ne mesurent pas la durée effective du travail sur le GPU. Les trois postes n’expliquent qu’une partie du surcoût transitoire mesuré. Les résultats par thread sont dans artifacts/dreamcast-arm7-ab/late-scene-startup-trace/rebuild-costs.tsv.

### Reprise du tampon PCM partiel

SegaEmu ajoute une section RMLPCM01 facultative à son état Dreamcast. Le chargement remet d’abord à zéro le tampon hôte, puis restaure le contenu partiel si la section existe. L’ancien état sans section reste lisible et reproduit le même PCM qu’avant la modification. Avec un nouvel état pris avant l’appel 13 741 de Space Channel 5, les 662 016 trames stéréo publiées après chargement correspondent bit pour bit à la portion correspondante de la lecture continue, sans décalage. La fenêtre exécute 3 002 737 472 cycles et la dernière image concorde. Le premier appel après chargement ne publie toujours pas d’image. Relevés sous artifacts/dreamcast-arm7-ab/pcm-state.

### Cadence de la surface Vulkan RML après chargement

Space Channel 5, même sauvegarde et même séquence d’entrées, dynarecs SH‑4 et ARM7, Vulkan multithread et partage GPU. Le banc héberge la surface Veldrid de RML dans une fenêtre WPF et mesure le débit des présentations acceptées, sans le limiteur de cadence de l’application complète.

| Fenêtre | Images présentées | DebugOptimized | Release |
| --- | ---: | ---: | ---: |
| Séquence rythmique, après 300 appels de chauffe | 600 | 172,84 FPS | 179,98 FPS |
| Scène tardive, après 900 appels de chauffe | 900 | 222,69 FPS | 220,40 FPS |

Pour chacune des fenêtres, le PCM et la capture finale concordent entre configurations. Les compteurs SH‑4 concordent aussi, respectivement 3 002 737 472 et 6 005 474 944 cycles depuis la reprise. Un passage par configuration et par scène. Les journaux, captures et chronologies sont sous artifacts/dreamcast-arm7-ab/rml-surface-cadence. Le banc Direct3D 11 a échoué au chargement de Vortice dans le processus de test qui référence à la fois App et Chips. Ce passage ne mesure pas Direct3D 11 dans l’application installée.

### Chaînage des deux sorties conditionnelles par la FPCB

Le candidat sélectionne le PC une fois puis chaîne par la FPCB, avec retour au dispatch sur fin de tranche ou MMU active. Il conserve les liens directs existants pour les sauts statiques. Vulkan multithread et dynarecs Release, sortie CPU du banc ExecutionProbe.

| Jeu | Référence | Candidat | Écart moyen |
| --- | ---: | ---: | ---: |
| Space Channel 5, 600 images après 300 appels de chauffe | 152,78 et 139,54 FPS | 157,89 et 163,24 FPS | +9,9 % |
| Taxi 2, 900 images après 900 appels de chauffe | 124,76 et 130,50 FPS | 118,15 et 121,64 FPS | −6,1 % |

Pour chaque jeu, le PCM intégral, le compteur de cycles et la dernière image concordent entre les passages comparables. Sur Taxi 2, le passage de création du savestate est exclu des moyennes. Le candidat est retiré du code courant et son patch est conservé sous artifacts/dreamcast-arm7-ab/sh4-two-way-chain pour l’essai combiné avec la réutilisation des drapeaux.

### Registres x64 volatils dans les blocs SH-4 sans appel

Le candidat ajoute R10/R11 et XMM4/XMM5 à la fin des pools pour les blocs composés exclusivement d’opérations émises en ligne qui laissent ces registres libres. Sur Space Channel 5, Vulkan multithread et dynarecs Release, 600 images après 300 appels de chauffe, les passages A/B/B/A donnent 152,42 / 150,05 / 151,61 / 150,22 FPS. La moyenne passe de 151,32 à 150,83 FPS (−0,3 %). Le PCM, les 3 002 737 472 cycles depuis chargement et la dernière image concordent. Les mesures ne justifient pas de conserver cette extension des pools. Journaux et patch sous artifacts/dreamcast-arm7-ab/sh4-volatile-registers.

### Deux emplacements Vulkan pour la présentation GPU

Space Channel 5, séquence rythmique, 300 appels de chauffe puis 600 présentations sur la surface Vulkan RML en dynarecs Release, multithread et sans limiteur. Le candidat alterne deux images exportées et garde les deux imports. Ordre A/B/B/A pour chaque mode.

| Mode | Références | Candidats | Écart des moyennes |
| --- | ---: | ---: | ---: |
| Vulkan | 164,12 et 165,89 FPS | 160,43 et 178,64 FPS | +2,7 % |
| Vulkan OIT | 176,87 et 186,94 FPS | 179,50 et 177,39 FPS | −1,9 % |

Pour chaque mode, les quatre passages exécutent 3 002 737 472 cycles depuis chargement et présentent 600 images dans la fenêtre mesurée. Le PCM et les captures finales concordent. Avec le candidat, un second cœur recrée deux allocations et publie 22 images sur la même surface en 25 appels, dans les deux modes. Les plages se recouvrent et le gain n’est pas reproductible. Retour à un seul emplacement dans le code courant. Patch, journaux et captures sous artifacts/dreamcast-arm7-ab/vulkan-shared-ring.

### Verrous VRAM et cache de textures PowerVR2

Space Channel 5, Vulkan Release, traces échantillonnées de la séquence rythmique. Les durées inclusives ci-dessous peuvent se recouvrir. En multithread, les mises à jour et écritures appartiennent à deux threads distincts.

| Chemin | Synchrone | Multithread |
| --- | ---: | ---: |
| Mise à jour des textures | 189,98 ms | 232,59 ms |
| Envoi GPU depuis Update | 16,39 ms | 10,74 ms |
| Protection de texture | 52,26 ms | 67,47 ms |
| Ajout aux listes de pages | 38,93 ms | 58,15 ms |
| Traitement des écritures VRAM verrouillées | 94,41 ms | 151,11 ms |

Les piles ne séparent pas le temps d’attente du verrou, le parcours des pages et les appels de protection Windows. Elles ne donnent pas non plus de compteurs pour les allocations PvrVramBlock, les invalidations répétées ou les téléversements redondants. Le code alloue actuellement un PvrVramBlock avant de vérifier, sous verrou, que la texture ne possède pas déjà un bloc. Après chargement, la trace Direct3D 11 des 300 premiers appels attribue 22,51 ms à la reconstruction de textures et 5,62 ms à l’envoi GPU. Les profils Vulkan sont sous artifacts/dreamcast-arm7-ab/vulkan-thread-profile.
