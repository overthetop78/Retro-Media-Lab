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
    private sealed class ContextState
    {
        public required byte[][] Positioners { get; init; }
        public required int WriteDrive { get; init; }
        public required int[] ParameterStorage { get; init; }
        public required int[] InvalidFormatStorage { get; init; }
        public required int FormatDrive { get; init; }
        public required int PositioningDrive { get; init; }
        public required int SearchDataDrive { get; init; }
        public required int TranslationDrive { get; init; }
        public required int Version { get; init; }
        public required bool HostBufferDma { get; init; }
        public required bool HostBufferReadPending { get; init; }
        public required bool HostBufferWritePending { get; init; }
        public required byte HostBufferInitiatorData { get; init; }
        public required bool HostBufferInitiatorSelect { get; init; }
        public required bool HostBufferInitiatorAck { get; init; }
        public required bool HostBufferInitiatorAttention { get; init; }
        public required bool ExpandedCommandsEnabled { get; init; }
        public required byte[] Bus { get; init; }
        public required byte[] ReadChannel { get; init; }
        public required byte[] FormatChannel { get; init; }
        public required byte[] WriteChannel { get; init; }
        public required byte[] ParameterChannel { get; init; }
        public required byte[] SearchBudget { get; init; }
        public required byte[] SearchDeadline { get; init; }
        public required byte[] FormatMap { get; init; }
        public required byte[] Command { get; init; }
        public required byte[] Buffer { get; init; }
        public required byte[] Sense { get; init; }
        public required uint[] SenseAddress { get; init; }
        public required bool[] SenseAddressValid { get; init; }
        public required int[] BlockSizes { get; init; }
        public required bool[] ParametersLoaded { get; init; }
        public required bool[] HasFormat { get; init; }
        public required bool[] ModeSelected { get; init; }
        public required bool[] SequentialLayout { get; init; }
        public required Acb4000DriveParameters[] ActiveParameters { get; init; }
        public required Acb4000DriveParameters[] ModeParameters { get; init; }
        public required Acb4000Stage Stage { get; init; }
        public required Acb4000CommandCode Code { get; init; }
        public required int CommandCount { get; init; }
        public required int CommandLength { get; init; }
        public required int Offset { get; init; }
        public required int Length { get; init; }
        public required uint Address { get; init; }
        public required uint FirstAddress { get; init; }
        public required int CommandBlocks { get; init; }
        public required byte Status { get; init; }
        public required byte ReadError { get; init; }
        public required bool ReadingDisk { get; init; }
        public required bool WritingDisk { get; init; }
        public required bool MatchingReadId { get; init; }
        public required bool Verifying { get; init; }
        public required int ReadAttempts { get; init; }
        public required uint ReadIdSequence { get; init; }
        public required bool DriveWriteFault { get; init; }
        public required bool HostAckInput { get; init; }
        public required int RemainingBlocks { get; init; }
        public required bool Reinitializing { get; init; }
        public required bool DiagnosticReading { get; init; }
        public required bool DiagnosticPatching { get; init; }
        public required ushort DiagnosticReadAddress { get; init; }
        public required ushort DiagnosticAddress { get; init; }
        public required int DiagnosticPatchRemaining { get; init; }
        public required int Unit { get; init; }
        public required int SelectedHead { get; init; }
        public required int FormatCylinder { get; init; }
        public required int FormatHead { get; init; }
        public required bool ReadGate { get; init; }
        public required bool WriteGate { get; init; }
        public required bool NativeReadOperation { get; init; }
        public required Acb4000FormatRequest FormatRequest { get; init; }
        public required Acb4000DriveParameters FormatParameters { get; init; }
        public required bool FormatHeaderReceived { get; init; }
        public required int FormatDefectLength { get; init; }
        public required int FormatTrackLogicalBlocks { get; init; }
        public required int FormatPrecedingDefects { get; init; }
        public required bool FormatTrackPending { get; init; }
        public required byte[] Ram { get; init; }
        public required byte HostDataLatch { get; init; }
        public required byte BoardDataBus { get; init; }
        public required bool HostSignalsPublished { get; init; }
        public required bool HostInterfaceChanged { get; init; }
        public required bool PublishedHostSelect { get; init; }
        public required bool PublishedHostBusy { get; init; }
        public required bool PublishedHostAck { get; init; }
        public required byte PublishedHostOutputs { get; init; }
        public required byte PublishedHostData { get; init; }
        public required bool PublishedHostDmaControl { get; init; }
        public required bool CompleteAfterParameterAcquisition { get; init; }
        public required bool[] DriveReady { get; init; }
        public required bool[] DriveSeekComplete { get; init; }
        public required bool[] DriveTrackZero { get; init; }
        public required bool[] DriveMoving { get; init; }
        public required int[] DriveCylinder { get; init; }
        public required long PositioningOffset { get; init; }
        public required Acb4000PositioningPurpose PositioningPurpose { get; init; }
        public required bool PositioningExpired { get; init; }
        public required byte[] SearchPattern { get; init; }
        public required bool SearchingData { get; init; }
        public required bool ReceivingSearchPattern { get; init; }
        public required bool SearchInverted { get; init; }
        public required long[] StepCount { get; init; }
        public required long[] ReceivedBlocks { get; init; }
        public required long[] EmittedBlocks { get; init; }
        public required bool Translating { get; init; }
        public required bool TranslationIndexLevel { get; init; }
        public required bool TranslationIndexSeen { get; init; }
        public required uint TranslationOrdinal { get; init; }
        public required byte[] Aic { get; init; }
        public required byte[] Aic250 { get; init; }
        public required byte[] WriteWiring { get; init; }
        public required byte[] SequencerBuffer { get; init; }
        public required bool clockedTransfers { get; init; }
        public required bool peripheralAddressSampled { get; init; }
        public required bool hostAddressSampled { get; init; }
        public required uint peripheralAddressEpoch { get; init; }
        public required uint hostAddressEpoch { get; init; }
        public required bool peripheralCyclePending { get; init; }
        public required bool hostCyclePending { get; init; }
        public required long AicSystemHalfCyclesPerSecond { get; init; }
        public required int AicSystemEdgesPerTick { get; init; }
        public required long AicSystemEdgeRemainder { get; init; }
        public required int AicOwnerTicksPerSecond { get; init; }
        public required long AicSystemClockFraction { get; init; }
        public required long AicHostTimeFraction { get; init; }
    }
}
