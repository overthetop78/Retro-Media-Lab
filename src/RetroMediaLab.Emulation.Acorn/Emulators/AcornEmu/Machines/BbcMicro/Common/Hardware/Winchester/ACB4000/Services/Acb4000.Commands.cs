using System.Buffers.Binary;
using RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.Common.Hardware.Winchester.ACB4000.Enums;
using Acb4000Constants = RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.Common.Hardware.Winchester.ACB4000.Constants.Acb4000Constants;
using Acb4000PositioningConstants = RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.Common.Hardware.Winchester.ACB4000.Constants.Acb4000PositioningConstants;
using Acb4000CommandOptionConstants = RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.Common.Hardware.Winchester.ACB4000.Constants.Acb4000CommandOptionConstants;

namespace RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.Common.Hardware.Winchester.ACB4000.Services;

public sealed partial class Acb4000
{
    private void ExecuteCommand()
    {
        _code = (Acb4000CommandCode)_command[Acb4000Constants.OpcodeOffset];
        Unit = _command[Acb4000Constants.UnitOffset] >> Acb4000Constants.LunShift;
        SelectMemoryUnit();
        var receiveDump = Unit < Acb4000Constants.DriveCount && DiagnosticDumpReady;
        if (Unit < Acb4000Constants.DriveCount) DiagnosticDumpReady = false;
        _readingDisk = _writingDisk = false;
        _translating = false;
        _searchingData = _receivingSearchPattern = false;
        _reinitializing = _completeAfterParameterAcquisition = false;
        _readError = 0;
        _address = _commandLength == Acb4000Constants.ShortCdbLength
            ? (uint)((_command[Acb4000Constants.UnitOffset] & Acb4000Constants.ShortAddressMask) << Acb4000Constants.AddressHighShift | _command[Acb4000Constants.ShortAddressMiddleOffset] << Acb4000Constants.AddressMiddleShift | _command[Acb4000Constants.ShortAddressLowOffset])
            : BinaryPrimitives.ReadUInt32BigEndian(_command.AsSpan(Acb4000Constants.LongAddressOffset));
        RemainingBlocks = _commandLength == Acb4000Constants.ShortCdbLength ? _command[Acb4000Constants.ShortCountOffset]
            : BinaryPrimitives.ReadUInt16BigEndian(_command.AsSpan(Acb4000Constants.LongCountOffset));
        if (RemainingBlocks == 0) RemainingBlocks = _commandLength == Acb4000Constants.ShortCdbLength
            ? Acb4000Constants.MaximumShortBlockCount : Acb4000Constants.MaximumLongBlockCount;
        _firstAddress = _address;
        _commandBlocks = RemainingBlocks;

        // REQUEST SENSE never returns CHECK, including a short allocation or a nonexistent LUN.
        if (_code == Acb4000CommandCode.RequestSense) { SenseReply(); return; }
        _sense[Unit] = Acb4000Constants.NoSense;
        _senseAddress[Unit] = 0;
        _senseAddressValid[Unit] = false;
        if (Unit >= Acb4000Constants.DriveCount) { Complete(Acb4000Constants.InvalidUnit); return; }
        if (_driveMoving[Unit]) { CompleteStatus(Acb4000Constants.BusyStatus); return; }
        var controlMask = ExpandedCommandsEnabled ? Acb4000CommandOptionConstants.LinkedControlMask : byte.MaxValue;
        if ((_command[_commandLength - 1] & controlMask) != 0) { Complete(Acb4000Constants.BadArgument); return; }
        if (TryExecuteCommandOption()) return;

        switch (_code)
        {
            case Acb4000CommandCode.ReceiveDiagnostic:
                // Firmware 1B34/175A: without a preceding dump, reject before disk access.
                BeginReceiveDiagnostic(receiveDump);
                return;
            case Acb4000CommandCode.SendDiagnostic:
                BeginSendDiagnostic();
                return;
            case Acb4000CommandCode.ReadBuffer:
                if (!ReservedShort()) { Complete(Acb4000Constants.BadArgument); return; }
                Reply(Acb4000Constants.BufferSize);
                return;
            case Acb4000CommandCode.WriteBuffer:
                if (!ReservedShort()) { Complete(Acb4000Constants.BadArgument); return; }
                Receive(Acb4000Constants.BufferSize);
                return;
        }

        if (Drive is not { } drive || !_driveReady[Unit]) { Complete(Acb4000Constants.NotReady); return; }
        if (_code == Acb4000CommandCode.StartStop)
        {
            if (!ReservedShort(allocation: true) || _command[Acb4000Constants.ShortCountOffset] > Acb4000PositioningConstants.StartUnitMask)
            { Complete(Acb4000Constants.BadArgument); return; }
            // START performs calibration and reacquires the physical drive table, even when cached.
            if ((_command[Acb4000Constants.ShortCountOffset] & Acb4000PositioningConstants.StartUnitMask) != 0)
            {
                _parametersLoaded[Unit] = false;
                _completeAfterParameterAcquisition = true;
            }
        }
        if (_code != Acb4000CommandCode.TestUnitReady && !LoadParameters(drive)) return;
        if (_code is Acb4000CommandCode.Read or Acb4000CommandCode.ReadLong
            or Acb4000CommandCode.Write or Acb4000CommandCode.WriteLong or Acb4000CommandCode.WriteAndVerify
            or Acb4000CommandCode.Verify or Acb4000CommandCode.ReadCapacity
            or Acb4000CommandCode.TranslateOrExpandedWriteBuffer or Acb4000CommandCode.SearchDataEqual)
        {
            if (!_hasFormat[Unit]) { Complete(Acb4000Constants.BlownFormat); return; }
        }
        switch (_code)
        {
            case Acb4000CommandCode.Rezero:
                BeginRezeroCommand();
                break;
            case Acb4000CommandCode.Seek:
                BeginSeekCommand();
                break;
            case Acb4000CommandCode.StartStop:
                BeginParkingCommand();
                break;
            case Acb4000CommandCode.TranslateOrExpandedWriteBuffer:
                BeginTranslation();
                break;
            case Acb4000CommandCode.SearchDataEqual:
                BeginSearchData();
                break;
            case Acb4000CommandCode.TestUnitReady:
                Complete(!ReservedShort() ? Acb4000Constants.BadArgument : _driveWriteFault ? Acb4000Constants.WriteFault : Acb4000Constants.NoSense);
                break;
            case Acb4000CommandCode.ModeSelect:
                BeginModeSelect();
                break;
            case Acb4000CommandCode.ModeSense:
                ModeSenseReply();
                break;
            case Acb4000CommandCode.Format:
                BeginFormat();
                break;
            case Acb4000CommandCode.Read:
            case Acb4000CommandCode.ReadLong:
                if (!ValidBlockCommand()) { Complete(Acb4000Constants.BadArgument); return; }
                _readingDisk = true;
                ReadBlock();
                break;
            case Acb4000CommandCode.Write:
            case Acb4000CommandCode.WriteLong:
            case Acb4000CommandCode.WriteAndVerify:
                if (!ValidBlockCommand()) { Complete(Acb4000Constants.BadArgument); return; }
                if (!AddressAvailable()) { Complete(Acb4000Constants.IllegalAddress, true); return; }
                if (drive.IsReadOnly || _driveWriteFault) { Complete(Acb4000Constants.WriteFault, true); return; }
                _writingDisk = true;
                Receive(BlockSize);
                break;
            case Acb4000CommandCode.Verify:
                if (!ValidBlockCommand()) { Complete(Acb4000Constants.BadArgument); return; }
                SetStage(Acb4000Stage.Verify);
                break;
            case Acb4000CommandCode.ReadCapacity:
                CapacityReply();
                break;
            default:
                Complete(Acb4000Constants.InvalidCommand);
                break;
        }
    }

