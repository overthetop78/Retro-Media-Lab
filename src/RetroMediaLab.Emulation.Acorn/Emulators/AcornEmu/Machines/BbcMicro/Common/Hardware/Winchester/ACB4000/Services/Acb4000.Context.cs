using System.IO;
using System.Text.Json;
using RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.Common.Hardware.Winchester.ACB4000.Enums;
using Acb4000Constants = RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.Common.Hardware.Winchester.ACB4000.Constants.Acb4000Constants;
using Acb4000CommandOptionConstants = RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.Common.Hardware.Winchester.ACB4000.Constants.Acb4000CommandOptionConstants;
using System.IO;
using RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.Common.Hardware.Winchester.ACB4000.Interfaces;
using Acb4000FormatConstants = RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.Common.Hardware.Winchester.ACB4000.Constants.Acb4000FormatConstants;
using Acb4000SearchTimingConstants = RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.Common.Hardware.Winchester.ACB4000.Constants.Acb4000SearchTimingConstants;
using Acb4000DiagnosticConstants = RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.Common.Hardware.Winchester.ACB4000.Constants.Acb4000DiagnosticConstants;
using System.Buffers.Binary;
using RetroMediaLab.Chips.Controllers.Adaptec.AIC010.Enums;
using Acb4000AicFirmwareConstants = RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.Common.Hardware.Winchester.ACB4000.Constants.Acb4000AicFirmwareConstants;
using Read = RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.Common.Hardware.Winchester.ACB4000.Constants.Acb4000ReadSequencerConstants;
using Write = RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.Common.Hardware.Winchester.ACB4000.Constants.Acb4000WriteSequencerConstants;
using BusTime = RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.Common.Hardware.Winchester.ACB4000.Constants.Acb4000BusConstants;
using Acb4000ParameterConstants = RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.Common.Hardware.Winchester.ACB4000.Constants.Acb4000ParameterConstants;
using Acb4000PhysicalParameterConstants = RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.Common.Hardware.Winchester.ACB4000.Constants.Acb4000PhysicalParameterConstants;
using Acb4000MemoryConstants = RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.Common.Hardware.Winchester.ACB4000.Constants.Acb4000MemoryConstants;
using Acb4000PositioningConstants = RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.Common.Hardware.Winchester.ACB4000.Constants.Acb4000PositioningConstants;
using Acb4000SearchDataConstants = RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.Common.Hardware.Winchester.ACB4000.Constants.Acb4000SearchDataConstants;
using Acb4000TranslateConstants = RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.Common.Hardware.Winchester.ACB4000.Constants.Acb4000TranslateConstants;
namespace RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.Common.Hardware.Winchester.ACB4000.Services;

public sealed partial class Acb4000
{
    private int ContextDriveIndex(IAcb4000Storage? drive)
    {
        if (drive is null) return -1;
        for (var index = 0; index < Acb4000Constants.DriveCount; index++)
            if (ReferenceEquals(drive, _drives(index))) return index;
        throw new InvalidDataException();
    }
    private IAcb4000Storage? ContextDrive(int index) => index < 0 ? null : _drives(index);

