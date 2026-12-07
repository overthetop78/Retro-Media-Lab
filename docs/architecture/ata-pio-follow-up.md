J'ai revérifié `osd-support`, référence `4c648685`. La restructuration n'est pas encore présente sur GitHub. Je me base donc sur les méthodes actuellement disponibles, indépendamment de leur futur emplacement.

## **1. Corrections fonctionnelles**

### **1.1. Déconnexion du disque : anciens signaux mécaniques non réinitialisés**

**Fichier :** `AtaPio.Drive.Attachment.cs`

Dans `ObserveImageChange()`, les références sont remplacées avant l'arrêt de l'activité du disque précédent.

**Code actuel :**

```
Current.Image = image;
Current.Signals = image is null ? null : _driveSignals?.Invoke(_unit);
```

En cas de déconnexion pendant un transfert, `Finish()` ne peut donc plus arrêter l'activité du périphérique précédent, puisque `Current.Signals` vaut désormais `null`.

**Remplacer intégralement&#x20;**`ObserveImageChange()`**&#x20;par :**

```
private void ObserveImageChange()
{
    var drive = Current;
    var image = _disk(_unit);

    if (ReferenceEquals(drive.Image, image))
        return;

    var interrupted =
        _phase is not (AtaPhase.Idle or AtaPhase.Reset);

    var head = drive.Head;

    drive.Signals?.SetActivity(false, false);

    drive.Image = image;
    drive.Signals = image is null
        ? null
        : _driveSignals?.Invoke(_unit);

    ResetRegisters(drive);

    drive.Head = head;
    DefaultGeometry(drive);

    drive.Multiple = 0;
    drive.EightBit = false;
    drive.PreserveSettings = false;

    if (interrupted)
    {
        Finish(C.AbortError);
    }
    else
    {
        drive.Status = _phase == AtaPhase.Reset
            ? C.Busy
            : C.IdleStatus;

        UpdateInterrupt();
    }
}
```

La même correction doit être appliquée aux autres chemins qui remplacent `Current.Signals`, notamment `CheckAttachment()`, `ExecuteEvent()` et `BeginReset()` : arrêter l'activité précédente avant de perdre la référence.

### **1.2. Erreur de lecture multiple : poursuite après un secteur corrompu**

**Fichier :** `AtaPio.Transfer.Read.cs`

Dans `PrepareRead()`, une erreur d'intégrité positionne `_transferError`, mais la boucle continue à lire les secteurs suivants.

**Code actuel :**

```
if (!ReadBlock(
    block + loaded,
    Current.Buffer.AsSpan(
        loaded * C.SectorBytes,
        C.SectorBytes)))
{
    _transferError = C.Uncorrectable;
}

Current.Reads++;
```

Cela peut entraîner la lecture de secteurs supplémentaires après le secteur défectueux et rendre incohérents les registres d'adresse et le compteur de secteurs.

**Remplacer&#x20;**`PrepareRead()`**&#x20;par :**

```
private void PrepareRead()
{
    if (!TryAddress(out var block))
    {
        Finish(C.IdNotFound);
        return;
    }

    var drive = Current;
    var capacity = Capacity;

    var sectors = Math.Min(
        _remaining,
        _command == AtaCommand.ReadMultiple
            ? drive.Multiple
            : 1);

    var loaded = 0;
    _transferError = 0;

    try
    {
        while (loaded < sectors)
        {
            var address = block + loaded;

            if (address >= capacity)
            {
                _transferError = C.IdNotFound;
                break;
            }

            Position(address, writing: false);

            var valid = ReadBlock(
                address,
                drive.Buffer.AsSpan(
                    loaded * C.SectorBytes,
                    C.SectorBytes));

            loaded++;
            drive.Reads++;

            if (!valid)
            {
                _transferError = C.Uncorrectable;
                break;
            }
        }
    }
    catch (Exception error) when (
        error is IOException
        or UnauthorizedAccessException
        or ArgumentException)
    {
        _transferError = C.Uncorrectable;
    }

    if (loaded == 0)
    {
        Finish(_transferError);
        return;
    }

    SendBuffer(
        loaded * C.SectorBytes,
        dataOnly: false);
}
```

