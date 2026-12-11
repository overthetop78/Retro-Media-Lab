# NEC UPD765 : reorganisation structurelle

- [x] Preparation
  - [x] Creer artifacts/upd765-reorganisation/tool/Tool.csproj et Program.cs : inventaire syntaxique des membres existants avec Roslyn.
  - [x] Creer artifacts/upd765-reorganisation/results/members-before.json : reference des contenus avant deplacement.
- [x] Decoupage et classement des fichiers
  - [x] Creer `src/RetroMediaLab.Chips/Controllers/NEC/FDC/UPD765/Constants/Upd765.Timing.Constants.cs` : deplacer RegisterClocks, StandbyHoldClocks, StandbyRecoveryClocks, SenseSampleClocks, StepRateClocksPerUnit, UnitSelectSetupClocks, SeekDirectionSetupClocks, DirectionStepSetupClocks, StepPulseClocks, DirectionHoldClocks, UnitSelectHoldClocks, SeekPreparationClocks, FaultResetClocks, ReferenceClockHz, ReadyPollClocks, ReadyPollUnitClocks, HeadUnloadMillisecondsPerUnit, HeadLoadMillisecondsPerUnit, MillisecondsPerSecond, RevolutionsPerSecond, SearchRevolutions, MicrosecondsPerSecond, RegisterMicroseconds, HalfClocksPerClock, WriteSignalDelayHalfClocks, IndexSkipClocks, CmosIndexSkipClocks, UnitResponseClocks, CmosUnitResponseClocks sans modifier le contenu.
  - [x] Creer `src/RetroMediaLab.Chips/Controllers/NEC/FDC/UPD765/Constants/Upd765.Format.Constants.cs` : deplacer IdFieldBytes, MfmGap, FmGap, Gap2FmBytes, Gap2MfmBytes, LeadFmBytes, LeadMfmBytes, Gap1FmBytes, Gap1MfmBytes, WriteTailBytes, ReadBlankFmBytes, ReadBlankMfmBytes, FormatCommandBytes, GapParameter, FormatSizeParameter, FormatCountParameter, FormatGapParameter, FormatFillParameter, IdentifierBytes, IdentifierCylinderOffset, IdentifierHeadOffset, IdentifierRecordOffset, IdentifierSizeOffset, FormatLeadFmBytes, FormatLeadMfmBytes, FormatAfterIdFmBytes, FormatAfterIdMfmBytes, FormatHeaderFmBytes, FormatHeaderMfmBytes sans modifier le contenu.
  - [x] Creer `src/RetroMediaLab.Chips/Controllers/NEC/FDC/UPD765/Constants/Upd765.ErrorCode.Constants.cs` : deplacer MissingDataMark, MissingAddressMark, WriteProtected, NoData, Overrun, DataError, EndOfCylinder, BadCylinder, WrongCylinder, DataFieldError, ControlMark, CrcBytes, CrcHighBit, CrcPolynomial, CrcFoldNibbleShift, CrcFoldHighShift, CrcFoldMiddleShift, CrcInitial sans modifier le contenu.
  - [x] Creer `src/RetroMediaLab.Chips/Controllers/NEC/FDC/UPD765/Constants/Upd765.Serial.Constants.cs` : deplacer SyncFmBytes, SyncMfmBytes, BitsPerByte, EncodedCellsPerByte, LowBit, ClockLaneMask, DataLaneMask, PairMergeMask, NibbleMergeMask, ByteMask, MfmA1Word, MfmC2Word, MfmZeroWord, MfmSyncWords, SyncA1, SyncC2, IdAddressMark, DataAddressMark, DeletedAddressMark, IndexAddressMark, FmAddressClockLane, FmIndexClockLane, FmOrdinaryClock, FmAddressClock, FmIndexClock, RawClockBit, CellsPerDataBit, PrecompensationCloseCells, PrecompensationLookaheadCells sans modifier le contenu.
  - [x] Creer `src/RetroMediaLab.Chips/Controllers/NEC/FDC/UPD765/Constants/Upd765.Drive.Constants.cs` : deplacer LowCurrentCylinder, DriveCount, AllDrivesMask, UnitMask, HeadMask, UnitHeadMask, TwoSidedPin, TrackZeroPin, ReadyPin, WriteProtectedPin, FaultPin, StatusPinsMask, RecalibrationSteps, CmosRecalibrationSteps, StepRateShift, StepRateUnits, HeadUnloadMask, HeadUnloadUnits, HeadLoadShift, HeadLoadUnits, TowardCylinderZero, AwayFromCylinderZero, DriveCommandBytes sans modifier le contenu.
  - [x] Creer `src/RetroMediaLab.Chips/Controllers/NEC/FDC/UPD765/Constants/Upd765.Status.Constants.cs` : deplacer NotReady, EquipmentCheck, SeekEnd, Abnormal, InvalidCommand, ReadyChanged, RequestForMaster, DataToHost, NonDmaExecution, ControllerBusy sans modifier le contenu.
  - [x] Creer `src/RetroMediaLab.Chips/Controllers/NEC/FDC/UPD765/Constants/Upd765.Bus.Constants.cs` : deplacer NonDma, OpenBus sans modifier le contenu.
  - [x] Creer `src/RetroMediaLab.Chips/Controllers/NEC/FDC/UPD765/Constants/Upd765.Command.Constants.cs` : deplacer CommandMask, MultiTrack, Mfm, SkipDeleted, VersionB, Version72065B, ScanNotSatisfied, ScanEqualHit, ScanMask, FirstSectorNumber, CommandBytes, SpecifyCommandBytes, SingleCommandBytes, SpecifyRatesParameter, SpecifyLoadParameter, SeekCylinderParameter, ResultBytes, UnitParameter, CylinderParameter, HeadParameter, RecordParameter, SizeParameter, EndParameter, LengthParameter, MinimumSectorBytes, MaximumSizeCode, MaximumSectorNumber sans modifier le contenu.
  - [x] Creer `src/RetroMediaLab.Chips/Controllers/NEC/FDC/UPD765/Services/Bus/Upd765.Bus.cs` : deplacer _resetAsserted, _busReading, _busWriting, _busDma, _busDataRegister, _busWriteValue, _busReadValue, _busReadOffset, _busReadAccess, BusData, SetBus, SetReset, BeginBusRead, CompleteBusRead, ResetBus sans modifier le contenu.
  - [x] Creer `src/RetroMediaLab.Chips/Controllers/NEC/FDC/UPD765/Services/Commands/Upd765.Command.cs` : deplacer _drivePreparationWaiting, CommandLength, ExecuteCommand, ExecuteSeek, BeginDataCommand, StartFaultReset, CompleteDrivePreparation, FinishData sans modifier le contenu.
  - [x] Creer `src/RetroMediaLab.Chips/Controllers/NEC/FDC/UPD765/Services/Upd765.cs` : deplacer _statusPins, _drives, _model, _clock, _registerTicks, _reader, _writer, _parameters, _results, _id, _formatId, _unload, _loaded, _readBytes, _writtenBytes, _phase, _serialPhase, _command, _rate, _parameterCount, _expected, _resultCount, _resultOffset, _unit, _head, _cylinder, _logicalHead, _record, _size, _delay, _mfmOutput, _request, _resultInterrupt, _irq, _tcPin, _terminalCount, _stickyDrq, _dmaSuppressed, _dmaAcknowledged, _dataLatch, _hostData, _hostDataReady, _offset, _hostOffset, _length, _hostLength, _dataError, _controlMark, _scanEqual, _scanSatisfied, _trackFields, _trackStatus1, _trackStatus2, _generation, Upd765 sans modifier le contenu.
  - [x] Creer `src/RetroMediaLab.Chips/Controllers/NEC/FDC/UPD765/Services/Signals/Upd765.Signal.Output.cs` : deplacer DriveSignalsChanged, SeekMode, Step, Direction, FaultResetStep, LowCurrentDirection, FaultResetChanged, FaultReset, InterruptChanged, DataRequestChanged, WriteDataChanged, WriteEnableChanged, Irq, Drq, Unit, Head, Mfm, Sync, LowCurrent, HeadLoaded, WriteEnable, WriteData, Active, Writing, Reading sans modifier le contenu.
  - [x] Creer `src/RetroMediaLab.Chips/Controllers/NEC/FDC/UPD765/Services/Commands/Upd765.Command.State.cs` : deplacer WriteCommand sans modifier le contenu.
  - [x] Creer `src/RetroMediaLab.Chips/Controllers/NEC/FDC/UPD765/Services/Formatting/Upd765.Format.State.cs` : deplacer Formatting sans modifier le contenu.
  - [x] Creer `src/RetroMediaLab.Chips/Controllers/NEC/FDC/UPD765/Services/Scan/Upd765.Scan.State.cs` : deplacer Scanning sans modifier le contenu.
  - [x] Creer `src/RetroMediaLab.Chips/Controllers/NEC/FDC/UPD765/Services/Drives/Upd765.Drive.Statistics.cs` : deplacer ReadBytes, WrittenBytes, CheckedUnit sans modifier le contenu.
  - [x] Creer `src/RetroMediaLab.Chips/Controllers/NEC/FDC/UPD765/Services/Timing/Upd765.Timing.Rate.cs` : deplacer ByteTicks, DataRate sans modifier le contenu.
  - [x] Creer `src/RetroMediaLab.Chips/Controllers/NEC/FDC/UPD765/Services/Timing/Upd765.Timing.Event.cs` : deplacer NextEventTicks sans modifier le contenu.
  - [x] Creer `src/RetroMediaLab.Chips/Controllers/NEC/FDC/UPD765/Services/Control/Upd765.Control.Reset.cs` : deplacer Reset sans modifier le contenu.
  - [x] Creer `src/RetroMediaLab.Chips/Controllers/NEC/FDC/UPD765/Services/Registers/Upd765.Register.Status.cs` : deplacer ReadMainStatus sans modifier le contenu.
  - [x] Creer `src/RetroMediaLab.Chips/Controllers/NEC/FDC/UPD765/Services/Registers/Upd765.Register.Read.cs` : deplacer ReadFifo sans modifier le contenu.
  - [x] Creer `src/RetroMediaLab.Chips/Controllers/NEC/FDC/UPD765/Services/Registers/Upd765.Register.Write.cs` : deplacer WriteFifo sans modifier le contenu.
  - [x] Creer `src/RetroMediaLab.Chips/Controllers/NEC/FDC/UPD765/Services/Dma/Upd765.Dma.Read.cs` : deplacer ReadDma sans modifier le contenu.
  - [x] Creer `src/RetroMediaLab.Chips/Controllers/NEC/FDC/UPD765/Services/Dma/Upd765.Dma.Write.cs` : deplacer WriteDma sans modifier le contenu.
  - [x] Creer `src/RetroMediaLab.Chips/Controllers/NEC/FDC/UPD765/Services/Dma/Upd765.Dma.Terminal.Count.cs` : deplacer SetTerminalCount sans modifier le contenu.
  - [x] Creer `src/RetroMediaLab.Chips/Controllers/NEC/FDC/UPD765/Services/Timing/Upd765.Timing.Advance.cs` : deplacer Advance sans modifier le contenu.
  - [x] Creer `src/RetroMediaLab.Chips/Controllers/NEC/FDC/UPD765/Services/Commands/Upd765.Command.Result.cs` : deplacer Result sans modifier le contenu.
  - [x] Creer `src/RetroMediaLab.Chips/Controllers/NEC/FDC/UPD765/Services/Dma/Upd765.Dma.Request.cs` : deplacer SetRequest, AcknowledgeDma sans modifier le contenu.
  - [x] Creer `src/RetroMediaLab.Chips/Controllers/NEC/FDC/UPD765/Services/Interrupts/Upd765.Interrupt.cs` : deplacer UpdateInterrupt sans modifier le contenu.
  - [x] Creer `src/RetroMediaLab.Chips/Controllers/NEC/FDC/UPD765/Services/Drives/Upd765.Drive.Status.cs` : deplacer Ready sans modifier le contenu.
  - [x] Creer `src/RetroMediaLab.Chips/Controllers/NEC/FDC/UPD765/Services/Formatting/Upd765.Format.cs` : deplacer BeginFormat, RequestFormatWord sans modifier le contenu.
  - [x] Creer `src/RetroMediaLab.Chips/Controllers/NEC/FDC/UPD765/Services/Power/Upd765.Power.cs` : deplacer _powerState, _powerDelay, PowerState, PowerClockStopped, WriteAuxiliaryCommand, ResetPower sans modifier le contenu.
  - [x] Creer `src/RetroMediaLab.Chips/Controllers/NEC/FDC/UPD765/Services/Serial/Write/Upd765.Write.Precompensation.cs` : deplacer Precompensation, Preshift0, Preshift1, PrecompensationChanged, PreviewNextWriteWord, Mark sans modifier le contenu.
  - [x] Creer `src/RetroMediaLab.Chips/Controllers/NEC/FDC/UPD765/Services/Serial/Read/Upd765.Read.cs` : deplacer _syncGapCells, _indexCount, _idOffset, _crcOffset, _readCrc, _fieldClocksValid, _sawId, _skipField, _wrongCylinder, SearchSector, MarkCrc, ReceiveSerialByte, IdentifierReceived sans modifier le contenu.
  - [x] Creer `src/RetroMediaLab.Chips/Controllers/NEC/FDC/UPD765/Services/Serial/Write/Upd765.Write.cs` : deplacer _writePhase, _writeGapCells, _writeCount, _writeCrc, _writeClockPin, _writtenDataWord, _closeAfterWord, GapByte, SyncBytes, Gap2Bytes, BeginWriteField, SetWritePhase, QueueWord, RepeatWord, StartWriteCrc, RequestWriteWord, CompleteWriteWord sans modifier le contenu.
  - [x] Creer `src/RetroMediaLab.Chips/Controllers/NEC/FDC/UPD765/Services/Signals/Upd765.Signal.Input.cs` : deplacer _faultReset, _indexPin, _indexSkipClocks, SetFaultReset, SetIndex, SetReadSignals, SetWriteClock sans modifier le contenu.
  - [x] Creer `src/RetroMediaLab.Chips/Controllers/NEC/FDC/UPD765/Services/Transfers/Upd765.Transfer.cs` : deplacer ConsumeRead, ConsumeWrite, Overrun, FinishSector, NextSearchGapBytes, AdvanceSectorAddress sans modifier le contenu.
  - [x] Creer `src/RetroMediaLab.Chips/Controllers/NEC/FDC/UPD765/Functions/ErrorCode/Upd765.ErrorCode.Crc.Functions.cs` : deplacer AddBit, Add sans modifier le contenu.
  - [x] Creer `src/RetroMediaLab.Chips/Controllers/NEC/FDC/UPD765/Services/Drives/Control/Upd765.Drive.Control.cs` : deplacer _boardClock, _controllerClock, _recalibrationLimit, _unitResponseClocks, _statusPins, _step, _cylinders, _targets, _heads, _seeking, _recalibrating, _ready, _remaining, _delay, _interrupts, _stepUnits, _busyMask, _seekingMask, _irq, _specified, _resetPolling, _pollClockUnits, _resetGeneration, Upd765DriveControl, InterruptChanged, Irq, BusyMask, NonDma, HeadLoadTicks, HeadUnloadTicks, PresentCylinder, DriveStatusCompleted sans modifier le contenu.
  - [x] Creer `src/RetroMediaLab.Chips/Controllers/NEC/FDC/UPD765/Services/Drives/Control/Upd765.Drive.Control.Timing.cs` : deplacer NextEventTicks, Advance, ClockTicks sans modifier le contenu.
  - [x] Creer `src/RetroMediaLab.Chips/Controllers/NEC/FDC/UPD765/Services/Drives/Control/Upd765.Drive.Control.Reset.cs` : deplacer Reset, ReleaseReset sans modifier le contenu.
  - [x] Creer `src/RetroMediaLab.Chips/Controllers/NEC/FDC/UPD765/Services/Drives/Control/Upd765.Drive.Control.Specify.cs` : deplacer Specify sans modifier le contenu.
  - [x] Creer `src/RetroMediaLab.Chips/Controllers/NEC/FDC/UPD765/Services/Drives/Control/Upd765.Drive.Control.Status.cs` : deplacer SenseDriveStatus, Ready, TrackZero, CheckedUnit sans modifier le contenu.
  - [x] Creer `src/RetroMediaLab.Chips/Controllers/NEC/FDC/UPD765/Services/Drives/Seeking/Upd765.Drive.Seek.cs` : deplacer Seek, Recalibrate, Begin sans modifier le contenu.
  - [x] Creer `src/RetroMediaLab.Chips/Controllers/NEC/FDC/UPD765/Services/Drives/Control/Upd765.Drive.Control.Interrupt.cs` : deplacer TrySenseInterrupt, UpdateInterrupt sans modifier le contenu.
  - [x] Creer `src/RetroMediaLab.Chips/Controllers/NEC/FDC/UPD765/Services/Drives/Seeking/Upd765.Drive.Seek.Step.cs` : deplacer StepDrive sans modifier le contenu.
  - [x] Creer `src/RetroMediaLab.Chips/Controllers/NEC/FDC/UPD765/Services/Drives/Seeking/Upd765.Drive.Seek.Completion.cs` : deplacer Complete sans modifier le contenu.
  - [x] Creer `src/RetroMediaLab.Chips/Controllers/NEC/FDC/UPD765/Services/Drives/Polling/Upd765.Drive.Poll.Timing.cs` : deplacer Polling, PollPeriod, PollTicks sans modifier le contenu.
  - [x] Creer `src/RetroMediaLab.Chips/Controllers/NEC/FDC/UPD765/Services/Drives/Polling/Upd765.Drive.Poll.cs` : deplacer _pollingEnabled, _pollPending, _pollAfterReset, _pollUnit, _resetReadyReports, PollScanUnits, ReadyScanBusy, SeekPreparationDue, SenseSampleClocks, PollingEnabled, BeginReadyScan, SelectPollUnit, SamplePollUnit, NextPollUnit sans modifier le contenu.
  - [x] Creer `src/RetroMediaLab.Chips/Controllers/NEC/FDC/UPD765/Services/Drives/Control/Upd765.Drive.Control.Signals.cs` : deplacer _signalPhase, _signalDelay, _timeUnits, _signalUnit, _signalHead, _seekMode, _stepHigh, _direction, _sensePending, _senseUnitHead, _senseStatus, OutputsChanged, SignalsBusy, SelectedUnit, SelectedHead, SeekMode, Step, Direction, ControllerClocks, NextSignalTicks, ToBoardTicks, PreparationUnits, NextEventUnits, ResetDriveSignals, ScheduleSignal, StartDueDrive, NextDriveSignal sans modifier le contenu.
  - [x] Creer `src/RetroMediaLab.Chips/Controllers/NEC/FDC/UPD765/Services/Serial/Read/Upd765.Read.Channel.cs` : deplacer _doubleDensity, _windowKnown, _window, _readData, _pulse, _aligned, _previousData, _cells, _a1Run, _c2Run, _history, ByteReceived, DoubleDensity sans modifier le contenu.
  - [x] Creer `src/RetroMediaLab.Chips/Controllers/NEC/FDC/UPD765/Services/Serial/Read/Upd765.Read.Channel.Reset.cs` : deplacer Reset sans modifier le contenu.
  - [x] Creer `src/RetroMediaLab.Chips/Controllers/NEC/FDC/UPD765/Services/Serial/Read/Upd765.Read.Channel.Signals.cs` : deplacer SetInputs sans modifier le contenu.
  - [x] Creer `src/RetroMediaLab.Chips/Controllers/NEC/FDC/UPD765/Services/Serial/Read/Upd765.Read.Channel.Decode.cs` : deplacer ShiftCell, ValidClocks, IsAddressMark, DecodeData sans modifier le contenu.
  - [x] Creer `src/RetroMediaLab.Chips/Controllers/NEC/FDC/UPD765/Services/Serial/Read/Upd765.Read.Channel.Synchronization.cs` : deplacer Synchronize sans modifier le contenu.
  - [x] Creer `src/RetroMediaLab.Chips/Controllers/NEC/FDC/UPD765/Services/Serial/Write/Upd765.Write.Channel.cs` : deplacer _doubleDensity, _clock, _gate, _previousData, _queued, _queuedValue, _queuedKind, _word, _cells, _wordComplete, _outputPending, _outputBit, _outputAt, _fallPending, _fallAt, _halfClocks, _pulseDistance, _havePulse, WordRequested, WordCompleted, WriteDataChanged, WriteEnableChanged, PrecompensationChanged, PreviewNextWord, Precompensation, DoubleDensity, Gate, WriteEnable, WriteData, CrcEnabled, Crc, HalfClocks sans modifier le contenu.
  - [x] Creer `src/RetroMediaLab.Chips/Controllers/NEC/FDC/UPD765/Services/Serial/Write/Upd765.Write.Channel.Crc.cs` : deplacer CrcAtWordEnd, ResetCrc sans modifier le contenu.
  - [x] Creer `src/RetroMediaLab.Chips/Controllers/NEC/FDC/UPD765/Services/Serial/Write/Upd765.Write.Channel.Timing.cs` : deplacer NextEventClocks, Advance, AdvanceHalfClocks sans modifier le contenu.
  - [x] Creer `src/RetroMediaLab.Chips/Controllers/NEC/FDC/UPD765/Services/Serial/Write/Upd765.Write.Channel.Reset.cs` : deplacer Reset sans modifier le contenu.
  - [x] Creer `src/RetroMediaLab.Chips/Controllers/NEC/FDC/UPD765/Services/Serial/Write/Upd765.Write.Channel.Queue.cs` : deplacer TryQueue, LoadWord sans modifier le contenu.
  - [x] Creer `src/RetroMediaLab.Chips/Controllers/NEC/FDC/UPD765/Services/Serial/Write/Upd765.Write.Channel.Signals.cs` : deplacer SetGate, SetWriteData, SetWriteEnable sans modifier le contenu.
  - [x] Creer `src/RetroMediaLab.Chips/Controllers/NEC/FDC/UPD765/Services/Serial/Write/Upd765.Write.Channel.Clock.cs` : deplacer SetClock sans modifier le contenu.
  - [x] Creer `src/RetroMediaLab.Chips/Controllers/NEC/FDC/UPD765/Services/Serial/Write/Upd765.Write.Channel.Encoding.cs` : deplacer EncodeWord sans modifier le contenu.
  - [x] Creer `src/RetroMediaLab.Chips/Controllers/NEC/FDC/UPD765/Services/Serial/Write/Upd765.Write.Channel.Precompensation.cs` : deplacer SelectPrecompensation, NextPulseDistance, SetPrecompensation sans modifier le contenu.
  - [x] Deplacer `src/RetroMediaLab.Chips/Controllers/NEC/UPD765/UPD765/Enums/Upd765AuxiliaryCommand.cs` vers `src/RetroMediaLab.Chips/Controllers/NEC/FDC/UPD765/Enums/Upd765.Auxiliary.Command.cs` et actualiser le namespace.
  - [x] Deplacer `src/RetroMediaLab.Chips/Controllers/NEC/UPD765/UPD765/Enums/Upd765BusAccess.cs` vers `src/RetroMediaLab.Chips/Controllers/NEC/FDC/UPD765/Enums/Upd765.Bus.Access.cs` et actualiser le namespace.
  - [x] Deplacer `src/RetroMediaLab.Chips/Controllers/NEC/UPD765/UPD765/Enums/Upd765Command.cs` vers `src/RetroMediaLab.Chips/Controllers/NEC/FDC/UPD765/Enums/Upd765.Command.cs` et actualiser le namespace.
  - [x] Deplacer `src/RetroMediaLab.Chips/Controllers/NEC/UPD765/UPD765/Enums/Upd765DataRate.cs` vers `src/RetroMediaLab.Chips/Controllers/NEC/FDC/UPD765/Enums/Upd765.Data.Rate.cs` et actualiser le namespace.
  - [x] Deplacer `src/RetroMediaLab.Chips/Controllers/NEC/UPD765/UPD765/Enums/Upd765DrivePhase.cs` vers `src/RetroMediaLab.Chips/Controllers/NEC/FDC/UPD765/Enums/Upd765.Drive.Phase.cs` et actualiser le namespace.
  - [x] Deplacer `src/RetroMediaLab.Chips/Controllers/NEC/UPD765/UPD765/Enums/Upd765Model.cs` vers `src/RetroMediaLab.Chips/Controllers/NEC/FDC/UPD765/Enums/Upd765.Model.cs` et actualiser le namespace.
  - [x] Deplacer `src/RetroMediaLab.Chips/Controllers/NEC/UPD765/UPD765/Enums/Upd765Phase.cs` vers `src/RetroMediaLab.Chips/Controllers/NEC/FDC/UPD765/Enums/Upd765.Phase.cs` et actualiser le namespace.
  - [x] Deplacer `src/RetroMediaLab.Chips/Controllers/NEC/UPD765/UPD765/Enums/Upd765PowerState.cs` vers `src/RetroMediaLab.Chips/Controllers/NEC/FDC/UPD765/Enums/Upd765.Power.State.cs` et actualiser le namespace.
  - [x] Deplacer `src/RetroMediaLab.Chips/Controllers/NEC/UPD765/UPD765/Enums/Upd765Precompensation.cs` vers `src/RetroMediaLab.Chips/Controllers/NEC/FDC/UPD765/Enums/Upd765.Precompensation.cs` et actualiser le namespace.
  - [x] Deplacer `src/RetroMediaLab.Chips/Controllers/NEC/UPD765/UPD765/Enums/Upd765ReadWordKind.cs` vers `src/RetroMediaLab.Chips/Controllers/NEC/FDC/UPD765/Enums/Upd765.Read.Word.Kind.cs` et actualiser le namespace.
  - [x] Deplacer `src/RetroMediaLab.Chips/Controllers/NEC/UPD765/UPD765/Enums/Upd765SerialPhase.cs` vers `src/RetroMediaLab.Chips/Controllers/NEC/FDC/UPD765/Enums/Upd765.Serial.Phase.cs` et actualiser le namespace.
  - [x] Deplacer `src/RetroMediaLab.Chips/Controllers/NEC/UPD765/UPD765/Enums/Upd765WritePhase.cs` vers `src/RetroMediaLab.Chips/Controllers/NEC/FDC/UPD765/Enums/Upd765.Write.Phase.cs` et actualiser le namespace.
  - [x] Deplacer `src/RetroMediaLab.Chips/Controllers/NEC/UPD765/UPD765/Enums/Upd765WriteWordKind.cs` vers `src/RetroMediaLab.Chips/Controllers/NEC/FDC/UPD765/Enums/Upd765.Write.Word.Kind.cs` et actualiser le namespace.
  - [x] Deplacer `src/RetroMediaLab.Chips/Controllers/NEC/UPD765/UPD765/Interfaces/IUpd765.cs` vers `src/RetroMediaLab.Chips/Controllers/NEC/FDC/UPD765/Interfaces/IUpd765.cs` et actualiser le namespace.
  - [x] Deplacer `src/RetroMediaLab.Chips/Controllers/NEC/UPD765/UPD765/Interfaces/IUpd765DriveControl.cs` vers `src/RetroMediaLab.Chips/Controllers/NEC/FDC/UPD765/Interfaces/IUpd765.Drive.Control.cs` et actualiser le namespace.
