# Suivi de la revue 6b163ed

- [x] Corrections dans l’ordre demandé
  - [x] Modifier Services/Registers/Intel8271.Register.Write.cs : restaurer le registre au repos.
  - [x] Modifier Services/Bus/Intel8271.Bus.Read.cs et Write.cs : distinguer CS+DACK et DACK seul.
  - [x] Modifier Control.cs, Reset.cs, Command.cs, Command.Result.cs et State.Restore.cs : génération interne après validation.
  - [x] Modifier Services/Serial/Write/Intel8271.Serial.Write.Bit.cs : remplacer TickSerialWrite.
  - [x] Modifier Services/Dma/Intel8271.Dma.Request.cs : protéger SerialRequest.
  - [x] Modifier Services/Dma/Intel8271.Dma.Request.cs : simplifier CanReadTransfer.
- [x] Validation finale
  - [x] Modifier les tests de puce existants : contrôles ciblés des callbacks réentrants.
  - [x] Créer artifacts/intel8271-corrections/results/revue-6b163ed-*.log : tests ciblés Debug/Release, sans modifier SystemFloppyBoard.
  - [x] Modifier ce document : résultats et réserves.

## Resultats de validation

| Validation | Debug | Release |
|---|---:|---:|
| Puce, dont cinq nouveaux controles de reentrance | 218/218 | 218/218 |
| Integration initiale + SystemFloppyBoard | 216/216 | 216/216 |
| Dont SystemFloppyBoard, sources inchangees | 63/63 | 63/63 |

Les huit echecs precedents provenaient bien des regressions du registre au repos et CS+DACK. Le cablage Acorn et les tests SystemFloppyBoard restent inchanges. Le test de bus de puce ajoute au lot precedent suit maintenant la specification CS+DACK explicite de cette revue.

Les cinq nouveaux controles couvrent les deux fronts WriteData avec RESET seul ou restauration d'un sequenceur Writing, et SerialRequest interrompu par RESET/restauration dans NMI. Le premier test nouveau supposait a tort WriteHalfBit nul apres RESET ; il compare maintenant l'etat effectivement etabli par le callback, sans changer le reset.

Journaux : artifacts/intel8271-corrections/results/revue-6b163ed-*.log. Aucun benchmark independant ni gain de performances revendique. Conformite Intel complete des autres configurations de broches et autres chemins reentrants encore ouverts. Aucun commit effectue.

## Texte utilisateur intégral

# **Intel 8271 — Audit du commit&#x20;**`6b163ed`

