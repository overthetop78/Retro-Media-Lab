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

## Validation complémentaire demandée : BIOS réels, jeux et entrées hôte

Référence de départ : cb7938f0f. Les essais synthétiques précédents ne constituent pas une validation des jeux avec BIOS réels.

- [ ] Préparer la campagne.
  - [x] Compléter ce document avec la matrice machine/jeu/périphérique issue du corpus local, les BIOS utilisés et les limites de couverture.
- [ ] Valider les raccordements hôte.
  - [x] Créer `tests/RetroMediaLab.LocalEmulationTests/Emulation/Sega/SegaEmu/Hardware/Input/Sega.Input.Host.Route.Tests.cs` pour exercer le mapping SDK vers les entrées SegaEmu avec clavier, souris et instantanés de manette ; identifier séparément les contrôles physiques réellement disponibles.
- [ ] Valider les jeux avec les BIOS réels.
  - [ ] Créer un banc temporaire `artifacts/Tests_Machines/Sega/MegaDrive/Benchmarks/Sega.Input.Games.cs` et son projet, réutilisant les API du dépôt, les fichiers de G:\Retro et les BIOS du dossier utilisateur ; libérer chaque cœur dans finally.
  - [ ] Écrire les résultats Debug/Release, interpréteur/dynarec disponibles, dans les sous-dossiers Results des machines concernées ; distinguer démarrage, réaction aux entrées et fonctionnalités non vérifiées en gameplay.
- [ ] Consolider et nettoyer.
  - [ ] Compléter ce document avec les résultats effectifs et les réserves, sans présenter les instantanés injectés comme un essai d'une manette physique.
  - [ ] Supprimer les sources, projets et binaires temporaires de cette campagne après consolidation, en conservant les références nécessaires.

### Matrice de campagne et premier constat de raccordement

Le dossier firmware réel est `C:\Users\overt\AppData\Roaming\Retro Media Lab\Emulation\Machines\sega\Firmware`. Il contient les BIOS SMS, Game Gear, Mega Drive, Mega-CD I/II et 32X. Les fichiers sont lus à leur emplacement, sans BIOS synthétique dans cette campagne.

| Famille | Jeux locaux retenus pour la première passe | Périphériques à contrôler |
|---|---|---|
| SG-1000 / SC-3000 | Safari Hunting, Terebi Oekaki | joystick, clavier SC-3000, tablette Terebi |
| Mark III / Master System I/II | Space Harrier, Missile Defense 3-D | pad, Light Phaser ; rechercher les jeux Paddle/Sports Pad disponibles |
| Game Gear | Lemmings | commandes intégrées |
| Mega Drive I/II | Comix Zone, Lemmings, Body Count, Lethal Enforcers, F-22 Interceptor, Micro Machines 2 | pads 3/6 boutons, souris, Menacer, Justifier, XE-1AP, J-Cart |
| Pico | jeu Pico local | stylet et boutons |
| Mega-CD I/II | Final Fight CD | pad, BIOS réel de la révision/région |
| 32X | Space Harrier | pad, trois BIOS réels |

Cette matrice est un programme de validation, pas une affirmation de compatibilité des jeux avec chaque périphérique. Les chemins exacts, les périphériques effectivement sélectionnés et les résultats doivent être relevés par le banc.

Le contrat public `PeripheralCategory` ne propose actuellement ni Justifier, ni GraphicBoard, ni Smash, ni MasterTap, ni TeamPlayer, ni WayPlay, alors que le moteur Input possède ces protocoles. Leur accessibilité par la configuration utilisateur n'est donc pas établie. Ne pas les présenter comme des périphériques configurables validés. Cette campagne ne doit pas masquer ce manque en sélectionnant uniquement leurs identifiants internes.

## Revue complémentaire utilisateur du commit cb7938f

# **Audit Sega Input —&#x20;**`cb7938f`

