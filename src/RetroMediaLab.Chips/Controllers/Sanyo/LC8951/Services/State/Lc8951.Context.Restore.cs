using RetroMediaLab.Chips.Common.Memory;
using RetroMediaLab.Chips.Common.Registers;
using System.Buffers.Binary;

namespace RetroMediaLab.Chips.Controllers.Sanyo.LC8951;
public sealed partial class Lc8951
{
    public int LoadContext(ReadOnlySpan<byte> state)
    {
        if (state.Length < ContextSize)
            throw new ArgumentException("CDC context buffer is too short.", nameof(state));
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
            offset += 4;
        }

        state.Slice(offset, cdc.ram.Length).CopyTo(cdc.ram);
        offset += cdc.ram.Length;
        byte index = state[offset++];
        cdc.dma_w = index switch
        {
            1 => pcm_ram_dma_w,
            2 => prg_ram_dma_w,
            3 => word_ram_0_dma_w,
            4 => word_ram_1_dma_w,
            5 => word_ram_2M_dma_w,
            _ => null
        };
        cdc.halted_dma_w = index switch
        {
            6 => prg_ram_dma_w,
            7 => word_ram_2M_dma_w,
            _ => null
        };
        cdc.irq = unchecked((byte)(~cdc.ifstat & cdc.ifctrl & 0x60));
        return offset;
    }

    private static Register16 GetRegister(ReadOnlySpan<byte> state, ref int offset)
    {
        ushort value = BinaryPrimitives.ReadUInt16LittleEndian(state[offset..]);
        offset += 2;
        return value;
    }
}