[Commit GitHub — Corriger et optimiser les transferts Intel 8271](https://github.com/overthetop78/Retro-Media-Lab/commit/6b163edfe8be340ae1b32d405f4188509cc46960?utm_source=chatgpt.com)

## **1. État réel des cinq lots**

| Élément                        | Verdict                         |
| ------------------------------ | ------------------------------- |
| CRC par table                  | Validé                          |
| Encodage FM                    | Validé                          |
| Calcul du code de taille       | Validé                          |
| Suppression du tampon SCAN     | Validée                         |
| Normalisation PGCD             | Validée dans le périmètre testé |
| Délais mécaniques              | Validés                         |
| Protection RESET réentrant     | Partielle                       |
| Notifications                  | À corriger                      |
| DMA et non-DMA                 | À approfondir                   |
| Tests de puce                  | 213/213                         |
| Tests d'intégration initiaux   | 153/153                         |
| SystemFloppyBoard              | **55/63**                       |
| Mesures de toutes les machines | Non réalisées                   |

Le [rapport de corrections](https://github.com/overthetop78/Retro-Media-Lab/blob/6b163edfe8be340ae1b32d405f4188509cc46960/docs/architecture/intel8271-corrections.md?utm_source=chatgpt.com) confirme que seul le BBC Model A 16 Kio a bénéficié d'une mesure machine complète.

Il ne faut pas recommencer les optimisations CRC, FM ou PGCD déjà réalisées.

## **2. Régression principale : registre de données inaccessible au repos**

Cette régression provient directement du quatrième lot.

Dans `Intel8271.Register.Write.cs`, le nouveau contrôle :

```
if (!CanWriteTransfer)
    break;
```

empêche désormais toute écriture dans le registre `_data` lorsqu'aucun transfert n'est demandé.

Il faut distinguer **l'accès au registre de données** de **l'acquittement d'un transfert**. Ce sont deux opérations différentes.

Cette modification explique plusieurs des échecs SystemFloppyBoard, notamment :

- `DisposingTheDriveReleasesItsReadPulseBeforeAnotherRelayIsConnected`
- `AContinuousLowIndexDoesNotResetTheControllerOrEraseItsData`
- `DisposalDetachesOnlyOwnedConnectionsAndLeavesTheBorrowedControllerUsable`

### **Remplacer intégralement&#x20;**`WriteRegister()`

Fichier : `Services/Registers/Intel8271.Register.Write.cs`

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
        {
            if (!_awaitingData)
            {
                _data = value;
                break;
            }

            // Ne pas détruire un octet de lecture
            // attendant son acquittement.
            if (!CanWriteTransfer)
                break;

            byte diskValue = _data;
            _data = value;

            if (_phase == Phase.Scan)
                CompareScanByte(diskValue, value);
            else
                CaptureSerialWrite(value);

            AcknowledgeData();
            break;
        }
    }
}
```

Cette correction restaure le comportement historique du registre au repos, sans réintroduire l'acquittement des transferts dans le mauvais sens.

## **3. Régression principale : DACK et carte Acorn System**

J'ai vérifié le raccordement réel dans [`SystemFloppyBoard.Bus.cs`](https://github.com/overthetop78/Retro-Media-Lab/blob/6b163edfe8be340ae1b32d405f4188509cc46960/src/RetroMediaLab.Emulation.Acorn/Emulators/AcornEmu/Machines/AcornSystem/Common/Services/SystemFloppyBoard.Bus.cs?utm_source=chatgpt.com).

La carte génère physiquement DACK à partir du décodage d'adresse, notamment du bit A2. DACK est donc également utilisé lors des accès CPU au registre de données.

Le quatrième lot rejette désormais ces accès lorsque DRQ est absent ou que le contrôleur fonctionne en non-DMA.

**Il ne faut pas modifier le câblage Acorn pour contourner ce problème.** Il faut corriger la gestion du bus dans le 8271.

### **Remplacer intégralement&#x20;**`ReadBus()`

Fichier : `Services/Bus/Intel8271.Bus.Read.cs`

```
public byte? ReadBus(
    bool selected, bool dmaAcknowledge, int register)
{
    if (dmaAcknowledge)
    {
        if (_resetAsserted)
            return null;

        // CS + DACK : accès CPU au registre de données.
        if (selected)
            return Read(4);

        // DACK seul : acquittement DMA.
        if (!Drq || !CanReadTransfer)
            return null;

        return Read(4);
    }

    return selected
        ? Read(register & C.RegisterMask)
        : null;
}
```

### **Remplacer intégralement&#x20;**`WriteBus()`

Fichier : `Services/Bus/Intel8271.Bus.Write.cs`

```
public void WriteBus(
    bool selected, bool dmaAcknowledge,
    int register, byte value)
{
    if (dmaAcknowledge)
    {
        if (_resetAsserted)
            return;

        if (selected)
        {
            Write(4, value);
            return;
        }

        if (Drq && CanWriteTransfer)
            Write(4, value);

        return;
    }

    if (selected)
        BufferBusWrite(register & C.RegisterMask, value);
}
```

Cette distinction est cohérente avec le raccordement actuel d'Acorn System. Elle doit néanmoins être vérifiée par rapport à la documentation Intel pour les autres configurations de broches.

**Ne pas modifier les huit tests SystemFloppyBoard pour les faire passer.** Ces deux corrections devraient résoudre les incompatibilités identifiées dans leurs assertions.

## **4. Correction : RESET réentrant pendant un front FM descendant**

Fichier : `Services/Serial/Write/Intel8271.Serial.Write.Bit.cs`

Codex a ajouté une protection après :

```
SetWriteData(bit);

if (_serialPhase != SerialPhase.Writing)
    return;