- [x] Raccordements
  - [x] Modifier les references et namespaces des consommateurs et tests de NEC.UPD765.UPD765 vers NEC.FDC.UPD765 ; deplacer et renommer les tests et leur aide partagee.
  - [x] Supprimer les anciens fichiers et dossiers UPD765/UPD765 apres repartition complete.
- [x] Finition du classement
  - [x] Creer Constants/Upd765.Constants.cs et modifier les partials de constantes : regrouper les cinq constantes numeriques communes sans changer les valeurs.
  - [x] Modifier les namespaces des tests deplacees vers Controllers.NEC.FDC.UPD765 et supprimer les espaces/lignes vides introduits par le decoupage.
- [x] Validation finale
  - [x] Creer artifacts/upd765-reorganisation/results/members-after.json et verification.json : comparer tous les membres hors namespaces et partial.
  - [x] Creer artifacts/upd765-reorganisation/results/tests-Debug.log et tests-Release.log : compilation et tests existants NEC uniquement.
  - [x] Modifier les nouveaux partials UPD765 : supprimer les lignes vides artificielles de conversion CRLF, sans modifier les membres.
  - [x] Creer artifacts/upd765-reorganisation/results/build-Acorn-<build>.log et build-Sega-<build>.log : compiler les deux consommateurs modifies sans reconstruire tous les modules.
  - [x] Modifier docs/chips/Controllers/Upd765.md et ce document : architecture et resultats, sans annoncer un audit materiel ni de performances.
  - [x] Supprimer artifacts/upd765-reorganisation/tool et ses binaires ; conserver inventaire et journaux utiles.

