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
