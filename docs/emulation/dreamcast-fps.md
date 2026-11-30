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
