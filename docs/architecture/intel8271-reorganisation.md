# Intel 8271 — réorganisation structurelle

- [x] Préparation et référence
  - [x] Créer `artifacts/intel8271-reorganization/tool/Tool.csproj` et `Program.cs` : inventaire Roslyn, répartition explicite des membres, contrôle des tokens avant/après et plan détaillé des fichiers cibles.
  - [x] Créer `artifacts/intel8271-reorganization/bench/Bench.csproj` et `Program.cs` : mesures intrinsèques Tick inactif, Tick en recherche série, bus/registres et AdvanceTo/échéances, états et signaux comparés sans modifier la puce.
  - [x] Créer `artifacts/intel8271-reorganization/before-Debug` et `before-Release` : copies du banc et des assemblies actuelles, référence contemporaine conservée jusqu'à comparaison.
- [x] Réorganisation
  - [x] Ajouter à ce document les actions par fichier avec les membres à déplacer avant d'écrire les fichiers de production.
## Fichiers à répartir (corps conservés)

- [x] Créer/modifier `src/RetroMediaLab.Chips/Controllers/Intel/FDC/8271/Constants/Intel8271.Command.Constants.cs` : ScanData, ScanIncludingDeleted, ReadSingle, ReadMultiple, ReadIncludingDeletedSingle, ReadIncludingDeletedMultiple, WriteSingle, WriteMultiple, WriteDeletedSingle, WriteDeletedMultiple, ReadId, VerifySingle, VerifyMultiple, Format, Seek, DriveStatus, Specify, WriteSpecial, ReadSpecial, ScanWildcard, SectorCountMask, SectorLengthShift, MinimumSectorSize, ScanTypeShift, ScanStepMask, CommandMask, ParameterCapacity.
- [x] Créer/modifier `src/RetroMediaLab.Chips/Controllers/Intel/FDC/8271/Constants/Intel8271.Constants.cs` : StateFormatVersion.
- [x] Créer/modifier `src/RetroMediaLab.Chips/Controllers/Intel/FDC/8271/Constants/Intel8271.Drive.Constants.cs` : OutputWriteEnable, OutputStep, OutputDirection, OutputLoadHead, OutputLowCurrent, InputTrackZero, InputReady0, InputWriteProtect, InputIndex, InputFault, InputReady1, LowCurrentTrack, MaximumRecalibrateSteps, Drive0Select, Drive1Select, OptionalOutput, DriveSelectMask, DriveCount, BadTracksPerDrive.
- [x] Créer/modifier `src/RetroMediaLab.Chips/Controllers/Intel/FDC/8271/Constants/Intel8271.ErrorCode.Constants.cs` : LateDma, ClockError, IdCrc, DataCrc, NotReady, WriteProtected, TrackZeroNotFound, WriteFault, NotFound, DeletedDataFound, ScanEqual, ScanNotEqual, CrcInitial, CrcPolynomial.
- [x] Créer/modifier `src/RetroMediaLab.Chips/Controllers/Intel/FDC/8271/Constants/Intel8271.Format.Constants.cs` : FormatFill, FmSyncBytes, Gap2Bytes, GapFill, FormatIdSize.
- [x] Créer/modifier `src/RetroMediaLab.Chips/Controllers/Intel/FDC/8271/Constants/Intel8271.Register.Constants.cs` : StepRate, SettleTime, LoadUnload, BadTrack00, BadTrack01, Track0, ScanCountLow, ScanCountHigh, Mode, BadTrack10, BadTrack11, Track1, DriveInput, DriveOutput, ScanSector, ModeFixed, NonDmaMode, SingleActuator, RegisterMask, SpecialRegisterMask.
- [x] Créer/modifier `src/RetroMediaLab.Chips/Controllers/Intel/FDC/8271/Constants/Intel8271.Serial.Constants.cs` : NormalDataMark, DeletedDataMark, BitsPerByte, IdAddressMark, IndexAddressMark, AddressMarkClocks, IndexMarkClocks, FmBitsPerWord, NormalClocks, SynchronizationZeroBits, CrcByteCount, SectorSearchIndexLimit, MaximumTrackRetries.
- [x] Créer/modifier `src/RetroMediaLab.Chips/Controllers/Intel/FDC/8271/Constants/Intel8271.Status.Constants.cs` : Busy, CommandFull, ParameterFull, ResultFull, Interrupt, NonDma.
- [x] Créer/modifier `src/RetroMediaLab.Chips/Controllers/Intel/FDC/8271/Constants/Intel8271.Timing.Constants.cs` : ChipCyclesPerHalfBit, WriteGateDelayMicroseconds, ChipCyclesPerBit, DirectionSetupMicroseconds, StepPulseMicroseconds, MicrosecondsPerSecond, FmBytesPerSecond, DefaultOwnerClock, MiniClock, StandardClock, ChipCyclesPerByte, DmaDeadlineChipCycles, ChipCyclesPerMillisecond, HeadLoadUnitMilliseconds, MillisecondsPerSecond, UnloadForever, DefaultStepRate, DefaultSettleTime, DefaultLoadUnload, PercentageScale.
- [x] Créer/modifier `src/RetroMediaLab.Chips/Controllers/Intel/FDC/8271/Contracts/Intel8271.State.cs` : déplacer le contenu existant sans modifier le type ni le namespace.
- [x] Créer/modifier `src/RetroMediaLab.Chips/Controllers/Intel/FDC/8271/Enums/Intel8271.Phase.cs` : déplacer le contenu existant sans modifier le type ni le namespace.
- [x] Créer/modifier `src/RetroMediaLab.Chips/Controllers/Intel/FDC/8271/Enums/Intel8271.Serial.Phase.cs` : déplacer le contenu existant sans modifier le type ni le namespace.
- [x] Créer/modifier `src/RetroMediaLab.Chips/Controllers/Intel/FDC/8271/Enums/Intel8271.Serial.Write.Phase.cs` : déplacer le contenu existant sans modifier le type ni le namespace.
- [x] Créer/modifier `src/RetroMediaLab.Chips/Controllers/Intel/FDC/8271/Functions/Encoding/Intel8271.Encoding.FM.Functions.cs` : EncodeFmWord.
- [x] Créer/modifier `src/RetroMediaLab.Chips/Controllers/Intel/FDC/8271/Functions/ErrorCode/Intel8271.ErrorCode.Crc.Functions.cs` : CrcByte.
- [x] Créer/modifier `src/RetroMediaLab.Chips/Controllers/Intel/FDC/8271/Interfaces/IIntel8271.cs` : déplacer le contenu existant sans modifier le type ni le namespace.
- [x] Créer/modifier `src/RetroMediaLab.Chips/Controllers/Intel/FDC/8271/Services/Bus/Intel8271.Bus.Buffer.cs` : _commandPending, _parameterPending, _bufferedCommand, _bufferedParameter, _registerClockFraction, BufferBusWrite, TickBusBuffers.
- [x] Créer/modifier `src/RetroMediaLab.Chips/Controllers/Intel/FDC/8271/Services/Bus/Intel8271.Bus.cs` : _busReading, _busWriting, _busSelected, _busDack, _busRegister, _busWriteValue, BusData, SetBus, ResetBus.
- [x] Créer/modifier `src/RetroMediaLab.Chips/Controllers/Intel/FDC/8271/Services/Bus/Intel8271.Bus.Read.cs` : ReadBus.
- [x] Créer/modifier `src/RetroMediaLab.Chips/Controllers/Intel/FDC/8271/Services/Bus/Intel8271.Bus.Write.cs` : WriteBus.
- [x] Créer/modifier `src/RetroMediaLab.Chips/Controllers/Intel/FDC/8271/Services/Clock/Intel8271.Clock.Advance.cs` : AdvanceTo, Tick, TickCore.
- [x] Créer/modifier `src/RetroMediaLab.Chips/Controllers/Intel/FDC/8271/Services/Clock/Intel8271.Clock.cs` : _inputClockCount, GroupSerialReadClocks, InputClockFrequency, ControllerClockFrequency, InputClockCount.
- [x] Créer/modifier `src/RetroMediaLab.Chips/Controllers/Intel/FDC/8271/Services/Clock/Intel8271.Clock.Event.cs` : _publishedClockEvent, NextClockEventChanged, NextClockEvent, PublishClockEvent.
- [x] Créer/modifier `src/RetroMediaLab.Chips/Controllers/Intel/FDC/8271/Services/Clock/Intel8271.Clock.Serial.cs` : SerialReadClocksToEvent, AdvanceQuietSerialReadClocks.
- [x] Créer/modifier `src/RetroMediaLab.Chips/Controllers/Intel/FDC/8271/Services/Commands/Intel8271.Command.cs` : Command, AcceptCommand, _parameters, _command, _parameterCount, _requiredParameters.
- [x] Créer/modifier `src/RetroMediaLab.Chips/Controllers/Intel/FDC/8271/Services/Commands/Intel8271.Command.Execute.cs` : BeginCommand, Positioned.
- [x] Créer/modifier `src/RetroMediaLab.Chips/Controllers/Intel/FDC/8271/Services/Commands/Intel8271.Command.Result.cs` : _result, _deletedResult, Complete.
- [x] Créer/modifier `src/RetroMediaLab.Chips/Controllers/Intel/FDC/8271/Services/Control/Intel8271.Control.cs` : _phase, SetPhase, Active.
- [x] Créer/modifier `src/RetroMediaLab.Chips/Controllers/Intel/FDC/8271/Services/Control/Intel8271.Control.Reset.cs` : _resetAsserted, ResetAsserted, Reset, SetReset.
- [x] Créer/modifier `src/RetroMediaLab.Chips/Controllers/Intel/FDC/8271/Services/Dma/Intel8271.Dma.cs` : _transferDeadlineTicks, _dataRequest, _awaitingData, Drq.
- [x] Créer/modifier `src/RetroMediaLab.Chips/Controllers/Intel/FDC/8271/Services/Dma/Intel8271.Dma.Request.cs` : AcknowledgeData, SerialRequest.
- [x] Créer/modifier `src/RetroMediaLab.Chips/Controllers/Intel/FDC/8271/Services/Drives/Intel8271.Drive.cs` : _tracks, _physicalTracks, ValidateDrive.
- [x] Créer/modifier `src/RetroMediaLab.Chips/Controllers/Intel/FDC/8271/Services/Drives/Intel8271.Drive.Input.cs` : _readyInputs, _protectInputs, _trackZeroInputs, _indexInputs, _faultInputs, _notReadyLatched, SetReady, SetWriteProtected, SetWriteFault, SetTrackZero, SetIndex.
- [x] Créer/modifier `src/RetroMediaLab.Chips/Controllers/Intel/FDC/8271/Services/Drives/Intel8271.Drive.Output.cs` : _driveOutput, DriveSignalsChanged, PublishDriveControl, DriveControl, Motor, Reading, Writing, SetDriveOutput, UnloadHead.
- [x] Créer/modifier `src/RetroMediaLab.Chips/Controllers/Intel/FDC/8271/Services/Drives/Intel8271.Drive.Selection.cs` : _drive, SetActiveDrive, ActiveDrive, SelectCommandDrive.
- [x] Créer/modifier `src/RetroMediaLab.Chips/Controllers/Intel/FDC/8271/Services/Drives/Intel8271.Drive.Statistics.cs` : _seekSteps, _readBytes, _writtenBytes, SeekSteps, ReadBytes, WrittenBytes.
- [x] Créer/modifier `src/RetroMediaLab.Chips/Controllers/Intel/FDC/8271/Services/Drives/Intel8271.Drive.Status.cs` : Ready, WriteProtected, TrackZero, IndexAsserted, IsWriteCommand, SampleReady, CheckDrive, Faulted, DriveInputs.
- [x] Créer/modifier `src/RetroMediaLab.Chips/Controllers/Intel/FDC/8271/Services/Formatting/Intel8271.Format.cs` : SizeCode, StartSerialFormat.
- [x] Créer/modifier `src/RetroMediaLab.Chips/Controllers/Intel/FDC/8271/Services/Formatting/Intel8271.Format.Index.cs` : _unloadCount, OnIndexPulse, BeginFormatAtIndex, FormatEndIndex.
- [x] Créer/modifier `src/RetroMediaLab.Chips/Controllers/Intel/FDC/8271/Services/Intel8271.cs` : _clock, _chipClock, Intel8271.
- [x] Créer/modifier `src/RetroMediaLab.Chips/Controllers/Intel/FDC/8271/Services/Interrupts/Intel8271.Interrupt.cs` : _status, Nmi, NmiChanged, SetStatus.
- [x] Créer/modifier `src/RetroMediaLab.Chips/Controllers/Intel/FDC/8271/Services/Registers/Intel8271.Register.cs` : _special, _data, _mode, _offset, _buffer.
- [x] Créer/modifier `src/RetroMediaLab.Chips/Controllers/Intel/FDC/8271/Services/Registers/Intel8271.Register.Read.cs` : Read.
- [x] Créer/modifier `src/RetroMediaLab.Chips/Controllers/Intel/FDC/8271/Services/Registers/Intel8271.Register.Special.cs` : Specify, ReadSpecial, WriteSpecial.
- [x] Créer/modifier `src/RetroMediaLab.Chips/Controllers/Intel/FDC/8271/Services/Registers/Intel8271.Register.Write.cs` : Write, WriteRegister.
- [x] Créer/modifier `src/RetroMediaLab.Chips/Controllers/Intel/FDC/8271/Services/Scan/Intel8271.Scan.Compare.cs` : CompareScanByte.
- [x] Créer/modifier `src/RetroMediaLab.Chips/Controllers/Intel/FDC/8271/Services/Scan/Intel8271.Scan.cs` : _scanMatches, _scanEqual, _scanFieldOffset, _scanResult, BeginScan, ResetScanSector, UpdateScanCount.
- [x] Créer/modifier `src/RetroMediaLab.Chips/Controllers/Intel/FDC/8271/Services/Seeking/Intel8271.Seek.Completion.cs` : FinishSeek, AdvancePositioning.
- [x] Créer/modifier `src/RetroMediaLab.Chips/Controllers/Intel/FDC/8271/Services/Seeking/Intel8271.Seek.cs` : _externalCount, _recalibrating, _didStep, _seekRemaining, _seekTarget, _seekDirection, SetCount, BeginPositioning, SeekFinished.
- [x] Créer/modifier `src/RetroMediaLab.Chips/Controllers/Intel/FDC/8271/Services/Seeking/Intel8271.Seek.Step.cs` : MovePhysicalTrack, StepDrive, RaiseStep.
- [x] Créer/modifier `src/RetroMediaLab.Chips/Controllers/Intel/FDC/8271/Services/Serial/Read/Intel8271.Serial.Read.AddressMark.cs` : IsAddressMark, SerialAddressMark.
- [x] Créer/modifier `src/RetroMediaLab.Chips/Controllers/Intel/FDC/8271/Services/Serial/Read/Intel8271.Serial.Read.Bit.cs` : SetUnseparatedData, TickSerialRead, ReceiveFmBit.
- [x] Créer/modifier `src/RetroMediaLab.Chips/Controllers/Intel/FDC/8271/Services/Serial/Read/Intel8271.Serial.Read.Byte.cs` : SerialByte.
- [x] Créer/modifier `src/RetroMediaLab.Chips/Controllers/Intel/FDC/8271/Services/Serial/Read/Intel8271.Serial.Read.cs` : _serialPhase, _readDataLevel, _clockWindow, _phaseLockedSeparator, _previousPulseWasClock, _readPulseSeen, _separatorSynchronized, _ploClockLevel, _readPulseGap, _readFullCellRun, _clockPulse, _dataPulse, _serialClockStarted, _serialFraction, _serialDataShift, _serialClockShift, _serialBits, _serialZeroBits, _serialSyncArmed, _inSync, _serialHeader, _serialFieldOffset, _serialCrc, _serialPayloadOffset, _serialSkipData, _serialIndexCount, _serialRequestTicks, _seekRetryCount, InSync, SerialReading, SetDataWindow, SetPhaseLockedSeparator, ResetSerialRead, StopSerialRead, StartSerialRead.
- [x] Créer/modifier `src/RetroMediaLab.Chips/Controllers/Intel/FDC/8271/Services/Serial/Read/Intel8271.Serial.Read.Search.cs` : _sector, _remaining, _sectorSize, SerialIndexPulse, SearchSerial, SerialNextSector.
- [x] Créer/modifier `src/RetroMediaLab.Chips/Controllers/Intel/FDC/8271/Services/Serial/Write/Intel8271.Serial.Write.Bit.cs` : _writeHalfBit, _writeHalfDelay, _writeFraction, _writePulseAge, TickSerialWrite.
- [x] Créer/modifier `src/RetroMediaLab.Chips/Controllers/Intel/FDC/8271/Services/Serial/Write/Intel8271.Serial.Write.cs` : _writePhase, _writeGapBits, _writeData, _writeGateDelayCycles, _writeStopping, _writeFinishRequested, _writeFinishingFormat, WriteData, WriteDataChanged, SetWriteData, ResetSerialWrite.
- [x] Créer/modifier `src/RetroMediaLab.Chips/Controllers/Intel/FDC/8271/Services/Serial/Write/Intel8271.Serial.Write.Sector.cs` : _writeLatch, _writeLatchFull, BeginSectorWrite, CaptureSerialWrite, RequestSerialWrite, ConsumeSerialWrite, FinishSerialWrite.
- [x] Créer/modifier `src/RetroMediaLab.Chips/Controllers/Intel/FDC/8271/Services/Serial/Write/Intel8271.Serial.Write.Word.cs` : _writeRun, _writeWord, _writeCrc, _writeFieldOffset, QueueWriteWord, QueueCrcData, NextWriteRun, LoadSerialWriteWord.
- [x] Créer/modifier `src/RetroMediaLab.Chips/Controllers/Intel/FDC/8271/Services/State/Intel8271.State.Capture.cs` : CaptureState.
- [x] Créer/modifier `src/RetroMediaLab.Chips/Controllers/Intel/FDC/8271/Services/State/Intel8271.State.Restore.cs` : RestoreState.
- [x] Créer/modifier `src/RetroMediaLab.Chips/Controllers/Intel/FDC/8271/Services/Timing/Intel8271.Timing.cs` : _delay, _stepTicks, _settleTicks, _loadTicks, UpdateTiming, TimingTicks.
- [x] Créer/modifier `src/RetroMediaLab.Chips/Controllers/Intel/FDC/8271/Services/Timing/Intel8271.Timing.Mechanical.cs` : _mechanicalSpeedPercent, MechanicalSpeedPercent, MechanicalDelay.
- [x] Supprimer `src/RetroMediaLab.Chips/Controllers/Intel/FDC/8271/Constants/Intel8271Constants.cs` après répartition complète.
- [x] Supprimer `src/RetroMediaLab.Chips/Controllers/Intel/FDC/8271/Contracts/Intel8271State.cs` après répartition complète.
- [x] Supprimer `src/RetroMediaLab.Chips/Controllers/Intel/FDC/8271/Enums/Intel8271Phase.cs` après répartition complète.
- [x] Supprimer `src/RetroMediaLab.Chips/Controllers/Intel/FDC/8271/Enums/Intel8271SerialPhase.cs` après répartition complète.
- [x] Supprimer `src/RetroMediaLab.Chips/Controllers/Intel/FDC/8271/Enums/Intel8271WritePhase.cs` après répartition complète.
- [x] Supprimer `src/RetroMediaLab.Chips/Controllers/Intel/FDC/8271/Services/Intel8271.Bus.cs` après répartition complète.
- [x] Supprimer `src/RetroMediaLab.Chips/Controllers/Intel/FDC/8271/Services/Intel8271.Clock.cs` après répartition complète.
- [x] Supprimer `src/RetroMediaLab.Chips/Controllers/Intel/FDC/8271/Services/Intel8271.Commands.cs` après répartition complète.
- [x] Supprimer `src/RetroMediaLab.Chips/Controllers/Intel/FDC/8271/Services/Intel8271.Crc.cs` après répartition complète.
- [x] Supprimer `src/RetroMediaLab.Chips/Controllers/Intel/FDC/8271/Services/Intel8271.DriveSignals.cs` après répartition complète.
- [x] Supprimer `src/RetroMediaLab.Chips/Controllers/Intel/FDC/8271/Services/Intel8271.Registers.cs` après répartition complète.
- [x] Supprimer `src/RetroMediaLab.Chips/Controllers/Intel/FDC/8271/Services/Intel8271.Scan.cs` après répartition complète.
- [x] Supprimer `src/RetroMediaLab.Chips/Controllers/Intel/FDC/8271/Services/Intel8271.SerialRead.cs` après répartition complète.
- [x] Supprimer `src/RetroMediaLab.Chips/Controllers/Intel/FDC/8271/Services/Intel8271.SerialWrite.cs` après répartition complète.
- [x] Supprimer `src/RetroMediaLab.Chips/Controllers/Intel/FDC/8271/Services/Intel8271.State.cs` après répartition complète.

