using System.Diagnostics;

namespace RetroMediaLab.Chips.Network.Realtek.RTL8139;

public sealed partial class Rtl8139
{
    private static void WriteByte(Rtl8139State state, byte address, uint value)
    {
        switch (address)
        {
            case >= MAC0 and <= MAC0 + 5:
                state.Phys[address - MAC0] = (byte)value;
                break;
            case MAC0 + 6:
            case MAC0 + 7:
                break;
            case >= MAR0 and <= MAR0 + 7:
                state.Mult[address - MAR0] = (byte)value;
                break;
            case ChipCmd: WriteChipCommand(state, value); break;
            case Cfg9346: WriteCfg9346(state, value); break;
            case TxConfig: WriteTxConfigByte(state, value); break;
            case Config0: WriteConfig0(state, value); break;
            case Config1: WriteConfig1(state, value); break;
            case Config3: WriteConfig3(state, value); break;
            case Config4: WriteConfig4(state, value); break;
            case Config5: WriteConfig5(state, value); break;
            case MediaStatus:
                Log($"not implemented write(b) to MediaStatus val=0x{value:x2}");
                break;
            case HltClk:
                Log($"HltClk write val=0x{value:x8}");
                if (value == 'R')
                    SetClockEnabled(state, true);
                else if (value == 'H')
                    SetClockEnabled(state, false);
                break;
            case TxThresh:
                Log($"not implemented write(b) to TxThresh val=0x{value:x2}");
                break;
            case TxPoll:
                Log($"not implemented write(b) to TxPoll val=0x{value:x2}");
                break;
            default:
                Debug.WriteLine($"not implemented write(b) addr=0x{address:x} val=0x{value:x2}");
                break;
        }
    }
}