```

Mais aucune protection n'existe après :

```
SetWriteData(false);
```

De plus, vérifier uniquement la phase ne suffit pas lorsqu'un callback réinitialise le contrôleur puis démarre immédiatement un nouveau formatage.

### **Ajouter dans&#x20;**`Services/Control/Intel8271.Control.cs`

```
private uint _sequencerGeneration;
```

Incrémenter cette génération au début de :

- `ResetCore()`
- `AcceptCommand()`
- `Complete()`

Avec :

```
unchecked
{
    _sequencerGeneration++;
}
```

Dans `RestoreState()`, l'incrémenter après les validations et avant la première mutation. Ce compteur est interne et ne doit pas être ajouté aux sauvegardes.

### **Remplacer intégralement&#x20;**`TickSerialWrite()`

```
private void TickSerialWrite()
{
    uint generation = _sequencerGeneration;

    _writeFraction += _chipClockRatio;

    while (_writeFraction >= _ownerClockRatio &&
           _serialPhase == SerialPhase.Writing)
    {
        _writeFraction -= _ownerClockRatio;

        if (_writePulseAge >= 0)
            _writePulseAge++;

        SetWriteData(false);

        if (generation != _sequencerGeneration ||
            _serialPhase != SerialPhase.Writing)
            return;

        if (_writeStopping)
        {
            if (_writePulseAge >= _writeGateDelayCycles)
            {
                FinishSerialWrite();

                if (generation != _sequencerGeneration)
                    return;
            }

            continue;
        }

        if (_writeHalfDelay > 0 &&
            --_writeHalfDelay > 0)
            continue;

        if (_writeHalfBit == C.FmBitsPerWord)
        {
            if (!LoadSerialWriteWord() ||
                generation != _sequencerGeneration ||
                _serialPhase != SerialPhase.Writing)
                return;

            _writeHalfBit = 0;
        }

        bool bit = (_writeWord &
            (1 << (C.FmBitsPerWord - 1 - _writeHalfBit))) != 0;

        SetWriteData(bit);

        if (generation != _sequencerGeneration ||
            _serialPhase != SerialPhase.Writing)
            return;

        if (bit)
        {
            _writePulseAge = 0;

            if (_writeFinishRequested)
                _writeStopping = true;
        }

        _writeHalfBit++;
        _writeHalfDelay = C.ChipCyclesPerHalfBit;

        if (_writeHalfBit == C.FmBitsPerWord &&
            _writePhase == WritePhase.FinishSector)
        {
            _writeStopping = true;
        }
    }
}
```

Cela protège les deux types de fronts et empêche l'ancien traitement de reprendre après le démarrage d'une nouvelle commande.

## **5. Correction :&#x20;**`SerialRequest()`**&#x20;réentrant**

Le même problème existe dans `Intel8271.Dma.Request.cs`.

### **Remplacer intégralement&#x20;**`SerialRequest()`

```
private bool SerialRequest(byte value)
{
    if (_awaitingData)
    {
        Complete(C.LateDma);
        return false;
    }

    uint generation = _sequencerGeneration;

    _data = value;
    _awaitingData = true;
    _dataRequest = true;
    _serialRequestTicks = _transferDeadlineTicks;

    SetStatus((byte)(
        C.Busy |
        ((_mode & C.NonDmaMode) != 0
            ? C.Interrupt | C.NonDma
            : 0)));

    return generation == _sequencerGeneration &&
           _serialPhase != SerialPhase.Inactive;
}
```

Un callback NMI peut acquitter normalement l'octet, mais un RESET ou un changement de commande invalide désormais le traitement précédent.

## **6. Optimisation : simplification des vérifications DMA**

Les propriétés actuelles cumulent plusieurs conditions redondantes.

### **Code actuel**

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

### **Nouveau code**

```
private bool CanReadTransfer =>
    _awaitingData &&
    _serialPhase != SerialPhase.Writing &&
    _phase is Phase.Read or Phase.Id or Phase.Verify;

private bool CanWriteTransfer =>
    _awaitingData &&
    (_serialPhase == SerialPhase.Writing ||
     _phase == Phase.Scan);
```

La propriété `Reading` n'est plus appelée. Les phases Scan et ScanTail sont exclues directement.

Optimisation modeste, particulièrement intéressante en Debug. Ne pas lancer une campagne indépendante de mesures uniquement pour cette modification.

## **7. Travail précis à effectuer maintenant**

| Ordre | Modification                                      |
| ----- | ------------------------------------------------- |
| 1     | Restaurer l'accès au registre de données au repos |
| 2     | Distinguer CS+DACK de DACK seul                   |
| 3     | Ajouter la génération du séquenceur               |
| 4     | Remplacer `TickSerialWrite()`                     |
| 5     | Remplacer `SerialRequest()`                       |
| 6     | Simplifier `CanReadTransfer`                      |

Relancer ensuite les 213 tests de puce, les 153 tests d'intégration et les 63 tests SystemFloppyBoard, en Debug et Release, ainsi que les nouveaux contrôles ciblés de réentrance.

**Périmètre strict :** aucune autre optimisation, aucune modification du câblage Acorn, aucune réorganisation, aucune modification des tests SystemFloppyBoard.

Ces corrections sont issues de l'examen du code du commit. Je n'ai pas exécuté les tests localement. La conformité documentaire complète et l'audit des autres chemins réentrants restent ouverts.