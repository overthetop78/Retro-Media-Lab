using System.Buffers.Binary;
using RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.Common.Hardware.Winchester.ACB4000.Enums;
using Acb4000Constants = RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.Common.Hardware.Winchester.ACB4000.Constants.Acb4000Constants;
using Acb4000DiagnosticConstants = RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.Common.Hardware.Winchester.ACB4000.Constants.Acb4000DiagnosticConstants;

namespace RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.Common.Hardware.Winchester.ACB4000.Services;

public sealed partial class Acb4000
{
    private bool _reinitializing;
    private bool _diagnosticReading;
    private bool _diagnosticPatching;
    private ushort _diagnosticReadAddress;
    private ushort _diagnosticAddress;
    private int _diagnosticPatchRemaining;

    private void BeginSendDiagnostic()
    {
        var length = BinaryPrimitives.ReadUInt16BigEndian(_command.AsSpan(Acb4000DiagnosticConstants.CdbLengthOffset));
        if ((_command[Acb4000Constants.UnitOffset] & Acb4000Constants.ShortAddressMask) != 0 || _command[Acb4000DiagnosticConstants.CdbReservedOffset] != 0
            || length < Acb4000DiagnosticConstants.ParameterLength)
        {
            Complete(Acb4000Constants.BadArgument);
            return;
        }
        // OEM: only patch operations take more than four bytes; excess bytes are not requested.
        DiagnosticBytesRemaining = length;
        Receive(Acb4000DiagnosticConstants.ParameterLength);
    }

    private void EndSendDiagnostic()
    {
        var option = _buffer[Acb4000DiagnosticConstants.OptionOffset];
        if (option is Acb4000DiagnosticConstants.DumpHardwareOption or Acb4000DiagnosticConstants.DumpRamOption or Acb4000DiagnosticConstants.PatchHardwareOption or Acb4000DiagnosticConstants.PatchRamOption)
        {
            if (_buffer[Acb4000DiagnosticConstants.QualifierOffset] != Acb4000DiagnosticConstants.FirmwareQualifier) { Complete(Acb4000Constants.BadArgument); return; }
            var hardware = option is Acb4000DiagnosticConstants.DumpHardwareOption or Acb4000DiagnosticConstants.PatchHardwareOption;
            var address = hardware ? Acb4000DiagnosticConstants.HardwareBase : Acb4000DiagnosticConstants.RamBase;
            if (option is Acb4000DiagnosticConstants.DumpHardwareOption or Acb4000DiagnosticConstants.DumpRamOption)
            {
                DiagnosticDumpAddress = address;
                DiagnosticDumpReady = true;
                Complete();
                return;
            }
            _diagnosticAddress = (ushort)(address | _buffer[Acb4000DiagnosticConstants.AddressOffset]);
            var count = _buffer[Acb4000DiagnosticConstants.PatchCountOffset] == 0 ? Acb4000DiagnosticConstants.MaximumPatchLength : _buffer[Acb4000DiagnosticConstants.PatchCountOffset];
            _diagnosticPatchRemaining = count;
            if (!CanWriteBoardMemory(_diagnosticAddress, Math.Min(count, (int)DiagnosticBytesRemaining)))
            { Complete(Acb4000Constants.InvalidCommand); return; }
            if (DiagnosticBytesRemaining == 0) { Complete(); return; }
            _diagnosticPatching = true;
            Request(Acb4000BusPhase.DataOut);
            return;
        }
        if (_buffer[Acb4000DiagnosticConstants.OptionOffset] == Acb4000DiagnosticConstants.ReinitializeDriveOption)
        {
            if (_buffer[Acb4000DiagnosticConstants.QualifierOffset] != Acb4000DiagnosticConstants.FirmwareQualifier) { Complete(Acb4000Constants.BadArgument); return; }
            _reinitializing = true;
            if (Drive is not { } drive || !_driveReady[Unit] || _driveWriteFault)
            { Complete(Acb4000DiagnosticConstants.ReinitializeFailure); return; }
            _parametersLoaded[Unit] = false;
            _completeAfterParameterAcquisition = true;
            LoadParameters(drive);
            return;
        }
        if (_buffer[Acb4000DiagnosticConstants.OptionOffset] != Acb4000DiagnosticConstants.ReadErrorHandlingOption
            || _buffer[Acb4000DiagnosticConstants.ReadModeOffset] > (byte)Acb4000ReadErrorMode.ReportCorrections)
        {
            Complete(Acb4000Constants.BadArgument);
            return;
        }
        // Option 65 ignores the qualifier/count and preserves other bits of the context byte.
        SetReadErrorMode((Acb4000ReadErrorMode)_buffer[Acb4000DiagnosticConstants.ReadModeOffset]);
        Complete();
    }
    private void BeginReceiveDiagnostic(bool available)
    {
        if (!available) { Complete(Acb4000Constants.InvalidCommand); return; }
        if ((_command[Acb4000Constants.UnitOffset] & Acb4000Constants.ShortAddressMask) != 0 || _command[Acb4000DiagnosticConstants.CdbReservedOffset] != 0)
        { Complete(Acb4000Constants.BadArgument); return; }
        var allocation = BinaryPrimitives.ReadUInt16BigEndian(_command.AsSpan(Acb4000DiagnosticConstants.CdbLengthOffset));
        DiagnosticBytesRemaining = allocation;
        _diagnosticReadAddress = DiagnosticDumpAddress;
        _offset = 0;
        _length = Math.Min((int)allocation, Acb4000DiagnosticConstants.DumpHeaderLength + Acb4000DiagnosticConstants.DumpMemoryLength);
        if (!CanReadBoardMemory(_diagnosticReadAddress, Math.Max(0, _length - Acb4000DiagnosticConstants.DumpHeaderLength)))
        { Complete(Acb4000Constants.InvalidCommand); return; }
        if (_length == 0) { Complete(); return; }
        _diagnosticReading = true;
        SetStage(Acb4000Stage.DataIn);
        Request(Acb4000BusPhase.DataIn, DiagnosticReadByte(0));
    }

    private byte DiagnosticReadByte(int offset) => offset switch
    {
        Acb4000DiagnosticConstants.DumpLengthHighOffset => (byte)(Acb4000DiagnosticConstants.DeclaredDumpLength >> Acb4000Constants.AddressMiddleShift),
        Acb4000DiagnosticConstants.DumpLengthLowOffset => (byte)(Acb4000DiagnosticConstants.DeclaredDumpLength & byte.MaxValue),
        Acb4000DiagnosticConstants.DumpAddressHighOffset => (byte)(_diagnosticReadAddress >> Acb4000Constants.AddressMiddleShift),
        Acb4000DiagnosticConstants.DumpAddressLowOffset => (byte)_diagnosticReadAddress,
        _ => ReadBoardMemory((ushort)(_diagnosticReadAddress + offset - Acb4000DiagnosticConstants.DumpHeaderLength))
    };

    private void WriteDiagnosticByte(byte value)
    {
        WriteBoardMemory(_diagnosticAddress, value);
        _diagnosticAddress = unchecked((ushort)(_diagnosticAddress + 1));
        if (--_diagnosticPatchRemaining == 0 || DiagnosticBytesRemaining == 0) Complete();
        else if (!CanWriteBoardMemory(_diagnosticAddress, 1)) Complete(Acb4000Constants.InvalidCommand);
        else Request(Acb4000BusPhase.DataOut);
    }

}
