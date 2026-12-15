# **MCE — Correction complète de l'organisation**

**Dépôt :** `overthetop78/Retro-Media-Lab`\
**Branche :** `osd-support`\
**Commit :** `6f3e5738`

## **1. Emplacement définitif**

Conserver :

```
src/RetroMediaLab.Chips/Controllers/Fujitsu/MCE/
```

Le MCE doit représenter le contrôleur matériel Sega dans son ensemble, et non uniquement son moteur graphique.

Le type `MceGraphics` doit devenir `Mce`.

Le type `IMceGraphicsBus` doit devenir `IMceBus`.

Conserver le namespace :

```
namespace RetroMediaLab.Chips.Controllers.Fujitsu.MCE;
```

## **2. Déplacements et renommages**

Tous les chemins suivants sont relatifs au dossier `MCE/`.

| Fichier actuel                                | Nouveau fichier                              |
| --------------------------------------------- | -------------------------------------------- |
| `Services/Mce.Graphics.cs`                    | `Services/Mce.cs`                            |
| `Interfaces/IMce.Graphics.Bus.cs`             | `Interfaces/IMce.Bus.cs`                     |
| `Services/Control/Mce.Graphics.Initialize.cs` | `Services/Control/Mce.Control.Initialize.cs` |
| `Services/Control/Mce.Graphics.Reset.cs`      | `Services/Control/Mce.Control.Reset.cs`      |
| `Services/Dma/Mce.Word.Ram.Dma.cs`            | `Services/Dma/Mce.Dma.Word.Ram.cs`           |
| `Services/Memory/Mce.Cell.Ram.Read.cs`        | `Services/Memory/Cell/Mce.Cell.Ram.Read.cs`  |
| `Services/Memory/Mce.Cell.Ram.Write.cs`       | `Services/Memory/Cell/Mce.Cell.Ram.Write.cs` |
| `Services/Memory/Mce.Dot.Ram.Read.cs`         | `Services/Memory/Dot/Mce.Dot.Ram.Read.cs`    |
| `Services/Memory/Mce.Dot.Ram.Write.cs`        | `Services/Memory/Dot/Mce.Dot.Ram.Write.cs`   |
| `Services/Rendering/Mce.Graphics.Render.cs`   | `Services/Graphics/Mce.Graphics.Render.cs`   |
| `Services/Rendering/Mce.Graphics.Start.cs`    | `Services/Graphics/Mce.Graphics.Start.cs`    |
| `Services/Rendering/Mce.Graphics.Update.cs`   | `Services/Graphics/Mce.Graphics.Update.cs`   |

Conserver les fichiers suivants, en corrigeant leur contenu :

- `Constants/Mce.Graphics.Constants.cs`
- `Contracts/Mce.Graphics.State.cs`
- `Services/State/Mce.Graphics.Context.Capture.cs`
- `Services/State/Mce.Graphics.Context.Restore.cs`

Supprimer `Services/Tables/Mce.Graphics.Tables.cs` après extraction de ses quatre tables.

## **3. Correction des LUT**

Le code actuel alloue quatre tableaux pour chaque instance du MCE :

```
public readonly ushort[] lut_offset = new ushort[32768];
public readonly byte[] lut_prio = new byte[262144];
public readonly byte[] lut_pixel = new byte[512];
public readonly byte[] lut_cell = new byte[256];
```

Ces tables sont déterministes. Elles ne constituent pas un état matériel.

Il faut les retirer de `MceGraphicsState` et les mutualiser.

| Table          | Taille             |
| -------------- | ------------------ |
| Cell Address   | 65 536 octets      |
| Pixel Priority | 262 144 octets     |
| Stamp Pixel    | 512 octets         |
| Stamp Cell     | 256 octets         |
| **Total**      | **328 448 octets** |

### **Nouveau fichier :&#x20;**`Services/Tables/Mce.Cell.Address.Table.cs`

