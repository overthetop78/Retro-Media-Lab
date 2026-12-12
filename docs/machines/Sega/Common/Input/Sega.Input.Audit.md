# Sega Input — réorganisation

Référence : a382b4bb7. Point 8 du document fourni exclu sur instruction utilisateur. Aucun commit automatique.

J'ai lu le [`AGENTS.md`](https://github.com/overthetop78/Retro-Media-Lab/blob/a382b4bb7d5104f4f8543d0686aa2a09c14bf7b0/AGENTS.md?utm_source=chatgpt.com), les fichiers `InputHardware` et les raccordements dans `SegaBoard`.

**Le dossier&#x20;**`src/RetroMediaLab.Chips/Controllers/Sega/Input`**&#x20;doit disparaître à terme.** Il représente actuellement un assemblage matériel complet et non une puce identifiée.

Les sections 3, 4 et 14 d'`AGENTS.md` imposent notamment :

- Le classement des véritables puces par catégorie, fabricant et référence.
- Le déplacement des assemblages dans Emulation.
- Le découpage par responsabilité fonctionnelle.
- Le nommage `Composant.Fonction.SousFonction.cs`.
- La suppression des anciennes implémentations devenues inutiles.
- L'identification des constantes numériques et des diagnostics.

Il faut appliquer les mêmes principes que pour Holly, en conservant les raccordements spécifiques aux machines dans SegaEmu.

# **1. Analyse des responsabilités actuelles**

| Fichier actuel                  | Responsabilité                                   | Destination                  |
| ------------------------------- | ------------------------------------------------ | ---------------------------- |
| `InputHardware.cs`              | Assemblage et interface de raccordement          | SegaEmu                      |
| `InputHardware.Input.cs`        | Configuration et orchestration des périphériques | SegaEmu                      |
| `InputHardware.Io.cs`           | Raccordements E/S                                | À découper                   |
| `InputHardware.IoController.cs` | Registres matériels et assemblage                | À découper                   |
| `InputHardware.State.cs`        | États de tous les périphériques                  | À répartir                   |
| `InputHardware.Context.cs`      | Sauvegarde de l'assemblage                       | SegaEmu                      |
| `InputHardware.Codes.cs`        | Identifiants et constantes                       | À répartir                   |
| `InputHardware.Tables.cs`       | Tables des compteurs vidéo pour les pistolets    | SegaEmu, à comparer avec VDP |
| `InputHardware.Gamepad.cs`      | Manettes, J-Cart, WayPlay, MasterTap             | À découper                   |
| `InputHardware.Activator.cs`    | Activator                                        | SegaEmu                      |
| `InputHardware.GraphicBoard.cs` | Tablette graphique                               | SegaEmu                      |
| `InputHardware.Lightgun.cs`     | Light Phaser, Menacer, Justifier                 | À découper                   |
| `InputHardware.Mouse.cs`        | Souris                                           | SegaEmu                      |
| `InputHardware.Paddle.cs`       | Paddle Control                                   | SegaEmu                      |
| `InputHardware.Smash.cs`        | Smash Controller                                 | SegaEmu                      |
| `InputHardware.Sportspad.cs`    | Sports Pad                                       | SegaEmu                      |
| `InputHardware.Teamplayer.cs`   | Team Player                                      | SegaEmu                      |
| `InputHardware.TerebiOekaki.cs` | Tablette Terebi Oekaki                           | SegaEmu                      |
| `InputHardware.Xe1Ap.cs`        | Contrôleur analogique XE-1 AP                    | SegaEmu                      |
| `InputDeviceConfiguration.cs`   | Configuration des périphériques                  | SegaEmu                      |

Aucun des périphériques complets ci-dessus ne doit rester dans `Chips` sous prétexte qu'il contient de l'électronique.

# **2. Arborescence cible dans SegaEmu**

Je propose de créer un dossier matériel commun dans SegaEmu, au même niveau que `Boards`, `Buses` et `Machines`. Les périphériques sont partagés entre plusieurs consoles et ne doivent pas être dupliqués.

```
src/RetroMediaLab.Emulation.Sega/
└── Emulators/SegaEmu/
    └── Hardware/
        └── Input/
            ├── Constants/
            │   ├── Sega.Input.Constants.cs
            │   └── Sega.Input.Diagnostics.cs
            ├── Contracts/
            │   ├── Sega.Input.Device.Configuration.cs
            │   └── Sega.Input.State.cs
            ├── Enums/
            │   ├── Sega.Input.Device.Type.cs
            │   ├── Sega.Input.Port.Type.cs
            │   └── Sega.Input.Buttons.cs
            ├── Interfaces/
            │   └── ISega.Input.Bus.cs
            ├── Services/
            │   ├── Sega.Input.cs
            │   ├── Control/
            │   │   ├── Sega.Input.Initialize.cs
            │   │   ├── Sega.Input.Reset.cs
            │   │   └── Sega.Input.Timing.cs
            │   ├── Ports/
            │   │   ├── Sega.Input.Ports.cs
            │   │   └── Sega.Input.Ports.Binding.cs
            │   └── State/
            │       ├── Sega.Input.Context.cs
            │       ├── Sega.Input.Context.Capture.cs
            │       └── Sega.Input.Context.Restore.cs
            └── Devices/
                ├── Gamepad/
                ├── Activator/
                ├── GraphicBoard/
                ├── Lightgun/
                ├── Mouse/
                ├── Paddle/
                ├── Smash/
                ├── SportsPad/
                ├── TeamPlayer/
                ├── WayPlay/
                ├── MasterTap/
                ├── TerebiOekaki/
                └── Xe1Ap/
```

Les noms proposés suivent la convention à points d'`AGENTS.md`. Le type principal devient `SegaInput`, et non `SegaInputHardware`, puisque sa responsabilité est désormais clairement l'assemblage des entrées.

# **3. Découpage précis des périphériques**

Chaque périphérique doit posséder son propre état et ses méthodes. Il ne faut plus que tous soient des fragments de la même classe `InputHardware`.

Les fichiers suivants sont les destinations proposées :

| Ancien fichier                  | Nouveau fichier    |
| ------------------------------- | ------------------ |
| `InputHardware.Activator.cs`    | `Activator.cs`     |
| `InputHardware.GraphicBoard.cs` | `Graphic.Board.cs` |
| `InputHardware.Mouse.cs`        | `Mouse.cs`         |
| `InputHardware.Paddle.cs`       | `Paddle.cs`        |
| `InputHardware.Smash.cs`        | `Smash.cs`         |
| `InputHardware.Sportspad.cs`    | `Sports.Pad.cs`    |
| `InputHardware.Teamplayer.cs`   | `Team.Player.cs`   |
| `InputHardware.TerebiOekaki.cs` | `Terebi.Oekaki.cs` |
| `InputHardware.Xe1Ap.cs`        | `Xe1Ap.cs`         |

Pour les périphériques simples, ne pas créer artificiellement cinq fichiers par composant. Un fichier contenant son comportement et son état peut suffire.

## **3.1. Gamepad**

Le fichier actuel contient quatre responsabilités distinctes.

```
Devices/
├── Gamepad/
│   ├── Gamepad.cs
│   └── Gamepad.Constants.cs
├── WayPlay/
│   └── Way.Play.cs
└── MasterTap/
    └── Master.Tap.cs
```

Répartition exacte :

