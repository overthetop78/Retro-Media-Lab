# Saturn et SH7034 — corrections après b13d0d39

## Plan d'exécution dans l'ordre demandé

- [x] 1. Secteurs Saturn
  - [x] Créer les copies de référence exactes des sources concernées dans artifacts/saturn-b13d0d39-check/Reference avant modification, pour les comparaisons de fin de lot.
  - [x] Modifier `src/RetroMediaLab.Emulation.Sega/Emulators/SegaEmu/Machines/Saturn/Hardware/CD/Block/Services/Saturn.Cd.Block.Media.cs` : respecter la taille sélectionnée, copier les 2352 octets, renseigner la taille du bloc alloué et contrôler les indices avant allocation.
- [x] 2. DMA du lecteur
  - [x] Modifier `Hardware/CD/Drive/Services/Saturn.Cd.Drive.Dma.cs` : contrôler la lecture, les limites source et destination sans acquitter un transfert invalide ; documenter les comportements matériels encore incertains ici.
- [x] 3. TOC
  - [x] Modifier `Hardware/CD/Drive/Services/Saturn.Cd.Drive.Toc.cs` : parcourir les pistes réelles et utiliser le lead-out pour la dernière.
- [x] 4. FIFO YGR
  - [x] Modifier `src/RetroMediaLab.Chips/Controllers/Hitachi/YGR/Services/Ygr.Fifo.cs` : protéger la capacité et préserver les lectures vides ; modifier `Ygr.Dma.cs` avec les conditions équivalentes proposées.
- [x] 5. SCI SH7034
  - [x] Modifier `src/RetroMediaLab.Chips/CPU/Hitachi/SH1/Sh7034.cs` : avancer le SCI par échéance avec la période actuelle, préserver les callbacks et comparer états et flux série à l'ancienne boucle ; retirer TickSerial si inutilisé.
- [x] 6. DMA SH7034
  - [x] Modifier `Sh7034.cs` : arrêter les itérations inactives sans supprimer les interrogations DREQ possibles ; mesurer séparément les charges demandées.
- [x] 7. Mémoire commune
  - [x] Modifier `src/RetroMediaLab.Chips/Common/Memory/Memory.Access.Stream.cs` : copies en bloc, limites des tailles impaires et atomicité des lectures ; comparer les trois formats et les erreurs.
- [x] 8. Découpage SH7034
  - [x] Déplacer et répartir `Sh7034.cs`, `Sh7034.State.cs` et `ISh7034.cs` sous `CPU/Hitachi/SH1/SH7034/{Constants,Contracts,Interfaces,Services}` selon l'arbre fourni ; conserver le constructeur principal et tous les corps hors corrections précédentes, actualiser les namespaces et consommateurs.
- [ ] 9. Validation ciblée et LLE
  - [x] Compléter les tests existants concernés, ou créer seulement les tests autonomes de non-régression manquants, avec des noms à points ; enregistrer les résultats Debug/Release dans ce document.
  - [x] Créer sous `artifacts/saturn-b13d0d39-check/` un banc temporaire de comparaison des versions et de mesure des chemins SCI/DMA/FIFO/mémoire ; conserver ses résultats dans `artifacts/saturn-b13d0d39-results/`, puis supprimer le banc et ses binaires après validation.
  - [x] Compléter ce document avec l'identification du firmware SH1 et le résultat de démarrage LLE ; ne pas corriger le SH2 générique ni MediaEngine.

## Revue technique fournie par l'utilisateur
J'ai récupéré le commit [`b13d0d39`](https://github.com/overthetop78/Retro-Media-Lab/commit/b13d0d39d0bc9d32db4bbbb4eb9916c6fca7b82f?utm_source=chatgpt.com) — **Découpler les puces et la cartographie Saturn**.

La séparation architecturale est nettement meilleure. En revanche, j'ai identifié plusieurs problèmes qui dépassent les simples performances :

- Le SCI du SH7034 est exécuté cycle par cycle, même lorsqu'il est inactif.
- Le DMA du SH7034 présente également des boucles inutiles lorsqu'aucun transfert n'est possible.
- Le lecteur CD Saturn peut dépasser les limites de ses tampons DMA.
- Les accès mémoire SH7034 effectuent deux décodages successifs.
- Les fonctions communes de chargement mémoire peuvent encore être optimisées.
- Le SH7034 reste monolithique malgré le découplage.

# **1. SH7034 — Supprimer la boucle SCI lorsque le périphérique est inactif**

Fichier :

`src/RetroMediaLab.Chips/CPU/Hitachi/SH1/Sh7034.cs`

## **Code actuel**

```
public void RunOnchipCycles(
    int cycles,
    ISerialDevice device)
{
    TickTimerFast(3, cycles);
    TickTimerFast(4, cycles);

    for (int cycle = 0; cycle < cycles; cycle++)
        TickSerial(0, device);
}
```

À chaque cycle, `TickSerial()` vérifie notamment si `SciTend` est actif. Lorsque la transmission est terminée, cette méthode remet simplement le compteur à zéro et quitte.

Il est inutile de répéter cette opération plusieurs centaines de fois.