- [x] Validation groupée
  - [x] Modifier `artifacts/intel8271-reorganization/tool/Tool.csproj` et `Program.cs` pour comparer l'IL normalisé des méthodes avant/après, puis écrire `results/il-check.json` : vérifier l'origine de l'écart Debug observé sur l'écriture.
  - [x] Modifier `artifacts/intel8271-reorganization/bench/Program.cs` pour autoriser le seul scénario écriture ; écrire `results/write-check-*.jsonl` pour une vérification A/B/B/A ciblée de cet écart, sans nouvelle campagne générale.
  - [x] Modifier `artifacts/intel8271-reorganization/bench/Program.cs` : passer de 200 000 à 2 000 000 itérations pour stabiliser les lots trop courts ; conserver la série préliminaire dans `results/preliminary/` et écrire la série finale A/B/B/A dans `results/`.
  - [x] Créer `artifacts/intel8271-reorganization/results/` : tests 8271 des projets Chips et intégration Debug/Release, compilation ciblée Acorn, contrôle des corps et membres inchangés, mesures A/B/B/A.
  - [x] Modifier `docs/chips/Controllers/Intel8271.md` pour décrire l'organisation définitive et ce document pour conserver les résultats.
- [x] Nettoyage
  - [x] Supprimer `artifacts/intel8271-reorganization/tool`, `bench`, `before-Debug`, `before-Release`, `after-Debug`, `after-Release` et scripts temporaires ; conserver inventaire, contrôles et résultats.
  - [x] Modifier ce document avec la clôture, sans correction matérielle, optimisation ni commit automatique.