| Méthodes actuelles     | Destination                      |
| ---------------------- | -------------------------------- |
| `gamepad_reset`        | `Gamepad.cs`                     |
| `gamepad_refresh`      | `Gamepad.cs`                     |
| `gamepad_end_frame`    | `Gamepad.cs`                     |
| `gamepad_read`         | `Gamepad.cs`                     |
| `gamepad_write`        | `Gamepad.cs`                     |
| `gamepad_1_read/write` | Raccordement des ports           |
| `gamepad_2_read/write` | Raccordement des ports           |
| `wayplay_*`            | `Way.Play.cs`                    |
| `mastertap_*`          | `Master.Tap.cs`                  |
| `jcart_read/write`     | `Cartridge/MdCartridge.JCart.cs` |

Le J-Cart appartient à la cartouche et non au contrôleur E/S de la console.

### **Exemple de séparation de l'état**

**Ancien code :**

```
private sealed class Input_gamepad
{
    public byte State;
    public byte Counter;
    public byte Timeout;
    public uint Latency;
}

private readonly Input_gamepad[] gamepad =
[
    new(), new(), new(), new(),
    new(), new(), new(), new()
];
```

**Architecture proposée :**

```
internal sealed class Gamepad
{
    private byte _state;
    private byte _counter;
    private byte _timeout;
    private uint _latency;

    // Comportement existant :
    // Reset, Refresh, EndFrame, Read, Write.
}
```

L'assemblage `SegaInput` possède ensuite les instances nécessaires et les raccorde aux ports.

Ne pas dupliquer les états entre `Gamepad` et `SegaInput`.

## **3.2. Pistolets optiques**

`InputHardware.Lightgun.cs` contient trois périphériques différents ainsi que des interactions avec le VDP.

```
Devices/
└── Lightgun/
    ├── Light.Gun.cs
    ├── Light.Gun.Constants.cs
    ├── Light.Phaser.cs
    ├── Menacer.cs
    └── Justifier.cs
```

| Méthodes actuelles     | Destination                                        |
| ---------------------- | -------------------------------------------------- |
| `lightgun_reset`       | `Light.Gun.cs`                                     |
| `lightgun_refresh`     | À séparer entre périphérique et raccordement vidéo |
| `phaser_read`          | `Light.Phaser.cs`                                  |
| `phaser_1_read`        | Raccordement port 1                                |
| `phaser_2_read`        | Raccordement port 2                                |
| `menacer_read`         | `Menacer.cs`                                       |
| `justifier_read/write` | `Justifier.cs`                                     |

Les interactions suivantes doivent être conservées dans le raccordement matériel de la machine :

```
_bus.UpdateMainIrq(level);
_bus.HvcLatch;
_bus.VerticalCounter;
_bus.VdpRegisters;
_bus.HorizontalCounterTable;
```

Il ne faut pas que le périphérique connaisse directement les registres internes du VDP ou du Motorola 68000.

Les tables `hc_256` et `hc_320` doivent être comparées aux tables existantes du VDP avant toute mutualisation. Leur équivalence n'est pas encore démontrée.

# **4. Découpage du contrôleur E/S**

C'est la partie la plus importante.

Le fichier `InputHardware.IoController.cs` contient 433 lignes et mélange trois familles de registres ainsi que la sélection des périphériques.

| Méthode actuelle       | Destination                       |
| ---------------------- | --------------------------------- |
| `ConnectExtensionPort` | Assemblage SegaInput              |
| `BindIoPorts`          | `Sega.Input.Ports.Binding.cs`     |
| `dummy_read/write`     | `Sega.Input.Ports.cs`             |
| `io_init`              | `Sega.Input.Initialize.cs`        |
| `io_reset`             | À répartir par famille matérielle |
| `io_68k_read/write`    | Bloc E/S Mega Drive               |
| `io_z80_read/write`    | Bloc E/S SMS                      |
| `io_gg_read/write`     | Bloc E/S Game Gear                |

Dans un premier temps, tant que les références matérielles exactes ne sont pas établies pour chaque révision :

```
Hardware/Input/
└── Services/
    └── Registers/
        ├── Sega.Input.Registers.MegaDrive.cs
        ├── Sega.Input.Registers.MasterSystem.cs
        └── Sega.Input.Registers.GameGear.cs
```

Ces fichiers restent dans SegaEmu. Ils ne prétendent pas représenter des puces autonomes.

## **4.1. Extraction de la véritable puce Mega Drive**

Une fois la correspondance matérielle confirmée avec le YM6046 et les ASIC intégrés des différentes révisions :

```
src/RetroMediaLab.Chips/
└── IO/
    └── Yamaha/
        └── YM6046/
            ├── Constants/
            │   └── Ym6046.Constants.cs
            ├── Interfaces/
            │   └── IYm6046.Port.cs
            └── Services/
                ├── Ym6046.cs
                ├── Control/
                │   └── Ym6046.Reset.cs
                ├── Registers/
                │   ├── Ym6046.Registers.Read.cs
                │   └── Ym6046.Registers.Write.cs
                └── State/
                    └── Ym6046.Context.cs
```

Le YM6046 ne doit contenir ni la configuration des manettes, ni les périphériques, ni la cartographie mémoire de la Mega Drive.

Seuls ses registres, états matériels et signaux doivent y être transférés.

Pour les ASIC intégrant plusieurs fonctions, il faudra réutiliser les blocs communs sans dupliquer leur implémentation.

# **5. Constantes et nomenclature**

Le fichier `InputHardware.Codes.cs` doit être réparti entre les identifiants de périphériques, les types de ports et les constantes propres à chaque périphérique.

**Ancien code :**

```
public const int DEVICE_PAD3B = 0;
public const int DEVICE_PAD6B = 1;
public const int DEVICE_PAD2B = 2;
public const int DEVICE_MOUSE = 3;
public const int DEVICE_LIGHTGUN = 4;
```

**Nouveau code :**

Fichier `Enums/Sega.Input.Device.Type.cs` :

```
internal enum SegaInputDeviceType : byte
{
    Pad3Buttons = 0,
    Pad6Buttons = 1,
    Pad2Buttons = 2,
    Mouse = 3,
    LightGun = 4,
    Paddle = 5,
    SportsPad = 6,
    GraphicBoard = 7,
    Pico = 8,
    TerebiOekaki = 9,
    Xe1Ap = 10,
    Activator = 11,
    Smash = 12,
    None = 255
}
```

Conserver strictement les valeurs numériques actuelles pour préserver les configurations et les sauvegardes.

Réutiliser également les constantes déjà disponibles dans :

```
SegaEmu/Constants/SystemHardware.cs
```

Notamment :

```
SystemHardware.MegaDrive
SystemHardware.MasterSystem
SystemHardware.GameGear
SystemHardware.MegaCd
SystemHardware.CyclesPerLine
SystemHardware.SmsCycleOffset
SystemHardware.IsSixteenBit(hardware)
```

Inutile de redéfinir ces valeurs.

# **6. Raccordements existants à modifier**

J'ai identifié les consommateurs suivants dans SegaEmu :

| Fichier                                     | Modification                         |
| ------------------------------------------- | ------------------------------------ |
| `Boards/SegaBoard.cs`                       | Construction de `SegaInput`          |
| `Buses/SegaBoard.Chip.Wiring.cs`            | Raccordements CPU, VDP, ports        |
| `Functions/InputConfigurationFunctions.cs`  | Configuration des périphériques      |
| `State/SegaBoard.State.cs`                  | Sauvegarde et restauration           |
| `Cartridge/MdCartridge.cs` et ses partials  | J-Cart et périphériques de cartouche |
| `Cartridge/SmsCartridge.cs` et ses partials | Commutation et périphériques         |
| `Services/ManagedCore.Input.cs`             | Transmission des entrées             |
| `Services/ManagedCore.Input.Hardware.cs`    | Correspondance des boutons           |