## **Nouveau code complet**

```
public void RunOnchipCycles(
    int cycles,
    ISerialDevice device)
{
    TickTimerFast(3, cycles);
    TickTimerFast(4, cycles);

    if (cycles <= 0)
        return;

    ref SerialChannel serial = ref _sci[0];

    for (int cycle = 0; cycle < cycles; cycle++)
    {
        if ((serial.Ssr & SciTend) != 0)
        {
            serial.SerialClockCounter = 0;
            break;
        }

        TickSerial(0, device);
    }
}
```

Cette première correction conserve le fonctionnement actif existant et élimine les itérations après la fin de la transmission.

# **2. SH7034 — Exécuter le SCI par échéance plutôt que par cycle**

La correction précédente peut être poussée plus loin.

Le SCI utilise un compteur et ne réalise une opération série que lorsque :

```
serial.SerialClockCounter > (serial.Brr + 1) * 4
```

Il est donc possible d'avancer directement jusqu'au prochain bit, sans parcourir individuellement tous les cycles intermédiaires.

Cette version remplace celle du point 1. Il ne faut pas cumuler les deux.

## **Nouveau code complet**

```
public void RunOnchipCycles(
    int cycles,
    ISerialDevice device)
{
    TickTimerFast(3, cycles);
    TickTimerFast(4, cycles);

    if (cycles <= 0)
        return;

    ref SerialChannel serial = ref _sci[0];

    while (cycles > 0)
    {
        if ((serial.Ssr & SciTend) != 0)
        {
            serial.SerialClockCounter = 0;
            return;
        }

        Debug.Assert((serial.Smr & 3) < 2);

        int period = (serial.Brr + 1) * 4 + 1;

        int remaining = Math.Max(
            1, period - serial.SerialClockCounter);

        if (cycles < remaining)
        {
            serial.SerialClockCounter += cycles;
            return;
        }

        cycles -= remaining;

        serial.SerialClockCounter += remaining;

        if ((serial.Scr & (SciTe | SciRe)) ==
            (SciTe | SciRe))
        {
            ReceiveSerialBit(device.GetSerialBit(), 0);

            device.SetSerialBit(
                TransmitSerialBit(0));
        }

        serial.SerialClockCounter = 0;
    }
}
```

Supprimer ensuite `TickSerial()` si elle n'a plus de consommateur.

Le `+1` dans la période est volontaire : le code actuel déclenche le transfert avec `>` et non `>=`. Il faut conserver cette temporisation pendant l'optimisation.

Le résultat doit être comparé à l'ancienne version, notamment pour les interruptions réentrantes, les transmissions partielles, les changements de BRR et les compteurs série.

**Cette optimisation présente potentiellement beaucoup plus d'intérêt que les précédents essais de dévirtualisation du bus.**

# **3. SH7034 — Éliminer les boucles DMA inactives**

Toujours dans `Sh7034.cs`.

## **Code actuel**

```
public void ExecuteDma(int cycles)
{
    for (int i = 0; i < cycles; i++)
        TickDma(1);
}
```

`TickDma()` commence systématiquement par vérifier les registres DMAOR et CHCR.

Lorsque le canal est désactivé, aucune opération n'est effectuée. Il est donc inutile de répéter ces contrôles pour chaque cycle.

## **Nouveau code complet**

```
public void ExecuteDma(int cycles)
{
    if (cycles <= 0)
        return;

    ref DmaChannel channel = ref _dmac[1];

    for (int i = 0; i < cycles; i++)
    {
        if ((_dmaor & 7) != 1 ||
            (channel.Chcr & 3) != 1)
        {
            return;
        }

        int mode = (channel.Chcr >> 8) & 0xF;

        if (mode is not (2 or 3))
            return;

        TickDma(1);
    }
}
```

Cette version élimine les cycles inutiles lorsque le canal est désactivé ou lorsqu'il termine son transfert.

Il ne faut pas sortir prématurément lorsque `dmaRequest()` retourne `false` : ce signal externe peut évoluer et son interrogation doit être conservée.

Mesurer séparément :

- DMA désactivé.
- DMA actif sans DREQ.
- DMA actif avec DREQ.
- Fin du transfert avec interruption.

Le chemin actif contient encore des contrôles redondants : leur suppression pourra être intégrée en extrayant le corps de transfert de `TickDma()`, à condition de conserver les contrôles sur ses autres consommateurs.

# **4. YGR — Corriger le débordement du FIFO**

Fichier :

`src/RetroMediaLab.Chips/Controllers/Hitachi/YGR/Services/Ygr.Fifo.cs`

Il existe un véritable problème ici.

## **Code actuel**

```
private void WriteFifo(ushort value)
{
    Debug.Assert(_fifoCount != FifoSize);

    _fifo[_fifoWritePointer++] = value;
    _fifoWritePointer &= FifoMask;
    _fifoCount++;
}
```

En Release, `Debug.Assert()` disparaît.

Si le FIFO est plein, `_fifoCount` dépasse sa capacité et `FifoFull()` retourne ensuite `false`, puisque cette méthode utilise une égalité stricte.

