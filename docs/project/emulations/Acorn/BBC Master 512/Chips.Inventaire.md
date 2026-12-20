# BBC Master 512 — inventaire des puces

Montage AcornEmu. Les extensions et les variantes sont indiquées dans les lignes concernées.

| Fonction | Puce représentée et identité matérielle | Modules contenus dans la puce |
| --- | --- | --- |
| CPU | Cpu65C12 — famille 65C12 ; fabricant de la révision montée à confirmer | Cœur CMOS 6502, registres et interruptions. |
| Video | Crtc6845 (Hitachi HD6845S sélectionné dans Video.cs) | Adressage vidéo et synchronisations. |
| Video | VideoUla — Acorn Video ULA ; référence exacte à préciser selon modèle | Palette, sérialisation des pixels et horloges vidéo. |
| Video | TeletextSaa5050 — Philips SAA5050 | Caractères et attributs télétexte. |
| Audio | SN76489A — Texas Instruments | Trois générateurs de tonalité et un générateur de bruit. |
| Controller | Via6522 — MOS Technology 6522, système et port utilisateur selon configuration | Ports parallèles, timers et registre à décalage. |
| Controller | Acia6850 — Motorola MC6850, selon équipement du modèle | Émission et réception série. |
| Controller | BbcSerialUla — Acorn Serial ULA, selon équipement du modèle | Horloges série, cassette et moteur. |
| Controller | Adc7002 — NEC µPD7002, selon interface analogique | Conversion analogique et multiplexage. |
| Network | MC6854 — Motorola, extension Econet | ADLC, émission et réception. |
| Controller | WD1770 — Western Digital, interface disquette | Séquenceur disquette et transferts. |
| Timer | MasterClock (Hitachi HD146818) | RTC, alarmes et RAM CMOS. |
| Controller | TubeUla — Acorn Tube ULA | FIFOs et interruptions hôte/parasite. |
| CPU | Cpu80186 — Intel 80186 du coprocesseur 512 | Cœur x86, DMA, timers et contrôle des interruptions intégrés. |

## Appartenance matérielle

Les coprocesseurs Turbo/512, lorsqu’ils sont présents, sont des puces distinctes du CPU hôte, reliées par le Tube. Le Tube ne doit pas être déplacé dans le CPU. Les périphériques intégrés du 80186 restent dans le 80186. Aucun déplacement de module externe établi ici.

## Relecture des appartenances et raccordements

- `BbcMicroMachine.cs` possède le CPU, les VIA et les assemblages vidéo/disquette ; les routes restent dans cette machine.
- Les callbacks CRTC/ULA/SAA5050 se trouvent dans le montage Video de la machine, et non dans l’une des puces. Les périphériques intégrés du 80186, lorsqu’il est présent, restent dans le CPU.

## Corrections effectuées

- Le HD146818 configure ses diviseurs et encode son calendrier par son API publique ; le Master fournit la date et sa sélection d’oscillateur. Les constantes de registres et de calendrier restent internes ; l’ordre des écritures de calendrier est conservé.

- Les paramètres du signal RGB (nombre de bits, masque et délai de sortie télétexte) sont exposés explicitement par les API BbcVideoUla et TeletextSaa5050. Les cartes ne dépendent plus de leurs classes de constantes internes.

- La valeur optionnelle de cadence ADLC est obtenue par Mc6854.DefaultCyclesPerByte, dans son API ; ses constantes de décodage, FIFO et trames restent internes.

- Les paramètres de ROM, RAM, horloge et contexte Turbo/Master 512 appartiennent aux constantes des cartes dans Emulation.Acorn. TubeUla ne conserve que ses constantes internes ; les cartes utilisent son masque de registre public RegisterAddressMask.

- La lecture du SERPROC passe par BbcSerialUla.Read ; le transport cassette conserve ses notifications de moteur et de latence. Les constantes ULA série sont internes.

- Le lecteur accède au rapport de demi-horloges par le contrat public Wd177x.HalfClocksPerClock ; les classes de constantes WD177x sont internes. Les valeurs et l’arithmétique restent identiques. Aucun test ni build exécuté.

- VIA6522 et CRTC6845 : les broches de contrôle, le choix du modèle CRTC et les données de sauvegarde existantes sont classés dans leurs contrats publics. Les consommateurs importent ces contrats plutôt que des namespaces d’enums internes.

- Le montage est porté dans BbcMaster512Board, avec son fichier BbcMaster.512.Board.cs à la racine de la famille et ses partials propres. La fabrique de firmware sélectionne cette board ; aucun paramètre ne la transforme en une autre variante Master ou en BBC Micro. Le source du banc cible ce type. Les états et limites de sauvegarde existants sont conservés ; aucun build ni test exécuté.

- Les sept partials de BbcMicroMachine partagés sont supprimés après réaffectation des consommateurs de production et des sources de tests aux neuf boards BBC. Aucun ancien assemblage parallèle ne reste dans BbcMicro/Common/Services.

## Intérêt du multithreading

