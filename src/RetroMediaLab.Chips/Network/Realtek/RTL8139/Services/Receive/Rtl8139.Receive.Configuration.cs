namespace RetroMediaLab.Chips.Network.Realtek.RTL8139;

public sealed partial class Rtl8139
{
    private static void WriteRxConfig(Rtl8139State state, uint value)
    {
        Log($"RxConfig write val=0x{value:x8}");
        state.RxConfig = SetMasked(value, 0xf0fc0040, state.RxConfig);
        ResetReceiveRing(state, 8192u << (int)((state.RxConfig >> 11) & 3));
        Log($"RxConfig write reset buffer size to {state.RxBufferSize}");
    }

    private static uint ReadRxConfig(Rtl8139State state)
    {
        uint result = state.RxConfig;
        Log($"RxConfig read val=0x{result:x8}");
        return result;
    }
}