Le circuit peut alors continuer à accepter des données alors que son tampon est saturé.

## **Nouveau code complet de&#x20;**`Ygr.Fifo.cs`

```
using System.Diagnostics;

namespace RetroMediaLab.Chips.Controllers.Hitachi.YGR;

public sealed partial class Ygr
{
    private ushort ReadFifo()
    {
        int pointer = _fifoReadPointer;

        if ((_transferControl & 4) != 0)
            Debug.Assert(_fifoCount > 0);

        _fifoReadPointer = (pointer + 1) & FifoMask;

        if (_fifoCount > 0)
            _fifoCount--;

        return _fifo[pointer];
    }

    private void WriteFifo(ushort value)
    {
        if (_fifoCount >= FifoSize)
            return;

        int pointer = _fifoWritePointer;

        _fifo[pointer] = value;

        _fifoWritePointer =
            (pointer + 1) & FifoMask;

        _fifoCount++;
    }

    private bool FifoFull() =>
        _fifoCount >= FifoSize;

    private bool FifoEmpty() =>
        _fifoCount == 0;
}
```

Le rejet lorsque le FIFO est plein constitue ici une protection de cohérence de l'émulation. Le comportement physique exact du YGR en cas de débordement reste à confirmer. Je conserve volontairement le comportement actuel des lectures sur FIFO vide.

# **5. YGR — Simplifier les contrôles DMA**

Fichier :

`Controllers/Hitachi/YGR/Services/Ygr.Dma.cs`

## **Code complet de remplacement**

```
namespace RetroMediaLab.Chips.Controllers.Hitachi.YGR;

public sealed partial class Ygr
{
    public bool DreqAsserted()
    {
        int control = _transferControl;

        if ((control & 4) == 0)
            return false;

        if (_fifoCount >= FifoSize)
            return false;

        return (control & 1) == 0 ||
               _fifoCount != 0;
    }

    public bool CheckABusWait(
        uint address,
        int size)
    {
        if ((address & 0x7FFF) > 0xFFF ||
            (address & 0x3F) > 2)
        {
            return false;
        }

        if ((_transferControl & 4) == 0)
            return false;

        return size switch
        {
            1 => _fifoCount == 0,
            2 => _fifoCount < 2,
            _ => true
        };
    }
}
```

Cette version élimine les appels aux méthodes intermédiaires `FifoEmpty()` et `FifoFull()` sur ces chemins fréquents.

Les conditions logiques restent identiques pour les états valides du FIFO.

# **6. Mémoire commune — Optimiser Load et Save**

Fichier :

`src/RetroMediaLab.Chips/Common/Memory/Memory.Access.Stream.cs`

Actuellement, les chargements et sauvegardes parcourent chaque octet individuellement, y compris pour le format Big Endian qui ne nécessite aucune transformation.

Il existe également un problème de limites avec les mémoires Word Swapped de taille impaire : l'opération `address ^ 1` peut produire un index hors tampon.

## **Nouveau fichier complet**

```
using System.IO;

namespace RetroMediaLab.Chips.Common.Memory;

public static partial class MemoryAccess
{
    public static bool Load(
        Span<byte> memory,
        int type,
        Stream? input)
    {
        if (input is null || type is < 1 or > 3)
            return false;

        try
        {
            long length = input.Length;

            if (length < 0 || length > memory.Length)
                return false;

            int size = (int)length;

            if (type == 2 &&
                BitConverter.IsLittleEndian &&
                (size & 1) != 0 &&
                size == memory.Length)
            {
                return false;
            }

            byte[] buffer = new byte[size];

            input.Position = 0;
            input.ReadExactly(buffer);

            Span<byte> source = buffer;

            switch (type)
            {
                case 1:
                    source.CopyTo(memory);
                    break;

                case 2:
                    if (!BitConverter.IsLittleEndian)
                    {
                        source.CopyTo(memory);
                        break;
                    }

                    int evenLength = size & ~1;

                    for (int i = 0; i < evenLength; i += 2)
                    {
                        memory[i] = source[i + 1];
                        memory[i + 1] = source[i];
                    }

                    if (evenLength != size)
                        memory[evenLength + 1] = source[evenLength];

                    break;

                case 3:
                    if (BitConverter.IsLittleEndian)
                    {
                        source.Reverse();

                        source.CopyTo(
                            memory[(memory.Length - size)..]);
                    }
                    else
                    {
                        source.CopyTo(memory);
                    }

                    break;
            }

            return true;
        }
        catch (IOException)
        {
            return false;
        }
    }

    public static bool Save(
        ReadOnlySpan<byte> memory,
        int type,
        Stream? output)
    {
        if (output is null)
            return true;

        if (type is < 1 or > 3)
            return false;

        if (type == 2 &&
            BitConverter.IsLittleEndian &&
            (memory.Length & 1) != 0)
        {
            return false;
        }

        try
        {
            if (type == 1 || !BitConverter.IsLittleEndian)
            {
                output.Write(memory);
                return true;
            }

            byte[] buffer = memory.ToArray();

            Span<byte> destination = buffer;

            if (type == 2)
            {
                for (int i = 0; i < destination.Length; i += 2)
                {
                    (destination[i], destination[i + 1]) =
                        (destination[i + 1], destination[i]);
                }
            }
            else
            {
                destination.Reverse();
            }

            output.Write(destination);

            return true;
        }
        catch (IOException)
        {
            return false;
        }
    }
}
```