```
namespace RetroMediaLab.Chips.Controllers.Fujitsu.MCE;

public sealed partial class Mce
{
    private static readonly ushort[] CellAddressTable =
        CreateCellAddressTable();

    private static ushort[] CreateCellAddressTable()
    {
        var table = new ushort[32768];

        for (int i = 0; i < table.Length; i++)
        {
            int offset = (i & 7) << 8;

            if (i < 16384)
            {
                offset |= ((i >> 8) & 63) << 2;
                offset |= ((i >> 3) & 31) << 11;
            }
            else if (i < 24576)
            {
                offset |= ((i >> 7) & 63) << 2;
                offset |= ((i >> 3) & 15) << 11;
            }
            else if (i < 28672)
            {
                offset |= ((i >> 6) & 63) << 2;
                offset |= ((i >> 3) & 7) << 11;
                offset |= 0x8000;
            }
            else
            {
                offset |= ((i >> 5) & 63) << 2;
                offset |= ((i >> 3) & 3) << 11;
                offset |= i < 30720 ? 0xC000 : 0xE000;
            }

            table[i] = (ushort)offset;
        }

        return table;
    }
}
```

### **Nouveau fichier :&#x20;**`Services/Tables/Mce.Pixel.Priority.Table.cs`

```
namespace RetroMediaLab.Chips.Controllers.Fujitsu.MCE;

public sealed partial class Mce
{
    private static readonly byte[] PixelPriorityTable =
        CreatePixelPriorityTable();

    private static byte[] CreatePixelPriorityTable()
    {
        var table = new byte[262144];

        for (int i = 0; i < 256; i++)
        {
            for (int j = 0; j < 256; j++)
            {
                int index = (i << 8) | j;

                int il = i & 0x0F;
                int ih = i & 0xF0;

                int jl = j & 0x0F;
                int jh = j & 0xF0;

                table[index] = (byte)j;

                table[0x10000 | index] = (byte)(
                    (il != 0 ? il : jl) |
                    (ih != 0 ? ih : jh));

                table[0x20000 | index] = (byte)(
                    (jl != 0 ? jl : il) |
                    (jh != 0 ? jh : ih));

                table[0x30000 | index] = (byte)i;
            }
        }

        return table;
    }
}
```

### **Nouveau fichier :&#x20;**`Services/Tables/Mce.Stamp.Cell.Table.cs`

```
namespace RetroMediaLab.Chips.Controllers.Fujitsu.MCE;

public sealed partial class Mce
{
    private static readonly byte[] StampCellTable =
        CreateStampCellTable();

    private static byte[] CreateStampCellTable()
    {
        var table = new byte[256];

        for (int i = 0; i < table.Length; i++)
        {
            int mask = (i & 8) != 0 ? 3 : 1;

            int row = (i >> 6) & mask;
            int col = (i >> 4) & mask;

            if ((i & 4) != 0)
                col ^= mask;

            if ((i & 2) != 0)
            {
                col ^= mask;
                row ^= mask;
            }

            if ((i & 1) != 0)
                (col, row) = (row ^ mask, col);

            table[i] = (byte)(row + col * (mask + 1));
        }

        return table;
    }
}
```

### **Nouveau fichier :&#x20;**`Services/Tables/Mce.Stamp.Pixel.Table.cs`

```
namespace RetroMediaLab.Chips.Controllers.Fujitsu.MCE;

public sealed partial class Mce
{
    private static readonly byte[] StampPixelTable =
        CreateStampPixelTable();

    private static byte[] CreateStampPixelTable()
    {
        var table = new byte[512];

        for (int i = 0; i < table.Length; i++)
        {
            int row = (i >> 6) & 7;
            int col = (i >> 3) & 7;

            if ((i & 4) != 0)
                col ^= 7;

            if ((i & 2) != 0)
            {
                col ^= 7;
                row ^= 7;
            }

            if ((i & 1) != 0)
                (col, row) = (row ^ 7, col);

            table[i] = (byte)(col + row * 8);
        }

        return table;
    }
}
```

Les quatre algorithmes reprennent les calculs des tables du fichier original que je viens de relire sur GitHub.

Dans tous leurs consommateurs, remplacer :

| Ancienne référence | Nouvelle référence   |
| ------------------ | -------------------- |
| `gfx.lut_offset`   | `CellAddressTable`   |
| `gfx.lut_prio`     | `PixelPriorityTable` |
| `gfx.lut_pixel`    | `StampPixelTable`    |
| `gfx.lut_cell`     | `StampCellTable`     |

Les tableaux restent privés et ne doivent jamais être modifiés après leur construction.

