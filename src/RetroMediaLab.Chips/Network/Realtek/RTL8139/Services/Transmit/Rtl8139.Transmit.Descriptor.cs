namespace RetroMediaLab.Chips.Network.Realtek.RTL8139;

public sealed partial class Rtl8139
{
    private static bool TransmitOne(Rtl8139State state, int descriptor)
    {
        if (!TransmitterEnabled(state))
        {
            Log($"+++ cannot transmit from descriptor {descriptor}: transmitter disabled");
            return false;
        }
        if ((state.TxStatus[descriptor] & TxHostOwns) != 0)
        {
            Log($"+++ cannot transmit from descriptor {descriptor}: owned by host ({state.TxStatus[descriptor]:x8})");
            return false;
        }
        Log($"+++ transmitting from descriptor {descriptor}");
        int size = (int)(state.TxStatus[descriptor] & 0x1fff);
        Span<byte> buffer = stackalloc byte[0x2000];
        Log($"+++ transmit reading {size} bytes from host memory at 0x{state.TxAddr[descriptor]:x8}");
        state.Bus.ReadDma(state.TxAddr[descriptor], buffer[..size]);
        state.TxStatus[descriptor] |= TxHostOwns;
        state.TxStatus[descriptor] |= TxStatOK;
        TransferFrame(state, buffer[..size], false);
        Log($"+++ transmitted {size} bytes from descriptor {descriptor}");
        state.IntrStatus |= TxOK;
        UpdateIrq(state);
        return true;
    }
}
