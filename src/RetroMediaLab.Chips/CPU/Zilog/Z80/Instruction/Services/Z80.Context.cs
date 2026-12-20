using System.Buffers.Binary;

namespace RetroMediaLab.Chips.CPU.Zilog.Z80.Instruction;

public sealed partial class CpuZ80<TBus> where TBus : class, ICpuZ80Bus
{
    public static int ContextSize => IntPtr.Size == 8 ? 88 : 76;

    public int SaveContext(Span<byte> destination)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(destination.Length, ContextSize, nameof(destination));
        destination.Clear();
        int offset = 0;
        WriteContextPair(destination, ref offset, _state.pc);
        WriteContextPair(destination, ref offset, _state.sp);
        WriteContextPair(destination, ref offset, _state.af);
        WriteContextPair(destination, ref offset, _state.bc);
        WriteContextPair(destination, ref offset, _state.de);
        WriteContextPair(destination, ref offset, _state.hl);
        WriteContextPair(destination, ref offset, _state.ix);
        WriteContextPair(destination, ref offset, _state.iy);
        WriteContextPair(destination, ref offset, _state.wz);
        WriteContextPair(destination, ref offset, _state.af2);
        WriteContextPair(destination, ref offset, _state.bc2);
        WriteContextPair(destination, ref offset, _state.de2);
        WriteContextPair(destination, ref offset, _state.hl2);
        destination[offset++] = (byte)_state.r;
        destination[offset++] = (byte)_state.r2;
        destination[offset++] = (byte)_state.iff1;
        destination[offset++] = (byte)_state.iff2;
        destination[offset++] = (byte)_state.halt;
        destination[offset++] = (byte)_state.im;
        destination[offset++] = (byte)_state.i;
        destination[offset++] = (byte)_state.nmi_state;
        destination[offset++] = (byte)_state.nmi_pending;
        destination[offset++] = (byte)_state.irq_state;
        destination[offset++] = (byte)_state.after_ei;
        offset = (offset + 3) & ~3;
        BinaryPrimitives.WriteUInt32LittleEndian(destination[offset..], _state.cycles);
        return ContextSize;
    }

    /// <summary>Restores guest data while retaining the owner's bus and interrupt bindings.</summary>
    public int LoadContext(ReadOnlySpan<byte> source)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(source.Length, ContextSize, nameof(source));
        int offset = 0;
        _state.pc = ReadContextPair(source, ref offset);
        _state.sp = ReadContextPair(source, ref offset);
        _state.af = ReadContextPair(source, ref offset);
        _state.bc = ReadContextPair(source, ref offset);
        _state.de = ReadContextPair(source, ref offset);
        _state.hl = ReadContextPair(source, ref offset);
        _state.ix = ReadContextPair(source, ref offset);
        _state.iy = ReadContextPair(source, ref offset);
        _state.wz = ReadContextPair(source, ref offset);
        _state.af2 = ReadContextPair(source, ref offset);
        _state.bc2 = ReadContextPair(source, ref offset);
        _state.de2 = ReadContextPair(source, ref offset);
        _state.hl2 = ReadContextPair(source, ref offset);
        _state.r = source[offset++];
        _state.r2 = source[offset++];
        _state.iff1 = source[offset++];
        _state.iff2 = source[offset++];
        _state.halt = source[offset++];
        _state.im = source[offset++];
        _state.i = source[offset++];
        _state.nmi_state = source[offset++];
        _state.nmi_pending = source[offset++];
        _state.irq_state = source[offset++];
        _state.after_ei = source[offset++];
        offset = (offset + 3) & ~3;
        _state.cycles = BinaryPrimitives.ReadUInt32LittleEndian(source[offset..]);
        return ContextSize;
    }

    private static void WriteContextPair(Span<byte> destination, ref int offset, CpuZ80Pair value)
    {
        BinaryPrimitives.WriteUInt32LittleEndian(destination[offset..], unchecked((uint)value.Data));
        offset += sizeof(uint);
    }

    private static CpuZ80Pair ReadContextPair(ReadOnlySpan<byte> source, ref int offset)
    {
        var value = new CpuZ80Pair { Data = unchecked((int)BinaryPrimitives.ReadUInt32LittleEndian(source[offset..])) };
        offset += sizeof(uint);
        return value;
    }
}