    private bool ReservedShort(bool allocation = false) => (_command[Acb4000Constants.UnitOffset] & Acb4000Constants.ShortAddressMask) == 0
        && _command[Acb4000Constants.ShortAddressMiddleOffset] == 0 && _command[Acb4000Constants.ShortAddressLowOffset] == 0 && (allocation || _command[Acb4000Constants.ShortCountOffset] == 0);

    private bool ValidBlockCommand() => _commandLength == Acb4000Constants.ShortCdbLength
        || (_command[Acb4000Constants.UnitOffset] & Acb4000Constants.ShortAddressMask) == 0 && _command[Acb4000Constants.LongReservedOffset] == 0;

    private void SenseReply()
    {
        var length = Math.Max(Acb4000Constants.MinimumSenseLength, (int)_command[Acb4000Constants.ShortCountOffset]);
        _buffer.AsSpan(0, length).Clear();
        _buffer[Acb4000Constants.SenseCodeOffset] = (byte)(_sense[Unit] | (_senseAddressValid[Unit] ? Acb4000Constants.SenseAddressValid : 0));
        _buffer[Acb4000Constants.SenseUnitAddressOffset] = (byte)(((uint)Unit << Acb4000Constants.LunShift) | ((_senseAddress[Unit] >> Acb4000Constants.AddressHighShift) & Acb4000Constants.ShortAddressMask));
        _buffer[Acb4000Constants.SenseAddressMiddleOffset] = (byte)(_senseAddress[Unit] >> Acb4000Constants.AddressMiddleShift);
        _buffer[Acb4000Constants.SenseAddressLowOffset] = (byte)_senseAddress[Unit];
        _sense[Unit] = Acb4000Constants.NoSense;
        _senseAddress[Unit] = 0;
        _senseAddressValid[Unit] = false;
        Reply(length);
    }

    private void CapacityReply()
    {
        var drive = Drive!;
        if ((_command[Acb4000Constants.UnitOffset] & Acb4000Constants.ShortAddressMask) != 0 || _command[Acb4000Constants.LongReservedOffset] != 0 || _command[Acb4000Constants.LongCountOffset] != 0 || _command[Acb4000Constants.CapacityPmiOffset] > 1)
        { Complete(Acb4000Constants.BadArgument); return; }
        var blocks = drive.CapacityBytes / BlockSize;
        if (blocks <= 0) { Complete(Acb4000Constants.NotReady); return; }
        var last = blocks - 1;
        if (_command[Acb4000Constants.CapacityPmiOffset] != 0)
        {
            if (!AddressAvailable()) { Complete(Acb4000Constants.IllegalAddress, true); return; }
            var cylinderBlocks = (long)drive.Heads * drive.SectorsPerTrack * drive.SectorSize / BlockSize;
            if (cylinderBlocks <= 0) { Complete(Acb4000Constants.BadArgument); return; }
            last = Math.Min(last, (_address / cylinderBlocks + 1) * cylinderBlocks);
        }
        BinaryPrimitives.WriteUInt32BigEndian(_buffer, (uint)Math.Min(last, uint.MaxValue));
        BinaryPrimitives.WriteUInt32BigEndian(_buffer.AsSpan(Acb4000Constants.CapacityBlockSizeOffset), (uint)BlockSize);
        Reply(Acb4000Constants.CapacityResponseLength);
    }
}
