# Acorn Electron — inventaire des puces

Montage AcornEmu. Les extensions et les variantes sont indiquées dans les lignes concernées.

| Fonction | Puce représentée et identité matérielle | Modules contenus dans la puce |
| --- | --- | --- |
| CPU | Cpu6502 — MOS Technology 6502 ; fabricant de la révision montée à confirmer | ALU, registres et interruptions. |
| Controller | Electron ULA — Acorn ; référence de silicium non établie ici | Vidéo, palette, arbitrage RAM, son, cassette, interruptions et sélection ROM. |

## Appartenance matérielle

Les fonctions vidéo, RAM, audio et cassette restent internes à l’ULA.

## Relecture des appartenances et raccordements

- Les assemblages et callbacks de carte restent dans le dossier machine cité ci-dessous. Les portes logiques, contrôleurs et périphériques représentés comme composants de carte ne doivent pas être absorbés dans le CPU.

## Intérêt du multithreading

Analyse statique du montage et des responsabilités des unités. « Potentiel » désigne un travail à permettre et à raccorder, pas un gain mesuré ni un raccordement déjà terminé. La machine choisit les travaux selon l’option utilisateur ; les modules intégrés restent accessibles uniquement par leur puce propriétaire.

| Unité | Intérêt d’un worker | Motif et conditions |
| --- | --- | --- |
| Cpu6502 — MOS Technology 6502 ; fabricant de la révision montée à confirmer | Pas de gain parallèle avec ce CPU seul | Un worker peut héberger le CPU, mais déplacer sa boucle seul ne réduit pas le travail. Un gain suppose un rendu ou un traitement audio indépendant en parallèle. |
| Electron ULA — Acorn ; référence de silicium non établie ici | Intérêt potentiel limité au rendu groupé | Le partage RAM et les temporisations restent liés au CPU ; seul un lot de pixels sur état figé constitue du travail indépendant identifiable. |

## Sources du montage

- `src/RetroMediaLab.Emulation.Acorn/Emulators/AcornEmu/Machines/AcornElectron/Electron.Board.cs`


## Corrections effectuées

- ElectronUla crée et possède son moteur vidéo ; la machine passe par son API pour les images, la remise à zéro vidéo et les conversions des broches RAM. Les moteurs vidéo/RAM sont sous Modules/Video, le compteur de communication sous Modules/Serial. Les types des modules et leurs constantes sont internes. Les ROM, la DRAM, le clavier et le transport cassette restent raccordés par la machine.


## Carte Electron et propriétaire des instances

Le dossier machine ne contient plus de sous-dossier `Common`. Le fichier principal est `AcornElectron/Electron.Board.cs` ; ses quatre partials sont `Services/Electron.Board.Bus.cs`, `Electron.Board.Execution.cs`, `Electron.Board.Media.cs` et `Electron.Board.Ram.cs`. Le type interne `ElectronMachine`, ses champs et ses algorithmes sont conservés.

Le clavier est rangé dans `Services/Electron.Keyboard.cs`, sa table dans `Dictionaries/Electron.Keyboard.Map.cs`, le catalogue dans `Dictionaries/Acorn.Emu.Electron.Model.Catalog.cs` et les constantes dans `Constants/Electron.Constants.cs`. Les imports des fonctions, du catalogue de machines, des fixtures et du banc existant suivent ces emplacements.

Ancien préfixe de namespace :
```csharp
RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.AcornElectron.Common
```
Nouveau préfixe :
```csharp
RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.AcornElectron
```

La carte construit une instance `Cpu6502`, une instance `ElectronUla`, sa RAM et son clavier. L'option d'exécution existante renseigne `Cpu6502.UseDynarec`. Le frontend 6502 est celui de `CPU/MOS/MCS6500/6502/Services/Execution/Dynarec/Mos.6502.Dynarec.Frontend.cs` et utilise le moteur natif commun ; l'ULA ne possède pas de jeu d'instructions à traduire. Les fonctions vidéo, son et cassette restent internes à l'ULA et accessibles via sa propre API.

La propriété des instances est distincte du choix d'un worker : ce montage Electron conserve son exécution sur le thread appelant. La puce 6502 fournit `ReleaseExecutionResources()` pour libérer son frontend sur son propriétaire avant un éventuel changement de propriétaire. Le rangement ne crée aucun worker et ne modifie ni la boucle d'image ni les temporisations.

Modifications de chemins et de namespaces appliquées ; aucune compilation ni exécution effectuée.

## État source du raccordement dynarec et des propriétaires

### Unités programmables

MOS/65Cxx : frontend 6502 commun ; sélection par l’API UseDynarec du CPU.

### Boards

- `src/RetroMediaLab.Emulation.Acorn/Emulators/AcornEmu/Machines/AcornElectron/Electron.Board.cs`

### Propriétaires et workers

Ce montage conserve son exécution sur le thread appelant. Ses puces possèdent leur état d’instance ; la présence d’un frontend natif ne crée pas de worker. Les possibilités de travail parallèle indiquées dans le tableau d’intérêt restent distinctes des workers effectivement raccordés.

Les puces à logique fixe et les périphériques demeurent routés par la board. Leurs modules intégrés restent accessibles par l’API de la puce propriétaire. Les champs invités d’une instance ne sont pas un état partagé entre deux instances. Toute commande, restauration ou destruction d’une instance ayant un propriétaire worker est exécutée sur ce propriétaire ; les ressources empruntées gardent leur propriétaire initial.

État vérifié par lecture des sources ; aucune compilation, exécution ou mesure de performances de ce lot. Ce relevé ne constitue pas une validation des comportements ou du parallélisme en exécution.
