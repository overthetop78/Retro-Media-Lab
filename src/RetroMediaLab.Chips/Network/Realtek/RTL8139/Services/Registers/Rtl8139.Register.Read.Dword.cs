namespace RetroMediaLab.Chips.Network.Realtek.RTL8139;

public sealed partial class Rtl8139
{
    private static uint ReadDword(Rtl8139State state, byte address)
    {
        switch (address)
        {
            case RxMissed:
                Log($"RxMissed read val=0x{state.RxMissed:x8}");
                return state.RxMissed;
            case TxConfig: return ReadTxConfig(state);
            case RxConfig: return ReadRxConfig(state);
            case >= TxStatus0 and <= TxStatus0 + 15: return ReadTxRegister(state.TxStatus, TxStatus0, address, 4);
            case >= TxAddr0 and <= TxAddr0 + 15: return ReadTxAddress(state, address - TxAddr0);
            case RxBuf: return ReadRxBuffer(state);
            case Timer:
#if RTL8139_TIMER
                uint timer = (uint)((Rtl8139VirtualTimer.NowNanoseconds - state.TctrBase) / PciPeriod);
#else
                uint timer = 0;
#endif
                Log($"TCTR Timer read val=0x{timer:x8}");
                return timer;
            case FlashReg:
                Log($"FlashReg TimerInt read val=0x{state.TimerInt:x8}");
                return state.TimerInt;
            case RxRingAddrLO:
                Log("ioport read(l) RxRingAddrLO unimplemented");
                return uint.MaxValue;
            case RxRingAddrHI:
                Log("ioport read(l) RxRingAddrHI unimplemented");
                return uint.MaxValue;
            default:
                Log($"ioport read(l) addr=0x{address:x} via read(w)");
                uint result = ReadWord(state, address);
                result |= ReadWord(state, unchecked((byte)(address + 2))) << 16;
                Log($"read(l) addr=0x{address:x} val={result:x8}");
                return result;
        }
    }
}
