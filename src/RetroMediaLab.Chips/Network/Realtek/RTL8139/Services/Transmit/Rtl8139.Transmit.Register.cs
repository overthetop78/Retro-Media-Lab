namespace RetroMediaLab.Chips.Network.Realtek.RTL8139;

public sealed partial class Rtl8139
{
    private static void WriteTxStatus(Rtl8139State state, int offset, uint value)
    {
        int descriptor = offset / 4;
        Log($"TxStatus write offset=0x{offset:x} val=0x{value:x8} descriptor={descriptor}");
        value &= ~0xff00c000u;
        value = SetMasked(value, 0x00c00000, state.TxStatus[descriptor]);
        state.TxStatus[descriptor] = value;
        Transmit(state);
    }

    private static uint ReadTxRegister(uint[] registers, int baseAddress, byte address, int size)
    {
        int register = (address - baseAddress) / 4;
        int offset = address & 3;
        if ((address & (size - 1)) != 0)
        {
            Log($"not implemented read for TxStatus/TxAddr addr=0x{address:x} size=0x{size:x}");
            return 0;
        }
        switch (size)
        {
            case 1:
            case 2:
            case 4:
                uint result = (uint)((registers[register] >> (offset * 8)) & ((1ul << (size * 8)) - 1));
                Log($"TxStatus/TxAddr[{register}] read addr=0x{address:x} size=0x{size:x} val=0x{result:x8}");
                return result;
            default:
                Log($"unsupported size 0x{size:x} of TxStatus/TxAddr reading");
                return 0;
        }
    }

    private static ushort ReadTxSummary(Rtl8139State state)
    {
        ushort result = 0;
        for (int i = 0; i < 4; i++)
        {
            uint status = state.TxStatus[i];
            if ((status & TxStatOK) != 0) result |= (ushort)(TSAD_TOK0 << i);
            if ((status & TxUnderrun) != 0) result |= (ushort)(TSAD_TUN0 << i);
            if ((status & TxAborted) != 0) result |= (ushort)(TSAD_TABT0 << i);
            if ((status & TxHostOwns) != 0) result |= (ushort)(TSAD_OWN0 << i);
        }
        Log($"TSAD read val=0x{result:x4}");
        return result;
    }

    private static void WriteTxAddress(Rtl8139State state, int offset, uint value)
    {
        Log($"TxAddr write offset=0x{offset:x} val=0x{value:x8}");
        state.TxAddr[offset / 4] = value;
    }

    private static uint ReadTxAddress(Rtl8139State state, int offset)
    {
        uint result = state.TxAddr[offset / 4];
        Log($"TxAddr read offset=0x{offset:x} val=0x{result:x8}");
        return result;
    }
}