Cette modification évite également de recalculer la capacité du disque à chaque secteur.

### **1.3. Erreur d'avancement de l'adresse pendant une lecture multiple**

**Fichier :** `AtaPio.Transfer.cs`

**Code actuel :**

```
private void CompleteSector()
{
    _remaining--;
    Current.Count = (byte)_remaining;

    if (_remaining > 0 &&
        (_phase != AtaPhase.Sending ||
         _transferError == 0))
    {
        AdvanceAddress();
    }
}
```

Dès qu'une erreur est détectée dans un bloc multiple, `_transferError` empêche l'avancement de l'adresse pour **tous les secteurs**, même ceux qui ont été correctement lus avant l'erreur.

**Nouveau code :**

```
private void CompleteSector()
{
    _remaining--;
    Current.Count = (byte)_remaining;

    if (_remaining == 0)
        return;

    var lastCorruptedSector =
        _phase == AtaPhase.Sending &&
        _transferError == C.Uncorrectable &&
        _offset == _length;

    if (!lastCorruptedSector)
        AdvanceAddress();
}
```

Ce remplacement doit être utilisé conjointement avec la correction précédente. Il conserve le comportement attendu par le test de lecture d'un secteur corrompu.

Il reste toutefois à distinguer une erreur d'intégrité sur le dernier secteur chargé d'une exception d'entrée-sortie sur le secteur suivant. Pour cela, ajouter un état explicite :

```
private bool _lastLoadedSectorCorrupted;
```

Dans `PrepareRead()`, initialiser cet état à `false`, puis le positionner à `true` uniquement lorsque `ReadBlock()` retourne `false`.

La condition définitive devient :

```
var lastCorruptedSector =
    _phase == AtaPhase.Sending &&
    _lastLoadedSectorCorrupted &&
    _offset == _length;
```

Ne pas assimiler toutes les erreurs de lecture à un secteur corrompu effectivement transféré.

**Attention à la version ATA reproduite :** la norme ATA-2 autorise le transfert complet du bloc multiple contenant l'erreur, contrairement à une interprétation stricte de l'arrêt au premier secteur corrompu. Il faut donc valider les corrections 1.2 et 1.3 ensemble selon le profil matériel retenu, et ne pas les appliquer aveuglément.&#x20;