Cette implémentation conserve le tampon temporaire au chargement pour éviter de modifier la mémoire si la lecture du flux échoue en cours d'opération.

En revanche, la sauvegarde Big Endian n'alloue désormais plus de tableau intermédiaire.

Il faut vérifier les trois formats, les tailles paires et impaires, les chargements partiels et les erreurs de lecture.

# **7. Saturn CD Block — Corriger la lecture des secteurs**

Fichier :

`Hardware/CD/Block/Services/Saturn.Cd.Block.Media.cs`

J'ai trouvé trois erreurs dans `ReadUnfilteredSector()` :

- En Mode 2 Form 2, la méthode peut copier 2324 octets alors que la taille demandée est 2048.
- Pour les secteurs de 2352 octets, elle ne copie aucune donnée.
- Elle modifie `work.Size` au lieu de `block.Size`, ce qui peut fausser la taille de la partition.

## **Nouveau code complet**

```
private Partition? ReadUnfilteredSector(uint fad)
{
    if (Area.CdDeviceOutput is not { } filter ||
        Area.BufferFull != 0)
    {
        return null;
    }

    Partition partition = GetPartition(filter);

    int blockIndex = partition.BlockCount;

    if (blockIndex >= partition.Blocks.Length)
        return null;

    Block work = Area.WorkBlock;

    if (Area.CdInterface!.ReadSectorFad(
        fad, work.Data) == 0)
    {
        return null;
    }

    ReadOnlySpan<byte> raw = work.Data;

    int size = (int)Area.GetSectorSize;

    int offset = size switch
    {
        2048 => raw[15] == 2 ? 24 : 16,
        2336 => 16,
        2340 => 12,
        2352 => 0,
        _ => -1
    };

    if (offset < 0 ||
        size > 2352 - offset)
    {
        return null;
    }

    Block? block = AllocateBlock(
        ref partition.BlockNumbers[blockIndex],
        size);

    if (block is null)
        return null;

    raw.Slice(offset, size).CopyTo(block.Data);

    block.Size = size;
    block.Fad = fad;

    block.FileNumber = 0;
    block.ChannelNumber = 0;
    block.Submode = 0;
    block.CodingInfo = 0;

    ReadOnlySpan<byte> syncHeader =
    [
        0, 0xFF, 0xFF, 0xFF,
        0xFF, 0xFF, 0xFF, 0xFF,
        0xFF, 0xFF, 0xFF, 0
    ];

    block.IsMode2 =
        raw[..12].SequenceEqual(syncHeader) &&
        raw[15] == 2;

    if (block.IsMode2)
    {
        block.FileNumber = raw[16];
        block.ChannelNumber = raw[17];
        block.Submode = raw[18];
        block.CodingInfo = raw[19];
    }

    work.Fad = fad;

    partition.Blocks[blockIndex] = block;

    if (partition.Size == -1)
        partition.Size = 0;

    partition.Size += block.Size;
    partition.BlockCount++;

    return partition;
}
```

Cette version respecte strictement la taille demandée. Il faudra cependant confirmer la règle matérielle Saturn pour les secteurs XA Form 2 lorsqu'une taille de 2048 octets est sélectionnée : la correction du débordement est nécessaire, mais le comportement exact de cette commande doit être validé.

# **8. Saturn CD Drive — Corriger les limites DMA**

Fichier :

`Hardware/CD/Drive/Services/Saturn.Cd.Drive.Dma.cs`

Le code actuel fait confiance au registre TCR :

```
int words = sh1.DmaChannel0WordCount;

for (int i = 0; i < words * 2; i += 2)
{
    WriteWordWordSwapped(
        memory.Sh1Dram,
        destination + (uint)i,
        (ushort)((buffer[12 + i] << 8) |
                  buffer[13 + i]));
}
```

Deux problèmes :

- TCR peut demander davantage de données que les 2448 octets disponibles.
- La destination est masquée uniquement au début du transfert. Une écriture franchissant la limite des 512 Kio de DRAM peut provoquer une exception.

Il faut également contrôler le résultat de `ReadSectorFad()`.

## **Nouveau code complet proposé**