Analyse statique du montage et des responsabilités des unités. « Potentiel » désigne un travail à permettre et à raccorder, pas un gain mesuré ni un raccordement déjà terminé. La machine choisit les travaux selon l’option utilisateur ; les modules intégrés restent accessibles uniquement par leur puce propriétaire.

| Unité | Intérêt d’un worker | Motif et conditions |
| --- | --- | --- |
| Cpu65C12 — famille 65C12 ; fabricant de la révision montée à confirmer | Intérêt potentiel, selon les échanges | CPU distinct des autres unités ; regrouper le travail entre rendez-vous de bus, de mémoire et d’interruption. La présence d’un second CPU ne démontre pas à elle seule un gain. |
| Crtc6845 (Hitachi HD6845S sélectionné dans Video.cs) | Aucun intérêt isolé pour les compteurs | Le CRTC fournit les adresses et synchronisations ; paralléliser éventuellement le rendu des pixels, pas chaque transition de compteur. |
| VideoUla — Acorn Video ULA ; référence exacte à préciser selon modèle | Intérêt éventuel pour le rendu groupé | Palette et sérialisation dépendent des écritures CPU et du CRTC ; des snapshots de ligne sont nécessaires. Aucun bénéfice de worker isolé démontré. |
| TeletextSaa5050 — Philips SAA5050 | Pas de worker par caractère | Travail court lié au rendu ; intégrer un éventuel lot télétexte au worker vidéo plutôt que créer un worker SAA5050 dédié. |
| SN76489A — Texas Instruments | Aucun intérêt identifié comme worker seul | Peu de générateurs et mises à jour courtes ; l’intégrer à un lot audio avec d’autres traitements plutôt qu’un thread par PSG. |
| Via6522 — MOS Technology 6522, système et port utilisateur selon configuration | Aucun intérêt isolé identifié | Ports, signaux ou commandes courtes dans le montage actuel ; conserver leur traitement par événement. Une fréquence d’appel élevée ne prouve pas une charge indépendante lourde. |
| Acia6850 — Motorola MC6850, selon équipement du modèle | Aucun intérêt isolé identifié | Ports, signaux ou commandes courtes dans le montage actuel ; conserver leur traitement par événement. Une fréquence d’appel élevée ne prouve pas une charge indépendante lourde. |
| BbcSerialUla — Acorn Serial ULA, selon équipement du modèle | Aucun intérêt isolé identifié | Ports, signaux ou commandes courtes dans le montage actuel ; conserver leur traitement par événement. Une fréquence d’appel élevée ne prouve pas une charge indépendante lourde. |
| Adc7002 — NEC µPD7002, selon interface analogique | Aucun intérêt isolé identifié | Ports, signaux ou commandes courtes dans le montage actuel ; conserver leur traitement par événement. Une fréquence d’appel élevée ne prouve pas une charge indépendante lourde. |
| WD1770 — Western Digital, interface disquette | Pas de worker dédié aux petits événements | Registres, DRQ, IRQ et séquencement restent liés aux accès bus ; regrouper d’éventuels gros traitements ou lectures de médias sans réveil par octet. Gain du contrôleur seul non établi. |
| MasterClock (Hitachi HD146818) | Aucun intérêt isolé identifié | Compteurs, alarmes et registres : traiter les échéances dans l’ordonnanceur, sans worker par timer. |
| TubeUla — Acorn Tube ULA | Aucun intérêt comme worker autonome | Interface de communication entre CPU ; sert aux rendez-vous des deux propriétaires, sans devenir un troisième travail de calcul. |
| Cpu80186 — Intel 80186 du coprocesseur 512 | Intérêt potentiel fort | Coprocesseur du Master 512 ; le code actuel avance la carte Tube à chaque cycle hôte. Découpler les échanges Tube avant de lancer de longues tranches concurrentes. |

## Sources du montage

- `Cpu80186.ReleaseExecutionResources()` libère le runtime natif inactif sur son thread propriétaire, en conservant les registres et le mode d’exécution du CPU. Le prochain passage natif recrée ses ressources sur son propriétaire. Le raccordement des workers de la machine reste à réaliser ; aucune compilation ni exécution de validation effectuée.

- `src/RetroMediaLab.Emulation.Acorn/Emulators/AcornEmu/Machines/BbcMaster/BbcMaster.512.Board.cs`
- `src/RetroMediaLab.Emulation.Acorn/Emulators/AcornEmu/Machines/BbcMaster/`


## Entrées du coprocesseur appliquées par son propriétaire

La carte Tube route les changements IRQ, reset et NMI ou DMA vers le propriétaire du coprocesseur. Les appels du même thread gardent leur chemin direct ; une file est créée seulement si une notification provient d'un autre thread. Le propriétaire consomme les signaux avant sa progression. Les cartes exposent BindExecutionOwner et ReleaseExecutionResources pour le raccordement de leur futur worker machine.

La capacité de ces routes ne signifie pas que les cartes exécutent déjà leur CPU en parallèle : les accès à la Tube ULA partagée et l'avancement actuellement demandé à chaque cycle hôte restent à coordonner et à regrouper. Aucun thread n'est créé par ces modifications. Sources non compilées et non testées.

