# Mega-CD et GAPS — revue du commit 1ed6bfa

## Plan concret, ordre demandé

- [x] 1. LC8951
  - [x] Créer `src/RetroMediaLab.Chips/Controllers/Sanyo/LC8951/{Constants,Contracts,Interfaces,Services}` avec les fichiers Lc8951 par fonction de la revue ; répartir Cdc.cs/Operations/State/Clear et renommer Cdc, cdc_t, ICdcBus sans changer les algorithmes.
- [x] 2. MCE
  - [x] Créer `src/RetroMediaLab.Chips/Controllers/Fujitsu/MCE/{Constants,Contracts,Interfaces,Services}` avec les fichiers Mce.Graphics et Mce.Word.Ram.Dma de la revue ; répartir Gfx.cs/Operations/State/Clear et renommer Gfx, gfx_t, IGfxBus sans changer les algorithmes.
- [x] 3. CDD
  - [x] Déplacer et découper tous les fichiers CDD, CdTrack et ICdDriveMedia dans `src/RetroMediaLab.Emulation.Sega/Emulators/SegaEmu/Machines/MegaCd/Hardware/CD/{Contracts,Interfaces,Services}` selon la revue, sans nouveau lecteur de conteneur.
- [x] 4. Consommateurs et tests
  - [x] Modifier les références et namespaces dans SegaEmu et les tests concernés, en excluant GenesisPlusGXCS, NEC, SH7034, SH2 et MediaEngine ; déplacer les deux tests CDD et leur fixture de Chips.Tests vers LocalEmulationTests, puis supprimer les sources et le dossier Chips/Controllers/Sega/CD remplacés.
- [x] 5. Échéance CDC
  - [x] Modifier `LC8951/Services/Dma/Lc8951.Dma.Update.cs` avec la différence temporelle signée, les transferts partiels et la terminaison existante.
- [x] 6. Word RAM
  - [x] Modifier `MCE/Services/Dma/Mce.Word.Ram.Dma.cs` avec TransferWordRam et les trois routes contiguës/bouclées, en préservant les registres et les vues partagées BytePageMap.
- [x] 7. Montage CDD
  - [x] Modifier `MegaCd/Hardware/CD/Services/Cdd.Media.cs` pour valider toutes les pistes avant détachement, puis `SegaEmu/Media/Cd.Drive.cs` pour ne libérer l'ancien média qu'après le montage réussi du nouveau.
- [x] 8. Accès GAPS
  - [x] Modifier `GAPS/Services/{Memory/Gaps.Memory.Read.cs,Memory/Gaps.Memory.Write.cs,Bus/Gaps.Bus.Read.cs,Bus/Gaps.Bus.Write.cs,Pci/Gaps.Pci.Configuration.cs}` : accès CPU directs, tailles validées, limites et périphérique détaché, sans déplacer ni fusionner le pont.
- [x] 9. Contexte GAPS
  - [x] Modifier `GAPS/Services/State/Gaps.Context.Restore.cs` pour rétablir la ligne d'IRQ après restauration, sans changer le format ; vérifier son raccordement à RTL8139/Holly.
- [x] 10. Vérifications finales ciblées
  - [x] Modifier `MCE/Services/Mce.Graphics.cs` pour conserver le champ Word RAM 2M dont la déclaration était dans le fichier DMA remplacé.
  - [x] Créer `tests/RetroMediaLab.Chips.Tests/Shared/Controllers/MegaCd.Chip.Bus.cs`, `Controllers/Sanyo/LC8951/Lc8951.Dma.Tests.cs` et `Controllers/Fujitsu/MCE/Mce.Word.Ram.Dma.Tests.cs` : fixture autonome, échéances DMA et oracle indépendant des transferts/bouclages.
  - [x] Modifier `tests/RetroMediaLab.Chips.Tests/Controllers/Sega/GAPS/Gaps.Dma.Tests.cs` et `tests/RetroMediaLab.LocalEmulationTests/Emulation/SegaEmu/Cdd.Media.Tests.cs` : tailles, registres, IRQ restaurée et refus de montage sans perte du média courant.
  - [x] Créer le banc temporaire `artifacts/megacd-gaps-1ed6bfa-check/Bench/` utilisant les sources de référence ; écrire les résultats fonctionnels, temps et allocations Debug/Release dans `artifacts/megacd-gaps-1ed6bfa-results/`, puis compléter ce document.

## Revue technique fournie
J'ai récupéré le commit [`1ed6bfa`](https://github.com/overthetop78/Retro-Media-Lab/commit/1ed6bfa9f06e76a23f259c54b1e326739ba420c2?utm_source=chatgpt.com).

On laisse désormais les corrections Saturn et SH7034 de côté. Le périmètre est exclusivement **Mega-CD (CDC, CDD, GFX) et GAPS**.

# **1. Controllers/Sega/CD — Analyse architecturale**

Les fichiers actuels ne représentent pas tous des circuits intégrés.

| Composant       | Responsabilité dans le code                                         |
| --------------- | ------------------------------------------------------------------- |
| `Cdc`           | Décodage CD, registres, buffer, DMA et interruptions                |
| `Cdd`           | Commandes du lecteur, déplacement optique, TOC, CDDA et sous-canaux |
| `Gfx`           | Transformation graphique, rotation, zoom et accès Word RAM          |
| `CdTrack`       | Description des pistes                                              |
| `ICdDriveMedia` | Contrat de lecture du média                                         |