## **4. Correction de l'état graphique**

### **Fichier complet :&#x20;**`Contracts/Mce.Graphics.State.cs`

```
using RetroMediaLab.Chips.Common.Memory;

namespace RetroMediaLab.Chips.Controllers.Fujitsu.MCE;

public sealed partial class Mce
{
    private sealed class MceGraphicsState
    {
        private readonly byte[] _ram;

        public uint cycles;
        public uint cyclesPerLine;
        public uint dotMask;

        public int tracePtrOffset;
        public int mapPtrOffset;

        public byte stampShift;
        public byte mapShift;

        public ushort bufferOffset;
        public uint bufferStart;

        public ArrayPointer<ushort> tracePtr
        {
            get => new ArrayPointer<byte>(_ram)
                .Cast<ushort>() + tracePtrOffset;

            set => tracePtrOffset =
                value - new ArrayPointer<byte>(_ram)
                    .Cast<ushort>();
        }

        public ArrayPointer<ushort> mapPtr
        {
            get => new ArrayPointer<byte>(_ram)
                .Cast<ushort>() + mapPtrOffset;

            set => mapPtrOffset =
                value - new ArrayPointer<byte>(_ram)
                    .Cast<ushort>();
        }

        public MceGraphicsState(byte[] ram)
        {
            _ram = ram;
        }
    }
}
```

### **Fichier complet :&#x20;**`Services/Control/Mce.Control.Initialize.cs`

```
namespace RetroMediaLab.Chips.Controllers.Fujitsu.MCE;

public sealed partial class Mce
{
    public void Initialize()
    {
        ClearState();
    }
}
```

### **Fichier complet :&#x20;**`Services/Control/Mce.Control.Reset.cs`

```
namespace RetroMediaLab.Chips.Controllers.Fujitsu.MCE;

public sealed partial class Mce
{
    private void ClearState()
    {
        gfx.cycles = 0;
        gfx.cyclesPerLine = 0;
        gfx.dotMask = 0;

        gfx.tracePtrOffset = 0;
        gfx.mapPtrOffset = 0;

        gfx.stampShift = 0;
        gfx.mapShift = 0;

        gfx.bufferOffset = 0;
        gfx.bufferStart = 0;
    }

    public void Reset()
    {
        gfx.cycles = 0;
    }
}
```

Attention : dans le code original, `Reset()` ne remet à zéro que `cycles`. Il faut conserver ce comportement et ne pas le remplacer par `ClearState()`.

## **5. Découpage des constantes**

Le fichier `Mce.Graphics.Constants.cs` mélange actuellement les constantes graphiques, mémoire, registres et sérialisation.

Le répartir en quatre fichiers.

### `Constants/Mce.Graphics.Constants.cs`

```
namespace RetroMediaLab.Chips.Controllers.Fujitsu.MCE;

public sealed partial class Mce
{
    private const int PixelMask = 0x0F;
    private const int HighPixelMask = 0xF0;

    private const int PixelBits = 4;
    private const int PackedPixelAddressShift = 1;

    private const int PriorityMask = 3;

    private const int PriorityTableShift = 16;
    private const int PreviousPixelTableShift = 8;
}
```

### `Constants/Mce.Memory.Constants.cs`

```
namespace RetroMediaLab.Chips.Controllers.Fujitsu.MCE;

public sealed partial class Mce
{
    private const int DotBank0 = 0;
    private const int DotBank1 = 1;

    private const uint DotAddressMask = 0x1FFFF;

    private const int WordRamByteOrderXor = 1;
}
```

### `Constants/Mce.Register.Constants.cs`

```
namespace RetroMediaLab.Chips.Controllers.Fujitsu.MCE;

public sealed partial class Mce
{
    private const int PriorityRegister = 1;
    private const int PriorityRegisterShift = 3;
}
```

### `Constants/Mce.Context.Constants.cs`

```
namespace RetroMediaLab.Chips.Controllers.Fujitsu.MCE;

public sealed partial class Mce
{
    public const int ContextSize = 28;
}
```

## **6. Extraction complète de la puce depuis Scd**

Le problème principal est visible dans `IMceGraphicsBus` :

