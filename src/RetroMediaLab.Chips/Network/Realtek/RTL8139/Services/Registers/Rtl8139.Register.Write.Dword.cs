namespace RetroMediaLab.Chips.Network.Realtek.RTL8139;

public sealed partial class Rtl8139
{
    private static void WriteDword(Rtl8139State state, byte address, uint value)
    {
        switch (address)
        {
            case RxMissed:
                Log("RxMissed clearing on write");
                state.RxMissed = 0;
                break;
            case TxConfig: WriteTxConfig(state, value); break;
            case RxConfig: WriteRxConfig(state, value); break;
            case >= TxStatus0 and <= TxStatus0 + 15:
                WriteTxStatus(state, address - TxStatus0, value);
                break;
            case >= TxAddr0 and <= TxAddr0 + 15:
                WriteTxAddress(state, address - TxAddr0, value);
                break;
            case RxBuf: WriteRxBuffer(state, value); break;
            case RxRingAddrLO:
                Log("ioport write(l) to C+ RxRingLO not implemented");
                break;
            case RxRingAddrHI:
                Log("ioport write(l) to C+ RxRingHI not implemented");
                break;
            case Timer:
                Log("TCTR Timer reset on write");
#if RTL8139_TIMER
                state.TctrBase = Rtl8139VirtualTimer.NowNanoseconds;
#endif
                SetNextTimer(state);
                break;
            case FlashReg:
                Log($"FlashReg TimerInt write val=0x{value:x8}");
                if (state.TimerInt != value)
                {
                    state.TimerInt = value;
                    SetNextTimer(state);
                }
                break;
            default:
                Log($"ioport write(l) addr=0x{address:x} val=0x{value:x8} via write(w)");
                WriteWord(state, address, value & 0xffff);
                WriteWord(state, unchecked((byte)(address + 2)), (value >> 16) & 0xffff);
                break;
        }
    }
}