```
private void DoDataRead()
{
    if (sh1.DmaChannel0TransferActive)
    {
        Span<byte> buffer = stackalloc byte[2448];

        buffer.Clear();

        bool valid = true;

        if (_drive.DiscFad < 150)
        {
            FadToMsfBcd(
                (int)_drive.DiscFad,
                buffer[12..]);

            buffer[15] = 1;
        }
        else if (_drive.DiscFad >= GetTrackStartFad(-1))
        {
            Span<byte> sector = buffer[12..];

            MakeRingData(sector);

            FadToMsfBcd(
                unchecked((int)_drive.DiscFad),
                sector);

            sector[3] = 2;

            sector.Slice(4, 8).Clear();

            sector[6] = 28;
            sector[10] = 28;

            sector.Slice(2348, 4).Clear();
        }
        else
        {
            valid = CdInterface.ReadSectorFad(
                _drive.DiscFad, buffer) != 0;
        }

        int words = sh1.DmaChannel0WordCount;

        const int SourceOffset = 12;
        const int MaxWords = (2448 - SourceOffset) / 2;

        if (valid && words <= MaxWords)
        {
            Span<byte> ram = memory.Sh1Dram;

            uint destination =
                sh1.DmaChannel0Destination & 0x7FFFF;

            for (int i = 0; i < words; i++)
            {
                int offset = SourceOffset + i * 2;

                ushort value = (ushort)(
                    (buffer[offset] << 8) |
                    buffer[offset + 1]);

                uint address =
                    (destination + (uint)(i * 2))
                    & 0x7FFFF;

                WriteWordWordSwapped(
                    ram, address, value);
            }

            sh1.CompleteDmaChannel0Transfer();
        }
    }

    _drive.DiscFad++;

    if (_drive.DiscFad >= 150 &&
        _drive.DiscFad < GetTrackStartFad(-1))
    {
        CdInterface.ReadAheadFad(_drive.DiscFad);
    }

    ygr.CdIrq(0x10);
}
```

Cette proposition empêche les dépassements pour les destinations alignées. Le traitement des adresses impaires, des transferts trop longs et des erreurs de lecture doit être confirmé matériellement avant de considérer le DMA comme finalisé. Il ne faut pas inventer un acquittement de transfert.

# **9. Saturn CD Drive — Corriger le parcours des pistes**

Fichier :

`Hardware/CD/Drive/Services/Saturn.Cd.Drive.Toc.cs`

## **Code actuel**

```
for (int i = 0; i < _drive.NumTocEntries; i++)
{
    int trackStart = (int)GetTrackStartFad(i + 1);
    int trackEnd = (int)GetTrackStartFad(i + 2);

    // ...
}
```

Le nombre d'entrées TOC n'est pas le nombre de pistes. Les entrées A0, A1 et A2 appartiennent également à la TOC.

Cette boucle peut donc consulter des entrées qui ne correspondent pas à des pistes.

## **Nouveau code complet**

```
private int Toc10GetTrack(int fad)
{
    int count = _drive.NumTracks;

    if (count <= 0)
        return 1;

    if (fad < GetTrackStartFad(1))
        return 1;

    for (int i = 0; i < count; i++)
    {
        uint start = GetTrackStartFad(i + 1);

        uint end = i + 1 == count
            ? GetTrackStartFad(-1)
            : GetTrackStartFad(i + 2);

        if (fad >= start && fad < end)
            return i + 1;
    }

    return 0;
}
```

Vérifier impérativement les disques de 1 à 99 pistes, les pregaps et le lead-out.

# **10. SH7034 — Terminer le découpage architectural**

`Sh7034.cs` contient encore plus de 1500 lignes. Le changement de nom n'est pas suffisant.

Il faut également organiser le processeur par référence matérielle, puisque SH-1 désigne une famille et SH7034 une puce précise.

```
CPU/Hitachi/SH1/SH7034/
├── Constants/
│   ├── Sh7034.Constants.cs
│   └── Sh7034.Register.Constants.cs
├── Contracts/
│   └── Sh7034.State.cs
├── Interfaces/
│   └── ISh7034.cs
└── Services/
    ├── Sh7034.cs
    ├── Control/
    │   └── Sh7034.Control.Initialize.cs
    ├── Bus/
    │   ├── Sh7034.Bus.Read.cs
    │   └── Sh7034.Bus.Write.cs
    ├── Registers/
    │   ├── Sh7034.Register.Read.Byte.cs
    │   ├── Sh7034.Register.Read.Word.cs
    │   ├── Sh7034.Register.Read.Long.cs
    │   ├── Sh7034.Register.Write.Byte.cs
    │   ├── Sh7034.Register.Write.Word.cs
    │   └── Sh7034.Register.Write.Long.cs
    ├── DMA/
    │   ├── Sh7034.Dma.cs
    │   ├── Sh7034.Dma.Register.cs
    │   └── Sh7034.Dma.Transfer.cs
    ├── SCI/
    │   ├── Sh7034.Sci.cs
    │   ├── Sh7034.Sci.Register.cs
    │   ├── Sh7034.Sci.Receive.cs
    │   ├── Sh7034.Sci.Transmit.cs
    │   └── Sh7034.Sci.Timing.cs
    ├── ITU/
    │   ├── Sh7034.Itu.cs
    │   ├── Sh7034.Itu.Register.cs
    │   ├── Sh7034.Itu.Timer.cs
    │   └── Sh7034.Itu.Capture.cs
    ├── INTC/
    │   └── Sh7034.Intc.cs
    ├── UBC/
    │   └── Sh7034.Ubc.cs
    ├── BSC/
    │   └── Sh7034.Bsc.cs
    ├── ADC/
    │   └── Sh7034.Adc.cs
    ├── GPIO/
    │   └── Sh7034.Gpio.cs
    └── TPC/
        └── Sh7034.Tpc.cs
```

