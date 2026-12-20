using System.Buffers.Binary;
using RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.Common.Hardware.Winchester.ACB4000.Interfaces;
using RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.Common.Hardware.Winchester.ACB4000.Enums;
using Acb4000Constants = RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.Common.Hardware.Winchester.ACB4000.Constants.Acb4000Constants;
using Acb4000SearchDataConstants = RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.Common.Hardware.Winchester.ACB4000.Constants.Acb4000SearchDataConstants;

namespace RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.Common.Hardware.Winchester.ACB4000.Services;

public sealed partial class Acb4000
{
    private readonly byte[] _searchPattern = new byte[Acb4000Constants.BufferSize];
    private bool _searchingData;
    private bool _receivingSearchPattern;
    private bool _searchInverted;
    private IAcb4000Storage? _searchDataDrive;

    private void BeginSearchData()
    {
        if ((_command[Acb4000Constants.UnitOffset] & Acb4000Constants.ShortAddressMask & ~Acb4000SearchDataConstants.InvertMask) != 0
            || _command[Acb4000Constants.LongReservedOffset] != 0) { Complete(Acb4000Constants.BadArgument); return; }
        if (!AddressAvailable()) { Complete(Acb4000Constants.IllegalAddress, true); return; }
        _searchInverted = (_command[Acb4000Constants.UnitOffset] & Acb4000SearchDataConstants.InvertMask) != 0;
        _receivingSearchPattern = false;
        _searchDataDrive = Drive;
        Receive(Acb4000SearchDataConstants.HeaderLength);
    }

    private void ContinueSearchData()
    {
        if (!ReferenceEquals(Drive, _searchDataDrive) || !_driveReady[Unit])
        { Complete(Acb4000Constants.NotReady); return; }
        if (!_receivingSearchPattern)
        {
            var header = _buffer.AsSpan(0, Acb4000SearchDataConstants.HeaderLength);
            var recordSize = BinaryPrimitives.ReadUInt32BigEndian(header[Acb4000SearchDataConstants.RecordSizeOffset..]);
            var count = BinaryPrimitives.ReadUInt32BigEndian(header[Acb4000SearchDataConstants.RecordCountOffset..]);
            if (recordSize != 0 && recordSize != BlockSize
                || BinaryPrimitives.ReadUInt32BigEndian(header[Acb4000SearchDataConstants.FirstRecordOffset..]) != 0
                || count == 0 || count > RemainingBlocks
                || BinaryPrimitives.ReadUInt16BigEndian(header[Acb4000SearchDataConstants.ArgumentLengthOffset..]) != BlockSize + Acb4000SearchDataConstants.ArgumentOverhead
                || BinaryPrimitives.ReadUInt32BigEndian(header[Acb4000SearchDataConstants.DisplacementOffset..]) != 0
                || BinaryPrimitives.ReadUInt16BigEndian(header[Acb4000SearchDataConstants.PatternLengthOffset..]) != BlockSize)
            { Complete(Acb4000Constants.BadArgument); return; }
            RemainingBlocks = (int)count;
            _receivingSearchPattern = true;
            Receive(BlockSize);
            return;
        }
        _buffer.AsSpan(0, BlockSize).CopyTo(_searchPattern);
        _receivingSearchPattern = false;
        _searchingData = true;
        ReadBlock();
    }

    private bool CheckSearchDataDrive()
    {
        if (ReferenceEquals(Drive, _searchDataDrive) && _driveReady[Unit]) return true;
        _searchingData = false;
        Complete(Acb4000Constants.NotReady);
        return false;
    }

    private void SearchDataBlock(bool valid)
    {
        if (!valid)
        {
            // The SEARCH firmware retries the block three times, without READ's burst correction.
            if (++_readAttempts < Acb4000SearchDataConstants.DataReadAttempts)
            {
                _searchBudget.Begin(Drive!.SectorsPerTrack);
                _readChannel.BeginIdRead();
                return;
            }
            _searchingData = false;
            Complete(Acb4000Constants.UncorrectableData, true);
            return;
        }
        var equal = _buffer.AsSpan(0, BlockSize).SequenceEqual(_searchPattern.AsSpan(0, BlockSize));
        if (equal != _searchInverted)
        {
            _searchingData = false;
            // 1737–173E sets valid address and Equal status; the four-byte firmware sense code is zero.
            _sense[Unit] = Acb4000Constants.NoSense;
            _senseAddress[Unit] = _address;
            _senseAddressValid[Unit] = _address <= Acb4000Constants.MaximumShortAddress;
            CompleteStatus(Acb4000Constants.EqualStatus);
            return;
        }
        if (--RemainingBlocks == 0)
        {
            _searchingData = false;
            Complete();
            return;
        }
        if (AdvanceAddress()) SetStage(Acb4000Stage.SearchData);
    }
}
