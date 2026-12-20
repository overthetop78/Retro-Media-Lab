using System.IO;
using System.Runtime.InteropServices;

namespace RetroMediaLab.Chips.Memory;

public sealed unsafe class RamRegion
{
    private byte* _data;
    private nuint _size;
    private bool _ownsMemory;

    internal nuint Size => _size;

    public void Allocate(nuint size)
    {
        _size = size;
        _data = (byte*)NativeMemory.AlignedAlloc(size, (nuint)Environment.SystemPageSize);
        _ownsMemory = true;
    }

    public void Free()
    {
        _size = 0;
        if (_ownsMemory)
            NativeMemory.AlignedFree(_data);
        _data = null;
    }

    public void SetRegion(byte* data, nuint size)
    {
        _data = data;
        _size = size;
        _ownsMemory = false;
    }

    public void Zero() => NativeMemory.Clear(_data, _size);

    public ref byte this[nuint index] => ref _data[index];

    public void Serialize(BinaryWriter writer) => writer.Write(new ReadOnlySpan<byte>(_data, checked((int)_size)));

    public void Deserialize(BinaryReader reader) => reader.BaseStream.ReadExactly(new Span<byte>(_data, checked((int)_size)));
}
