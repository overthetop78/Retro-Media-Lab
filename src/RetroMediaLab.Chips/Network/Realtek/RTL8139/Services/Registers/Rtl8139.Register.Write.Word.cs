namespace RetroMediaLab.Chips.Network.Realtek.RTL8139;

public sealed partial class Rtl8139
{
    private static void WriteWord(Rtl8139State state, byte address, uint value)
    {
        switch (address)
        {
            case IntrMask: WriteInterruptMask(state, value); break;
            case IntrStatus: WriteInterruptStatus(state, value); break;
            case MultiIntr: WriteMultiInterrupt(state, value); break;
            case RxBufPtr: WriteRxBufferPointer(state, value); break;
            case BasicModeCtrl: WriteBasicModeControl(state, value); break;
            case BasicModeStatus: WriteBasicModeStatus(state, value); break;
            case NWayAdvert:
                Log($"NWayAdvert write(w) val=0x{value:x4}");
                state.NWayAdvert = (ushort)value;
                break;
            case NWayLPAR:
                Log($"forbidden NWayLPAR write(w) val=0x{value:x4}");
                break;
            case NWayExpansion:
                Log($"NWayExpansion write(w) val=0x{value:x4}");
                state.NWayExpansion = (ushort)value;
                break;
            case CpCmd:
                Log("ioport write(w) CpCmd unimplemented");
                break;
            case IntrMitigate:
                Log("ioport write(w) IntrMitigate unimplemented");
                break;
            default:
                Log($"ioport write(w) addr=0x{address:x} val=0x{value:x4} via write(b)");
                WriteByte(state, address, value & 0xff);
                WriteByte(state, unchecked((byte)(address + 1)), (value >> 8) & 0xff);
                break;
        }
    }
}
