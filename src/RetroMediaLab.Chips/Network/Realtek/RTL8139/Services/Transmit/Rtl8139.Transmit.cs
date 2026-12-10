namespace RetroMediaLab.Chips.Network.Realtek.RTL8139;

public sealed partial class Rtl8139
{
    private static bool TransmitterEnabled(Rtl8139State state) => (state.ChipCommand & CmdTxEnb) != 0;

    private static void Transmit(Rtl8139State state)
    {
        if (TransmitOne(state, (int)state.CurrentTxDescriptor))
            state.CurrentTxDescriptor = (state.CurrentTxDescriptor + 1) % 4;
        else
            Log($"transmitter queue stalled, current TxDesc = {state.CurrentTxDescriptor}");
    }
}