L'interface série générique `ISerialDevice` peut rester au niveau de la famille SH-1.

Déclaration principale :

```
public sealed partial class Sh7034<TBus>(
    TBus externalBus,
    Func<bool> dmaRequest,
    Action clearExternalMemory,
    Action<int, int> sendInterrupt)
    : ISh7034
    where TBus : struct, ISh2Bus
```

Conserver le constructeur principal dans `Sh7034.cs`. Les autres fichiers partial ne doivent pas redéclarer ses paramètres.

# **11. Performances — Références à conserver**

| Opération             | Debug actuel | Release actuel |
| --------------------- | ------------ | -------------- |
| SH7034 accès direct   | 67,398 ns    | 5,334 ns       |
| SH7034 accès routé    | 84,854 ns    | 6,534 ns       |
| SH2 attente           | 11,062 ns    | 3,457 ns       |
| Saturn Sega Rally HLE | 29,363 FPS   | 133,118 FPS    |

Les nouveaux benchmarks doivent porter en priorité sur le SCI inactif, le SCI actif, le DMA inactif, le DMA actif et les contrôles FIFO.

Concernant le surcoût des accès SH7034 eux-mêmes, je ne propose pas de nouvel essai de dévirtualisation : le rapport confirme que les précédentes variantes n'ont rien apporté. Il faudra étudier le double décodage des adresses séparément.

# **12. Ordre des corrections**

1. Corriger la lecture des secteurs Saturn.
2. Sécuriser les limites DMA et le traitement des erreurs.
3. Corriger le parcours TOC.
4. Corriger la saturation FIFO du YGR.
5. Optimiser le SCI du SH7034 par échéance.
6. Optimiser le DMA inactif.
7. Optimiser les accès mémoire communs.
8. Découper le SH7034.
9. Valider le démarrage LLE avec un firmware SH-1 correctement identifié.

**Je n'ai pas compilé ni exécuté les codes proposés.** Les problèmes identifiés proviennent des sources réelles du commit, mais les performances restent à mesurer et certains comportements matériels nécessitent encore une confirmation.

Ne pas revenir sur les optimisations de MediaEngine, ni commencer la restructuration du SH-2 générique pour le moment.
## Réserves de mise en œuvre

DMA lecteur : pas de copie ni de TE pour une lecture échouée, une taille dépassant la source ou une destination impaire ; le FAD et l'IRQ lecteur continuent comme auparavant. Ce maintien du transfert en attente est une protection de l'émulation, pas une réaction matérielle confirmée. Le masquage par mot conserve la capacité physique de 512 Kio pour les destinations alignées. Secteurs : la commande 2048 copie exactement 2048 octets à partir de l'offset XA ; le comportement matériel Form 2 reste à confirmer. FIFO : rejet à saturation, comportement physique exact non confirmé ; lectures vides inchangées.

DMA SH7034 : le corps du transfert est extrait dans TransferDma ; TickDma conserve ses protections pour AssertDreq. ExecuteDma effectue les mêmes protections sans les doubler, puis appelle le même corps. Aucun arrêt sur DREQ faux : son interrogation reste par cycle actif.

Découpage : comparaison Roslyn des jetons de chaque membre avant/après, identité de tous les membres. Les constantes existantes de contrôle/status SCI sont réparties entre les deux fichiers Constants ; aucune table ni logique supplémentaire. Les namespaces suivent Services/Contracts/Interfaces ; ISerialDevice reste dans SH1.

### Fichiers de validation autonomes prévus
- [x] Créer `tests/RetroMediaLab.Chips.Tests/CPU/Hitachi/SH1/Sh7034.Peripherals.Tests.cs` : vérifier les frontières SCI, les callbacks, le DREQ et la fin DMA.
- [x] Créer `tests/RetroMediaLab.Chips.Tests/Common/Memory/Memory.Access.Stream.Tests.cs` : les trois formats, les tailles impaires, les chargements partiels et l'atomicité sur erreur.
- [x] Créer `tests/RetroMediaLab.Chips.Tests/Controllers/Sega/Ygr.Fifo.Tests.cs` : saturation, ordre et conditions d'attente.
- [x] Créer `tests/RetroMediaLab.LocalEmulationTests/Emulation/SegaEmu/Saturn.Cd.Transfer.Tests.cs` : tailles de secteurs, erreurs, limites DMA et TOC de 1 à 99 pistes, sans fichier extérieur.
- [x] Modifier `SH7034/Services/DMA/Sh7034.Dma.Transfer.cs` : retirer l'extraction intermédiaire défavorable au chemin Release sans DREQ ; faire retourner à TickDma si une prochaine itération peut être utile, y compris true lorsque DREQ est faux, et arrêter ExecuteDma seulement lorsque ses protections internes excluent tout transfert. Remesurer uniquement les quatre charges DMA.
- [x] Compléter `Sh7034.Peripherals.Tests.cs` et le banc temporaire avec le reset depuis l'IRQ RX et le réarmement DMA depuis son IRQ ; comparer le compteur, les bits émis et les requêtes à la référence.
- [x] Réindenter uniquement les fichiers SH7034 nouvellement découpés et les nouveaux tests via Roslyn, supprimer leurs imports auto-référents, vérifier l'identité des jetons hors imports.
- [x] Modifier `SH7034/Services/DMA/Sh7034.Dma.Transfer.cs` : regrouper la boucle et le corps du canal dans ExecuteDmaChannel(channel, cycles), appelé une seule fois par lot et par AssertDreq pour un cycle ; supprimer TickDma devenu inutile. Conserver les protections et l'interrogation DREQ à chaque itération active, sans duplication d'algorithme ; comparer uniquement les quatre charges DMA.

