namespace RetroMediaLab.Chips.Controllers.Sanyo.LC8951;

public sealed partial class Lc8951
{
    public ushort PeekTransferWord()
    {
        int address = cdc.dac.Word & BufferWordAddressMask;
        return (ushort)((cdc.ram[address] << ByteBits) | cdc.ram[address + 1]);
    }

    public void AdvanceTransferWord()
    {
        unchecked
        {
            cdc.dac.Word += HostWordBytes;
            cdc.dbc.Word -= HostWordBytes;
            if ((short)cdc.dbc.Word < 0)
            {
                cdc.dbc.Word = ExhaustedByteCount;
                CompleteDataTransfer();
                _bus.CompleteTransfer(cdc.cycles[DmaCycleIndex], false);
            }
        }
    }

    private void CompleteDataTransfer()
    {
        cdc.ifstat |= DataTransferIdle;
        cdc.ifstat &= DataTransferInterruptClear;
        if ((cdc.ifctrl & DataTransferInterrupt) != 0)
        {
            if ((cdc.irq & DecoderInterrupt) != 0 && cdc.cycles[DmaCycleIndex] > cdc.cycles[IrqCycleIndex])
            {
                cdc.ifstat |= DecoderInterrupt;
                cdc.irq &= DecoderInterruptClear;
            }
            if (cdc.irq == 0) _bus.RequestInterrupt();
            cdc.irq |= DataTransferInterrupt;
        }
        if (_hostState is not null)
        {
            RefreshStatusHandshake();
            if (!_hostState.ReadAccepted) HostSignalsChanged?.Invoke();
        }
    }
}
