using RetroMediaLab.Emulation.Controllers.ATA.PIO.Enums;
using C = RetroMediaLab.Emulation.Controllers.ATA.PIO.Constants.AtaConstants;
using System.Buffers.Binary;
using System.IO;

namespace RetroMediaLab.Emulation.Controllers.ATA.PIO.Services;

public sealed partial class AtaPio
{
    private void WriteData(ushort value)
    {
        if (_phase != AtaPhase.Receiving || !Drq) return;
        var drive = Current;
        var buffer = drive.Buffer;
        if (drive.EightBit) buffer[_offset++] = (byte)value;
        else
        {
            BinaryPrimitives.WriteUInt16LittleEndian(buffer.AsSpan(_offset, C.WordBytes), value);
            _offset += C.WordBytes;
        }
        if (_offset != _length) return;
        if (_dataOnly)
        {
            Finish();
            return;
        }
        _committed = 0;
        Schedule(AtaPhase.Committing, writing: true);
    }

    private void PrepareWrite()
    {
        if (!TryAddress(out _)) { Finish(C.IdNotFound); return; }
        if (Current.Image!.IsReadOnly) { Finish(C.AbortError, writeFault: true); return; }
        var sectors = Math.Min(_remaining, _command == AtaCommand.WriteMultiple ? Current.Multiple : 1);
        ReceiveBuffer(sectors * C.SectorBytes, interrupt: !_firstWrite);
        _firstWrite = false;
    }

    private void CommitSector()
    {
        if (!TryAddress(out var block)) { Finish(C.IdNotFound); return; }
        if (Current.Image!.IsReadOnly) { Finish(C.AbortError, writeFault: true); return; }
        try
        {
            Position(block, writing: true);
            WriteBlock(block, Current.Buffer.AsSpan(_committed, C.SectorBytes));
            Current.Writes++;
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException or ArgumentException)
        {
            Finish(C.AbortError, writeFault: true);
            return;
        }
        _committed += C.SectorBytes;
        CompleteSector();
        if (_remaining == 0) Finish();
        else if (_committed < _length) Schedule(AtaPhase.Committing, writing: true);
        else PrepareWrite();
    }
}
