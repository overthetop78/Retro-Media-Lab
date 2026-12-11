using RetroMediaLab.Chips.Common.Memory;
using RetroMediaLab.Chips.Common.Registers;
using System.Buffers.Binary;
using RetroMediaLab.Chips.Common.Diagnostics;

namespace RetroMediaLab.Chips.Controllers.Sanyo.LC8951;
public sealed partial class Lc8951
{
    private byte GetDmaIndex() => _bus.CaptureTransfer(cdc.dma_w, cdc.halted_dma_w);
    public int SaveContext(Span<byte> state)
    {
        if (state.Length < ContextSize)
            throw new ChipException(ChipError.BufferTooSmall, ComponentName, nameof(state), ContextSize);
        if (_serialState is { Decoding: true })
            throw new ChipException(ChipError.OperationInProgress, ComponentName, Lc8951Diagnostics.DecoderCallback);
        if (_hostState is { ReadAccepted: true, ReadHigh: true })
            throw new ChipException(ChipError.OperationInProgress, ComponentName, Lc8951Diagnostics.HostCallback);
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
            offset += ContextCycleBytes;
        }

        cdc.ram.CopyTo(state[offset..]);
        offset += cdc.ram.Length;
        state[offset++] = GetDmaIndex();
        SaveExtendedContext(state[offset..]);
        return ContextSize;
    }

    private static void PutRegister(Span<byte> state, ref int offset, Register16 register)
    {
        BinaryPrimitives.WriteUInt16LittleEndian(state[offset..], register.Word);
        offset += ContextRegisterBytes;
    }
}
