# Pico — inventaire des puces

Montage SegaEmu. Les extensions et les variantes sont indiquées dans les lignes concernées.

| Fonction | Puce représentée et identité matérielle | Modules contenus dans la puce |
| --- | --- | --- |
| CPU | Cpu68000 — Motorola 68000 ; seconde source/révision selon carte | ALU, registres et interruptions. |
| Video | Vdp — VDP Sega ; référence exacte dépendante du modèle et de la carte | Plans vidéo, sprites, palette, registres, interruptions et DMA selon génération. |
| Audio | PSG — module interne du VDP Sega | Tonalités et bruit ; module audio interne, pas un SN76489 externe. |
| Audio | Sega3155641 — Sega 315-5641 PCM | Décodage ADPCM et FIFO audio. |

## Corrections à effectuer

Réduire les autres chemins auxiliaires non utilisés repris de l’ancien assemblage général. Les créations Z80 et FM sont retirées.

## Relecture des appartenances et raccordements

- Le PSG intégré est possédé par le VDP ; SoundUnit passe par son API publique. Le PSG discret des anciennes machines reste un circuit distinct.

## Corrections effectuées

- Le bloc historique réservé au Z80 est conservé comme octets opaques propres au Pico. Il ne contient plus de type CpuZ80State, de paire de registres CPU ou de référence à un moteur Z80. Les zones de remplissage sont remises à zéro lors de la sauvegarde, comme auparavant.

- Les compteurs et signaux d’exécution 68000 utilisés par cette board passent par les propriétés publiques de contrôle du CPU. L’état interne et les tableaux de registres ne sont plus exposés. Les compteurs historiques des chemins 8 bits restent des données privées de la board, sans création d’un CPU pour les représenter.

- La board Pico ne dérive plus de SegaBoard. Ses instances, mappings, ordonnanceurs et états sont dans ses partials propres. Les raccordements spécifiques ADPCM, interruptions, entrées et sauvegarde remplacent les implémentations génériques correspondantes, sans double définition.
- Le banc existant utilise PicoMachine directement. Aucun test ni build exécuté.
- La board indique explicitement l’absence de synthétiseur FM. SoundUnit ne crée ni n’exécute de YM2612/YM3438 pour Pico. La zone FM du format historique d’état est conservée comme octets opaques, sans instance de puce ; un appel FM sur ce montage signale un raccordement invalide.
- La board ne crée plus de CpuZ80 et le scheduler n’exécute plus d’instructions Z80. Les données de contexte historiques restent réservées à la compatibilité des états, sans moteur CPU ni callback d’interruption. L’entrée IRQ Z80 du contrat VDP est non raccordée sur Pico ; la restauration ne réactive pas son ancienne fenêtre mémoire. Les ordonnanceurs 8 bits/Mega-CD inutilisés sont supprimés.

- Moteur PSG intégré placé sous Video/Sega/VDP/Modules/PSG, avec types internes distincts du PSG discret. Le VDP possède son instance et expose les opérations audio et de contexte par son API publique. Les blocs de sauvegarde existants sont conservés.
- Aucun test ni build exécuté.

## Intérêt du multithreading

Analyse statique du montage et des responsabilités des unités. « Potentiel » désigne un travail à permettre et à raccorder, pas un gain mesuré ni un raccordement déjà terminé. La machine choisit les travaux selon l’option utilisateur ; les modules intégrés restent accessibles uniquement par leur puce propriétaire.

| Unité | Intérêt d’un worker | Motif et conditions |
| --- | --- | --- |
| Cpu68000 — Motorola 68000 ; seconde source/révision selon carte | Pas de gain parallèle avec ce CPU seul | Un worker peut héberger le CPU, mais déplacer sa boucle seul ne réduit pas le travail. Un gain suppose un rendu ou un traitement audio indépendant en parallèle. |
| Vdp — VDP Sega ; référence exacte dépendante du modèle et de la carte | Intérêt potentiel pour le rendu par lots | Rendu sur snapshots de VRAM, palette et registres ; garder les effets de registres, interruptions et DMA aux rendez-vous machine. Gain à mesurer. |
| PSG — module interne du VDP Sega | Aucun intérêt identifié comme worker seul | Peu de générateurs et mises à jour courtes ; l’intégrer à un lot audio avec d’autres traitements plutôt qu’un thread par PSG. |
| Sega3155641 — Sega 315-5641 PCM | Intérêt potentiel en lot audio | Synthèse ou décodage regroupé en blocs d’échantillons ; éviter un rendez-vous par échantillon ou par registre. Gain isolé non mesuré. |

## Sources du montage

- `src/RetroMediaLab.Emulation.Sega/Emulators/SegaEmu/Machines/Pico/Pico.Board.cs`
- `src/RetroMediaLab.Emulation.Sega/Emulators/SegaEmu/Audio/Sound.Unit.cs`
- `src/RetroMediaLab.Emulation.Sega/Emulators/SegaEmu/Machines/Pico/Pico.Board.Hardware.cs`

## État source du raccordement dynarec et des propriétaires

### Unités programmables

68000 : frontend M68000 Execution sélectionné par les réglages CPU de la board. Le moteur ADPCM à logique fixe n’est pas une cible dynarec.

### Boards

- `src/RetroMediaLab.Emulation.Sega/Emulators/SegaEmu/Machines/Pico/Pico.Board.cs`

### Propriétaires et workers

Ce montage conserve son exécution sur le thread appelant. Ses puces possèdent leur état d’instance ; la présence d’un frontend natif ne crée pas de worker. Les possibilités de travail parallèle indiquées dans le tableau d’intérêt restent distinctes des workers effectivement raccordés.

Les puces à logique fixe et les périphériques demeurent routés par la board. Leurs modules intégrés restent accessibles par l’API de la puce propriétaire. Les champs invités d’une instance ne sont pas un état partagé entre deux instances. Toute commande, restauration ou destruction d’une instance ayant un propriétaire worker est exécutée sur ce propriétaire ; les ressources empruntées gardent leur propriétaire initial.

État vérifié par lecture des sources ; aucune compilation, exécution ou mesure de performances de ce lot. Ce relevé ne constitue pas une validation des comportements ou du parallélisme en exécution.

Référence sonore identifiée dans [MAME](https://github.com/mamedev/mame/blob/master/src/devices/sound/315-5641.h). Cette source conserve une réserve sur l’intégration physique de la FIFO ; le modèle de cette interface ne constitue pas une preuve de son implantation interne.