```
public interface IMceGraphicsBus
{
    Register16[] Registers { get; }

    Memory<byte>[] WordRam { get; }

    byte[] WordRam2M { get; }

    ref Register16 CdcDataAddress { get; }

    Memory<byte> CdcRam { get; }

    int SubCycles { get; set; }

    uint SubStopped { get; set; }

    byte PendingInterrupts { get; set; }

    void UpdateSubIrq(uint mask);
}
```

Cette interface démontre que le MCE dépend actuellement d'états matériels détenus à l'extérieur de la puce.

### **Répartition des responsabilités**

| Élément                               | Propriétaire cible |
| ------------------------------------- | ------------------ |
| Registres propres au MCE              | MCE                |
| Gestion Word RAM                      | MCE                |
| Arbitrage Word RAM                    | MCE                |
| Protection Program RAM                | MCE                |
| Registres de communication            | MCE                |
| État graphique                        | MCE                |
| DMA vers Word RAM                     | MCE                |
| Adresse source CDC                    | CDC                |
| RAM interne CDC                       | CDC                |
| Compteur d'exécution CPU              | CPU / ordonnanceur |
| Mapping des processeurs               | SegaEmu            |
| Interruptions propres au MCE          | MCE                |
| Transmission des interruptions au CPU | Raccordement       |

Ne pas transférer la propriété de la RAM interne du CDC au MCE simplement parce que le DMA l'utilise.

### **Fonctions à extraire de&#x20;**`Scd.Operations.cs`

| Lignes de référence | Fonction                  | Destination                          |
| ------------------- | ------------------------- | ------------------------------------ |
| 67–84               | DMA Program RAM           | `Services/Dma/`                      |
| 85–175              | Protection Program RAM    | `Services/Memory/ProgramRam/`        |
| 176–290             | Accès Word RAM            | `Services/Memory/WordRam/`           |
| 324–377             | Synchronisation CPU       | `Services/Communication/` et SegaEmu |
| 378–481             | Lecture registres         | `Services/Registers/`                |
| 482–525             | Changement mode Word RAM  | `Services/Memory/WordRam/`           |
| 526–963             | Écriture registres        | `Services/Registers/`                |
| 964–1106            | Initialisation matérielle | `Services/Control/`                  |
| 1107–1178           | Reset matériel            | `Services/Control/`                  |
| 1179–1243           | Timers et horloges        | `Services/Timers/`                   |
| 1244–1255           | Acquittement IRQ          | `Services/Interrupts/`               |
| 1256 et suivantes   | Mapping mémoire           | SegaEmu et MCE                       |

Les méthodes contenant plusieurs responsabilités doivent être découpées, pas simplement déplacées intégralement.

## **7. Nettoyage du DMA**

Le fichier `Mce.Word.Ram.Dma.cs` contient trois wrappers publics inutiles appelant trois méthodes privées.

Il est possible de les fusionner sans modifier l'algorithme de transfert optimisé.

### **Fichier complet :&#x20;**`Services/Dma/Mce.Dma.Word.Ram.cs`

```
using System.Buffers.Binary;
using System.Runtime.InteropServices;

namespace RetroMediaLab.Chips.Controllers.Fujitsu.MCE;

public sealed partial class Mce
{
    public void DmaWordRam0(uint length)
    {
        TransferWordRam(
            length,
            _bus.WordRam[0].Span[..0x20000]);
    }

    public void DmaWordRam1(uint length)
    {
        TransferWordRam(
            length,
            _bus.WordRam[1].Span[..0x20000]);
    }

    public void DmaWordRam2M(uint length)
    {
        TransferWordRam(
            length,
            word_ram_2M.AsSpan(0, 0x40000));
    }

    private void TransferWordRam(
        uint length,
        Span<byte> destination)
    {
        unchecked
        {
            uint words = length >> 1;
            uint remaining = words << 1;

            int sourceOffset =
                cdc_dac.Word & 0x3FFE;

            int destinationMask =
                destination.Length - 1;

            int destinationOffset =
                (scd_regs[0x0A >> 1].Word << 3)
                & (destinationMask & ~1);

            scd_regs[0x0A >> 1].Word +=
                (ushort)(words >> 2);

            cdc_dac.Word +=
                (ushort)remaining;

            ReadOnlySpan<byte> source =
                _bus.CdcRam.Span[..0x4000];

            while (remaining != 0)
            {
                int count = (int)Math.Min(
                    remaining,
                    (uint)Math.Min(
                        source.Length - sourceOffset,
                        destination.Length - destinationOffset));

                ReadOnlySpan<byte> input =
                    source.Slice(sourceOffset, count);

                Span<byte> output =
                    destination.Slice(destinationOffset, count);

                if (BitConverter.IsLittleEndian)
                {
                    BinaryPrimitives.ReverseEndianness(
                        MemoryMarshal.Cast<byte, ushort>(input),
                        MemoryMarshal.Cast<byte, ushort>(output));
                }
                else
                {
                    input.CopyTo(output);
                }

                remaining -= (uint)count;

                sourceOffset =
                    (sourceOffset + count) & 0x3FFF;

                destinationOffset =
                    (destinationOffset + count)
                    & destinationMask;
            }
        }
    }
}
```

