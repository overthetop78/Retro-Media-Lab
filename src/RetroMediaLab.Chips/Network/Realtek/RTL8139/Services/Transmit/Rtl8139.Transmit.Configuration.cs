namespace RetroMediaLab.Chips.Network.Realtek.RTL8139;

public sealed partial class Rtl8139
{
    private static void WriteTxConfig(Rtl8139State state, uint value)
    {
        if (!TransmitterEnabled(state))
        {
            Log($"transmitter disabled; no TxConfig write val=0x{value:x8}");
            return;
        }
        Log($"TxConfig write val=0x{value:x8}");
        state.TxConfig = SetMasked(value, TxVersionMask | 0x8070f80f, state.TxConfig);
    }

    private static void WriteTxConfigByte(Rtl8139State state, uint value)
    {
        Log($"RTL8139C TxConfig via write(b) val=0x{value:x2}");
        WriteTxConfig(state, (state.TxConfig & 0xffffff00) | (value & 0xff));
    }

    private static uint ReadTxConfig(Rtl8139State state)
    {
        uint result = state.TxConfig;
        Log($"TxConfig read val=0x{result:x4}");
        return result;
    }
}
