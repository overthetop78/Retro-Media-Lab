using System.IO;
using System.Runtime.InteropServices;

namespace RetroMediaLab.Chips.Memory;

internal sealed unsafe class RamRegion
{
    private byte* _data;
    private nuint _size;
    private bool _ownsMemory;

    internal void Allocate(nuint size)
    {
        _size = size;
        _data = (byte*)NativeMemory.AlignedAlloc(size, (nuint)Environment.SystemPageSize);
        _ownsMemory = true;
    }

    internal void Free()
    {
        _size = 0;
        if (_ownsMemory)
            NativeMemory.AlignedFree(_data);
        _data = null;
    }

    internal void SetRegion(byte* data, nuint size)
    {
        _data = data;
        _size = size;
        _ownsMemory = false;
    }

    internal void Zero() => NativeMemory.Clear(_data, _size);

    internal ref byte this[nuint index] => ref _data[index];

    internal void Serialize(BinaryWriter writer) => writer.Write(new ReadOnlySpan<byte>(_data, checked((int)_size)));

    internal void Deserialize(BinaryReader reader) => reader.BaseStream.ReadExactly(new Span<byte>(_data, checked((int)_size)));
}
