# **Audit du commit MCE**

**Commit vérifié :** [`c539b960`](https://github.com/overthetop78/Retro-Media-Lab/commit/c539b96006d33755fdd35ceabfa3a7c0ef10f834?utm_source=chatgpt.com) — « Extraire et réorganiser le contrôleur MCE du Mega-CD ».

## **1. Organisation**

| Élément                                 | État           |
| --------------------------------------- | -------------- |
| Emplacement `Controllers/Sega/MCE`      | Correct        |
| Renommage `MceGraphics` → `Mce`         | Effectué       |
| Renommage `IMceGraphicsBus` → `IMceBus` | Effectué       |
| Extraction des registres                | Effectuée      |
| Propriété de la Program RAM             | MCE            |
| Propriété de la Word RAM                | MCE            |
| Timers et interruptions                 | Extraits       |
| LUT statiques mutualisées               | Effectué       |
| Contexte graphique de 28 octets         | Conservé       |
| Dynarec MCE                             | Aucun, correct |
| Révisions MCE1/MCE2/MCE3                | **Manquantes** |

Le constructeur actuel est toujours :

```
public Mce(IMceBus bus)
```

Il ne reçoit aucune révision matérielle. Ce point reste donc à réaliser.

## **2. Performances intrinsèques**

Valeurs avant/après extraites du rapport commité.

| Opération               | Debug avant → après  | Release avant → après |
| ----------------------- | -------------------- | --------------------- |
| Initialisation          | 1 024,889 → 0,022 µs | 197,088 → 0,003 µs    |
| Reset                   | 6,852 → 7,305 ns     | 1,509 → 1,509 ns      |
| Cell lecture            | 124,003 → 103,314 ns | 3,448 → 3,233 ns      |
| Cell écriture + lecture | 238,654 → 211,862 ns | 6,373 → 6,310 ns      |
| Dot lecture             | 67,138 → 68,329 ns   | 2,813 → 3,564 ns      |
| Dot écriture + lecture  | 95,084 → 83,135 ns   | 6,387 → 5,182 ns      |
| DMA 2 048 octets        | 213,550 → 167,563 ns | 84,949 → 74,314 ns    |
| Rendu 64 pixels         | 9,752 → 8,995 µs     | 0,509 → 0,373 µs      |
| Lecture registre        | 12,886 → 12,434 ns   | — → 3,075 ns          |
| Écriture registre       | 39,102 → 31,433 ns   | — → 4,507 ns          |
| Conversion 1M↔2M        | 14 678 → 13 757 µs   | — → 586,443 µs        |

La régression apparente de lecture Dot en Release n'a pas été reproduite systématiquement lors des mesures complémentaires.

Rendu graphique Release

# **−26,62 %**

DMA Release

# **−12,52 %**

LUT mutualisées

# **328 448 octets**

Allocations en fonctionnement

# **0 octet/appel**

## **3. Problèmes encore présents dans le code**

### **3.1. Sélection de la révision matérielle absente**

Dans `Scd.cs`, le constructeur accepte déjà :

```
Lc8951Profile dataControllerProfile = Lc8951Profile.Lc8951
```

Mais la construction du MCE reste :

```
_mce = new(this);
```

Il faut appliquer le même principe de sélection matérielle au MCE, en faisant remonter la révision depuis le catalogue des machines SegaEmu.

### **3.2. Relais encore présents dans Scd**

Les seize méthodes suivantes existent toujours :

```
cell_ram_0_read8
cell_ram_0_read16
cell_ram_1_read8
cell_ram_1_read16
cell_ram_0_write8
cell_ram_0_write16
cell_ram_1_write8
cell_ram_1_write16

dot_ram_0_read8
dot_ram_0_read16
dot_ram_1_read8
dot_ram_1_read16
dot_ram_0_write8
dot_ram_0_write16
dot_ram_1_write8
dot_ram_1_write16
```

Elles ne font que transmettre les appels au MCE.

Il faut vérifier leurs consommateurs et, lorsque possible, raccorder directement les délégués de cartographie aux méthodes MCE. C'est le même principe que la suppression des relais de lecture des registres.

### **3.3. Nommage résiduel**

Dans `Scd.cs`, plusieurs anciens noms subsistent :

| Actuel         | Proposition                        |
| -------------- | ---------------------------------- |
| `gfx_init()`   | Appel direct à `_mce.Initialize()` |
| `gfx_reset()`  | Appel direct à `_mce.Reset()`      |
| `gfx_update()` | Appel direct à `_mce.Update()`     |
| `gfx_cycles`   | `_mce.Cycles`                      |
| `scd_regs`     | `_mce.Registers`                   |
| `stopwatch`    | `_mce.Stopwatch`                   |
| `timer`        | `_mce.Timer`                       |
| `pending`      | `_mce.PendingInterrupts`           |
| `dmna`         | `_mce.PendingDmna`                 |

Ces alias ne sont pas nécessaires lorsqu'ils servent uniquement à exposer l'état déjà public du MCE.

### **3.4. Correction exacte des délégués**

Dans `Scd.Native.Memory.cs`, les délégués mis en cache ciblent effectivement les relais de `Scd`, au lieu de cibler directement le MCE.

Remplacer :

```
_mappedCellRam0Read16 = cell_ram_0_read16;
_mappedCellRam0Read8 = cell_ram_0_read8;
_mappedCellRam0Write16 = cell_ram_0_write16;
_mappedCellRam0Write8 = cell_ram_0_write8;
_mappedCellRam1Read16 = cell_ram_1_read16;
_mappedCellRam1Read8 = cell_ram_1_read8;
_mappedCellRam1Write16 = cell_ram_1_write16;
_mappedCellRam1Write8 = cell_ram_1_write8;
_mappedDotRam0Read16 = dot_ram_0_read16;
_mappedDotRam0Read8 = dot_ram_0_read8;
_mappedDotRam0Write16 = dot_ram_0_write16;
_mappedDotRam0Write8 = dot_ram_0_write8;
_mappedDotRam1Read16 = dot_ram_1_read16;
_mappedDotRam1Read8 = dot_ram_1_read8;
_mappedDotRam1Write16 = dot_ram_1_write16;
_mappedDotRam1Write8 = dot_ram_1_write8;
```

Par :

```
_mappedCellRam0Read16 = _mce.ReadCell0Word;
_mappedCellRam0Read8 = _mce.ReadCell0Byte;
_mappedCellRam0Write16 = _mce.WriteCell0Word;
_mappedCellRam0Write8 = _mce.WriteCell0Byte;
_mappedCellRam1Read16 = _mce.ReadCell1Word;
_mappedCellRam1Read8 = _mce.ReadCell1Byte;
_mappedCellRam1Write16 = _mce.WriteCell1Word;
_mappedCellRam1Write8 = _mce.WriteCell1Byte;
_mappedDotRam0Read16 = _mce.ReadDot0Word;
_mappedDotRam0Read8 = _mce.ReadDot0Byte;
_mappedDotRam0Write16 = _mce.WriteDot0Word;
_mappedDotRam0Write8 = _mce.WriteDot0Byte;
_mappedDotRam1Read16 = _mce.ReadDot1Word;
_mappedDotRam1Read8 = _mce.ReadDot1Byte;
_mappedDotRam1Write16 = _mce.WriteDot1Word;
_mappedDotRam1Write8 = _mce.WriteDot1Byte;
```

Conserver le cache des délégués par instance.

Attention au nettoyage dans `Scd.Dispose()` : il traite déjà les cibles `this` et `_mce` pour le bus principal, mais uniquement `this` pour le bus Z80.

Remplacer :

```
if (ReferenceEquals(bank.read?.Target, this))
    bank.read = null;

if (ReferenceEquals(bank.write?.Target, this))
    bank.write = null;
```

Par :

```
if (ReferenceEquals(bank.read?.Target, this) ||
    ReferenceEquals(bank.read?.Target, _mce))
{
    bank.read = null;
}

if (ReferenceEquals(bank.write?.Target, this) ||
    ReferenceEquals(bank.write?.Target, _mce))
{
    bank.write = null;
}
```

Puis supprimer les seize relais devenus inutilisés après vérification de leurs consommateurs.

### **3.5. Nettoyage de&#x20;**`Scd.Mce.Memory.Mapping.cs`

Ce nouveau fichier contient encore des expressions héritées de l'ancien portage C/C++ :

```
for (i = (unchecked((int)(cd_boot)) + 34);
    (i < (unchecked((int)(cd_boot)) + 36)); i++)
{
    memory_map[(int)(i)].read8 = _mappedCellRam1Read8;
}
```

Remplacer par :

```
for (int i = cd_boot + 34; i < cd_boot + 36; i++)
{
    memory_map[i].read8 = _mappedCellRam1Read8;
}
```

Appliquer ce nettoyage à l'ensemble du fichier. Les conversions inutiles et les parenthèses redondantes n'ont pas toutes été retirées.

## **4. Validation documentée**

| Contrôle                       | Debug     | Release   |
| ------------------------------ | --------- | --------- |
| Compilation Chips              | OK        | OK        |
| Compilation SegaEmu            | OK        | OK        |
| Tests MCE                      | 17/17     | 17/17     |
| Tests raccordements            | 5/5       | 5/5       |
| Allocations conversion mémoire | 0         | 0         |
| Contexte graphique             | 28 octets | 28 octets |

### **Final Fight CD — FPS**

| Mode                 | Historique | Actuel | Écart     |
| -------------------- | ---------- | ------ | --------- |
| Debug interpréteur   | 39,13      | 39,43  | +0,77 %   |
| Debug dynarec        | 49,62      | 50,85  | +2,48 %   |
| Release interpréteur | 308,33     | 678,11 | +119,93 % |
| Release dynarec      | 267,76     | 515,09 | +92,37 %  |

Les conditions historiques étant différentes, ces gains ne peuvent pas être attribués au MCE seul.

## **5. Travaux restants**

- Ajouter les révisions matérielles du MCE et leur sélection depuis SegaEmu.
- Supprimer les relais Cell/Dot inutiles.
- Corriger le nettoyage des délégués Z80.
- Nettoyer les anciens noms et conversions résiduels.
- Valider les fichiers modifiés en Debug et Release.

**Ne pas refaire les mesures de référence ni la campagne FPS complète.**

L'extraction principale est correctement réalisée. Les corrections restantes concernent surtout les raccordements, le nettoyage et l'identification matérielle.

Audit effectué sur le commit réel et les principaux fichiers concernés. Les résultats des tests proviennent du rapport commité ; je ne les ai pas réexécutés. Aucun fichier modifié.