Le dossier `CD` mélange donc un contrôleur de données, un moteur graphique et la simulation du lecteur complet.

Il faut les séparer en fonction du matériel réellement représenté, et non simplement créer trois sous-dossiers arbitraires.

## **2. Identification des véritables puces**

Après consultation des manuels techniques Sega et Sanyo :

| Composant                   | Fabricant            | Référence matérielle            |
| --------------------------- | -------------------- | ------------------------------- |
| CDC Mega-CD                 | Sanyo                | LC8951                          |
| CDC Mega-CD II              | Sanyo                | LC89515                         |
| Moteur graphique Mega-CD    | Sega                 | MCE2 — 315-5548                 |
| Moteur graphique Mega-CD II | Sega                 | MCE3 — 315-5632                 |
| CDD                         | Plusieurs fabricants | Sous-système du lecteur optique |
| GAPS                        | Sega                 | Pont G2 vers PCI                |

Le LC89515 est une évolution compatible du LC8951, avec certaines modifications internes. Le moteur graphique appartient quant à lui au circuit intégré MCE, qui assure également d'autres fonctions du Mega-CD.&#x20;

[image](https://www.google.com/s2/favicons?domain=https://retrotechwiki.com\&sz=32)

RetroTechCollection+3



### **Décisions architecturales**

- **CDC** : reste dans Chips, mais doit sortir du dossier Sega pour rejoindre Sanyo.
- **GFX** : reste dans Chips, mais doit être identifié comme une partie du circuit MCE.
- **CDD** : doit rejoindre SegaEmu, puisqu'il simule le lecteur et non une puce précise.
- **GAPS** : reste exactement dans son dossier actuel.

# **3. CDC — Nouvelle architecture**

Destination :

`src/RetroMediaLab.Chips/Controllers/Sanyo/LC8951/`

```
LC8951/
├── Constants/
│   └── Lc8951.Constants.cs
├── Contracts/
│   └── Lc8951.State.cs
├── Interfaces/
│   └── ILc8951.Bus.cs
└── Services/
    ├── Lc8951.cs
    ├── Control/
    │   ├── Lc8951.Control.Initialize.cs
    │   └── Lc8951.Control.Reset.cs
    ├── Decoder/
    │   └── Lc8951.Decoder.cs
    ├── Dma/
    │   ├── Lc8951.Dma.Initialize.cs
    │   └── Lc8951.Dma.Update.cs
    ├── Registers/
    │   ├── Lc8951.Register.Read.cs
    │   └── Lc8951.Register.Write.cs
    ├── Host/
    │   └── Lc8951.Host.Read.cs
    └── State/
        ├── Lc8951.Context.Capture.cs
        └── Lc8951.Context.Restore.cs
```

Renommer les types :

| Ancien type | Nouveau type  |
| ----------- | ------------- |
| `Cdc`       | `Lc8951`      |
| `cdc_t`     | `Lc8951State` |
| `ICdcBus`   | `ILc8951Bus`  |

Il faudra ensuite distinguer les profils LC8951 et LC89515 sans dupliquer leur implémentation commune.

Attention : le code CDC contient actuellement aussi du décodage spécifique aux registres du Mega-CD. Ce raccordement doit progressivement rejoindre le MCE ou SegaEmu, selon la responsabilité matérielle. Un simple renommage ne suffit pas à rendre le CDC générique.

# **4. CDC — Corriger le calcul du temps DMA**

Dans `Cdc.Operations.cs`, la méthode `cdc_dma_update()` soustrait deux compteurs non signés.

Si l'échéance DMA est supérieure au temps actuel, la soustraction peut déborder et déclencher artificiellement un transfert important.

Après déplacement et renommage, remplacer la méthode par :

```
private void cdc_dma_update(uint cycles)
{
    if (cdc.dma_w is not { } writeDma)
        return;

    unchecked
    {
        int elapsed = (int)(
            cycles - (uint)cdc.cycles[0]);

        if (elapsed <= 0)
            return;

        int dmaBytes = (int)(
            (((long)elapsed + 15) / 16) & ~7L);

        if (dmaBytes == 0)
            return;

        int remaining = cdc.dbc.Word + 1;

        if (dmaBytes < remaining)
        {
            writeDma((uint)dmaBytes);

            cdc.dbc.Word -= (ushort)dmaBytes;
            cdc.cycles[0] += dmaBytes * 16;

            return;
        }

        writeDma((uint)remaining);

        cdc.cycles[0] += remaining * 16;

        cdc.dbc.Word = 0xFFFF;

        cdc.ifstat |= 0x0A;
        cdc.ifstat &= 0xBF;

        if ((cdc.ifctrl & 0x40) != 0)
        {
            if ((cdc.irq & 0x20) != 0 &&
                cdc.cycles[0] > cdc.cycles[1])
            {
                cdc.ifstat |= 0x20;
                cdc.irq &= 0xDF;
            }

            if (cdc.irq == 0 &&
                (scd_regs[0x32 >> 1].Low & 0x20) != 0)
            {
                pending |= 1 << 5;

                s68k_update_irq((uint)(
                    (pending & scd_regs[0x32 >> 1].Low) >> 1));
            }

            cdc.irq |= 0x40;
        }

        scd_regs[0x04 >> 1].High = (byte)(
            (scd_regs[0x04 >> 1].High & 7) | 0x80);

        if ((sub_stopped & 0x10) != 0)
        {
            if (sub_cycles < cdc.cycles[0])
                sub_cycles = cdc.cycles[0];

            sub_stopped = 0;
        }

        cdc.dma_w = null;
        cdc.halted_dma_w = null;
    }
}
```

Cette version conserve la granularité actuelle des transferts, soit huit octets et seize cycles par octet. La comparaison temporelle suppose que les échéances restent séparées de moins de 2³¹ cycles.

Il faut tester spécialement les échéances futures, les transferts partiels et le rebouclage des compteurs.

# **5. GFX — Identifier correctement le circuit MCE**

Le moteur `Gfx` ne constitue pas une puce indépendante. Il représente plusieurs fonctions du circuit MCE2/MCE3 :

- Rotation et agrandissement graphique.
- Transformation des stamps.
- Accès Dot RAM.
- Accès Cell RAM.
- Transferts DMA vers la Word RAM.

Il doit donc rester dans Chips, mais sous le nom du véritable circuit.

Destination :

`src/RetroMediaLab.Chips/Controllers/Fujitsu/MCE/`

```
MCE/
├── Constants/
│   └── Mce.Graphics.Constants.cs
├── Contracts/
│   └── Mce.Graphics.State.cs
├── Interfaces/
│   └── IMce.Graphics.Bus.cs
└── Services/
    ├── Mce.Graphics.cs
    ├── Control/
    │   ├── Mce.Graphics.Initialize.cs
    │   └── Mce.Graphics.Reset.cs
    ├── Dma/
    │   └── Mce.Word.Ram.Dma.cs
    ├── Memory/
    │   ├── Mce.Dot.Ram.Read.cs
    │   ├── Mce.Dot.Ram.Write.cs
    │   ├── Mce.Cell.Ram.Read.cs
    │   └── Mce.Cell.Ram.Write.cs
    ├── Rendering/
    │   ├── Mce.Graphics.Render.cs
    │   ├── Mce.Graphics.Start.cs
    │   └── Mce.Graphics.Update.cs
    ├── Tables/
    │   └── Mce.Graphics.Tables.cs
    └── State/
        ├── Mce.Graphics.Context.Capture.cs
        └── Mce.Graphics.Context.Restore.cs
```

Renommer :

```
Gfx        → MceGraphics
gfx_t      → MceGraphicsState
IGfxBus    → IMceGraphicsBus
```

Je préfère `MceGraphics` à `Mce`, car le code actuel ne représente pas encore toutes les fonctions du circuit MCE.

Il faudra ultérieurement examiner `Scd.Operations.cs` dans SegaEmu pour identifier les autres fonctions du MCE qui pourraient être intégrées à cette puce.

# **6. MCE — Optimiser les trois DMA Word RAM**

Les méthodes suivantes sont quasiment identiques :

```
word_ram_0_dma_w()
word_ram_1_dma_w()
word_ram_2M_dma_w()
```

Elles effectuent des lectures et des écritures mot par mot, avec deux masquages d'adresse et des créations de structures `ArrayPointer` à chaque itération.

On peut appliquer une optimisation similaire à celle qui a donné de très bons résultats pour le lecteur Saturn : traiter des blocs contigus et isoler les frontières de rebouclage.

## **Nouveau fichier complet&#x20;**`Mce.Word.Ram.Dma.cs`

Après renommage de `Gfx` en `MceGraphics` :

```
using System.Buffers.Binary;
using System.Runtime.InteropServices;

namespace RetroMediaLab.Chips.Controllers.Fujitsu.MCE;

public sealed partial class MceGraphics
{
    private void word_ram_0_dma_w(uint length)
    {
        TransferWordRam(
            length,
            _bus.WordRam[0].Span[..0x20000]);
    }

    private void word_ram_1_dma_w(uint length)
    {
        TransferWordRam(
            length,
            _bus.WordRam[1].Span[..0x20000]);
    }

    private void word_ram_2M_dma_w(uint length)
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
                    (destinationOffset + count) &
                    destinationMask;
            }
        }
    }
}
```

Cette version conserve :

- Le buffer CDC de 16 Kio.
- Les banques Word RAM de 128 Kio.
- Le mode Word RAM de 256 Kio.
- Les rebouclages source et destination.
- L'évolution des registres DMA.
- L'arrondi actuel des longueurs impaires.
- L'organisation native des mots en mémoire.

Vérifier que les vues de banques `_bus.WordRam` correspondent bien aux vues utilisées par `BytePageMap` et qu'elles ne sont pas remplacées pendant le transfert.

C'est l'optimisation principale que je recommande pour le MCE.

# **7. CDD — Déplacer le lecteur dans SegaEmu**

J'ai également vérifié `Scd.cs` : le Mega-CD possède déjà un objet `CdDrive` dans SegaEmu qui utilise le CDD.

Il faut donc réunir ces deux éléments sans créer de nouveau circuit de lecture des images.

Destination :

`src/RetroMediaLab.Emulation.Sega/Emulators/SegaEmu/Machines/MegaCd/Hardware/CD/`

```
CD/
├── Contracts/
│   ├── Cd.Track.cs
│   └── Cdd.State.cs
├── Interfaces/
│   ├── ICd.Drive.Media.cs
│   └── ICdd.Bus.cs
└── Services/
    ├── Cdd.cs
    ├── Cdd.Audio.cs
    ├── Cdd.Media.cs
    ├── Cdd.Subchannel.cs
    ├── Cdd.Control.cs
    ├── Cdd.Command.cs
    ├── Cdd.Timing.cs
    ├── Cdd.Tables.cs
    ├── Cdd.Context.Capture.cs
    └── Cdd.Context.Restore.cs
```

Déplacer les cinq fichiers CDD, `CdTrack` et `ICdDriveMedia`.

Le contrat de lecture du média n'a pas à rejoindre MediaEngine : il représente ici les besoins particuliers du lecteur Mega-CD. Il doit continuer à utiliser les services de lecture optique communs à travers le SDK.

## **Corrections CDD : validation des pistes**

Dans `Cdd.cs`, `Mount()` démonte le disque précédent avant d'avoir validé toutes les pistes du nouveau.

Il faut d'abord valider la totalité des informations, puis procéder au montage.

### **Nouveau code complet**

```
public void Mount(ICdDriveMedia media)
{
    ArgumentNullException.ThrowIfNull(media);

    IReadOnlyList<CdTrack> tracks = media.Tracks;
    int count = tracks.Count;

    if (count is < 1 or > 99)
    {
        throw new ArgumentException(
            "A disc needs 1 to 99 tracks.",
            nameof(media));
    }

    int previousEnd = int.MinValue;

    for (int i = 0; i < count; i++)
    {
        CdTrack track = tracks[i];

        if (track.EndLba <= track.StartLba ||
            track.StartLba < previousEnd ||
            track.Type is < 0 or > 2)
        {
            throw new ArgumentException(
                $"Invalid CD track {i + 1}.",
                nameof(media));
        }

        previousEnd = track.EndLba;
    }

    if (media.LeadOutLba < previousEnd)
    {
        throw new ArgumentException(
            "Invalid CD lead-out.",
            nameof(media));
    }

    Unload();

    for (int i = 0; i < count; i++)
    {
        CdTrack source = tracks[i];
        track_t target = cdd.toc.tracks[i];

        target.start = source.StartLba;
        target.end = source.EndLba;
        target.type = source.Type;
        target.loopEnabled = source.LoopMode;
        target.loopOffset = source.LoopOffset;
    }

    cdd.toc.last = count;
    cdd.toc.end = media.LeadOutLba;

    cdd.toc.tracks[count].start =
        media.LeadOutLba;

    cdd.loaded = 1;

    _media = media;

    SeekAudio(0, 0);

    Reset();
}
```

Tester notamment le montage de pistes non contiguës, les pregaps et le remplacement d'un disque par une image invalide. Les restrictions proposées supposent des intervalles de pistes non chevauchants et une fin exclusive, conformément au parcours actuel du CDD.

# **8. GAPS — Emplacement correct**

Le GAPS est bien un circuit intégré Sega, assurant le pont entre le bus G2 de la Dreamcast et le périphérique PCI RTL8139 du BBA.

Il possède également une fenêtre de mémoire DMA de 32 Kio.&#x20;

[image](https://www.google.com/s2/favicons?domain=https://dreamcast.wiki\&sz=32)

dreamcast.wiki+1



Son emplacement est donc correct :

```
src/RetroMediaLab.Chips/Controllers/Sega/GAPS/
```

Le découpage est également cohérent. Il ne faut ni déplacer le GAPS dans SegaEmu, ni fusionner son implémentation avec le RTL8139.

En revanche, j'ai retrouvé des problèmes dans les chemins de lecture.

# **9. GAPS — Optimiser les accès RAM du CPU**

Les méthodes `ReadMemory()` et `WriteMemory()` passent actuellement par un tampon intermédiaire de quatre octets puis par les méthodes DMA.

Pour les accès ordinaires de 8, 16 et 32 bits, on peut lire directement la RAM et conserver le chemin DMA uniquement lorsque l'accès franchit sa limite.

## **Nouveau fichier&#x20;**`Gaps.Memory.Read.cs`

```
using System.Buffers.Binary;

namespace RetroMediaLab.Chips.Controllers.Sega.GAPS;

public sealed partial class Gaps
{
    private uint ReadMemory(uint address, uint size)
    {
        if ((address & 0x8000) != 0)
            address += _dmaOffset;

        int offset = (int)(address & GapsRamMask);

        if (size == 1)
            return Ram[offset];

        if (offset <= GapsRamSize - (int)size)
        {
            ReadOnlySpan<byte> memory =
                Ram.AsSpan(offset);

            return size switch
            {
                2 => BinaryPrimitives
                    .ReadUInt16LittleEndian(memory),

                4 => BinaryPrimitives
                    .ReadUInt32LittleEndian(memory),

                _ => throw new ArgumentOutOfRangeException(
                    nameof(size))
            };
        }

        Span<byte> bytes = stackalloc byte[4];
        bytes.Clear();

        ReadDma(address, bytes[..(int)size]);

        return BinaryPrimitives
            .ReadUInt32LittleEndian(bytes);
    }
}
```

## **Nouveau fichier&#x20;**`Gaps.Memory.Write.cs`

```
using System.Buffers.Binary;

namespace RetroMediaLab.Chips.Controllers.Sega.GAPS;

public sealed partial class Gaps
{
    private void WriteMemory(
        uint address,
        uint data,
        uint size)
    {
        if ((address & 0x8000) != 0)
            address += _dmaOffset;

        int offset = (int)(address & GapsRamMask);

        if (size == 1)
        {
            Ram[offset] = unchecked((byte)data);
            return;
        }

        if (offset <= GapsRamSize - (int)size)
        {
            Span<byte> memory = Ram.AsSpan(offset);

            switch (size)
            {
                case 2:
                    BinaryPrimitives.WriteUInt16LittleEndian(
                        memory, unchecked((ushort)data));
                    return;

                case 4:
                    BinaryPrimitives.WriteUInt32LittleEndian(
                        memory, data);
                    return;

                default:
                    throw new ArgumentOutOfRangeException(
                        nameof(size));
            }
        }

        Span<byte> bytes = stackalloc byte[4];

        BinaryPrimitives.WriteUInt32LittleEndian(
            bytes, data);

        WriteDma(address, bytes[..(int)size]);
    }
}
```

Les tests existants `Gaps.Dma.Tests.cs` couvrent déjà le rebouclage mémoire et l'offset DMA. Il faudra compléter uniquement les cas d'accès CPU 8/16/32 bits.

# **10. GAPS — Optimiser et sécuriser les lectures de registres**

Les écritures GAPS ont déjà été optimisées lors du chantier BBA. En revanche, les lectures utilisent toujours un tampon intermédiaire et des traces Debug systématiques.

Il existe également deux accès `_device!` susceptibles de provoquer une exception lorsque le RTL8139 est détaché.

## **Nouveau fichier complet&#x20;**`Gaps.Bus.Read.cs`

```
using System.Buffers.Binary;
using System.Diagnostics;

namespace RetroMediaLab.Chips.Controllers.Sega.GAPS;

public sealed partial class Gaps
{
    public uint ReadMem(uint address, uint size)
    {
        if (size is not (1 or 2 or 4))
        {
            throw new ArgumentOutOfRangeException(
                nameof(size));
        }

        if ((address & GapsRamBaseMask) == GapsRamBase)
            return ReadMemory(address, size);

        switch (address & 0xFFFF00)
        {
            case GapsBridge:
            case GapsBridge + 0x100:
            {
                int offset = (int)(
                    address & (GapsBridgeSize - 1));

                if (offset > GapsBridgeSize - (int)size)
                    return UnmappedRead(size);

                uint data = ReadLittleEndian(
                    Registers.AsSpan(offset), size);

                return offset == GapsReset
                    ? data & 0xFF
                    : data;
            }

            case GapsPciConfig:
                return ReadPciConfiguration(address, size);

            case GapsRtlRegisters:
                return _device is { } device
                    ? (uint)device.ReadPort(
                        address & (GapsRtlRegistersSize - 1),
                        size)
                    : UnmappedRead(size);

            default:
                return uint.MaxValue;
        }
    }

    private static uint ReadLittleEndian(
        ReadOnlySpan<byte> source,
        uint size)
    {
        return size switch
        {
            1 => source[0],

            2 => BinaryPrimitives
                .ReadUInt16LittleEndian(source),

            4 => BinaryPrimitives
                .ReadUInt32LittleEndian(source),

            _ => throw new ArgumentOutOfRangeException(
                nameof(size))
        };
    }

    private static uint UnmappedRead(uint size)
    {
        return size switch
        {
            1 => 0xFFu,
            2 => 0xFFFFu,
            _ => uint.MaxValue
        };
    }
}
```

## **Nouveau fichier complet&#x20;**`Gaps.Pci.Configuration.cs`

```
namespace RetroMediaLab.Chips.Controllers.Sega.GAPS;

public sealed partial class Gaps
{
    private uint ReadPciConfiguration(
        uint address,
        uint size)
    {
        if (_device is not { } device)
            return UnmappedRead(size);

        int offset = (int)(
            address & (GapsPciConfigSize - 1));

        ReadOnlySpan<byte> configuration =
            device.PciConfiguration;

        if (offset > configuration.Length - (int)size)
            return UnmappedRead(size);

        return ReadLittleEndian(
            configuration[offset..],
            size);
    }
}
```

Ajouter également au début de `WriteMem()` :

```
if (size is not (1 or 2 or 4))
{
    throw new ArgumentOutOfRangeException(
        nameof(size));
}
```

Le retour de bits à 1 en l'absence du périphérique est ici une convention de robustesse cohérente avec une lecture PCI inexistante. Le comportement précis des accès non alignés ou franchissant les registres du GAPS reste à confirmer sur le matériel.

# **11. GAPS — Optimiser les écritures des registres du pont**

Le chemin d'écriture du pont utilise encore un `stackalloc` suivi d'une copie mémoire.

Dans `Gaps.Bus.Write.cs`, remplacer :

```
Span<byte> bytes = stackalloc byte[4];

BinaryPrimitives.WriteUInt32LittleEndian(
    bytes, data);

bytes[..(int)size].CopyTo(
    Registers.AsSpan((int)address));
```

Par :

```
int offset = (int)address;

if (offset > Registers.Length - (int)size)
    return;

Span<byte> registers = Registers.AsSpan(offset);

switch (size)
{
    case 1:
        registers[0] = unchecked((byte)data);
        break;

    case 2:
        BinaryPrimitives.WriteUInt16LittleEndian(
            registers,
            unchecked((ushort)data));
        break;

    case 4:
        BinaryPrimitives.WriteUInt32LittleEndian(
            registers, data);
        break;
}
```

Conserver ensuite le traitement des registres GAPS et leurs effets secondaires actuels.

# **12. GAPS — Sauvegarde et restauration**

Dans `Gaps.Context.Restore.cs`, le contexte restaure `_interruptPending`, mais ne réactualise pas la ligne d'interruption.

## **Nouveau code complet**

```
using System.IO;

namespace RetroMediaLab.Chips.Controllers.Sega.GAPS;

public sealed partial class Gaps
{
    public void Deserialize(BinaryReader reader)
    {
        reader.BaseStream.ReadExactly(Registers);

        reader.BaseStream.ReadExactly(Ram);

        _dmaOffset =
            reader.ReadUInt32() & GapsRamMask;

        _interruptPending =
            reader.ReadBoolean();

        SetInterrupt();
    }
}
```

Il faudra vérifier l'ordre de restauration avec le RTL8139 et Holly, afin que la ligne finale corresponde à l'état sauvegardé.

Ne pas changer la taille du contexte.

# **13. Arborescence finale**

Après les déplacements, le dossier `Controllers/Sega/CD` ne devrait plus exister.

```
RetroMediaLab.Chips/
└── Controllers/
    ├── Sanyo/
    │   └── LC8951/
    │       ├── Constants/
    │       ├── Contracts/
    │       ├── Interfaces/
    │       └── Services/
    └── Sega/
        ├── MCE/
        │   ├── Constants/
        │   ├── Contracts/
        │   ├── Interfaces/
        │   └── Services/
        └── GAPS/
            ├── Constants/
            ├── Interfaces/
            └── Services/

RetroMediaLab.Emulation.Sega/
└── Emulators/
    └── SegaEmu/
        └── Machines/
            └── MegaCd/
                └── Hardware/
                    └── CD/
                        ├── Contracts/
                        ├── Interfaces/
                        └── Services/
```

# **14. Ordre des interventions**

| Étape | Travail                                               |
| ----- | ----------------------------------------------------- |
| 1     | Déplacer, renommer et découper CDC → Sanyo LC8951     |
| 2     | Déplacer, renommer et découper GFX → Sega MCE         |
| 3     | Déplacer et découper CDD dans SegaEmu                 |
| 4     | Actualiser tous les consommateurs et tests            |
| 5     | Corriger les échéances DMA du CDC                     |
| 6     | Optimiser les transferts Word RAM du MCE              |
| 7     | Corriger le montage CDD et son propriétaire `CdDrive` |
| 8     | Optimiser les lectures et écritures GAPS              |
| 9     | Corriger la restauration GAPS                         |
| 10    | Valider et mesurer chaque composant                   |

Pour l'étape 7, il faut également retirer les appels prématurés à `Unload()` dans les méthodes `Load()` et `Mount()` de `CdDrive`, en ne libérant l'ancien média qu'après le montage réussi du nouveau.

Les mesures devront inclure les performances Debug/Release, les allocations, les registres, les interruptions, les contextes sauvegardés et les données transférées.

**Je n'ai pas compilé ni benchmarké les nouveaux codes.** L'identification matérielle est confirmée, mais la fidélité complète des LC8951/LC89515 et du GAPS nécessite encore un audit approfondi de leurs registres.

Ne pas toucher au portage GenesisPlusGXCS, au NEC, au SH7034, au SH-2 ni à MediaEngine pendant ce lot.
## Découpage réalisé

Comparaison Roslyn après les seuls renommages prévus : 44 membres LC8951, 65 MCE Graphics et 62 CDD, jetons identiques hors espaces. Les modèles restent encapsulés dans leurs partials ; les interfaces de bus sont sorties de la déclaration principale. Les deux tests CDD et leur fixture sont déplacés vers Cdd.Media.Tests.cs dans LocalEmulationTests, assertions conservées. Les références devenues inutiles dans Saturn/SCSP sont uniquement retirées pour la compilation.

Les noms de fichiers des consommateurs de tests modifiés sont harmonisés : Peripheral.Chip.Tests.cs et Audio.State.Source.Tests.cs. Les tailles et l'ordre des contextes ne changent pas pendant ces déplacements.

Réserve architecturale de la revue : ILc8951Bus expose encore le raccordement des registres Mega-CD et HardwareType. La séparation complète de ces registres et des profils LC8951/LC89515 reste un travail ultérieur, sans duplication d'implémentation dans ce lot.
## Complément demandé avant clôture

- [x] Vérification exhaustive du banc et des raccordements
  - [x] Modifier `artifacts/megacd-gaps-1ed6bfa-check/Bench/Chip.Bench.cs` : oracle indépendant sur toute la RAM, sentinelles, registres et empreintes des trois transferts de 2 048 octets, avant/après ; écrire les preuves Debug/Release dans le dossier results.
  - [x] Compléter ce document avec les dépendances réellement déclarées par Chips, les lecteurs conservés/supprimés, le contrôle du nommage des fichiers/types, la réserve LC8951/LC89515 et le tableau définitif GAPS.

## Validation finale — 11 décembre 2026

### Protocole

Référence : sources de 1ed6bfa après renommage/découpage sans changement algorithmique (comparaison Roslyn conservée). Anciennes et nouvelles classes exécutées dans le même processus .NET 10 Windows x64, tiering désactivé (`DOTNET_TieredCompilation=0`), données identiques et chauffe préalable. Cinq passages alternés A/B puis B/A ; valeurs = médianes. Gain positif = coût réduit. Mesures intrinsèques, sans extrapolation aux FPS.

Debug, par passage : 4 096 transferts MCE, 512 lots CDC, 262 144 paires RAM GAPS ou accès registre, 8 192 montages CDD. Pour stabiliser les premières mesures Release trop courtes, les répétitions ont été multipliées par 16 **dans les deux versions**, opérations identiques. Les premiers résultats restent conservés ; la table utilise le Release prolongé.

Le CDC est normalisé par transfert de 8 octets : chaque lot réarme un contexte puis exécute 256 appels, réarmement inclus dans le coût. Les paires RAM GAPS comprennent une écriture et une lecture. À l’adresse 32767, seuls les accès 16/32 bits traversent la frontière.

### Transferts complets vérifiés

Vérification supplémentaire hors chronométrage dans les deux builds : chaque route exécute **1 024 mots, exactement 2 048 octets**. RAM entière initialisée à 0xCD, résultat attendu calculé mot par mot par un oracle indépendant ; comparaison intégrale des 128/256 Kio avant/après, sentinelles non écrites comprises. Source à 0x3FFE et destination à huit octets de la fin : les deux frontières sont traversées. DAC final 0x47FE et registre destination 0x00FF vérifiés.

SHA-256 identiques avant/après et dans les deux builds :

- Banques 0 et 1 (131 072 octets) : `2B5E073C9E8A58018F3A28A0481F3D1B52A2598CD363FC763C90E9CEEC0F78D3`.
- RAM 2M (262 144 octets) : `CBA4B87DA45A895B76D7A1795971B7BDCA5E841A0559AF40C518062E4F376E06`.

Preuves : [Debug](../../artifacts/megacd-gaps-1ed6bfa-results/Verify.Debug.log), [Release](../../artifacts/megacd-gaps-1ed6bfa-results/Verify.Release.log). Les mêmes délégués et longueurs sont utilisés pendant les mesures. Les tests permanents couvrent aussi zéro, longueur impaire, bouclages multiples et changement de vue de banque.

### Contrôles fonctionnels

**77 contrôles distincts réussis dans chaque build : 73 Chips et 4 CDD.** Debug : 70 premiers contrôles puis seulement les compléments affectés, dont deux rejoués après ajout des assertions ; le complément de borne CDD est rejoué seul. Release : 73 contrôles Chips et les 4 CDD. Pas de campagne générale.

- CDC : échéance future, aucun transfert anticipé, granularité 8 octets, partiel/fin, DBC, IRQ, réveil du sous-CPU, bouclage temporel et contexte en cours de DMA.
- MCE : oracle des trois routes, tailles paires/impaires, données et registres finaux, source/destination circulaires, vues partagées remappées et contexte de 28 octets.
- GAPS : DMA circulaire existant, tailles CPU 8/16/32 bits, décalage, registres, périphérique absent, dépassements/tailles invalides, contexte inchangé de 33 285 octets, IRQ rétablie et décalage restauré masqué.
- RTL8139 existant : accès PCI via GAPS, reprise du contexte RX et échéance de timer restaurée.
- CDD : secteurs empruntés, reprise au même échantillon, rejet des TOC invalides (zéro/cent pistes, recouvrement, type, largeur, lead-out), ancien contexte préservé ; CdDrive conserve le média courant après rejet et ne le libère qu’après adoption du remplaçant, sans détruire un objet remonté sur lui-même.
- Banc : contextes et comptes DMA identiques, Word RAM/registres identiques, RAM/contexte GAPS identiques, contexte CDD, deltas audio en attente et **PCM non nul strictement identiques** avant/après en Debug et Release.

Compilations ciblées Chips et SegaEmu Debug/Release réussies. Les quatre tests CDD de LocalEmulationTests sont compilés depuis leur véritable source dans un hôte temporaire ciblé, sans construire ce projet transversal entier. Aucun build global de l’application ou des 24 modules.

### Architecture et réserves

Chips.csproj ne déclare aucune ProjectReference ; aucune référence de code à MediaEngine ou RetroMediaLab.Emulation dans Chips. Les InternalsVisibleTo existants ne sont pas des dépendances de projet. Aucun global using MediaEngine ajouté. Les recherches des anciennes références Controllers.Sega.CD, ICdcBus, IGfxBus, cdc_t et gfx_t sont vides dans les consommateurs du lot ; GenesisPlusGXCS reste exclu et inchangé.

Fichiers à points ; types réellement renommés : **Lc8951, Lc8951State, ILc8951Bus, MceGraphics, MceGraphicsState, IMceGraphicsBus**. Cdd, CdTrack et ICdDriveMedia sont déplacés vers SegaEmu, noms publics conservés selon la revue. Les noms privés historiques du CDD restent inchangés. Le dossier Chips/Controllers/Sega/CD est supprimé.

Un seul CDD est conservé dans SegaEmu : CdDrive possède le média, Cdd l’emprunte, MediaEngineDisc adapte les interfaces optiques du SDK. Aucun parseur de format, accès direct au fichier ou lecteur concurrent ajouté au CDD, LC8951 ou MCE. CdDrive.Load ouvre toujours via MediaEngineDisc.OpenAsync → SDK. Ni MediaEngine ni les lecteurs des autres machines n’ont été modifiés.

**LC8951/LC89515 : réserve maintenue conformément à la revue.** Le code existant distingue uniquement le masque d’auto-incrément de registre selon HardwareType : 0x1F pour 2/3, 0x0F sinon. Branche conservée à l’identique ; ce n’est pas un profil LC89515 explicite et cela ne prouve pas l’équivalence de tous ses registres avec LC8951. Aucun comportement différentiel non documenté ni deuxième moteur inventé. Séparation des profils et du décodage Mega-CD encore exposé par ILc8951Bus à traiter ultérieurement. MceGraphics représente seulement la partie graphique du MCE.

Restauration IRQ : HollyFirmware est chargé avant le BBA ; GAPS réapplique son état, RTL8139 réévalue ensuite `(IntrStatus & IntrMask)` via UpdateIrq → bus.SetInterrupt → GAPS.SetPciIrq ; le host pilote Holly ExpPci. DeserializeSystemPeripherals console ne réécrit pas cette ligne ensuite. Contrôles de contexte GAPS/RTL ciblés réussis ; pas de campagne Dreamcast supplémentaire.

### Mesures avant/après

Passages, minima/maxima et allocations : [Debug](../../artifacts/megacd-gaps-1ed6bfa-results/Bench.Debug.json), [Release stabilisé](../../artifacts/megacd-gaps-1ed6bfa-results/Bench.Release.Stable.json). Journaux détaillés conservés dans le même dossier.

| Opération | Debug avant → après (ns) | Gain | Release avant → après (ns) | Gain |
| --- | ---: | ---: | ---: | ---: |
| MCE DMA bank0 / 2048 bytes | 255 958,350 → 231,177 | 99,91 % | 6 874,471 → 99,524 | 98,55 % |
| MCE DMA bank1 / 2048 bytes | 252 140,649 → 237,500 | 99,91 % | 6 435,304 → 89,165 | 98,61 % |
| MCE DMA bank2 / 2048 bytes | 248 912,793 → 213,550 | 99,91 % | 5 668,759 → 84,949 | 98,50 % |
| CDC DMA / 8 octets, rearmement amorti | 18,906 → 20,195 | -6,82 % | 5,117 → 5,273 | -3,04 % |
| GAPS CPU R/W size1 contigu | 110,487 → 27,941 | 74,71 % | 14,025 → 8,286 | 40,92 % |
| GAPS CPU R/W size1 adresse 32767 | 112,639 → 27,898 | 75,23 % | 17,690 → 8,717 | 50,72 % |
| GAPS CPU R/W size2 contigu | 112,702 → 62,297 | 44,72 % | 14,728 → 9,468 | 35,71 % |
| GAPS CPU R/W size2 adresse 32767 | 191,774 → 193,798 | -1,06 % | 22,003 → 21,761 | 1,10 % |
| GAPS CPU R/W size4 contigu | 113,955 → 62,652 | 45,02 % | 13,395 → 9,264 | 30,84 % |
| GAPS CPU R/W size4 adresse 32767 | 203,375 → 195,211 | 4,01 % | 22,557 → 22,231 | 1,44 % |
| GAPS bridge read32 | 4 048,594 → 30,339 | 99,25 % | 5,691 → 5,302 | 6,83 % |
| GAPS bridge write32 | 32,928 → 19,164 | 41,80 % | 5,715 → 4,473 | 21,74 % |
| CDD mount two tracks | 745,251 → 744,031 | 0,16 % | 350,738 → 343,875 | 1,96 % |

Allocation mesurée : 0 octet/opération pour tous ces chemins, sauf la lecture de registre GAPS Debug avant correction : **136 → 0 octet**. Sa forte accélération inclut la suppression du message Debug interpolé ; elle ne provient pas uniquement de la lecture little-endian.

Le surcoût CDC est conservé pour corriger l’échéance future ; la dispersion recouvre une partie de ce petit écart. Le montage CDD est pratiquement inchangé, sans gain démontré. Les accès GAPS bouclés restent proches de la référence. Aucun surcoût inexpliqué important justifiant μProf/PerfMon : ces outils n’ont pas été lancés.

Aucun commit ni push effectué.

## Nettoyage final

- [x] Supprimer les sources, outils et binaires temporaires de `artifacts/megacd-gaps-1ed6bfa-check/` et les JSON vides `results/Verify.Debug.json` / `results/Verify.Release.json`, après conservation des preuves et mesures ; retirer les espaces finaux des sources créées.
