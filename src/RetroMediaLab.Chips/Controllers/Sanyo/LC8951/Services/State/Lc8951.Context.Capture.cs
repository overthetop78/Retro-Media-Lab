using RetroMediaLab.Chips.Common.Memory;
using RetroMediaLab.Chips.Common.Registers;
using System.Buffers.Binary;

namespace RetroMediaLab.Chips.Controllers.Sanyo.LC8951;
public sealed partial class Lc8951
{
    private byte GetDmaIndex() => cdc.dma_w == pcm_ram_dma_w ? (byte)1 : cdc.dma_w == prg_ram_dma_w ? (byte)2 : cdc.dma_w == word_ram_0_dma_w ? (byte)3 : cdc.dma_w == word_ram_1_dma_w ? (byte)4 : cdc.dma_w == word_ram_2M_dma_w ? (byte)5 : cdc.halted_dma_w == prg_ram_dma_w ? (byte)6 : cdc.halted_dma_w == word_ram_2M_dma_w ? (byte)7 : (byte)0;
    public int SaveContext(Span<byte> state)
    {
        if (state.Length < ContextSize)
            throw new ArgumentException("CDC context buffer is too short.", nameof(state));
        int offset = 0;
        state[offset++] = cdc.ifstat;
        state[offset++] = cdc.ifctrl;
        PutRegister(state, ref offset, cdc.dbc);
        PutRegister(state, ref offset, cdc.dac);
        PutRegister(state, ref offset, cdc.pt);
        PutRegister(state, ref offset, cdc.wa);
        cdc.ctrl.CopyTo(state[offset..]);
        offset += cdc.ctrl.Length;
        cdc.head.CopyTo(state[offset..]);
        offset += cdc.head.Length;
        cdc.stat.CopyTo(state[offset..]);
        offset += cdc.stat.Length;
        foreach (int cycle in cdc.cycles)
        {
            BinaryPrimitives.WriteInt32LittleEndian(state[offset..], cycle);
            offset += 4;
        }

        cdc.ram.CopyTo(state[offset..]);
        offset += cdc.ram.Length;
        state[offset++] = GetDmaIndex();
        return offset;
    }

    private static void PutRegister(Span<byte> state, ref int offset, Register16 register)
    {
        BinaryPrimitives.WriteUInt16LittleEndian(state[offset..], register.Word);
        offset += 2;
    }
}