Ce remplacement conserve notamment les optimisations de transfert par blocs, l'inversion d'endianness et les comportements de bouclage mémoire.

Lors de l'extraction des registres, adapter leurs accès au nouvel état interne du MCE.

## **8. Normalisation du nommage C#**

Appliquer les renommages à l'ensemble des déclarations et consommateurs.

| Ancien nom          | Nouveau nom          |
| ------------------- | -------------------- |
| `MceGraphics`       | `Mce`                |
| `IMceGraphicsBus`   | `IMceBus`            |
| `gfx`               | `_graphicsState`     |
| `gfx_render()`      | `RenderLine()`       |
| `gfx_start()`       | `StartGraphics()`    |
| `gfx_update()`      | `UpdateGraphics()`   |
| `word_ram`          | `_wordRam`           |
| `word_ram_2M`       | `_wordRam2M`         |
| `scd_regs`          | `_registers`         |
| `cdc_dac`           | `CdcDataAddress`     |
| `cdc_ram`           | `CdcRam`             |
| `sub_cycles`        | `SubCycles`          |
| `sub_stopped`       | `SubStopped`         |
| `pending`           | `PendingInterrupts`  |
| `s68k_update_irq()` | `UpdateSubIrq()`     |
| `tracePtrOffset`    | `TracePointerOffset` |
| `mapPtrOffset`      | `MapPointerOffset`   |
| `cyclesPerLine`     | `CyclesPerLine`      |
| `stampShift`        | `StampShift`         |
| `mapShift`          | `MapShift`           |
| `bufferOffset`      | `BufferOffset`       |
| `bufferStart`       | `BufferStart`        |
| `dotMask`           | `DotMask`            |

Les blocs de remplacement précédents conservent certains anciens noms pour faciliter leur intégration. Appliquer ensuite ces renommages de manière globale et cohérente.

Supprimer les conversions redondantes issues du C/C++, mais conserver les `unchecked` nécessaires aux débordements matériels.

Supprimer également les imports inutilisés dans tous les fichiers.

## **9. Sérialisation**

Les fichiers actuels :

```
Services/State/
├── Mce.Graphics.Context.Capture.cs
└── Mce.Graphics.Context.Restore.cs
```

utilisent un contexte graphique de **28 octets**.

| Offset | Taille | Donnée               |
| ------ | ------ | -------------------- |
| 0      | 4      | Cycles               |
| 4      | 4      | Cycles par ligne     |
| 8      | 4      | Masque Dot           |
| 12     | 1      | Stamp shift          |
| 13     | 1      | Map shift            |
| 14     | 2      | Buffer offset        |
| 16     | 4      | Buffer start         |
| 20     | 4      | Trace pointer offset |
| 24     | 4      | Map pointer offset   |

Ce contexte doit être conservé à l'identique.

Les LUT ne sont déjà pas sérialisées. Leur mutualisation ne nécessite donc aucune modification du format graphique existant.

Lors de l'intégration des autres états du MCE, conserver leur représentation dans les sauvegardes Mega-CD ou introduire une migration explicitement validée.

## **10. Organisation définitive**

