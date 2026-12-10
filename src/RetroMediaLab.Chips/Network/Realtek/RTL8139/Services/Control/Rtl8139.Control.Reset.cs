namespace RetroMediaLab.Chips.Network.Realtek.RTL8139;

public sealed partial class Rtl8139
{
    internal static void Reset(Rtl8139State state)
    {
        state.Config.MacAddress.AsSpan(0, 6).CopyTo(state.Phys);
        state.IntrStatus = 0;
        state.IntrMask = 0;
        UpdateIrq(state);
        Array.Fill(state.TxStatus, (uint)TxHostOwns);
        state.CurrentTxDescriptor = 0;
        state.RxBuf = 0;
        ResetReceiveRing(state, 8192);
        state.TxConfig = 0;
        state.TxConfig |= HardwareRevision(1, 1, 1, 0, 1, 1, 0);
        state.ClockEnabled = 1;
        state.ChipCommand = CmdReset;
        state.Config0 = 0;
        state.Config1 = 0x0c;
        state.Config3 = 0x01;
        state.Config5 = 0;
        state.BasicModeCtrl = 0x1000;
        ResetPhy(state);
        state.Tctr = 0;
        state.TimerInt = 0;
        state.TctrBase = state.Bus.NowNanoseconds;
        SetNextTimer(state);
    }
}