## Réalisation et périmètre

Réorganisation uniquement : 17 fichiers initiaux répartis en 63 fichiers, sans fichier artificiellement vide. Constantes réparties par fonction dans une même classe statique partial. `Intel8271` reste sealed partial ; champs rapprochés de leurs responsabilités, méthodes déplacées entières, sans nouvelle méthode, couche ni allocation. CRC et encodage FM résident sous Functions, en gardant la classe partielle et son namespace pour préserver leurs accès privés.

Les types publics et namespaces restent identiques : les nouveaux noms concernent les fichiers. Interface, enums et contrat d'état ont uniquement changé de chemin/nom de fichier. Le format/version d'état et les corps CaptureState/RestoreState sont conservés.

Le contrôle Roslyn compare 360 membres (constantes, champs, propriétés, événements, méthodes, constructeur) : mêmes tokens, hors espaces/commentaires. L'IL normalisé de 132 méthodes hors constructeur est identique dans chaque build. Le constructeur diffère uniquement par l'ordre des initialisations de champs indépendants, dû à la répartition des partials ; mêmes initialisations et allocations. Inventaire et contrôles : `artifacts/intel8271-reorganization/results/member-map.json`, `structure-check.json`, `il-check.json`.

## Validation

| Vérification | Debug | Release |
|---|---:|---:|
| Tests propres à la puce 8271 | 168/168 | 168/168 |
| Tests intégrés 8271 et raccordement Acorn | 153/153 | 153/153 |
| Compilation ciblée Acorn | 0 erreur, 0 avertissement | 0 erreur, 0 avertissement |