    public byte[] SaveContext() => JsonSerializer.SerializeToUtf8Bytes(new ContextState
    {
        Version = Acb4000Constants.StateVersion,
        Positioners = _positioners.Select(positioner => positioner.SaveContext()).ToArray(),
        WriteDrive = ContextDriveIndex(_writeDrive),
        ParameterStorage = _parameterStorage.Select(ContextDriveIndex).ToArray(),
        InvalidFormatStorage = _invalidFormatStorage.Select(ContextDriveIndex).ToArray(),
        FormatDrive = ContextDriveIndex(_formatDrive),
        PositioningDrive = ContextDriveIndex(_positioningDrive),
        SearchDataDrive = ContextDriveIndex(_searchDataDrive),
        TranslationDrive = ContextDriveIndex(_translationDrive),
        HostBufferDma = _hostBufferDma,
        HostBufferReadPending = _hostBufferReadPending,
        HostBufferWritePending = _hostBufferWritePending,
        HostBufferInitiatorData = _hostBufferInitiatorData,
        HostBufferInitiatorSelect = _hostBufferInitiatorSelect,
        HostBufferInitiatorAck = _hostBufferInitiatorAck,
        HostBufferInitiatorAttention = _hostBufferInitiatorAttention,
        ExpandedCommandsEnabled = ExpandedCommandsEnabled,
        Bus = _bus.SaveContext(),
        ReadChannel = _readChannel.SaveContext(),
        FormatChannel = _formatChannel.SaveContext(),
        WriteChannel = _writeChannel.SaveContext(),
        ParameterChannel = _parameterChannel.SaveContext(),
        SearchBudget = _searchBudget.SaveContext(),
        SearchDeadline = _searchDeadline.SaveContext(),
        FormatMap = _formatMap,
        Command = _command,
        Buffer = _buffer,
        Sense = _sense,
        SenseAddress = _senseAddress,
        SenseAddressValid = _senseAddressValid,
        BlockSizes = _blockSizes,
        ParametersLoaded = _parametersLoaded,
        HasFormat = _hasFormat,
        ModeSelected = _modeSelected,
        SequentialLayout = _sequentialLayout,
        ActiveParameters = _activeParameters,
        ModeParameters = _modeParameters,
        Stage = _stage,
        Code = _code,
        CommandCount = _commandCount,
        CommandLength = _commandLength,
        Offset = _offset,
        Length = _length,
        Address = _address,
        FirstAddress = _firstAddress,
        CommandBlocks = _commandBlocks,
        Status = _status,
        ReadError = _readError,
        ReadingDisk = _readingDisk,
        WritingDisk = _writingDisk,
        MatchingReadId = _matchingReadId,
        Verifying = _verifying,
        ReadAttempts = _readAttempts,
        ReadIdSequence = _readIdSequence,
        DriveWriteFault = _driveWriteFault,
        HostAckInput = _hostAckInput,
        RemainingBlocks = RemainingBlocks,
        Reinitializing = _reinitializing,
        DiagnosticReading = _diagnosticReading,
        DiagnosticPatching = _diagnosticPatching,
        DiagnosticReadAddress = _diagnosticReadAddress,
        DiagnosticAddress = _diagnosticAddress,
        DiagnosticPatchRemaining = _diagnosticPatchRemaining,
        Unit = _unit,
        SelectedHead = _selectedHead,
        FormatCylinder = _formatCylinder,
        FormatHead = _formatHead,
        ReadGate = _readGate,
        WriteGate = _writeGate,
        NativeReadOperation = _nativeReadOperation,
        FormatRequest = _formatRequest,
        FormatParameters = _formatParameters,
        FormatHeaderReceived = _formatHeaderReceived,
        FormatDefectLength = _formatDefectLength,
        FormatTrackLogicalBlocks = _formatTrackLogicalBlocks,
        FormatPrecedingDefects = _formatPrecedingDefects,
        FormatTrackPending = _formatTrackPending,
        Ram = _ram,
        HostDataLatch = _hostDataLatch,
        BoardDataBus = _boardDataBus,
        HostSignalsPublished = _hostSignalsPublished,
        HostInterfaceChanged = _hostInterfaceChanged,
        PublishedHostSelect = _publishedHostSelect,
        PublishedHostBusy = _publishedHostBusy,
        PublishedHostAck = _publishedHostAck,
        PublishedHostOutputs = _publishedHostOutputs,
        PublishedHostData = _publishedHostData,
        PublishedHostDmaControl = _publishedHostDmaControl,
        CompleteAfterParameterAcquisition = _completeAfterParameterAcquisition,
        DriveReady = _driveReady,
        DriveSeekComplete = _driveSeekComplete,
        DriveTrackZero = _driveTrackZero,
        DriveMoving = _driveMoving,
        DriveCylinder = _driveCylinder,
        PositioningOffset = _positioningOffset,
        PositioningPurpose = _positioningPurpose,
        PositioningExpired = _positioningExpired,
        SearchPattern = _searchPattern,
        SearchingData = _searchingData,
        ReceivingSearchPattern = _receivingSearchPattern,
        SearchInverted = _searchInverted,
        StepCount = _stepCount,
        ReceivedBlocks = _receivedBlocks,
        EmittedBlocks = _emittedBlocks,
        Translating = _translating,
        TranslationIndexLevel = _translationIndexLevel,
        TranslationIndexSeen = _translationIndexSeen,
        TranslationOrdinal = _translationOrdinal,
        Aic = _aic.SaveContext(),
        Aic250 = _aic250.SaveContext(),
        WriteWiring = _writeWiring.SaveContext(),
        SequencerBuffer = _sequencerBuffer.SaveContext(),
        clockedTransfers = clockedTransfers,
        peripheralAddressSampled = peripheralAddressSampled,
        hostAddressSampled = hostAddressSampled,
        peripheralAddressEpoch = peripheralAddressEpoch,
        hostAddressEpoch = hostAddressEpoch,
        peripheralCyclePending = peripheralCyclePending,
        hostCyclePending = hostCyclePending,
        AicSystemHalfCyclesPerSecond = _aicSystemHalfCyclesPerSecond,
        AicSystemEdgesPerTick = _aicSystemEdgesPerTick,
        AicSystemEdgeRemainder = _aicSystemEdgeRemainder,
        AicOwnerTicksPerSecond = _aicOwnerTicksPerSecond,
        AicSystemClockFraction = _aicSystemClockFraction,
        AicHostTimeFraction = _aicHostTimeFraction,
    });