Dernier commit : [`cb7938f`](https://github.com/overthetop78/Retro-Media-Lab/commit/cb7938f0f66f12dc8aa127c79578a89aa572b819?utm_source=chatgpt.com) — branche `osd-support`.

La réorganisation est bien présente :

- Suppression de `Chips/Controllers/Sega/Input`.
- Périphériques séparés dans SegaEmu.
- YM6046 extrait dans `Chips/IO/Yamaha/YM6046`.
- Nomenclature et dossiers conformes à l'architecture.

**En revanche, la gestion des commandes entre Emulation et SegaEmu est encore incomplète.** Plusieurs périphériques implémentés ne sont pas correctement exposés ou alimentés.

## **1. Catalogue des périphériques incomplet**

Fichier :

```
src/RetroMediaLab.Emulation.Sega/Common/Machines/Common/Dictionaries/ControllerCatalog.cs
```

Pour la Master System et la Mark III, le catalogue actuel ne propose que :

```
PeripheralCategory.SegaMasterSystemController,
PeripheralCategory.SegaControlStick,
PeripheralCategory.SegaLightPhaser
```

Pourtant, SegaEmu implémente également le Paddle Control, le Sports Pad, la Graphic Board et le Master Tap.

À l'inverse, le Sports Pad et le Paddle Control figurent dans le catalogue Mega Drive.

Il faut aligner le catalogue sur les périphériques réellement compatibles avec chaque machine et chaque port. Un périphérique implémenté dans SegaEmu mais impossible à sélectionner dans Emulation reste inutilisable normalement.

## **2. Activator : aucune commande n'est transmise**

Fichier :

```
SegaEmu/Services/ManagedCore.Input.Hardware.cs
```

La méthode `osd_input_update_internal_bitmasks()` possède un `switch` sur `SegaInputDeviceType`.

Il existe des traitements pour les manettes, la souris, les pistolets, le Paddle, le Sports Pad, le Pico, les tablettes, le XE-1 AP et le Smash.

**Mais aucun&#x20;**`case SegaInputDeviceType.Activator`**.**

Le périphérique est sélectionnable et son protocole est implémenté, mais ses seize zones restent à zéro pendant l'émulation.

Les commandes à exposer sont :

```
internal static class ActivatorCommandIds
{
    internal const string Zone1Lower = "Activator.Zone1.Lower";
    internal const string Zone1Upper = "Activator.Zone1.Upper";
    internal const string Zone2Lower = "Activator.Zone2.Lower";
    internal const string Zone2Upper = "Activator.Zone2.Upper";
    internal const string Zone3Lower = "Activator.Zone3.Lower";
    internal const string Zone3Upper = "Activator.Zone3.Upper";
    internal const string Zone4Lower = "Activator.Zone4.Lower";
    internal const string Zone4Upper = "Activator.Zone4.Upper";
    internal const string Zone5Lower = "Activator.Zone5.Lower";
    internal const string Zone5Upper = "Activator.Zone5.Upper";
    internal const string Zone6Lower = "Activator.Zone6.Lower";
    internal const string Zone6Upper = "Activator.Zone6.Upper";
    internal const string Zone7Lower = "Activator.Zone7.Lower";
    internal const string Zone7Upper = "Activator.Zone7.Upper";
    internal const string Zone8Lower = "Activator.Zone8.Lower";
    internal const string Zone8Upper = "Activator.Zone8.Upper";
}
```

Fichier proposé :

```
Common/Machines/Common/Constants/Activator.Command.Ids.cs
```

Ces identifiants sont propres au périphérique émulé. Ils ne doivent désigner aucune touche ni aucun bouton du matériel hôte.

Il faut ensuite raccorder les seize commandes au masque de 16 bits déjà attendu par `Activator.Read(ushort sensors)`.

## **3. Multijoueur limité à quatre joueurs**

Fichier :

```
Common/Machines/Common/Functions/InputFunctions.Snapshot.cs
```

**Code actuel :**

```
var result = new EmulationControllerState[4];

for (var port = 0; port < result.Length; port++)
```

SegaInput possède huit emplacements de périphériques. Deux Team Player ou deux Master Tap peuvent donc nécessiter huit joueurs.

Le projecteur actuel supprime les entrées des joueurs 5 à 8.

La taille du tableau doit être déterminée par les périphériques émulés et leur topologie, en réutilisant les contrats d'Emulation. Ne pas simplement imposer huit joueurs à toutes les machines Sega, notamment la Dreamcast et la Saturn.

## **4. Souris, tablettes et pistolets : entrées toujours partagées**

Les périphériques possèdent maintenant des états matériels indépendants. En revanche, leur alimentation par `ManagedCore.Input.cs` reste commune.

**Code actuel dans&#x20;**`PollInputs()`**&#x20;:**

```
_relativePointerX[port] = ScaleRelativePointer(
    _polledInput.Pointer.DeltaX,
    sensitivity,
    ref _relativeRemainderX[port]);

_relativePointerY[port] = ScaleRelativePointer(
    _polledInput.Pointer.DeltaY,
    sensitivity,
    ref _relativeRemainderY[port]);
```

Tous les ports reçoivent le déplacement du même pointeur.

Même problème dans `ReadHostInput()` :

```
2 => Bool(snapshot.Pointer.Left),
3 => Bool(snapshot.Pointer.Right),
6 => Bool(snapshot.Pointer.Middle),
```

Les boutons sont communs à tous les périphériques.

**L'indépendance des souris et des tablettes est donc corrigée dans leur protocole, mais pas dans la transmission des commandes.**

Il faut que chaque périphérique émulé dispose de ses propres commandes et valeurs, résolues par le système d'affectation existant.

Le contrat `EmulationControllerState` possède déjà :

```
public EmulationControllerControls Controls { get; init; }
    = EmulationControllerControls.Empty;
```

Il faut examiner et réutiliser ce contrat pour les commandes supplémentaires plutôt que créer un nouveau système de gestion des entrées.

## **5. Pico : commandes liées artificiellement à la souris**

Fichier : `ManagedCore.Input.Hardware.cs`.

**Code actuel :**

```
// Hold the middle mouse button to use the storyware surface above the pad.
if (ReadHostInput((uint)player, 2, 0, 6) != 0)
    input_analog[i * 2 + 1] += 252;
```

Ce comportement doit correspondre à une commande du Pico émulé, et non au bouton central d'une souris.

Le Pico doit exposer ses propres commandes :

- Position du stylet X/Y.
- Appui du stylet.
- Bouton rouge.
- Page précédente et suivante.
- Sélection de la surface Storyware.
- Directions.

L'utilisateur doit pouvoir affecter librement chacune de ces commandes.

## **6. Pistolets optiques : risque d'accès hors tableau**

Fichier :

```
Hardware/Input/Services/Ports/Sega.Input.Lightgun.Video.cs
```

**Code actuel :**

```
hvc_latch |= (uint)hc_320[
    ((x / 2) + input.x_offset) % 210];
```

Même problème pour `hc_256`.

En C#, le modulo d'un nombre négatif peut être négatif. Une coordonnée hors écran ou un décalage négatif peut donc provoquer une `IndexOutOfRangeException`.

**Correction minimale :**

```
private static int WrapCounterIndex(int value, int length)
{
    int index = value % length;
    return index < 0 ? index + length : index;
}
```

Puis remplacer les deux accès par :

```
int position = (x / 2) + input.x_offset;

if ((reg[12] & 1) != 0)
{
    hvc_latch |= hc_320[
        WrapCounterIndex(position, hc_320.Length)];
}
else
{
    hvc_latch |= hc_256[
        WrapCounterIndex(position, hc_256.Length)];
}
```

Il faut également distinguer une position hors écran d'un compteur horizontal qui boucle : un tir hors écran ne doit pas produire artificiellement une détection valide.

## **7. Réutiliser les contrats d'Emulation existants**

Le contrat adapté existe effectivement :

```
src/RetroMediaLab.Emulation/Contracts/EmulationControllerControls.cs
```

```
public sealed class EmulationControllerControls :
    IReadOnlyDictionary<string, float>,
    IEquatable<EmulationControllerControls>
```

Il permet de transmettre des commandes nommées avec leurs valeurs numériques.

Il faut l'utiliser pour les périphériques spécialisés, notamment l'Activator, le Smash Controller, les tablettes et les pistolets.

### **Problème actuel**

Dans `InputFunctions.Snapshot.cs`, la projection repose essentiellement sur :

```
uint buttons = 0;
```

Puis sur les identifiants génériques de `InputSnapshotDictionary.ButtonIndexes`.

Les commandes spécifiques aux périphériques ne sont pas projetées dans `Controls`.

### **Exemple de raccordement pour Activator**

Dans `InputFunctions.Snapshot.cs`, ajouter la projection des commandes spécifiques en réutilisant le résolveur existant :

```
private static EmulationControllerControls MapDeviceControls(
    IReadOnlyDictionary<string, string> mappings,
    EmulationControllerState source,
    IReadOnlyList<EmulationControllerState> physical,
    IReadOnlySet<EmulationKey> keys,
    IReadOnlyDictionary<string, bool> physicalMouse)
{
    var values = new Dictionary<string, float>(
        StringComparer.OrdinalIgnoreCase);

    foreach (var mapping in mappings)
    {
        if (string.IsNullOrWhiteSpace(mapping.Key) ||
            string.IsNullOrWhiteSpace(mapping.Value))
            continue;

        var controller =
            EmulationSdk.InputProcessing.ResolveSourceController(
                mapping.Value, physical, source);

        values[mapping.Key] =
            EmulationSdk.InputProcessing.InputSourcePressure(
                mapping.Value,
                controller,
                physical,
                keys,
                physicalMouse);
    }

    return new EmulationControllerControls(values);
}
```

Utiliser cette projection pour les commandes spécialisées, sans imposer de dictionnaire supplémentaire aux manettes standards lorsque cela n'est pas nécessaire.

Les seize identifiants Activator précédemment définis doivent être déclarés dans `DigitalControllerDefinitions()` de `InputFunctions.Settings.cs`.

SegaEmu récupère ensuite les valeurs déjà affectées, sans connaître leur provenance physique.

## **8. Périphériques absents de&#x20;**`PeripheralCategory`

Fichier :

```
Common/Machines/Common/Enums/ControllerEnums.cs
```

Les catégories suivantes n'existent actuellement pas :

```
SegaJustifier,
SegaGraphicBoard,
SegaSmashController,
SegaTeamPlayer,
SegaMasterTap,
SegaWayPlay
```

Les ajouter à l'énumération sans modifier les valeurs existantes.

Il faut ensuite les raccorder dans :

- `ControllerCatalog.cs`
- `InputFunctions.Settings.cs`
- `ManagedCore.Input.cs`
- Les fonctions de configuration des ports.

Team Player, Master Tap et WayPlay doivent être traités comme des adaptateurs exposant plusieurs manettes, et non comme de simples manettes supplémentaires.

## **9. Commandes exposées incorrectement**

Dans `InputFunctions.Settings.cs`, les périphériques sans définition spécifique utilisent le cas générique `_`, qui expose des directions et deux boutons Fire.

C'est incorrect pour plusieurs périphériques.

| Périphérique  | Commandes à exposer                             |
| ------------- | ----------------------------------------------- |
| Activator     | 16 zones                                        |
| Mega Mouse    | Déplacements X/Y, gauche, droite, milieu, Start |
| Light Phaser  | Visée X/Y, gâchette                             |
| Menacer       | Visée X/Y, gâchette, boutons auxiliaires        |
| Justifier     | Visée X/Y, gâchette, Start                      |
| Paddle        | Axe, bouton                                     |
| Sports Pad    | Axes X/Y, boutons 1/2                           |
| Graphic Board | Axes X/Y, Pen, DO, Menu                         |
| Smash         | 9 zones                                         |
| Terebi Oekaki | Axes X/Y, stylet                                |
| XE-1 AP       | Axes X/Y/Z et boutons spécifiques               |

Les commandes doivent correspondre au matériel émulé et être exposées par les contrats existants `InputBindingDefinition` et `EmulationControllerPort`.

## **10. YM6046**

L'architecture de la puce est correcte.

| Élément                        | État    |
| ------------------------------ | ------- |
| Emplacement `IO/Yamaha/YM6046` | Correct |
| Registres par instance         | Correct |
| Ports indépendants             | Correct |
| Callbacks préconnectés         | Correct |
| Dépendance envers SegaEmu      | Aucune  |
| Interpréteur/dynarec propre    | Inutile |

Une petite anomalie subsiste dans `Ym6046.Registers.Write.cs`.

**Ancien code :**

```
if (data != _registers[offset])
{
    _registers[offset] = unchecked((byte)data);

    _writes[offset - FirstControlRegister](
        _registers[offset - ControlRegisterOffset],
        unchecked((byte)data));
}
```

**Nouveau code :**

```
byte value = unchecked((byte)data);

if (value != _registers[offset])
{
    _registers[offset] = value;

    _writes[offset - FirstControlRegister](
        _registers[offset - ControlRegisterOffset],
        value);
}
```

La comparaison doit porter sur la valeur réellement écrite dans le registre 8 bits.

## **Verdict**

**La réorganisation architecturale est bonne, mais le raccordement des périphériques à Emulation n'est pas terminé.**

Les principaux défauts sont l'Activator non alimenté, la limitation à quatre joueurs, les périphériques absents du catalogue et les commandes de pointage partagées entre les ports.

Il faut corriger ces problèmes avant de clôturer Sega Input. Les corrections locales fournies n'ont pas été compilées ; la projection des commandes et la topologie multijoueur nécessitent encore un raccordement complet dans les consommateurs existants. Aucun fichier modifié.

### Réalisation des corrections avant validation réelle des périphériques

Les neuf tests de raccordement ajoutés passent en Debug ; ils couvrent le clavier, la sélection d'une manette hôte, le pointage et le relâchement. Ils ne couvrent pas encore les défauts de la revue complémentaire.

- [ ] Compléter le contrat et le catalogue Sega.
  - [ ] Modifier `Common/Machines/Common/Enums/ControllerEnums.cs` sans renuméroter les catégories existantes et `Dictionaries/ControllerCatalog.cs` pour exposer les périphériques et adaptateurs compatibles.
  - [ ] Créer les constantes de commandes spécialisées dans `Common/Machines/Common/Constants` et modifier `Functions/InputFunctions.Settings.cs` pour exposer leurs commandes propres et la topologie des adaptateurs.
  - [ ] Compléter les ressources de localisation existantes dans toutes les langues, avec Argos, et conserver les noms invariants dans la base commune.
- [ ] Raccorder les valeurs affectées aux périphériques.
  - [ ] Modifier `Functions/InputFunctions.Snapshot.cs` pour projeter les commandes spécifiques dans `EmulationControllerControls` et dimensionner les joueurs suivant la topologie.
  - [ ] Modifier `Services/ManagedCore.Input.cs` et `Services/ManagedCore.Input.Hardware.cs` pour consommer les commandes par joueur, gérer Activator et Pico, et raccorder les catégories manquantes sans connaissance de la source hôte.
  - [ ] Modifier `Hardware/Input/Services/Ports/Sega.Input.Lightgun.Video.cs` pour sécuriser les indices et distinguer un tir hors écran.
  - [ ] Modifier `Chips/IO/Yamaha/YM6046/Services/Registers/Ym6046.Registers.Write.cs` pour comparer les valeurs tronquées à huit bits.
- [ ] Valider les corrections.
  - [ ] Compléter `Sega.Input.Host.Route.Tests.cs` et `Ym6046.Tests.cs` avec les contrôles ciblés des commandes, de l'indépendance des ports, des adaptateurs et des écritures huit bits.
  - [ ] Consigner dans ce document les résultats Debug/Release, puis reprendre la campagne de jeux/BIOS réels prévue ci-dessus.

Sous-actions de raccordement nécessaires, avant les actions restantes :
- [ ] Créer `Common/Machines/Common/Functions/Sega.Input.Topology.cs` : décrire les ports physiques et les prises de manettes des adaptateurs avec les contrats EmulationControllerPort existants ; ne pas étendre Saturn/Dreamcast à huit joueurs.
- [ ] Modifier `Common/Functions/ControllerFunctions.cs` et `Common/Interfaces/IEmulatorAdapter.cs` pour annoncer cette topologie uniquement pour SegaEmu.
- [ ] Modifier `Common/Machines/Common/Functions/InputFunctions.Visuals.cs` uniquement pour les noms invariants des nouvelles références matérielles.
- [ ] Renommer les fichiers modifiés qui ne respectent pas les points (`ControllerEnums`, `ControllerCatalog`, `ControllerFunctions`, `IEmulatorAdapter`, `InputFunctions.*`, `ManagedCore.Input*`) et vérifier leurs consommateurs.
- [ ] Créer `Common/Machines/Common/Constants/Sega.Input.Commands.cs` et `Functions/Sega.Input.Commands.cs` pour centraliser les identifiants, les noms officiels invariants et les définitions de commandes spécialisées réutilisées par le projecteur et le cœur.
- [ ] Créer `Services/Managed.Core.Input.Commands.cs` et `Constants/Sega.Input.Commands.Constants.cs` pour traduire les commandes affectées par joueur en valeurs matérielles, sans résolution de source hôte dans les périphériques.
- [ ] Modifier `Services/Managed.Core.Options.cs` et `Boards/SegaBoard.Configuration.cs` pour appliquer la topologie au démarrage et lors des changements de périphériques.

Priorité utilisateur : reprendre les traductions, sans traduire les invariants.
- [x] Modifier `Functions/Sega.Input.Commands.cs` pour réutiliser les ressources communes des directions/boutons de souris et déclarer les marquages matériels comme invariants.
- [x] Supprimer des seuls ajouts `Resources/*/Controller.resx` les traductions redondantes des directions, boutons de souris et marquages invariants ; retraduire avec Argos les libellés descriptifs nouveaux, puis vérifier le français et la couverture de toutes les langues.

### Compléments utilisateur : références existantes, extensions et boutons intégrés

- [ ] Compléter ce document avec la comparaison aux mécanismes Sony (SwanStation/Pcee2, nombre de joueurs, commandes par contrôleur) et AcornEmu (pointeurs sur connecteur d'extension).
- [ ] Compléter les tests de raccordement pour les commandes intégrées Game Gear et Pause des profils SG-1000/Mark III/Master System ; conserver les actions Reset/Power distinctes.
- [ ] Vérifier les extensions hors ports manettes dans les réglages déjà existants (`CartridgeStackFunctions`, Mega-CD, 32X, Terebi Oekaki) ; ne pas les convertir en périphériques branchés sur les ports manettes.

Constat de comparaison : SwanStation expose 2/5/8 joueurs selon le multitap, Sony projette les commandes nommées dans EmulationControllerControls et Pcee2 distingue explicitement les ports USB des ports de manettes. AcornEmu décrit séparément la connexion d'une souris au User Port et ses associations de commandes. La topologie Sega doit distinguer les connecteurs physiques, les prises des adaptateurs et les joueurs projetés. Les extensions cartouche/bus restent dans les réglages d'extension existants.
- [ ] Modifier puis renommer `Contracts/InputContracts.cs` en `Input.Contracts.cs` : ajouter les associations d'axes du pointeur selon le champ MouseBindings déjà utilisé par Acorn, sans doubler l'association existante du stylet Terebi.
- [ ] Modifier `Input.Settings.cs`, `Input.Snapshot.cs` et `Controller.Catalog.cs` pour exposer la tablette Terebi dans les commandes de pointage de l'extension cartouche, pas comme un appareil branché sur une prise manette.
- [ ] Modifier `Sega.Machine.Integration.Tests.cs` pour vérifier l'association du stylet parmi les nouvelles définitions d'axes ; conserver ses assertions de sauvegarde et d'affectation.
- [ ] Corriger la normalisation signée des axes dans `Input.Snapshot.cs` : -32768 doit donner exactement -1, sans modifier l'oracle des tests.
- [ ] Modifier puis renommer `PicoIntegrationTests.cs` en `Pico.Integration.Tests.cs` : faire passer ses entrées physiques par les associations nommées Pico du contrat commun, conserver toutes les attentes sur les registres et la consommation des événements de page.
- [ ] Écrire des états invités communs `artifacts/Tests_Machines/Sega/<Machine>/References/Input.<Jeu>.Reference.state` avec les vrais BIOS, puis les réutiliser en Debug/Release et interpréteur/natif pour réduire les redémarrages et comparer les mêmes situations. Ces références de tests restent dans leur dossier ; ne pas les supprimer avec les sources temporaires.
- [ ] Créer temporairement `tests/RetroMediaLab.LocalEmulationTests/Emulation/Sega/SegaEmu/Hardware/Input/Sega.Input.GameInput.Probe.Tests.cs` pour consulter les périphériques via GameInputControllerReader déjà présent, sans modifier les affectations, et consigner le constat directement dans ce document, sans créer de catégorie artifacts supplémentaire ; arrêter et attendre le worker GameInput dans finally.
- [ ] Supprimer ce test matériel temporaire et son résultat brut après consolidation du constat dans ce document ; ne supprimer aucun test permanent.

### Reprise imposée de la validation des jeux

Les captures précédentes de cette campagne ont été supprimées à la demande de l'utilisateur : elles ne constituent pas une validation du gameplay. Refaire chaque machine et les périphériques émulés avec une scène de jeu réellement affichée, pas un écran noir, logo ou menu. Utiliser sur Master System les BIOS avec jeu intégré et vérifier également le lancement d'une cartouche insérée. Les résultats purement synthétiques et les contrôles de restauration restent distincts de cette validation visuelle.

- [x] Supprimer les anciennes captures `Input.<Cas>.*.png` de cette seule campagne dans les dossiers Captures des machines Sega concernées.
- [ ] Modifier le banc `Sega.Input.Games.cs` pour préparer et inspecter les scènes de gameplay avant les comparaisons, en réutilisant les mêmes états invités avec les vrais BIOS.
- [ ] Remplacer les références initiales de cette campagne par les scènes de gameplay correspondantes après confirmation visuelle, puis produire de nouvelles captures et résultats par configuration.

Rectification utilisateur : supprimer les captures de toutes les machines sous `artifacts/Tests_Machines/**/Captures`, pas uniquement celles de Sega Input. Cette suppression des contenus des dossiers Captures a été exécutée ; les sauvegardes situées dans References ne sont pas concernées.
- [ ] Corriger le catalogue suivant la référence du Smash Controller : `Whac-a-Critter` est un jeu Mega Drive ; retirer Smash des choix Master System et l'exposer sur Mega Drive. Références : documentation Genesis Plus GX et recherche du logiciel local Whac-a-Critter.
- [ ] Ajouter les cas réels Graphic Board (prototype local), Whac-a-Critter et BIOS Master System à jeu intégré au banc existant, sans inventer de compatibilité pour un logiciel absent.

Constat GameInput : le lecteur existant reconnaît Xbox Series X Controller, VID/PID 045E:0B12, modèle XboxSeries ; un état de manette est disponible, avec six axes et dix-huit boutons annoncés. Les commandes étaient au repos lors de cette lecture. Aucune affectation persistante n'a été créée ou modifiée. Le worker a été arrêté et attendu dans finally.

Référence de gameplay Sonic : Green Hill Zone Act 1, TIME 0:02 ; déplacement et saut confirmés visuellement après les commandes Right + Z. La capture de réponse montre Sonic en boule au-dessus du sol. Les logos et menus ne sont pas utilisés comme preuves de gameplay.

Références de comparaison externes : documentation Genesis Plus GX, https://docs.libretro.com/library/genesis_plus_gx/ ; prise cartouche Terebi versus prise manette Graphic Board v2, https://www.smspower.org/Articles/TerebiOekaki et https://www.smspower.org/forums/15039-UnreleasedSegaGraphicBoardV20 . Master Tap est un adaptateur non officiel, pris en charge par le homebrew Boom ; ne pas lui attribuer arbitrairement un jeu commercial sans support démontré.

### Récupération des captures de gameplay supprimées par erreur
- [ ] Modifier `artifacts/Tests_Machines/Sega/MegaDrive/Benchmarks/Sega.Input.Games.cs` pour charger explicitement une référence vérifiée en mode interactif et régénérer son PNG, sans remplacer la sauvegarde.
- [ ] Recréer `Captures/Input.<Cas>.Gameplay.png` pour les quatre références de gameplay déjà validées (Sonic, Safari SG-1000/SC-3000, Lemmings Game Gear), puis vérifier les images produites.

### Nouvelle reprise demandée
- [ ] Supprimer les anciens fichiers `artifacts/Tests_Machines/**/Results/*` avant les nouveaux essais.
- [ ] Refaire les essais des jeux et produire de nouvelles captures de gameplay, en conservant les nouveaux résultats et les nouvelles images.
- [ ] Modifier le banc `Sega.Input.Games.cs` pour enregistrer plusieurs instants de gameplay par jeu, avant et après les actions testées ; vérifier visuellement chaque capture.

### Ordre de validation demandé : une machine à la fois
- [ ] SG-1000
  - [x] Recréer plusieurs captures `artifacts/Tests_Machines/Sega/SG1000/Captures/Input.Sg1000.Safari.Pad.*.png` montrant la scène et la réponse aux commandes de la manette dans Safari Hunting.
  - [x] Recréer plusieurs captures `artifacts/Tests_Machines/Sega/SG1000/Captures/Input.Sg1000.Terebi.*.png` montrant le dessin avec la tablette dans Terebi Oekaki.
  - [x] Écrire les résultats Debug/Release et interpréteur/natif réellement disponibles dans `SG1000/Results`, puis consigner les vérifications dans ce document avant de passer à SC-3000.

Choix matériel utilisateur : utiliser désormais la manette Xbox One Turtle Beach pour la lecture GameInput, et non la Xbox Series sur piles. Ne pas modifier les affectations persistantes.
- [ ] Consigner dans ce document la détection de la Turtle Beach par le lecteur GameInput existant, sans conserver d'identifiant personnel ni changer les profils utilisateur.

Détection Turtle Beach vérifiée : GameInput retourne Xbox Rematch Core Wired Controller- Black, VID/PID 10F5:7122, modèle XboxRematchCore, avec un état lisible. La Xbox Series reste également détectée ; elle n'est plus la référence demandée pour les contrôles hôte. Aucun profil ni association persistante modifié. Le test de lecture s'est terminé avec arrêt du worker dans finally. Cette détection ne prouve pas à elle seule une action physique dans un jeu.

### SG-1000 — nouvelle validation depuis les scènes actives

Safari Hunting : trois instants inspectés visuellement (position initiale, déplacement à droite avec tir, déplacement vers le haut avec tir). Terebi Oekaki : surface active puis deux traits successifs inspectés visuellement. Les captures sont dans SG1000/Captures ; aucune capture de logo n'est conservée comme preuve.

120 images mesurées depuis la même référence par jeu, entrées neutres puis séquence identique de commandes. Mesures indicatives d'un passage, sans référence avant/après ni gain revendiqué :

| Jeu | Debug interpréteur | Debug blocs dynamiques | Release interpréteur | Release blocs dynamiques |
| --- | ---: | ---: | ---: | ---: |
| Safari Hunting | 215,74 FPS | 332,12 FPS | 1824,57 FPS | 2172,02 FPS |
| Terebi Oekaki | 216,30 FPS | 227,70 FPS | 1438,25 FPS | 561,14 FPS |

Pour chaque jeu, cycles (128455200), vidéo et PCM identiques entre les quatre configurations. Les huit contrôles de restauration retrouvent exactement état, vidéo et PCM. La baisse de débit Terebi en Release blocs dynamiques n'est pas attribuée à une modification Input : aucun avant/après ni répétition ne permet cette conclusion. Les options du banc activent UseDynamicBlocks sur le Z80 ; ne pas assimiler cette option à la preuve d'une exécution x64 native.


- [ ] SC-3000
  - [ ] Recréer plusieurs captures `artifacts/Tests_Machines/Sega/SC3000/Captures/Input.Sc3000.Safari.Pad.*.png` avec les déplacements et tirs dans Safari Hunting.
  - [ ] Compléter les résultats `SC3000/Results` et ce document pour les quatre configurations et la restauration ; distinguer la cartouche compatible SG-1000 de la validation du clavier SC-3000.

Complément demandé : couvrir clavier, souris et manette hôte selon les commandes du périphérique, sans imposer la manette à tous les appareils.
- [ ] Ajouter au manifeste `Sega.Input.Games.Cases.json` le BASIC SC-3000 local pour vérifier la saisie effective au clavier en complément de Safari Hunting ; un écran BASIC sera décrit comme test de logiciel clavier, jamais comme gameplay.
- [ ] Modifier le mode interactif de `Sega.Input.Games.cs` pour injecter aussi les mouvements et boutons souris dans le contrat EmulationPointerState existant, sans créer un autre système d'entrée.
- [ ] Produire les captures de saisie SC-3000 et de traits Terebi avec les sources clavier/souris, puis consigner ces contrôles dans ce document.

### SC-3000 — constat de validation
Safari Hunting : scène active, déplacement à droite et tir inspectés visuellement, captures conservées. Depuis la même sauvegarde, 120 images : Debug interpréteur 202,81 FPS, Debug blocs dynamiques 330,40 FPS, Release interpréteur 2556,20 FPS, Release blocs dynamiques 2204,54 FPS. Ce sont des passages indicatifs, sans comparaison avant/après. Les quatre contrôles retrouvent état, vidéo et PCM après restauration.

BASIC Level III Europe (CRC32 5D9F11CA) est bien une référence reconnue par ReadBasicCartridge. Cependant Media/Loading/LoadRom.cs ne classe pas .sc parmi les images huit bits : il sélectionne initialement MegaDrive, inverse les mots, puis applique la machine SC-3000. Le CRC des données chargées ne correspond donc plus à la référence et le BASIC ne démarre pas. Ce fichier est inchangé dans le worktree ; le défaut est distinct des associations Input. Correction proposée : traiter .sc comme .sg avant les transformations du chargement. Autorisation demandée pour cette correction hors du projecteur Input. Aucun écran noir conservé dans Captures.

Rectification après examen du parcours réel : le défaut noir était dans le banc, qui appelait directement Board.Load sans CoreConstants.Definition.PrepareContent. SegaEmu possède déjà ContentFunctions.Prepare pour les cartouches .sc SC-3000 ; aucune correction du chargeur de production n'est nécessaire. L'hypothèse précédente de défaut utilisateur du chargement ne s'applique donc pas au parcours normal.
- [ ] Modifier `Sega.Input.Games.cs` pour appeler la préparation de contenu existante et utiliser un dossier temporaire SC3000/Temporary ; supprimer les copies préparées dans finally.

### Correction de reconnaissance .sc autorisée par l'utilisateur
- [ ] Modifier puis renommer `Media/Loading/LoadRom.cs` en `Media/Loading/Sega.Media.Load.cs` : reconnaître .sc comme image huit bits avant toute permutation de mots ; conserver le choix matériel propre à la machine.
- [ ] Renommer `Constants/ContentConstants.cs` en `Content.Constants.cs`, y nommer l'extension .sc générique et supprimer la constante de copie .sg devenue inutile.
- [ ] Modifier `Constants/Core.Constants.cs` pour enlever la préparation de copie .sc vers .sg, puis supprimer `Functions/ContentFunctions.cs`, uniquement dans SegaEmu.
- [ ] Valider le démarrage direct du BASIC .sc et la saisie clavier, ainsi que l'absence de copie intermédiaire, en Debug et Release ; conserver les autres moteurs inchangés.

### Restauration SC-3000 autorisée
- [ ] Modifier puis renommer `Machines/Sc3000/Sc3000Machine.cs` en `Sc3000.Machine.cs` : rétablir la cartographie ROM/RAM BASIC dans RestoreMachineContextMapping après la restauration commune, sans toucher aux autres modèles.
- [ ] Vérifier la saisie effective après restauration, puis les contextes Debug/Release ; compléter les résultats SC3000 et ce document.

La vérification après rétablissement de la cartographie révèle aussi l'absence de la RAM SC-3000 au-delà des 8 Kio communs et du contexte PPI clavier. Le BASIC fonctionne à froid, mais son espace de travail n'était pas sauvegardé.
- [ ] Rendre `Sc3000.Machine.cs` partiel et créer `Sc3000.Machine.Context.cs` pour sérialiser la RAM supplémentaire et le PPI, avec signature SC-3000 distincte, validation avant mutation et contrôle du type de cartouche BASIC.
- [ ] Remplacer uniquement la référence BASIC produite pendant cette validation par un nouvel état complet, puis vérifier saisie et restauration depuis cet état.
- [ ] Compléter `Sega.Input.Host.Route.Tests.cs` avec un contrôle autonome de conservation de la RAM supplémentaire et du PPI SC-3000 pendant la sauvegarde/restauration.

Le catalogue SC-3000/SF-7000 proposait le clavier sur les prises de manettes, alors que le clavier possède déjà ses réglages séparés. Les deux prises de manettes existent déjà dans le modèle.
- [ ] Modifier `Controller.Catalog.cs` pour y proposer les joysticks SG-1000/SG-1000 II compatibles, en conservant le clavier dans ses réglages propres ; ajouter une assertion autonome dans `Sega.Input.Host.Route.Tests.cs`.

Résultats corrigés SC-3000 : chargement direct .sc sans copie de préparation, PRINT 123 exécuté à froid puis après restauration (capture Restored.Print123). Nouveau contexte SC3000 000000001 : RAM supplémentaire et PPI clavier préservés, anciens états incomplets refusés. Contrôle autonome RAM/PPI et projection clavier : deux contrôles Debug réussis, quatre Release avec les deux vérifications de catalogue clavier/joysticks. Catalogue SC-3000/SF-7000 corrigé : clavier séparé des deux prises de joysticks.

Le dispatch de Sega.Board.Chip.Wiring.cs appelle RunNative pour le Z80 lorsque UseNative68000Blocks est activé : le nom historique de l'option couvre aussi le Z80. Les résultats dynarec correspondent donc au moteur natif, pas au simple RunDynamic. Le banc relève désormais NativeBlockEntryCount et NativeBlockBuildCount. Les lectures DynamicBlockBuildCount à zéro ne prouvaient pas une absence de dynarec. Les passages FPS courts varient fortement : ne pas leur attribuer un gain ou une régression avant/après.

Terebi, complément souris : deux traits obtenus avec DeltaX/DeltaY et Mouse.Left via EmulationPointerState puis le projecteur existant. Captures Mouse.Stroke.First/Second inspectées. Ces événements sont injectés par le banc, pas une manipulation physique observée. La source temporaire du test GameInput a été supprimée après consolidation des détections Xbox Series et Turtle Beach ; aucune configuration utilisateur modifiée.

- [ ] Mark III
  - [ ] Créer plusieurs captures `MarkIII/Captures/Input.MarkIII.SpaceHarrier.*.png` montrant la partie et la réponse aux commandes de la manette.
  - [ ] Créer plusieurs captures `MarkIII/Captures/Input.MarkIII.Woody.Paddle.*.png` montrant le contrôle de la raquette dans Woody Pop, sans utiliser un jeu ignorant le Paddle.
  - [ ] Écrire les résultats Debug/Release, interpréteur/natif réellement exécutés et restauration dans `MarkIII/Results`, puis compléter ce document avant la machine suivante.

Mark III — ne pas confondre les deux premiers périphériques validés avec la totalité du catalogue.
- [ ] Ajouter au manifeste les cas Mark III Light Phaser/Gangster Town, Sports Pad/Sports Pad Football, Graphic Board/prototype local et Control Stick/Space Harrier ; produire les captures et résultats correspondants avant de changer de machine.
- [ ] Identifier un logiciel compatible Master Tap disponible pour terminer ce périphérique, sans lui attribuer arbitrairement un jeu commercial.

Rectification Mark III après vérification matérielle : pas de ligne TH. Light Phaser ne peut pas fonctionner ; Sports Pad actuellement émulé correspond au protocole commandé par TH (export), distinct du modèle japonais autonome non implémenté. Master Tap requiert les fronts TH et le Graphic Board le pilotage des sorties, absent du Mark III. Ne pas étendre artificiellement le matériel pour valider ces choix.
Références : https://www.smspower.org/Development/PeripheralPorts ; https://www.smspower.org/forums/16022-SportsPadSoccerJPPlayer2Bug ; protocoles actuellement implémentés SportsPad.Write/MasterTap.Write/GraphicBoard.Write.
- [ ] Séparer les choix Mark III dans `Controller.Catalog.cs` : manette, Control Stick, Paddle ; conserver les périphériques TH pour les profils Master System compatibles.
- [ ] Corriger le manifeste du banc pour retirer les cas Mark III matériellement incompatibles ajoutés pendant cette validation ; conserver leurs cas Master System.
- [ ] Ajouter dans `Sega.Input.Host.Route.Tests.cs` la vérification que le Mark III n'annonce pas les périphériques TH non supportés.

### Mark III — résultats des périphériques réellement compatibles

Scènes inspectées : Space Harrier (manette et Control Stick, mouvements/tirs), Woody Pop (Paddle, raquette à gauche/droite et lancement ; mouvements/clics souris également vérifiés par événements SDK). Les captures de menus restent exclues.

| Périphérique / jeu | Debug interpréteur | Debug natif | Release interpréteur | Release natif |
| --- | ---: | ---: | ---: | ---: |
| Manette / Space Harrier | 199,89 FPS | 272,51 FPS | 583,18 FPS | 599,29 FPS |
| Control Stick / Space Harrier | 210,73 FPS | 251,60 FPS | 619,52 FPS | 553,42 FPS |
| Paddle / Woody Pop | 219,71 FPS | 284,40 FPS | 596,02 FPS | 932,05 FPS |

Débits indicatifs sur 120 images, un passage par cas, sans comparaison avant/après ni gain revendiqué. Les douze restaurations sont exactes. Les empreintes vidéo et PCM restent identiques entre les quatre configurations de chaque cas. L'exécution du dynarec Z80 est attestée par des entrées de blocs natifs non nulles. Le test autonome de compatibilité Mark III passe en Release. Les périphériques TH incompatibles ont été retirés du profil ; leurs essais restent prévus sur Master System.

- [ ] Master System I
  - [ ] Préparer et capturer le jeu intégré Hang On/Safari Hunt puis une cartouche externe, avec le BIOS original `SMS BIOS V2.4 + Hang On & Safari Hunt.sms`.
  - [ ] Produire les captures et résultats de chaque périphérique compatible sur son logiciel (manette/Control Stick, Paddle, Light Phaser, Sports Pad, Graphic Board, Master Tap si logiciel compatible disponible).

Master System I : Hang On intégré au BIOS démarre sans cartouche ; course à 112 km/h, déplacement/collision puis reprise à 82 km/h inspectés (trois captures). Le même BIOS lance Gangster Town depuis la cartouche. Light Phaser : END sélectionné à la visée, entraînement actif, cible touchée avec score 100, puis mouvement/clic souris SDK avec score 200 ; captures inspectées. Les premiers tirs ratés ne démontraient pas un défaut matériel : les cibles bougent et le jeu applique sa conversion des compteurs. Aucun réglage arbitraire du capteur, aucun changement CPU/VDP n'a été appliqué pour ces tirs. Référence du résultat attendu en entraînement : manuel Sega, https://www.smspower.org/Manuals/GangsterTown-SMS-US .

Sports Pad : le manuel décrit deux compteurs huit bits qui rebouclent, X croissant vers la droite et Y croissant vers le haut. Le raccordement hôte réutilisait une position de pointeur absolue bornée, qui finit donc par ne plus avancer ; son axe Y était également orienté comme un écran. Référence : https://www.smspower.org/Development/SMSOfficialDocs , section How The Trackball Works.
- [x] Modifier `Managed.Core.Input.Commands.cs` et `Managed.Core.Input.Hardware.cs` pour alimenter les compteurs Sports Pad par les déplacements, avec rebouclage huit bits et Y croissant vers le haut ; conserver les valeurs dans AnalogInputs déjà sérialisées et ne pas changer le Paddle.
- [x] Nommer l'échelle des axes de manette dans `Sega.Input.Commands.Constants.cs` et compléter `Sega.Input.Host.Route.Tests.cs` avec le dépassement de FF, le repos et les boutons souris sur les deux chemins de projection.
- [x] Reprendre la même scène Sports Pad Football avec les événements souris et conserver les captures de réponse au déplacement.

Sports Pad : deux tests ciblés Release passent sur les chemins brut et projeté (140 mouvements, passage de FF à 00, absence de saut au repos, bouton souris). Football est en partie active ; captures de mouvements souris dans les deux sens conservées. Graphic Board prototype : la couleur initiale était blanche sur fond blanc ; après sélection du rouge, un trait visible est tracé avec les axes de manette, puis un second par mouvements/clics souris SDK. Les deux étapes sont capturées. Aucun défaut de dessin n'a été masqué par un changement du moteur.

- [x] Récupérer le logiciel homebrew BOoM 1.1 proposé par ses auteurs sur SMS Power pour le contrôle Master Tap, dans `artifacts/Tests_Machines/Sega/MasterSystem/Temporary` ; consigner sa source et son empreinte dans ce document.
- [ ] Ajouter son cas au manifeste et vérifier séparément les joueurs du Master Tap dans une partie active, avec plusieurs captures.
- [ ] Supprimer le téléchargement et les fichiers de logiciel temporaires à la clôture du banc, après consolidation des résultats.

BOoM 1.1 (source officielle https://www.smspower.org/Homebrew/BOoM-SMS , archive https://www.smspower.org/uploads/Homebrew/BOoM-SMS-1.1.zip), SHA256 B5C52A8EDA068A895ECE33B965AA5C5ECEA9A7D4696422E13007269D8E359577. L'image de 44920 octets ne contient aucun en-tête TMR SEGA et le BIOS export à jeux intégrés ne la lance pas ; ne pas falsifier l'image ou désactiver son contrôle pour prétendre valider ce BIOS.
- [x] Ajouter le choix du fichier BIOS existant au cas temporaire du banc et tester BOoM avec la Master System japonaise et son vrai BIOS, compatible avec les logiciels huit bits sans en-tête export ; conserver cette configuration distincte de la validation PAL.

Sports Pad Football : le contrôle $87 observé configure TH du port B en sortie, pas celui du port A. Le premier cas du banc plaçait le Sports Pad en A ; ses images de terrain ne suffisaient donc pas à valider le contrôle réel du joueur. Corriger le raccordement du banc et refaire ce cas, sans changer l'oracle ni le jeu.
- [ ] Modifier le cas Football du manifeste pour placer le Sports Pad en port B, conserver une manette en A et remplacer la référence de ce seul cas après validation de la réaction du joueur.
- [x] Ajouter au banc le choix explicite du port pour les changements de périphérique, afin de réutiliser la scène de jeu sans refaire les menus.

Défaut confirmé du changement à chaud : SetControllerPortDevice copiait les nouveaux tableaux dans _settings, mais SegaInput possède ses propres tableaux, copiés à l'initialisation. InitializeIo continuait donc d'utiliser les anciens périphériques. La configuration JSON changeait alors que DeviceTypes restait inchangé.
- [ ] Modifier `Managed.Core.Input.cs` pour copier aussi les nouveaux types/ports dans l'instance SegaInput avant de rétablir les liaisons.
- [x] Compléter `Sega.Input.Host.Route.Tests.cs` avec un changement manette → Sports Pad sur le port B puis retour, en contrôlant DeviceTypes et la réponse du matériel actif.

Le périphérique nouvellement raccordé doit aussi reprendre son état initial existant, sans réinitialiser les registres du bus ou l'autre port.
- [x] Extraire la réinitialisation d'un périphérique dans `Sega.Input.Reset.cs`, réutiliser cette méthode au reset normal et l'appeler uniquement pour les périphériques changés lors du changement à chaud ; initialiser également l'adaptateur changé.
- [x] Compléter le contrôle de changement à chaud pour vérifier le centre initial Sports Pad déjà défini par son reset, puis les deux comptes de mouvement ; vérifier que le port inchangé conserve son état.
- [x] Conserver le manuel Sports Pad Football dans `artifacts/References/Machines/Sega/MasterSystem/Sports.Pad.Football.Manual.pdf` et utiliser ses indications de commandes pour confirmer le raccordement du jeu, sans modifier la ROM.
- [x] Rendre uniquement les pages de commandes du manuel scanné dans `MasterSystem/Temporary/Sports.Pad.Football.Manual.Page*.png`, les consulter puis supprimer ces images temporaires après la vérification.

Rectification du banc Football : le manuel original (pages imprimées 1 et 3) impose le Sports Pad du joueur 1 et appelle la boule B-Controller ; ce terme ne désigne pas le port B. La valeur finale $87 d'un registre ne permettait pas, seule, de conclure au port lu pendant la séquence. Revenir au port A, puis observer la séquence complète avant toute correction du protocole.
- [x] Modifier le manifeste Football pour revenir au port A et tracer uniquement les valeurs écrites sur $3F dans le banc temporaire ; consigner la séquence, puis retirer cette sonde après identification.

### Correction du routage après déconnexion du premier port
- [x] Corriger le raccordement des joueurs lorsque le premier port est vide.
  - [x] Modifier `Common/Machines/Common/Functions/Input.Snapshot.cs` : projeter également les ports désactivés pour conserver la correspondance avec les périphériques actifs du cœur.
  - [x] Ajouter dans `Sega.Input.Host.Route.Tests.cs` un contrôle autonome : port A déconnecté, touche du port B transmise uniquement au périphérique du port B.
  - [x] Compléter ce document avec le résultat du contrôle ciblé Release.

Validation du changement à chaud : les 44 contrôles de `SegaInputHostRouteTests` passent en Release, dont le reset sélectif du Sports Pad nouvellement raccordé et ses compteurs centrés à 128.

Le contrôle ciblé Release passe : port A vide, port B actif, commande reçue uniquement par le périphérique du port B. Validation Debug et campagne machine encore à poursuivre.

### Indépendance des joueurs dans le banc de jeux
- [x] Corriger les associations du banc avant les validations multijoueurs.
  - [x] Modifier `artifacts/Tests_Machines/Sega/MegaDrive/Benchmarks/Sega.Input.Games.cs` : conserver Z/X et les flèches pour le périphérique testé, attribuer des touches distinctes au second port et à chaque enfant de multitap.
  - [x] Recompiler uniquement le banc Release et remplacer la référence Football après un démarrage propre en un joueur ; conserver plusieurs captures de jeu répondant au déplacement.
  - [x] Retirer la sonde temporaire des écritures $3F après vérification ; supprimer les pages PNG temporaires du manuel après consultation.
  - [x] Consigner le résultat réel dans ce document, sans présenter les anciennes captures à deux joueurs comme une validation.

Football : référence recréée depuis le démarrage avec associations distinctes des deux ports. Le Sports Pad est en A, le mode un joueur est sélectionné avec son bouton 1 et les équipes avec son bouton 2. Depuis le même état de réception, 30 images sans entrée laissent le joueur immobile ; 30 déplacements souris vers le haut le déplacent visiblement vers le haut, et les déplacements diagonaux changent sa position et le défilement. Les trois captures comparables (Neutral, Mouse.Up, Mouse.Right.Down) sont conservées. Les deux anciennes captures de mouvements non probantes sont supprimées. Les écritures $3F observées sont A5, 07, 0D, 2D et 87 ; aucun changement du protocole matériel n'est justifié. Les pages PNG temporaires ont été supprimées, le manuel PDF est conservé.

### Compléments de validation Master System II
- [x] Valider les périphériques proposés pour la Master System II avec son BIOS réel.
  - [x] Modifier `Sega.Input.Games.Cases.json` : ajouter Control Stick/Space Harrier, Light Phaser/Gangster Town, Sports Pad/Football, Graphic Board et Paddle/Woody Pop pour Master System II.
  - [x] Créer dans `MasterSystemII/References` les états de jeu vérifiés et dans `MasterSystemII/Captures` plusieurs captures de réponse pour chaque périphérique.
  - [x] Produire les résultats Debug/Release interpréteur/natif dans `MasterSystemII/Results`, puis les consolider dans ce document.

Les 45 contrôles de routage hôte passent en Debug ; le contrôle supplémentaire de port A vide passe aussi séparément en Release. Football corrigé : lecture des entrées et restauration identique en interpréteur et natif Release. Les FPS des passages fonctionnels de 120 images restent indicatifs et ne sont pas un bilan de performances.

### Vérification du protocole Graphic Board
- [ ] Confronter les boutons et le contact du stylet aux références matérielles avant de corriger le dessin.
  - [x] Conserver le désassemblage de référence dans `artifacts/References/Machines/Sega/MasterSystem/Graphic.Board.Disassembly.asm` et consigner les observations dans ce document.
  - [ ] Modifier uniquement les fichiers du Graphic Board et du raccordement des commandes si la divergence est confirmée ; ajouter les constantes nommées nécessaires.
  - [ ] Compléter `Sega.Input.Tests.cs` avec un oracle du protocole confirmé, puis revalider le logiciel et sa restauration.
  - [x] Conserver les parties `Graphic.Board.Software.asm` et `Graphic.Board.Ram.asm` du même désassemblage pour vérifier la commande de dessin et identifier les états du logiciel ; ne pas modifier la puce à partir d'une seule explication contradictoire.
  - [x] Modifier temporairement `Sega.Input.Games.cs` pour afficher uniquement les états logiciels documentés du prototype (boutons $C02C, mode $C03C, couleur $C06C et coordonnées), identifier la commande réellement active, puis retirer cette sonde.

Graphic Board : le désassemblage du logiciel confirme une inversion CPL à la lecture des boutons, cohérente avec l'implémentation actuelle. Une affirmation isolée du forum sur la polarité ne suffit donc pas à justifier un changement. Le faux échec venait de la commande de sélection de couleur : le logiciel lisse X/Y et teste le nouvel appui sur PEN. Il faut d'abord laisser le pointeur atteindre la palette, puis appuyer ; un appui simultané au déplacement pouvait arriver avant l'entrée dans la palette. Le trait rouge persiste après relâchement, un deuxième trait est tracé avec déplacement/clic souris SDK. MENU, DO et PEN sont reconnus par le logiciel. Aucune modification du protocole matériel ni nouveau test reproduisant simplement le code n'a été ajouté. Références : désassemblage public `maxim-zhao/smsgraphicboard` et https://www.smspower.org/forums/15032-SegaGraphicBoardV20ReverseEngineering?start=50 .

### Mesure FPS séparée des empreintes fonctionnelles
- [x] Stabiliser une seule fois le protocole de mesure du banc existant.
  - [x] Modifier `Sega.Input.Games.cs` : retirer la sonde Graphic Board ; mesurer cinq passages de 200 images après 50 images de chauffe, depuis le même état, sans empreinte ni capture dans la boucle chronométrée ; conserver min/moyenne/médiane/max et les empreintes dans le contrôle fonctionnel séparé.
  - [x] Recompiler le banc Debug et Release ; produire les résultats des machines déjà préparées dans leurs dossiers Results et consolider les résultats dans ce document.

### Master System II — résultats vérifiés du protocole 3

BIOS original `SMS BIOS + Alex Kidd in Miracle World.sms`, SHA-256 `0C08E17B0ECC3967E1094F12841FDC97FDCBBF986E3BF9A06B35B69E7D95E4CD`. Cinq passages de 200 images, 50 images de chauffe par passage, un passage préalable non retenu. Mesure sans capture ni empreinte dans la boucle ; contrôles fonctionnels distincts sur 120 images. Aucune comparaison avant/après ni gain d’optimisation revendiqué.

| Logiciel / périphérique | Build | CPU | FPS min | moyenne | médiane | max | Restauration état/vidéo/PCM |
|---|---|---|---:|---:|---:|---:|---|
| SmsII.AlexKidd.Builtin | Debug | Dynarec | 306.81 | 310.71 | 307.49 | 316.14 | True |
| SmsII.AlexKidd.Builtin | Debug | Interpreter | 210.40 | 212.86 | 212.82 | 214.48 | True |
| SmsII.AlexKidd.Builtin | Release | Dynarec | 2363.54 | 2708.10 | 2647.58 | 3159.23 | True |
| SmsII.AlexKidd.Builtin | Release | Interpreter | 2478.10 | 3782.63 | 4148.28 | 4197.74 | True |
| SmsII.AlexKidd.SpaceHarrier | Debug | Dynarec | 278.80 | 285.34 | 286.23 | 291.81 | True |
| SmsII.AlexKidd.SpaceHarrier | Debug | Interpreter | 202.44 | 212.81 | 215.12 | 216.31 | True |
| SmsII.AlexKidd.SpaceHarrier | Release | Dynarec | 1371.30 | 2441.64 | 2936.54 | 3330.49 | True |
| SmsII.AlexKidd.SpaceHarrier | Release | Interpreter | 2048.57 | 2513.13 | 2490.15 | 3253.34 | True |
| SmsII.Football.SportsPad | Debug | Dynarec | 240.29 | 254.98 | 255.31 | 272.07 | True |
| SmsII.Football.SportsPad | Debug | Interpreter | 164.00 | 191.65 | 199.68 | 202.49 | True |
| SmsII.Football.SportsPad | Release | Dynarec | 2777.52 | 2976.24 | 3024.24 | 3091.04 | True |
| SmsII.Football.SportsPad | Release | Interpreter | 2956.38 | 3484.87 | 3589.95 | 3707.80 | True |
| SmsII.Gangster.LightPhaser | Debug | Dynarec | 251.27 | 256.11 | 256.80 | 261.22 | True |
| SmsII.Gangster.LightPhaser | Debug | Interpreter | 166.26 | 188.50 | 193.08 | 198.61 | True |
| SmsII.Gangster.LightPhaser | Release | Dynarec | 2006.88 | 2725.96 | 3048.14 | 3173.62 | True |
| SmsII.Gangster.LightPhaser | Release | Interpreter | 2196.47 | 2429.27 | 2484.05 | 2655.77 | True |
| SmsII.GraphicBoard | Debug | Dynarec | 285.71 | 289.31 | 290.02 | 292.15 | True |
| SmsII.GraphicBoard | Debug | Interpreter | 203.66 | 205.47 | 205.16 | 207.09 | True |
| SmsII.GraphicBoard | Release | Dynarec | 2875.86 | 3489.48 | 3638.65 | 3661.07 | True |
| SmsII.GraphicBoard | Release | Interpreter | 2666.74 | 3544.87 | 3812.67 | 3988.65 | True |
| SmsII.SpaceHarrier.ControlStick | Debug | Dynarec | 237.88 | 278.64 | 291.91 | 295.39 | True |
| SmsII.SpaceHarrier.ControlStick | Debug | Interpreter | 196.65 | 206.64 | 210.30 | 216.02 | True |
| SmsII.SpaceHarrier.ControlStick | Release | Dynarec | 1978.33 | 2983.06 | 3163.73 | 3395.48 | True |
| SmsII.SpaceHarrier.ControlStick | Release | Interpreter | 2496.02 | 3948.51 | 4268.58 | 4397.90 | True |
| SmsII.Woody.Paddle | Debug | Dynarec | 291.41 | 301.19 | 303.48 | 306.18 | True |
| SmsII.Woody.Paddle | Debug | Interpreter | 203.75 | 205.87 | 205.76 | 207.44 | True |
| SmsII.Woody.Paddle | Release | Dynarec | 2749.06 | 3619.04 | 3659.73 | 4103.06 | True |
| SmsII.Woody.Paddle | Release | Interpreter | 3153.26 | 3827.32 | 4138.17 | 4221.04 | True |

Empreintes du scénario fonctionnel (120 images) :

| Cas | Cycles | SHA-256 vidéo | SHA-256 PCM | Identité entre les quatre modes |
|---|---:|---|---|---|
| SmsII.AlexKidd.Builtin | 128455200 | 32257DCEE67782EA27C25F260301F341F9A4EA4161B8A43361FF8E5D288F8773 | B7326CBCF92CA007344EC0E50C8E03BC5EF99040A9BB3A4CD2C62ACF242D5444 | True |
| SmsII.AlexKidd.SpaceHarrier | 128455200 | F84EDA0D980928C80FB437E112FF04E59D1441D767AFBECDB55B638D43D26230 | 499D2287DE9AB7A785BEC7E5F98A4854AF4026B0154FB422D5ED8B8C966B1839 | True |
| SmsII.Football.SportsPad | 128455200 | 9B3A57B29E26EEB37553BFF0707DACDB56E24BA22C60256B12548DD897CB21E3 | E6BFB7B3ACD89639ACE9ECE7DF998E85DAE92EC3853BA7A28608FF7EF4A634A2 | True |
| SmsII.Gangster.LightPhaser | 128455200 | 9CD8C19D64E09CEB6A910E8DA17D8B579EEB97A48D708240F09F0426DF48DEA9 | 2827A7746C4C2FE481E78D2B0D5A4881A0EE1F9592E70A34F59E404E61F170E4 | True |
| SmsII.GraphicBoard | 128455200 | CE40C2B5E049D7A0CAA571CC402B9CE2512CBAA2CBD440FBD6937B957EC2DCF3 | 3402B4708C13CCBB5879271F7CE7B8F217395C3ED1E52810DF8F6CD335145BDE | True |
| SmsII.SpaceHarrier.ControlStick | 128455200 | 9624AC818390BC7EC9DA4F974F6463F107D62C75C56609D131572874B816F65A | 63D998910FA15D95541D2BE691B87364B9EA26371CFE5B20BDEF8E51E371C036 | True |
| SmsII.Woody.Paddle | 128455200 | A351925C007A34B3B759FD85321BBAE5349EB9AFE797A0746C065D1F0E8A03A4 | 2AF081F358317F5A3009970B7F61AD90694D17220D479A300B4AAEEFBE304135 | True |

Les tirs génériques du scénario automatique ne touchent pas nécessairement les cibles mobiles de Gangster Town ; les coups réussis ont été vérifiés séparément avec axes de manette et mouvements/clics souris. Sur Woody Pop, le scénario générique ne modifie pas l’issue du mouvement de balle pendant ses 120 images ; la raquette a été vérifiée séparément aux deux extrémités, avec clavier/axes et souris. Ces deux indicateurs vidéo neutre/actif ne sont pas utilisés pour déclarer à tort une réaction du logiciel.
Le Graphic Board conserve un trait rouge après relâchement, puis un deuxième tracé par souris. Les premières commandes de palette, envoyées avant stabilisation des coordonnées lissées par le logiciel, étaient mal séquencées dans le banc ; le protocole matériel est inchangé.

### Prises désactivées des adaptateurs
- [ ] Corriger le choix Aucun déjà proposé pour les prises d'adaptateur, sans décaler les autres joueurs.
  - [x] Modifier le banc existant `Sega.Input.Games.cs` pour mesurer les lecteurs Team Player, Master Tap et Way Play sans exécuter le jeu ; écrire les références Debug/Release avant modification dans les dossiers Results des machines concernées.
  - [x] Modifier `Sega.Input.Topology.cs`, `Managed.Core.Options.cs` et `Managed.Core.Input.cs` : distinguer la disposition matérielle incluant les prises vides de la liste des joueurs actifs, utiliser le type matériel None existant.
  - [x] Modifier `Sega.Input.Initialize.cs` pour conserver les prises désactivées des adaptateurs ; modifier `Sega.Input.Devices.Binding.cs`, `WayPlay.cs` et `TeamPlayer.cs` ainsi que leurs constantes pour retourner les lignes libres et ne pas émettre les données d'une manette absente.
  - [x] Compléter `Sega.Input.Host.Route.Tests.cs` et `Sega.Input.Tests.cs` avec la déconnexion d'une prise intermédiaire, le routage des autres joueurs, les identifiants Team Player et la restauration.
  - [ ] Exécuter uniquement ces contrôles Debug/Release et mesurer les mêmes lecteurs après modification ; consigner les résultats ici, puis retirer le mode de mesure temporaire lors du nettoyage final du banc.

### Finitions ciblées des fichiers du lot
- [x] Finaliser les contrôles restant directement concernés.
  - [x] Modifier `Core.Constants.cs` pour retirer les lignes vides en fin de fichier signalées par `git diff --check`.
  - [x] Modifier `Sega.Input.Games.cs` pour ne plus écraser une capture Gameplay vérifiée lors d'un simple chargement d'état ; remplacer les deux captures Graphic Board Gameplay incomplètement rafraîchies par les captures de tracé réellement inspectées.
  - [x] Consigner ici les résultats des contrôles YM6046 Debug/Release, après exécution ciblée dans le projet Chips.Tests existant.

### Prises vides et coût des adaptateurs

Les prises désactivées restent présentes dans la disposition matérielle, mais ne consomment plus un joueur hôte. Master Tap et Way Play retournent les lignes libres ; Team Player annonce l’identifiant F et omet les données de ces prises. La table sérialisée existante conserve le même format. Référence du paquet Team Player : https://www.plutiedev.com/sega-multitap (identifiant 1111 = absence, aucune donnée supplémentaire).
59 contrôles Input/routage passent en Debug et Release ; les trois cas de prise intermédiaire vide, renforcés avec une lecture de la prise absente et un joueur distinct sur le port voisin, ont également été relancés en Release et passent. Le module Sega Release compile avec zéro avertissement et zéro erreur.

Coût du lecteur avec quatre manettes connectées : cinq passages d’un million de lectures, après un passage de chauffe, mêmes transactions et sommes de contrôle. Il s’agit d’une correction fonctionnelle, pas d’une optimisation revendiquée ; les écarts favorables ci-dessous ne suffisent pas à attribuer un gain aux nouveaux contrôles de prises vides.

| Adaptateur | Build | Avant ns/lecture | Après ns/lecture | Écart du coût | Somme identique |
|---|---|---:|---:|---:|---|
| SegaTeamPlayer | Debug | 50.84 | 42.73 | -15.95 % | True |
| SegaTeamPlayer | Release | 37.11 | 28.42 | -23.43 % | True |
| SegaWayPlay | Debug | 62.54 | 61.82 | -1.16 % | True |
| SegaWayPlay | Release | 42.04 | 34.30 | -18.39 % | True |
| SegaMasterTap | Debug | 53.23 | 44.71 | -16.00 % | True |
| SegaMasterTap | Release | 30.97 | 27.23 | -12.06 % | True |

Chaque campagne relève 200 octets constants pour cinq millions de lectures, correspondant aux cinq objets Stopwatch du banc. Aucune allocation proportionnelle au nombre de lectures n’est introduite par les lecteurs. Les mesures Master Tap sont intrinsèques : le logiciel BOoM n’est pas démarré, elles ne constituent pas sa validation de jeu avec BIOS.
Le test de jeu Master Tap reste distinct : BOoM fourni sans en-tête TMR SEGA n’a pas démarré avec les BIOS originaux essayés. La demande relative à un essai complémentaire sans BIOS reste en attente ; aucun BIOS ni aucune ROM n’a été modifié.

YM6046 : 7/7 contrôles passent en Debug et 7/7 en Release, dont l'écriture large tronquée avant comparaison. Aucun autre test de puce inchangé n'a été relancé.

### Sélection des cas du banc
- [x] Corriger le filtrage du banc temporaire avant les prochains lancements.
  - [x] Modifier `Sega.Input.Games.cs` : sélectionner exactement un identifiant en mode interactif, accepter plusieurs filtres séparés par des virgules pour les campagnes séquentielles ; conserver les résultats déjà valides du protocole 3.
  - [x] Recompiler le banc Debug et Release et vérifier qu'une sélection interactive de Space Harrier n'exécute pas aussi son autre variante de périphérique.

### Préparation des prochaines validations multijoueurs
- [x] Rendre les commandes du banc indépendantes pour les adaptateurs et accessoires suivants.
  - [x] Modifier `Sega.Input.Games.cs` : attribuer des touches distinctes au port physique inutilisé, aux huit enfants de deux adaptateurs et aux seize zones Activator ; ne pas modifier les associations de l'utilisateur.
  - [x] Recompiler le banc seulement après la campagne actuellement lancée, puis utiliser ces commandes pour les validations suivantes.

### Constantes du contexte SC-3000 ajouté au lot
- [x] Ranger les valeurs fixes du nouveau contexte dans son fichier de constantes, sans changer le format.
  - [x] Créer `Machines/Sc3000/Constants/Sc3000.Machine.Context.Constants.cs` : signature, dimensions et offset du drapeau BASIC ; déplacer les constantes actuellement dans le service.
  - [x] Modifier `Sc3000.Machine.Context.cs` pour utiliser ces constantes en conservant exactement les mêmes octets sauvegardés.
  - [x] Valider le contrôle autonome existant de restauration SC-3000 en Debug et Release ; ne pas relancer les benchmarks pour ce déplacement de constantes.

### Reprise limitée des FPS perturbés par une compilation
- [x] Remplacer uniquement les mesures Debug dont l'horodatage chevauche le build du contexte SC-3000.
  - [x] Modifier les six JSON de `MarkIII.SpaceHarrier.ControlStick`, `SmsJ.Woody.Paddle` et `SmsI.SpaceHarrier.ControlStick` dans leurs dossiers Results pour invalider leur médiane FPS ; conserver les autres résultats.
  - [x] Réexécuter ces trois seuls cas Debug, sans build concurrent, puis consolider l'ensemble des résultats stabilisés dans ce document.

Le contrôle de restauration SC-3000 passe après déplacement des constantes en Debug et Release ; la structure et les octets du contexte restent inchangés.

### SG-1000, SC-3000, Mark III et Master System I/J — protocole 3

Ces résultats remplacent les FPS indicatifs de 120 images présentés plus haut. Cinq passages de 200 images après 50 images de chauffe, mesure séparée des empreintes. Trois cas Debug dont la mesure chevauchait un build ont été repris seuls sans compilation concurrente ; les autres passages sont conservés. Les scénarios clavier BASIC et tablette sont des validations logicielles interactives, pas des captures de gameplay revendiquées.

| Cas | Build | CPU | FPS min | moyenne | médiane | max | État/vidéo/PCM après restauration |
|---|---|---|---:|---:|---:|---:|---|
| MarkIII.SpaceHarrier | Debug | Dynarec | 246.60 | 276.23 | 280.24 | 288.51 | True |
| MarkIII.SpaceHarrier | Debug | Interpreter | 195.89 | 214.76 | 217.12 | 222.57 | True |
| MarkIII.SpaceHarrier | Release | Dynarec | 2786.61 | 3172.67 | 3275.46 | 3425.90 | True |
| MarkIII.SpaceHarrier | Release | Interpreter | 3993.63 | 4065.86 | 4064.71 | 4107.84 | True |
| MarkIII.SpaceHarrier.ControlStick | Debug | Dynarec | 282.71 | 286.65 | 287.79 | 288.58 | True |
| MarkIII.SpaceHarrier.ControlStick | Debug | Interpreter | 215.32 | 220.70 | 220.64 | 225.02 | True |
| MarkIII.SpaceHarrier.ControlStick | Release | Dynarec | 3069.08 | 3249.27 | 3273.27 | 3342.05 | True |
| MarkIII.SpaceHarrier.ControlStick | Release | Interpreter | 3913.47 | 3959.34 | 3944.82 | 4003.25 | True |
| MarkIII.Woody.Paddle | Debug | Dynarec | 254.71 | 292.75 | 300.11 | 306.54 | True |
| MarkIII.Woody.Paddle | Debug | Interpreter | 210.22 | 217.37 | 217.79 | 221.58 | True |
| MarkIII.Woody.Paddle | Release | Dynarec | 3154.94 | 3780.30 | 3937.57 | 3992.80 | True |
| MarkIII.Woody.Paddle | Release | Interpreter | 2389.33 | 3663.25 | 4106.52 | 4148.15 | True |
| Sc3000.Basic.Keyboard | Debug | Dynarec | 335.64 | 343.08 | 343.73 | 346.78 | True |
| Sc3000.Basic.Keyboard | Debug | Interpreter | 203.53 | 220.49 | 224.69 | 226.91 | True |
| Sc3000.Basic.Keyboard | Release | Dynarec | 4181.77 | 4278.04 | 4269.42 | 4368.58 | True |
| Sc3000.Basic.Keyboard | Release | Interpreter | 3355.88 | 3990.56 | 4197.77 | 4292.79 | True |
| Sc3000.Safari.Pad | Debug | Dynarec | 340.10 | 342.05 | 341.07 | 346.97 | True |
| Sc3000.Safari.Pad | Debug | Interpreter | 184.16 | 206.09 | 212.24 | 218.74 | True |
| Sc3000.Safari.Pad | Release | Dynarec | 3369.87 | 4647.80 | 5221.88 | 5561.16 | True |
| Sc3000.Safari.Pad | Release | Interpreter | 3063.94 | 3725.22 | 3497.42 | 4912.68 | True |
| Sg1000.Safari.Pad | Debug | Dynarec | 332.41 | 336.09 | 335.75 | 340.28 | True |
| Sg1000.Safari.Pad | Debug | Interpreter | 207.77 | 214.09 | 215.28 | 216.72 | True |
| Sg1000.Safari.Pad | Release | Dynarec | 2047.65 | 2100.55 | 2059.71 | 2260.00 | True |
| Sg1000.Safari.Pad | Release | Interpreter | 2677.09 | 3715.08 | 3907.54 | 4135.26 | True |
| Sg1000.Terebi | Debug | Dynarec | 209.25 | 220.95 | 223.53 | 225.90 | True |
| Sg1000.Terebi | Debug | Interpreter | 204.60 | 209.60 | 211.52 | 212.50 | True |
| Sg1000.Terebi | Release | Dynarec | 1099.57 | 1165.65 | 1183.65 | 1192.08 | True |
| Sg1000.Terebi | Release | Interpreter | 2667.73 | 3462.37 | 3307.87 | 4452.26 | True |
| SmsI.GraphicBoard | Debug | Dynarec | 282.70 | 290.78 | 294.18 | 296.96 | True |
| SmsI.GraphicBoard | Debug | Interpreter | 208.21 | 215.45 | 216.42 | 219.32 | True |
| SmsI.GraphicBoard | Release | Dynarec | 3523.28 | 3666.51 | 3691.92 | 3768.03 | True |
| SmsI.GraphicBoard | Release | Interpreter | 3132.95 | 3682.91 | 3814.60 | 3992.11 | True |
| SmsI.HangOnSafari.Builtin | Debug | Dynarec | 233.97 | 247.85 | 251.65 | 256.32 | True |
| SmsI.HangOnSafari.Builtin | Debug | Interpreter | 160.08 | 175.28 | 184.57 | 185.20 | True |
| SmsI.HangOnSafari.Builtin | Release | Dynarec | 2510.88 | 2833.28 | 2908.42 | 2950.47 | True |
| SmsI.HangOnSafari.Builtin | Release | Interpreter | 2527.31 | 2914.91 | 2749.23 | 3428.64 | True |
| SmsI.HangOnSafari.Football.SportsPad | Debug | Dynarec | 276.07 | 279.81 | 280.26 | 284.56 | True |
| SmsI.HangOnSafari.Football.SportsPad | Debug | Interpreter | 209.60 | 214.37 | 215.78 | 217.11 | True |
| SmsI.HangOnSafari.Football.SportsPad | Release | Dynarec | 2464.84 | 2978.77 | 3094.71 | 3202.70 | True |
| SmsI.HangOnSafari.Football.SportsPad | Release | Interpreter | 3555.76 | 3631.32 | 3595.12 | 3763.27 | True |
| SmsI.HangOnSafari.Gangster.LightPhaser | Debug | Dynarec | 215.77 | 239.85 | 253.40 | 257.13 | True |
| SmsI.HangOnSafari.Gangster.LightPhaser | Debug | Interpreter | 188.14 | 190.32 | 189.78 | 192.77 | True |
| SmsI.HangOnSafari.Gangster.LightPhaser | Release | Dynarec | 2648.47 | 2875.22 | 3008.83 | 3023.97 | True |
| SmsI.HangOnSafari.Gangster.LightPhaser | Release | Interpreter | 3368.87 | 3541.37 | 3623.22 | 3654.52 | True |
| SmsI.HangOnSafari.SpaceHarrier | Debug | Dynarec | 257.19 | 278.21 | 285.66 | 289.91 | True |
| SmsI.HangOnSafari.SpaceHarrier | Debug | Interpreter | 200.77 | 208.82 | 211.12 | 213.29 | True |
| SmsI.HangOnSafari.SpaceHarrier | Release | Dynarec | 2853.77 | 3112.17 | 3146.50 | 3238.23 | True |
| SmsI.HangOnSafari.SpaceHarrier | Release | Interpreter | 2507.55 | 3605.61 | 3874.70 | 3948.94 | True |
| SmsI.SpaceHarrier.ControlStick | Debug | Dynarec | 281.35 | 287.42 | 287.75 | 292.55 | True |
| SmsI.SpaceHarrier.ControlStick | Debug | Interpreter | 200.73 | 209.57 | 211.51 | 212.68 | True |
| SmsI.SpaceHarrier.ControlStick | Release | Dynarec | 3023.77 | 3066.60 | 3076.24 | 3102.85 | True |
| SmsI.SpaceHarrier.ControlStick | Release | Interpreter | 2454.15 | 3550.83 | 3832.70 | 3889.64 | True |
| SmsJ.Woody.Paddle | Debug | Dynarec | 268.59 | 278.81 | 280.79 | 283.90 | True |
| SmsJ.Woody.Paddle | Debug | Interpreter | 202.00 | 206.78 | 207.68 | 208.54 | True |
| SmsJ.Woody.Paddle | Release | Dynarec | 2959.28 | 3063.47 | 3073.15 | 3123.96 | True |
| SmsJ.Woody.Paddle | Release | Interpreter | 2687.15 | 3143.39 | 3267.73 | 3279.69 | True |

| Cas | Cycles fonctionnels | SHA-256 vidéo | SHA-256 PCM | Identité des quatre modes |
|---|---:|---|---|---|
| MarkIII.SpaceHarrier | 107524800 | 34689578E79B2237265F2945A3187924A243C7EDA8B97AB8BEA41A0E57F2E0E6 | 45ECDBF2420E34CB03618C24DDE3CB61679C674D6CCD12FECA11A1D5925F0DF0 | True |
| MarkIII.SpaceHarrier.ControlStick | 107524800 | 97300ECAD6DCB5BCAF9F9D263626293A20FED6C56E817967BB480ED30E18FB32 | F459535CAA26AEA3EDBC8CDDCA2C9678AA5763C1B8D4234AD21F99561CFC5C74 | True |
| MarkIII.Woody.Paddle | 107524800 | 94B64674AFF8E1FB98A06E27FB05A203602C8D5E964CB528B15C8D463817F0F1 | A4C7DE86F04078B17AB5FB46BB713ACABDB20E78A94DAFE111D845505A6239FA | True |
| Sc3000.Basic.Keyboard | 128455200 | 089BD92A0D613683F59440807A5077FA246E86BAEAD6E9D6F6D6E48DE9815D9D | BE72CFB0BEE1CD75403E07E548673214B6ABA55D0A79AC33BA0BDDD5691AD2A6 | True |
| Sc3000.Safari.Pad | 128455200 | DC2321F9F46237FB507C720C325AA650EEFCD7F18D9E298AE0CE14EE883C603C | 65ED2DB64C8ADFEF2C96D4815A8A160D7A752DFD663F4D4F24A38370A30499D0 | True |
| Sg1000.Safari.Pad | 128455200 | DC2321F9F46237FB507C720C325AA650EEFCD7F18D9E298AE0CE14EE883C603C | 65ED2DB64C8ADFEF2C96D4815A8A160D7A752DFD663F4D4F24A38370A30499D0 | True |
| Sg1000.Terebi | 128455200 | 1EC575A1E9C46049CA0C24E1B70333BD727F3C64FD8D034841B812EE074E822D | 3402B4708C13CCBB5879271F7CE7B8F217395C3ED1E52810DF8F6CD335145BDE | True |
| SmsI.GraphicBoard | 107524800 | 4E0F82779278746F79C3AA13E4D1BAF9BE97DC73412DF56B686D7FC32C9E8E1C | 6D1DAFD9402AAB86890665326906B238C3E66DD19BD94DF84F51285B6D63AFF7 | True |
| SmsI.HangOnSafari.Builtin | 128455200 | 4277C14260D01AB2FA4909E611D1383757634306BCE782571EC87ECC02C2A521 | F889B4BC8C3DBB745930F6FA7F7E597B63B24F33E5C24153585501A56B83031A | True |
| SmsI.HangOnSafari.Football.SportsPad | 107524800 | 7CBD6731D49BFDC009984FD3C57126DDE24DDB221AA0FBB0730E449C6AC7454C | 5998D80009FA99DED9AE75816D5D815AC1C04E83CDB07F854DFD02BB8DD76494 | True |
| SmsI.HangOnSafari.Gangster.LightPhaser | 128455200 | 180C0A55E3162483A2E7E1BB0228B5548FB297713003072A00B627BF61F94067 | C87695BCF665EA005651E3933157F10B56A2CC48BBAB2BAF1D1B8854F32D57DE | True |
| SmsI.HangOnSafari.SpaceHarrier | 128455200 | B91898952773CE56BE28D606C33A92104C161D31E847AB919970917D7B04C397 | E980E5A194B1FE32CDE7F51E4383DF916A2C0170C8C6F213097CA7E21EB0778F | True |
| SmsI.SpaceHarrier.ControlStick | 128455200 | 9AA9D944640801CE2D2A69059A19905A64C71382AE00E76397AF7DFCE4A68F79 | 517E9BECCC4A9B562B172F66D75ED4848797D2719782E5AC2712998A8634A740 | True |
| SmsJ.Woody.Paddle | 107524800 | 94B64674AFF8E1FB98A06E27FB05A203602C8D5E964CB528B15C8D463817F0F1 | 484DD78D4A4A4D3C750F5E21DA07A62AFB7EBD615BE3AD6EE73BACA85D1BBEF8 | True |

BIOS réellement chargés (les SG-1000, SC-3000 et Mark III n’utilisent pas de BIOS système dans ces configurations) :

- `C:\Users\overt\AppData\Roaming\Retro Media Lab\Emulation\Machines\sega\Firmware\SMS BIOS V2.4 + Hang On & Safari Hunt.sms` — SHA-256 `E9EB04EC80DED8658F765C4ECA75CDBE23CBC7D8FED73F9C3DB7A868DBF649FF`.
- `C:\Users\overt\AppData\Roaming\Retro Media Lab\Emulation\Machines\sega\Firmware\japanese-bios.sms` — SHA-256 `67846E26764BD862F19179294347F7353A4166B62AC4198A5EC32933B7DA486E`.

Les compteurs natifs sont non nuls pour chaque passage Z80 natif. Aucun gain avant/après n’est déduit de ces FPS : cette campagne établit le fonctionnement et le coût des configurations courantes. Les coups au Light Phaser, les mouvements Sports Pad et les tracés de tablette ont été inspectés séparément sur les captures déjà décrites.

### Reprise Game Gear après remplacement des anciennes captures
- [x] Valider les commandes de la Game Gear dans Lemmings avec son BIOS original.
  - [x] Produire dans `GameGear/Captures` plusieurs captures du niveau Just Dig depuis la référence existante : déplacement du pointeur avec la croix, sélection et attribution du travail au lemming, bouton Start.
  - [x] Produire les quatre résultats du protocole 3 dans `GameGear/Results`, comparer cycles/vidéo/PCM et restauration, puis consigner les résultats ici.
  - [x] Modifier `Sega.Input.Games.cs` pour conserver les associations courantes du banc lors du chargement d'une ancienne référence ; ne pas réintroduire ses anciennes touches communes aux deux ports. Conserver les autres paramètres enregistrés de la référence.
  - [x] Créer uniquement pour lecture une vue agrandie temporaire `GameGear/Temporary/Lemmings.Controls.Zoom.png` afin de lire la barre de compétences ; supprimer cette vue après consultation, conserver les captures de validation en 160 × 144.

### Game Gear — Lemmings, Just Dig

Validation sur BIOS Game Gear original : déplacement du pointeur dans les deux axes, sélection du creuseur et attribution à un lemming (stock 10 → 9, terrain creusé), Start pour suspendre et reprendre. Le bouton 1 affiche l’aperçu du niveau et le bouton 2 démarre la partie ; cette transition a été vérifiée depuis un démarrage à froid, sans conserver de capture de logo ou de menu. Captures de jeu en résolution native 160 × 144, dont les deux étapes du creusement. La vue agrandie temporaire utilisée pour lire les icônes a été supprimée.

| Build | CPU | FPS min | moyenne | médiane | max | État/vidéo/PCM restaurés |
|---|---|---:|---:|---:|---:|---|
| Debug | Dynarec | 440.25 | 460.70 | 463.92 | 470.43 | identiques |
| Debug | Interpreter | 255.51 | 280.23 | 286.61 | 288.24 | identiques |
| Release | Dynarec | 1486.24 | 2737.56 | 3259.20 | 3740.07 | identiques |
| Release | Interpreter | 2205.17 | 2777.44 | 3039.77 | 3159.21 | identiques |

Quatre modes, mêmes cycles fonctionnels `128455200`, même SHA-256 vidéo `58EE7EF580065B09179E5E7841AD3C36B63288A54985AAD485B6585B7D64A83F` et même SHA-256 PCM `39ABD7CA304CDC8E722EC0DD53E8AA88B0E14D2E1345AEF7A350545EBC36CDD1`. Les compteurs confirment l’exécution native dans les deux builds dynarec.
BIOS : `C:\Users\overt\AppData\Roaming\Retro Media Lab\Emulation\Machines\sega\Firmware\GameGear BIOS (E-U).rom`, SHA-256 `8C8A21335038285CFA03DC076100C1F0BFADF3E4FF70796F11F3DFAAAB60EEE2`.
Le scénario automatique termine avec les mêmes commandes relâchées et peut ramener le pointeur à la même position ; son indicateur vidéo neutre/actif est donc faux. Il ne remplace pas la vérification interactive de sélection et de creusement, observée sur les captures. Aucune assertion ni résultat attendu n’a été modifié pour masquer ce point.

### Mega Drive — validation des manettes et accessoires
- [ ] Valider les configurations Mega Drive dans les jeux adaptés, avant de passer à la machine suivante.
  - [x] Produire plusieurs captures `MegaDrive/Captures/Input.MdI.Sonic.Pad3.*.png` depuis la référence Sonic : déplacement, saut, roulade et Start ; vérifier le BIOS réellement applicable à la révision choisie.
  - [x] Produire les quatre résultats du protocole 3 pour la manette trois boutons dans `MegaDrive/Results`, puis les consolider dans ce document.
  - [ ] Produire dans les dossiers des machines les références et captures des autres périphériques déjà listés au manifeste : six boutons, souris, Menacer, Justifier, XE-1 AP, Activator, Team Player, Way Play, J-Cart et Smash ; corriger les défauts de raccordement confirmés.
  - [ ] Produire leurs résultats Debug/Release interpréteur/natif, consolider les résultats dans ce document et supprimer uniquement les instruments temporaires devenus inutiles.

### Vérification des moteurs réellement exécutés sur Mega Drive
- [x] Compléter la preuve d'exécution native du 68000, indépendamment du drapeau de configuration.
  - [x] Modifier `Sega.Input.Games.cs` pour enregistrer les compteurs réels du 68000 dans les prochains résultats, et ajouter un relevé de moteurs de 16 images utilisant le même banc et le même état, sans refaire les FPS déjà mesurés.
  - [x] Produire les quatre fichiers `MegaDrive/Results/Input.MdI.Sonic.Pad3.Engines.<Build>.<Mode>.json` ; vérifier les entrées natives 68000/Z80 et consigner les compteurs dans ce document.

### Mega Drive I — Sonic, manette trois boutons

Référence Green Hill Act 1 en cours de jeu. Révision configurée par défaut : VA4 ; le code du modèle ne lui attribue pas de TMSS, aucun BIOS de démarrage n’est donc forcé artificiellement. Les révisions qui possèdent le TMSS conservent leur chargement du BIOS réel.
A, B et C ont été actionnés séparément depuis le même état : trois sauts observés, masques natifs distincts 0x40, 0x10 et 0x20. Déplacement et commande Bas en course vérifiés. Start fige le jeu et TIME 0:04 pendant 120 images ; après reprise, TIME passe à 0:06 et la scène évolue. Captures inspectées en résolution native 320 × 224.

| Build | CPU | FPS min | moyenne | médiane | max | État/vidéo/PCM restaurés |
|---|---|---:|---:|---:|---:|---|
| Debug | Dynarec | 59.60 | 60.37 | 60.22 | 61.17 | identiques |
| Debug | Interpreter | 43.15 | 47.37 | 48.51 | 49.04 | identiques |
| Release | Dynarec | 383.83 | 387.93 | 387.00 | 392.79 | identiques |
| Release | Interpreter | 346.73 | 382.33 | 397.24 | 398.41 | identiques |

Quatre modes, mêmes cycles fonctionnels `128455200`, même vidéo `A4F6844AC02F5BA95C9290F94AEF607675238535DF8A008F9C3C36846E9FF5C2` et même PCM `B8FC1C9CB52E50510908CB94EB7BAA38B484762E34C1BB6F3930A7FC6D01D589` (SHA-256).

Vérification séparée sur 16 images depuis le même état, sans refaire les FPS :

| Build | Mode | Entrées natives 68000 | Entrées natives Z80 | Instructions 68000 de repli |
|---|---|---:|---:|---:|
| Debug | Dynarec | 9301 | 4801 | 0 |
| Debug | Interpreter | 0 | 0 | 0 |
| Release | Dynarec | 9301 | 4801 | 0 |
| Release | Interpreter | 0 | 0 | 0 |

### Complément Mode de la manette six boutons
- [x] Vérifier Mode au niveau du protocole, sans inventer une fonction dans Comix Zone.
  - [x] Modifier `Sega.Input.Host.Route.Tests.cs` pour mapper une touche hôte vers Mode et vérifier son bit indépendant dans le quartet étendu après la séquence TH réelle.
  - [x] Exécuter uniquement ce contrôle autonome en Debug et Release, puis consigner le résultat dans ce document avant de mesurer Comix Zone.

Contrôle Mode réussi en Debug et Release : une touche hôte distincte active uniquement le bit Mode du quartet étendu après trois impulsions TH.

### Suite de validation — souris Mega Drive

Correction du logiciel de référence : le premier Lemmings du manifeste ne constitue pas une preuve de compatibilité Mega Mouse. Utiliser Lemmings 2: The Tribes (Europe), présent localement ; compatibilité recensée dans https://segaxtreme.net/threads/the-sega-mega-mouse-a-look-at-every-compatible-game-by-jenovi.25074/ .

- [x] Corriger le cas de souris avant sa validation.
  - [x] Modifier `artifacts/Tests_Machines/Sega/MegaDrive/Benchmarks/Sega.Input.Games.Cases.json` : remplacer le cas `MdI.Lemmings.Mouse` par `MdI.Lemmings2.Mouse`, avec le chemin du second jeu européen.

- [x] Identifier le défaut de commande observé dans le menu de Lemmings 2, avant toute modification du protocole.
  - [x] Modifier temporairement `MegaDrive/Benchmarks/Sega.Input.Games.cs` pour relever les registres des ports et la phase du dialogue souris à la fin de chaque commande ; retirer ce relevé après diagnostic.

- [x] Corriger la différence confirmée entre commandes nommées et ancien chemin Mega Mouse.
  - [x] Modifier `Services/Managed.Core.Input.Commands.cs` : appliquer aux déplacements souris la même inversion Y configurable et la même saturation à 255 que le chemin existant.
  - [x] Modifier `Sega.Input.Host.Route.Tests.cs` : vérifier au niveau des axes matériels le déplacement vertical et la saturation depuis les deux chemins, puis exécuter ce contrôle en Debug et Release.

- [x] Valider la Mega Mouse avec Lemmings 2, après la campagne Comix Zone.
  - [x] Créer `artifacts/Tests_Machines/Sega/MegaDrive/References/Input.MdI.Lemmings2.Mouse.Reference.json` et actualiser son fichier `.state` depuis une scène jouable inspectée ; conserver plusieurs captures natives dans `MegaDrive/Captures`, avec déplacement du pointeur et effet d'un clic dans le jeu.
  - [x] Produire `MegaDrive/Results/Input.MdI.Lemmings2.Mouse.Current.<Build>.<Mode>.json` avec le banc existant dans les quatre modes ; consigner ici les FPS, cycles, empreintes et restauration.

### Mega Drive II — Comix Zone, six boutons

Combat contre Strigil, trois objets en inventaire. A attaque, B saute, C déclenche la commande personnalisée ; Y utilise le couteau central, Z la dynamite à droite, X la boisson à gauche après blessure. Captures natives 320 × 224 inspectées. Mode vérifié séparément par le test du protocole.

| Build | CPU | FPS min | moyenne | médiane | max | Entrées natives 68000 / Z80 |
|---|---|---:|---:|---:|---:|---:|
| Debug | Dynarec | 44,18 | 44,96 | 44,84 | 45,97 | 1115321 / 554452 |
| Debug | Interpreter | 37,70 | 39,22 | 39,81 | 40,25 | 0 / 0 |
| Release | Dynarec | 261,40 | 299,37 | 310,45 | 317,54 | 1115321 / 554452 |
| Release | Interpreter | 288,54 | 327,27 | 338,98 | 344,47 | 0 / 0 |

Quatre modes : cycles 128455200 ; vidéo SHA-256 D3F6EBC5170C361FB131B4BB7497CA21C03BA83069979A10126D0F335E161CD9 ; PCM SHA-256 76E67364284C3DDA2A1820CDBEC43D939727537741FC1661709BDE1DE5F43D6A. Restauration état/vidéo/PCM identique. BIOS TMSS réel bios_MD.bin, SHA-256 C2CBF9C5194FF2EB13EBFF8687222E28F16747DC6F08DB1B60134CF3EAE7957D. Manuel officiel : https://manuals.sega.com/genesismini/pdf/COMIXZONE.pdf . Aucun gain avant/après attribué à cette validation.

Mega Mouse : les sept contrôles ciblés passent dans les deux builds. Le protocole est identique à la référence Genesis Plus GX ; le défaut confirmé portait sur le raccordement des axes nommés (inversion Y et saturation), corrigé sans changer les paquets. Les relevés temporaires de ports, RAM et dialogue souris ont été retirés. Lemmings 2 atteint le niveau Beach ; déplacements, défilement et sélection de Runner puis Bomber observés dans plusieurs captures natives. Aucune attribution de compétence à un lemming ni pause effective annoncée à ce stade.

### Suite de validation — Menacer

- [x] Valider le Menacer sur le port B avec sa cartouche dédiée.
  - [x] Modifier `MegaDrive/Benchmarks/Sega.Input.Games.cs` pour attribuer quatre touches distinctes aux quatre boutons du Menacer ; ne pas confondre gâchette et boutons auxiliaires dans le banc.
  - [x] Créer `MegaDrive/References/Input.MdI.Menacer.Reference.json` et actualiser son fichier `.state` depuis un mini-jeu effectivement commencé ; produire plusieurs captures natives `MegaDrive/Captures/Input.MdI.Menacer.*.png` montrant la visée et les tirs.
  - [x] Produire `MegaDrive/Results/Input.MdI.Menacer.Current.<Build>.<Mode>.json` dans les quatre modes avec le banc existant, puis consigner les résultats et les limites dans ce document.

### Suite de validation — deux Justifier

- [x] Raccorder le second Justifier au SDK existant, puis vérifier les deux armes.
  - [x] Modifier `Common/Machines/Common/Functions/Sega.Input.Topology.cs` pour exposer le second pistolet comme une prise enfant du port B, sans le présenter comme un adaptateur quatre manettes.
  - [x] Modifier `Common/Machines/Common/Functions/Input.Snapshot.cs` pour projeter les deux pistolets vers les deux états matériels existants, en conservant la position des autres joueurs.
  - [x] Modifier `Hardware/Input/Sega.Input.Host.Route.Tests.cs` pour vérifier deux visées, deux gâchettes et deux Start indépendants au travers des lectures réelles du Justifier ; exécuter les contrôles concernés en Debug et Release.
  - [x] Modifier le banc `Sega.Input.Games.cs` pour proposer des touches et axes distincts aux deux Justifier, puis créer les références, captures et résultats du cas `MdI.Lethal.Justifier` après vérification dans Lethal Enforcers.

### Mega Drive I — Lemmings 2, Mega Mouse

| Build | CPU | FPS min | moyenne | médiane | max |
|---|---|---:|---:|---:|---:|
| Debug | Dynarec | 63,36 | 65,26 | 65,53 | 66,29 |
| Debug | Interpreter | 49,30 | 51,89 | 52,02 | 53,11 |
| Release | Dynarec | 766,98 | 923,18 | 970,12 | 990,63 |
| Release | Interpreter | 503,13 | 832,43 | 873,66 | 975,47 |

Révision VA4 sans TMSS : aucun BIOS artificiellement forcé. Quatre modes : cycles 128455200, vidéo SHA-256 1ACE327E64CDA8C104DFF4969CF70DC8CC99D8E8A8AC9A524ABF2C86B506F3E5, PCM SHA-256 753885988705EAD1D20AEE1B03426153C10C37F77F6EA8683A01B488F1024FCD. Restauration état/vidéo/PCM identique dans les quatre modes. Les entrées natives 68000/Z80 sont non nulles en dynarec. La séquence clavier générique du test modifie la RAM mais pas la vidéo finale ; les interactions souris inspectées restent la preuve visuelle, sans attribuer une fonction non observée à cette séquence.

### Mega Drive I — Menacer, Pest Control

Visée et zone visible déplacées ; boutons latéraux séparés illuminant le terrain ; bouton auxiliaire affichant PAUSED puis reprise ; tir réussi faisant passer le score de 0 à 25 et les insectes de huit à sept. Référence commune conservée à score 25, captures natives 320 × 224 inspectées. Les impulsions de tir sont séparées par une phase de relâchement suffisante ; les premiers essais sur la pizza ne constituaient pas une preuve de défaut du tir.

| Build | CPU | FPS min | moyenne | médiane | max |
|---|---|---:|---:|---:|---:|
| Debug | Dynarec | 55,92 | 58,32 | 59,24 | 59,59 |
| Debug | Interpreter | 45,53 | 46,92 | 47,15 | 48,20 |
| Release | Dynarec | 736,70 | 912,70 | 934,30 | 996,97 |
| Release | Interpreter | 586,13 | 761,87 | 737,70 | 930,42 |

Quatre modes : cycles 128455200, vidéo SHA-256 116246F6C36E9A953E99E8A334C9E4731B30F2254146C011DFE55ABBCECE162B, PCM SHA-256 4980CC9F56A14F779DBF692807688F7BC147CDA1EAC3E954F61312ABB4AC234C. Restauration état/vidéo/PCM identique. Révision VA4 sans TMSS ; aucun BIOS ajouté artificiellement. La séquence clavier générique modifie la RAM mais pas la vidéo finale ; les tirs réussis et les effets des quatre boutons sont documentés par les captures interactives distinctes.

Deux Justifier : sept contrôles concernés réussis en Debug et Release (nouveau raccordement et protections des topologies existantes). Les axes, gâchettes et Start des deux armes produisent les paquets distincts attendus, avec ou sans manette sur le port A. Dans Lethal Enforcers, mode GUN & GUN sélectionné ; Start du second joueur consomme un crédit et lui rend ses cinq vies ; chaque gâchette diminue uniquement le barillet de son joueur. Deux visées distinctes atteignent les états matériels, aux coordonnées (102,89) et (217,145). Captures natives 256 × 224 et référence jouable conservées. Aucun nouveau protocole ni état matériel ajouté : raccordement au second état Justifier déjà existant.

### Suite de validation — XE-1 AP

- [x] Vérifier les trois axes et les boutons du XE-1 AP, puis son utilisation dans After Burner II.
  - [x] Modifier `Services/Managed.Core.Input.Commands.cs` et `Services/Managed.Core.Input.Hardware.cs` : conserver la lecture existante de la manette de gaz lorsque son axe nommé ne possède aucune association ; éviter de la remplacer par l'axe X du manche principal.
  - [x] Modifier `Sega.Input.Host.Route.Tests.cs` pour contrôler l'indépendance du manche et des gaz, avec et sans association explicite ; exécuter les contrôles concernés en Debug et Release.
  - [x] Modifier `Sega.Input.Host.Route.Tests.cs` pour vérifier séparément les huit identifiants de boutons réellement déclarés par le composant ; corriger les identifiants du banc avant de conserver des captures de tir.
  - [x] Modifier `MegaDrive/Benchmarks/Sega.Input.Games.Cases.json` : remplacer la référence F-22 non attestée par `MdI.AfterBurner2.Xe1Ap`, ROM `After Burner II (USA, Europe).md`, dont la compatibilité analogique est documentée par MAME.
  - [x] Modifier `MegaDrive/Benchmarks/Sega.Input.Games.cs` pour associer séparément les huit boutons et exposer le troisième axe ; produire une référence et plusieurs captures de vol dans `MegaDrive/References` et `MegaDrive/Captures`.
  - [x] Produire les quatre fichiers `MegaDrive/Results/Input.MdI.AfterBurner2.Xe1Ap.Current.<Build>.<Mode>.json` et consigner les vérifications, mesures et limites dans ce document.

### Mega Drive I — Lethal Enforcers, deux Justifier

| Build | CPU | FPS min | moyenne | médiane | max |
|---|---|---:|---:|---:|---:|
| Debug | Dynarec | 58,09 | 61,05 | 61,81 | 61,98 |
| Debug | Interpreter | 48,06 | 50,42 | 51,03 | 52,00 |
| Release | Dynarec | 509,54 | 561,25 | 572,06 | 599,17 |
| Release | Interpreter | 608,66 | 645,11 | 651,59 | 678,96 |

Quatre modes : cycles 128455200, vidéo SHA-256 7D74FE1292BE7A5915F2C648D9EC93B7D053C4D5D915512374846A7D9DF2AA95, PCM SHA-256 4C1BB8AB892E0344699052234FE900C2E2C8CF2834FC3FA9AD2BE7ABF308E00D. Restauration état/vidéo/PCM identique ; compteurs natifs 68000/Z80 actifs uniquement en dynarec. La séquence clavier générique produit une différence de RAM, pas de vidéo finale ; les tirs séparés et la reprise du joueur 2 ont été contrôlés dans les captures interactives.

XE-1 AP : douze contrôles ciblés passent dans les deux builds (trois configurations de repli des gaz, un trajet SDK avec association explicite, huit boutons distincts). Le repli partage la transformation existante de la manette de gaz ; le manche principal ne la pilote plus. After Burner II affiche CONTROL ANALOG JOY : roulis/tangage, vitesse différente à gaz bas/hauts depuis le même état, missile A, Vulcan B et Start/pause constatés. Les autres boutons sont vérifiés au routage matériel, sans leur inventer une fonction en vol. Le banc utilise les identifiants réels A/B/C/D/E1/E2, et la première capture de tir avec identifiants incorrects a été remplacée. Source de compatibilité et commandes : https://wiki.mamedev.org/index.php/Driver:Dempa_Micom_Soft_Analog/Digital_Intelligent_Controller_System .

### Suite de validation — Activator

- [x] Vérifier l'Activator dans un jeu compatible, après les mesures XE-1 AP.
  - [x] Modifier `MegaDrive/Benchmarks/Sega.Input.Games.Cases.json` pour utiliser `MdI.EternalChampions.Activator` avec la ROM européenne ; son manuel officiel décrit explicitement les seize capteurs. Comix Zone n'a pas démarré avec ce protocole et ne compte pas comme validation.
  - [x] Créer `MegaDrive/References/Input.MdI.EternalChampions.Activator.Reference.json` et actualiser son fichier `.state` depuis un combat ; produire plusieurs captures natives `MegaDrive/Captures/Input.MdI.EternalChampions.Activator.*.png` montrant les effets de zones distinctes, sans confondre les seize capteurs.
  - [x] Modifier `MegaDrive/Benchmarks/Sega.Input.Games.cs` pour que la séquence fonctionnelle Activator active réellement des zones associées (F puis C), au lieu des touches génériques Z/X qui ne commandent aucun capteur de ce cas.
  - [x] Produire les quatre fichiers `MegaDrive/Results/Input.MdI.EternalChampions.Activator.Current.<Build>.<Mode>.json` avec le banc existant et consigner les résultats et éventuelles limites ici.

### Mega Drive I — After Burner II, XE-1 AP

| Build | CPU | FPS min | moyenne | médiane | max |
|---|---|---:|---:|---:|---:|
| Debug | Dynarec | 45,60 | 46,00 | 46,02 | 46,18 |
| Debug | Interpreter | 38,94 | 40,29 | 40,50 | 40,98 |
| Release | Dynarec | 277,54 | 283,36 | 284,44 | 288,16 |
| Release | Interpreter | 278,50 | 295,43 | 297,41 | 303,75 |

Quatre modes : cycles 128455200, vidéo SHA-256 DDF4FAC7C811B42D76D6D4714B54B36988D160D52C37B0D57DCD0A5E0F520285, PCM SHA-256 FFA70BC79197502AB96DC65A0AEF843A68D86BFA148BE8C4CD48141B30D71C7F. Restauration état/vidéo/PCM identique, moteurs natifs 68000/Z80 confirmés. Référence stage 1 en vol, captures natives 320 × 224. Aucun gain avant/après attribué à cette correction de raccordement.

Activator : Eternal Champions atteint un combat réel après l’annonce du round ; référence conservée à compteur 94. Panneau 3 haut : déplacement vers l’adversaire ; panneau 3 bas : saut ; panneau 2 haut/bas : attaques distinctes ; panneau 4 haut : accroupissement. Captures inspectées en 320 × 224. Les seize contrôles indépendants des bits matériels restent acquis. Manuel officiel : https://manuals.sega.com/genesismini/pdf/ETERNAL_CHAMPIONS.pdf . Comix Zone n’a pas donné de démarrage avec le protocole natif de ce cas ; il n’est pas compté comme validé et sa cause n’est pas présentée comme établie.

### Suite de validation — Team Player

- [x] Valider les quatre joueurs du Team Player sur Mega Bomberman.
  - [x] Modifier `MegaDrive/Benchmarks/Sega.Input.Games.cs` pour associer aussi le bouton A matériel de chaque manette enfant à une touche distincte ; les deux boutons génériques B/A ne couvrent que B/C de la Mega Drive.
  - [x] Créer `MegaDrive/Temporary/Sega.Input.Preview.Zoom.png` uniquement pour inspecter les petits objets de la capture native ; le supprimer après cette inspection.
  - [x] Créer `MegaDrive/References/Input.MdI.Bomberman.TeamPlayer.Reference.json` et actualiser son fichier `.state` depuis une bataille à quatre joueurs humains ; produire des captures natives `MegaDrive/Captures/Input.MdI.Bomberman.TeamPlayer.*.png` montrant les commandes de chaque joueur séparément.
  - [x] Produire les quatre fichiers `MegaDrive/Results/Input.MdI.Bomberman.TeamPlayer.Current.<Build>.<Mode>.json` avec le banc existant et consigner les résultats et les contrôles d'indépendance dans ce document.

### Mega Drive I — Eternal Champions, Activator

| Build | CPU | FPS min | moyenne | médiane | max |
|---|---|---:|---:|---:|---:|
| Debug | Dynarec | 47,20 | 49,39 | 49,90 | 50,16 |
| Debug | Interpreter | 41,90 | 43,28 | 43,61 | 43,83 |
| Release | Dynarec | 314,66 | 329,18 | 331,40 | 337,37 |
| Release | Interpreter | 323,81 | 343,47 | 347,06 | 357,28 |

Quatre modes : cycles 128455200, vidéo SHA-256 853DF44D9B9FBC2FFE973D11E8C1E748557E5B7960B854E05864377AE2ED264B, PCM SHA-256 E6EE745EB66374A424B83E438EA81C79660674135D683A46734EC29A735612A6. Restauration état/vidéo/PCM identique ; différences de RAM et de vidéo entre séquences neutre et capteurs actifs. Compteurs natifs 68000/Z80 confirmés. Référence de combat après annonce du round ; aucune capture du menu ou de présentation ne sert de preuve de gameplay.

Team Player : Mega Bomberman affiche quatre MAN. Depuis le même état, chaque manette a posé une bombe et déplacé uniquement son personnage : blanc en haut à gauche, noir en bas à droite, rouge en haut à droite, vert en bas à gauche. Quatre captures natives 256 × 224 distinctes sont conservées. Le zoom temporaire a uniquement facilité la lecture de la petite bombe et a été supprimé immédiatement, ainsi que son dossier vide ; aucune capture de preuve n’a été redimensionnée.

### Suite de validation — 4 Way Play

- [x] Valider les quatre joueurs du 4 Way Play sur General Chaos.
  - [x] Modifier `MegaDrive/Benchmarks/Sega.Input.Games.cs` pour afficher les deux systèmes de ports réellement raccordés dans le relevé interactif, avant de conclure sur la détection de l'adaptateur.
  - [x] Créer `MegaDrive/References/Input.MdI.GeneralChaos.WayPlay.Reference.json` et actualiser son fichier `.state` depuis une bataille à quatre joueurs ; produire plusieurs captures natives `MegaDrive/Captures/Input.MdI.GeneralChaos.WayPlay.*.png` montrant les commandes séparées des quatre manettes.
  - [x] Produire les quatre fichiers `MegaDrive/Results/Input.MdI.GeneralChaos.WayPlay.Current.<Build>.<Mode>.json` avec le banc existant et consigner les résultats et les contrôles d'indépendance dans ce document.

### Mega Drive I — Mega Bomberman, Team Player

| Build | CPU | FPS min | moyenne | médiane | max |
|---|---|---:|---:|---:|---:|
| Debug | Dynarec | 70,25 | 71,13 | 70,83 | 72,23 |
| Debug | Interpreter | 56,31 | 57,51 | 57,66 | 58,33 |
| Release | Dynarec | 352,00 | 395,57 | 400,10 | 423,12 |
| Release | Interpreter | 360,14 | 415,75 | 428,30 | 439,52 |

Quatre modes : cycles 128455200, vidéo SHA-256 20C08EB9D996F61DE9A18B312EC7BA6719229E49B8113A446D7ECEA3D0D9A373, PCM SHA-256 5412CB53BF1925C1244A3083F2E13AED0D8FFB6C99EFCAF518CC1D78A664D883. Restauration état/vidéo/PCM identique ; différences de RAM et vidéo entre entrées neutres et actives. Moteurs natifs 68000/Z80 confirmés. Référence à quatre humains après début du chronomètre ; déplacements et bombes de chaque joueur vérifiés séparément.

4 Way Play : ports matériels réellement raccordés [14,14]. Le menu 4 PLAYERS a été confirmé visuellement avant sélection ; quatre équipes Commando sont présentes après GET READY. Depuis le même état, la manette 1 déplace son leader bleu vers la droite, la 2 un autre leader bleu vers le bas, la 3 son leader rouge vers la gauche, la 4 un autre leader rouge vers le bas. Les quatre captures natives 320 × 224 et leurs mots de boutons indépendants sont conservés. Les premiers essais de menu avec impulsions trop brèves n’étaient pas une preuve de défaut du protocole ; celui-ci correspond à la référence Genesis Plus GX et n’a pas été modifié dans cette validation. Manuel : https://segaretro.org/images/0/04/General_Chaos_MD_US_Manual.pdf .

### Mega Drive I — General Chaos, 4 Way Play

| Build | CPU | FPS min | moyenne | médiane | max |
|---|---|---:|---:|---:|---:|
| Debug | Dynarec | 51,86 | 52,70 | 52,83 | 53,05 |
| Debug | Interpreter | 45,67 | 45,89 | 45,89 | 46,13 |
| Release | Dynarec | 351,36 | 366,43 | 370,95 | 374,96 |
| Release | Interpreter | 325,92 | 371,89 | 401,16 | 403,63 |

Quatre modes : cycles 128455200, vidéo SHA-256 F475E716A0D8F0BB9C783B928813B570E8CED11EB1F994171D3FC794D9F35A26, PCM SHA-256 546ED8C13AB4B118B0A5593BE4DED2092143B7A3467E6B3AC515059A4195661B. Restauration état/vidéo/PCM identique, différences de RAM et vidéo entre entrées neutres et actives. En dynarec : 952182 entrées natives 68000 et 527957 Z80 ; en interpréteur : zéro. La dispersion Release interpréteur (325,92 à 403,63 FPS) est conservée explicitement ; aucun gain avant/après attribué à cette validation. Total : 31 scènes, 124 configurations mesurées.

### Concordance du suivi

- [x] Mettre le suivi en accord avec les résultats déjà consignés.
  - [x] Modifier ce document : cocher uniquement les actions de validation déjà démontrées dans les bilans suivants, laisser ouverts les changements annulés, les contrôles Master Tap incomplets et le nettoyage final.

### Suite de validation — J-Cart

- [x] Vérifier les deux manettes matérielles supplémentaires avant de modifier leur présentation SDK.
  - [x] Modifier tests/RetroMediaLab.LocalEmulationTests/Emulation/Sega/SegaEmu/Hardware/Input/Sega.Input.Host.Route.Tests.cs : ajouter un contrôle autonome appelant ReadJCart/WriteJCart réels pour les prises supplémentaires 5/6, boutons distincts, sélection TH commune et restauration du contexte.
  - [x] Modifier ce document après exécution ciblée Debug/Release pour consigner le résultat matériel, séparément de la validation du jeu et des associations SDK encore à réaliser.

J-Cart : le nouveau contrôle autonome passe en Release (375 ms) et Debug (400 ms). Il appelle les méthodes ReadJCart/WriteJCart de la cartouche réelle sur une carte de test possédée et libérée en finally, avec AdditionalPads activé explicitement. Les lectures TH haut/bas sont respectivement 3F7F/1323 pour A sur la première prise et Start sur la seconde ; après permutation des boutons, 2313 ; après restauration, 1323 puis 3F7F à TH haut. Ce contrôle prouve le câblage et la continuité du protocole, pas la détection d’une ROM réelle, les associations SDK ou le gameplay Micro Machines. Aucun changement de production ni mesure de gain associé.

### Activation J-Cart dans le lecteur de cartouches

- [x] Permettre la configuration des deux prises avant lancement, sans forcer la détection matérielle.
  - [x] Modifier Common/Machines/Common/Constants/Storage.Constants.cs, Functions/Storage.Functions.cs et Resources/00-Base/Controller.resx : réutiliser la case du dialogue cartouche pour mémoriser une option J-Cart et afficher son nom invariant.
  - [x] Modifier Common/Machines/Common/Functions/Sega.Input.Topology.cs, Input.Settings.cs et Input.Snapshot.cs : ajouter les prises distinctes J-Cart 1/2 quand cette option est activée, avec choix manette trois/six boutons ou aucune et associations indépendantes.
  - [x] Modifier Emulators/SegaEmu/Services/Managed.Core.Options.cs : laisser les prises supplémentaires déconnectées quand non configurées ; conserver la détection de cartouche existante comme condition matérielle.
  - [x] Modifier tests/RetroMediaLab.LocalEmulationTests/Emulation/Sega/SegaEmu/Hardware/Input/Sega.Input.Host.Route.Tests.cs : vérifier le passage stockage → ports, la persistance, la projection indépendante et le refus matériel implicite sur une cartouche non compatible.
  - [x] Modifier le banc existant MegaDrive/Benchmarks/Sega.Input.Games.cs pour activer explicitement cette option sur le cas J-Cart ; valider Micro Machines 2, conserver plusieurs captures de jeu et les quatre résultats de mesure, puis les consigner ici.


Complément nécessaire à la sous-tâche de topologie : créer Common/Machines/Common/Constants/Sega.Input.Topology.Constants.cs pour y ranger les indices et nombres de prises utilisés par Sega.Input.Topology.cs ; conserver le même type partiel et les valeurs existantes.


La case J-Cart est intégrée au dialogue cartouche existant ; changement de stockage → ExecuteUserChangeAsync → RebuildEditor reconstruit déjà les onglets de ports dans l’application. Aucun composant ni système de réglages parallèle ajouté. Le nom matériel J-Cart est dans la ressource commune 00-Base, sans duplication dans les langues. La sélection des cartouches J-Cart par SegaEmu reste inchangée. Sans activation utilisateur, les manettes additionnelles ne sont plus créées implicitement. Aucun parseur de ROM par nom de fichier n’a été ajouté.

Micro Machines 2 : le menu initial apparaît après la fin de l’introduction ; le premier essai envoyait Start pendant cette transition et choisissait prématurément un joueur. Le cas final choisit explicitement quatre joueurs, chacun confirme son pilote avec sa propre manette (Spider rouge, Chen bleu, Delora jaune, Dave vert). Référence conservée pendant Roller Coaster, après READY. Depuis le même état, B pendant 35 images déplace uniquement la voiture concernée : console 1 rouge, console 2 bleue, J-Cart 1 jaune, J-Cart 2 verte. Quatre captures natives 320 × 224 et Gameplay conservées. Le cumul avec d’autres adaptateurs n’est pas validé par cette course à quatre manettes et aucun nombre supérieur de joueurs n’est revendiqué.

### Mega Drive I — Micro Machines 2, J-Cart

| Build | CPU | FPS min | moyenne | médiane | max |
|---|---|---:|---:|---:|---:|
| Debug | Dynarec | 54,85 | 55,38 | 55,22 | 55,85 |
| Debug | Interpreter | 47,49 | 47,85 | 47,90 | 48,32 |
| Release | Dynarec | 333,48 | 345,99 | 348,58 | 353,42 |
| Release | Interpreter | 358,93 | 365,77 | 366,22 | 373,04 |

Quatre modes : cycles 128455200, vidéo SHA-256 C1A3E74FBB9D0BC5666C6BE5F474F50A7293A7B9E6625E15FF1022F052A26EC1, PCM SHA-256 A549E2D27AE8EDD7A871412E6D74B7CA5CB332EBCEDA51AB2C3FBF9D9560539D. Restauration état/vidéo/PCM identique ; différences RAM et vidéo entre entrées neutres et actives. Aucun gain avant/après annoncé pour cette fonctionnalité nouvelle. Total : 32 scènes, 128 configurations mesurées.

Les 84 contrôles Input ont été relancés dans les deux builds après la modification des types de manettes par défaut ; ils passent. Les deux contrôles supplémentaires de prises vides (port console B vide, puis première prise J-Cart vide) passent aussi dans les deux builds, soit 86 contrôles couverts. Les compteurs natifs du jeu sont 1287821 entrées 68000 et 550399 Z80 dans chaque build dynarec ; zéro en interpréteur.

### Finition des prises J-Cart débranchées

- [x] Préserver les lignes libres lorsque la prise J-Cart est désactivée.
  - [x] Modifier Emulators/SegaEmu/Cartridge/Md.Cartridge.JCart.cs et créer Emulators/SegaEmu/Constants/Md.Cartridge.JCart.Constants.cs : ranger les constantes existantes et retourner les lignes libres pour une prise None, comme pour les autres adaptateurs ; ne pas modifier la lecture des manettes connectées.
  - [x] Compléter Sega.Input.Host.Route.Tests.cs : vérifier les deux octets lus à TH haut et bas avec chacune des prises absente, puis exécuter uniquement ces contrôles Debug/Release.
  - [x] Actualiser uniquement les quatre résultats Micro Machines avec le lecteur final et consigner les résultats et le contrôle des captures conservées dans ce document.

### Ajout demandé — constantes de toutes les extensions, après les tâches Input en cours

- [x] Centraliser toutes les extensions de la liste de SegaEmu sans changer les formats annoncés ni leur ordre.
  - [x] Modifier src/RetroMediaLab.Emulation.Sega/Emulators/SegaEmu/Constants/Content.Constants.cs : ajouter une constante nommée pour chacune des 25 extensions existantes, en conservant ScExtension et toutes les valeurs exactes.
  - [x] Modifier src/RetroMediaLab.Emulation.Sega/Emulators/SegaEmu/Constants/Core.Constants.cs : remplacer les 24 autres chaînes de Extensions par ces constantes, sans ajout ni retrait ; contrôler le consommateur Sega.Media.Load.cs et les autres références concernées.
  - [x] Modifier ce document pour consigner la comparaison de la liste avant/après et la compilation ciblée ; aucun nouveau test reproduisant simplement la liste.

J-Cart débranché : les trois combinaisons de prises absentes et le contrôle de continuation passent dans les deux builds (4/4). Le lecteur renvoie désormais les lignes libres même à TH bas pour une manette absente ; les lectures des manettes connectées gardent leurs valeurs. Les trois contrôles nouveaux portent le total couvert à 89, sans relance des autres contrôles inchangés.

Mesures finales après cette correction, depuis le même état :

| Build | CPU | Médiane avant | Médiane finale | Écart FPS | Min final | Moyenne finale | Max final |
|---|---|---:|---:|---:|---:|---:|---:|
| Debug | Dynarec | 55,22 | 57,87 | +4,80 % | 57,43 | 57,90 | 58,22 |
| Debug | Interpreter | 47,90 | 48,46 | +1,16 % | 47,88 | 48,41 | 49,01 |
| Release | Dynarec | 348,58 | 339,67 | -2,55 % | 332,99 | 341,99 | 349,50 |
| Release | Interpreter | 366,22 | 358,87 | -2,01 % | 356,61 | 360,68 | 365,47 |

Cycles, vidéo, PCM et restauration restent strictement identiques aux valeurs ci-dessus. Ces écarts entre passages ne constituent pas une optimisation démontrée ni une régression attribuée au test de déconnexion. Les captures déjà inspectées sont conservées et les artifacts restent ignorés par Git.

Extensions : les 25 valeurs de CoreConstants.Extensions, après résolution des constantes, correspondent exactement à la liste capturée avant modification, dans le même ordre. ScExtension reste utilisé par Sega.Media.Load.cs ; aucun autre consommateur de ce type propre à SegaEmu n’a été trouvé. Les types homonymes des moteurs tiers restent inchangés. Le module Sega compile en Debug et Release avec zéro avertissement et zéro erreur. Aucun test ni benchmark de jeux inchangés relancé pour cette substitution de constantes.

### Suite de validation — Smash Controller

- [x] Valider les neuf zones du Smash Controller sur Whac-a-Critter.
  - [x] Modifier MegaDrive/Benchmarks/Sega.Input.Games.cs : associer chaque commande Smash.Zone1 à Smash.Zone9 à une touche distincte A à I ; utiliser A/I dans la séquence fonctionnelle automatique au lieu de Z/X non associés, sans changer le protocole matériel.
  - [x] Créer MegaDrive/References/Input.MdI.Whac.Smash.Reference.json et son état depuis une partie réelle ; créer plusieurs captures natives MegaDrive/Captures/Input.MdI.Whac.Smash.*.png montrant les frappes.
  - [x] Produire les quatre fichiers MegaDrive/Results/Input.MdI.Whac.Smash.Current.<Build>.<Mode>.json et modifier ce document pour consigner les commandes vérifiées, les empreintes et les performances.

Smash Controller : Whac-a-Critter (titre affiché Mallet Legend), manche active compteur 98. Neuf associations distinctes A à I produisent les bits matériels 4, 2, 1, 32, 16, 8, 256, 128, 64. Depuis le même état, six images de frappe montrent neuf positions distinctes en trois lignes et trois colonnes ; neuf captures natives 320 × 224 sont conservées et inspectées. La cible de la référence est en bas à droite (le libellé de scène initial indiquant gauche a été rectifié). La frappe de zone 9 produit NO! ; aucun point marqué n’est revendiqué. Aucun changement du protocole matériel n’a été nécessaire. Le banc de fidélité utilise A/I, réellement associés, au lieu de Z/X sans commande Smash.

### Mega Drive I — Whac-a-Critter, Smash Controller

| Build | CPU | FPS min | moyenne | médiane | max |
|---|---|---:|---:|---:|---:|
| Debug | Dynarec | 54,90 | 56,96 | 57,42 | 58,50 |
| Debug | Interpreter | 44,90 | 47,20 | 47,80 | 49,34 |
| Release | Dynarec | 876,70 | 932,16 | 939,77 | 976,06 |
| Release | Interpreter | 801,62 | 873,02 | 842,61 | 980,39 |

Quatre modes : cycles 107524800, vidéo SHA-256 0EBD8250556CAA9C08D07015B96A7DE11D5E4BF5737B3E60828E9959250BE890, PCM SHA-256 3B910C578911402664C60F08E680832C280E7F70B94FFAA8CBC2B6432485DE87. Restauration état/vidéo/PCM identique ; différences de RAM et vidéo entre séquences neutre et frappes actives. Les quatre mesures utilisent la même référence de partie et le protocole 3 (50 images de chauffe, cinq passages de 200 images). Aucun changement de production ni gain avant/après attribué à ce contrôle. Total : 33 scènes, 132 configurations mesurées.

### Suite de validation — Master System Converter

- [x] Valider la carte .sc sur Mega Drive avec le Converter I, sans confondre carte et cartouche.
  - [x] Modifier Common/Machines/Common/Functions/Storage.Functions.cs et renommer ConfigurationFunctions.cs en Configuration.Functions.cs : proposer .sc et .mv sur le lecteur Sega Card, les accepter dans ce logement du Converter I ; conserver le refus du logement absent du Converter II.
  - [x] Modifier Sega.Input.Topology.cs, Input.Settings.cs et Common/Functions/Controller.Functions.cs : décrire et conserver les périphériques Master System lorsque le Converter est sélectionné ; exposer son bouton Pause par le mécanisme de commande existant, inclure PowerBaseConverter dans le raccordement Pause de Emulators/SegaEmu/Buses/Sega.Board.Chip.Wiring.cs et utiliser les constantes de libellés dans Constants/Sega.Input.Commands.cs.
  - [x] Compléter Sega.Machine.Integration.Tests.cs et Sega.Input.Host.Route.Tests.cs : contrôler les logements .sc, les périphériques proposés, leur persistance et la commande Pause ; exécuter les contrôles concernés Debug/Release.
  - [x] Modifier le manifeste et le banc MegaDrive/Benchmarks/Sega.Input.Games.Cases.json et Sega.Input.Games.cs pour ajouter le Converter I avec Woody Pop .sc et son Paddle ; créer les références/captures natives et quatre résultats dans MegaDrive, puis les consigner ici.

Converter : 9/9 contrôles ciblés passent en Debug et Release. Le profil de commandes suit le mode Master System du Converter, y compris le choix générique RetroPad ; les associations restent conservées après application. La commande Pause ne déclenche pas Reset et suit maintenant le raccordement ConsolePausePressed du mode Power Base Converter. Les tests chargent un programme autonome en mémoire ; ils ne sont pas présentés comme une validation de jeu réel. Le lecteur du Converter I accepte les dumps de cartes .mv/.sc dans Cartridge1 ; .sc reste refusé dans le logement cartouche du Converter et le Converter II ne reçoit aucun logement carte fictif.

Woody Pop .sc, Converter I : démarrage direct du fichier original avec le profil huit bits Power Base Converter, aucune copie ni renommage du média. Partie active avec balle en mouvement et score 70 ; Paddle gauche/droite donne les valeurs 12/243 et déplace effectivement la raquette aux deux bords. Captures natives 256 × 192 conservées. Pause via la commande manette : capture strictement identique après 120 images supplémentaires ; seconde impulsion puis 120 images : balle déplacée et image différente, capture Resumed inspectée. Aucun BIOS synthétique utilisé ; Mega Drive I VA4 et adaptateur passif ne nécessitent pas ici de BIOS additionnel.

### Mega Drive I — Master System Converter I, Woody Pop .sc, Paddle

| Build | CPU | FPS min | moyenne | médiane | max |
|---|---|---:|---:|---:|---:|
| Debug | Dynarec | 303,36 | 307,89 | 308,40 | 310,68 |
| Debug | Interpreter | 212,72 | 218,85 | 218,88 | 223,17 |
| Release | Dynarec | 1881,82 | 2375,74 | 2316,62 | 2865,21 |
| Release | Interpreter | 2520,13 | 3054,98 | 2710,53 | 3948,25 |

Quatre modes : cycles 107524800, vidéo SHA-256 79FD4CF4C13BB02D869D5050709C53699DE12A1101DF3AAFA8021378273D27D7, PCM SHA-256 29694C6F46127A1D05F494A101C43E2FF5826B9FBE0F33DDEA338A70BACB276D. Restauration état/vidéo/PCM identique ; différences de RAM et vidéo entre entrées neutres et actives. En mode Master System, le CPU exécuté est le Z80 ; le 68000 ne participe pas à cette charge. Pas de comparaison FPS avant/après attribuée aux filtres de fichiers ni aux descriptions de périphériques hors boucle d’émulation. Total : 34 scènes, 136 configurations mesurées.

### Suite de validation — Pico

- [x] Valider le Pico avec Sonic Gameworld et ses commandes propres.
  - [x] Créer Pico/References/Input.Pico.Sonic.Stylus.Reference.json et son état depuis une activité réelle ; créer plusieurs captures natives Pico/Captures/Input.Pico.Sonic.Stylus.*.png montrant stylet, bouton rouge et pages lorsque ces commandes ont un effet observable.
  - [x] Modifier le banc MegaDrive/Benchmarks/Sega.Input.Games.cs uniquement si une association manquante empêche ces contrôles ; produire les quatre résultats Pico/Results/Input.Pico.Sonic.Stylus.Current.<Build>.<Mode>.json et consigner ici les résultats et limites.


Association manquante confirmée dans le banc Pico : les quatre directions nommées recevaient les touches génériques de frappe ; les remplacer dans Sega.Input.Games.cs par quatre flèches indépendantes avant de poursuivre le menu, sans modifier le protocole de production.


### Correction nécessaire — commandes intégrées du Pico

- [x] Exposer les commandes du Pico sans inventer un connecteur physique.
  - [x] Modifier Common/Machines/Common/Functions/Sega.Input.Topology.cs et Input.Settings.cs : utiliser un profil de commandes Pico à une entrée logique, conserver zéro port dans ModelCatalog, afficher le nom Pico pour cette entrée et garder toutes les commandes du stylet.
  - [x] Compléter Sega.Input.Host.Route.Tests.cs : vérifier que Describe propose cette entrée, que Apply conserve le type Pico et que les axes nommés X/Y atteignent les coordonnées du stylet ; exécuter ce contrôle Debug/Release.
  - [x] Recompiler le banc existant et reprendre Sonic Gameworld avec ces associations réellement décrites, avant de créer une référence de jeu.


Validation complémentaire nécessaire pour le bouton rouge : conserver la référence roulette dans Pico/References/Input.Pico.Sonic.Stylus.Roulette.Reference.state et .json, puis créer la référence principale depuis le jeu Eggman de la page 2. Conserver des captures natives neutre/rouge depuis ce même état ; ne pas attribuer au bouton rouge le lancement de la roulette, qui réagit au contact du stylet sur PUSH.


Le relevé des bits a identifié une seconde erreur du banc : les commandes horizontales sont Pico.Direction.Left/Right, pas Pico.Left/Right. Corriger ces deux identifiants dans Sega.Input.Games.cs, actualiser les associations des deux références JSON et remplacer les captures de boutons concernés après une validation isolée (X doit produire seulement 16, Z seulement 128).

Pico : le modèle matériel garde zéro connecteur de manette. SegaEmu décrit désormais une seule entrée logique nommée Pico pour ses commandes intégrées ; le stylet conserve ses deux axes et les boutons/page changent indépendamment. Le nouveau contrôle Describe → Apply → coordonnées extrêmes passe en Release (381 ms) et Debug (414 ms), sans utiliser de fichier externe. Les deux erreurs d’identifiants du banc ont été corrigées avant les mesures ; les captures associées ont été remplacées.

Sonic Gameworld japonais : deux activités réelles contrôlées. Roulette (page 3) : contact du stylet sur l’anneau, mise 02 → 04 et total 800 → 600 ; même résultat par déplacement/clic souris SDK, bit Pen 128 seul. Contact sur PUSH : tour terminé avec remise des mises à 00 ; un bouton rouge seul ne lance pas cette roulette, aucune telle fonction ne lui est attribuée. Jeu Eggman (page 2) : depuis le même état, la commande rouge (16 seul) et droite (8 seul) font réagir le bras, contrairement aux 12 images neutres (0). Captures natives 256 × 224 et références séparées des deux activités conservées. Les changements de page et la sélection Storyware ont permis de passer entre ces activités ; les écrans de présentation/aide n’ont pas été conservés comme preuves de gameplay.

Contrôle final du stylet virtuel : point placé au centre de la case (coordonnées matérielles 309/526), 12 images de stabilisation, puis contact 128 seul ; la capture Pen.Bet04 montre bien la mise 04 et le total 600. Le précédent clic simultané au déplacement ne suffisait pas à prouver la sélection et sa capture a été remplacée. Le contrôle souris indépendant donne le même résultat à 300/526. Aucun changement de la logique matérielle n’a été appliqué pour ces différences de visée.

### Pico — Sonic Gameworld, jeu Eggman

| Build | CPU | FPS min | moyenne | médiane | max |
|---|---|---:|---:|---:|---:|
| Debug | Dynarec | 65,22 | 65,61 | 65,59 | 65,95 |
| Debug | Interpreter | 55,37 | 56,76 | 56,20 | 59,98 |
| Release | Dynarec | 494,85 | 501,20 | 497,64 | 510,03 |
| Release | Interpreter | 414,52 | 470,36 | 482,38 | 490,59 |

Quatre modes : cycles 107524800, vidéo SHA-256 F169F4E9D38CC30317E23AC7793575AD441206D7DC920CD5229D33386B2F807F, PCM SHA-256 F0DC9102DBBDE5E725AFE0FB7978EC8D1F1639248ECFF52CB944DF644367869D. Restauration état/vidéo/PCM identique. Le scénario automatique modifie la RAM, mais termine après relâchement des commandes avec une vidéo finale identique à la séquence neutre ; son indicateur VideoResponds est donc faux et n’est pas transformé en preuve de réaction. Les captures comparables à 12 images contrôlent séparément le bouton rouge et droite. Les mesures portent sur la référence Eggman, pas sur les explications ni la roulette. Aucun gain avant/après annoncé pour ce raccordement SDK. Total : 35 scènes, 140 configurations mesurées.

### Suite de validation — Mega-CD I et II

- [x] Valider les commandes de Final Fight CD avec les BIOS réels des deux machines, une machine à la fois.
  - [x] Créer MegaCd/References/Input.McdI.FinalFight.Reference.json et son état depuis un combat ; créer plusieurs captures natives MegaCd/Captures/Input.McdI.FinalFight.*.png montrant déplacements, attaque, saut et pause/reprise.
  - [x] Produire les quatre résultats MegaCd/Results/Input.McdI.FinalFight.Current.<Build>.<Mode>.json et les consigner ici avec le BIOS utilisé et les empreintes.
  - [x] Créer MegaCd/References/Input.McdII.FinalFight.Reference.json et son état depuis un combat avec le BIOS Mega-CD II ; créer plusieurs captures natives MegaCd/Captures/Input.McdII.FinalFight.*.png des mêmes commandes.
  - [x] Produire les quatre résultats MegaCd/Results/Input.McdII.FinalFight.Current.<Build>.<Mode>.json et les consigner ici avec le BIOS utilisé et les empreintes.

Mega-CD I, Final Fight CD : BIOS original eu_mcd1_9210.bin, SHA-256 16735DF92FCC1D0FC6A1ECED244867E95281C5006340926082B74E363E073DC4, lu directement dans le dossier Firmware utilisateur. Guy contre Bred dans la rue : bouton B (Z) attaque et score 0 → 100 ; A (C) et C (X) déclenchent un saut dans le réglage de boutons utilisé. Depuis le même état, gauche + saut pendant 48 images déplace Guy vers la gauche ; l’essai de gauche seule pendant une animation de contact ne suffisait pas à établir ce déplacement et sa capture a été remplacée. Pause : hors bande de statut supérieure de 32 lignes, SHA-256 6B21D34ABE1603087C7BB14DC1BA7B127C3CD9CF7566CB61E1BF98FBE4FF846B identique après 120 images ; le bandeau PAUSE clignote normalement. Reprise : la zone de jeu change de nouveau et le combat avance. Captures natives 320 × 224 inspectées. Source des commandes configurables : manuel Sega Final Fight CD, https://www.gamesdatabase.org/Media/SYSTEM/Sega_CD/Manual/formated/Final_Fight_CD_-_1993_-_Sega.pdf .

- [x] Compléter la preuve des moteurs Mega-CD après les validations I/II.
  - [x] Modifier le mode engines du banc Sega.Input.Games.cs pour relever aussi les entrées natives du 68000 secondaire Mega-CD, en dehors des mesures FPS ; écrire les relevés des deux machines dans MegaCd/Results/Input.<Cas>.Engines.<Build>.<Mode>.json et les consigner ici, sans relancer les mesures FPS déjà validées.

### Mega-CD I — Final Fight CD, Guy

| Build | CPU | FPS min | moyenne | médiane | max |
|---|---|---:|---:|---:|---:|
| Debug | Dynarec | 49,94 | 50,57 | 50,71 | 51,16 |
| Debug | Interpreter | 38,12 | 38,68 | 38,78 | 39,13 |
| Release | Dynarec | 259,28 | 271,10 | 270,02 | 283,97 |
| Release | Interpreter | 291,57 | 303,72 | 305,26 | 314,65 |

Quatre modes : cycles 128455200, vidéo SHA-256 DB9185BD0BB0053C179EC416527B9DF053CE412FB692C38F9501D9B3F931765B, PCM SHA-256 1EDC4AD44C1AB9E2DD3CBE36F80AC93C12456B1D80F6E1D4F44176AA12901D27. Restauration état/vidéo/PCM identique, différences de RAM et vidéo entre entrées neutres et actives. Même référence et protocole 3 pour les quatre modes ; pas de comparaison avec les FPS historiques issus d’autres états invités. Total : 36 scènes, 144 configurations mesurées.

Complément nécessaire à la validation Mega-CD II : modifier le banc Sega.Input.Games.cs pour accepter un suffixe Capture dans les commandes interactives, écrire les captures nommées dans le dossier Captures de la machine, et vérifier que ce suffixe est un simple nom de fichier. Cela permet d’enchaîner les commandes depuis la référence dans un seul processus au lieu de redémarrer le banc pour chaque capture. Aucun effet sur les boucles chronométrées.

Mega-CD II, Final Fight CD : nouveau démarrage avec le BIOS original Mega CD - M2 V2.00.bin, SHA-256 FE608A2A07676A23AB5FD5EEE2F53C9E2526D69A28AA16CCD85C0EC42E6933CB, au chemin Firmware utilisateur. Référence propre au BIOS II, sans restaurer celle du modèle I. Attaque B : score 0 → 100 (la valeur 10 précédemment lue sur la capture I a aussi été rectifiée) ; A et C font sauter Guy ; gauche + saut le déplace depuis le même état. Pause : zone sous le bandeau de 32 lignes, SHA-256 E18849FDA746A99C4DC0670AEADDD9D4987C18300D894F50B0CEED92204FC998, identique après 120 images ; reprise : cette zone change. Captures natives 320 × 224 inspectées. Les contrôles et les captures II ont été enchaînés dans un même processus après ajout du suffixe Capture au banc existant.

### Mega-CD II — Final Fight CD, Guy

| Build | CPU | FPS min | moyenne | médiane | max |
|---|---|---:|---:|---:|---:|
| Debug | Dynarec | 49,21 | 49,58 | 49,62 | 50,02 |
| Debug | Interpreter | 38,87 | 39,11 | 39,13 | 39,29 |
| Release | Dynarec | 256,33 | 266,39 | 267,76 | 272,28 |
| Release | Interpreter | 276,71 | 302,75 | 308,33 | 311,03 |

Quatre modes : cycles 128455200, vidéo SHA-256 E4C7277837A0320954758B298B923725E68EF107BCAAED6427F2F127CD0F3155, PCM SHA-256 B83AA7121C64382A00A14BD37C031A3A55D14FC9C905CEA3787D6AFD7830C5ED. Restauration état/vidéo/PCM identique, différences de RAM et vidéo entre entrées neutres et actives. Même référence propre au modèle II et protocole 3 pour les quatre modes. Les références I/II proviennent de leurs démarrages respectifs et ne justifient pas une comparaison de performances entre révisions de puces. Total : 37 scènes, 148 configurations mesurées.

### Preuve des moteurs Mega-CD réellement exécutés

Relevés de 16 images hors chronométrage, avec empreinte de référence identique à celle du fichier FPS correspondant. Les huit contrôles (I/II × Debug/Release × interpréteur/dynarec) passent. Compteurs d’entrées instrumentés dans les CPU, pas des échantillons de profilage.

| Machine | Build | Mode | 68000 principal | 68000 secondaire | Z80 |
|---|---|---|---:|---:|---:|
| McdI.FinalFight | Debug | Dynarec | 59078 | 9064 | 4906 |
| McdI.FinalFight | Debug | Interpreter | 0 | 0 | 0 |
| McdI.FinalFight | Release | Dynarec | 59078 | 9064 | 4906 |
| McdI.FinalFight | Release | Interpreter | 0 | 0 | 0 |
| McdII.FinalFight | Debug | Dynarec | 59163 | 8669 | 4907 |
| McdII.FinalFight | Debug | Interpreter | 0 | 0 | 0 |
| McdII.FinalFight | Release | Dynarec | 59163 | 8669 | 4907 |
| McdII.FinalFight | Release | Interpreter | 0 | 0 | 0 |

Le 68000 secondaire exécute donc bien le moteur natif demandé dans les deux builds et les deux machines ; les trois CPU restent en interprétation dans le mode correspondant. Aucun benchmark FPS ni contrôle fonctionnel déjà acquis n’a été relancé pour ajouter ces compteurs.

### Suite de validation — 32X

- [x] Valider Space Harrier 32X avec les trois vrais BIOS et les commandes de jeu.
  - [x] Créer 32X/References/Input.32X.SpaceHarrier.Reference.json et son état depuis une scène jouable ; créer plusieurs captures natives 32X/Captures/Input.32X.SpaceHarrier.*.png montrant directions, tir et pause/reprise.
  - [x] Produire les quatre résultats 32X/Results/Input.32X.SpaceHarrier.Current.<Build>.<Mode>.json ; si la différence de restauration se reproduit, identifier sa cause et ajouter les actions de correction nécessaires avant de déclarer ce contrôle validé.
  - [x] Modifier le mode engines du banc Sega.Input.Games.cs pour relever les CPU SH-2 de la 32X en complément du 68000/Z80, écrire leurs relevés de 16 images dans 32X/Results et consigner ici les moteurs, les empreintes et les performances.

Space Harrier PAL : partie réellement commandée, déplacements gauche/droite distincts depuis le même état, projectile visible avec B et absent à 12 images neutres. PAUSE apparaît, la capture reste strictement identique pendant 120 images supplémentaires, puis le décor défile et le score avance après reprise. Captures natives 320 × 224 inspectées. Les BIOS 32X_G_BIOS.BIN, 32X_M_BIOS.BIN et 32X_S_BIOS.BIN proviennent directement du dossier Firmware utilisateur ; leurs SHA-256 sont respectivement A2D6B6E1544467E27D404634DE6E6B0A54ED4B3BABB6B71739A260E1BE04EBFC, 4C6128229BD24DAE5F11D3F569CA592665F141BEF26CEF937E2CE4D9B548CC3B et 7BDE4245CE00C51A23A1CE73A881752E7B14DC12416E175352A3807338E04745.

Avant les FPS 32X : modifier Sega.Input.Games.cs pour ajouter un mode verify réutilisant exactement les contrôles fonctionnels et de restauration existants, sans lancer les passages FPS. Écrire Input.32X.SpaceHarrier.Verification.<Build>.<Mode>.json ; si le défaut natif se reproduit, corriger sa cause avant de chronométrer. Aucun résultat attendu n’est modifié.

32X, contrôle préalable sans FPS : le mode verify réutilise les mêmes 120 images fonctionnelles et les 12 images rejouées du banc. Les quatre configurations passent : zéro différence d’état, vidéo et PCM de reprise identiques. Cycles 128455200, vidéo SHA-256 71610476759E84A3A648D749D1F304F4778E52E075F49AAD17F2E71AE5BB0D23, PCM SHA-256 FA4F3474FC9251113ACA2C8F05839BC57D937BDC47E7489BE49F5F1BA83934CE identiques entre modes. L’ancien écart de restauration n’est pas reproduit sur cette nouvelle référence jouable ; aucune correction générale du SH-2 ni modification des résultats attendus n’est revendiquée. Les rapports VerificationOnly ont zéro image chronométrée et aucune valeur FPS (null), ce ne sont pas des benchmarks.

### 32X — Space Harrier PAL

| Build | CPU | FPS min | moyenne | médiane | max |
|---|---|---:|---:|---:|---:|
| Debug | Dynarec | 11,49 | 12,46 | 12,61 | 12,81 |
| Debug | Interpreter | 16,40 | 16,89 | 16,89 | 17,46 |
| Release | Dynarec | 31,19 | 34,09 | 34,97 | 36,45 |
| Release | Interpreter | 46,87 | 48,64 | 48,93 | 50,14 |

Quatre modes : cycles 128455200, vidéo SHA-256 71610476759E84A3A648D749D1F304F4778E52E075F49AAD17F2E71AE5BB0D23 et PCM SHA-256 FA4F3474FC9251113ACA2C8F05839BC57D937BDC47E7489BE49F5F1BA83934CE identiques. Zéro différence après restauration ; état, vidéo et PCM rejoués identiques. Référence SHA-256 2606F9603EF7842D04D867F0BA08E1D7EF65B97F8B0399B1F1704AA9842C3257. Les commandes actives modifient la RAM et la vidéo. Protocole 3, mêmes 50 images de chauffe et 200 mesurées, cinq passages après un passage écarté ; aucune comparaison de gain avec les anciennes scènes. Total : 38 scènes, 152 configurations mesurées.

Le mode dynarec demandé ne prouve pas une exécution native de tous les CPU : les rapports 32X montrent zéro entrée native du 68000 principal et des instructions de repli. Compléter le relevé engines des deux SH-2 ; y conserver le repli réel du 68000 au lieu de déclarer ce CPU natif. Aucun changement de moteur CPU pour cette validation Input.

### 32X — moteurs exécutés, 16 images hors chronométrage

| Build | Mode | 68000 natif / repli | Z80 natif | SH-2 maître x64 / compilations | SH-2 esclave x64 / compilations |
|---|---|---:|---:|---:|---:|
| Debug | Dynarec | 0 / 226437 | 5160 | 21948 / 1728 | 62376 / 160 |
| Debug | Interpreter | 0 / 0 | 0 | 0 / 0 | 0 / 0 |
| Release | Dynarec | 0 / 226437 | 5160 | 21948 / 1728 | 62376 / 160 |
| Release | Interpreter | 0 / 0 | 0 | 0 / 0 | 0 / 0 |

Même référence SHA-256 que les FPS. Les deux SH-2 exécutent les blocs de registres x64 en mode dynarec ; FullNativeInstructions reste à zéro : le backend intégral x64 est inactif. En interprétation, les options de compilation et x64 sont désactivées et les compteurs correspondants restent nuls. Le 68000 utilise son repli dans la scène 32X ; ce constat ne déclenche aucune modification du SH-2 générique dans ce lot Input.

### Suite de validation — SF-7000

- [x] Valider le SF-7000 avec son IPL réel et un logiciel disque utilisant les commandes.
  - [x] Modifier le banc existant Sega.Input.Games.cs pour raccorder LoadIpl et SetDisk comme ManagedCore le fait déjà ; ajouter les cas Disk BASIC et Kamikaze dans Sega.Input.Games.Cases.json avec le firmware original sf7000.rom.
  - [x] Créer SF7000/References et SF7000/Captures pour les références réellement vérifiées : saisie clavier BASIC et commandes en jeu, plusieurs captures natives ; corriger les défauts de raccordement rencontrés avant validation.
  - [x] Produire les résultats concernés SF7000/Results en Debug/Release, interpréteur/dynarec disponibles, puis consigner les commandes vérifiées, BIOS, moteurs, empreintes et performances dans ce document.

SF-7000 : Disk BASIC 1.1P charge avec le véritable IPL ; PRINT 123 fonctionne, puis PRINT 456 après restauration. Les deux captures natives 256 × 192 sont inspectées. Kamikaze présente des graphismes altérés même après démarrage à froid sans restauration ; ne pas le compter comme jeu validé. Vérification complémentaire à ajouter sans modifier le moteur vidéo :
- [x] Ajouter le cas Sf7000.Arcade au fichier Sega.Input.Games.Cases.json avec Complete Arcade Pack Collection, puis produire une capture de diagnostic depuis son démarrage réel pour comparer avec Kamikaze avant toute correction de production.
- [x] Modifier temporairement le mode interactif de Sega.Input.Games.cs pour afficher, hors chronométrage et sans lecture de registre matériel, les états privés SF-7000/FDC après la commande ; retirer ce diagnostic après identification de la cause et conserver la conclusion dans ce document.

SF-7000, validation complémentaire : le catalogue réel contient BOMBER.BAS (et AFOS.BAS, pas FROG.BAS initialement mal lu sur la capture). Le chargement de BOMBER.BAS puis RUN fonctionne ; aucune correction du moteur disque ou vidéo nécessaire pour ce jeu. Le diagnostic privé temporaire, hors mesure, montrait une commande FDC terminée et a été retiré. Depuis la même référence de vol, haut/bas donnent des altitudes différentes et le tir libère une bombe, compteur 250 → 249 ; quatre captures natives 256 × 192 inspectées. Kamikaze reste distinct, non validé, sans nouvelle référence ni benchmark annoncé.

### SF-7000 — Disk BASIC et BOMBER depuis disque Arcade Pack

IPL original sf7000.rom, SHA-256 FAC1A4367C7FC67BDFAB2ECFB2C59E37283B564E04BFFCDB6717478A6C613AFA, lu dans le dossier Firmware utilisateur. Références de BASIC et de jeu distinctes ; protocole 3 habituel, sans diagnostic pendant les FPS.

#### Sf7000.Arcade

| Build | CPU | FPS min | moyenne | médiane | max |
|---|---|---:|---:|---:|---:|
| Debug | Dynarec | 245,99 | 250,15 | 249,51 | 256,37 |
| Debug | Interpreter | 191,09 | 196,33 | 198,37 | 198,81 |
| Release | Dynarec | 3475,56 | 3697,31 | 3704,69 | 3870,92 |
| Release | Interpreter | 2163,32 | 2718,28 | 2702,74 | 3298,78 |

Quatre modes : cycles 107524800, vidéo SHA-256 EECEF49BC7B8539A833892C5F74A054C5A1DFECDD5856FA5364F2D1ED4AFF4F8, PCM SHA-256 6E95A18551969BD023E101E26B40BB8A75959E8C71B395FA930C7EDA6E3A5A45, référence SHA-256 6EA488A82272D37E8A1F2C53E953A1C8F18F647DC4612F0BA7F6822A1FD88928. État, vidéo et PCM identiques après restauration ; commandes actives modifiant RAM et vidéo.
Moteurs Debug : Z80, 459184 entrées natives et 477 blocs construits ; aucun 68000 sur cette machine.
Moteurs Release : Z80, 459184 entrées natives et 477 blocs construits ; aucun 68000 sur cette machine.

#### Sf7000.Basic

| Build | CPU | FPS min | moyenne | médiane | max |
|---|---|---:|---:|---:|---:|
| Debug | Dynarec | 273,75 | 287,27 | 289,15 | 294,53 |
| Debug | Interpreter | 211,08 | 215,71 | 216,57 | 217,58 |
| Release | Dynarec | 2540,74 | 3058,24 | 3006,48 | 3563,73 |
| Release | Interpreter | 2809,51 | 3220,76 | 3340,04 | 3672,65 |

Quatre modes : cycles 107524800, vidéo SHA-256 E64960709571E44944DA3E40BDF6287F3379BAA3F8C9327CDB0D0FC54454EC7D, PCM SHA-256 AC1B6FBFFC939522A2788E97C5BB231609BD70E3069875A9292C9563411B3A6E, référence SHA-256 CCFA99077E517362557DE900AEEBA3524430F879F912973A05F493B23813D113. État, vidéo et PCM identiques après restauration ; commandes actives modifiant RAM et vidéo.
Moteurs Debug : Z80, 459210 entrées natives et 493 blocs construits ; aucun 68000 sur cette machine.
Moteurs Release : Z80, 459210 entrées natives et 493 blocs construits ; aucun 68000 sur cette machine.

Total : 40 scènes et 160 configurations mesurées. Aucun gain avant/après annoncé, ces validations portent sur de nouvelles références. Le jeu BOMBER est validé, pas Kamikaze.

### Suite — Saturn puis Dreamcast, périphériques réellement disponibles

- [ ] Valider les raccordements Saturn sans modifier les CPU ou le moteur vidéo pour le banc.
  - [x] Modifier Sega.Input.Games.cs et son .csproj, créer son complément temporaire Sega.Input.Games.Optical.cs : utiliser ManagedCore.Initialize/SetInput/RunFrame et sa libération finally sur Saturn, comme les consommateurs réels, avec FirmwarePaths depuis le dossier BIOS utilisateur et sessions sous Saturn/Temporary. Le cœur Saturn ne fournit ni sauvegarde SDK ni dynarec SH-2 ; conserver les séquences de commandes pour reprendre les scènes, ne pas inventer ces capacités.
  - [ ] Ajouter dans Sega.Input.Games.Cases.json les logiciels Saturn compatibles présents localement, produire les références et captures natives des commandes effectivement utilisées, puis consigner les périphériques restant sans logiciel compatible dans ce document.
  - [ ] Produire Saturn/Results pour les builds et moteurs réellement disponibles ; consigner FPS, cycles, vidéo, PCM et restauration ici, sans présenter un moteur inexistant comme testé.
- [ ] Valider ensuite Dreamcast dans le même banc et par le même SDK.
  - [ ] Compléter Sega.Input.Games.cs et Sega.Input.Games.Cases.json pour les jeux et périphériques Dreamcast disponibles ; conserver les références et captures natives dans Dreamcast/References et Dreamcast/Captures, sans nouveau framework parallèle.
  - [ ] Produire Dreamcast/Results dans les quatre modes disponibles avec les BIOS originaux et consigner les commandes réellement utilisées, les moteurs, FPS, cycles, vidéo, PCM et restauration ici.

Contrôle supplémentaire à traiter après les machines optiques : les nouveaux contextes SC-3000 ont été vérifiés directement sur la carte, mais ManagedCore.SupportsSaveStates exclut encore HasBasicCartridge. Ne pas confondre la preuve de contexte interne avec son exposition dans le SDK.
- [ ] Modifier Managed.Core.cs pour exposer le contexte BASIC nouvellement complet, conserver les restrictions des autres fonctions non sérialisées ; compléter Sega.Input.Host.Route.Tests.cs avec un contrôle autonome de la capacité SDK et consigner le résultat.

Saturn, Sega Rally PAL : premier gameplay natif 352 × 256 vérifié avec le BIOS européen. B (clavier X dans le banc) accélère de 0 à 150 km/h ; directions changent la trajectoire ; A (Z) freine de 181 à 2 km/h après 120 images, B réaccélère à 75 km/h. Pause : menu EXIT/NO/YES/RESTART, temps de course 0:06:68 et temps restant 54 inchangés après 120 images ; le surlignage clignote et le HUD de transmission passe de rapport 3 / 180 km/h à 4 / 181 km/h, donc aucune identité intégrale de PNG ni immobilité absolue du HUD annoncée. Reprise : chronomètre et déplacement continuent. Captures inspectées ; commandes depuis le démarrage conservées, pas de faux fichier de sauvegarde Saturn.

Référence des commandes : manuel Sega Rally Saturn, https://segaretro.org/images/7/71/Segarally_sat_us_manual.pdf . Ne pas confondre les commandes du Control Pad et celles de Arcade Racer décrites séparément.

### Jeux à fournir pour les périphériques restants

Instruction utilisateur : terminer les tests possibles avec le corpus présent, puis mettre cet objectif en pause en attendant les jeux.

| Machine | Jeu demandé | Périphérique |
|---|---|---|
| Saturn | Cyber Troopers Virtual-On | Twin Stick |
| Saturn | Panzer Dragoon II Zwei | Mission Stick et Shuttle Mouse |
| Saturn | NiGHTS into Dreams | 3D Control Pad |
| Saturn | Virtua Cop 2 | Virtua Gun, deux joueurs |
| Dreamcast | Virtual-On: Oratorio Tangram | Twin Stick |
| Dreamcast | Samba de Amigo | Maracas |
| Dreamcast | Sega Bass Fishing | Fishing Controller |
| Dreamcast | The House of the Dead 2 | Light Gun |
| Dreamcast | Quake III Arena | Clavier et souris simultanés |

Versions Europe lorsqu’elles existent ; la référence Dreamcast Virtual-On peut être américaine ou japonaise. Sources : manuel Twin Stick Sega STN-50 (https://docs.exodusemulator.com/Archives/SSDDV25/segahtml/info/hon/stn50.htm), texte des développeurs de Zwei (https://panzerdragoonlegacy.com/literature/437-panzer-dragoon-ii-zwei-omake), manuel NiGHTS (https://segaretro.org/images/e/e9/Nightsintodreams_sat_us_manual.pdf), manuel Virtua Cop 2 (https://www.gamesdatabase.org/Media/SYSTEM/Sega_Saturn/Manual/formated/Virtua_Cop_2_-_1996_-_Sega.pdf), manuels Dreamcast Samba (https://www.digitpress.com/library/manuals/dreamcast/samba_de_amigo.pdf), Bass Fishing (https://www.digitpress.com/library/manuals/dreamcast/sega_bass_fishing.pdf) et Quake III (https://dreamcastlive.net/files/manuals/q3a_manual.pdf). Les périphériques sans jeu disponible ne sont pas déclarés validés.

- [ ] Après les validations disponibles, supprimer Sega.Input.Games.Optical.cs et les sources/projets/binaires temporaires du banc devenus inutiles, ainsi que les sessions optiques sous Temporary ; préserver les références de commandes, références de jeu et captures inspectées nécessaires à la reprise.

### Saturn — Sega Rally, manette standard, mesure acquise

| Build | CPU | FPS min | moyenne | médiane | max |
|---|---|---:|---:|---:|---:|
| Release | Interpreter | 149,52 | 180,58 | 192,73 | 193,91 |

Référence de commandes SHA-256 0CF33BF8A699A73FB2AE9B2B0BC9947C86D5149EC8013BCAA181E88E2AFF91B9. Vidéo active SHA-256 44AFC9E0B8A61F2D61790380BBC0C3447BE21312567E8ED79845829219ACE740, PCM SHA-256 92182651772A7BD8F78EB212ACEDE36E4EAE1E09FBC8ACE75E401C343E3DCD4E. Les deux rejeux à froid donnent vidéo et PCM identiques ; les commandes actives modifient la vidéo. CPU réellement utilisé : Sh2Core/Sh2Interpreter, horloge 28437500 Hz. Ni compteur cumulatif de cycles ni sauvegarde SDK disponibles : valeurs null, aucun contrôle de restauration prétendu. Cinq passages après un passage écarté, 50 images de chauffe et 200 mesurées, retour à la même référence de commandes avant chaque passage. Dispersion Release importante (149,52 à 193,91 FPS), pas de gain avant/après annoncé. Debug reste à exécuter.

Défaut confirmé pendant la validation Arcade Racer : StartSaturn lisait seulement configuration.Controllers ; la sélection Input.Controllers du SDK était ignorée, ce qui créait un pad au lieu du volant. La référence volant provisoire est invalide et sera remplacée.
- [x] Corriger le raccordement des sélections Saturn avant de reprendre ses références.
  - [x] Modifier Services/Managed.Core.cs : initialiser les ports Saturn avec SegaInputTopology.Requested, qui applique déjà la priorité des associations Input ; isoler cette initialisation pour son contrôle autonome sans BIOS ni fichiers externes.
  - [x] Compléter Hardware/Input/Sega.Input.Host.Route.Tests.cs : vérifier les identifiants matériels des périphériques Saturn choisis via Input, la priorité sur la liste historique et le port None ; exécuter uniquement ces contrôles Debug/Release.
  - [x] Remplacer Saturn/References/Input.Saturn.SegaRally.Wheel.Reference.Commands.json et sa capture après vérification de la véritable présence du volant, puis produire ses preuves de direction analogique.

Sélection Saturn : huit contrôles autonomes réussis en Release (458 ms) et Debug (502 ms). Ils exécutent la même initialisation appelée par StartSaturn et vérifient les identifiants pad, 3D, volant, Mission Stick, souris et pistolet, avec priorité Input sur la liste historique et second port explicitement débranché. Aucun BIOS synthétique ni fichier externe utilisé par ces contrôles ; les validations de jeux gardent leurs véritables BIOS. Le changement est uniquement au démarrage, aucun appel supplémentaire par instruction ou image.

Arcade Racer corrigé : le paquet réel du port A est désormais 13FFFF7F (identifiant matériel 0x13), contre le pad 02 auparavant. La référence et la capture provisoires ont été remplacées par une course en mouvement avec le véritable volant ; la voiture atteint 218 km/h. Les essais analogiques gauche/droite et les mesures de ce périphérique restent à terminer. La référence manette conserve le même type matériel et sa mesure Release reste applicable : aucun chemin de trame modifié par la correction de sélection au démarrage.

Volant : associations SDK LeftStickLeft/Right vers le contrôleur hôte, valeurs matérielles 0x19 et 0xE5 pour X = −0,8 et +0,8 ; paquets observés 13BEFF19 et 137EFFE5. Les captures natives Analog.Left/Right montrent les trajectoires distinctes en course. Contrôle sans toucher aux parseurs optiques, CPU ou vidéo.

### Saturn — Sega Rally, Arcade Racer, mesure acquise

| Build | CPU | FPS min | moyenne | médiane | max |
|---|---|---:|---:|---:|---:|
| Release | Interpreter | 134,93 | 139,58 | 140,10 | 143,61 |

Référence de commandes SHA-256 3C97CF649246C6F408B64C3FAA511EF8156591B0DB2EDC790A2355C799AA63B9. Vidéo active SHA-256 B2E11F1B9D094940DD26140F56E13CE68BF159EE18A3457B49313AF9E30B14FB, PCM SHA-256 D1311C56EAEC20131EB97A443640C78214D5AEB3A3D9D4FC3B66E32024309464. Deux rejeux à froid identiques pour vidéo et PCM. La référence volant est en vue extérieure, à une vitesse et un instant différents de la référence manette en vue cockpit ; aucune comparaison de gain entre ces scènes. Même protocole 50/200 et cinq passages, moteur SH-2 interprété. Debug en cours dans le lancement déjà engagé, sans compilation ou autre émulation concurrente.

Suite nécessaire du même raccordement Saturn, après les mesures déjà lancées :
- [x] Modifier Services/Managed.Core.Input.cs : actualiser la configuration par WithControllerType également pour la branche Saturn de SetControllerPortDevice, et réutiliser sa validation des ports ; conserver le périphérique choisi au prochain démarrage.
- [x] Compléter le mode interactif du banc Sega.Input.Games.Optical.cs pour relever la configuration après changement de périphérique, puis vérifier sur la session Sega Rally le passage volant → Virtua Stick et son paquet réel, sans relancer les FPS des chemins de pad identiques.

Jeux fournis par utilisateur : les neuf images demandées sont maintenant présentes dans G:\Retro\Consoles\SEGA\Saturn et Dreamcast. Poursuivre les validations avant la pause ; la condition « attente des jeux » est levée.
- [x] Compléter Sega.Input.Games.Cases.json avec les images fournies : Saturn Virtual-On/Twin Stick, Panzer Dragoon Zwei/Mission Stick et souris, NiGHTS/3D Pad, Virtua Cop 2/Virtua Gun ; Dreamcast Virtual-On/Twin Stick, Samba/Maracas, Bass Fishing/canne, House of the Dead 2/Light Gun, Quake III/clavier et souris.
- [ ] Créer leurs références et captures de jeu dans les dossiers des machines, puis consigner les commandes réellement vérifiées et résultats dans ce document, une machine et un périphérique à la fois.

Instruction utilisateur : éviter les répétitions déjà interdites ; appliquer un passage FPS après chauffe aux prochains contrôles Saturn. Les statistiques à cinq passages déjà acquises restent conservées ci-dessus.
- [x] Modifier Sega.Input.Games.Optical.cs : remplacer les neuf rejeux de démarrage par un seul, vérifier la scène initiale, chauffer 50 images, mesurer 200 images sans sondes, puis calculer séparément vidéo/PCM sur 120 images ; écrire le protocole 4, sans médiane fictive. Interrompre le lancement répétitif encore incomplet, sans en déclarer de résultat Debug.
- [x] Produire les nouveaux contrôles Debug/Release de Sega Rally avec ce protocole et vérifier leurs empreintes aux mêmes points, puis poursuivre les nouveaux jeux fournis.

### Saturn — protocole court 4, résultats courants

Un seul démarrage rejoué et vérifié, 50 images de chauffe, 200 images chronométrées sans empreintes dans la boucle, puis 120 images pour vidéo/PCM hors chronométrage. Une seule valeur FPS par configuration ; aucune médiane. Les deux builds seront comparés aux mêmes points de cette séquence, distincts des anciens contrôles fonctionnels à 120 images depuis la référence. Les anciennes statistiques ci-dessus restent historiques et ne sont pas utilisées pour annoncer un gain.

| Scène | Build | FPS unique |
|---|---|---:|
| Saturn.SegaRally.Pad | Release | 150,19 |
| Saturn.SegaRally.Wheel | Release | 142,13 |

Saturn.SegaRally.Pad : début FPS FE23FD69DA72CD43C0280969BC64361077DE338DD955492AB715CF32B78754C0, fin FPS 57EF3C19CD7F342B6727AF158CFB3E5562F00E385CE723F9CFF1415D316FA0C5, vidéo après contrôle 630AFF93A66150CC500A58D2864E8E2A1D825789BCF858A2F19920A6A979AEDA, PCM 531F2B4616134F1793CCD9CD22670B82B4A262DCF0B77A11E91206C2A88DB395. DLL F:\GW GUI\artifacts\Tests_Machines\Sega\MegaDrive\Benchmarks\bin\Release\net10.0-windows10.0.19041.0\retromedialab.emulation.sega.dll, SHA-256 8863E181BA023F870DF32B64D4E316E8B9AE7A1391D15D3FE5947BD437533DCC, optimisations JIT désactivées : False.

Saturn.SegaRally.Wheel : début FPS 4B6BF09EEE50E13B955766FF70E5E528665966421FD8755C22484A2331D45EC5, fin FPS CB6A263BD18CD445D11EE4E3495A9B49B4DE80F173F5B4231B67F9DBEF07D4EB, vidéo après contrôle 3F4741809DDD52183EC8A6A073D7552223A8B935C91318FC02F41B6C42A5A585, PCM F0EA56EB52320F220F583EB5B75A7A5F0FE5A6CE4AF39B540C48F5E160156F67. DLL F:\GW GUI\artifacts\Tests_Machines\Sega\MegaDrive\Benchmarks\bin\Release\net10.0-windows10.0.19041.0\retromedialab.emulation.sega.dll, SHA-256 8863E181BA023F870DF32B64D4E316E8B9AE7A1391D15D3FE5947BD437533DCC, optimisations JIT désactivées : False.
Protocole 4, manette Debug : 33,46 FPS sur un passage. Les empreintes de scène initiale, début et fin des FPS, vidéo finale et PCM des 120 images hors mesure sont strictement identiques au Release ; même fichier de commandes de référence. Identité de build vérifiée : optimisations JIT désactivées en Debug, actives en Release ; SHA-256 DLL Debug 2318AF11E8766B7AF3A63956F65199E596DE35916967BB3A15EE34CD5495A195. Aucun contrôle de sauvegarde Saturn ni compteur de cycles inexistant inventé.

Rectification : le nouveau passage Release manette était redondant après sa validation déjà acquise ; seul le Debug restait incomplet. Ne plus relancer ce pad ni ses validations réussies pour les prochains changements de banc ou les périphériques distincts.

Protocole 4, Arcade Racer Debug : 31,30 FPS, empreintes initiales, début/fin des FPS, vidéo finale et PCM strictement identiques au Release ; optimisations JIT désactivées en Debug, DLL SHA-256 2318AF11E8766B7AF3A63956F65199E596DE35916967BB3A15EE34CD5495A195. Les quatre configurations disponibles de Sega Rally sont terminées ; ne pas relancer le pad ou le volant pour un changement du banc.

Changement Saturn en cours de session : la configuration interne suit le choix SDK. Passage Arcade Racer (13FFFF7F) → Virtua Stick, puis paquets 02BEFF et 027EFF pour gauche/droite avec accélération ; les deux captures montrent le jeu en course. Le Virtua Stick utilise exactement le protocole pad et les mêmes descriptions de commandes que la manette standard ; aucune nouvelle campagne FPS pad relancée. Le module Sega compile en Debug et Release avec zéro avertissement et zéro erreur. Les huit contrôles de sélection précédents restent acquis ; ce raccordement ne change pas le traitement par trame.

- [x] Compléter Sega.Input.Games.cs et Sega.Input.Games.Optical.cs pour les essais suivants : associations L2/R2 et des deux sticks du Twin Stick, axes secondaires du Mission Stick ; conserver séparément la configuration initiale et finale des séquences interactives afin que les changements de périphérique soient rejouables depuis leur véritable état initial.

Virtual-On Saturn : écran Sega visible, puis écran noir en 704 × 256 ; le paquet Start/tir est bien 02F3FF. Aucune référence de gameplay ni mesure FPS ne sera créée pour un écran noir.
- [ ] Ajouter temporairement à Sega.Input.Games.Optical.cs un relevé des PC SH-2, état CD et présence audio après les commandes, sans lecture de registre ayant un effet matériel ; identifier la catégorie du blocage et conserver le diagnostic dans ce document, puis retirer le relevé.

Classement corrigé selon la demande explicite : chaque machine conserve ses propres scénarios ; aucun banc global dans Tools.
- [x] Déplacer le code Saturn utile vers Saturn/Benchmarks/Saturn.Input.Games.cs, créer son entrée Saturn.Input.Runner.cs et son projet Saturn.Input.Games.csproj ; retirer les sondes SH-2/CD.
- [x] Répartir le manifeste par famille dans <Machine>/Benchmarks/<Machine>.Input.Games.Cases.json ; déplacer le candidat SF-7000 dans SF7000/Temporary et supprimer les sources, aperçu et binaires propres au banc mélangé terminé sous MegaDrive/Benchmarks.
- [x] Compiler uniquement le banc Saturn nécessaire aux tests suivants ; ne relancer aucun jeu déjà validé pour vérifier ce rangement.

Classement réalisé : le banc actif Saturn est autonome sous Saturn/Benchmarks, avec uniquement sept scénarios Saturn. Les autres scénarios sont répartis par famille ; MegaDrive/Benchmarks ne conserve que son manifeste MegaDrive. Le candidat SF-7000 est revenu dans SF7000/Temporary. Les sources et binaires du banc mélangé ont été supprimés après consolidation des validations terminées ; aucune capture de gameplay ni référence validée supprimée. Les sondes SH-2/CD et leur dump RAM ont été retirés. Virtual-On reste non validé : écran noir, aucune mesure FPS ni preuve de périphérique en jeu retenue ; origine non établie, aucun défaut préexistant affirmé et aucun code CPU/vidéo modifié.

Panzer Dragoon Zwei / Mission Stick : IPL et écran Sega Presents affichés, puis écran noir persistant après plusieurs impulsions Start jusqu’à environ 900 images. Le périphérique réellement créé est 0x15, paquet neutre 15FFFF7F7F81, Start 15F7FF7F7F81. Aucun gameplay, aucune preuve de visée/tir et aucun FPS retenus. Le test souris du même jeu reste en attente de son démarrage ; ne pas répéter ce démarrage seulement pour changer le périphérique. Poursuivre les autres jeux Saturn ; ne pas rouvrir le diagnostic SH-2/CD abandonné.

NiGHTS atteint le titre puis la création du journal et la sélection de rêve. Sa RAM de sauvegarde change pendant cette création ; le rejeu doit repartir de la même RAM persistante initiale, pas du journal déjà créé.
- [x] Créer References/Input.Saturn.Nights.ThreeDPad.Initial.Backup.bin depuis le fichier de sauvegarde temporaire antérieur au démarrage actuel ; modifier Saturn.Input.Games.cs pour préserver puis rétablir cette référence initiale au démarrage de chaque cas, sans toucher aux sauvegardes utilisateur.

### Suite des captures Saturn
- [x] Créer dans Saturn/Captures les PNG NiGHTS montrant plusieurs positions en gameplay et la pause ; enregistrer References/Input.Saturn.Nights.ThreeDPad.Reference.Commands.json avec la scène contrôlable et son état initial persistant.
- [x] Modifier ce document avec les résultats du rejeu et les mesures Debug/Release NiGHTS, sans relancer Sega Rally.
- [x] Modifier le candidat Panzer dans Saturn/Temporary par une attente prolongée, puis consigner la durée exacte et conserver uniquement des captures de gameplay si le jeu démarre.

Rectification Panzer : le noir a été observé des images 624 à 936, soit seulement 6,24 secondes certaines à 50 Hz. La dernière observation est 10,08 secondes après Sega Presents (image 432), sans connaître le début exact du noir. Cette attente ne suffit pas à établir un blocage.

NiGHTS : rejeu à froid Release identique après restauration de la BRAM initiale (65 536 octets). Captures gameplay 352 × 240 : déplacement analogique droit, gauche/profondeur avec A, pause, reprise. Aucun effet de saut attribué à A sur la seule base du paquet ; le déplacement de Claris est visible. Le contrôleur transmet 16FFFFE57F0000 à droite et 16FBFF19B20000 à gauche/profondeur avec A. Compilation du banc Debug et Release : zéro avertissement, zéro erreur.
NiGHTS / 3D Control Pad : Debug interpréteur 16,43 FPS, Release interpréteur 121,37 FPS (passage unique, 50 images de chauffe, 200 mesurées). Rejeu, vidéo initiale, vidéo début/fin FPS, vidéo finale fonctionnelle, PCM et empreintes des commandes et BRAM initiale identiques entre builds. Aucun dynarec Saturn disponible. Les deux PNG de pause séparés de 120 images sont strictement identiques (SHA256 BD933129427674F07738CE65BFE1E4E6DE3E63E5323FAC4F5B22DB9011F54675). Limite : la compilation du banc Debug a eu lieu pendant l’exécution Release ; la valeur Release est indicative et ne démontre aucun gain. Aucune comparaison avant/après de performances revendiquée.
Panzer Zwei : attente prolongée terminée à l’image 4248, écran toujours noir. Depuis la première observation noire à l’image 624 : 3624 images, soit 72,48 secondes PAL, avec Start entre les attentes. Aucun PNG noir promu comme capture de gameplay, aucun FPS retenu ; origine non établie.
- [x] Remplacer dans Saturn/Results la mesure Release NiGHTS indicative par un passage isolé, sans compilation ni autre cœur actif ; consigner la valeur définitive ici.
- [x] Renommer Saturn/Captures/Input.Saturn.Nights.ThreeDPad.Analog.Left.Jump.png en Input.Saturn.Nights.ThreeDPad.Analog.Left.Depth.png : la capture prouve le déplacement, pas un saut.

Passage Release NiGHTS isolé : 89,08 FPS ; il remplace la valeur indicative précédente. Passage unique, aucune comparaison avant/après ni conclusion de régression. Rejeu initial identique. Debug : 16,43 FPS. Les images et le PCM comparés restent identiques.
Virtua Cop 2 / Virtua Gun : noir aux images 732 et 1644, puis lecteur CD du BIOS visible à l'image 3444 (Start Application, 44 pistes). Le démarrage doit être poursuivi depuis le BIOS ; aucun blocage noir établi. Périphérique réel 0x25. Aucune scène jouable ni mesure FPS retenue à ce stade.
Virtua Cop 2 : Start Application confirmé avec pad numérique (A), puis retour au lecteur CD du BIOS après 2712 images supplémentaires (54,24 s). Le gun seul ne permettait pas cette confirmation dans le BIOS. Aucun gameplay atteint : validation Virtua Gun encore manquante, aucune capture BIOS présentée comme gameplay. Cœur fermé proprement.

### Banc Dreamcast et poursuite des périphériques
- [x] Créer Dreamcast/Benchmarks/Dreamcast.Input.Games.csproj et Dreamcast.Input.Runner.cs à partir des mécanismes existants : uniquement scénarios Dreamcast, SDK Input, BIOS du dossier firmware, D3D11 synchrone sans OIT, SH-4 sélectionnable, ARM7/DSP natifs.
- [x] Créer Dreamcast/Benchmarks/Dreamcast.Input.Games.cs pour les commandes interactives, captures natives, références de contexte et mesures séparées ; libérer le cœur dans finally. Supprimer ces sources/binaires temporaires à la clôture après consolidation des résultats.
- [ ] Créer les références et PNG Dreamcast/Captures des scènes jouables réellement atteintes, un périphérique à la fois ; compléter ce document avec les contrôles effectivement vérifiés et les limites.
- [ ] Créer Dreamcast/Results pour Debug/Release et SH-4 interpréteur/natif depuis les mêmes références, 50 images de chauffe et 200 mesurées ; consigner les moteurs réellement exécutés, images, PCM, cycles disponibles et restauration, puis supprimer les instruments temporaires à la clôture.

### Correction nécessaire au démarrage Dreamcast
- [x] Modifier Chips/Controllers/Sega/Holly/Services/G2/Holly.G2.Dma.Suspend.cs pour canoniser les adresses des callbacks de suspension selon le masque du banc existant : l'accès miroir est déjà accepté par RegisterBank, mais le callback utilise son adresse non masquée comme indice.
- [x] Compléter tests/RetroMediaLab.Chips.Tests/Controllers/Sega/Holly/Holly.G2.Dma.Tests.cs avec lecture/écriture des quatre canaux par les alias du bus, puis exécuter uniquement ces contrôles Debug/Release ; compiler le banc concerné et reprendre le jeu. Aucun changement de comportement DMA demandé.

G2 : les huit alias des quatre registres SUSP reproduisent le débordement avant correction. Les callbacks canonisent maintenant l'adresse avec le masque déjà utilisé par RegisterBank avant de consulter les registres et de comparer les canaux. 19/19 contrôles G2 réussis en Debug et Release, dont ces huit alias. Le test distingue le bit de demande interne (0x01) du statut lisible (0x10), conformément au masque existant 0x30 ; aucun masque matériel modifié. Pas de gain de performances revendiqué. Banc Dreamcast compilé sans avertissement ni erreur.

### Twin Stick Dreamcast — directions indépendantes
- [x] Modifier Common/Machines/Common/Functions/Input.Settings.cs et Input.Snapshot.cs pour exposer et conserver les deux axes de chacun des deux leviers du Twin Stick, en réutilisant les identifiants SDK existants et sans traduction des symboles d'axes.
- [x] Ajouter Services/Managed.Core.Dreamcast.Input.TwinStick.cs et ses constantes dédiées pour projeter les deux leviers sur D-pad et D-pad2 Maple ; modifier le poll existant uniquement pour ce périphérique. Le paquet Twin Stick de référence Flycast utilise les deux groupes de directions, contrairement au contrôleur ordinaire.
- [x] Compléter Sega.Input.Host.Route.Tests.cs avec les huit directions indépendantes via instantanés SDK, clavier et axes hôtes ; modifier Dreamcast.Input.Runner.cs pour utiliser ces associations réelles, puis compiler et exécuter uniquement ces tests Debug/Release.
- [ ] Remplacer les captures provisoires Virtual-On Dreamcast par plusieurs scènes de gameplay vérifiant les commandes, puis compléter la référence et ce document ; aucune capture de transition n'est une preuve de mouvement.
- [x] Renommer Services/ManagedCore.Dreamcast.Input.cs en Managed.Core.Dreamcast.Input.cs avec son raccordement Twin Stick ; les inclusions SDK sont implicites, rechercher les références de chemin concernées.
- [x] Compléter Input.Settings.cs pour afficher les quatre boutons et Start du Twin Stick Dreamcast (le repli générique n'en exposait que deux), et Sega.Input.Host.Route.Tests.cs pour vérifier leurs bits Maple par le SDK ; réutiliser les libellés existants sans nouvelle traduction.

Twin Stick Dreamcast : 13/13 contrôles ciblés Debug/Release, dont huit directions testées chacune au clavier et par axes hôtes, quatre boutons et Start. Les identifiants génériques SDK conservent leur projection existante : B→A matériel (bit 2), A→B (bit 1), Y→X (bit 10), X→Y (bit 9). Aucun libellé traduit ajouté. Source du paquet et des deux D-pad : https://github.com/flyinghead/flycast/blob/master/core/hw/maple/maple_devs.cpp .
Virtual-On Dreamcast atteint Mission 01 avec Temjin. Captures natives 640 × 480 inspectées : avance avec les deux leviers, levier gauche seul et droit seul depuis le même contexte (orientations différentes), commande A/X abaissant la jauge centrale de 100 % à 48 %. Les autres boutons atteignent Maple, mais leur effet turbo en jeu et la pause en combat ne sont pas encore validés ; Start a été vérifié dans les menus. Les artefacts restent locaux, aucun commit.

#### Virtual-On Dreamcast — mesures de la référence Mission 01
| Build | SH-4 | FPS | Cycles / 200 images | Restauration vidéo |
|---|---|---:|---:|---|
| Debug | Sh4Interpreter | 10,17 | 667 274 944 | Identique |
| Debug | Sh4RecompilerDriver | 28,71 | 667 274 944 | Identique |
| Release | Sh4Interpreter | 95,07 | 667 274 944 | Identique |
| Release | Sh4RecompilerDriver | 90,14 | 667 274 944 | Identique |

Un seul passage par configuration, 50 images de chauffe et 200 mesurées, depuis la même empreinte de contexte. D3D11, OIT désactivé, rendu synchrone. ARM7 configuré natif ; DSP configuré x64 mais Stopped=true dans la scène, donc aucune exécution DSP active revendiquée. Le type réel de l'exécuteur SH-4 est relevé. Aucun compteur exact d'instructions ajouté dans les chemins d'exécution. Pas de référence FPS avant : le démarrage échouait sur l'alias G2. Aucun gain avant/après annoncé.

Fidélité : PCM identique entre Debug et Release pour chaque moteur, cycles identiques partout, restauration de l'image après le même contexte réussie dans les quatre cas. En dynarec, toutes les empreintes vidéo concordent entre builds. En interpréteur, l'image en fin des 200 images concorde, mais les images de début et de fin de la séquence fonctionnelle diffèrent. Entre interpréteur et dynarec, PCM et certaines images diffèrent : équivalence globale des moteurs non établie ; aucune correction CPU/vidéo effectuée pour masquer ces écarts. Ces mesures décrivent cette scène et ne se comparent pas aux FPS Taxi 2.

### Maracas Dreamcast — boutons spécifiques
- [x] Ajouter Constants/Dreamcast.Input.Maracas.Constants.cs et Services/Managed.Core.Dreamcast.Input.Maracas.cs ; modifier Managed.Core.Dreamcast.Input.cs pour projeter les boutons C/D/Z déjà décrits dans les réglages vers leurs bits Maple spécifiques. Le paquet Maracas autorise C/B/A/Start/Z/D (masque existant 0xf6f0), alors que la projection générique ne transmettait pas C/D/Z.
- [x] Compléter Sega.Input.Host.Route.Tests.cs pour les six boutons Maracas via le SDK et le paquet réel, compiler et valider Debug/Release ; ajouter le rejeu du candidat dans Dreamcast.Input.Games.cs pour reprendre le menu existant après compilation, sans créer de référence de gameplay à partir d'un menu.
- [ ] Créer plusieurs captures Dreamcast/Captures uniquement après contrôle effectif des maracas dans une partie ; compléter sa référence et les résultats dans ce document.
- [x] Renommer les PNG Samba de positions selon l'effet réellement observé (Left.Upper/Lower, Right.Middle/Lower) et supprimer uniquement ses captures redondantes d'une image, la capture noire de transition et l'ancien essai sans point ; modifier la description de la référence Easy avec les deux impacts réussis et la réserve sur la reprise.

Maracas : 6/6 contrôles des bits spécifiques et du paquet réel réussis en Debug et Release. C est le bouton de la maraca gauche et Start celui de droite ; B/A sont les secousses gauche/droite. D/Z signalent les pertes de connexion, pas des boutons de jeu ordinaires ; ne pas présenter leurs impulsions comme des commandes de gameplay. Référence : https://dreamcast.wiki/Maracas . Les quatre axes restent ceux du paquet de référence Flycast, sans filtrage analogique inventé.

Samba / Samba de Janeiro, Easy : captures 640 × 480 inspectées. Positions gauche haute/basse et droite milieu/basse distinctes depuis le même contexte ; deux secousses synchronisées sur les cibles centrales produisent deux YAY et un score de 200 points. C quitte la sélection VMU sans ajouter de VMU fictive. Start ouvre la pause ; confirmer le choix Restart lance un redémarrage, pas une reprise : aucune reprise revendiquée. Le PNG noir de transition et les PNG redondants ont été supprimés ; les captures réelles de jeu et de pause sont conservées.

| Build | SH-4 | FPS | Cycles / 200 images | Restauration vidéo |
|---|---|---:|---:|---|
| Debug | Sh4Interpreter | 12,30 | 667 274 944 | Identique |
| Debug | Sh4RecompilerDriver | 39,12 | 667 274 944 | Identique |
| Release | Sh4Interpreter | 100,59 | 667 274 944 | Identique |
| Release | Sh4RecompilerDriver | 104,51 | 667 274 944 | Identique |

Protocole identique à Virtual-On : référence unique, 50 images de chauffe, 200 mesurées, un passage par configuration, D3D11 synchrone sans OIT. ARM7 natif configuré ; DSP natif x64 et Stopped=false. Aucun nombre exact d'instructions revendiqué. Entre Debug et Release : PCM identique pour chaque moteur ; images début/fin FPS identiques pour chaque moteur ; image finale fonctionnelle identique en dynarec, différente en interpréteur. Entre interpréteur et dynarec, deux empreintes PCM distinctes : équivalence globale des moteurs non établie. Pas de référence avant mesurable avec les mêmes commandes complètes ; aucun gain avant/après annoncé.
### Twin Stick Dreamcast — commande D
- [x] Compléter Dreamcast.Input.TwinStick.Constants.cs, Managed.Core.Dreamcast.Input.TwinStick.cs et Input.Settings.cs pour exposer le bit D déjà accepté par le paquet Twin Stick, via l'identifiant SDK Select disponible ; compléter le cas de boutons dans Sega.Input.Host.Route.Tests.cs et l'association Space du banc. Aucun autre périphérique ne doit changer.
- [x] Produire Dreamcast/Captures pour l'effet de D dans Virtual-On depuis le contexte existant, puis consigner son comportement réel et les tests Debug/Release, sans relancer ses FPS.

Twin Stick / D : six contrôles de boutons (dont D via Select) réussis en Debug et Release ; D ouvre réellement le menu PAUSE dans Virtual-On. Deux captures séparées de 120 images sont strictement identiques, SHA256 9052589B23A91AFCE2016A1848CC5555F6714FF89C7442AD627858587738F4A6. Une seconde pression D reprend la partie, capture inspectée ; Start ne confirmait pas Continue dans ce menu. Les anciens résultats FPS restent acquis : aucune commande D injectée dans leur séquence. La réserve précédente concernant cette pause est levée.
Bass Fishing / canne : Lodge atteint, lancer observé (ligne 1,7 m), mouvements latéraux et moulinet actifs ; longueur 13,2 → 8,8 m pendant le rembobinage, puis 8,5 m à l'arrêt. Start met en pause ; captures séparées de 120 images strictement identiques, SHA256 4511814582DC77C1E991006DDE7DD93F37E070F42C1C3B493A5FC737D69EFC5A. Aucune prise de poisson ni vibration de prise revendiquée. L'axe d'accélération Z existe dans le paquet mais n'est pas encore raccordé depuis les associations hôtes ; cette réserve reste à traiter, sans prétendre que tous les axes ont été testés.

### Compléter l'axe Z de la canne
- [x] Modifier Common/Machines/Common/Constants/Sega.Input.Commands.cs, Functions/Input.Settings.cs et Functions/Input.Snapshot.cs pour exposer Fishing.Z.Negative/Positive et réutiliser le projecteur d'axes SDK ; ajouter Managed.Core.Dreamcast.Input.Fishing.cs pour transmettre cette valeur au troisième axe Maple, avec son setter dans Maple.Machine.cs. Aucun changement de contexte nécessaire : cet axe existe déjà dans l'état Maple.
- [x] Compléter Sega.Input.Host.Route.Tests.cs avec Z négatif/neutre/positif au clavier et par source hôte, puis vérifier le véritable octet A2 du paquet de canne en Debug/Release. Ajouter les associations F/G au banc et retirer sa réserve Z une fois le raccordement prouvé ; ne pas relancer les FPS dont la séquence ne configure pas cet axe.

| Bass Fishing | Interpréteur | Dynarec |
|---|---:|---:|
| Debug | 10,98 FPS | 31,90 FPS |
| Release | 105,53 FPS | 87,01 FPS |

Même contexte, 50 images de chauffe, 200 mesurées, un passage par mode ; 667 274 944 cycles dans chaque mode. Vidéo après restauration identique dans trois cas, différente en Debug interpréteur : ce contrôle reste non validé, sans modification de son résultat attendu. Entre builds, vidéo complète et PCM concordent en dynarec ; en interpréteur, image de début et PCM concordent mais les images suivantes diffèrent. Deux empreintes PCM entre moteurs : équivalence globale non établie. Ces mesures précèdent l'ajout du raccordement Z et n'injectent aucune commande sur cet axe. Aucune optimisation ni comparaison avant/après revendiquée.

Axe Z de la canne : raccordement SDK complété, définitions Z−/Z+ disponibles sans traduction de ces symboles. Trois positions (négatif/neutre/positif) vérifiées chacune au clavier et par gâchette hôte, dans le véritable octet A2 du paquet : 0/128/255, autres axes conservés au centre. 3/3 tests en Release et 3/3 en Debug. La réserve de raccordement Z est levée ; son effet spécifique dans le jeu n'est pas revendiqué. Aucun champ de contexte ajouté : le troisième axe Maple préexistait. Source des axes A1–A6 : https://github.com/flyinghead/flycast/blob/master/core/hw/maple/maple_devs.cpp .

### Pistolet Dreamcast — raccordement complet
- [x] Modifier Input.Settings.cs, Input.Snapshot.cs et InputSettingsFunctionsConstants.cs pour exposer directions, A/B, Start, rechargement et axes de visée par les contrats SDK ; réutiliser la traduction commune Emulation.Controller.Action.Reload.
- [x] Ajouter Constants/Dreamcast.Input.LightGun.Constants.cs et Services/Managed.Core.Dreamcast.Input.LightGun.cs pour transmettre les positions souris/axes au repère 640 × 480 déjà attendu par PowerVR2, et le rechargement hors écran ; ajouter le setter symétrique de ReadAbsolutePointer dans Maple.Machine.cs et raccorder le poll existant.
- [x] Compléter Sega.Input.Host.Route.Tests.cs pour les positions par axes/clavier/souris, le tir et le rechargement dans le paquet réel ; modifier le banc pour associer clic gauche/droit à tir/rechargement, puis compiler et exécuter uniquement ces contrôles Debug/Release.
- [x] Produire les captures de tirs, impacts et rechargement dans House of the Dead 2, puis ses résultats dans les quatre modes et le bilan ici.

Pistolet Dreamcast : six tests autonomes réussis en Release (406 ms) et Debug (558 ms), avec clavier et axes pour centre/bords, souris conservant sa position après arrêt, tir et bit de rechargement dans le paquet réel. Aucun changement dans les calculs des compteurs PowerVR2. Réutilisation de la traduction commune Reload, aucun nouveau texte à traduire. La validation en jeu reste distincte.
House of the Dead 2 : menus et démarrage Arcade atteints. Le titre du premier chapitre reste affiché à l'image totale 6804 (avec 2412 images, environ 40,2 secondes, depuis sa première observation à l'image 4392). Aucun impact ni rechargement en partie confirmé ; aucune capture de logo présentée comme gameplay et aucun FPS retenu. Les six contrôles de raccordement ne remplacent pas cette validation en jeu. Session fermée proprement.

### Quake III — clavier et souris simultanés
- [x] Modifier Dreamcast/Benchmarks/Dreamcast.Input.Games.Cases.json pour regrouper les deux cas encore non exécutés en une partie avec clavier A et souris B ; modifier Dreamcast.Input.Runner.cs pour configurer ce second port sans créer un autre banc.
- [x] Créer plusieurs PNG de gameplay Quake III après vérification des déplacements, visée et tir, puis une référence commune et ses résultats Debug/Release interpréteur/natif dans Dreamcast/References et Results ; consigner les commandes effectivement vérifiées ici.
- [x] Compléter Input.Settings.cs et InputSettingsFunctionsConstants.cs pour exposer le bouton central de la souris Maple dans les réglages, avec sa traduction commune existante ; ajouter son contrôle de description à Sega.Input.Host.Route.Tests.cs. Ajouter MouseMiddle/MouseWheel au protocole du banc pour vérifier saut et molette en jeu, sans modifier le protocole matériel déjà présent.

Quake III : partie Introduction avec Crash, clavier A et souris B simultanés, préréglage 2 du jeu. W/S déplacent le joueur ; récupération du shotgun, tir gauche (10 → 9 cartouches), rotation à la souris et changement vers Machinegun par molette observés dans les PNG natifs 640 × 480. Le bouton central est exposé dans les réglages, avec traduction commune existante ; son test SDK passe en Debug et Release. La capture suivant sa pression seule ne suffit pas à affirmer une validation indépendante du saut.

| Quake III | Interpréteur | Dynarec |
|---|---:|---:|
| Debug | 14,24 FPS | 94,88 FPS |
| Release | 128,31 FPS | 143,36 FPS |

Même contexte SHA256 F32BB094A8E76CF8D2DE75AD930B378FDD80A38B9E3C8F9ED159376D06E702C9 ; 50 images de chauffe et 200 mesurées, un passage par mode. 667 275 392 cycles et PCM identiques dans les quatre modes. Restauration vidéo identique dans chaque mode ; images début/fin identiques entre builds pour chaque moteur, différentes entre interpréteur et dynarec. Pas de référence avant équivalente, donc aucun gain revendiqué. Sessions fermées proprement. Les validations des autres jeux n'ont pas été relancées.
### Validation restante du pistolet Dreamcast
- [x] House of the Dead 2 — autre mode de jeu
  - [x] Modifier Dreamcast/Temporary/Input.Dreamcast.HouseDead2.Gun.Candidate.Commands.json pour repartir du menu déjà atteint, choisir Training et écrire les captures de tirs/rechargement sous Dreamcast/Captures uniquement si le gameplay est réellement affiché.
  - [x] Ajouter le résultat vérifié dans ce document ; si Training fonctionne, écrire la référence et les quatre résultats de performance par le banc existant, sans relancer les autres jeux.

House of the Dead 2 : la réserve de gameplay du pistolet est levée par Training 1. La scène 3D montre le zombie et le civil ; tirs aux axes puis à la souris avec impacts à des positions différentes, chargeur 6 → 5 ; clic droit maintenu 30 images produit le rechargement hors écran, chargeur de nouveau à 6. La pression d'une seule image ne suffisait pas à ce contrôle. Plusieurs PNG natifs 640 × 480 inspectés, référence prise avant le tir. Aucun ennemi tué revendiqué. La séquence Arcade reste non validée ; elle n'est pas utilisée comme référence.

| House of the Dead 2 / Training 1 | Interpréteur | Dynarec |
|---|---:|---:|
| Debug | 11,48 FPS | 66,43 FPS |
| Release | 108,44 FPS | 125,06 FPS |

Protocole : même contexte, 50 images de chauffe et 200 mesurées, un passage par mode, aucun autre cœur ou compilation simultanés. 667 274 944 cycles dans les quatre modes. Restauration vidéo réussie dans les quatre cas. Vidéo et PCM identiques entre Debug et Release pour chaque moteur ; différences entre interpréteur et dynarec conservées dans les résultats, sans revendiquer leur équivalence globale. Aucune référence avant comparable, donc aucun gain annoncé. Cœurs fermés et libérés après utilisation.

### Changement de périphérique Dreamcast par le SDK
- [x] Raccordement à chaud
  - [x] Modifier Managed.Core.Input.cs pour diriger les changements Dreamcast vers ConfigureDreamcastPorts et le mécanisme de reconnexion Maple existant, au lieu de déréférencer la carte huit/seize bits absente. Exposer uniquement ce mécanisme dans Maple.Machine.cs et ajouter un contrôle autonome de changement dans Sega.Input.Host.Route.Tests.cs.
  - [x] Valider le remplacement depuis le contexte House of the Dead 2 par le banc existant, consigner le résultat ici et exécuter uniquement les tests concernés en Debug et Release.
  - [x] Compléter Dreamcast/Benchmarks/Dreamcast.Input.Games.cs pour relever le type du périphérique réellement présent sur le bus après le changement et son délai existant ; vérifier ensuite le retour du pistolet sans confondre configuration et matériel reconnecté.

Changement à chaud Dreamcast : le banc voit réellement SegaController puis LightGun sur le port 0 après 15 images par changement, via la reconnexion Maple existante. Plus de déréférencement de _system absent. Le jeu reste affiché mais la reprise immédiate du tir après substitution par une manette n'est pas démontrée ; ne pas confondre cette réserve du jeu avec les tirs/rechargements déjà vérifiés depuis le démarrage avec pistolet.

### Compléter les deux contrôleurs Dreamcast restants
- [x] Manette et Arcade Stick
  - [x] Modifier Dreamcast/Benchmarks/Dreamcast.Input.Games.Cases.json pour ajouter deux cas Mortal Kombat Gold, manette et Arcade Stick, avec le GDI local et les BIOS originaux.
  - [x] Modifier Input.Settings.cs pour exposer les six boutons A/B/C/X/Y/Z et Start du stick ; ajouter Constants/Dreamcast.Input.ArcadeStick.Constants.cs et le routage C/Z dans Managed.Core.Dreamcast.Input.cs, car le chemin générique ne transmet pas ces deux boutons. Compléter Sega.Input.Host.Route.Tests.cs pour le véritable paquet Maple et la présence des associations.
  - [x] Écrire les captures et références de combat des deux cas dans Dreamcast/Captures et References, puis les quatre mesures par cas dans Results ; consolider ici les actions et limites vérifiées.
- [x] Validation ciblée finale de ces raccordements
  - [x] Compléter ce document avec les tests Debug/Release de reconnexion et des six boutons ; supprimer les captures d'essais de reconnexion ne prouvant aucun tir effectif sous Dreamcast/Captures.
Validation des raccordements : 8/8 contrôles réussis en Debug et Release (sept boutons du stick, reconnexion SDK). Le test autonome initialise uniquement le contexte nécessaire au scheduler ; sa mémoire est libérée et les configurations Maple précédentes restaurées dans finally. Sur le vrai contexte House of the Dead 2, le type présent sur le bus passe bien par SegaController puis LightGun ; la réserve de reprise immédiate du tir reste explicitement conservée. Le contrôle n'a pas nécessité de relancer les FPS existants. Les sept contrôles du stick vérifient les véritables bits du paquet, pas seulement la configuration. A/B/X/Y et directions conservent leur chemin existant ; C/Z complètent la projection.
### Finitions déjà prévues après les machines optiques
- [x] Exposition du contexte SC-3000
  - [x] Modifier Managed.Core.cs pour retirer uniquement l'exclusion BASIC de SupportsSaveStates, conserver la restriction cassette ; compléter Sega.Input.Host.Route.Tests.cs pour sauvegarder/restaurer la RAM BASIC par le SDK et refuser le contexte cassette.
  - [x] Renommer Common/Machines/Common/Constants/InputSettingsFunctionsConstants.cs en Input.Settings.Functions.Constants.cs, sans modifier le type ni les valeurs ; vérifier ses inclusions puis compiler Sega et exécuter uniquement ces contrôles Debug/Release, consigner le résultat ici.
- [ ] Restaurations restantes à qualifier
  - [ ] Modifier Dreamcast/Benchmarks/Dreamcast.Input.Games.cs et Dreamcast.Input.Runner.cs pour exporter deux captures et les empreintes des contextes d'un aller-retour de restauration Bass Fishing, sans relancer ses FPS ; ajouter le résultat dans ce document.

Mortal Kombat Gold : Practice, Cyrax contre Baraka inactif, Church. Manette : A/B/X/Y produisent LP/LK/HP/HK ; gâchette gauche BL, droite + direction RN ; saut, accroupissement et déplacement visibles. Stick : mêmes quatre coups, C + direction produit RN, Z produit BL. Les captures montrent les animations et l'historique des commandes du jeu. Pause/reprise vérifiées ; les deux PNG de pause séparés de 120 images sont identiques pour chaque périphérique (manette : 6CD0AC98A84214484572653990550C3D6EF10F300D3B3A1A7277043BB45FE2C8 ; stick : 9F0D8F9D5032E9AB540193212F91A1493A1B945C9A0ADEFD699490320B75D42B). Le stick a été connecté via Maple depuis la scène déjà démarrée avec la manette, puis sa propre référence complète sauvegardée ; aucun second démarrage à froid revendiqué.

| Mortal Kombat Gold | Debug interpréteur | Debug dynarec | Release interpréteur | Release dynarec |
|---|---:|---:|---:|---:|
| Manette | 12,63 | 36,96 | 128,28 | 120,58 |
| Arcade Stick | 11,90 | 35,67 | 136,23 | 156,73 |

FPS, un passage par cas et mode, 50 images de chauffe et 200 mesurées depuis la référence propre à chaque périphérique. 667 274 944 cycles partout ; restauration vidéo identique dans les huit cas. PCM identique entre builds pour chaque moteur ; vidéo identique entre builds en dynarec, différente en interpréteur. Pas de comparaison avant/après ni entre périphériques attribuée à une optimisation : leurs contextes de départ diffèrent. ARM7 dynarec, DSP x64 configuré mais arrêté dans cette scène. Les cœurs sont fermés en finally. Les autres jeux n'ont pas été remesurés.
Clôture du lot d'entrées sur instruction utilisateur : aucune campagne supplémentaire de restauration. Le contrôle BASIC déjà engagé est terminé : capacité de sauvegarde exposée, RAM restaurée par SaveState/LoadState du SDK, cassette toujours refusée ; test ciblé réussi en Debug et Release. Le fichier de constantes est renommé Input.Settings.Functions.Constants.cs ; compilation Sega sans avertissement dans les deux builds.

Le relevé Bass Fishing déjà engagé s'est achevé avant l'arrêt demandé : après 50 images, vidéo et PCM identiques en Debug interpréteur ; les octets du contexte complet diffèrent. Aucune analyse supplémentaire de cette différence et aucune validation générale des sauvegardes revendiquée. Le précédent résultat FPS reste conservé avec sa réserve d'origine.

Les périphériques Dreamcast configurables ont été exercés dans les jeux documentés : manette, Arcade Stick, Twin Stick, maracas, canne, pistolet, clavier et souris. Les réserves Saturn/Master Tap déjà signalées restent consignées ; ces périphériques ne sont pas déclarés validés en jeu.

- [x] Nettoyage du diagnostic abandonné
  - [x] Supprimer uniquement le mode restore ajouté au banc Dreamcast et ses deux PNG et son JSON Bass Fishing, après consolidation du constat ci-dessus ; conserver toutes les références et captures de gameplay utiles. Aucune recompilation ni nouveau test nécessaire pour retirer ce diagnostic temporaire.