Tests existants uniquement : bus et registres, échéances et avancement groupé, positionnement et broches, FM/CRC lecture/écriture/formatage, DMA/non-DMA et états en cours de transfert ; raccordement aux pistes physiques, interruptions d'écriture et lecteurs Acorn. Aucun attendu modifié. Les assemblies de tests intégrés existantes ont été réutilisées avec Chips et Acorn actualisés : aucune recompilation des 24 modules.

## Performances intrinsèques

Comparaison contemporaine A/B/B/A en processus séparés, Debug normal et Release, tiered compilation/PGO désactivés. Chaque passage : une répétition de chauffe, puis sept répétitions de 2 000 000 itérations. Valeurs ci-dessous : moyenne des deux médianes de chaque version, en ns/itération ; inférieur = meilleur. Min/max des répétitions et journaux bruts conservés dans `results/`. Les premiers lots de 200 000 itérations, trop dispersés, restent dans `results/preliminary/` et sont exclus de ce tableau.

Les scénarios mesurent Tick inactif, Tick en recherche FM avec impulsions d'entrée, Tick d'écriture avec acquittement DRQ, transaction bus WriteBus/Tick/ReadBus, puis AdvanceTo de 32 périodes avec lecture d'échéance au repos. Ils ne représentent pas des FPS ni le débit d'une machine complète. États complets et empreintes des notifications/broches identiques avant/après pour chaque scénario et entre builds.