## Résultats finaux — 11 décembre 2026

### Fonctionnement effectivement contrôlé

- 19 contrôles de puces distincts passent en Debug et Release : les six cas de bus SH7034 existants, quatre cas SCI/DMA (frontière de bit, BRR modifié par callback, reset par callback et IRQ RX, DREQ/fin de DMA), sept cas mémoire et deux cas FIFO. Les contrôles déjà réussis n'ont pas été relancés en campagne générale ; seuls les cas affectés ont été rejoués après les corrections de préparation ou de DMA.
- 12 contrôles CD passent en Debug (502 ms) et Release (499 ms) : fenêtres 2048/2336/2340/2352, Mode 1 et XA Form 2, échec de lecture sans allocation, partition pleine, limite source DMA, destination impaire, franchissement des 512 Kio et TOC de 1 à 99 pistes avec pregap/lead-out.
- 222 comparaisons avant/après des états SCI/DMA/ITU, bits série, interruptions, nombres de lectures DREQ et écritures sont identiques dans les deux builds. BRR 0/1/7/31/255, lots fragmentés, changement de BRR en callback, reset en callback et IRQ RX, réarmement DMA en IRQ et DREQ intermittent sont couverts.
- Le découpage conserve les 89 membres et leurs jetons hors espaces. Le remplacement final de la boucle DMA est une optimisation ultérieure explicitement distincte de cette preuve de découpage.
- Les nouveaux fichiers et ceux déplacés suivent la nomenclature à points. ISerialDevice reste au niveau SH1. Aucun changement de MediaEngine ou du SH2 générique.

### Protocole et limites des mesures

Mesures intrinsèques, sans interface graphique ni FPS machine. Référence : sources exactes b13d0d39 compilées dans le même hôte temporaire, mêmes bus et callbacks synthétiques. Cinq passages de chaque version alternés, médiane, mêmes itérations ; tiering .NET désactivé explicitement. Les premiers passages avec tiering implicite ne servent pas de référence finale. Les JSON `artifacts/saturn-b13d0d39-results/Final.Debug.json` et `Final.Release.json` conservent aussi min/max et allocations.

La première préparation SCI chargeait deux TDR avant de libérer TEND : elle restait inactive. Les anciens chiffres « SCI actif » des fichiers Bench.Debug.log/Bench.Release.log sont invalides et remplacés par Bench.*.SCI.log ; une assertion vérifie désormais que TEND est bien effacé avant exécution. Le test d'IRQ a révélé cette erreur de banc ; aucun résultat attendu du moteur n'a été changé pour la masquer.

Pour le DMA, les essais avec corps extrait par mot, retour booléen et contrôles doublés sont retirés. La version finale centralise le corps dans ExecuteDmaChannel(channel, cycles) : un appel par lot, protections et DREQ à chaque cycle actif, AssertDreq réutilise le même corps pour un cycle. Le gain Release ne supprime pas le surcoût observé sur le chemin actif Debug.

Les allocations de 13 octets/lot SCI actif et 8 octets/lot DMA actif proviennent des listes de traces d'interruptions du banc, identiques des deux côtés ; elles ne sont pas attribuées au périphérique. Les allocations mémoire du tableau ci-dessous correspondent aux fonctions Load/Save et à leur tampon.

### Coûts intrinsèques avant → après

