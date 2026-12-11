using System.IO;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Buffers;

namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast.Hardware.GDROM;
internal static unsafe partial class GdRom
{
    private sealed partial class PioBuffer
    {
        internal void Serialize(BinaryWriter writer)
        {
            writer.Write((int)NextState);
            writer.Write(_index);
            writer.Write(_size);
            writer.Write(MemoryMarshal.AsBytes(_data.AsSpan())[..(int)Size]);
            writer.Write(PhaseLimit);
        }

        internal void Deserialize(BinaryReader reader, int version)
        {
            NextState = (DriveState)reader.ReadInt32();
            _index = reader.ReadUInt32();
            _size = reader.ReadUInt32();
            uint storedSize = _size;
            if (version < PioByteSizeContextVersion)
                _size = checked(storedSize * sizeof(ushort));
            if (_size > Capacity || _index > WordCount)
                throw new InvalidDataException(GdRomDiagnostics.InvalidGDROMPIOBufferState);
            Span<byte> data = MemoryMarshal.AsBytes(_data.AsSpan());
            data.Clear();
            reader.BaseStream.ReadExactly(version < PioPayloadContextVersion ? data : data[..(int)storedSize]);
            if (version is >= PioPayloadContextVersion and < PioByteSizeContextVersion && storedSize != 0)
                Trace.TraceWarning(string.Format(GdRomDiagnostics.GDROMPIOLegacyStateOnlyOf, storedSize, _size));
            PhaseLimit = version >= PioByteSizeContextVersion ? reader.ReadUInt16() : (ushort)0;
        }

        internal const uint Capacity = 64 * 1024;
        private readonly ushort[] _data = new ushort[Capacity / 2];
        private uint _index;
        private uint _size;
        internal PioBuffer() => Clear();
        internal DriveState NextState;
        internal bool IsEmpty => _size == 0;
        internal bool AtEnd => _index >= WordCount || _index >= _data.Length;
        private uint WordCount => (_size + 1) / sizeof(ushort);
        internal uint Size => _size;
        internal uint RemainingBytes => _size - Math.Min(_size, _index * sizeof(ushort));

        internal ushort PhaseLimit;
        internal void Clear()
        {
            NextState = DriveState.WaitCmd;
            PhaseLimit = 0;
            _size = 0;
            _index = 0;
        }

        internal ushort Read() => AtEnd ? (ushort)0 : _data[_index++];
        internal ReadOnlySpan<ushort> Data => _data;

        internal void Write(ushort value)
        {
            if (!AtEnd)
                _data[_index++] = value;
        }

        internal Span<ushort> Fill(uint size)
        {
            return ResetSize(size) ? _data.AsSpan(0, (int)WordCount) : Span<ushort>.Empty;
        }

        internal bool ResetSize(uint size)
        {
            if (size > Capacity)
            {
                Clear();
                return false;
            }

            _index = 0;
            _size = size;
            if ((size & 1) != 0)
                _data[size / sizeof(ushort)] = 0;
            return true;
        }
    }
}