[image](https://www.google.com/s2/favicons?domain=https://arxv.wirehaze.ovh\&sz=32)

arxv.wirehaze.ovh+1



### **1.4. Réinitialisation incomplète des anciens périphériques**

**Fichier :** `AtaPio.Reset.cs`

Dans `BeginReset()`, remplacer :

```
drive.Image = _disk(unit);
drive.Signals = drive.Image is null
    ? null
    : _driveSignals?.Invoke(unit);

drive.Signals?.SetActivity(false, false);
```

Par :

```
drive.Signals?.SetActivity(false, false);

var image = _disk(unit);
var signals = image is null
    ? null
    : _driveSignals?.Invoke(unit);

if (!ReferenceEquals(drive.Signals, signals))
    signals?.SetActivity(false, false);

drive.Image = image;
drive.Signals = signals;
```

L'ancien périphérique doit être désactivé avant son remplacement, même pendant un reset.

## **2. Optimisations du chemin critique**

### **2.1. Supprimer les appels redondants à&#x20;**`_disk(_unit)`

**Fichier :** `AtaPio.Register.Command.cs`

Une lecture du registre de données peut actuellement appeler trois fois le délégué `_disk` :

```
ReadCommand()
├── ObserveImageChange()
│   └── _disk(_unit)
├── _disk(_unit)
└── ReadData()
    └── CheckAttachment()
        └── _disk(_unit)
```

Pour un secteur de 512 octets transféré en 16 bits, cela représente jusqu'à **768 appels**, alors que 256 suffisent pour conserver la vérification à chaque accès.

**Remplacer&#x20;**`ReadCommand()`**&#x20;par :**

```
public ushort ReadCommand(int register)
{
    ObserveImageChange();

    var drive = Current;

    if (drive.Image is null)
        return C.OpenBusWord;

    switch ((AtaRegister)(register & C.RegisterMask))
    {
        case AtaRegister.Data:
            return ReadData();

        case AtaRegister.ErrorFeatures:
            return drive.Error;

        case AtaRegister.SectorCount:
            return drive.Count;

        case AtaRegister.SectorNumber:
            return drive.Sector;

        case AtaRegister.CylinderLow:
            return drive.CylinderLow;

        case AtaRegister.CylinderHigh:
            return drive.CylinderHigh;

        case AtaRegister.DriveHead:
            return drive.Head;

        default:
            var status = drive.Status;
            drive.Interrupt = false;
            UpdateInterrupt();
            return status;
    }
}
```

Dans `ReadData()`, remplacer :

```
if (_phase != AtaPhase.Sending ||
    !Drq ||
    !CheckAttachment())
{
    return C.OpenBusWord;
}
```

Par :

```
if (_phase != AtaPhase.Sending || !Drq)
    return C.OpenBusWord;
```

Dans `WriteData()`, remplacer :

```
if (_phase != AtaPhase.Receiving ||
    !Drq ||
    !CheckAttachment())
{
    return;
}
```

Par :

```
if (_phase != AtaPhase.Receiving || !Drq)
    return;
```

Ces deux méthodes privées sont appelées depuis `ReadCommand()` et `WriteCommand()`, qui exécutent déjà `ObserveImageChange()`.

Appliquer également dans `ReadControl()` :

```
ObserveImageChange();

if (Current.Image is null)
    return C.OpenBusByte;
```

Et dans `StartCommand()` :

```
var image = Current.Image;
```

Ne pas supprimer les vérifications effectuées aux frontières des événements temporisés.

**Gain théorique :** réduction de 66,67 % des appels au délégué de récupération du disque dans le chemin normal de lecture PIO. Ce n'est pas un gain de performances mesuré.

### **2.2. Supprimer le modulo dans chaque lecture PIO**

**Fichier :** `AtaPio.Transfer.Read.cs`

La taille d'un secteur ATA étant toujours de 512 octets, elle est une puissance de deux.

**Nouveau code complet de&#x20;**`ReadData()`, intégrant l'optimisation précédente :

```
private ushort ReadData()
{
    if (_phase != AtaPhase.Sending || !Drq)
        return C.OpenBusWord;

    var drive = Current;
    var buffer = drive.Buffer;

    ushort value;

    if (drive.EightBit)
    {
        value = buffer[_offset];
        _offset++;
    }
    else
    {
        value = BinaryPrimitives.ReadUInt16LittleEndian(
            buffer.AsSpan(_offset, C.WordBytes));

        _offset += C.WordBytes;
    }

    if (!_dataOnly &&
        (_offset & (C.SectorBytes - 1)) == 0)
    {
        CompleteSector();
    }

    if (_offset == _length)
    {
        if (_dataOnly ||
            _remaining == 0 ||
            _transferError != 0)
        {
            Finish(_transferError, interrupt: false);
        }
        else
        {
            Schedule(AtaPhase.Reading);
        }
    }

    return value;
}
```

Le JIT peut déjà optimiser le modulo en Release. Il faut donc mesurer l'intérêt réel, particulièrement en Debug.

### **2.3. Simplifier l'écriture PIO**

**Fichier :** `AtaPio.Transfer.Write.cs`

Remplacer `WriteData()` par :

```
private void WriteData(ushort value)
{
    if (_phase != AtaPhase.Receiving || !Drq)
        return;

    var drive = Current;
    var buffer = drive.Buffer;

    if (drive.EightBit)
    {
        buffer[_offset++] = (byte)value;
    }
    else
    {
        BinaryPrimitives.WriteUInt16LittleEndian(
            buffer.AsSpan(_offset, C.WordBytes),
            value);

        _offset += C.WordBytes;
    }

    if (_offset != _length)
        return;

    if (_dataOnly)
    {
        Finish();
        return;
    }

    _committed = 0;

    Schedule(AtaPhase.Committing, writing: true);
}
```

Aucune modification de la temporisation ni du comportement du buffer.

### **2.4. Optimiser les lectures lorsque les secteurs font 512 octets**

**Fichier :** `AtaPio.Transfer.Sector.Read.cs`

Le code actuel utilise une boucle générique, avec division et modulo, même lorsque la taille des secteurs de l'image correspond exactement à celle d'ATA.

Ajouter un chemin direct pour les images utilisant des secteurs de 512 octets, tout en conservant la compatibilité avec les autres tailles.

**Remplacement complet :**

```
private bool ReadBlock(
    long block,
    Span<byte> destination)
{
    var image = Current.Image!;
    var sectorSize = image.SectorSize;

    if (sectorSize == C.SectorBytes &&
        destination.Length == C.SectorBytes)
    {
        var sector = image.ReadSectorAsync(block)
            .GetAwaiter().GetResult();

        var data = sector.Data.Span;

        if (data.Length != sectorSize)
            throw new InvalidDataException();

        data.CopyTo(destination);

        return sector.IntegrityValid != false;
    }

    var address = block * C.SectorBytes;
    var valid = true;

    while (!destination.IsEmpty)
    {
        var index = Math.DivRem(
            address,
            sectorSize,
            out var remainder);

        var sector = image.ReadSectorAsync(index)
            .GetAwaiter().GetResult();

        var data = sector.Data.Span;

        if (data.Length != sectorSize)
            throw new InvalidDataException();

        valid &= sector.IntegrityValid != false;

        var offset = (int)remainder;

        var length = Math.Min(
            destination.Length,
            sectorSize - offset);

        data.Slice(offset, length)
            .CopyTo(destination);

        destination = destination[length..];
        address += length;
    }

    return valid;
}
```

### **2.5. Supprimer les allocations lors des écritures sectorielles partielles**

**Fichier :** `AtaPio.Transfer.Sector.Write.cs`

Le code actuel effectue :

```
var original = sector.Data.ToArray();

source[..length].CopyTo(
    original.AsSpan(offset));

image.WriteSector(index, original);
```

Cela alloue un tableau lors de chaque écriture partielle d'un secteur physique.

**Remplacement complet de&#x20;**`WriteBlock()`**&#x20;:**

```
private void WriteBlock(
    long block,
    ReadOnlySpan<byte> source)
{
    var image = Current.Image!;
    var sectorSize = image.SectorSize;

    if (sectorSize == C.SectorBytes &&
        source.Length == C.SectorBytes)
    {
        image.WriteSector(block, source);
        return;
    }

    var address = block * C.SectorBytes;

    while (!source.IsEmpty)
    {
        var index = Math.DivRem(
            address,
            sectorSize,
            out var remainder);

        var offset = (int)remainder;

        var length = Math.Min(
            source.Length,
            sectorSize - offset);

        if (offset == 0 && length == sectorSize)
        {
            image.WriteSector(
                index,
                source[..length]);
        }
        else
        {
            WritePartialSector(
                image,
                index,
                sectorSize,
                offset,
                source[..length]);
        }

        source = source[length..];
        address += length;
    }
}
```

Ajouter dans le même fichier :

```
private static void WritePartialSector(
    IDiskSectors image,
    long index,
    int sectorSize,
    int offset,
    ReadOnlySpan<byte> source)
{
    var sector = image.ReadSectorAsync(index)
        .GetAwaiter().GetResult();

    if (sector.Data.Length != sectorSize)
        throw new InvalidDataException();

    var rented = ArrayPool<byte>.Shared.Rent(sectorSize);

    try
    {
        var buffer = rented.AsSpan(0, sectorSize);

        sector.Data.Span.CopyTo(buffer);
        source.CopyTo(buffer[offset..]);

        image.WriteSector(index, buffer);
    }
    finally
    {
        ArrayPool<byte>.Shared.Return(rented);
    }
}
```

Ajouter :

```
using System.Buffers;
using RetroMediaLab.Chips.Controllers.Common.Interfaces;
```

Le chemin normal en secteurs de 512 octets ne réalise aucune allocation supplémentaire. Le chemin partiel réutilise des buffers mutualisés.

Cette optimisation suppose que `WriteSector()` consomme ou copie les données avant son retour, conformément à son contrat synchrone.

### **2.6. Éviter les accès sectoriels asynchrones artificiels**

Le contrat actuel `IDiskSectors` expose :

```
ValueTask<IDiskSector> ReadSectorAsync(
    long index,
    CancellationToken cancellationToken = default);
```

Or ATA PIO fonctionne de manière synchrone sur l'horloge émulée.

Dans l'immédiat, ajouter cette méthode privée dans `AtaPio.Transfer.Sector.Read.cs` :

```
private static IDiskSector ReadSector(
    IDiskSectors image,
    long index)
{
    var read = image.ReadSectorAsync(index);

    return read.IsCompletedSuccessfully
        ? read.Result
        : read.AsTask().GetAwaiter().GetResult();
}
```

Puis remplacer les appels :

```
image.ReadSectorAsync(index)
    .GetAwaiter().GetResult();
```

Par :

```
ReadSector(image, index);
```

Cela permet également de traiter correctement un `ValueTask` qui n'est pas encore terminé.

Ne pas modifier globalement `IDiskSectors` pour cette seule optimisation : cela affecterait les autres contrôleurs.

## **3. Correction du diagnostic après vérification documentaire**

J'ai retrouvé le manuel exact utilisé comme référence dans le code : **Seagate 36111-001 Rev. C**, sections 5.4.9 et 5.4.10.

Il confirme que `READ MULTIPLE` doit terminer le transfert du bloc contenant un secteur corrompu avant d'arrêter la commande.&#x20;

[image](https://www.google.com/s2/favicons?domain=https://1-2-8.net\&sz=32)

1-2-8.net+1



**Par conséquent, ne pas appliquer les corrections 1.2 et 1.3 proposées plus haut.** Conserver le transfert complet du bloc en erreur. La valeur des registres après un tel transfert n'est pas spécifiée par ce manuel.

Seule la mise en cache locale de `Capacity` reste pertinente dans `PrepareRead()` :

```
var capacity = Capacity;
```

Puis :

```
if (block + loaded >= capacity)
```

## **4. Bilan des modifications**

| Modification                              | Nature               | Résultat attendu                         |
| ----------------------------------------- | -------------------- | ---------------------------------------- |
| Arrêt des anciens signaux mécaniques      | Correction           | Activité correctement réinitialisée      |
| Suppression des appels `_disk` redondants | Optimisation         | Jusqu'à 66,67 % d'appels en moins        |
| Lecture PIO simplifiée                    | Optimisation         | Réduction du coût par mot                |
| Écriture PIO simplifiée                   | Optimisation         | Réduction du coût par mot                |
| Chemin direct 512 octets                  | Optimisation         | Suppression des divisions sectorielles   |
| `Math.DivRem`                             | Optimisation         | Mutualisation division et reste          |
| `ArrayPool`                               | Optimisation         | Réduction des allocations temporaires    |
| Gestion de `ValueTask`                    | Correction technique | Gestion des opérations non terminées     |
| Capacité locale                           | Optimisation         | Suppression des recalculs dans la boucle |

Les gains restent à mesurer en Debug et Release. Aucun benchmark ni test de compilation n'a été exécuté ici, et aucune modification du dépôt n'a été effectuée.