    public bool CanLoadContext(ReadOnlySpan<byte> context)
    {
        try { ParseContext(context); return true; }
        catch (Exception error) when (error is JsonException or InvalidDataException or ArgumentException) { return false; }
    }

    private ContextState ParseContext(ReadOnlySpan<byte> context)
    {
        var s = JsonSerializer.Deserialize<ContextState>(context) ?? throw new InvalidDataException();
        if (s.Version != Acb4000Constants.StateVersion ||
            s.Bus is null || !_bus.CanLoadContext(s.Bus) ||
            s.ReadChannel is null || !_readChannel.CanLoadContext(s.ReadChannel) ||
            s.FormatChannel is null || !_formatChannel.CanLoadContext(s.FormatChannel) ||
            s.WriteChannel is null || !_writeChannel.CanLoadContext(s.WriteChannel) ||
            s.ParameterChannel is null || !_parameterChannel.CanLoadContext(s.ParameterChannel) ||
            s.SearchBudget is null || !_searchBudget.CanLoadContext(s.SearchBudget) ||
            s.SearchDeadline is null || !_searchDeadline.CanLoadContext(s.SearchDeadline) ||
            s.FormatMap is null || s.FormatMap.Length != _formatMap.Length ||
            s.Command is null || s.Command.Length != _command.Length ||
            s.Buffer is null || s.Buffer.Length != _buffer.Length ||
            s.Sense is null || s.Sense.Length != _sense.Length ||
            s.SenseAddress is null || s.SenseAddress.Length != _senseAddress.Length ||
            s.SenseAddressValid is null || s.SenseAddressValid.Length != _senseAddressValid.Length ||
            s.BlockSizes is null || s.BlockSizes.Length != _blockSizes.Length ||
            s.ParametersLoaded is null || s.ParametersLoaded.Length != _parametersLoaded.Length ||
            s.HasFormat is null || s.HasFormat.Length != _hasFormat.Length ||
            s.ModeSelected is null || s.ModeSelected.Length != _modeSelected.Length ||
            s.SequentialLayout is null || s.SequentialLayout.Length != _sequentialLayout.Length ||
            s.ActiveParameters is null || s.ActiveParameters.Length != _activeParameters.Length ||
            s.ModeParameters is null || s.ModeParameters.Length != _modeParameters.Length ||
            s.Ram is null || s.Ram.Length != _ram.Length ||
            s.DriveReady is null || s.DriveReady.Length != _driveReady.Length ||
            s.DriveSeekComplete is null || s.DriveSeekComplete.Length != _driveSeekComplete.Length ||
            s.DriveTrackZero is null || s.DriveTrackZero.Length != _driveTrackZero.Length ||
            s.DriveMoving is null || s.DriveMoving.Length != _driveMoving.Length ||
            s.DriveCylinder is null || s.DriveCylinder.Length != _driveCylinder.Length ||
            s.SearchPattern is null || s.SearchPattern.Length != _searchPattern.Length ||
            s.StepCount is null || s.StepCount.Length != _stepCount.Length ||
            s.ReceivedBlocks is null || s.ReceivedBlocks.Length != _receivedBlocks.Length ||
            s.EmittedBlocks is null || s.EmittedBlocks.Length != _emittedBlocks.Length ||
            s.Aic is null || !_aic.CanLoadContext(s.Aic) ||
            s.Aic250 is null || !_aic250.CanLoadContext(s.Aic250) ||
            s.WriteWiring is null || !_writeWiring.CanLoadContext(s.WriteWiring) ||
            s.SequencerBuffer is null || !_sequencerBuffer.CanLoadContext(s.SequencerBuffer) ||
            s.AicSystemHalfCyclesPerSecond != _aicSystemHalfCyclesPerSecond ||
            s.AicSystemEdgesPerTick != _aicSystemEdgesPerTick ||
            s.AicSystemEdgeRemainder != _aicSystemEdgeRemainder ||
            s.AicOwnerTicksPerSecond != _aicOwnerTicksPerSecond) throw new InvalidDataException();
        if (s.Positioners is null || s.Positioners.Length != _positioners.Length) throw new InvalidDataException();
        for (var index = 0; index < _positioners.Length; index++)
            if (s.Positioners[index] is null || !_positioners[index].CanLoadContext(s.Positioners[index])) throw new InvalidDataException();
        if (s.WriteDrive < -1 || s.WriteDrive >= Acb4000Constants.DriveCount) throw new InvalidDataException();
        if (s.ParameterStorage is null || s.ParameterStorage.Length != _parameterStorage.Length || s.ParameterStorage.Any(index => index < -1 || index >= Acb4000Constants.DriveCount)) throw new InvalidDataException();
        if (s.InvalidFormatStorage is null || s.InvalidFormatStorage.Length != _invalidFormatStorage.Length || s.InvalidFormatStorage.Any(index => index < -1 || index >= Acb4000Constants.DriveCount)) throw new InvalidDataException();
        if (s.FormatDrive < -1 || s.FormatDrive >= Acb4000Constants.DriveCount) throw new InvalidDataException();
        if (s.PositioningDrive < -1 || s.PositioningDrive >= Acb4000Constants.DriveCount) throw new InvalidDataException();
        if (s.SearchDataDrive < -1 || s.SearchDataDrive >= Acb4000Constants.DriveCount) throw new InvalidDataException();
        if (s.TranslationDrive < -1 || s.TranslationDrive >= Acb4000Constants.DriveCount) throw new InvalidDataException();
        return s;
    }