```
MCE/
├── Constants/
│   ├── Mce.Context.Constants.cs
│   ├── Mce.Graphics.Constants.cs
│   ├── Mce.Memory.Constants.cs
│   └── Mce.Register.Constants.cs
├── Contracts/
│   ├── Mce.State.cs
│   └── Mce.Graphics.State.cs
├── Interfaces/
│   └── IMce.Bus.cs
└── Services/
    ├── Mce.cs
    ├── Bus/
    ├── Communication/
    ├── Control/
    │   ├── Mce.Control.Initialize.cs
    │   └── Mce.Control.Reset.cs
    ├── Dma/
    │   ├── Mce.Dma.Program.Ram.cs
    │   └── Mce.Dma.Word.Ram.cs
    ├── Graphics/
    │   ├── Mce.Graphics.Render.cs
    │   ├── Mce.Graphics.Start.cs
    │   └── Mce.Graphics.Update.cs
    ├── Interrupts/
    ├── Memory/
    │   ├── Cell/
    │   │   ├── Mce.Cell.Ram.Read.cs
    │   │   └── Mce.Cell.Ram.Write.cs
    │   ├── Dot/
    │   │   ├── Mce.Dot.Ram.Read.cs
    │   │   └── Mce.Dot.Ram.Write.cs
    │   ├── ProgramRam/
    │   └── WordRam/
    ├── Registers/
    ├── State/
    │   ├── Mce.Graphics.Context.Capture.cs
    │   └── Mce.Graphics.Context.Restore.cs
    ├── Tables/
    │   ├── Mce.Cell.Address.Table.cs
    │   ├── Mce.Pixel.Priority.Table.cs
    │   ├── Mce.Stamp.Cell.Table.cs
    │   └── Mce.Stamp.Pixel.Table.cs
    └── Timers/
```

Ne pas créer de dossiers vides, de classes de compatibilité ou de nouvelles abstractions sans utilité réelle.

## **11. Validation obligatoire**

### **Tests permanents**

| Fonction            | Validation                               |
| ------------------- | ---------------------------------------- |
| Cell Address LUT    | 32 768 entrées identiques                |
| Pixel Priority LUT  | 262 144 entrées identiques               |
| Stamp Cell LUT      | 256 entrées identiques                   |
| Stamp Pixel LUT     | 512 entrées identiques                   |
| Instances multiples | Aucun état matériel partagé              |
| Initialisation      | État identique                           |
| Reset               | Comportement identique                   |
| Context graphique   | 28 octets identiques                     |
| Word RAM            | Modes 1M et 2M                           |
| Cell RAM            | Lecture et écriture                      |
| Dot RAM             | Lecture et écriture                      |
| DMA                 | Adresses, longueur, endianness, bouclage |
| Registres           | Lecture, écriture et masques             |
| Interruptions       | Déclenchement et acquittement            |
| Timers              | Débordement et synchronisation           |
| Communication       | Main CPU / Sub CPU                       |

### **Mesures avant/après**

| Opération                       | Debug   | Release |
| ------------------------------- | ------- | ------- |
| Initialisation MCE              | µs      | µs      |
| Reset MCE                       | ns      | ns      |
| Lecture Cell RAM                | ns      | ns      |
| Écriture Cell RAM               | ns      | ns      |
| Lecture Dot RAM                 | ns      | ns      |
| Écriture Dot RAM                | ns      | ns      |
| DMA Word RAM                    | µs      | µs      |
| Rendu graphique                 | µs      | µs      |
| Lecture registre                | ns      | ns      |
| Écriture registre               | ns      | ns      |
| Arbitrage Word RAM              | ns      | ns      |
| Allocation mémoire par instance | Octets  | Octets  |
| Allocation en fonctionnement    | 0 octet | 0 octet |
| Mega-CD interpréteur            | FPS     | FPS     |
| Mega-CD dynarec                 | FPS     | FPS     |

Compiler `RetroMediaLab.Chips` et `RetroMediaLab.Emulation.Sega` dans les deux configurations.

**Ne pas modifier les algorithmes matériels durant l'extraction. Ne pas modifier le CDC, le PCM ou les CPU en dehors des raccordements nécessaires. Aucun commit sans autorisation.**

**État de livraison :** les fichiers de remplacement des LUT, des constantes, de l'état graphique, de l'initialisation, du reset et du DMA sont fournis à partir des sources GitHub relues. En revanche, l'extraction complète des fonctions de `Scd` reste décrite architecturalement, sans leurs implémentations C# complètes. Le code fourni n'a pas été compilé ni testé.