**Ne pas modifier GenesisPlusGXCS.** Il possède sa propre implémentation et n'entre pas dans ce chantier.

# **7. Contextes et performances**

Le contexte actuel fait **221 octets, version 1**.

Il faut préserver :

- L'ordre et la taille des données sérialisées.
- Les états intermédiaires des périphériques.
- Les compteurs et temporisations des manettes.
- La restauration des raccordements des ports.
- La compatibilité avec les anciennes sauvegardes.
- L'isolation des instances.

Mesurer avant et après :

| Opération                          | Unité  |
| ---------------------------------- | ------ |
| Lecture E/S 68000                  | ns     |
| Écriture E/S 68000                 | ns     |
| Lecture E/S Z80                    | ns     |
| Écriture E/S Z80                   | ns     |
| Lecture manette 3 boutons          | ns     |
| Lecture manette 6 boutons          | ns     |
| Rafraîchissement des périphériques | ns     |
| Capture/restauration du contexte   | ns     |
| Allocations pendant l'émulation    | octets |

En Debug et Release, puis validation des machines concernées avec les moteurs CPU interprétés et dynarec disponibles.

**Le résultat final ne doit plus contenir&#x20;**`Chips/Controllers/Sega/Input`**.**

Cette proposition est fondée sur le code du commit `a382b4b` et les consignes d'`AGENTS.md`. L'arborescence est détaillée, mais les correspondances exactes entre les blocs E/S et les références physiques des ASIC restent à vérifier avant leur extraction dans Chips. Aucun fichier modifié ni commit créé.
## Plan de réalisation

- [ ] A. Préserver une référence avant modification.
  - [ ] Créer `artifacts/Tests_Emulation/Sega/Input/Baseline/{Debug,Release}` : copies ciblées des assemblies originales nécessaires aux comparaisons, sans ajout à Git.
  - [ ] Créer `artifacts/Tests_Emulation/Sega/Input/Benchmarks/Sega.Input.Benchmark.csproj` et `Sega.Input.Benchmark.cs` : lectures/écritures 68K/Z80, pads 3/6 boutons, refresh, capture/restauration, allocations et empreintes des contextes originaux ; mêmes scénarios Debug/Release après déplacement.
- [ ] B. Déplacer et nommer les responsabilités communes.
  - [ ] Déplacer les fichiers `Chips/Controllers/Sega/Input/InputHardware.*.cs` vers `SegaEmu/Hardware/Input/{Services,Constants,Contracts,Devices}` et `Contracts/InputDeviceConfiguration.cs` vers `Contracts/Sega.Input.Device.Configuration.cs`, en renommant InputHardware en SegaInput et IInputBus en ISegaInputBus ; garder les algorithmes et le contexte.
  - [ ] Créer `Interfaces/ISega.Input.Bus.cs`, `Contracts/Sega.Input.State.cs`, `Constants/Sega.Input.Constants.cs`, `Constants/Sega.Input.Diagnostics.cs`, `Enums/Sega.Input.{Device.Type,Port.Type,Buttons}.cs` avec les contrats, valeurs et diagnostics existants, sans valeur matérielle inventée.
- [ ] C. Séparer chaque périphérique et son état, sans duplication.
  - [ ] Créer `SegaEmu/Hardware/Input/Devices/Gamepad/Gamepad.cs` : transférer comportement et état propres, raccorder les entrées partagées sans copie et préserver la sérialisation.
  - [ ] Créer `SegaEmu/Hardware/Input/Devices/Activator/Activator.cs` : transférer comportement et état propres, raccorder les entrées partagées sans copie et préserver la sérialisation.
  - [ ] Créer `SegaEmu/Hardware/Input/Devices/GraphicBoard/Graphic.Board.cs` : transférer comportement et état propres, raccorder les entrées partagées sans copie et préserver la sérialisation.
  - [ ] Créer `SegaEmu/Hardware/Input/Devices/Lightgun/Light.Gun.cs` : transférer comportement et état propres, raccorder les entrées partagées sans copie et préserver la sérialisation.
  - [ ] Créer `SegaEmu/Hardware/Input/Devices/Lightgun/Light.Phaser.cs` : transférer comportement et état propres, raccorder les entrées partagées sans copie et préserver la sérialisation.
  - [ ] Créer `SegaEmu/Hardware/Input/Devices/Lightgun/Menacer.cs` : transférer comportement et état propres, raccorder les entrées partagées sans copie et préserver la sérialisation.
  - [ ] Créer `SegaEmu/Hardware/Input/Devices/Lightgun/Justifier.cs` : transférer comportement et état propres, raccorder les entrées partagées sans copie et préserver la sérialisation.
  - [ ] Créer `SegaEmu/Hardware/Input/Devices/Mouse/Mouse.cs` : transférer comportement et état propres, raccorder les entrées partagées sans copie et préserver la sérialisation.
  - [ ] Créer `SegaEmu/Hardware/Input/Devices/Paddle/Paddle.cs` : transférer comportement et état propres, raccorder les entrées partagées sans copie et préserver la sérialisation.
  - [ ] Créer `SegaEmu/Hardware/Input/Devices/Smash/Smash.cs` : transférer comportement et état propres, raccorder les entrées partagées sans copie et préserver la sérialisation.
  - [ ] Créer `SegaEmu/Hardware/Input/Devices/SportsPad/Sports.Pad.cs` : transférer comportement et état propres, raccorder les entrées partagées sans copie et préserver la sérialisation.
  - [ ] Créer `SegaEmu/Hardware/Input/Devices/TeamPlayer/Team.Player.cs` : transférer comportement et état propres, raccorder les entrées partagées sans copie et préserver la sérialisation.
  - [ ] Créer `SegaEmu/Hardware/Input/Devices/WayPlay/Way.Play.cs` : transférer comportement et état propres, raccorder les entrées partagées sans copie et préserver la sérialisation.
  - [ ] Créer `SegaEmu/Hardware/Input/Devices/MasterTap/Master.Tap.cs` : transférer comportement et état propres, raccorder les entrées partagées sans copie et préserver la sérialisation.
  - [ ] Créer `SegaEmu/Hardware/Input/Devices/TerebiOekaki/Terebi.Oekaki.cs` : transférer comportement et état propres, raccorder les entrées partagées sans copie et préserver la sérialisation.
  - [ ] Créer `SegaEmu/Hardware/Input/Devices/Xe1Ap/Xe1Ap.cs` : transférer comportement et état propres, raccorder les entrées partagées sans copie et préserver la sérialisation.
- [ ] D. Séparer les registres et raccordements matériels.
  - [ ] Créer `Services/Registers/Sega.Input.Registers.{MegaDrive,MasterSystem,GameGear}.cs`, `Services/Ports/Sega.Input.Ports{,.Binding}.cs` et `Services/Control/Sega.Input.{Initialize,Reset,Timing}.cs` : répartir les méthodes existantes sans changer leur ordre.
  - [ ] Modifier `Cartridge/MdCartridge.JCart.cs` : déplacer uniquement le raccordement J-Cart depuis les méthodes gamepad.
  - [ ] Créer `Services/Ports/Sega.Input.Lightgun.Video.cs` : conserver les interactions VDP/IRQ dans le raccordement ; comparer les tables H avec le VDP avant toute mutualisation.
  - [ ] Compléter ce document avec les correspondances matérielles établies ; laisser les registres dans SegaEmu tant que les références de puces ne sont pas prouvées, sans extraction hypothétique YM6046.
