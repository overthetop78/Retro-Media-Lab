# Intel 8271 — documents fournis par l’utilisateur

---

Copie intégrale des cinq lots, dans leur ordre d’envoi. Les propositions restent soumises aux vérifications demandées.

---

# **Intel 8271 — Audit des corrections et fonctionnalités**

Commit examiné : [`4b746c1` — Réorganiser le contrôleur Intel 8271 par responsabilité](https://github.com/overthetop78/Retro-Media-Lab/commit/4b746c1e4d0c81d61546529a16b5e2ad06e4abc8?utm_source=chatgpt.com), du 9 décembre 2026.

## **1. Réorganisation**

Les 63 fichiers sont bien présents. La nouvelle arborescence est cohérente avec celles du HD63463 et du SH7095.

Les fonctions CRC et d'encodage FM sont désormais isolées, les constantes réparties et les responsabilités correctement identifiées dans les noms des fichiers.

Les résultats de Codex représentent **321 tests réussis par configuration**, sans régression de performances reproductible.

**Découpage architectural validé.** Il n'est pas nécessaire de recommencer cette réorganisation.

## **2. Correction : restauration d'états invalides**

**Défaut confirmé.**

Fichier : [`Services/State/Intel8271.State.Restore.cs`](https://github.com/overthetop78/Retro-Media-Lab/blob/4b746c1e4d0c81d61546529a16b5e2ad06e4abc8/src/RetroMediaLab.Chips/Controllers/Intel/FDC/8271/Services/State/Intel8271.State.Restore.cs?utm_source=chatgpt.com)

`RestoreState()` vérifie les versions, les énumérations et les dimensions des tableaux, mais ne valide pas suffisamment les valeurs numériques restaurées.

Il est notamment possible de restaurer :

- Un numéro de lecteur supérieur à 1.
- Un compteur de paramètres hors limites.
- Une vitesse mécanique négative.
- Une position négative dans un tampon.
- Un compteur de bits FM invalide.
- Une horloge négative.

Cela peut provoquer des exceptions ultérieures ou bloquer le séquenceur.

### **Code à ajouter**

Créer `Services/State/Intel8271.State.Validation.cs` :

```
using C = RetroMediaLab.Chips.Controllers.Intel.FDC
    .Chip8271.Constants.Intel8271Constants;
using RetroMediaLab.Chips.Controllers.Intel.FDC
    .Chip8271.Contracts;

namespace RetroMediaLab.Chips.Controllers.Intel.FDC
    .Chip8271.Services;

public sealed partial class Intel8271
{
    private void ValidateStateValues(Intel8271State state)
    {
        if ((uint)state.Drive >= C.DriveCount ||
            (uint)state.ParameterCount > C.ParameterCapacity ||
            state.RequiredParameters < -1 ||
            state.RequiredParameters > C.ParameterCapacity ||
            state.InputClockCount < 0 ||
            state.MechanicalSpeedPercent < 0 ||
            state.Offset < 0 ||
            state.SerialPayloadOffset < 0 ||
            state.SerialFieldOffset < 0 ||
            state.WriteFieldOffset < 0 ||
            (uint)state.WriteHalfBit > C.FmBitsPerWord ||
            state.WriteHalfDelay < 0 ||
            state.WriteFraction < 0 ||
            state.SerialFraction < 0 ||
            state.ReadPulseGap < 0 ||
            state.RegisterClockFraction < 0 ||
            state.StepTicks < 0 ||
            state.SettleTicks < 0 ||
            state.LoadTicks < 0 ||
            state.WritePulseAge < -1 ||
            state.DataRequest != state.AwaitingData)
        {
            throw new ArgumentException(
                "Invalid Intel 8271 state.",
                nameof(state));
        }

        foreach (var track in state.PhysicalTracks)
        {
            if ((uint)track > byte.MaxValue)
            {
                throw new ArgumentException(
                    "Invalid physical track.",
                    nameof(state));
            }
        }
    }
}
```

Dans `RestoreState()`, ajouter l'appel **après les validations existantes, mais avant la première modification de l'état** :

```
ValidateStateValues(state);

BusData = state.BusData;
```

Il faudra vérifier ces invariants sur les captures de toutes les phases, notamment en cours d'interruption et de transfert.

**Aucun coût supplémentaire pendant l'émulation normale.** La validation intervient uniquement lors de la restauration.

## **3. Correction et optimisation : débordement des calculs temporels**

Fichiers concernés : `Intel8271.Seek.cs`, `Intel8271.Seek.Step.cs` et `Intel8271.Seek.Completion.cs`.

Le code calcule certains délais de cette manière :

```
checked(_clock * C.StepPulseMicroseconds
    / C.MicrosecondsPerSecond)
```

La multiplication est effectuée en `int` avant la division. Une fréquence d'entrée suffisamment élevée peut donc provoquer un débordement alors que le résultat final serait représentable.

De plus, les durées sont recalculées inutilement.

### **Nouveau code**

Dans `Services/Timing/Intel8271.Timing.cs`, ajouter :

```
private readonly int _directionSetupTicks;
private readonly int _stepPulseTicks;
private readonly long _serialBitPeriod;

private static int MicrosecondsToTicks(
    int clock, int microseconds)
{
    return checked((int)(
        (long)clock * microseconds /
        C.MicrosecondsPerSecond));
}
```

Dans le constructeur `Intel8271`, avant `Reset()` :

```
_directionSetupTicks = MicrosecondsToTicks(
    _clock, C.DirectionSetupMicroseconds);

_stepPulseTicks = MicrosecondsToTicks(
    _clock, C.StepPulseMicroseconds);

_serialBitPeriod =
    (long)_clock * C.ChipCyclesPerBit;
```

Remplacer ensuite les calculs concernés par :

```
MechanicalDelay(_directionSetupTicks)
```

```
MechanicalDelay(_stepPulseTicks)
```

Et toutes les occurrences de :

```
(long)_clock * C.ChipCyclesPerBit
```

hors initialisation, par :

```
_serialBitPeriod
```

Cela supprime les multiplications et divisions répétées sans changer les règles temporelles existantes.

## **4. Optimisation du CRC**

Fichier : `Functions/ErrorCode/Intel8271.ErrorCode.Crc.Functions.cs`

Le CRC est toujours calculé avec huit itérations et huit tests par octet.

### **Code actuel**

```
private static int CrcByte(int crc, byte value)
{
    crc ^= value << C.BitsPerByte;

    for (var bit = 0; bit < C.BitsPerByte; bit++)
        crc = ((crc << 1) ^
            ((crc & 0x8000) != 0
                ? C.CrcPolynomial : 0))
            & C.CrcInitial;

    return crc;
}
```

### **Remplacement complet du fichier**

```
using System.Runtime.CompilerServices;
using C = RetroMediaLab.Chips.Controllers.Intel.FDC
    .Chip8271.Constants.Intel8271Constants;

namespace RetroMediaLab.Chips.Controllers.Intel.FDC
    .Chip8271.Services;

public sealed partial class Intel8271
{
    private static readonly ushort[] CrcTable =
        CreateCrcTable();

    private static ushort[] CreateCrcTable()
    {
        var table = new ushort[256];

        for (int i = 0; i < table.Length; i++)
        {
            int crc = i << 8;

            for (int bit = 0; bit < 8; bit++)
            {
                crc = ((crc << 1) ^
                    ((crc & 0x8000) != 0
                        ? C.CrcPolynomial : 0))
                    & C.CrcInitial;
            }

            table[i] = (ushort)crc;
        }

        return table;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static int CrcByte(int crc, byte value)
    {
        return ((crc << 8) & C.CrcInitial)
            ^ CrcTable[((crc >> 8) ^ value) & 0xff];
    }
}
```

| Caractéristique                 | Avant | Après      |
| ------------------------------- | ----- | ---------- |
| Itérations par octet            | 8     | 0          |
| Branches conditionnelles du CRC | 8     | 0          |
| Taille de la table partagée     | 0     | 512 octets |
| Allocation par transfert        | 0     | 0          |

Tester exhaustivement les **16 777 216 combinaisons CRC/octet** contre l'ancienne implémentation.

## **5. Fonctionnalités matérielles**

La comparaison préliminaire avec la documentation Intel confirme la présence des principales commandes documentées.&#x20;

[image](https://www.google.com/s2/favicons?domain=https://www.bitsavers.org\&sz=32)

bitsavers.org+2



| Fonction                     | Présence dans le code |
| ---------------------------- | --------------------- |
| Read Data                    | Oui                   |
| Read Deleted Data            | Oui                   |
| Write Data                   | Oui                   |
| Write Deleted Data           | Oui                   |
| Verify                       | Oui                   |
| Read ID                      | Oui                   |
| Format Track                 | Oui                   |
| Scan Data                    | Oui                   |
| Scan Deleted Data            | Oui                   |
| Seek                         | Oui                   |
| Recalibrate                  | Via Seek              |
| Read Drive Status            | Oui                   |
| Specify                      | Oui                   |
| Read/Write Special Registers | Oui                   |
| Load Bad Tracks              | Via Specify           |
| DMA et non-DMA               | Oui                   |
| Séparateur numérique FM      | Oui                   |
| Gestion CRC                  | Oui                   |
| Reset                        | Oui                   |
| Sauvegarde/restauration      | Oui                   |

Je n'identifie pas pour l'instant de commande majeure entièrement absente. En revanche, la présence d'une commande ne garantit pas que son implémentation soit complète.

Les séquences d'interruption, la réentrance des callbacks, les acquittements DMA et le comportement Scan restent à examiner plus précisément.

## **6. Validation du premier lot**

Faire les trois modifications proposées, puis mesurer :

| Scénario       | Debug | Release |
| -------------- | ----- | ------- |
| CRC par octet  | ns/op | ns/op   |
| Lecture série  | ns/op | ns/op   |
| Écriture série | ns/op | ns/op   |
| Positionnement | ns/op | ns/op   |
| Échéances      | ns/op | ns/op   |
| Repos          | ns/op | ns/op   |

Puis mesurer une machine Acorn utilisant réellement le 8271, pendant des accès disque actifs, en Debug et Release, interpréteur et dynarec si disponibles.

**Ce premier lot n'est pas la clôture de l'audit.** Les corrections proposées proviennent de l'analyse statique du commit ; je n'ai pas compilé ni exécuté le nouveau code. La vérification exhaustive des comportements matériels reste inachevée.

---

# **Intel 8271 — Deuxième lot de corrections**

Je poursuis sur le commit `4b746c1`, en considérant que les modifications du premier lot seront intégrées.

## **7. Correction : écriture pendant RESET**

**Défaut confirmé.**

Fichier : `Services/Registers/Intel8271.Register.Write.cs`

Le contrôle actuel :

```
if (_resetAsserted && (register & C.RegisterMask) != 2)
    return;
```

est effectué avant le décodage complet de l'adresse. Une adresse comme `6` peut donc être interprétée comme RESET lors de la validation, puis comme registre de données lors de l'écriture.

### **Remplacer intégralement&#x20;**`WriteRegister()`

```
private void WriteRegister(int register, byte value)
{
    register = (register & 4) != 0
        ? 4
        : register & C.RegisterMask;

    if (_resetAsserted && register != 2)
        return;

    switch (register)
    {
        case 0:
            Command(value);
            break;

        case 1:
            if ((_status & C.Busy) == 0 ||
                _parameterCount >= _requiredParameters)
                return;

            _parameters[_parameterCount++] = value;

            if (_parameterCount == _requiredParameters)
                BeginCommand();

            break;

        case 2:
            SetReset((value & 1) != 0);
            break;

        case 4:
            _data = value;

            if (_awaitingData)
            {
                CaptureSerialWrite(value);

                if (_phase == Phase.Scan)
                    CompareScanByte(value);

                AcknowledgeData();
            }

            break;
    }
}
```

Le décodage n'est désormais effectué qu'une seule fois. La vérification RESET et l'écriture utilisent la même adresse.

**Tests :** toutes les adresses de 0 à 7 pendant RESET, avec et sans DMA.

## **8. Correction : poursuite du séquenceur après une erreur Late DMA**

**Défaut confirmé.**

Fichier : `Services/Serial/Read/Intel8271.Serial.Read.Byte.cs`

`SerialRequest()` peut appeler `Complete(C.LateDma)`, ce qui arrête le contrôleur. Pourtant, dans la phase `Data`, le code appelant continue de modifier `_serialPayloadOffset` et peut réactiver la phase `DataCrc`.

Cela peut laisser le contrôleur dans un état incohérent après une erreur.

### **Remplacer&#x20;**`SerialRequest()`

Dans `Services/Dma/Intel8271.Dma.Request.cs` :

```
private bool SerialRequest(byte value)
{
    if (_awaitingData)
    {
        Complete(C.LateDma);
        return false;
    }

    _data = value;
    _awaitingData = true;
    _dataRequest = true;
    _serialRequestTicks = _transferDeadlineTicks;

    SetStatus((byte)(
        C.Busy |
        ((_mode & C.NonDmaMode) != 0
            ? C.Interrupt | C.NonDma
            : 0)));

    return _serialPhase != SerialPhase.Inactive;
}
```

Ajouter l'alias `SerialPhase` correspondant au namespace des énumérations.

### **Remplacer le bloc&#x20;**`SerialPhase.Data`**&#x20;de&#x20;**`SerialByte()`

```
case SerialPhase.Data:
{
    if (!_serialSkipData && _phase != Phase.Verify)
    {
        if (_phase == Phase.Scan)
        {
            _offset = _serialPayloadOffset;
            _buffer[_offset] = value;

            if (!SerialRequest(value))
                return;
        }
        else if (_phase != Phase.ScanTail)
        {
            if (!SerialRequest(value))
                return;
        }
    }

    if (++_serialPayloadOffset == _sectorSize)
    {
        _serialPhase = SerialPhase.DataCrc;
        _serialFieldOffset = 0;
    }

    return;
}
```

Dans la phase `Header`, remplacer également :

```
if (_command == C.ReadId)
    SerialRequest(value);
```

par :

```
if (_command == C.ReadId && !SerialRequest(value))
    return;
```

### **Adapter l'écriture série**

Dans `Intel8271.Serial.Write.Sector.cs` :

```
private bool RequestSerialWrite()
    => SerialRequest(0);
```

Dans `Intel8271.Serial.Write.Word.cs`, remplacer les phases concernées par :

```
case WritePhase.IdMark:
{
    _writeCrc = CrcByte(
        C.CrcInitial, C.IdAddressMark);

    _writeFieldOffset = 0;
    _writePhase = WritePhase.Header;

    if (!RequestSerialWrite())
        return false;

    return QueueWriteWord(
        C.IdAddressMark, C.AddressMarkClocks);
}

case WritePhase.Header:
{
    if (!ConsumeSerialWrite(out var header))
        return false;

    if (++_writeFieldOffset == C.FormatIdSize)
        _writePhase = WritePhase.HeaderCrcHigh;
    else if (!RequestSerialWrite())
        return false;

    return QueueCrcData(header);
}

case WritePhase.DataMark:
{
    var mark = _command is
        C.WriteDeletedSingle or C.WriteDeletedMultiple
            ? C.DeletedDataMark
            : C.NormalDataMark;

    _writeCrc = CrcByte(C.CrcInitial, mark);
    _writeFieldOffset = 0;
    _writePhase = WritePhase.Payload;

    if (_command != C.Format &&
        !RequestSerialWrite())
        return false;

    return QueueWriteWord(mark, C.AddressMarkClocks);
}

case WritePhase.Payload:
{
    var data = C.FormatFill;

    if (_command != C.Format &&
        !ConsumeSerialWrite(out data))
        return false;

    if (++_writeFieldOffset == _sectorSize)
        _writePhase = WritePhase.DataCrcHigh;
    else if (_command != C.Format &&
             !RequestSerialWrite())
        return false;

    return QueueCrcData(data);
}
```

Tester notamment l'absence de réactivation du séquenceur après Late DMA, y compris sur le dernier octet d'un secteur.

## **9. Optimisation : encodage FM**

Fichier : `Functions/Encoding/Intel8271.Encoding.FM.Functions.cs`

L'encodage FM peut être réalisé avec une table de 256 valeurs entrelaçant les bits, plutôt que de parcourir individuellement les huit bits de chaque octet.

### **Remplacement de&#x20;**`EncodeFmWord()`**&#x20;et ajout de sa table**

```
private static readonly ushort[] FmInterleaveTable =
    CreateFmInterleaveTable();

private static ushort[] CreateFmInterleaveTable()
{
    var table = new ushort[256];

    for (int i = 0; i < table.Length; i++)
    {
        uint value = (uint)i;

        value = (value | (value << 4)) & 0x0F0F;
        value = (value | (value << 2)) & 0x3333;
        value = (value | (value << 1)) & 0x5555;

        table[i] = (ushort)value;
    }

    return table;
}

[System.Runtime.CompilerServices.MethodImpl(
    System.Runtime.CompilerServices.MethodImplOptions
        .AggressiveInlining)]
private static ushort EncodeFmWord(
    byte value, byte clocks)
{
    return (ushort)(
        FmInterleaveTable[value] |
        (FmInterleaveTable[clocks] << 1));
}
```

| Caractéristique          | Après      |
| ------------------------ | ---------- |
| Boucles par octet encodé | 0          |
| Lectures de table        | 2          |
| Mémoire partagée         | 512 octets |
| Allocation par transfert | 0          |

Vérifier exhaustivement les **65 536 combinaisons données/horloge**, avec identité stricte des mots FM produits par l'ancien encodeur.

## **10. Optimisation : calcul du code de taille**

Fichier : `Services/Formatting/Intel8271.Format.cs`

### **Code actuel**

```
private static byte SizeCode(int length)
{
    byte size = 0;

    while ((C.MinimumSectorSize << size) < length &&
           size < 7)
        size++;

    return size;
}
```

### **Nouveau code**

```
[System.Runtime.CompilerServices.MethodImpl(
    System.Runtime.CompilerServices.MethodImplOptions
        .AggressiveInlining)]
private static byte SizeCode(int length)
{
    if (length <= C.MinimumSectorSize)
        return 0;

    int size = System.Numerics.BitOperations.Log2(
        (uint)(length - 1)) - 6;

    return (byte)Math.Min(size, 7);
}
```

La boucle est remplacée par un calcul direct, en conservant l'arrondi supérieur de l'ancienne fonction.

## **11. Autres défauts à traiter dans le lot suivant**

J'ai également identifié plusieurs zones nécessitant un examen plus approfondi avant de fournir leur remplacement.

| Priorité | Sujet              | Problème potentiel                                                                  |
| -------- | ------------------ | ----------------------------------------------------------------------------------- |
| Haute    | Réentrance         | Les callbacks peuvent intervenir au milieu d'une transition d'état.                 |
| Haute    | `Complete()`       | L'interruption est publiée avant la finalisation complète de l'état.                |
| Haute    | `SetReset()`       | Le RESET est déclaré actif après les notifications de réinitialisation.             |
| Haute    | `SetDriveOutput()` | Notification des sorties avant actualisation du lecteur actif.                      |
| Moyenne  | Scan               | Allocation d'un tableau entier alors que la comparaison s'effectue octet par octet. |
| Moyenne  | DMA                | Vérification du sens et de la validité des acquittements.                           |
| Moyenne  | Échéances          | Recalculs et divisions répétés dans les chemins fréquents.                          |
| Moyenne  | Formatage          | Vérification des dépassements de capacité physique d'une piste.                     |

## **12. Validation des deux premiers lots**

Mesurer individuellement en Debug et Release :

- CRC, encodage FM et code de taille.
- Lecture, écriture, formatage et Scan.
- Bus, DMA et non-DMA.
- Positionnement et échéances.
- FPS des machines concernées en interpréteur et dynarec, lorsque disponibles.

**Aucun gain chiffré n'est encore revendiqué.** Le code proposé n'a pas été compilé ici. Les corrections de réentrance et les fonctionnalités éventuellement manquantes ne sont pas encore considérées comme terminées.

---

# **Intel 8271 — Troisième lot de corrections**

Ce lot concerne principalement la cohérence des transitions d'état, les callbacks et la réduction des allocations.

## **13. Correction : publication prématurée de l'interruption de fin**

Fichier : `Services/Commands/Intel8271.Command.Result.cs`

### **Code actuel**

```
private void Complete(byte result, bool interrupt = true)
{
    StopSerialRead();

    PublishDriveControl((byte)(_driveOutput &
        ~(C.OutputWriteEnable | C.OutputStep)));

    _result = result;

    SetStatus((byte)(C.ResultFull |
        (interrupt ? C.Interrupt : 0)));

    SetPhase(Phase.Idle);

    _awaitingData = _dataRequest = false;
    _buffer = [];
    _delay = 0;

    _unloadCount = _special[C.LoadUnload] >> 4;

    if (_unloadCount == 0 && Motor)
        UnloadHead();
}
```

`SetStatus()` déclenche immédiatement `NmiChanged`. Le callback peut donc observer un contrôleur encore actif, une demande DMA toujours présente et un séquenceur qui n'a pas terminé sa transition.

Une nouvelle commande lancée depuis ce callback risque également d'être écrasée par la suite de `Complete()`.

La correction doit rendre l'état interne cohérent avant de notifier la carte.

### **Solution**

Il faut différer les notifications pendant les transitions critiques, mais **ne jamais regrouper les impulsions série FM**, car chaque front est significatif.

Créer `Services/Control/Intel8271.Control.Notification.cs` :

```
private int _notificationDepth;
private bool _notificationFlushing;

private bool _pendingDriveNotification;
private bool _pendingInterruptNotification;
private bool _pendingWriteDataNotification;

private void BeginTransition()
{
    _notificationDepth++;
}

private void EndTransition()
{
    if (--_notificationDepth == 0)
        FlushNotifications();
}

private void NotifyDriveChanged()
{
    if (_notificationDepth != 0 ||
        _notificationFlushing)
    {
        _pendingDriveNotification = true;
        return;
    }

    DriveSignalsChanged?.Invoke();
}

private void NotifyInterruptChanged()
{
    if (_notificationDepth != 0 ||
        _notificationFlushing)
    {
        _pendingInterruptNotification = true;
        return;
    }

    NmiChanged?.Invoke(Nmi);
}

private void NotifyWriteDataChanged()
{
    if (_notificationDepth != 0 ||
        _notificationFlushing)
    {
        _pendingWriteDataNotification = true;
        return;
    }

    WriteDataChanged?.Invoke(_writeData);
}

private void FlushNotifications()
{
    if (_notificationFlushing)
        return;

    _notificationFlushing = true;

    try
    {
        while (_pendingWriteDataNotification ||
               _pendingDriveNotification ||
               _pendingInterruptNotification)
        {
            if (_pendingWriteDataNotification)
            {
                _pendingWriteDataNotification = false;
                WriteDataChanged?.Invoke(_writeData);
            }

            if (_pendingDriveNotification)
            {
                _pendingDriveNotification = false;
                DriveSignalsChanged?.Invoke();
            }

            if (_pendingInterruptNotification)
            {
                _pendingInterruptNotification = false;
                NmiChanged?.Invoke(Nmi);
            }
        }
    }
    finally
    {
        _notificationFlushing = false;
    }
}
```

Ces transitions doivent rester limitées aux changements d'état qui ne produisent pas plusieurs fronts physiques successifs.

### **Modifier les méthodes de notification**

Dans `Intel8271.Interrupt.cs` :

```
private void SetStatus(byte value)
{
    bool changed =
        ((_status ^ value) & C.Interrupt) != 0;

    _status = value;

    if (changed)
        NotifyInterruptChanged();
}
```

Dans `Intel8271.Control.cs` :

```
private void SetPhase(Phase value)
{
    if (_phase == value)
        return;

    _phase = value;
    NotifyDriveChanged();
}
```

Dans `Intel8271.Drive.Selection.cs` :

```
private void SetActiveDrive(int value)
{
    if (_drive == value)
        return;

    _drive = value;
    NotifyDriveChanged();
}
```

Dans `Intel8271.Drive.Output.cs` :

```
private void PublishDriveControl(byte value)
{
    if (_driveOutput == value)
        return;

    _driveOutput = value;
    NotifyDriveChanged();
}
```

Dans `Intel8271.Serial.Write.cs` :

```
private void SetWriteData(bool value)
{
    if (_writeData == value)
        return;

    _writeData = value;
    NotifyWriteDataChanged();
}
```

### **Remplacement complet de&#x20;**`Complete()`

```
private void Complete(
    byte result, bool interrupt = true)
{
    BeginTransition();

    try
    {
        StopSerialRead();

        PublishDriveControl((byte)(
            _driveOutput &
            ~(C.OutputWriteEnable | C.OutputStep)));

        _result = result;

        _awaitingData = false;
        _dataRequest = false;

        _buffer = [];
        _delay = 0;

        SetPhase(Phase.Idle);

        _unloadCount =
            _special[C.LoadUnload] >> 4;

        if (_unloadCount == 0 && Motor)
            UnloadHead();

        SetStatus((byte)(
            C.ResultFull |
            (interrupt ? C.Interrupt : 0)));
    }
    finally
    {
        EndTransition();
    }

    PublishClockEvent();
}
```

**Attention :** cette solution protège la cohérence des notifications de fin de commande. Elle ne constitue pas encore une protection universelle contre toute réentrance dans le séquenceur. Les callbacks déclenchant RESET ou une nouvelle commande doivent faire l'objet de tests dédiés.

## **14. Correction : RESET incohérent**

Fichier : `Services/Control/Intel8271.Control.Reset.cs`

Actuellement, `SetReset(true)` appelle `Reset()` alors que `_resetAsserted` reste faux pendant les notifications.

De plus, `_unloadCount` n'est pas réinitialisé.

### **Remplacer intégralement le contenu de la classe partielle**

```
private bool _resetAsserted;

public bool ResetAsserted => _resetAsserted;

public void Reset()
{
    ResetCore(false);
}

public void SetReset(bool asserted)
{
    if (_resetAsserted == asserted)
        return;

    if (asserted)
    {
        ResetCore(true);
    }
    else
    {
        _resetAsserted = false;
        PublishClockEvent();
    }
}

private void ResetCore(bool asserted)
{
    BeginTransition();

    try
    {
        _resetAsserted = asserted;

        ResetSerialRead();

        _result = 0;
        _data = 0;
        _command = 0;

        _awaitingData = false;
        _dataRequest = false;

        ResetBus();

        _mode = C.ModeFixed;

        Array.Clear(_special);

        _special[C.Mode] = _mode;
        _special[C.StepRate] = C.DefaultStepRate;
        _special[C.SettleTime] = C.DefaultSettleTime;
        _special[C.LoadUnload] = C.DefaultLoadUnload;

        _special[C.BadTrack00] = byte.MaxValue;
        _special[C.BadTrack01] = byte.MaxValue;
        _special[C.BadTrack10] = byte.MaxValue;
        _special[C.BadTrack11] = byte.MaxValue;

        _parameterCount = 0;
        _requiredParameters = 0;
        _sector = 0;
        _remaining = 0;
        _sectorSize = 0;
        _offset = 0;
        _delay = 0;
        _unloadCount = 0;

        _seekRemaining = 0;
        _seekTarget = 0;
        _seekDirection = 0;
        _seekRetryCount = 0;
        _recalibrating = false;
        _didStep = false;

        _deletedResult = 0;
        _scanResult = 0;
        _scanFieldOffset = 0;
        _scanMatches = false;
        _scanEqual = false;

        Array.Clear(_notReadyLatched);
        Array.Clear(_tracks);
        Array.Clear(_parameters);

        _buffer = [];

        UpdateTiming();

        SetActiveDrive(0);
        SetPhase(Phase.Idle);
        PublishDriveControl(0);
        SetStatus(0);
    }
    finally
    {
        EndTransition();
    }

    PublishClockEvent();
}
```

La position physique des lecteurs, les entrées externes et l'horloge absolue sont conservées. RESET ne doit pas déplacer physiquement une tête de lecture.

`_externalCount` est également conservé pour éviter de fabriquer artificiellement un nouveau front sur une entrée externe maintenue active.

## **15. Correction : sélection du lecteur et sortie STEP**

Fichier : `Services/Drives/Intel8271.Drive.Output.cs`

Le code publie les nouvelles sorties avant de modifier `_drive`. Le raccordement peut donc recevoir un front STEP alors que le lecteur actif est encore l'ancien.

### **Remplacer&#x20;**`SetDriveOutput()`

```
private void SetDriveOutput(byte value)
{
    byte old = _driveOutput;

    BeginTransition();

    try
    {
        if ((value & C.Drive1Select) != 0)
            SetActiveDrive(1);
        else if ((value & C.Drive0Select) != 0)
            SetActiveDrive(0);

        bool stepRising =
            (old & C.OutputStep) == 0 &&
            (value & C.OutputStep) != 0;

        bool selected =
            (value & C.DriveSelectMask) != 0;

        if (stepRising && selected)
        {
            MovePhysicalTrack(
                (value & C.OutputDirection) != 0
                    ? 1
                    : -1);
        }

        PublishDriveControl(value);
    }
    finally
    {
        EndTransition();
    }
}
```

Cela permet également de supprimer une notification redondante lors d'un changement simultané de lecteur et de sortie.

**Test obligatoire :** sélectionner le lecteur 1 et lever STEP pendant la même écriture, puis vérifier que seul le lecteur 1 reçoit le déplacement.

## **16. Correction et optimisation : tampon SCAN**

Le contrôleur alloue actuellement entre **128 et 16 384 octets par secteur** pour une comparaison qui n'utilise qu'un seul octet à la fois.

Le registre `_data` contient déjà cet octet. Cependant, `WriteRegister()` l'écrase avant la comparaison. Il suffit de corriger cet ordre.

### **Dans&#x20;**`Intel8271.Register.Write.cs`

Remplacer le `case 4` du lot précédent par :

```
case 4:
{
    if (_awaitingData && _phase == Phase.Scan)
    {
        byte diskValue = _data;

        _data = value;

        CompareScanByte(diskValue, value);
        AcknowledgeData();

        break;
    }

    _data = value;

    if (_awaitingData)
    {
        CaptureSerialWrite(value);
        AcknowledgeData();
    }

    break;
}
```

### **Dans&#x20;**`Intel8271.Scan.Compare.cs`

Remplacer entièrement `CompareScanByte()` :

```
private void CompareScanByte(
    byte diskValue, byte key)
{
    _offset++;

    if (key != C.ScanWildcard)
    {
        int type =
            _parameters[3] >> C.ScanTypeShift;

        _scanMatches &= type switch
        {
            0 => diskValue == key,
            1 => diskValue >= key,
            2 => diskValue <= key,
            _ => false
        };

        _scanEqual &= diskValue == key;
    }

    UpdateScanCount();

    int fieldLength = _parameters[4] == 0
        ? 256
        : _parameters[4];

    if (++_scanFieldOffset != fieldLength)
        return;

    bool matches = _scanMatches;
    bool equal = _scanEqual;

    _scanFieldOffset = 0;
    _scanMatches = true;
    _scanEqual = true;

    if (matches)
    {
        _scanResult = equal
            ? C.ScanEqual
            : C.ScanNotEqual;

        SetPhase(Phase.ScanTail);
    }
}
```

### **Dans&#x20;**`Intel8271.Serial.Read.Byte.cs`

Remplacer :

```
_offset = _serialPayloadOffset;
_buffer[_offset] = value;

if (!SerialRequest(value))
    return;
```

par :

```
_offset = _serialPayloadOffset;

if (!SerialRequest(value))
    return;
```

### **Dans&#x20;**`Intel8271.Serial.Read.AddressMark.cs`

Remplacer :

```
if (_phase == Phase.Scan)
{
    _buffer = new byte[_sectorSize];
    ResetScanSector();
}
```

par :

```
if (_phase == Phase.Scan)
{
    _offset = 0;
    ResetScanSector();
}
```

Cela corrige également la réutilisation d'une ancienne valeur de `_offset` au début du secteur.

| Opération SCAN                         | Avant               | Après |
| -------------------------------------- | ------------------- | ----- |
| Allocation par secteur                 | 128 à 16 384 octets | 0     |
| Écriture intermédiaire dans le tableau | 1/octet             | 0     |
| Lecture intermédiaire dans le tableau  | 1/octet             | 0     |
| Contrôle d'indice du tableau           | 2/octet             | 0     |

Conserver provisoirement le champ `Buffer` dans le contrat de sauvegarde pour la compatibilité. Tester la restauration d'un ancien état SCAN avec un octet en attente.

## **17. Tests et mesures obligatoires**

| Test                            | Résultat attendu                        |
| ------------------------------- | --------------------------------------- |
| Callback NMI en fin de commande | État entièrement finalisé               |
| RESET depuis un callback        | Aucune reprise incorrecte du séquenceur |
| RESET pendant lecture/écriture  | Arrêt des transferts                    |
| Sélection + STEP simultanés     | Bon lecteur déplacé                     |
| SCAN sur plusieurs secteurs     | Compteurs corrects                      |
| SCAN avec wildcard              | Résultat conservé                       |
| SCAN avec erreur CRC            | Erreur correctement remontée            |
| Sauvegarde pendant SCAN         | Reprise identique                       |
| Écriture FM                     | Aucun front perdu                       |

Mesurer toutes les opérations concernées en Debug et Release, puis les machines utilisatrices en interpréteur et dynarec disponibles.

**Ce code reste à compiler et à valider.** En particulier, le regroupement des notifications doit être comparé aux traces des signaux du lecteur : une optimisation de callbacks ne doit jamais supprimer une impulsion matérielle nécessaire.

Il reste ensuite à traiter les acquittements DMA incorrects, les limites du formatage, les défauts de synchronisation série et les optimisations temporelles plus importantes.

---

# **Intel 8271 — Quatrième lot de corrections**

On poursuit avec les acquittements DMA, les erreurs de synchronisation série et les calculs temporels.

## **18. Correction : acquittement dans le mauvais sens**

**Défaut confirmé dans le commit&#x20;**`4b746c1`**.**

Actuellement, une lecture du registre de données peut acquitter une demande d'écriture. Inversement, une écriture peut acquitter une demande de lecture.

Le contrôleur peut alors perdre un octet sans signaler correctement l'erreur.

### **Ajouter dans&#x20;**`Services/Dma/Intel8271.Dma.Request.cs`

```
private bool CanReadTransfer =>
    _awaitingData &&
    _serialPhase != SerialPhase.Writing &&
    _phase != Phase.Scan &&
    _phase != Phase.ScanTail &&
    Reading;

private bool CanWriteTransfer =>
    _awaitingData &&
    (_serialPhase == SerialPhase.Writing ||
     _phase == Phase.Scan);
```

Ajouter les alias `Phase` et `SerialPhase` correspondant aux énumérations existantes.

### **Remplacer intégralement&#x20;**`Read()`

Dans `Services/Registers/Intel8271.Register.Read.cs` :

```
public byte Read(int register)
{
    switch ((register & 4) != 0
        ? 4
        : register & C.RegisterMask)
    {
        case 0:
            return (byte)(
                _status |
                (_commandPending ? C.CommandFull : 0) |
                (_parameterPending ? C.ParameterFull : 0));

        case 1:
        {
            byte result = _result;

            SetStatus((byte)(
                _status &
                ~(C.ResultFull | C.Interrupt)));

            return result;
        }

        case 4:
        {
            byte data = _data;

            if (CanReadTransfer)
            {
                _readBytes[_drive]++;
                AcknowledgeData();
            }

            return data;
        }

        default:
            return 0;
    }
}
```

La valeur retournée est capturée avant les callbacks, afin qu'une notification ne puisse pas modifier rétroactivement l'octet lu.

### **Remplacer le&#x20;**`case 4`**&#x20;de&#x20;**`WriteRegister()`

Cette version reprend également l'optimisation SCAN du lot précédent :

```
case 4:
{
    if (!CanWriteTransfer)
        break;

    if (_phase == Phase.Scan)
    {
        byte diskValue = _data;

        _data = value;

        CompareScanByte(diskValue, value);
    }
    else
    {
        _data = value;
        CaptureSerialWrite(value);
    }

    AcknowledgeData();

    break;
}
```

Une demande non acquittée correctement reste active jusqu'à son échéance et peut produire `LateDma`.

Il faudra vérifier ce comportement avec les accès directs, les accès par broches et les modes DMA/non-DMA. La politique retenue ici consiste à ignorer les transferts de sens incorrect plutôt qu'à inventer un nouveau code d'erreur matériel.

## **19. Correction : DACK accepté en mode non-DMA**

Fichiers : `Intel8271.Bus.Read.cs` et `Intel8271.Bus.Write.cs`.

Actuellement, DACK permet d'accéder au registre de données indépendamment du mode configuré et de la présence d'une demande DRQ.

### **Remplacer&#x20;**`ReadBus()`

```
public byte? ReadBus(
    bool selected, bool dmaAcknowledge, int register)
{
    if (dmaAcknowledge)
    {
        if (_resetAsserted || !Drq || !CanReadTransfer)
            return null;

        return Read(4);
    }

    return selected
        ? Read(register & C.RegisterMask)
        : null;
}
```

### **Remplacer&#x20;**`WriteBus()`

```
public void WriteBus(
    bool selected, bool dmaAcknowledge,
    int register, byte value)
{
    if (dmaAcknowledge)
    {
        if (!_resetAsserted && Drq && CanWriteTransfer)
            Write(4, value);

        return;
    }

    if (selected)
        BufferBusWrite(register & C.RegisterMask, value);
}
```

Ajouter l'alias des constantes `C` dans ces deux fichiers.

Tester les cycles DACK sans DRQ, pendant RESET, en DMA et en non-DMA. Le comportement retenu pour les cycles illégaux est une absence de transfert.

## **20. Correction : lecture du résultat pendant un transfert**

Dans `Intel8271.Register.Read.cs`, la lecture du registre résultat efface systématiquement l'interruption, même si celle-ci correspond à une demande de données non-DMA.

### **Remplacer le&#x20;**`case 1`**&#x20;du lot précédent**

```
case 1:
{
    byte result = _result;

    if ((_status & C.ResultFull) != 0)
    {
        SetStatus((byte)(
            _status &
            ~(C.ResultFull | C.Interrupt)));
    }

    return result;
}
```

Une lecture du registre résultat ne doit pas faire disparaître une demande de transfert en cours.

## **21. Correction et optimisation : réception série pendant l'écriture**

Fichier : `Services/Serial/Read/Intel8271.Serial.Read.Bit.cs`.

`SetUnseparatedData()` continue de traiter les impulsions entrantes pendant que le contrôleur écrit.

Cela exécute inutilement les opérations de synchronisation, de décodage et de publication d'échéances.

### **Remplacer intégralement&#x20;**`SetUnseparatedData()`

Cette version utilise `_serialBitPeriod`, introduit dans le premier lot.

```
public void SetUnseparatedData(bool asserted)
{
    bool rising = asserted && !_readDataLevel;

    _readDataLevel = asserted;

    if (!rising ||
        _resetAsserted ||
        _serialPhase == SerialPhase.Inactive ||
        _serialPhase == SerialPhase.Writing)
    {
        return;
    }

    bool fullCell =
        _readPulseSeen &&
        _readPulseGap >= _serialBitPeriod;

    bool synchronizationReached =
        fullCell &&
        _readFullCellRun ==
            C.SynchronizationZeroBits - 1;

    if (!fullCell)
    {
        _readFullCellRun = 1;
    }
    else if (_readFullCellRun <
             C.SynchronizationZeroBits)
    {
        _readFullCellRun++;
    }

    if (!_inSync && synchronizationReached)
    {
        _ploClockLevel = _clockWindow;
        _separatorSynchronized = true;

        _serialFraction = 0;
        _clockPulse = false;
        _dataPulse = false;

        _serialDataShift = 0;
        _serialClockShift = C.NormalClocks;

        _serialZeroBits =
            C.SynchronizationZeroBits - 1;

        _serialSyncArmed = true;
        _previousPulseWasClock = true;
    }

    bool clock;

    if (!_readPulseSeen)
    {
        clock = true;
    }
    else if (_phaseLockedSeparator &&
             _separatorSynchronized)
    {
        clock = _clockWindow == _ploClockLevel;
    }
    else
    {
        bool samePhase = _phaseLockedSeparator
            ? fullCell
            : _clockWindow;

        clock = samePhase
            ? _previousPulseWasClock
            : !_previousPulseWasClock;
    }

    _previousPulseWasClock = clock;
    _readPulseSeen = true;
    _readPulseGap = 0;

    if (clock)
    {
        if (!_serialClockStarted)
        {
            _serialFraction = 0;
            _serialClockStarted = true;
        }

        _clockPulse = true;
    }
    else
    {
        _dataPulse = true;
    }

    PublishClockEvent();
}
```

**Important :** conserver la mémorisation du niveau physique `_readDataLevel`, même lorsque l'impulsion est ignorée.

Vérifier également la resynchronisation après la jonction d'un secteur réécrit.

## **22. Correction : débordement du compteur de synchronisation**

Toujours dans `Intel8271.Serial.Read.Bit.cs`, dans `ReceiveFmBit()` :

### **Code actuel**

```
if (clock && !data)
{
    if (++_serialZeroBits >= C.SynchronizationZeroBits)
        _serialSyncArmed = true;
}
else
{
    _serialZeroBits = 0;
}
```

Le compteur peut croître indéfiniment alors que seules les 16 premières impulsions sont nécessaires.

### **Remplacement**

```
if (clock && !data)
{
    if (_serialZeroBits < C.SynchronizationZeroBits)
    {
        if (++_serialZeroBits ==
            C.SynchronizationZeroBits)
        {
            _serialSyncArmed = true;
        }
    }
}
else
{
    _serialZeroBits = 0;
}
```

Le compteur devient saturant. Aucun débordement possible, même sur une piste anormalement longue.

## **23. Optimisation importante : échéances série**

Fichier : `Services/Clock/Intel8271.Clock.Serial.cs`.

Les divisions 64 bits utilisées pour calculer les échéances peuvent être évitées lorsque l'horloge du contrôleur est une puissance de deux ou égale à celle du propriétaire.

Le cas où les deux horloges sont identiques mérite particulièrement un chemin rapide : il est utilisé par la configuration par défaut.

### **Ajouter dans&#x20;**`Intel8271.cs`

```
private readonly bool _equalClocks;
private readonly int _chipClockShift;
```

Dans le constructeur, après l'initialisation des horloges :

```
_equalClocks = _clock == _chipClock;

_chipClockShift =
    System.Numerics.BitOperations.IsPow2(
        (uint)_chipClock)
    ? System.Numerics.BitOperations.TrailingZeroCount(
        (uint)_chipClock)
    : -1;
```

### **Remplacer intégralement&#x20;**`SerialReadClocksToEvent()`**&#x20;et&#x20;**`AdvanceQuietSerialReadClocks()`

```
[System.Runtime.CompilerServices.MethodImpl(
    System.Runtime.CompilerServices.MethodImplOptions
        .AggressiveInlining)]
private long DivideChipClockCeiling(long value)
{
    if (value <= 0)
        return 0;

    long adjusted = value - 1;

    if (_chipClockShift >= 0)
        return (adjusted >> _chipClockShift) + 1;

    return adjusted / _chipClock + 1;
}

private long? SerialReadClocksToEvent()
{
    if (!GroupSerialReadClocks ||
        _serialPhase == SerialPhase.Writing)
    {
        return 1;
    }

    long? next = _awaitingData
        ? Math.Max(1, _serialRequestTicks)
        : null;

    if (!_serialClockStarted)
        return next;

    long remaining =
        _serialBitPeriod - _serialFraction;

    long bitCycles = Math.Max(
        1, DivideChipClockCeiling(remaining));

    return next.HasValue
        ? Math.Min(next.Value, bitCycles)
        : bitCycles;
}

private void AdvanceQuietSerialReadClocks(long cycles)
{
    if (_readPulseSeen &&
        _readPulseGap < _serialBitPeriod)
    {
        long remaining =
            _serialBitPeriod - _readPulseGap;

        long toSaturation =
            DivideChipClockCeiling(remaining);

        _readPulseGap +=
            Math.Min(cycles, toSaturation) *
            _chipClock;
    }

    if (_awaitingData)
        _serialRequestTicks -= (int)cycles;

    if (_serialClockStarted)
        _serialFraction += cycles * _chipClock;
}
```

**Attention :** 2 MHz et 4 MHz ne sont pas des puissances de deux. Le chemin par décalage ne leur profite donc pas. Le véritable gain potentiel sur ces fréquences viendra d'une représentation temporelle normalisée ou d'échéances précalculées.

Ne conserver cette modification que si les mesures démontrent un gain. Le champ `_equalClocks` est destiné au prochain chemin spécialisé ; ne pas le conserver inutilisé.

## **24. Formatage : ne pas introduire de limitation arbitraire**

J'ai examiné `Intel8271.Format.Index.cs`.

Le contrôleur poursuit volontairement le formatage jusqu'à la fin des secteurs demandés, puis attend l'index final dans GAP4.

Je ne recommande pas de limiter arbitrairement la taille des pistes à 3 125 octets ou à un nombre fixe de secteurs. Cela dépend notamment de la fréquence du contrôleur, de la vitesse de rotation et du support.

Il faut vérifier les dépassements de piste avec les signaux physiques existants et la documentation Intel avant de modifier ce comportement.

## **25. Validation du quatrième lot**

| Scénario                       | Vérification                     |
| ------------------------------ | -------------------------------- |
| DMA lecture/écriture           | Sens correct des transferts      |
| DACK sans DRQ                  | Aucun transfert                  |
| Non-DMA                        | Interruptions conservées         |
| RESET                          | Bus et transferts inhibés        |
| Lecture série pendant écriture | Impulsions ignorées              |
| Jonction de secteur réécrit    | Resynchronisation correcte       |
| Horloges différentes           | Identité scalaire/groupée        |
| Sauvegarde/restauration        | Reprise des transferts identique |

Toujours mesurer en Debug et Release, puis sur les machines concernées avec les moteurs CPU disponibles.

**Il reste encore du travail**, notamment la véritable optimisation de l'horloge, la protection des transitions contre RESET réentrant et la vérification exhaustive des commandes.

Ce quatrième lot est fondé sur le code du commit initial `4b746c1`. Les modifications proposées dans les lots précédents n'ont pas encore été vérifiées dans un nouveau commit, et aucun de ces nouveaux gains n'a été mesuré.

---

# **Intel 8271 — Cinquième lot**

Le dernier commit est toujours `4b746c1`. Les quatre premiers lots ne sont donc pas encore visibles dans le dépôt.

## **26. Optimisation : horloge série à fréquences égales**

Le quatrième lot introduisait `_equalClocks`, mais ne l'exploitait pas encore.

Lorsque les deux horloges fonctionnent à 2 MHz, les fractions temporelles progressent par multiples de 2 000 000. Il est inutile de recalculer leur quotient par une division 64 bits à chaque échéance.

L'objectif est de normaliser les compteurs temporels internes, tout en conservant leur représentation actuelle dans les sauvegardes.

Toutefois, cette transformation doit préserver les fréquences différentes, les restes de division et la reprise d'un transfert en cours. Il ne faut donc pas appliquer une simple division entière aux états existants sans vérifier ces invariants.

### **Solution : normalisation par PGCD**

Plutôt que de spécialiser uniquement le cas des fréquences égales, utiliser le plus grand commun diviseur des deux horloges.

| Horloge propriétaire | Horloge 8271 | Rapport normalisé |
| -------------------- | ------------ | ----------------- |
| 2 MHz                | 2 MHz        | 1:1               |
| 2 MHz                | 4 MHz        | 1:2               |
| 4 MHz                | 2 MHz        | 2:1               |
| 8 MHz                | 2 MHz        | 4:1               |
| 3,5 MHz              | 2 MHz        | 7:4               |

### **Ajouter dans&#x20;**`Services/Clock/Intel8271.Clock.Ratio.cs`

Dans la classe partielle :

```
private readonly int _clockGcd;
private readonly int _ownerClockRatio;
private readonly int _chipClockRatio;

private static int GreatestCommonDivisor(int a, int b)
{
    while (b != 0)
    {
        int remainder = a % b;
        a = b;
        b = remainder;
    }

    return a;
}
```

Dans le constructeur, après l'initialisation des fréquences :

```
_clockGcd = GreatestCommonDivisor(_clock, _chipClock);

_ownerClockRatio = _clock / _clockGcd;
_chipClockRatio = _chipClock / _clockGcd;
```

### **Normaliser les accumulateurs**

| Champ                    | Incrément actuel | Incrément normalisé |
| ------------------------ | ---------------- | ------------------- |
| `_serialFraction`        | `_chipClock`     | `_chipClockRatio`   |
| `_writeFraction`         | `_chipClock`     | `_chipClockRatio`   |
| `_registerClockFraction` | `_chipClock`     | `_chipClockRatio`   |
| `_readPulseGap`          | `_chipClock`     | `_chipClockRatio`   |

Le seuil série devient :

```
_serialBitPeriod =
    (long)_ownerClockRatio * C.ChipCyclesPerBit;
```

Les seuils des accumulateurs d'écriture et du bus deviennent `_ownerClockRatio`.

### **Nouveau calcul des échéances**

Remplacer `DivideChipClockCeiling()` du quatrième lot :

```
[System.Runtime.CompilerServices.MethodImpl(
    System.Runtime.CompilerServices.MethodImplOptions
        .AggressiveInlining)]
private long DivideChipClockCeiling(long value)
{
    if (value <= 0)
        return 0;

    if (_chipClockRatio == 1)
        return value;

    if (_chipClockRatio == 2)
        return (value >> 1) + (value & 1);

    return (value - 1) / _chipClockRatio + 1;
}
```

### **Compatibilité des sauvegardes**

Dans `CaptureState()`, multiplier les quatre accumulateurs normalisés par `_clockGcd`.

Dans `RestoreState()`, vérifier leur divisibilité par `_clockGcd` avant de les restaurer, puis effectuer la division.

Cela conserve les unités du format de sauvegarde existant.

Ne pas normaliser `_inputClockCount`, les échéances DMA, les délais mécaniques ni les fréquences publiques.

**Cette optimisation reste un candidat à mesurer.** Il faut modifier toutes les utilisations des accumulateurs concernés, pas seulement les méthodes d'échéance.

## **27. Optimisation : traitement du bus aux fréquences égales**

Fichier : `Services/Bus/Intel8271.Bus.Buffer.cs`.

Après la normalisation précédente, lorsque les deux horloges sont égales, chaque appel traite exactement une période du contrôleur.

### **Remplacer&#x20;**`TickBusBuffers()`

```
private void TickBusBuffers()
{
    if (_ownerClockRatio == 1 &&
        _chipClockRatio == 1)
    {
        if (_commandPending)
        {
            _commandPending = false;
            AcceptCommand(_bufferedCommand);
        }
        else if (_parameterPending)
        {
            _parameterPending = false;
            Write(1, _bufferedParameter);
        }

        return;
    }

    _registerClockFraction += _chipClockRatio;

    while (_registerClockFraction >= _ownerClockRatio &&
           (_commandPending || _parameterPending))
    {
        _registerClockFraction -= _ownerClockRatio;

        if (_commandPending)
        {
            _commandPending = false;
            AcceptCommand(_bufferedCommand);
        }
        else
        {
            _parameterPending = false;
            Write(1, _bufferedParameter);
        }
    }
}
```

Le chemin courant évite la boucle et les opérations sur l'accumulateur. Il suppose que les états restaurés respectent l'invariant d'une fraction nulle pour le rapport 1:1.

## **28. Correction : compteur de déchargement de tête**

Fichier : `Services/Formatting/Intel8271.Format.Index.cs`.

### **Code actuel**

```
private void OnIndexPulse()
{
    SerialIndexPulse();

    if (_unloadCount == 0 ||
        _unloadCount == C.UnloadForever ||
        _phase != Phase.Idle)
        return;

    if (--_unloadCount == 0)
        UnloadHead();
}
```

Si `SerialIndexPulse()` termine une commande, par exemple à la suite d'une erreur de recherche, `Complete()` initialise `_unloadCount`.

Le même index est alors immédiatement décompté, alors qu'il a provoqué la fin de la commande.

### **Nouveau code**

```
private void OnIndexPulse()
{
    bool wasIdle = _phase == Phase.Idle;

    SerialIndexPulse();

    if (!wasIdle ||
        _phase != Phase.Idle ||
        _unloadCount == 0 ||
        _unloadCount == C.UnloadForever)
    {
        return;
    }

    if (--_unloadCount == 0)
        UnloadHead();
}
```

Tester le nombre exact de rotations après la fin d'une commande normale et après une erreur déclenchée par INDEX.

## **29. Correction : RESET déclenché depuis un callback du bus**

Fichier : `Services/Clock/Intel8271.Clock.Advance.cs`.

`TickCore()` vérifie RESET avant le traitement du bus, mais pas après. Or le traitement d'une commande peut déclencher une notification qui provoque un RESET.

### **Remplacer&#x20;**`TickCore()`

```
private void TickCore()
{
    if (_resetAsserted)
        return;

    if (_commandPending || _parameterPending)
    {
        TickBusBuffers();

        if (_resetAsserted)
            return;
    }

    if (_phase == Phase.Idle)
        return;

    if (_serialPhase != SerialPhase.Inactive)
    {
        TickSerialRead();
        return;
    }

    if (_delay > 0 && --_delay > 0)
        return;

    AdvancePositioning();
}
```

Cette vérification supplémentaire ne concerne que les cycles avec une commande ou un paramètre en attente.

Cela couvre le RESET maintenu actif, mais pas encore tous les cas de RESET suivi immédiatement d'une nouvelle commande depuis un callback.

## **30. Optimisation : délais mécaniques à vitesse normale**

Fichier : `Services/Timing/Intel8271.Timing.Mechanical.cs`.

### **Code actuel**

```
private int MechanicalDelay(int ticks) =>
    MechanicalSpeedPercent == 0 ? 1 :
    Math.Max(1, checked((int)(
        (long)ticks * C.PercentageScale /
        MechanicalSpeedPercent)));
```

À 100 %, cette multiplication et cette division sont inutiles.

### **Nouveau code**

```
[System.Runtime.CompilerServices.MethodImpl(
    System.Runtime.CompilerServices.MethodImplOptions
        .AggressiveInlining)]
private int MechanicalDelay(int ticks)
{
    int speed = _mechanicalSpeedPercent;

    if (speed == C.PercentageScale)
        return Math.Max(1, ticks);

    if (speed == 0)
        return 1;

    return Math.Max(1, checked((int)(
        (long)ticks * C.PercentageScale / speed)));
}
```

Aucun changement des résultats pour les autres vitesses.

## **31. Bilan des modifications à mesurer**

| Modification             | Gain recherché                                |
| ------------------------ | --------------------------------------------- |
| CRC                      | Suppression des 8 itérations                  |
| Encodage FM              | Suppression des 8 itérations                  |
| SCAN                     | Suppression des allocations sectorielles      |
| Horloges normalisées     | Réduction des divisions                       |
| Bus 1:1                  | Suppression de la boucle et de l'accumulateur |
| Délais mécaniques        | Suppression des divisions à 100 %             |
| Lecture pendant écriture | Suppression du décodage inutile               |
| Notifications            | Réduction des callbacks redondants            |

## **32. Suite de l'audit**

Il reste principalement à vérifier :

- La recherche des secteurs et le traitement des identifiants incorrects.
- Les secteurs supprimés et les résultats des commandes Verify.
- La gestion des mauvais cylindres et des nouvelles tentatives de positionnement.
- Les registres spéciaux et leur conformité documentaire.
- La protection complète contre les callbacks réentrants.
- Le comportement des commandes avec des paramètres invalides.

**Je ne considère toujours pas le 8271 comme terminé.** Ces modifications doivent être compilées, testées et mesurées avant d'être retenues. Les optimisations temporelles sont particulièrement à comparer avec l'exécution scalaire de référence, en Debug et Release, puis sur les machines en interpréteur et dynarec disponibles.

---

# Machines utilisatrices du 8271 — référence fournie par l’utilisateur

D'après le [rapport Intel8271 du dépôt](https://github.com/overthetop78/Retro-Media-Lab/blob/osd-support/docs/chips/Controllers/Intel8271.md), voici les machines dont l'utilisation du 8271 est déjà attestée :

| Émulateur | Machine | CPU |
|---|---|---|
| AcornEmu | Acorn Atom | 6502 |
| AcornEmu | Acorn System 3 | 6502 |
| AcornEmu | Acorn System 3 | 6809 |
| AcornEmu | Acorn System 4 | 6502 |
| AcornEmu | Acorn System 5 | 6502A |
| AcornEmu | BBC Micro Model A | 6502 |
| AcornEmu | BBC Micro Model B | 6502 |

## Variantes à tester séparément

- BBC Model A : 16 Kio et extension 32 Kio, avec 8271.
- BBC Model B : configuration Intel 8271, pas WD1770.
- Acorn System 4 : les deux lecteurs.
- Acorn System 5 : les deux lecteurs et les deux faces lorsque disponibles.

## Machines exclues

| Machine | Motif |
|---|---|
| Acorn System 1 | Pas de contrôleur disque |
| Acorn System 2 | Pas de contrôleur disque |
| BBC Micro Model B+ | WD1770 |

Cela représente 7 configurations machine/CPU identifiées, soit 28 combinaisons de mesures théoriques en Debug/Release et interpréteur/dynarec, hors variantes supplémentaires. Ce total reste théorique : seuls les moteurs CPU réellement disponibles doivent être mesurés.

Les fabriques Acorn confirment ces raccordements. Il reste à vérifier exhaustivement l'absence d'utilisation dans SegaEmu et les autres émulateurs avant de figer définitivement la liste.

Cette liste est une référence de couverture, pas une déclaration de tests déjà exécutés. Elle permet de suivre le fonctionnement du 8271 pour toutes les machines concernées.