RunHostCycles(long) accepte un lot de cycles hôte et conserve le rapport d'horloge de la carte, le cumul de cible et les entrées CPU existantes. La machine doit fournir un horizon compatible avec les échanges Tube avant de soumettre ces lots ; leur ajout ne choisit pas une taille de lot arbitraire et ne remplace pas encore le scheduler actuel.

Le callback ResetParasite demande maintenant le reset de la carte au propriétaire du coprocesseur. Le reset architectural est appliqué à sa place dans la file, sans consommer récursivement les signaux suivants avant ce reset. Le cas mono conserve une application immédiate.

L'ULA Tube conserve le thread hôte comme propriétaire. Le dispatch de la carte coprocesseur permet de lui transmettre une lecture ou une écriture et de restituer le résultat ou son exception au CPU demandeur. Le thread hôte doit traiter ces demandes pendant son attente du coprocesseur ; les demandes terminées et leurs événements sont libérés par leur demandeur. Les accès RAM/ROM restent locaux au coprocesseur. Le chemin mono appelle directement les API Tube existantes. Ce dispatch est préparé ; le pompage par le scheduler et le worker de carte restent à raccorder.

## Worker de coprocesseur raccordé dans la board

La board accepte acornemu.coprocessor-threading et crée son worker seulement lorsque ce choix est activé. Le coprocesseur avance pendant le Tick des autres périphériques, puis la machine traite les demandes Tube et attend la fin de ce cycle hôte avant de reprendre son CPU principal. Cette granularité conserve le rendez-vous hôte existant ; elle implique une synchronisation par cycle et ne démontre aucun gain de vitesse. Son coût doit être mesuré avant de retenir ce mode pour les performances.

La machine termine les demandes en attente et rejoint le worker avant reset, changement de mode du coprocesseur ou destruction. Le propriétaire libère les ressources natives dans sa fermeture ; l'ULA reste appelée par le thread hôte. Sur le Turbo, capture et restauration ferment aussi le worker avant les opérations sur l'état. Le Master 512 conserve son absence actuelle de sauvegarde machine complète : ce raccordement ne la remplace pas.

L'option est raccordée au catalogue CPU, à la configuration initiale et aux changements de réglage AcornEmu pour les cartes Turbo et 512. Elle est désactivée par défaut, indépendante du mode interpréteur/dynarec et présentée avec un libellé traduit dans tous les catalogues Acorn. Sources non compilées et non testées ; compatibilité et performances non validées.

### Propriété de la carte coprocesseur

La carte coprocesseur 80186 et ses fichiers de signaux, de routage Tube, de constantes et de contexte sont rangés sous `Machines/BbcMaster/Master512/Coprocessor/`, avec les noms `BbcMaster.512.Coprocessor.*.cs`. Elle appartient à cette machine. Les consommateurs utilisent ses nouveaux namespaces ; les algorithmes et le raccordement des workers restent identiques. Les anciens dossiers partagés Tube/Services, Tube/Contracts et Tube/Constants devenus vides sont supprimés.

Déplacements appliqués sans compilation ni exécution.

### Nomenclature des fichiers 80186

Les fichiers du processeur utilisent désormais le préfixe `Cpu.80186`, notamment `CPU/Intel/MCS80x86/80186/Services/Cpu.80186.cs`, comme les fichiers `Execution/Dynarec/Cpu.80186.*.cs`. Les types et l’API du processeur restent identiques ; ces renommages conservent le contenu des fichiers.

## État source du raccordement dynarec et des propriétaires

### Unités programmables

MOS/65Cxx : frontend 6502 commun ; sélection par l’API UseDynarec du CPU. Le coprocesseur 80186 dispose de son frontend et de son option séparée ; les deux états CPU restent distincts.

### Boards

- `src/RetroMediaLab.Emulation.Acorn/Emulators/AcornEmu/Machines/BbcMaster/BbcMaster.512.Board.cs`

### Propriétaires et workers

L’option `acornemu.coprocessor-threading` choisit le worker du coprocesseur 80186. La board hôte fournit les budgets ; les requêtes Tube sont exécutées sur leur propriétaire et la fermeture rejoint le worker avant la libération des ressources de la board. Les options CPU 6502 et 80186 restent indépendantes de cette option.

- `src/RetroMediaLab.Emulation.Acorn/Emulators/AcornEmu/Machines/BbcMaster/Master512/Services/BbcMaster.512.Board.Worker.cs`

Les puces à logique fixe et les périphériques demeurent routés par la board. Leurs modules intégrés restent accessibles par l’API de la puce propriétaire. Les champs invités d’une instance ne sont pas un état partagé entre deux instances. Toute commande, restauration ou destruction d’une instance ayant un propriétaire worker est exécutée sur ce propriétaire ; les ressources empruntées gardent leur propriétaire initial.

État vérifié par lecture des sources ; aucune compilation, exécution ou mesure de performances de ce lot. Ce relevé ne constitue pas une validation des comportements ou du parallélisme en exécution.
