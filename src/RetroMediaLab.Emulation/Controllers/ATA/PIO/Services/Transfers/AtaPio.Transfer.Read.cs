using RetroMediaLab.Emulation.Controllers.ATA.PIO.Enums;
using C = RetroMediaLab.Emulation.Controllers.ATA.PIO.Constants.AtaConstants;
using System.Buffers.Binary;
using System.IO;

namespace RetroMediaLab.Emulation.Controllers.ATA.PIO.Services;

public sealed partial class AtaPio
{
    private ushort ReadData()
    {
        if (_phase != AtaPhase.Sending || !Drq) return C.OpenBusWord;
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
            value = BinaryPrimitives.ReadUInt16LittleEndian(buffer.AsSpan(_offset, C.WordBytes));
            _offset += C.WordBytes;
        }
        if (!_dataOnly && (_offset & (C.SectorBytes - 1)) == 0) CompleteSector();
        if (_offset == _length)
        {
            if (_dataOnly || _remaining == 0 || _transferError != 0) Finish(_transferError, interrupt: false);
            else Schedule(AtaPhase.Reading);
        }
        return value;
    }

    private void PrepareRead()
    {
        if (!TryAddress(out var block)) { Finish(C.IdNotFound); return; }
        var capacity = Capacity;
        var sectors = Math.Min(_remaining, _command == AtaCommand.ReadMultiple ? Current.Multiple : 1);
        var loaded = 0;
        _transferError = 0;
        try
        {
            for (; loaded < sectors; loaded++)
            {
                if (block + loaded >= capacity) { _transferError = C.IdNotFound; break; }
                Position(block + loaded, writing: false);
                if (!ReadBlock(block + loaded, Current.Buffer.AsSpan(loaded * C.SectorBytes, C.SectorBytes)))
                    _transferError = C.Uncorrectable;
                Current.Reads++;
            }
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException or ArgumentException)
        {
            _transferError = C.Uncorrectable;
        }
        if (loaded == 0) Finish(_transferError);
        else SendBuffer(loaded * C.SectorBytes, dataOnly: false);
    }
}
