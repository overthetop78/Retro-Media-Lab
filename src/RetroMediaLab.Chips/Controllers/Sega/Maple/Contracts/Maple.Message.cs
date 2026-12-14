using RetroMediaLab.Chips.CPU.Hitachi.SH4;
using static RetroMediaLab.Chips.Controllers.Sega.Maple.MapleProtocol;
using System.IO;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

namespace RetroMediaLab.Chips.Controllers.Sega.Maple;

[StructLayout(LayoutKind.Sequential, Pack = 1, Size = 1024)]
public unsafe struct MapleMessage
{
    public byte Command;
    public byte Destination;
    public byte Origin;
    public byte Size;
    public fixed byte Data[1020];

    public readonly uint GetDataSize() => (uint)Size * 4;

    public void PushData<T>(T value) where T : unmanaged
    {
        Sh4HostRuntime.Verify(sizeof(T) >= 4, "sizeof(T) >= 4");
        PushData(new ReadOnlySpan<byte>(&value, sizeof(T)));
    }

    public void PushData(ReadOnlySpan<byte> source)
    {
        int offset = Size * 4;
        fixed (byte* data = Data)
            source.CopyTo(new Span<byte>(data + offset, source.Length));
        offset += source.Length;
        Size = unchecked((byte)((offset + 3) / 4));
    }

    public T ReadData<T>(int index = 0) where T : unmanaged
    {
        fixed (byte* data = Data)
            return Unsafe.ReadUnaligned<T>(data + index * sizeof(T));
    }
}
