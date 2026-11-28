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

## Raccordement

Le démarrage avec le GDI a exercé le chargement par le lecteur GD-ROM, le firmware HLE, l’exécution SH-4 et le chemin de présentation Direct3D 11. L’archive de la police HLE est présente dans la DLL principale et son entrée `biosfont.bin` de 519 984 octets est lisible. Les écritures directes de Reios et du lecteur HLE passent par le chemin d’invalidation du cache de blocs SH-4.

Le lecteur GD-ROM conserve les 96 octets de sous-canal d’un secteur d’image qui les fournit. Un test sur des secteurs synthétiques a vérifié la copie des 96 octets et leur effacement après une lecture manquante ou sans sous-canal.

Holly adresse les registres du BBA ou du modem suivant la configuration de la machine. SegaEmu lit les options `segaemu_emulate_bba` et `segaemu_dcnet_server` au démarrage. Les deux contrôleurs passent par le répartiteur réseau de la session Dreamcast.

Un essai sur le décodeur d’adresses Holly de la DLL Release a vérifié les deux identifiants du modem à `0x00600000` et `0x00600004` ainsi que la lecture et l’écriture en RAM BBA à `0x01840002`. Chaque périphérique répond uniquement dans le mode qui le sélectionne.

Un essai en Release a réinitialisé le modem via le registre Holly `0x00600480`. Il a lu la somme de contrôle du contrôleur `0xea3c`, puis celle du DSP `0xf083` après 50 ms émulées. Après 100 ms, le registre de configuration est revenu à sa valeur normale `0x76`.

Un démarrage de Sonic Adventure en Release, avec le BBA activé et le SH-4 en interpréteur, a vérifié la signature GAPS, le pointeur des capacités PCI du RTL8139 et le masquage du modem. Une écriture G2 DMA avec un décalage de `0x7ffe` s’est poursuivie au début de la RAM après la fin de la zone. SegaEmu a publié une image pendant les 90 trames de cet essai.

Un essai sur `127.0.0.1` a vérifié l’envoi et la réception d’octets PPP pour le modem. Pour le BBA, il a vérifié le prologue DCNet, les trames sortantes, le réassemblage d’une trame reçue en plusieurs lectures TCP et l’arrêt sur DHCP Release. La découverte UDP des points d’accès reste à vérifier. Le transport PicoTCP reste à porter.

Le point d’entrée de sauvegarde SegaEmu reste limité aux machines gérées par `_system`. Le sérialiseur Dreamcast contient les appels aux contrôleurs et demande encore un fournisseur pour les sections Naomi de la source. Les essais de cadence n’exercent pas les sauvegardes.