- [ ] E. Actualiser les consommateurs et les tests déplacés.
  - [ ] Modifier `SegaEmu/Boards/SegaBoard.cs`, `Buses/SegaBoard.Chip.Wiring.cs`, `Functions/InputConfigurationFunctions.cs`, `State/SegaBoard.State.cs`, `Cartridge/{MdCartridge,SmsCartridge}*.cs` et `Services/ManagedCore.Input*.cs` : références du nouvel assemblage ; GenesisPlusGXCS inchangé.
  - [ ] Déplacer les tests Input de `tests/RetroMediaLab.Chips.Tests/SegaEmu/ReusableChipTests.cs` vers `tests/RetroMediaLab.LocalEmulationTests/Emulation/SegaEmu/Hardware/Input/Sega.Input.Tests.cs` ; conserver les autres tests Chips et actualiser `PointerSensitivityTests.cs`.
  - [ ] Ajouter dans `Sega.Input.Tests.cs` les contrôles autonomes de compatibilité des 221 octets, restauration et isolation manquants à partir des oracles avant déplacement.
- [ ] F. Valider et consolider.
  - [ ] Compléter ce document : résultats fonctionnels, mesures intrinsèques avant/après Debug/Release, validation des machines et moteurs CPU disponibles, limites et absence de dépendance inverse.
  - [ ] Supprimer `Chips/Controllers/Sega/Input` après répartition et compiler les consommateurs concernés ; aucun ancien alias conservé.
  - [ ] Supprimer les sources, binaires et JSON temporaires créés sous `artifacts/Tests_Emulation/Sega/Input` après consolidation, en préservant les références permanentes ; aucun commit automatique.

## Complément fourni — point 18 exclu

# **Audit architectural — Sega Input**

