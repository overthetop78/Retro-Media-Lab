using System.Diagnostics;

namespace RetroMediaLab.Chips.Network.Realtek.RTL8139;

public sealed partial class Rtl8139
{
    private static uint ReadByte(Rtl8139State state, byte address)
    {
        switch (address)
        {
            case >= MAC0 and <= MAC0 + 5: return state.Phys[address - MAC0];
            case MAC0 + 6:
            case MAC0 + 7: return 0;
            case >= MAR0 and <= MAR0 + 7: return state.Mult[address - MAR0];
            case >= TxStatus0 and <= TxStatus0 + 15: return ReadTxRegister(state.TxStatus, TxStatus0, address, 1);
            case ChipCmd: return ReadChipCommand(state);
            case Cfg9346: return ReadCfg9346(state);
            case Config0: return ReadConfig0(state);
            case Config1: return ReadConfig1(state);
            case Config3: return ReadConfig3(state);
            case Config4: return ReadConfig4(state);
            case Config5: return ReadConfig5(state);
            case MediaStatus:
                uint mediaStatus = (uint)(0xd0 | (~state.BasicModeStatus & 0x04));
                Log($"MediaStatus read 0x{mediaStatus:x}");
                return mediaStatus;
            case HltClk:
                Log($"HltClk read 0x{state.ClockEnabled:x}");
                return state.ClockEnabled;
            case PCIRevisionID:
                Log($"PCI Revision ID read 0x{PciRevision8139:x}");
                return PciRevision8139;
            case TxThresh:
                Log("not implemented read(b) TxThresh");
                return uint.MaxValue;
            case 0x43:
                uint txConfig = state.TxConfig >> 24;
                Log($"RTL8139C TxConfig at 0x43 read(b) val=0x{txConfig:x2}");
                return txConfig;
            default:
                Trace.TraceInformation($"not implemented read(b) addr=0x{address:x}");
                return 0;
        }
    }
}