## Résultats finaux

- 32 fichiers initiaux répartis en 80 fichiers de production, dont les neuf fichiers de constantes demandés.
- 589 membres identiques par comparaison syntaxique normalisée, hors emplacements, espaces et partial. Aucune nouvelle méthode intermédiaire, aucun changement de calcul ni d'ordre d'exécution dans les méthodes.
- Tests existants déplacés et renommés : 237/237 réussis en Debug et 237/237 en Release.
- Consommateurs Acorn et Sega : compilation ciblée réussie en Debug et Release ; zéro avertissement Acorn, trois avertissements Sega préexistants par build.
- Aucun nouveau fichier de tests permanent ni benchmark machine. Aucun gain de performances revendiqué ; ce lot est uniquement architectural.
- Anciens dossiers UPD765/UPD765 et outil temporaire supprimés. Inventaires, répartition et journaux conservés sous artifacts/upd765-reorganisation/results/.
- Common/Dynarec inchangé. Aucun commit effectué.

## Document utilisateur original

## **1. Dernier commit**

[`f18df7d` — Harmoniser les fichiers des CPU MOS et Motorola](https://github.com/overthetop78/Retro-Media-Lab/commit/f18df7dac8609cbd8199a0f21ece978fcb64278e?utm_source=chatgpt.com)

Le rapport du commit indique **1 275 tests réussis en Debug et Release**, sans modification de `Common/Dynarec`.

# **NEC µPD765 — Audit architectural**

## **2. Emplacement**

```
src/RetroMediaLab.Chips/Controllers/NEC/UPD765/UPD765/
```

C'est bien un contrôleur de disquettes. Son emplacement dans `Controllers/NEC` est correct.

En revanche, pour rester cohérent avec Intel et Hitachi, je recommande :

```
Controllers/NEC/FDC/UPD765/
```

La répétition `UPD765/UPD765` n'est actuellement pas justifiée par la présence d'autres composants dans cette famille.

Le préfixe des fichiers reste `Upd765`, puisque UPD fait déjà partie de la référence de la puce.

## **3. Architecture actuelle**

Le contrôleur contient **32 fichiers C#**, avec quatre composants fonctionnels distincts :

| Classe               | Responsabilité                                            | Emplacement |
| -------------------- | --------------------------------------------------------- | ----------- |
| `Upd765`             | Contrôleur principal                                      | Correct     |
| `Upd765DriveControl` | Séquenceur de positionnement et surveillance des lecteurs | Correct     |
| `Upd765ReadChannel`  | Décodage série FM/MFM                                     | Correct     |
| `Upd765WriteChannel` | Encodage série FM/MFM et précompensation                  | Correct     |

Ces quatre composants représentent des fonctions internes du contrôleur. Ils doivent rester dans Chips.

Le contrôleur ne dépend pas directement de MediaEngine ou d'un émulateur.

En revanche, le découpage est insuffisant, notamment :

| Fichier                         | Taille  |
| ------------------------------- | ------- |
| `Upd765.cs`                     | 15,8 Ko |
| `Upd765DriveControl.cs`         | 11,6 Ko |
| `Upd765WriteChannel.cs`         | 9,5 Ko  |
| `Upd765Constants.cs`            | 7,8 Ko  |
| `Upd765.Commands.cs`            | 7,3 Ko  |
| `Upd765DriveControl.Signals.cs` | 6,9 Ko  |

## **4. Architecture cible**

```
Controllers/NEC/FDC/UPD765/
├── Constants/
│   ├── Upd765.Constants.cs
│   ├── Upd765.Bus.Constants.cs
│   ├── Upd765.Command.Constants.cs
│   ├── Upd765.Drive.Constants.cs
│   ├── Upd765.ErrorCode.Constants.cs
│   ├── Upd765.Format.Constants.cs
│   ├── Upd765.Serial.Constants.cs
│   ├── Upd765.Status.Constants.cs
│   └── Upd765.Timing.Constants.cs
├── Enums/
│   ├── Upd765.Auxiliary.Command.cs
│   ├── Upd765.Bus.Access.cs
│   ├── Upd765.Command.cs
│   ├── Upd765.Data.Rate.cs
│   ├── Upd765.Drive.Phase.cs
│   ├── Upd765.Model.cs
│   ├── Upd765.Phase.cs
│   ├── Upd765.Power.State.cs
│   ├── Upd765.Precompensation.cs
│   ├── Upd765.Serial.Phase.cs
│   ├── Upd765.Read.Word.Kind.cs
│   ├── Upd765.Write.Phase.cs
│   └── Upd765.Write.Word.Kind.cs
├── Functions/
│   └── ErrorCode/
│       └── Upd765.ErrorCode.Crc.Functions.cs
├── Interfaces/
│   ├── IUpd765.cs
│   └── IUpd765.Drive.Control.cs
└── Services/
    ├── Upd765.cs
    ├── Bus/
    ├── Commands/
    ├── Control/
    ├── Dma/
    ├── Drives/
    │   ├── Control/
    │   ├── Polling/
    │   └── Seeking/
    ├── Formatting/
    ├── Interrupts/
    ├── Power/
    ├── Registers/
    ├── Scan/
    ├── Serial/
    │   ├── Read/
    │   └── Write/
    ├── Signals/
    ├── Timing/
    └── Transfers/
```

## **5. Déplacements précis des méthodes principales**

Depuis `Upd765.cs` :

| Méthodes                           | Destination                           |
| ---------------------------------- | ------------------------------------- |
| Constructeur                       | `Services/Upd765.cs`                  |
| `Reset()`                          | `Control/Upd765.Control.Reset.cs`     |
| `ReadMainStatus()`                 | `Registers/Upd765.Register.Status.cs` |
| `ReadFifo()`                       | `Registers/Upd765.Register.Read.cs`   |
| `WriteFifo()`                      | `Registers/Upd765.Register.Write.cs`  |
| `ReadDma()`                        | `Dma/Upd765.Dma.Read.cs`              |
| `WriteDma()`                       | `Dma/Upd765.Dma.Write.cs`             |
| `SetTerminalCount()`               | `Dma/Upd765.Dma.Terminal.Count.cs`    |
| `SetRequest()`, `AcknowledgeDma()` | `Dma/Upd765.Dma.Request.cs`           |
| `UpdateInterrupt()`                | `Interrupts/Upd765.Interrupt.cs`      |
| `Result()`                         | `Commands/Upd765.Command.Result.cs`   |
| `Advance()`                        | `Timing/Upd765.Timing.Advance.cs`     |
| `NextEventTicks`                   | `Timing/Upd765.Timing.Event.cs`       |
| `ByteTicks`, `DataRate`            | `Timing/Upd765.Timing.Rate.cs`        |
| `ReadBytes()`, `WrittenBytes()`    | `Drives/Upd765.Drive.Statistics.cs`   |

Depuis `Upd765DriveControl.cs` :

| Méthodes                                   | Destination                                        |
| ------------------------------------------ | -------------------------------------------------- |
| Constructeur                               | `Drives/Control/Upd765.Drive.Control.cs`           |
| `Reset()`, `ReleaseReset()`                | `Drives/Control/Upd765.Drive.Control.Reset.cs`     |
| `Specify()`                                | `Drives/Control/Upd765.Drive.Control.Specify.cs`   |
| `SenseDriveStatus()`                       | `Drives/Control/Upd765.Drive.Control.Status.cs`    |
| `Seek()`, `Recalibrate()`, `Begin()`       | `Drives/Seeking/Upd765.Drive.Seek.cs`              |
| `StepDrive()`                              | `Drives/Seeking/Upd765.Drive.Seek.Step.cs`         |
| `Complete()`                               | `Drives/Seeking/Upd765.Drive.Seek.Completion.cs`   |
| `TrySenseInterrupt()`, `UpdateInterrupt()` | `Drives/Control/Upd765.Drive.Control.Interrupt.cs` |
| `Advance()`                                | `Drives/Control/Upd765.Drive.Control.Timing.cs`    |

## **6. Premier verdict**

- Emplacement général correct, hiérarchie à harmoniser.
- Nomenclature à corriger.
- Classes série à découper en `partial`.
- Responsabilités principales correctement séparées.
- Aucun changement d'algorithme pendant la réorganisation.

Le [rapport historique Upd765.md](https://github.com/overthetop78/Retro-Media-Lab/blob/osd-support/docs/chips/Controllers/Upd765.md?utm_source=chatgpt.com) existe déjà.

**Il faudra encore examiner intégralement les autres fichiers pour préciser leurs déplacements méthode par méthode.** Cette première analyse architecturale ne constitue pas encore l'audit fonctionnel ni celui des performances. Aucun fichier modifié.