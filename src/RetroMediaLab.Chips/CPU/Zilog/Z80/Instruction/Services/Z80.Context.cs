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
        WriteContextPair(destination, ref offset, _executionState.Registers.pc);
        WriteContextPair(destination, ref offset, _executionState.Registers.sp);
        WriteContextPair(destination, ref offset, _executionState.Registers.af);
        WriteContextPair(destination, ref offset, _executionState.Registers.bc);
        WriteContextPair(destination, ref offset, _executionState.Registers.de);
        WriteContextPair(destination, ref offset, _executionState.Registers.hl);
        WriteContextPair(destination, ref offset, _executionState.Registers.ix);
        WriteContextPair(destination, ref offset, _executionState.Registers.iy);
        WriteContextPair(destination, ref offset, _executionState.Registers.wz);
        WriteContextPair(destination, ref offset, _executionState.Registers.af2);
        WriteContextPair(destination, ref offset, _executionState.Registers.bc2);
        WriteContextPair(destination, ref offset, _executionState.Registers.de2);
        WriteContextPair(destination, ref offset, _executionState.Registers.hl2);
        destination[offset++] = (byte)_executionState.Registers.r;
        destination[offset++] = (byte)_executionState.Registers.r2;
        destination[offset++] = (byte)_executionState.Registers.iff1;
        destination[offset++] = (byte)_executionState.Registers.iff2;
        destination[offset++] = (byte)_executionState.Registers.halt;
        destination[offset++] = (byte)_executionState.Registers.im;
        destination[offset++] = (byte)_executionState.Registers.i;
        destination[offset++] = (byte)_executionState.Registers.nmi_state;
        destination[offset++] = (byte)_executionState.Registers.nmi_pending;
        destination[offset++] = (byte)_executionState.Registers.irq_state;
        destination[offset++] = (byte)_executionState.Registers.after_ei;
        offset = (offset + 3) & ~3;
        BinaryPrimitives.WriteUInt32LittleEndian(destination[offset..], _executionState.Registers.cycles);
        return ContextSize;
    }

    /// <summary>Restores guest data while retaining the owner's bus and interrupt bindings.</summary>
    public int LoadContext(ReadOnlySpan<byte> source)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(source.Length, ContextSize, nameof(source));
        int offset = 0;
        _executionState.Registers.pc = ReadContextPair(source, ref offset);
        _executionState.Registers.sp = ReadContextPair(source, ref offset);
        _executionState.Registers.af = ReadContextPair(source, ref offset);
        _executionState.Registers.bc = ReadContextPair(source, ref offset);
        _executionState.Registers.de = ReadContextPair(source, ref offset);
        _executionState.Registers.hl = ReadContextPair(source, ref offset);
        _executionState.Registers.ix = ReadContextPair(source, ref offset);
        _executionState.Registers.iy = ReadContextPair(source, ref offset);
        _executionState.Registers.wz = ReadContextPair(source, ref offset);
        _executionState.Registers.af2 = ReadContextPair(source, ref offset);
        _executionState.Registers.bc2 = ReadContextPair(source, ref offset);
        _executionState.Registers.de2 = ReadContextPair(source, ref offset);
        _executionState.Registers.hl2 = ReadContextPair(source, ref offset);
        _executionState.Registers.r = source[offset++];
        _executionState.Registers.r2 = source[offset++];
        _executionState.Registers.iff1 = source[offset++];
        _executionState.Registers.iff2 = source[offset++];
        _executionState.Registers.halt = source[offset++];
        _executionState.Registers.im = source[offset++];
        _executionState.Registers.i = source[offset++];
        _executionState.Registers.nmi_state = source[offset++];
        _executionState.Registers.nmi_pending = source[offset++];
        _executionState.Registers.irq_state = source[offset++];
        _executionState.Registers.after_ei = source[offset++];
        offset = (offset + 3) & ~3;
        _executionState.Registers.cycles = BinaryPrimitives.ReadUInt32LittleEndian(source[offset..]);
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
