namespace RetroMediaLab.Chips.Network.Realtek.RTL8139;

internal sealed class Rtl8139State(Rtl8139NicConfig config, IRtl8139Bus bus)
{
    internal readonly IRtl8139Bus Bus = bus;
    internal readonly Rtl8139PciDevice Pci = new();
    internal readonly byte[] Phys = new byte[8];
    internal readonly byte[] Mult = new byte[8];
    internal readonly uint[] TxStatus = new uint[4];
    internal readonly uint[] TxAddr = new uint[4];
    internal uint RxBuf;
    internal uint RxBufferSize;
    internal uint RxBufPtr;
    internal uint RxBufAddr;
    internal ushort IntrStatus;
    internal ushort IntrMask;
    internal uint TxConfig;
    internal uint RxConfig;
    internal uint RxMissed;
    internal ushort Cscr;
    internal byte Cfg9346;
    internal byte Config0;
    internal byte Config1;
    internal byte Config3;
    internal byte Config4;
    internal byte Config5;
    internal byte ClockEnabled;
    internal byte ChipCommand;
    internal ushort MultiIntr;
    internal ushort BasicModeCtrl;
    internal ushort BasicModeStatus;
    internal ushort NWayAdvert;
    internal ushort NWayLpar;
    internal ushort NWayExpansion;
    internal readonly Rtl8139NicConfig Config = new((byte[])config.MacAddress.Clone());
    internal uint CurrentTxDescriptor;
    internal readonly Rtl8139Eeprom Eeprom = new();
    internal uint Tctr;
    internal uint TimerInt;
    internal long TctrBase;
    internal int TimerSchedulerId = -1;
    internal long TimerDeadline;
    internal Rtl8139MemoryRegion BarIo;
    internal Rtl8139MemoryRegion BarMemory;
    internal int SchedulerId;
}
