using System.IO;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Buffers;

namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast.Hardware.GDROM;
internal static unsafe partial class GdRom
{
    internal static void DeserializeAudioSamples(BinaryReader reader)
    {
        reader.BaseStream.ReadExactly(MemoryMarshal.AsBytes(CddaSector.AsSpan()));
        uint cddaIndex = reader.ReadUInt32();
        if (cddaIndex > CddaSize || (cddaIndex & 1) != 0)
            throw new InvalidDataException(GdRomDiagnostics.InvalidGDROMCDDASampleIndex);
        _cddaIndex = cddaIndex;
    }

    internal static void Deserialize(BinaryReader reader, int version)
    {
        reader.BaseStream.ReadExactly(MemoryMarshal.AsBytes(MemoryMarshal.CreateSpan(ref _hardware, 1)));
        SenseAsc = reader.ReadInt32();
        SenseAscq = reader.ReadInt32();
        SenseKey = reader.ReadInt32();
        reader.BaseStream.ReadExactly(MemoryMarshal.AsBytes(MemoryMarshal.CreateSpan(ref _packet, 1)));
        _setModeOffset = reader.ReadUInt32();
        reader.BaseStream.ReadExactly(MemoryMarshal.AsBytes(MemoryMarshal.CreateSpan(ref _readParameters, 1)));
        if (version >= DmaBufferContextVersion)
        {
            Dma.Deserialize(reader, version);
        }
        else
        {
            reader.BaseStream.ReadExactly(MemoryMarshal.AsBytes(MemoryMarshal.CreateSpan(ref _packet, 1)));
            Dma.Clear();
        }

        Pio.Deserialize(reader, version);
        if (version < DriveModeFieldContextVersion)
            reader.BaseStream.Seek(sizeof(uint), SeekOrigin.Current);
        _ataCommand = reader.ReadByte();
        reader.BaseStream.ReadExactly(MemoryMarshal.AsBytes(MemoryMarshal.CreateSpan(ref _cdda, 1)));
        _state = (DriveState)reader.ReadInt32();
        _discType = (GdRomDiscType)reader.ReadInt32();
        _dataWriteMode = reader.ReadUInt32();
        _driveSelect = reader.ReadUInt32();
        _error.Raw = reader.ReadUInt32();
        _interruptReason.Raw = reader.ReadUInt32();
        _features.Raw = reader.ReadUInt32();
        _sectorCount.Raw = reader.ReadUInt32();
        _sectorNumber.Raw = reader.ReadUInt32();
        _status.Raw = reader.ReadUInt32();
        _byteCount.Full = reader.ReadUInt16();
        if (version >= ReaderContextVersion)
        {
            _deviceControl = reader.ReadByte();
            _commandInterruptPending = reader.ReadBoolean();
            _openRequested = reader.ReadBoolean();
            _scanStep = reader.ReadInt32();
            if (_scanStep is not (0 or 2 or 5 or 9 or 16 or -2 or -5 or -9 or -16))
                throw new InvalidDataException(GdRomDiagnostics.InvalidControlContext);
            Bus.RestoreEvent(reader, _schedulerId);
        }
        else
        {
            _deviceControl = 0;
            _commandInterruptPending = false;
            _openRequested = false;
            _scanStep = 0;
            Bus.RequestEvent(_schedulerId, -1);
        }
    }
}
