using RetroMediaLab.Chips.Common.Memory;
using RetroMediaLab.Chips.Common.Registers;
using System.Buffers.Binary;
using RetroMediaLab.Chips.Common.Diagnostics;

namespace RetroMediaLab.Chips.Controllers.Sanyo.LC8951;
public sealed partial class Lc8951
{
    public int LoadContext(ReadOnlySpan<byte> state)
    {
        if (!CanLoadContext(state))
            throw new ChipException(ChipError.InvalidContext, ComponentName, nameof(state));
        _signalGeneration++;
        int offset = 0;
        cdc.ifstat = state[offset++];
        cdc.ifctrl = state[offset++];
        cdc.dbc = GetRegister(state, ref offset);
        cdc.dac = GetRegister(state, ref offset);
        cdc.pt = GetRegister(state, ref offset);
        cdc.wa = GetRegister(state, ref offset);
        state.Slice(offset, cdc.ctrl.Length).CopyTo(cdc.ctrl);
        offset += cdc.ctrl.Length;
        state.Slice(offset, cdc.head.Length).CopyTo(cdc.head);
        offset += cdc.head.Length;
        state.Slice(offset, cdc.stat.Length).CopyTo(cdc.stat);
        offset += cdc.stat.Length;
        for (int i = 0; i < cdc.cycles.Length; i++)
        {
            cdc.cycles[i] = BinaryPrimitives.ReadInt32LittleEndian(state[offset..]);
            offset += ContextCycleBytes;
        }

        state.Slice(offset, cdc.ram.Length).CopyTo(cdc.ram);
        offset += cdc.ram.Length;
        byte index = state[offset++];
        _bus.RestoreTransfer(index, out cdc.dma_w, out cdc.halted_dma_w);
        cdc.irq = unchecked((byte)(~cdc.ifstat & cdc.ifctrl & InterruptMask));
        LoadExtendedContext(state[offset..]);
        return ContextSize;
    }

    private static Register16 GetRegister(ReadOnlySpan<byte> state, ref int offset)
    {
        ushort value = BinaryPrimitives.ReadUInt16LittleEndian(state[offset..]);
        offset += ContextRegisterBytes;
        return value;
    }
}
