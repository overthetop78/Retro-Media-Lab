namespace RetroMediaLab.Chips.Network.Realtek.RTL8139;

public sealed partial class Rtl8139
{
    private static bool RxWrap(Rtl8139State state) => (state.RxConfig & (1 << 7)) != 0;
    private static void ResetReceiveRing(Rtl8139State state, uint size)
    {
        state.RxBufferSize = size;
        state.RxBufPtr = 0;
        state.RxBufAddr = 0;
    }

    private static bool IsReceiveBufferEmpty(Rtl8139State state)
    {
        int unread = (int)Mod2(unchecked(state.RxBufferSize + state.RxBufAddr - state.RxBufPtr), state.RxBufferSize);
        if (unread != 0)
        {
            Log($"receiver buffer data available 0x{unread:x4}");
            return false;
        }
        Log("receiver buffer is empty");
        return true;
    }
}
