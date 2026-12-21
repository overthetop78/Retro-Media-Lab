using System.IO;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Buffers;

namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast.Hardware.GDROM;
internal sealed unsafe partial class GdRom
{
    private sealed partial class DmaBuffer
    {
        private readonly GdRom _drive;
        internal DmaBuffer(GdRom drive) => _drive = drive;
        internal void Fill(ref ReadParameters parameters)
        {
            if (!IsEmpty)
                return;
            _index = 0;
            Verify(parameters.RemainingSectors > 0);
            uint count = Math.Min(parameters.RemainingSectors, SectorCount);
            _size = count * parameters.SectorType;
            _drive.Media.ReadSector(_cache.AsMemory(0, checked((int)_size)), parameters.StartSector, count, parameters.SectorType);
            parameters.StartSector += count;
            parameters.RemainingSectors -= count;
        }

        internal ReadOnlySpan<byte> Read(uint length)
        {
            Verify(length <= _size);
            ReadOnlySpan<byte> data = _cache.AsSpan((int)_index, (int)length);
            _index += length;
            _size -= length;
            return data;
        }

        internal void Serialize(BinaryWriter writer)
        {
            writer.Write(_size);
            writer.Write(_cache.AsSpan((int)_index, (int)_size));
        }

        internal void Deserialize(BinaryReader reader, int version)
        {
            if (version < PioPayloadContextVersion)
            {
                _index = reader.ReadUInt32();
                _size = reader.ReadUInt32();
                if (_index >= _cache.Length)
                    Clear();
                else
                    _size = Math.Min(_size, (uint)_cache.Length - _index);
                reader.BaseStream.ReadExactly(_cache);
                reader.BaseStream.Seek(GdRomMediaConstants.RawSectorSize * SectorCount, SeekOrigin.Current);
            }
            else
            {
                _index = 0;
                _size = reader.ReadUInt32();
                if (_size > _cache.Length)
                    throw new InvalidDataException(GdRomDiagnostics.InvalidGDROMDMABufferSize);
                reader.BaseStream.ReadExactly(_cache.AsSpan(0, (int)_size));
            }
        }

        private const uint SectorCount = 16;
        private readonly byte[] _cache = new byte[GdRomMediaConstants.RawSectorSize * SectorCount];
        private uint _index;
        private uint _size;

        internal bool IsEmpty => _size == 0;
        internal uint Size => _size;

        internal void Clear()
        {
            _size = 0;
            _index = 0;
        }
    }
}