Référence : [`a382b4b`](https://github.com/overthetop78/Retro-Media-Lab/commit/a382b4bb7d5104f4f8543d0686aa2a09c14bf7b0?utm_source=chatgpt.com) — branche `osd-support`.

## **1. Emplacement incorrect**

Dossier actuel :

```
src/RetroMediaLab.Chips/Controllers/Sega/Input/
```

`InputHardware` représente un assemblage de périphériques, de ports E/S, de registres et de raccordements propres aux machines Sega. Ce n'est pas un circuit intégré identifié.

Déplacer l'assemblage vers :

```
src/RetroMediaLab.Emulation.Sega/Emulators/SegaEmu/Hardware/Input/
```

Ne conserver dans `Chips` que les circuits intégrés dont l'identité et les fonctionnalités matérielles sont confirmées.

## **2. Découpage de la classe InputHardware**

La classe actuelle regroupe tous les périphériques dans une seule classe partielle. Les états des souris, manettes, tablettes et pistolets sont centralisés, alors qu'ils appartiennent à des périphériques différents.

Arborescence cible :

```
Hardware/Input/
├── Constants/
│   ├── Sega.Input.Constants.cs
│   └── Sega.Input.Diagnostics.cs
├── Contracts/
│   └── Sega.Input.Device.Configuration.cs
├── Enums/
│   ├── Sega.Input.Device.Type.cs
│   └── Sega.Input.Port.Type.cs
├── Interfaces/
│   └── ISega.Input.Bus.cs
├── Services/
│   ├── Sega.Input.cs
│   ├── Control/
│   │   ├── Sega.Input.Initialize.cs
│   │   ├── Sega.Input.Reset.cs
│   │   └── Sega.Input.Timing.cs
│   ├── Ports/
│   │   ├── Sega.Input.Ports.cs
│   │   └── Sega.Input.Ports.Binding.cs
│   ├── Registers/
│   │   ├── Sega.Input.Registers.MegaDrive.cs
│   │   ├── Sega.Input.Registers.MasterSystem.cs
│   │   └── Sega.Input.Registers.GameGear.cs
│   └── State/
│       ├── Sega.Input.Context.cs
│       ├── Sega.Input.Context.Capture.cs
│       └── Sega.Input.Context.Restore.cs
└── Devices/
    ├── Gamepad.cs
    ├── Activator.cs
    ├── GraphicBoard.cs
    ├── LightGun.cs
    ├── LightPhaser.cs
    ├── Menacer.cs
    ├── Justifier.cs
    ├── Mouse.cs
    ├── Paddle.cs
    ├── Smash.cs
    ├── SportsPad.cs
    ├── TeamPlayer.cs
    ├── WayPlay.cs
    ├── MasterTap.cs
    ├── TerebiOekaki.cs
    └── Xe1Ap.cs
```

Les noms officiels des composants restent intacts. Les points séparent les responsabilités fonctionnelles, pas les mots constituant le nom d'un périphérique.

## **3. Interface et configuration**

### **Ancien fichier&#x20;**`InputHardware.cs`

Extraire `IInputBus` dans `Interfaces/ISega.Input.Bus.cs`.

**Nouveau fichier complet :**

```
namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Hardware.Input;

internal interface ISegaInputBus
{
    uint MainCycles { get; }
    uint Z80Cycles { get; }

    byte Region { get; }
    byte VersionPins { get; }

    int ViewportWidth { get; }
    int ViewportHeight { get; }

    ushort VerticalCounter { get; }
    uint HvcLatch { get; set; }

    bool BootRomMapped { get; }

    ReadOnlyMemory<byte> VdpRegisters { get; }
    ReadOnlyMemory<byte> HorizontalCounterTable { get; }

    void SetPsgPanning(uint cycles, uint panning);
    void SwitchSmsCartridge(byte mode);
    void UpdateMainIrq(uint level);
}
```

### `Contracts/Sega.Input.Device.Configuration.cs`

Remplace `Contracts/InputDeviceConfiguration.cs`.

```
namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Hardware.Input;

internal sealed record SegaInputDeviceConfiguration(
    byte AutomaticPadType = 2,
    byte PrimaryDevice = byte.MaxValue,
    bool AdditionalPads = false);
```

### `Enums/Sega.Input.Device.Type.cs`

Remplace les constantes `DEVICE_*` de `InputHardware.Codes.cs`.

```
namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Hardware.Input;

internal enum SegaInputDeviceType : byte
{
    Pad3Buttons = 0,
    Pad6Buttons = 1,
    Pad2Buttons = 2,
    Mouse = 3,
    LightGun = 4,
    Paddle = 5,
    SportsPad = 6,
    GraphicBoard = 7,
    Pico = 8,
    TerebiOekaki = 9,
    Xe1Ap = 10,
    Activator = 11,
    Smash = 12,
    None = byte.MaxValue
}
```

### `Enums/Sega.Input.Port.Type.cs`

Remplace les constantes `SYSTEM_*`.

```
namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Hardware.Input;

internal enum SegaInputPortType : byte
{
    None = 0,
    Gamepad = 1,
    Mouse = 2,
    Menacer = 3,
    Justifier = 4,
    Xe1Ap = 5,
    Activator = 6,
    LightPhaser = 7,
    Paddle = 8,
    SportsPad = 9,
    GraphicBoard = 10,
    Smash = 11,
    MasterTap = 12,
    TeamPlayer = 13,
    WayPlay = 14
}
```

## **4. Séparation des manettes**

### **Ancien code**

Dans `InputHardware.State.cs` :

```
private sealed class Input_gamepad
{
    public byte State;
    public byte Counter;
    public byte Timeout;
    public uint Latency;
}

private readonly Input_gamepad[] gamepad =
[
    new(), new(), new(), new(),
    new(), new(), new(), new()
];
```

Les méthodes correspondantes se trouvent dans `InputHardware.Gamepad.cs`.

Extraire le comportement de la manette sans les adaptateurs WayPlay, MasterTap et J-Cart.

### **Nouveau fichier&#x20;**`Devices/Gamepad.cs`

```
namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Hardware.Input;

internal sealed class Gamepad
{
    private const byte Th = 0x40;
    private const uint DataMask = 0x3f;
    private const uint ActionMask = 0x30;
    private const uint DirectionMask = 0x03;
    private const uint ExtendedMask = 0x0f;
    private const uint ForcedLowMask = 0x0c;

    private const byte MaximumCounter = 8;
    private const byte CounterIncrement = 2;
    private const byte TimeoutLimit = 25;
    private const uint ReleaseLatency = 172;

    internal byte State;
    internal byte Counter;
    internal byte Timeout;
    internal uint Latency;

    internal void Reset()
    {
        State = Th;
        Counter = 0;
        Timeout = 0;
        Latency = 0;
    }

    internal void Refresh()
    {
        if (Timeout++ > TimeoutLimit)
        {
            Counter = 0;
            Timeout = 0;
        }
    }

    internal void EndFrame(uint cycles)
    {
        Latency = Latency > cycles
            ? Latency - cycles
            : 0;
    }

    internal byte Read(ushort buttons, uint cycles)
    {
        uint data = (uint)State | DataMask;
        uint step = (uint)Counter | (data >> 6);

        if (cycles < Latency)
            step &= ~1u;

        uint pad = buttons;

        switch (step)
        {
            case 4:
                data &= ~(
                    ((pad >> 2) & ActionMask) |
                    ExtendedMask);
                break;

            case 7:
                data &= ~(
                    (pad & ActionMask) |
                    ((pad >> 8) & ExtendedMask));
                break;

            case 6:
                data &= ~((pad >> 2) & ActionMask);
                break;

            default:
                if ((step & 1) != 0)
                {
                    data &= ~(pad & DataMask);
                }
                else
                {
                    data &= ~(
                        (pad & DirectionMask) |
                        ((pad >> 2) & ActionMask) |
                        ForcedLowMask);
                }

                break;
        }

        return unchecked((byte)data);
    }

    internal void Write(
        byte data,
        byte mask,
        SegaInputDeviceType device,
        uint cycles)
    {
        if ((mask & Th) != 0)
        {
            data &= Th;
            Latency = 0;

            if (device == SegaInputDeviceType.Pad6Buttons &&
                Counter < MaximumCounter &&
                data != 0 &&
                State == 0)
            {
                Counter += CounterIncrement;
                Timeout = 0;
            }
        }
        else
        {
            data = Th;

            if (State == 0)
                Latency = unchecked(cycles + ReleaseLatency);
        }

        State = data;
    }
}
```

Les boutons et les cycles sont transmis par l'assemblage. La manette ne dépend plus de `system_hw`, du CPU ou de `InputHardware`.

## **5. Adaptateur Master Tap**

Le comportement est actuellement dupliqué dans `mastertap_1_write()` et `mastertap_2_write()`.

### **Ancien code**

```
private sealed class Input_flipflop
{
    public byte Latch;
    public byte Counter;
}
```

### **Nouveau fichier&#x20;**`Devices/MasterTap.cs`

```
namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Hardware.Input;

internal sealed class MasterTap
{
    private const byte Th = 0x40;
    private const byte ControllerMask = 3;

    internal byte Latch;
    internal byte Counter;

    internal void Reset()
    {
        Latch = 0;
        Counter = 0;
    }

    internal int SelectedController => Counter;

    internal void Write(byte data, byte mask)
    {
        data = (byte)((Latch & ~mask) | (data & mask));

        if ((Latch & Th) != 0 && (data & Th) == 0)
        {
            Counter = (byte)(
                (Counter + 1) & ControllerMask);
        }

        Latch = data;
    }
}
```

Le raccordement choisit la manette `Counter` pour le port A et `Counter + 4` pour le port B.

## **6. Adaptateur WayPlay**

Extraire `wayplay_1_read`, `wayplay_2_read`, `wayplay_1_write` et `wayplay_2_write` de `InputHardware.Gamepad.cs`.

### **Nouveau fichier&#x20;**`Devices/WayPlay.cs`

```
namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Hardware.Input;

internal sealed class WayPlay
{
    private const byte DisabledBit = 4;
    private const byte ControllerMask = 3;
    private const byte SelectionMask = 7;
    private const byte SelectionShift = 4;

    private const byte DisabledResponse = 124;
    private const byte SecondaryResponse = 127;

    internal byte Latch;

    internal bool IsDisabled =>
        (Latch & DisabledBit) != 0;

    internal int SelectedController =>
        Latch & ControllerMask;

    internal void Reset()
    {
        Latch = 0;
    }

    internal byte ReadPrimary(
        Gamepad[] controllers,
        ReadOnlySpan<ushort> buttons,
        uint cycles)
    {
        if (IsDisabled)
            return DisabledResponse;

        return controllers[Latch].Read(
            buttons[Latch], cycles);
    }

    internal byte ReadSecondary()
    {
        return SecondaryResponse;
    }

    internal void WritePrimary(
        Gamepad[] controllers,
        ReadOnlySpan<byte> devices,
        byte data,
        byte mask,
        uint cycles)
    {
        int index = SelectedController;

        controllers[index].Write(
            data,
            mask,
            (SegaInputDeviceType)devices[index],
            cycles);
    }

    internal void WriteSecondary(byte data, byte mask)
    {
        data |= unchecked((byte)~mask);

        if ((data & ControllerMask) == 0)
        {
            Latch = (byte)(
                (data >> SelectionShift) & SelectionMask);
        }
    }
}
```

## **7. Activator**

Extraire l'état `Input_activator` et les méthodes `activator_*`.

### **Nouveau fichier&#x20;**`Devices/Activator.cs`

```
namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Hardware.Input;

internal sealed class Activator
{
    private const byte Th = 0x40;
    private const byte ClockBit = 1;
    private const byte SensorMask = 0x3c;
    private const byte MaximumCounter = 4;
    private const byte InitialResponse = 4;

    internal byte State;
    internal byte Counter;

    internal void Reset()
    {
        State = Th;
        Counter = 0;
    }

    internal byte Read(ushort sensors)
    {
        uint data = unchecked((ushort)~sensors);

        uint result =
            (uint)((State & ClockBit) << 1);

        result |= Counter switch
        {
            0 => InitialResponse,
            1 => (data << 2) & SensorMask,
            2 => (data >> 2) & SensorMask,
            3 => (data >> 6) & SensorMask,
            4 => (data >> 10) & SensorMask,
            _ => 0u
        };

        return (byte)result;
    }

    internal void Write(byte data, byte mask)
    {
        data = (byte)((State & ~mask) | (data & mask));

        int changed = State ^ data;

        if ((changed & Th) != 0)
        {
            Counter = 0;
        }
        else if ((changed & ClockBit) != 0 &&
                 Counter < MaximumCounter)
        {
            Counter++;
        }

        State = data;
    }
}
```

## **8. Paddle Control**

Le périphérique ne doit pas connaître la région globale de la console. L'assemblage lui transmet le mode de fonctionnement approprié.

### **Nouveau fichier&#x20;**`Devices/Paddle.cs`

```
namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Hardware.Input;

internal sealed class Paddle
{
    private const byte Th = 0x40;
    private const byte Tr = 0x20;
    private const byte ButtonMask = 0x10;
    private const byte OutputMask = 0x70;
    private const byte NibbleMask = 0x0f;
    private const byte ToggleDelay = 2;

    internal const short Center = 128;

    internal byte State;
    internal byte Counter;

    internal void Reset()
    {
        State = Th;
        Counter = 0;
    }

    internal byte Read(
        ushort buttons,
        short position,
        bool automaticToggle)
    {
        byte result = unchecked(
            (byte)(~(buttons & ButtonMask) & OutputMask));

        if (automaticToggle)
        {
            if (++Counter > ToggleDelay)
            {
                Counter = 0;
                State ^= Th;
            }
        }

        if ((State & Th) != 0)
        {
            result |= (byte)(
                (position >> 4) & NibbleMask);
        }
        else
        {
            result |= (byte)(position & NibbleMask);
            result &= unchecked((byte)~Tr);
        }

        return result;
    }

    internal void Write(byte data, byte mask)
    {
        State = (byte)((State & ~mask) | (data & mask));
    }
}
```

Le reset de la position analogique à `128` reste dans l'assemblage.

## **9. Sports Pad**

### **Nouveau fichier&#x20;**`Devices/SportsPad.cs`

```
namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Hardware.Input;

internal sealed class SportsPad
{
    private const byte Th = 0x40;
    private const byte ButtonMask = 0x30;
    private const byte OutputMask = 0x70;
    private const byte NibbleMask = 0x0f;
    private const byte PhaseMask = 3;

    internal const short Center = 128;

    internal byte State;
    internal byte Counter;

    internal void Reset()
    {
        State = Th;
        Counter = 0;
    }

    internal byte Read(
        ushort buttons,
        short x,
        short y)
    {
        int result = ~(buttons & ButtonMask) & OutputMask;

        result |= (Counter & PhaseMask) switch
        {
            1 => (x >> 4) & NibbleMask,
            2 => x & NibbleMask,
            3 => (y >> 4) & NibbleMask,
            _ => y & NibbleMask
        };

        return (byte)result;
    }

    internal void Write(byte data, byte mask)
    {
        data = (byte)((State & ~mask) | (data & mask));

        if (((data ^ State) & Th) != 0)
            Counter = unchecked((byte)(Counter + 1));

        State = data;
    }
}
```

## **10. Smash Controller**

Ce périphérique ne possède aucun état interne dans l'implémentation actuelle. Inutile de créer une instance.

### **Nouveau fichier&#x20;**`Devices/Smash.cs`

```
namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Hardware.Input;

internal static class Smash
{
    private const ushort UpLeft = 0x004;
    private const ushort Up = 0x002;
    private const ushort UpRight = 0x001;
    private const ushort Left = 0x020;
    private const ushort Center = 0x010;
    private const ushort Right = 0x008;
    private const ushort DownLeft = 0x100;
    private const ushort Down = 0x080;
    private const ushort DownRight = 0x040;

    private const byte Th = 0x40;
    private const byte IdleResponse = 15;

    internal static byte Read(ushort buttons)
    {
        int data =
            (buttons & Up) != 0 ? 9 :
            (buttons & DownRight) != 0 ? 13 :
            (buttons & Down) != 0 ? 2 :
            (buttons & UpLeft) != 0 ? 6 :
            (buttons & DownLeft) != 0 ? 3 :
            (buttons & Center) != 0 ? 7 :
            (buttons & Left) != 0 ? 10 :
            (buttons & Right) != 0 ? 14 :
            (buttons & UpRight) != 0 ? 11 :
            IdleResponse;

        return (byte)(data | Th);
    }
}
```

## **11. Souris**

L'implémentation actuelle possède un état unique `mouse`, partagé par les deux ports. Les deux ports utilisant une souris se retrouveraient donc sur le même état.

### **Ancien code**

```
private readonly Input_mouse mouse = new();
```

### **Nouveau fichier&#x20;**`Devices/Mouse.cs`

```
namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Hardware.Input;

internal sealed class Mouse
{
    private const byte Th = 0x40;
    private const byte Tr = 0x20;
    private const byte NibbleMask = 0x0f;
    private const byte Identification = 0x0b;
    private const byte LastCounter = 9;
    private const byte WaitDuration = 2;

    internal byte State;
    internal byte Counter;
    internal byte Wait;

    internal void Reset()
    {
        State = Th | Tr;
        Counter = 0;
        Wait = 0;
    }

    internal byte Read(
        ushort buttons,
        short x,
        short y)
    {
        int result = Counter switch
        {
            0 => 0,
            1 => Identification,
            2 or 3 => NibbleMask,
            4 => (x < 0 ? 1 : 0) |
                 (y < 0 ? 2 : 0),
            5 => (buttons >> 4) & NibbleMask,
            6 => (x >> 4) & NibbleMask,
            7 => x & NibbleMask,
            8 => (y >> 4) & NibbleMask,
            9 => y & NibbleMask,
            _ => 0
        };

        if (Wait != 0)
        {
            Wait--;
            result |= (~State & Tr) >> 1;
        }
        else
        {
            result |= (State & Tr) >> 1;
        }

        return (byte)result;
    }

    internal void Write(byte data, byte mask)
    {
        data = (byte)((State & ~mask) | (data & mask));

        int changed = State ^ data;

        if ((changed & Tr) != 0)
        {
            if (Counter > 0 && Counter < LastCounter)
                Counter++;

            Wait = WaitDuration;
        }

        if ((changed & Th) != 0)
            Counter = (byte)((State >> 6) & 1);

        State = data;
    }
}
```

Une instance par port équipé d'une souris. Le numéro de port appartient au raccordement, pas au périphérique.

## **12. Graphic Board**

Même problème que pour la souris : un seul état partagé, alors que les deux ports peuvent être configurés pour ce périphérique.

Autre anomalie : `graphic_board_reset(int port)` initialise systématiquement les coordonnées du port zéro, même lorsque `port` vaut quatre.

### **Nouveau fichier&#x20;**`Devices/GraphicBoard.cs`

```
namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Hardware.Input;

internal sealed class GraphicBoard
{
    private const byte Th = 0x40;
    private const byte Tr = 0x20;
    private const byte IdleState = 0x7f;
    private const byte NibbleMask = 0x0f;
    private const byte PhaseMask = 7;
    private const byte BusyResponse = Th | Tr;

    internal const short Center = 128;

    internal byte State;
    internal byte Counter;

    internal void Reset()
    {
        State = IdleState;
        Counter = 0;
    }

    internal byte Read(
        ushort buttons,
        short x,
        short y)
    {
        if ((State & Tr) != 0)
            return BusyResponse;

        int data = (Counter & PhaseMask) switch
        {
            0 => ~buttons,
            1 or 2 => NibbleMask,
            3 => x >> 4,
            4 => x,
            5 => y >> 4,
            6 => y,
            _ => NibbleMask
        };

        return (byte)(
            (State & ~0x1f) | (data & NibbleMask));
    }

    internal void Write(byte data, byte mask)
    {
        data = (byte)((State & ~mask) | (data & mask));

        int changed = State ^ data;

        if ((changed & Tr) != 0)
            Counter = 0;
        else if ((changed & Th) != 0)
            Counter = unchecked((byte)(Counter + 1));

        State = data;
    }
}
```

### **Correction dans le reset de l'assemblage**

**Ancien code :**

```
new ArrayPointer<short>(input.analog, 0)[0] = 128;
new ArrayPointer<short>(input.analog, 0)[1] = 128;
```

**Nouveau code :**

```
int offset = port * 2;

_analogInputs[offset] = GraphicBoard.Center;
_analogInputs[offset + 1] = GraphicBoard.Center;
```

## **13. Terebi Oekaki**

### **Nouveau fichier&#x20;**`Devices/TerebiOekaki.cs`

```
namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Hardware.Input;

internal sealed class TerebiOekaki
{
    private const ushort BusyBit = 0x8000;
    private const ushort PenReleasedBit = 0x0100;
    private const ushort PenButton = 0x0010;

    internal const short Center = 128;

    internal byte Axis;
    internal byte Busy;

    internal void Reset()
    {
        Axis = 1;
        Busy = 1;
    }

    internal ushort Read(
        ushort buttons,
        short x,
        short y)
    {
        ushort result = unchecked((ushort)(
            (Busy != 0 ? BusyBit : 0) |
            (Axis == 0 ? x : y)));

        if ((buttons & PenButton) == 0)
            result |= PenReleasedBit;

        Busy = 0;

        return result;
    }

    internal void Write(byte data)
    {
        Axis = (byte)((data & 1) ^ 1);
        Busy = 1;
    }
}
```

Le raccordement de cette tablette reste dans le système cartouche correspondant.

## **14. XE-1 AP**

### **Nouveau fichier&#x20;**`Devices/Xe1Ap.cs`

```
namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Hardware.Input;

internal sealed class Xe1Ap
{
    private const byte Th = 0x40;
    private const byte Tr = 0x20;
    private const byte NibbleMask = 0x0f;
    private const byte PhaseBit = 0x10;
    private const byte LastCounter = 11;
    private const byte TransferLatency = 3;

    internal const short Center = 128;

    internal byte State;
    internal byte Counter;
    internal byte Latency;

    internal void Reset()
    {
        State = Th;
        Counter = LastCounter;
        Latency = 0;
    }

    internal byte Read(
        ushort buttons,
        short x,
        short y,
        short z)
    {
        int data = Counter switch
        {
            0 => (~buttons >> 10) & NibbleMask,

            1 => ((~buttons >> 4) & NibbleMask) &
                 ~((buttons >> 6) & 12),

            2 => (x >> 4) & NibbleMask,
            3 => (y >> 4) & NibbleMask,
            4 => 0,
            5 => (z >> 4) & NibbleMask,
            6 => x & NibbleMask,
            7 => y & NibbleMask,
            8 => 0,
            9 => z & NibbleMask,
            11 => (~buttons >> 6) & NibbleMask,
            _ => NibbleMask
        };

        if ((Counter & 1) != 0)
            data |= PhaseBit;

        if (Latency != 0)
        {
            if (Latency > 1)
                data |= Tr;

            Latency--;
        }
        else if (Counter < LastCounter)
        {
            Counter++;
            Latency = TransferLatency;
        }

        return (byte)data;
    }

    internal void Write(byte data, byte mask)
    {
        data = (byte)((State & ~mask) | (data & mask));

        if ((data & Th) == 0 && (State & Th) != 0)
        {
            Counter = 0;
            Latency = TransferLatency;
        }

        State = data;
    }
}
```

## **15. Team Player**

Le compteur peut dépasser la taille de `Table`, qui contient douze octets.

### **Ancien code problématique**

```
uint padnum = (uint)(
    teamplayer[port].Table[counter - 8] >> 4);
```

Aucune vérification lorsque `counter` atteint 20.

### **Nouveau fichier&#x20;**`Devices/TeamPlayer.cs`

```
namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Hardware.Input;

internal sealed class TeamPlayer
{
    private const byte Th = 0x40;
    private const byte Tr = 0x20;
    private const byte NibbleMask = 0x0f;
    private const byte ControllerCount = 4;
    private const byte TableSize = 12;
    private const byte DevicePhase = 4;
    private const byte DataPhase = 8;

    internal byte State;
    internal byte Counter;

    internal readonly byte[] Table =
        new byte[TableSize];

    internal void Initialize(
        int port,
        ReadOnlySpan<byte> devices)
    {
        int index = 0;

        for (int i = 0; i < ControllerCount; i++)
        {
            int pad = port * ControllerCount + i;
            byte encoded = (byte)(pad << 4);

            Table[index++] = encoded;
            Table[index++] = (byte)(encoded | 4);

            if (devices[pad] !=
                (byte)SegaInputDeviceType.Pad3Buttons)
            {
                Table[index++] = (byte)(encoded | 8);
            }
        }
    }

    internal void Reset()
    {
        State = Th | Tr;
        Counter = 0;
    }

    internal byte Read(
        int port,
        ReadOnlySpan<byte> devices,
        ReadOnlySpan<ushort> buttons)
    {
        int handshake = (State & Tr) >> 1;

        if (Counter == 0)
            return (byte)(handshake | 3);

        if (Counter == 1)
            return (byte)(handshake | NibbleMask);

        if (Counter < DevicePhase)
            return (byte)handshake;

        if (Counter < DataPhase)
        {
            int device =
                port * ControllerCount +
                Counter - DevicePhase;

            return (byte)(handshake | devices[device]);
        }

        int index = Counter - DataPhase;

        if ((uint)index >= Table.Length)
            return (byte)(handshake | NibbleMask);

        byte entry = Table[index];
        int pad = entry >> 4;
        int shift = entry & NibbleMask;

        int result = ~(buttons[pad] >> shift) & NibbleMask;

        return (byte)(handshake | result);
    }

    internal void Write(byte data, byte mask)
    {
        byte state = (byte)(
            (State & ~mask) | (data & mask));

        if ((state & Th) != 0)
        {
            Counter = 0;
        }
        else if (((State ^ state) & (Th | Tr)) != 0)
        {
            Counter = unchecked((byte)(Counter + 1));
        }

        State = state;
    }
}
```

La réponse après dépassement de la table est une protection logicielle proposée. Sa valeur matérielle exacte reste à confirmer.

## **16. J-Cart**

Ces méthodes ne doivent plus appartenir à `InputHardware`.

### **Ancien code**

```
public uint jcart_read(uint address)
{
    return (uint)(
        gamepad_read(5) |
        ((gamepad_read(6) & 63) << 8));
}

public void jcart_write(uint address, uint data)
{
    data = (data & 1) << 6;

    gamepad_write(5, (byte)data, 64);
    gamepad_write(6, (byte)data, 64);
}
```

Destination :

```
SegaEmu/Cartridge/MdCartridge.JCart.cs
```

La cartouche doit sélectionner les deux manettes supplémentaires et effectuer les lectures/écritures au travers de `SegaInput`. Ne pas créer de nouvelles instances concurrentes des manettes 5 et 6.

## **17. Contrôleurs E/S**

`InputHardware.IoController.cs` ne représente pas uniquement le YM6046.

Il mélange :

- Les registres E/S Mega Drive.
- Les registres E/S Master System.
- Les registres Game Gear.
- Le changement de cartouche.
- Le verrouillage des compteurs vidéo.
- La sélection des périphériques.
- La configuration stéréo du PSG.

La répartition doit être :

| Code actuel                        | Fichier cible                          |
| ---------------------------------- | -------------------------------------- |
| `BindIoPorts()`                    | `Sega.Input.Ports.Binding.cs`          |
| `ConnectExtensionPort()`           | `Sega.Input.Ports.cs`                  |
| `dummy_read/write()`               | `Sega.Input.Ports.cs`                  |
| `io_init()`                        | `Sega.Input.Initialize.cs`             |
| `io_68k_read/write()`              | `Sega.Input.Registers.MegaDrive.cs`    |
| `io_z80_read/write()`              | `Sega.Input.Registers.MasterSystem.cs` |
| `io_gg_read/write()`               | `Sega.Input.Registers.GameGear.cs`     |
| Branche Mega Drive de `io_reset()` | `Sega.Input.Registers.MegaDrive.cs`    |
| Branche 8 bits de `io_reset()`     | `Sega.Input.Registers.MasterSystem.cs` |

Les fonctions de commutation de cartouche et de configuration du PSG restent des raccordements SegaEmu.

Les véritables blocs de circuits intégrés pourront être extraits vers `Chips/IO/<Fabricant>/<Référence>` uniquement après identification matérielle certaine.

**Réserve :** les classes de périphériques ci-dessus sont des propositions complètes de remplacement de leur comportement local, mais il manque encore le code complet d'assemblage `SegaInput`, les pistolets optiques, les registres E/S, la migration du contexte et les consommateurs. L'ensemble ne constitue donc pas encore un remplacement compilable des 20 fichiers. Je n'ai modifié aucun fichier du dépôt.

### Décisions utilisateur complémentaires

Le contexte devient nouveau et incompatible avec les anciennes sauvegardes ; aucune migration V1 demandée. Les états indépendants des souris et Graphic Board doivent être sauvegardés. La contrainte initiale des 221 octets est donc remplacée explicitement par cette décision. Les noms officiels GraphicBoard, LightGun, LightPhaser, SportsPad, TeamPlayer, MasterTap, WayPlay et TerebiOekaki sont conservés sans points entre leurs mots. Les points séparent uniquement les fonctions.

- [ ] Créer `Services/State/Sega.Input.Context{,.Capture,.Restore}.cs` avec un format neuf versionné, rejet des anciens états et sauvegarde des instances réellement actives ; aucun chemin de migration.
- [ ] Créer `Devices/{Gamepad,MasterTap,WayPlay,Activator,Paddle,SportsPad,Smash,Mouse,GraphicBoard,TerebiOekaki,Xe1Ap,TeamPlayer}.cs` depuis les propositions fournies, après comparaison au comportement original ; supprimer leurs anciens fragments partiels une fois les raccordements remplacés.

### Classement des périphériques précisé par utilisateur

- [ ] Déplacer chaque fichier `Hardware/Input/Devices/<Composant>.cs` vers `Devices/<Composant>/Services/<Composant>.cs` ; conserver les noms officiels sans découper leurs mots.
- [ ] Créer uniquement les fichiers nécessaires `Devices/<Composant>/Constants/<Composant>.Constants.cs` avec les constantes déjà présentes, en utilisant des classes partielles sans changer les valeurs ni les traitements.
- [ ] Modifier `Devices/TerebiOekaki/Services/TerebiOekaki.cs` pour rendre explicite la conversion 16 bits déjà effectuée par le cast final et supprimer CS0675 sans changer les bits.

### Mesure intermédiaire et correction du raccordement

Les 30 séquences de lectures avant/après (15 systèmes sur chaque port) sont identiques en Debug. Le nouveau contexte fait 226 octets, version 2 : souris, tablettes et phases des Light Phaser indépendantes, sans lecture des anciens formats. Première comparaison manettes Debug : 13,85 → 18,50 ns (3 boutons), 14,33 → 19,35 ns (6 boutons). Le raccordement fournit inutilement les cycles même lorsque Latency vaut zéro ; Write lit également les cycles hors du seul cas qui les utilise.

- [ ] Modifier `Services/Ports/Sega.Input.Devices.Binding.cs` et `Devices/Gamepad/Constants/Gamepad.Constants.cs` : ne récupérer les cycles que pour une latence active en lecture ou un relâchement TH nécessitant une échéance en écriture ; conserver le comportement du composant autonome. Vérifier les séquences et remesurer en Debug/Release.

### Identification matérielle établie

Le manuel Sega Mega Drive PAL-G, août 1992, Rev. A, liste IC5 de la VA4 comme Yamaha YM6046 / 315-5309 (page imprimée 84, page PDF 89). Source primaire : https://device.report/m/8482e9ad37ff275d1a0436f7b149e7798805fce706f321422dba29bfa063a2ac.pdf#page=90 . Le manuel Genesis II / Mega Drive II, juin 1993, présente également un bloc YM6046 dans le FC1004 : https://segaretro.org/images/a/af/Sega_Service_Manual_-_Genesis_II_-_Mega_Drive_II_%28PAL%29_-_001_-_June_1993.pdf#page=21 . On peut donc extraire le bloc registres/ports existant sans attribuer un nouvel ASIC hypothétique aux autres révisions. La configuration des pins de version et la présence du Mega-CD restent dans SegaEmu.

- [ ] Créer `src/RetroMediaLab.Chips/IO/Yamaha/YM6046/{Constants/Ym6046.Constants.cs,Interfaces/IYm6046.Port.cs,Services/Ym6046.cs,Services/Control/Ym6046.Reset.cs,Services/Registers/Ym6046.Registers.Read.cs,Services/Registers/Ym6046.Registers.Write.cs,Services/State/Ym6046.Context.cs}` : extraire uniquement le registre existant et ses signaux de ports, sauvegarde 16 octets, erreurs génériques, aucun périphérique ni connaissance machine ; partager le stockage au raccordement sans copie active supplémentaire.
- [ ] Modifier `Hardware/Input/Services/{Sega.Input.cs,Ports/Sega.Input.Ports.cs,Ports/Sega.Input.Ports.Binding.cs,Registers/Sega.Input.Registers.MegaDrive.cs}` : raccorder les callbacks une seule fois au binding, réutiliser le bloc YM6046 sans appel indirect supplémentaire par instruction, calculer les pins dans SegaEmu.
- [ ] Créer `tests/RetroMediaLab.Chips.Tests/IO/Yamaha/YM6046/Ym6046.Tests.cs` : registres, masques, callback de port, contexte et isolation autonomes ; mesurer le raccordement avant/après avec le banc existant.

### Vérification vidéo et validation machine ciblée

Les tables de visée contiennent 171/210 positions, les tables VDP 3 420 entrées indexées en cycles. Ce ne sont pas des tableaux interchangeables ; aucune mutualisation brute ni dépendance VDP ajoutée aux périphériques. Les interactions de latch et IRQ restent dans Sega.Input.Lightgun.Video.cs.

- [ ] Modifier `tests/RetroMediaLab.LocalEmulationTests/Emulation/Sega/SegaEmu/MachineIntegrationTests.cs` : réutiliser le test existant de programme embarqué, capture/restauration et PCM dans les deux moteurs CPU ; inclure Mega Drive II et Mega-CD I/II sans créer un autre banc ni des fichiers externes.
- [ ] Compléter ce document avec les tests machine ciblés et les mesures intrinsèques finales ; ne pas présenter cette validation synthétique comme un benchmark FPS de jeux.

### Nommage des consommateurs touchés

- [ ] Renommer les fichiers modifiés `Boards/SegaBoard.cs` → `Sega.Board.cs`, `Buses/SegaBoard.Chip.Wiring.cs` → `Sega.Board.Chip.Wiring.cs`, `Functions/InputConfigurationFunctions.cs` → `Sega.Input.Configuration.Functions.cs`, `State/SegaBoard.State.cs` → `Sega.Board.State.cs`, `Cartridge/MdCartridge.cs` → `Md.Cartridge.cs`, `Cartridge/SmsCartridge.cs` → `Sms.Cartridge.cs` et `Cartridge/MdCartridge.JCart.cs` → `Md.Cartridge.JCart.cs` ; conserver les types et les références C# existants hors renommages déjà demandés.
- [ ] Renommer les fichiers de tests touchés en `Sega.Reusable.Chip.Tests.cs`, `Sega.Input.Pointer.Sensitivity.Tests.cs` et `Sega.Machine.Integration.Tests.cs` ; aucun include explicite correspondant dans les projets.
- [ ] Modifier les seuls fichiers Input déplacés pour utiliser les constantes SystemHardware, les noms de dimensions, la version de contexte et les identifiants de périphériques existants, puis appliquer uniquement leur indentation.