    public void LoadContext(ReadOnlySpan<byte> context)
    {
        var s = ParseContext(context);
        for (var index = 0; index < _positioners.Length; index++) _positioners[index].LoadContext(s.Positioners[index]);
        _writeDrive = ContextDrive(s.WriteDrive);
        for (var index = 0; index < _parameterStorage.Length; index++) _parameterStorage[index] = ContextDrive(s.ParameterStorage[index]);
        for (var index = 0; index < _invalidFormatStorage.Length; index++) _invalidFormatStorage[index] = ContextDrive(s.InvalidFormatStorage[index]);
        _formatDrive = ContextDrive(s.FormatDrive);
        _positioningDrive = ContextDrive(s.PositioningDrive);
        _searchDataDrive = ContextDrive(s.SearchDataDrive);
        _translationDrive = ContextDrive(s.TranslationDrive);

        _hostBufferDma = s.HostBufferDma;
        _hostBufferReadPending = s.HostBufferReadPending;
        _hostBufferWritePending = s.HostBufferWritePending;
        _hostBufferInitiatorData = s.HostBufferInitiatorData;
        _hostBufferInitiatorSelect = s.HostBufferInitiatorSelect;
        _hostBufferInitiatorAck = s.HostBufferInitiatorAck;
        _hostBufferInitiatorAttention = s.HostBufferInitiatorAttention;
        ExpandedCommandsEnabled = s.ExpandedCommandsEnabled;
        _bus.LoadContext(s.Bus);
        _readChannel.LoadContext(s.ReadChannel);
        _formatChannel.LoadContext(s.FormatChannel);
        _writeChannel.LoadContext(s.WriteChannel);
        _parameterChannel.LoadContext(s.ParameterChannel);
        _searchBudget.LoadContext(s.SearchBudget);
        _searchDeadline.LoadContext(s.SearchDeadline);
        s.FormatMap.CopyTo(_formatMap, 0);
        s.Command.CopyTo(_command, 0);
        s.Buffer.CopyTo(_buffer, 0);
        s.Sense.CopyTo(_sense, 0);
        s.SenseAddress.CopyTo(_senseAddress, 0);
        s.SenseAddressValid.CopyTo(_senseAddressValid, 0);
        s.BlockSizes.CopyTo(_blockSizes, 0);
        s.ParametersLoaded.CopyTo(_parametersLoaded, 0);
        s.HasFormat.CopyTo(_hasFormat, 0);
        s.ModeSelected.CopyTo(_modeSelected, 0);
        s.SequentialLayout.CopyTo(_sequentialLayout, 0);
        s.ActiveParameters.CopyTo(_activeParameters, 0);
        s.ModeParameters.CopyTo(_modeParameters, 0);
        _stage = s.Stage;
        _code = s.Code;
        _commandCount = s.CommandCount;
        _commandLength = s.CommandLength;
        _offset = s.Offset;
        _length = s.Length;
        _address = s.Address;
        _firstAddress = s.FirstAddress;
        _commandBlocks = s.CommandBlocks;
        _status = s.Status;
        _readError = s.ReadError;
        _readingDisk = s.ReadingDisk;
        _writingDisk = s.WritingDisk;
        _matchingReadId = s.MatchingReadId;
        _verifying = s.Verifying;
        _readAttempts = s.ReadAttempts;
        _readIdSequence = s.ReadIdSequence;
        _driveWriteFault = s.DriveWriteFault;
        _hostAckInput = s.HostAckInput;
        RemainingBlocks = s.RemainingBlocks;
        _reinitializing = s.Reinitializing;
        _diagnosticReading = s.DiagnosticReading;
        _diagnosticPatching = s.DiagnosticPatching;
        _diagnosticReadAddress = s.DiagnosticReadAddress;
        _diagnosticAddress = s.DiagnosticAddress;
        _diagnosticPatchRemaining = s.DiagnosticPatchRemaining;
        _unit = s.Unit;
        _selectedHead = s.SelectedHead;
        _formatCylinder = s.FormatCylinder;
        _formatHead = s.FormatHead;
        _readGate = s.ReadGate;
        _writeGate = s.WriteGate;
        _nativeReadOperation = s.NativeReadOperation;
        _formatRequest = s.FormatRequest;
        _formatParameters = s.FormatParameters;
        _formatHeaderReceived = s.FormatHeaderReceived;
        _formatDefectLength = s.FormatDefectLength;
        _formatTrackLogicalBlocks = s.FormatTrackLogicalBlocks;
        _formatPrecedingDefects = s.FormatPrecedingDefects;
        _formatTrackPending = s.FormatTrackPending;
        s.Ram.CopyTo(_ram, 0);
        _hostDataLatch = s.HostDataLatch;
        _boardDataBus = s.BoardDataBus;
        _hostSignalsPublished = s.HostSignalsPublished;
        _hostInterfaceChanged = s.HostInterfaceChanged;
        _publishedHostSelect = s.PublishedHostSelect;
        _publishedHostBusy = s.PublishedHostBusy;
        _publishedHostAck = s.PublishedHostAck;
        _publishedHostOutputs = s.PublishedHostOutputs;
        _publishedHostData = s.PublishedHostData;
        _publishedHostDmaControl = s.PublishedHostDmaControl;
        _completeAfterParameterAcquisition = s.CompleteAfterParameterAcquisition;
        s.DriveReady.CopyTo(_driveReady, 0);
        s.DriveSeekComplete.CopyTo(_driveSeekComplete, 0);
        s.DriveTrackZero.CopyTo(_driveTrackZero, 0);
        s.DriveMoving.CopyTo(_driveMoving, 0);
        s.DriveCylinder.CopyTo(_driveCylinder, 0);
        _positioningOffset = s.PositioningOffset;
        _positioningPurpose = s.PositioningPurpose;
        _positioningExpired = s.PositioningExpired;
        s.SearchPattern.CopyTo(_searchPattern, 0);
        _searchingData = s.SearchingData;
        _receivingSearchPattern = s.ReceivingSearchPattern;
        _searchInverted = s.SearchInverted;
        s.StepCount.CopyTo(_stepCount, 0);
        s.ReceivedBlocks.CopyTo(_receivedBlocks, 0);
        s.EmittedBlocks.CopyTo(_emittedBlocks, 0);
        _translating = s.Translating;
        _translationIndexLevel = s.TranslationIndexLevel;
        _translationIndexSeen = s.TranslationIndexSeen;
        _translationOrdinal = s.TranslationOrdinal;
        _aic.LoadContext(s.Aic);
        _aic250.LoadContext(s.Aic250);
        _writeWiring.LoadContext(s.WriteWiring);
        _sequencerBuffer.LoadContext(s.SequencerBuffer);
        clockedTransfers = s.clockedTransfers;
        peripheralAddressSampled = s.peripheralAddressSampled;
        hostAddressSampled = s.hostAddressSampled;
        peripheralAddressEpoch = s.peripheralAddressEpoch;
        hostAddressEpoch = s.hostAddressEpoch;
        peripheralCyclePending = s.peripheralCyclePending;
        hostCyclePending = s.hostCyclePending;
        _aicSystemClockFraction = s.AicSystemClockFraction;
        _aicHostTimeFraction = s.AicHostTimeFraction;
    }
}
