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

## Raccordement

Le démarrage avec le GDI a exercé le chargement par le lecteur GD-ROM, le firmware HLE, l’exécution SH-4 et le chemin de présentation Direct3D 11. L’archive de la police HLE est présente dans la DLL principale et son entrée `biosfont.bin` de 519 984 octets est lisible. Les écritures directes de Reios et du lecteur HLE passent par le chemin d’invalidation du cache de blocs SH-4.

Le lecteur GD-ROM conserve les 96 octets de sous-canal d’un secteur d’image qui les fournit. Un test sur des secteurs synthétiques a vérifié la copie des 96 octets et leur effacement après une lecture manquante ou sans sous-canal.

Holly adresse les registres du BBA ou du modem suivant la configuration de la machine. SegaEmu lit les options `segaemu_emulate_bba` et `segaemu_dcnet_server` au démarrage. Les deux contrôleurs passent par le répartiteur réseau de la session Dreamcast.

Un essai sur le décodeur d’adresses Holly de la DLL Release a vérifié les deux identifiants du modem à `0x00600000` et `0x00600004` ainsi que la lecture et l’écriture en RAM BBA à `0x01840002`. Chaque périphérique répond uniquement dans le mode qui le sélectionne.

Un essai en Release a réinitialisé le modem via le registre Holly `0x00600480`. Il a lu la somme de contrôle du contrôleur `0xea3c`, puis celle du DSP `0xf083` après 50 ms émulées. Après 100 ms, le registre de configuration est revenu à sa valeur normale `0x76`.

Un démarrage de Sonic Adventure en Release, avec le BBA activé et le SH-4 en interpréteur, a vérifié la signature GAPS, le pointeur des capacités PCI du RTL8139 et le masquage du modem. Une écriture G2 DMA avec un décalage de `0x7ffe` s’est poursuivie au début de la RAM après la fin de la zone. SegaEmu a publié une image pendant les 90 trames de cet essai.

Un essai sur `127.0.0.1` a vérifié l’envoi et la réception d’octets PPP pour le modem. Pour le BBA, il a vérifié le prologue DCNet, les trames sortantes, le réassemblage d’une trame reçue en plusieurs lectures TCP et l’arrêt sur DHCP Release. La découverte UDP des points d’accès reste à vérifier. Le transport PicoTCP reste à porter.

Le point d’entrée de sauvegarde SegaEmu reste limité aux machines gérées par `_system`. Le sérialiseur Dreamcast contient les appels aux contrôleurs et demande encore un fournisseur pour les sections Naomi de la source. Les essais de cadence n’exercent pas les sauvegardes.