| Scénario | Debug avant → après | Écart du coût | Release avant → après | Écart du coût |
|---|---:|---:|---:|---:|
| idle-tick | 24,345 → 24,972 | +2,57 % | 5,562 → 5,592 | +0,52 % |
| serial-read-tick | 87,610 → 89,881 | +2,59 % | 20,272 → 19,432 | -4,14 % |
| serial-write-tick | 61,176 → 64,493 | +5,42 % | 12,700 → 12,121 | -4,55 % |
| bus-transaction | 209,525 → 207,933 | -0,76 % | 35,540 → 34,195 | -3,79 % |
| event-advance | 41,223 → 40,849 | -0,91 % | 8,813 → 9,008 | +2,22 % |

L'écriture Debug présentait +5,42 % dans cette série. Vérification ciblée supplémentaire A/B/B/A, même charge : **65,428 → 65,480 ns/itération (+0,08 %)**, contre 61,176 → 64,493 initialement. Ce surcoût initial ne se reproduit pas ; aucune méthode ni appel supplémentaire n'a été introduit. Les petits écarts restants se situent dans les plages observées ; aucune régression reproductible n'a été mise en évidence. Ce découpage ne revendique aucune optimisation ni gain garanti.

Référence fonctionnelle et performances conservées. Aucun benchmark de jeu demandé ou lancé, aucune correction matérielle, aucune optimisation, aucun test permanent ajouté et aucun commit automatique.
