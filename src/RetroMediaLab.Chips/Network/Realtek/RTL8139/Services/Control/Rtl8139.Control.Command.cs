namespace RetroMediaLab.Chips.Network.Realtek.RTL8139;

public sealed partial class Rtl8139
{
    private static void WriteChipCommand(Rtl8139State state, uint value)
    {
        value &= 0xff;
        Log($"ChipCmd write val=0x{value:x8}");
        if ((value & CmdReset) != 0)
        {
            Log("ChipCmd reset");
            Reset(state);
        }
        if ((value & CmdRxEnb) != 0)
            Log("ChipCmd enable receiver");
        if ((value & CmdTxEnb) != 0)
            Log("ChipCmd enable transmitter");
        value = SetMasked(value, 0xe3, state.ChipCommand);
        value &= ~(uint)CmdReset;
        state.ChipCommand = (byte)value;
    }

    private static uint ReadChipCommand(Rtl8139State state)
    {
        uint result = state.ChipCommand;
        if (IsReceiveBufferEmpty(state))
            result |= RxBufEmpty;
        Log($"ChipCmd read val=0x{result:x4}");
        return result;
    }
}
