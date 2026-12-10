namespace RetroMediaLab.Chips.Network.Realtek.RTL8139;

public sealed partial class Rtl8139
{
    private static uint ReadWord(Rtl8139State state, byte address)
    {
        switch (address)
        {
            case >= TxAddr0 and <= TxAddr0 + 15: return ReadTxRegister(state.TxAddr, TxAddr0, address, 2);
            case IntrMask: return ReadInterruptMask(state);
            case IntrStatus: return ReadInterruptStatus(state);
            case MultiIntr: return ReadMultiInterrupt(state);
            case RxBufPtr: return ReadRxBufferPointer(state);
            case RxBufAddr: return ReadRxBufferAddress(state);
            case BasicModeCtrl: return ReadBasicModeControl(state);
            case BasicModeStatus: return ReadBasicModeStatus(state);
            case NWayAdvert:
                Log($"NWayAdvert read(w) val=0x{state.NWayAdvert:x4}");
                return state.NWayAdvert;
            case NWayLPAR:
                Log($"NWayLPAR read(w) val=0x{state.NWayLpar:x4}");
                return state.NWayLpar;
            case NWayExpansion:
                Log($"NWayExpansion read(w) val=0x{state.NWayExpansion:x4}");
                return state.NWayExpansion;
            case TxSummary: return ReadTxSummary(state);
            case CSCR: return ReadCscr(state);
            case CpCmd:
                Log("ioport read(w) CpCmd unimplemented");
                return uint.MaxValue;
            case IntrMitigate:
                Log("ioport read(w) IntrMitigate unimplemented");
                return uint.MaxValue;
            default:
                Log($"ioport read(w) addr=0x{address:x} via read(b)");
                uint result = ReadByte(state, address);
                result |= ReadByte(state, unchecked((byte)(address + 1))) << 8;
                Log($"ioport read(w) addr=0x{address:x} val=0x{result:x4}");
                return result;
        }
    }
}
