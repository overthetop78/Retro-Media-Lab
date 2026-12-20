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

## Sources du montage

- `src/RetroMediaLab.Emulation.Acorn/Emulators/AcornEmu/Machines/AcornElectron/Common/Services/ElectronMachine.cs`


## Corrections effectuées

- ElectronUla crée et possède son moteur vidéo ; la machine passe par son API pour les images, la remise à zéro vidéo et les conversions des broches RAM. Les moteurs vidéo/RAM sont sous Modules/Video, le compteur de communication sous Modules/Serial. Les types des modules et leurs constantes sont internes. Les ROM, la DRAM, le clavier et le transport cassette restent raccordés par la machine.