| Build | Charge | Avant (ns/lot) | Après (ns/lot) | Réduction du coût |
|---|---|---:|---:|---:|
| Debug | DMA active DREQ / 1024 words | 33026,20 | 38197,30 | -15,66 % |
| Debug | DMA active no DREQ / 1024 cycles | 12014,70 | 8395,70 | 30,12 % |
| Debug | DMA completion IRQ / 1 word + idle | 4195,78 | 144,25 | 96,56 % |
| Debug | DMA disabled / 1024 cycles | 4253,93 | 8,03 | 99,81 % |
| Debug | Memory Load type 1 / 64 KiB | 296031,50 | 5738,50 | 98,06 % |
| Debug | Memory Load type 2 / 64 KiB | 368619,10 | 199436,70 | 45,90 % |
| Debug | Memory Load type 3 / 64 KiB | 464674,00 | 7741,50 | 98,33 % |
| Debug | Memory Save type 1 / 64 KiB | 308834,00 | 22465,60 | 92,73 % |
| Debug | Memory Save type 2 / 64 KiB | 386968,70 | 245486,80 | 36,56 % |
| Debug | Memory Save type 3 / 64 KiB | 451937,00 | 8019,50 | 98,23 % |
| Debug | SCI active / 1024 cycles | 6725,42 | 404,68 | 93,98 % |
| Debug | SCI idle / 1024 cycles | 4091,72 | 40,31 | 99,01 % |
| Debug | YGR DREQ | 9,00 | 5,90 | 34,43 % |
| Debug | YGR FIFO pair | 16,90 | 15,79 | 6,56 % |
| Debug | YGR wait | 6,91 | 6,26 | 9,38 % |
| Release | DMA active DREQ / 1024 words | 7646,10 | 5302,20 | 30,65 % |
| Release | DMA active no DREQ / 1024 cycles | 3801,40 | 2815,40 | 25,94 % |
| Release | DMA completion IRQ / 1 word + idle | 2472,27 | 32,86 | 98,67 % |
| Release | DMA disabled / 1024 cycles | 2420,34 | 3,69 | 99,85 % |
| Release | Memory Load type 1 / 64 KiB | 22993,90 | 5730,90 | 75,08 % |
| Release | Memory Load type 2 / 64 KiB | 75968,90 | 29241,30 | 61,51 % |
| Release | Memory Load type 3 / 64 KiB | 83701,00 | 6842,80 | 91,82 % |
| Release | Memory Save type 1 / 64 KiB | 22285,90 | 21473,60 | 3,64 % |
| Release | Memory Save type 2 / 64 KiB | 80963,30 | 22235,00 | 72,54 % |
| Release | Memory Save type 3 / 64 KiB | 84913,80 | 7695,80 | 90,94 % |
| Release | SCI active / 1024 cycles | 2110,65 | 97,77 | 95,37 % |
| Release | SCI idle / 1024 cycles | 2052,81 | 12,53 | 99,39 % |
| Release | YGR DREQ | 2,51 | 2,65 | -5,57 % |
| Release | YGR FIFO pair | 5,47 | 4,49 | 17,81 % |
| Release | YGR wait | 3,83 | 3,05 | 20,41 % |

Un lot SCI/DMA contient 1 024 cycles ; le DMA avec DREQ effectue 1 024 mots, et le cas « completion IRQ » n'effectue qu'un mot puis le reste du budget est inactif. Les lignes YGR sont par appel ou paire FIFO. Les charges mémoire portent sur 64 Kio. Les plages courtes ou qui se recouvrent ne permettent pas d'attribuer un gain reproductible ; notamment Save type 1 Release améliore surtout les allocations (65 560 → 0 octet), pas un gain temporel établi.

### Identification du firmware et essai LLE

Le fichier local `F:\Retro\Sega\Roms\Batocera_43.1_BIOS_Pack\cdb\cdb_rom.bin` contient 65 536 octets. SHA-1 : `b3c20fbe57cd2eb595e9edac86817e5948dccae4` ; SHA-256 : `2dfb3618b5b612bb49abbf0d1d8d53016908bb81aa8c92515f0836203e0b7f1c`.

Son SHA-1 correspond exactement à **cdb106.bin, Saturn CD Block 1.06**, dans les [déclarations ROM de MAME](https://raw.githubusercontent.com/mamedev/mame/master/src/mame/sega/saturn_cdb.cpp). La révision matérielle YGR associée reste interrogative dans cette source ; aucune certitude supplémentaire n'est déduite.

Essai réel : Sega Rally Europe, BIOS Saturn EUR, CD Block LLE activé, SCSP Legacy, DSP interprété, PAL, 700 images de chauffe et 100 images observées. Après 800 images, la capture native 320 × 256 ouverte et inspectée reste uniforme, sans audio non nul. **Le démarrage du jeu LLE n'est pas validé.** Le passage vaut 38,10 FPS, mais ce chiffre n'est pas une référence de gameplay ni une mesure avant/après comparable aux chiffres HLE historiques. Les PC finaux et les empreintes sont conservés dans LLE.Release.json, la capture dans LLE.Release.png. Aucune modification du SH2 générique n'est engagée pour compenser ce résultat.

### Réserves ouvertes

- Démarrage LLE non réussi malgré identification du firmware : ne pas considérer l'audit Saturn terminé.
- DMA actif Debug : 33 026 → 38 197 ns/1 024 mots (+15,66 % de coût). L'optimisation est favorable aux états inactifs, au DREQ non satisfait et au Release, mais pas à tous les chemins Debug.
- Les réactions matérielles exactes aux DMA trop longs/impairs/lectures échouées, au débordement FIFO et au Form 2 lu en 2048 restent non établies ; les protections et limites sont décrites plus haut, sans inventer d'acquittement.

Commit demandé le 11 décembre 2026 ; aucun push demandé. Les réserves ci-dessus restent ouvertes.
Nettoyage final : le banc, les copies de référence, l'outil de découpage et leurs DLL sous artifacts/saturn-b13d0d39-check ont été supprimés après vérification de l'absence de processus actif. Les résultats, captures, preuves et journaux utiles restent dans artifacts/saturn-b13d0d39-results. Aucun build ni test relancé après ce nettoyage. L'étape 9 reste ouverte uniquement pour le démarrage effectif LLE.
