namespace RetroMediaLab.Chips.Network.Realtek.RTL8139;

public sealed partial class Rtl8139
{
    private static void TransferFrame(Rtl8139State state, ReadOnlySpan<byte> frame, bool interrupt)
    {
        if (frame.IsEmpty)
        {
            Log("+++ empty ethernet frame");
            return;
        }
        if ((state.TxConfig & TxLoopBack) == TxLoopBack)
        {
            Log("+++ transmit loopback mode");
            DoReceive(state, frame, interrupt);
        }
        else
            state.Bus.SendFrame(frame);
    }
}
