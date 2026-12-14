# **Maple — Lot 1 : sécurisation et optimisation des trames**

**Référence :** [`5aad9d47`](https://github.com/overthetop78/Retro-Media-Lab/commit/5aad9d47b6ec284d1d2f66b1df75a56d735dc0a8?utm_source=chatgpt.com), branche `osd-support`.

La restructuration est désormais correcte. Le dossier `Chips/Controllers/Sega/Maple` a disparu.

D'après le rapport de validation du commit :

| Validation                  | Debug   | Release |
| --------------------------- | ------- | ------- |
| Compilation Chips           | OK      | OK      |
| Compilation SegaEmu         | OK      | OK      |
| Tests Holly                 | 54/54   | 54/54   |
| Tests Maple, VMU et routage | 145/150 | 145/150 |

Les cinq tests en échec sont antérieurs à la restructuration. Ils concernent `MapleDmaReadsControllerAndReportsDisconnectedPort`, avec une interruption `MapleOverrun`.

## **Défauts identifiés dans le code actuel**

| Défaut                                               | Priorité     |
| ---------------------------------------------------- | ------------ |
| Écriture hors limites dans `MapleMessage.PushData()` | Critique     |
| Lecture hors limites dans `MapleMessage.ReadData()`  | Critique     |
| Lectures non bornées dans `MapleBase`                | Critique     |
| Écritures non bornées dans `MapleBase`               | Critique     |
| Taille de réponse DMA non contrôlée dans Holly       | Critique     |
| Accès directs non protégés dans MIE                  | Critique     |
| Cinq tests DMA en échec                              | Haute        |
| État statique partagé entre instances                | Haute        |
| Copie octet par octet de `RBytes` et `WBytes`        | Optimisation |
| Remplissage octet par octet de `WString`             | Optimisation |

On commence par les primitives communes, sans modifier les timings matériels ni les protocoles spécifiques des périphériques.

## **1. Maple.Message.cs**

**Chemin :**

`src/RetroMediaLab.Emulation.Sega/Emulators/SegaEmu/Hardware/Maple/Contracts/Maple.Message.cs`

### **Problème actuel**

```
public void PushData(ReadOnlySpan<byte> source)
{
    int offset = Size * 4;
    fixed (byte* data = Data)
        source.CopyTo(new Span<byte>(data + offset, source.Length));
    offset += source.Length;
    Size = unchecked((byte)((offset + 3) / 4));
}

public T ReadData<T>(int index = 0) where T : unmanaged
{
    fixed (byte* data = Data)
        return Unsafe.ReadUnaligned<T>(data + index * sizeof(T));
}
```

La construction d'un `Span` à partir d'un pointeur ne vérifie pas la capacité réelle du buffer.

De plus, les octets d'alignement ne sont pas initialisés et `Size` peut déborder.

### **Nouveau fichier complet**

```
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Hardware.Maple;

[StructLayout(LayoutKind.Sequential, Pack = 1, Size = 1024)]
public unsafe struct MapleMessage
{
    public const int HeaderSize = 4;
    public const int PayloadCapacity = byte.MaxValue * sizeof(uint);
    public const int FrameCapacity = HeaderSize + PayloadCapacity;

    public byte Command;
    public byte Destination;
    public byte Origin;
    public byte Size;

    public fixed byte Data[PayloadCapacity];

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public readonly uint GetDataSize()
        => (uint)Size * sizeof(uint);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void PushData<T>(T value) where T : unmanaged
    {
        if (sizeof(T) < sizeof(uint))
            throw new ArgumentException(
                "Maple data must contain at least one word.");

        PushData(new ReadOnlySpan<byte>(&value, sizeof(T)));
    }

    public void PushData(ReadOnlySpan<byte> source)
    {
        int offset = Size * sizeof(uint);

        if (source.Length > PayloadCapacity - offset)
            throw new ArgumentOutOfRangeException(nameof(source));

        int end = offset + source.Length;
        int alignedEnd = (end + 3) & ~3;

        fixed (byte* data = Data)
        {
            source.CopyTo(
                new Span<byte>(data + offset, source.Length));

            if (alignedEnd != end)
            {
                new Span<byte>(
                    data + end,
                    alignedEnd - end).Clear();
            }
        }

        Size = (byte)(alignedEnd / sizeof(uint));
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public T ReadData<T>(int index = 0) where T : unmanaged
    {
        int count = Size * sizeof(uint) / sizeof(T);

        if ((uint)index >= (uint)count)
            throw new ArgumentOutOfRangeException(nameof(index));

        fixed (byte* data = Data)
            return Unsafe.ReadUnaligned<T>(
                data + index * sizeof(T));
    }
}
```

**Résultat attendu :**

- Taille binaire toujours égale à 1 024 octets.
- Maximum de 255 mots de données.
- Aucun dépassement du buffer.
- Alignement déterministe.
- Suppression de la dépendance SH-4.
- Aucune allocation sur le chemin valide.

La mise à zéro des octets de remplissage est une décision de sécurisation, pas une modification matérielle Maple vérifiée.

## **2. Maple.Base.cs**

**Chemin relatif à&#x20;**`Hardware/Maple/`**&#x20;:**

`Services/Devices/Maple.Base.cs`

Il faut conserver un pointeur vers la fin du buffer de réponse pour contrôler les écritures, y compris les réponses particulières du MIE.

### **Ancien code**

```
public abstract unsafe partial class MapleBase : MapleDevice
{
    protected byte* DmaBufferOut;
    protected uint* DmaCountOut;
    protected MapleMessage* InMessage;
    protected byte* DmaBufferIn;
    protected uint DmaCountIn;
}
```

### **Nouveau fichier complet**

```
namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Hardware.Maple;

public abstract unsafe partial class MapleBase : MapleDevice
{
    protected byte* DmaBufferOut;
    protected byte* DmaBufferOutEnd;

    protected uint* DmaCountOut;

    protected MapleMessage* InMessage;

    protected byte* DmaBufferIn;
    protected uint DmaCountIn;
}
```

L'utilisation d'un pointeur de fin plutôt que du seul compteur est importante : le MIE peut déplacer son pointeur de sortie indépendamment de `DmaCountOut`.

## **3. Exception interne de traitement des trames**

**Nouveau fichier :**

`Contracts/Maple.Frame.Exception.cs`

```
namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Hardware.Maple;

internal sealed class MapleFrameException : Exception
{
    internal MapleFrameException(string message)
        : base(message)
    {
    }
}
```

Cette exception permet de distinguer une trame invalide d'une véritable erreur interne de l'émulateur.

Elle ne doit être levée que sur le chemin exceptionnel. Aucune allocation supplémentaire pour une trame valide.

## **4. Maple.Base.Read.cs**

**Chemin :**

`Services/Protocol/Maple.Base.Read.cs`

### **Ancien code problématique**

```
protected byte R8()
{
    byte value = *DmaBufferIn++;
    DmaCountIn--;
    return value;
}

protected void RBytes(Span<byte> destination)
{
    for (int i = 0; i < destination.Length; i++)
        destination[i] = R8();
}
```

Les lectures peuvent sortir du buffer et `DmaCountIn`, qui est non signé, peut repartir à `uint.MaxValue`.

### **Nouveau fichier complet**

```
using System.Runtime.CompilerServices;

namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Hardware.Maple;

public abstract unsafe partial class MapleBase
{
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    protected void EnsureReadable(uint length)
    {
        if (length > DmaCountIn)
            ThrowReadOverflow();
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static void ThrowReadOverflow()
    {
        throw new MapleFrameException(
            "Maple input buffer overflow.");
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    protected byte R8()
    {
        EnsureReadable(sizeof(byte));

        byte value = *DmaBufferIn;

        DmaBufferIn++;
        DmaCountIn--;

        return value;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    protected ushort R16()
    {
        EnsureReadable(sizeof(ushort));

        ushort value =
            Unsafe.ReadUnaligned<ushort>(DmaBufferIn);

        DmaBufferIn += sizeof(ushort);
        DmaCountIn -= sizeof(ushort);

        return value;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    protected uint R32()
    {
        EnsureReadable(sizeof(uint));

        uint value =
            Unsafe.ReadUnaligned<uint>(DmaBufferIn);

        DmaBufferIn += sizeof(uint);
        DmaCountIn -= sizeof(uint);

        return value;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    protected void Skip(uint length)
    {
        EnsureReadable(length);

        DmaBufferIn += length;
        DmaCountIn -= length;
    }

    protected void RBytes(Span<byte> destination)
    {
        uint length = (uint)destination.Length;

        EnsureReadable(length);

        new ReadOnlySpan<byte>(
            DmaBufferIn,
            destination.Length).CopyTo(destination);

        DmaBufferIn += length;
        DmaCountIn -= length;
    }

    protected uint ReadCount => DmaCountIn;
}
```

### **Optimisation réalisée**

Pour `RBytes`, au lieu d'effectuer une lecture, une incrémentation et une décrémentation pour chaque octet :

- Une vérification globale.
- Une copie mémoire groupée.
- Une seule mise à jour des compteurs.

Pour 512 octets, on passe notamment de 512 mises à jour des compteurs à une seule mise à jour de chacun.

Le gain en nanosecondes reste à mesurer.

## **5. Maple.Base.Write.cs**

**Chemin :**

`Services/Protocol/Maple.Base.Write.cs`

### **Ancien code problématique**

```
protected void WBytes(ReadOnlySpan<byte> source)
{
    foreach (byte value in source)
        W8(value);
}

protected void WString(string value, uint length)
{
    uint size = (uint)value.Length;

    Sh4Machine.Verify(length >= size, "length >= size");

    length -= size;

    foreach (char character in value)
        W8(character);

    while (length-- != 0)
        W8(' ');
}
```

### **Nouveau fichier complet**

```
using System.Runtime.CompilerServices;

namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Hardware.Maple;

public abstract unsafe partial class MapleBase
{
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    protected void EnsureWritable(uint length)
    {
        long remaining = DmaBufferOutEnd - DmaBufferOut;

        if (remaining < 0 || (ulong)remaining < length)
            ThrowWriteOverflow();
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static void ThrowWriteOverflow()
    {
        throw new MapleFrameException(
            "Maple output buffer overflow.");
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    protected void W8(uint value)
    {
        EnsureWritable(sizeof(byte));

        *DmaBufferOut = (byte)value;

        DmaBufferOut++;
        (*DmaCountOut)++;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    protected void W16(uint value)
    {
        EnsureWritable(sizeof(ushort));

        Unsafe.WriteUnaligned(
            DmaBufferOut, (ushort)value);

        DmaBufferOut += sizeof(ushort);
        *DmaCountOut += sizeof(ushort);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    protected void W32(uint value)
    {
        EnsureWritable(sizeof(uint));

        Unsafe.WriteUnaligned(DmaBufferOut, value);

        DmaBufferOut += sizeof(uint);
        *DmaCountOut += sizeof(uint);
    }

    protected void WBytes(ReadOnlySpan<byte> source)
    {
        uint length = (uint)source.Length;

        EnsureWritable(length);

        source.CopyTo(
            new Span<byte>(DmaBufferOut, source.Length));

        DmaBufferOut += length;
        *DmaCountOut += length;
    }

    protected void WString(string value, uint length)
    {
        uint size = (uint)value.Length;

        if (size > length)
            throw new MapleFrameException(
                "Maple string exceeds its field length.");

        EnsureWritable(length);

        byte* destination = DmaBufferOut;

        for (int i = 0; i < value.Length; i++)
            destination[i] = (byte)value[i];

        int padding = (int)(length - size);

        if (padding != 0)
        {
            new Span<byte>(
                destination + value.Length,
                padding).Fill((byte)' ');
        }

        DmaBufferOut += length;
        *DmaCountOut += length;
    }
}
```

**Optimisations :**

- Suppression des appels répétés à `W8`.
- Copie groupée des buffers.
- Remplissage groupé des espaces.
- Conservation de la conversion originale `char` vers `byte`.
- Aucune conversion de chaîne allouant un tableau.
- Suppression de la dépendance SH-4.

## **6. Maple.Base.Dma.cs**

**Chemin :**

`Services/Devices/Maple.Base.Dma.cs`

### **Ancien code problématique**

```
uint response = Dma(
    command,
    input + 1,
    inputLength - 4,
    output + 1,
    ref outputLength);
```

Aucune vérification préalable de `inputLength`. Aucune initialisation de limite d'écriture.

### **Nouveau fichier complet**

```
using System.Runtime.CompilerServices;
using RetroMediaLab.Chips.Controllers.Sega.Holly;

namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Hardware.Maple;

public abstract unsafe partial class MapleBase
{
    protected const uint MaximumFrameBytes =
        HollyMapleDma.DmaOutputWordCount * sizeof(uint);

    protected const uint MaximumPayloadBytes =
        MaximumFrameBytes - sizeof(uint);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    protected static bool IsValidFrameLength(uint length)
    {
        return length >= sizeof(uint)
            && length <= MaximumFrameBytes
            && (length & 3) == 0;
    }

    protected uint Dma(
        uint command,
        uint* input,
        uint inputLength,
        uint* output,
        ref uint outputLength)
    {
        fixed (uint* count = &outputLength)
        {
            DmaBufferOut = (byte*)output;

            DmaBufferOutEnd =
                DmaBufferOut + MaximumPayloadBytes;

            DmaCountOut = count;

            DmaBufferIn = (byte*)input;
            DmaCountIn = inputLength;

            try
            {
                return Dma(command);
            }
            finally
            {
                DmaBufferOut = null;
                DmaBufferOutEnd = null;
                DmaCountOut = null;
                DmaBufferIn = null;
                DmaCountIn = 0;
            }
        }
    }

    protected abstract uint Dma(uint command);

    public override uint RawDma(
        uint* input,
        uint inputLength,
        uint* output)
    {
        if (output == null)
            throw new ArgumentNullException(nameof(output));

        if (input == null || !IsValidFrameLength(inputLength))
            return WriteNoResponse(output);

        uint header = input[0];

        uint command = header & 0xff;
        uint recipient = (header >> 8) & 0xff;
        uint sender = (header >> 16) & 0xff;

        uint outputLength = 0;

        InMessage = (MapleMessage*)input;

        try
        {
            uint response = Dma(
                command,
                input + 1,
                inputLength - sizeof(uint),
                output + 1,
                ref outputLength);

            if (outputLength > MaximumPayloadBytes
                || (outputLength & 3) != 0)
            {
                return WriteFrameError(
                    output, sender, recipient);
            }

            if ((recipient & 0x20) != 0)
                recipient |= Bus.GetAttachedDevices(BusId);

            output[0] =
                response
                | (sender << 8)
                | (recipient << 16)
                | ((outputLength / sizeof(uint)) << 24);

            return outputLength + sizeof(uint);
        }
        catch (MapleFrameException)
        {
            return WriteFrameError(
                output, sender, recipient);
        }
        finally
        {
            InMessage = null;
        }
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    protected static uint WriteNoResponse(uint* output)
    {
        output[0] = uint.MaxValue;
        return sizeof(uint);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    protected static uint WriteFrameError(
        uint* output,
        uint sender,
        uint recipient)
    {
        output[0] =
            (uint)MapleProtocol.MDRE_TransmitAgain
            | (sender << 8)
            | (recipient << 16);

        return sizeof(uint);
    }
}
```

**Réserve matérielle :** le choix de `MDRE_TransmitAgain` pour une trame malformée reste à confirmer par la documentation ou des essais matériels. C'est actuellement une stratégie de rejet sécurisé, pas un comportement certifié de la Dreamcast.

## **7. Protection supplémentaire dans Holly**

**Chemin :**

`src/RetroMediaLab.Chips/Controllers/Sega/Holly/Services/Maple/Holly.Maple.Dma.Transfer.cs`

### **Ancien bloc**

```
outputLength = device.RawDma(
    data, payloadLength * sizeof(uint), output);
```

### **Nouveau bloc complet**

```
outputLength = device.RawDma(
    data,
    payloadLength * sizeof(uint),
    output);

if (outputLength > DmaOutputWordCount * sizeof(uint)
    || (outputLength & 3) != 0)
{
    AbortDma(MapleOverrun);
    return;
}
```

Ce contrôle empêche Holly de relire au-delà de son buffer de réponse.

Attention : il ne protège pas contre un périphérique qui aurait déjà écrit au-delà du buffer. C'est pour cette raison que les protections des primitives d'écriture sont également nécessaires.

Je conserve les réponses de longueur nulle à ce stade, car certaines commandes MIE en produisent actuellement. Leur traitement devra être étudié séparément, notamment en mode strict.

## **8. Périphérique externe Raw**

**Chemin :**

`Services/Devices/Maple.External.Raw.Peripheral.cs`

### **Ancien code**

```
public override uint RawDma(
    uint* input, uint inputLength, uint* output) =>
    (uint)handler(
        PlayerNumber,
        new ReadOnlySpan<uint>(
            input, (int)(inputLength / sizeof(uint))),
        new Span<uint>(
            output, HollyMapleDma.DmaOutputWordCount));
```

Une valeur négative retournée par le callback est convertie en entier non signé.

### **Nouveau fichier complet**

```
using RetroMediaLab.Chips.Controllers.Sega.Holly;

namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Hardware.Maple;

internal sealed unsafe partial class MapleExternalRawPeripheral(
    MapleDeviceType type,
    MaplePeripheralFrame handler) : MapleDevice
{
    public override MapleDeviceType DeviceType => type;

    public override uint RawDma(
        uint* input,
        uint inputLength,
        uint* output)
    {
        const uint capacity =
            HollyMapleDma.DmaOutputWordCount * sizeof(uint);

        if (output == null)
            throw new ArgumentNullException(nameof(output));

        if (input == null
            || inputLength < sizeof(uint)
            || inputLength > capacity
            || (inputLength & 3) != 0)
        {
            output[0] = uint.MaxValue;
            return sizeof(uint);
        }

        int length = handler(
            PlayerNumber,
            new ReadOnlySpan<uint>(
                input, (int)(inputLength / sizeof(uint))),
            new Span<uint>(
                output, HollyMapleDma.DmaOutputWordCount));

        if ((uint)length > capacity || (length & 3) != 0)
        {
            output[0] = uint.MaxValue;
            return sizeof(uint);
        }

        return (uint)length;
    }
}
```

La convention existante selon laquelle le callback retourne une longueur en octets est conservée.

## **9. Attention : raccordements obligatoires avant compilation**

Il ne faut pas appliquer les modifications des primitives d'écriture seules.

J'ai vérifié que `MapleBaseMie.RawDma()` initialise directement les pointeurs, sans passer par `MapleBase.Dma()`.

Il faut donc également traiter :

| Fichier                                 | Modification nécessaire                                                                          |
| --------------------------------------- | ------------------------------------------------------------------------------------------------ |
| `Maple.Mie.Base.Dma.cs`                 | Initialiser `DmaBufferOutEnd`, contrôler les accès au firmware, intercepter les trames invalides |
| `Maple.Mie.Commands.cs`                 | Contrôler chaque accès direct à `DmaBufferIn`                                                    |
| `Maple.External.Stateful.Peripheral.cs` | Vérifier la longueur retournée par `Reply`                                                       |
| `Maple.External.Peripheral.cs`          | Vérifier la longueur retournée par le callback                                                   |
| `Rfid.Reader.Writer.Dma.cs`             | Contrôler le résultat avant manipulation de la réponse                                           |

Le MIE comporte notamment des accès directs à `DmaBufferIn[4]`, `[6]`, `[7]`, des longueurs fournies par les trames et des copies vers la mémoire du firmware.

**Ce lot n'est donc pas encore complet ni applicable isolément.** Les cinq raccordements doivent être fournis avant validation.

## **10. Mesures de performances obligatoires**

Avant toute modification, conserver une référence Debug et Release du commit `5aad9d47`.

| Benchmark               | Tailles à tester                  | Unité     |
| ----------------------- | --------------------------------- | --------- |
| `MapleMessage.PushData` | 4, 32, 128, 512, 1020 octets      | ns        |
| `MapleMessage.ReadData` | 8, 16, 32, 64 bits                | ns        |
| `R8/R16/R32`            | Lecture unitaire                  | ns        |
| `W8/W16/W32`            | Écriture unitaire                 | ns        |
| `RBytes`                | 16, 32, 128, 512, 1020 octets     | ns        |
| `WBytes`                | 16, 32, 128, 512, 1020 octets     | ns        |
| `WString`               | 30 et 60 octets                   | ns        |
| `RawDma`                | Identification et lecture manette | µs        |
| DMA Holly               | Trames simples et multiples       | µs        |
| Allocations             | Toutes les opérations valides     | octets/op |

### **État d'avancement**

- Vérification du dernier commit.
- Identification des défauts mémoire principaux.
- Code complet des primitives communes.
- Protection de la longueur DMA dans Holly.
- Correction du périphérique externe Raw.
- Raccordements MIE, RFID et périphériques externes.
- Tests permanents de dépassement mémoire.
- Correction des cinq tests DMA préexistants.
- Optimisation du DMA Holly.
- Isolation des états statiques.
- Benchmarks avant/après Debug et Release.

Aucun fichier modifié ni commit créé. Code proposé non compilé, performances non mesurées. Aucun gain chiffré n'est annoncé avant validation.

```mermaid
flowchart LR
 subgraph Chips[RetroMediaLab.Chips]
  Holly[Holly — contrôleur DMA Maple]
 end
 subgraph Sega[RetroMediaLab.Emulation.Sega]
  Bus[Bus Maple] --> Devices[Manettes / VMU / autres]
  Bus --> Arcade[MIE / JVS / RFID]
 end
 Holly -->|IHollyMapleBus / IHollyMapleDevice| Bus
```

Oui, c'est bien l'architecture que nous conservons.


**Holly doit pouvoir être instancié, fonctionner et être testé indépendamment de SegaEmu et du SH-4 concret.** Les périphériques sont raccordés par des interfaces, comme sur une véritable machine.

Le MIE, le JVS et les périphériques ne doivent pas être réintégrés dans Holly.

# **Maple — Lot 1.2 : finalisation des protections**

Ce lot complète obligatoirement le précédent. Je travaille toujours sur la référence `5aad9d47`.

Les fichiers supplémentaires examinés confirment plusieurs problèmes : accès non bornés à la mémoire du firmware MIE, accès directs aux commandes JVS, tailles de réponses non vérifiées et copies de structures potentiellement plus grandes que les trames réellement reçues.

## **1. Corriger la représentation de la trame entrante**

Il reste une subtilité dans le code précédent : `InMessage` pointe vers une structure de 1 024 octets, alors que le buffer reçu peut ne contenir que quelques mots.

Les périphériques VMU et les liaisons physiques peuvent transmettre cette structure entière. Il faut donc garantir que la structure existe réellement en mémoire.

### `Services/Devices/Maple.Base.Dma.cs`

Dans le nouveau `RawDma()` fourni précédemment, remplacer :

```
InMessage = (MapleMessage*)input;
```

Par :

```
MapleMessage message = default;

new ReadOnlySpan<byte>(
    input, (int)inputLength).CopyTo(
        new Span<byte>(&message, (int)inputLength));

if (message.GetDataSize() > inputLength - sizeof(uint))
    return WriteFrameError(output, sender, recipient);

InMessage = &message;
```

Et remplacer :

```
inputLength - sizeof(uint),
```

Dans l'appel à `Dma()` par :

```
message.GetDataSize(),
```

Cela protège les consommateurs de `InMessage` et empêche le périphérique de lire au-delà de la longueur annoncée par l'en-tête.

**Coût potentiel :** initialisation d'une structure de 1 Ko sur la pile. Aucune allocation managée, mais le coût CPU doit être mesuré. Une copie différée réservée aux liaisons physiques pourra être étudiée ensuite si nécessaire.

## **2. Maple.Mie.Base.Dma.cs**

**Chemin :** `Hardware/Maple/Services/MIE/Maple.Mie.Base.Dma.cs`

Ce fichier contourne les primitives d'initialisation de `MapleBase.RawDma()`. Il faut donc initialiser explicitement les limites et sécuriser les commandes de firmware.

### **Ancien code problématique**

```
DmaBufferOut = (byte*)output;
DmaCountOut = &outputLength;
DmaBufferIn = (byte*)input + 4;
DmaCountIn = inputLength - 4;
```

Et :

```
new ReadOnlySpan<byte>(
    DmaBufferIn + 4, bytes)
    .CopyTo(_firmwareRam.AsSpan(address));
```

La seconde opération peut lire au-delà de la trame, même si le tableau de destination est correctement borné.

### **Nouveau fichier complet**

```
using System.Diagnostics;
using System.IO;
using System.IO.Hashing;
using static RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Hardware.Maple.MapleProtocol;

namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Hardware.Maple;

internal abstract unsafe partial class MapleBaseMie
{
    protected void Reply(byte code, byte sizeWords = 0)
    {
        W32(
            (uint)code
            | 0x00200000u
            | ((uint)sizeWords << 24));
    }

    public override uint RawDma(
        uint* input,
        uint inputLength,
        uint* output)
    {
        if (output == null)
            throw new ArgumentNullException(nameof(output));

        if (input == null || !IsValidFrameLength(inputLength))
            return WriteNoResponse(output);

        uint header = input[0];
        uint command = header & 0xff;
        uint recipient = (header >> 8) & 0xff;
        uint sender = (header >> 16) & 0xff;

        uint payloadLength = (header >> 24) * sizeof(uint);

        if (payloadLength > inputLength - sizeof(uint))
            return WriteFrameError(output, sender, recipient);

        MapleMessage message = default;

        new ReadOnlySpan<byte>(
            input, (int)inputLength).CopyTo(
                new Span<byte>(&message, (int)inputLength));

        uint outputLength = 0;

        InMessage = &message;

        DmaBufferOut = (byte*)output + sizeof(uint);
        DmaBufferOutEnd = (byte*)output + MaximumFrameBytes;
        DmaCountOut = &outputLength;

        DmaBufferIn = (byte*)input + sizeof(uint);
        DmaCountIn = payloadLength;

        try
        {
#if DUMP_JVS
            Console.Write("JVS IN: ");
            foreach (byte value in new ReadOnlySpan<byte>(
                input, (int)inputLength))
            {
                Console.Write($"{value:x2} ");
            }
            Console.WriteLine();
#endif

            uint response = Dma(command);

            if (response != MDRE_UnknownCmd)
            {
                if (outputLength > MaximumPayloadBytes
                    || (outputLength & 3) != 0)
                {
                    return WriteFrameError(
                        output, sender, recipient);
                }

                output[0] =
                    response
                    | (sender << 8)
                    | (recipient << 16)
                    | ((outputLength / sizeof(uint)) << 24);

                return outputLength + sizeof(uint);
            }

            DmaBufferOut = (byte*)output;
            outputLength = 0;

            switch (command)
            {
                case MDC_JVSCommand:
                    Handle86Subcommand();
                    break;

                case MDC_JVSUploadFirmware:
                    UploadFirmware();
                    break;

                case MDC_JVSGetId:
                    Debug.WriteLine(
                        $"bus[{BusId}] JVS Get Id");

                    Reply((byte)MDRS_JVSGetIdReply, 7);
                    WBytes(JvsId.AsSpan(0, 28));

                    Reply((byte)MDRS_JVSGetIdReply, 5);
                    WBytes(JvsId.AsSpan(28, 20));
                    break;

                default:
                    Debug.WriteLine(
                        $"BaseMIE: Unknown Maple command {command:x}");

                    Reply((byte)MDRE_UnknownCmd);
                    break;
            }

            if (outputLength > MaximumFrameBytes
                || (outputLength & 3) != 0)
            {
                return WriteFrameError(
                    output, sender, recipient);
            }

#if DUMP_JVS
            Console.Write("JVS OUT: ");
            foreach (byte value in new ReadOnlySpan<byte>(
                output, (int)outputLength))
            {
                Console.Write($"{value:x2} ");
            }
            Console.WriteLine();
#endif

            return outputLength;
        }
        catch (MapleFrameException)
        {
            return WriteFrameError(
                output, sender, recipient);
        }
        finally
        {
            InMessage = null;
            DmaBufferOut = null;
            DmaBufferOutEnd = null;
            DmaCountOut = null;
            DmaBufferIn = null;
            DmaCountIn = 0;
        }
    }

    private void UploadFirmware()
    {
        EnsureReadable(2);

        if (DmaBufferIn[1] == 0xff)
        {
            _firmwareRam ??= new byte[0x10000];

            uint hash = XxHash32.HashToUInt32(_firmwareRam);

            Debug.WriteLine(
                $"JVS Firmware hash {hash:x8}");

            FirmwareLoaded(hash);

#if DUMP_JVS_FW
            for (int i = 0; ; i++)
            {
                string filename = $"z80_fw_{i}.bin";

                if (!File.Exists(filename))
                {
                    Debug.WriteLine(
                        $"Saving JVS firmware to {filename}");

                    using var stream = File.Create(filename);

                    foreach (byte value in _firmwareRam)
                    {
                        if (OperatingSystem.IsWindows()
                            && value == (byte)'\n')
                        {
                            stream.WriteByte((byte)'\r');
                        }

                        stream.WriteByte(value);
                    }

                    break;
                }
            }
#endif

            _firmwareRam = null;

            Reply((byte)MDRS_DeviceReply);
            return;
        }

        EnsureReadable(4);

        int bytes =
            DmaBufferIn[0] == 0xff ? 0x1c : 0x18;

        EnsureReadable((uint)(4 + bytes));

        int address =
            (DmaBufferIn[2] << 8) | DmaBufferIn[3];

        if (address > 0x10000 - bytes)
        {
            throw new MapleFrameException(
                "Invalid MIE firmware address.");
        }

        _firmwareRam ??= new byte[0x10000];

        new ReadOnlySpan<byte>(
            DmaBufferIn + 4, bytes).CopyTo(
                _firmwareRam.AsSpan(address, bytes));

        byte sum = 0;

        for (int i = 0; i < 0x1c; i++)
            sum = unchecked((byte)(sum + DmaBufferIn[i]));

        Reply((byte)MDC_JVSUploadFirmware, 1);
        W32(sum);
        Reply((byte)MDRS_DeviceReply);
    }

    protected override uint Dma(uint command)
    {
        switch (command)
        {
            case MDC_JVSSelfTest:
                W32(0);
                return MDRS_JVSSelfTestReply;

            case MDC_DeviceRequest:
                return MDRS_DeviceStatus;

            case MDC_AllStatusReq:
                return MDRS_DeviceStatusAll;

            case MDC_DeviceReset:
            case MDC_DeviceKill:
                return MDRS_DeviceReply;

            default:
                return MDRE_UnknownCmd;
        }
    }
}
```

### **Optimisation de Reply**

Ancien code :

```
W8(code);
W8(0);
W8(0x20);
W8(sizeWords);
```

Nouveau code : un seul `W32()`.

| Opération                | Avant    | Après    |
| ------------------------ | -------- | -------- |
| Écritures                | 4        | 1        |
| Mises à jour du pointeur | 4        | 1        |
| Mises à jour du compteur | 4        | 1        |
| Taille écrite            | 4 octets | 4 octets |

Le checksum et les réponses existantes sont conservés. Le gain réel reste à mesurer.

## **3. Maple.Mie.Base.Firmware.cs**

**Chemin :** `Hardware/Maple/Services/MIE/Maple.Mie.Base.Firmware.cs`

Le firmware en cours de chargement est actuellement partagé entre toutes les instances de MIE et RFID.

### **Ancien code**

```
private static byte[]? _firmwareRam;

private static readonly byte[] JvsId = new byte[56];
```

### **Nouveau fichier complet**

```
namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Hardware.Maple;

internal abstract unsafe partial class MapleBaseMie
{
    private byte[]? _firmwareRam;

    private static readonly byte[] JvsId = new byte[56];

    protected virtual void FirmwareLoaded(uint hash)
    {
    }
}

internal sealed unsafe partial class MapleMieImpl
{
    protected override void FirmwareLoaded(uint hash)
    {
        _hotd2p = hash == 0xa6784e26;

        _crazyMode =
            hash is 0xa7c50459 or 0xae841e36
            || _hotd2p;

        for (int i = 0; i < 32; i++)
            _repeatRequests[i, 0] = 0;
    }
}
```

Le tableau d'identification constant reste partagé. Seule la mémoire mutable du firmware devient propre à chaque périphérique.

C'est une première correction d'autonomie des périphériques, sans modifier Holly.

## **4. Maple.Mie.Commands.cs**

**Chemin :** `Hardware/Maple/Services/MIE/Maple.Mie.Commands.cs`

Le problème concerne les accès directs aux pointeurs. Par exemple :

```
uint count = DmaBufferIn[6];
uint index = 7;

for (uint i = 0; i < count; i++)
{
    node = DmaBufferIn[index];
    length = DmaBufferIn[index + 1];
    command = DmaBufferIn + index + 2;
    index += length + 2;
    SendJvsMessages(node, channel, true, length, command, false);
}
```

Aucune vérification ne garantit que les commandes annoncées sont réellement présentes.

Je préfère ajouter un validateur séparé plutôt que mélanger les contrôles de taille avec les algorithmes existants.

### **Nouveau fichier complet**

`Services/MIE/Maple.Mie.Commands.Validation.cs`

```
namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Hardware.Maple;

internal sealed unsafe partial class MapleMieImpl
{
    private void Validate86Subcommand(uint subcode)
    {
        switch (subcode)
        {
            case 0x13:
                ValidateJvsRequest(3);
                break;

            case 0x15:
                EnsureReadable(2);

                if (DmaBufferIn[1] >= _receiveLength.Length)
                    ThrowInvalidJvsCommand();

                if (_hotd2p && DmaCountIn >= 3)
                {
                    ValidateJvsRequest(
                        DmaCountIn >= 8 ? 8u : 3u);
                }

                break;

            case 0x17:
            case 0x19:
            case 0x21:
            case 0x33:
                ValidateJvsRequest(
                    DmaCountIn >= 8 ? 8u : 3u);
                break;

            case 0x27:
            case 0x35:
                ValidateJvsBatch();
                break;

            case 0x0b:
                EnsureReadable(4);

                int address =
                    DmaBufferIn[1] % _eeprom.Length;

                int size = Math.Min(
                    _eeprom.Length - address,
                    DmaBufferIn[2]);

                EnsureReadable((uint)(4 + size));
                break;

            case 0x03:
                EnsureReadable(2);
                break;

            case 0x47:
                EnsureReadable(5);
                break;
        }
    }

    private void ValidateJvsRequest(uint headerLength)
    {
        EnsureReadable(headerLength);

        uint length = DmaBufferIn[headerLength - 1];

        EnsureReadable(headerLength + length);
    }

    private void ValidateJvsBatch()
    {
        EnsureReadable(7);

        uint count = DmaBufferIn[6];
        uint index = 7;

        for (uint i = 0; i < count; i++)
        {
            EnsureReadable(index + 2);

            uint length = DmaBufferIn[index + 1];

            index += 2;

            EnsureReadable(index + length);

            index += length;
        }
    }

    private static void ThrowInvalidJvsCommand()
    {
        throw new MapleFrameException(
            "Invalid MIE JVS command.");
    }
}
```

### **Modification dans&#x20;**`MapleMieImpl.Handle86Subcommand()`

Ancien bloc :

```
byte node = 0;
byte* command = null;
uint length = 0;
byte channel = 0;
```

Nouveau bloc :

```
Validate86Subcommand(subcode);

byte node = 0;
byte* command = null;
uint length = 0;
byte channel = 0;
```

La validation doit intervenir **après** la conversion du sous-code effectuée par `_crazyMode`.

### **Modification dans&#x20;**`MapleBaseMie.Handle86Subcommand()`

Remplacer intégralement la méthode existante par :

```
protected virtual partial void Handle86Subcommand()
{
    EnsureReadable(1);

    Debug.WriteLine(
        $"BaseMIE: Unhandled JVS command (0x86) subcode {DmaBufferIn[0]:x}");

    Reply((byte)MDRE_UnknownCmd);
}
```

Ainsi, toutes les longueurs des commandes groupées sont contrôlées avant de modifier les cartes JVS ou leur EEPROM.

Les formats historiques courts et longs sont conservés. Leur exactitude matérielle devra être vérifiée lors de l'audit JVS.

## **5. Maple.Mie.Jvs.Send.cs**

**Chemin :** `Hardware/Maple/Services/MIE/Maple.Mie.Jvs.Send.cs`

### **Problèmes actuels**

- Copie d'une commande dont la longueur peut dépasser le buffer de 256 octets.
- Addition de la longueur de la commande et de celle de la répétition sans validation préalable.
- Appel d'une carte JVS avec une commande vide.
- Passage du buffer entier à la carte plutôt que de la portion réellement initialisée.
- Conversion d'une longueur de réponse en `byte` sans contrôle spécifique.

### **Nouveau fichier complet**

```
using System.Runtime.InteropServices;

namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Hardware.Maple;

internal sealed unsafe partial class MapleMieImpl
{
    private const int JvsCommandCapacity = 256;
    private const int JvsReceiveCapacity = 258;

    private void SendJvsMessage(
        uint node,
        uint channel,
        uint length,
        ReadOnlySpan<byte> data)
    {
        if (channel >= _receiveLength.Length)
        {
            throw new MapleFrameException(
                "Invalid JVS channel.");
        }

        if (length > (uint)data.Length)
        {
            throw new MapleFrameException(
                "Invalid JVS command length.");
        }

        if (length == 0 || node == 0 || node > IoBoards.Count)
            return;

        Span<byte> response =
            stackalloc byte[JvsCommandCapacity];

        uint outputLength = IoBoards[(int)node - 1]
            .HandleJvsMessage(
                data[..(int)length],
                length,
                response);

        if (outputLength == 0)
            return;

        if (outputLength > byte.MaxValue)
        {
            throw new MapleFrameException(
                "Invalid JVS response length.");
        }

        uint offset = _receiveLength[channel];

        int headerLength = _crazyMode ? 2 : 3;

        if (offset > JvsReceiveCapacity
            || outputLength + (uint)headerLength
                > JvsReceiveCapacity - offset)
        {
            return;
        }

        Span<byte> destination =
            MemoryMarshal.CreateSpan(
                ref _receiveBuffer[(int)channel, (int)offset],
                headerLength + (int)outputLength);

        if (_crazyMode)
        {
            destination[0] = 0;
            destination[1] = (byte)outputLength;
        }
        else
        {
            destination[0] = (byte)node;
            destination[1] = 0;
            destination[2] = (byte)outputLength;
        }

        response[..(int)outputLength].CopyTo(
            destination[headerLength..]);

        _receiveLength[channel] =
            offset + outputLength + (uint)headerLength;
    }

    private void SendJvsMessages(
        uint node,
        uint channel,
        bool useRepeat,
        uint length,
        byte* source,
        bool repeatFirst)
    {
        if (channel >= _receiveLength.Length
            || length > JvsCommandCapacity
            || (length != 0 && source == null))
        {
            throw new MapleFrameException(
                "Invalid JVS message.");
        }

        if (node == AllNodes)
        {
            if (length == 0)
                return;

            var data = new ReadOnlySpan<byte>(
                source, (int)length);

            for (uint i = 0; i < IoBoards.Count; i++)
                SendJvsMessage(i + 1, channel, length, data);

            return;
        }

        if (node is < 1 or > 32)
            return;

        int index = (int)node - 1;

        int repeatLength = useRepeat
            ? _repeatRequests[index, 0]
            : 0;

        if (repeatLength == 0)
        {
            if (length != 0)
            {
                SendJvsMessage(
                    node,
                    channel,
                    length,
                    new ReadOnlySpan<byte>(
                        source, (int)length));
            }

            return;
        }

        if (length > JvsCommandCapacity - repeatLength)
        {
            throw new MapleFrameException(
                "Combined JVS command exceeds capacity.");
        }

        int commandLength = (int)length;

        Span<byte> buffer =
            stackalloc byte[JvsCommandCapacity];

        var repeated =
            MemoryMarshal.CreateReadOnlySpan(
                ref _repeatRequests[index, 1],
                repeatLength);

        var current =
            new ReadOnlySpan<byte>(
                source, commandLength);

        if (repeatFirst)
        {
            repeated.CopyTo(buffer);

            current.CopyTo(
                buffer[repeatLength..]);
        }
        else
        {
            current.CopyTo(buffer);

            repeated.CopyTo(
                buffer[commandLength..]);
        }

        int total = commandLength + repeatLength;

        SendJvsMessage(
            node,
            channel,
            (uint)total,
            buffer[..total]);
    }
}
```

### **Optimisation importante**

L'ancien code réserve systématiquement un buffer temporaire de 256 octets et y copie la commande.

Le nouveau code transmet directement le buffer original quand aucune répétition n'est nécessaire.

| Situation          | Ancien code                    | Nouveau code          |
| ------------------ | ------------------------------ | --------------------- |
| Commande simple    | Copie temporaire               | Lecture directe       |
| Broadcast          | Copie temporaire               | Lecture directe       |
| Commande répétée   | Copie et déplacement possibles | Deux copies ordonnées |
| Allocation managée | 0                              | 0                     |

J'ai également retenu la taille réelle de l'en-tête en mode `_crazyMode` (2 octets), au lieu de systématiquement réserver 3 octets. C'est une correction de capacité interne qui nécessite un test de non-régression à la limite du buffer.

## **6. Maple.Mie.Jvs.Receive.cs**

**Chemin :** `Hardware/Maple/Services/MIE/Maple.Mie.Jvs.Receive.cs`

La méthode écrit directement dans `DmaBufferOut`, sans passer par `WBytes()`.

### **Nouveau fichier complet**

```
using System.Runtime.InteropServices;
using static RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Hardware.Maple.MapleProtocol;

namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Hardware.Maple;

internal sealed unsafe partial class MapleMieImpl
{
    private byte SenseLine(uint node)
        => node == IoBoards.Count
            ? (byte)0x8e
            : (byte)0x8f;

    private bool ReceiveJvsMessages(uint channel)
    {
        if (channel >= _receiveLength.Length)
        {
            throw new MapleFrameException(
                "Invalid JVS receive channel.");
        }

        uint payload = _receiveLength[channel];

        if (payload > JvsReceiveCapacity)
        {
            throw new MapleFrameException(
                "Invalid JVS receive length.");
        }

        const uint headerLength = 5 * sizeof(uint) + 3;

        uint words =
            (payload + headerLength - 1) / 4 + 1;

        if (payload == 0)
            EnsureWritable(24);
        else
            EnsureWritable(sizeof(uint) + words * sizeof(uint));

        if (payload == 0)
        {
            Reply((byte)MDRS_JVSReply, 5);
            W8(0x32);
        }
        else
        {
            Reply((byte)MDRS_JVSReply, (byte)words);
            W8(0x16);
        }

        W8(0xff);
        W8(0xff);
        W8(0xff);

        W32(0xffffff00);
        W32(0);
        W32(0);

        if (payload == 0)
        {
            W32(0);
            return false;
        }

        W8(0);
        W8(channel);

        W8(_crazyMode
            ? (byte)0x8e
            : SenseLine(_receiveBuffer[channel, 0]));

        uint length =
            words * sizeof(uint) - headerLength;

        WBytes(
            MemoryMarshal.CreateReadOnlySpan(
                ref _receiveBuffer[channel, 0],
                (int)payload));

        uint padding = length - payload;

        if (padding != 0)
        {
            EnsureWritable(padding);

            new Span<byte>(
                DmaBufferOut,
                (int)padding).Clear();

            DmaBufferOut += padding;
            *DmaCountOut += padding;
        }

        _receiveLength[channel] = 0;

        return true;
    }
}
```

La réponse est conservée à l'identique, avec contrôle de sa capacité totale avant écriture.

## **7. Maple.External.Stateful.Peripheral.cs**

**Chemin :** `Hardware/Maple/Services/Devices/Maple.External.Stateful.Peripheral.cs`

### **Ancienne méthode**

```
protected override uint Dma(uint command)
{
    var request = new ReadOnlySpan<byte>(
        DmaBufferIn, (int)ReadCount);

    var response = new Span<byte>(
        DmaBufferOut,
        (HollyMapleDma.DmaOutputWordCount - 1) * sizeof(uint));

    byte result = device.Reply(
        PlayerNumber, (byte)command,
        request, response,
        out int length, out bool relay);

    *DmaCountOut = (uint)length;

    if (relay)
        RelayMapleLink();

    return result;
}
```

### **Nouvelle méthode complète**

```
protected override uint Dma(uint command)
{
    var request = new ReadOnlySpan<byte>(
        DmaBufferIn,
        (int)ReadCount);

    int capacity = checked(
        (int)(DmaBufferOutEnd - DmaBufferOut));

    var response = new Span<byte>(
        DmaBufferOut,
        capacity);

    byte result = device.Reply(
        PlayerNumber,
        (byte)command,
        request,
        response,
        out int length,
        out bool relay);

    if ((uint)length > (uint)capacity
        || (length & 3) != 0)
    {
        throw new MapleFrameException(
            "Invalid stateful peripheral response length.");
    }

    DmaBufferOut += length;
    *DmaCountOut += (uint)length;

    if (relay)
        RelayMapleLink();

    return result;
}
```

Le périphérique ne dépend plus directement de `HollyMapleDma` pour connaître la capacité disponible.

Supprimer son import s'il n'est plus utilisé :

```
using RetroMediaLab.Chips.Controllers.Sega.Holly;
```

## **8. Maple.External.Peripheral.cs**

**Chemin :** `Hardware/Maple/Services/Devices/Maple.External.Peripheral.cs`

### **Ancienne méthode**

```
protected override uint Dma(uint command)
{
    Span<byte> payload =
        stackalloc byte[byte.MaxValue * sizeof(uint)];

    byte result = handler(
        PlayerNumber, (byte)command,
        payload, out int length);

    WBytes(payload[..length]);

    return result;
}
```

### **Nouvelle méthode complète**

```
protected override unsafe uint Dma(uint command)
{
    int capacity = checked(
        (int)(DmaBufferOutEnd - DmaBufferOut));

    Span<byte> payload =
        new Span<byte>(DmaBufferOut, capacity);

    byte result = handler(
        PlayerNumber,
        (byte)command,
        payload,
        out int length);

    if ((uint)length > (uint)capacity
        || (length & 3) != 0)
    {
        throw new MapleFrameException(
            "Invalid external peripheral response length.");
    }

    DmaBufferOut += length;
    *DmaCountOut += (uint)length;

    return result;
}
```

### **Optimisation**

| Opération           | Avant        | Après   |
| ------------------- | ------------ | ------- |
| Buffer temporaire   | 1 020 octets | 0 octet |
| Copie intermédiaire | 1            | 0       |
| Allocation managée  | 0            | 0       |

Le callback écrit directement dans le buffer de réponse, comme le fait déjà le périphérique externe stateful.

C'est une optimisation intéressante à mesurer.

## **9. Rfid.Reader.Writer.Dma.cs**

**Chemin :** `Hardware/RFID/Services/Rfid.Reader.Writer.Dma.cs`

### **Ancienne méthode**

```
public override uint RawDma(
    uint* input, uint inputLength, uint* output)
{
    uint length = base.RawDma(input, inputLength, output);

    byte* bytes = (byte*)output;

    if (bytes[0] == 0xfe)
    {
        byte sender = bytes[1];
        bytes[1] = bytes[2];
        bytes[2] = sender;
    }

    return length;
}
```

### **Nouveau fichier complet**

```
namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Hardware.RFID;

internal sealed unsafe partial class MapleRfidReaderWriterImpl
{
    public override uint RawDma(
        uint* input,
        uint inputLength,
        uint* output)
    {
        uint length = base.RawDma(
            input, inputLength, output);

        if (length < sizeof(uint))
            return length;

        uint header = output[0];

        if ((header & 0xff) == 0xfe)
        {
            output[0] =
                (header & 0xff0000ffu)
                | ((header & 0x0000ff00u) << 8)
                | ((header & 0x00ff0000u) >> 8);
        }

        return length;
    }
}
```

La permutation des octets est conservée, mais aucune lecture de réponse vide n'est désormais possible.

L'optimisation par masques binaires devra être comparée à l'ancienne permutation : elle n'est pas nécessairement plus rapide après compilation JIT.

## **10. Tests à effectuer**

Les tests doivent être permanents et conservés dans le dépôt.

| Test                                | Résultat attendu          |
| ----------------------------------- | ------------------------- |
| Structure `MapleMessage`            | 1 024 octets              |
| Remplissage maximal                 | 1 020 octets              |
| Écriture de 1 021 octets            | Rejet                     |
| Lecture hors limites                | Rejet                     |
| Index négatif                       | Rejet                     |
| Trame DMA tronquée                  | Rejet sécurisé            |
| Trame DMA supérieure à 1 024 octets | Rejet                     |
| Réponse externe négative            | Rejet                     |
| Réponse externe trop grande         | Rejet                     |
| Firmware MIE tronqué                | Rejet                     |
| Adresse firmware invalide           | Rejet                     |
| Commande JVS tronquée               | Rejet                     |
| Commande JVS répétée trop longue    | Rejet                     |
| Canal JVS invalide                  | Rejet                     |
| Réponse RFID vide                   | Aucune lecture            |
| Deux instances MIE                  | Firmwares indépendants    |
| Réponses MIE multiples              | Identiques à la référence |
| Requête VMU valide                  | Identique à la référence  |

## **11. État du chantier**

Architecture autonome de Holly conservée

Primitives Maple bornées

Copies intermédiaires réduites

Raccordements MIE et RFID fournis

Validation interne des commandes des cartes JVS

Correction des cinq échecs MapleOverrun

Optimisation du contrôleur DMA Holly

Isolation complète des états statiques

Compilation, tests et benchmarks

**Prochain chantier :&#x20;**`Jvs.Io.Board.Commands.cs`**.** J'ai constaté qu'il contient encore de nombreux accès non contrôlés aux données des commandes, aux joueurs, aux compteurs de pièces et aux buffers de réponse.

Les modifications fournies restent des propositions non compilées. Il faudra notamment vérifier la compatibilité des longueurs annoncées par les en-têtes Maple et les réponses MIE particulières avant de considérer la sécurisation comme validée.

Aucune modification du SH-4, aucun commit et aucun gain de performances inventé.