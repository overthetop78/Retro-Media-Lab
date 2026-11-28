using System.Buffers.Binary;
using System.Diagnostics;
using System.IO;
using System.IO.Hashing;
using RetroMediaLab.Chips.CPU.Hitachi.SH4;

namespace RetroMediaLab.Chips.Controllers.Sega.Bba;

internal sealed class Rtl8139Eeprom
{
    internal readonly ushort[] Contents = new ushort[64];
    internal int Mode;
    internal uint Tick;
    internal byte Address;
    internal ushort Input;
    internal ushort Output;
    internal byte Cs;
    internal byte Sk;
    internal byte Di;
    internal byte Do;
}

internal sealed class Rtl8139State(Rtl8139NicConfig config)
{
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
#if RTL8139_TIMER
    internal Rtl8139VirtualTimer? Timer;
#endif
    internal Rtl8139MemoryRegion BarIo;
    internal Rtl8139MemoryRegion BarMemory;
    internal int SchedulerId;
}

internal static partial class Rtl8139Controller
{
    private const int MAC0 = 0;
    private const int MAR0 = 8;
    private const int TxStatus0 = 0x10;
    private const int TxAddr0 = 0x20;
    private const int RxBuf = 0x30;
    private const int ChipCmd = 0x37;
    private const int RxBufPtr = 0x38;
    private const int RxBufAddr = 0x3A;
    private const int IntrMask = 0x3C;
    private const int IntrStatus = 0x3E;
    private const int TxConfig = 0x40;
    private const int RxConfig = 0x44;
    private const int Timer = 0x48;
    private const int RxMissed = 0x4C;
    private const int Cfg9346 = 0x50;
    private const int Config0 = 0x51;
    private const int Config1 = 0x52;
    private const int FlashReg = 0x54;
    private const int MediaStatus = 0x58;
    private const int Config3 = 0x59;
    private const int Config4 = 0x5A;
    private const int HltClk = 0x5B;
    private const int MultiIntr = 0x5C;
    private const int PCIRevisionID = 0x5E;
    private const int TxSummary = 0x60;
    private const int BasicModeCtrl = 0x62;
    private const int BasicModeStatus = 0x64;
    private const int NWayAdvert = 0x66;
    private const int NWayLPAR = 0x68;
    private const int NWayExpansion = 0x6A;
    private const int FIFOTMS = 0x70;
    private const int CSCR = 0x74;
    private const int PARA78 = 0x78;
    private const int PARA7c = 0x7c;
    private const int Config5 = 0xD8;
    private const int TxPoll = 0xD9;
    private const int RxMaxSize = 0xDA;
    private const int CpCmd = 0xE0;
    private const int IntrMitigate = 0xE2;
    private const int RxRingAddrLO = 0xE4;
    private const int RxRingAddrHI = 0xE8;
    private const int TxThresh = 0xEC;
    private const int MultiIntrClear = 0xF000;
    private const int ChipCmdClear = 0xE2;
    private const int Config1Clear = (1<<7)|(1<<6)|(1<<3)|(1<<2)|(1<<1);
    private const int CmdReset = 0x10;
    private const int CmdRxEnb = 0x08;
    private const int CmdTxEnb = 0x04;
    private const int RxBufEmpty = 0x01;
    private const int PCIErr = 0x8000;
    private const int PCSTimeout = 0x4000;
    private const int RxFIFOOver = 0x40;
    private const int RxUnderrun = 0x20;
    private const int RxOverflow = 0x10;
    private const int TxErr = 0x08;
    private const int TxOK = 0x04;
    private const int RxErr = 0x02;
    private const int RxOK = 0x01;
    private const int RxAckBits = RxFIFOOver | RxOverflow | RxOK;
    private const int TxHostOwns = 0x2000;
    private const int TxUnderrun = 0x4000;
    private const int TxStatOK = 0x8000;
    private const int TxOutOfWindow = 0x20000000;
    private const int TxAborted = 0x40000000;
    private const uint TxCarrierLost = 0x80000000;
    private const int RxMulticast = 0x8000;
    private const int RxPhysical = 0x4000;
    private const int RxBroadcast = 0x2000;
    private const int RxBadSymbol = 0x0020;
    private const int RxRunt = 0x0010;
    private const int RxTooLong = 0x0008;
    private const int RxCRCErr = 0x0004;
    private const int RxBadAlign = 0x0002;
    private const int RxStatusOK = 0x0001;
    private const int AcceptErr = 0x20;
    private const int AcceptRunt = 0x10;
    private const int AcceptBroadcast = 0x08;
    private const int AcceptMulticast = 0x04;
    private const int AcceptMyPhys = 0x02;
    private const int AcceptAllPhys = 0x01;
    private const int TxIFGShift = 24;
    private const int TxIFG84 = (0 << TxIFGShift);
    private const int TxIFG88 = (1 << TxIFGShift);
    private const int TxIFG92 = (2 << TxIFGShift);
    private const int TxIFG96 = (3 << TxIFGShift);
    private const int TxLoopBack = (1 << 18) | (1 << 17);
    private const int TxCRC = (1 << 16);
    private const int TxClearAbt = (1 << 0);
    private const int TxDMAShift = 8;
    private const int TxRetryShift = 4;
    private const int TxVersionMask = 0x7C800000;
    private const int TSAD_TOK3 = 1<<15;
    private const int TSAD_TOK2 = 1<<14;
    private const int TSAD_TOK1 = 1<<13;
    private const int TSAD_TOK0 = 1<<12;
    private const int TSAD_TUN3 = 1<<11;
    private const int TSAD_TUN2 = 1<<10;
    private const int TSAD_TUN1 = 1<<9;
    private const int TSAD_TUN0 = 1<<8;
    private const int TSAD_TABT3 = 1<<7;
    private const int TSAD_TABT2 = 1<<6;
    private const int TSAD_TABT1 = 1<<5;
    private const int TSAD_TABT0 = 1<<4;
    private const int TSAD_OWN3 = 1<<3;
    private const int TSAD_OWN2 = 1<<2;
    private const int TSAD_OWN1 = 1<<1;
    private const int TSAD_OWN0 = 1<<00;
    private const int Cfg1_PM_Enable = 0x01;
    private const int Cfg1_VPD_Enable = 0x02;
    private const int Cfg1_PIO = 0x04;
    private const int Cfg1_MMIO = 0x08;
    private const int LWAKE = 0x10;
    private const int Cfg1_Driver_Load = 0x20;
    private const int Cfg1_LED0 = 0x40;
    private const int Cfg1_LED1 = 0x80;
    private const int SLEEP = (1 << 1);
    private const int PWRDN = (1 << 0);
    private const int Cfg3_FBtBEn = (1 << 0);
    private const int Cfg3_FuncRegEn = (1 << 1);
    private const int Cfg3_CLKRUN_En = (1 << 2);
    private const int Cfg3_CardB_En = (1 << 3);
    private const int Cfg3_LinkUp = (1 << 4);
    private const int Cfg3_Magic = (1 << 5);
    private const int Cfg3_PARM_En = (1 << 6);
    private const int Cfg3_GNTSel = (1 << 7);
    private const int LWPTN = (1 << 2);
    private const int Cfg5_PME_STS = (1 << 0);
    private const int Cfg5_LANWake = (1 << 1);
    private const int Cfg5_LDPS = (1 << 2);
    private const int Cfg5_FIFOAddrPtr = (1 << 3);
    private const int Cfg5_UWF = (1 << 4);
    private const int Cfg5_MWF = (1 << 5);
    private const int Cfg5_BWF = (1 << 6);
    private const int RxCfgFIFOShift = 13;
    private const int RxCfgFIFONone = (7 << RxCfgFIFOShift);
    private const int RxCfgDMAShift = 8;
    private const int RxCfgDMAUnlimited = (7 << RxCfgDMAShift);
    private const int RxCfgRcv8K = 0;
    private const int RxCfgRcv16K = (1 << 11);
    private const int RxCfgRcv32K = (1 << 12);
    private const int RxCfgRcv64K = (1 << 11) | (1 << 12);
    private const int RxNoWrap = (1 << 7);
    private const int CSCR_Testfun = 1<<15;
    private const int CSCR_LD = 1<<9;
    private const int CSCR_HEART_BIT = 1<<8;
    private const int CSCR_JBEN = 1<<7;
    private const int CSCR_F_LINK_100 = 1<<6;
    private const int CSCR_F_Connect = 1<<5;
    private const int CSCR_Con_status = 1<<3;
    private const int CSCR_Con_status_En = 1<<2;
    private const int CSCR_PASS_SCR = 1<<0;
    private const int Cfg9346_Normal = 0x00;
    private const int Cfg9346_Autoload = 0x40;
    private const int Cfg9346_Programming = 0x80;
    private const int Cfg9346_ConfigWrite = 0xC0;
    private const int CH_8139 = 0;
    private const int CH_8139_K = CH_8139 + 1;
    private const int CH_8139A = CH_8139_K + 1;
    private const int CH_8139A_G = CH_8139A + 1;
    private const int CH_8139B = CH_8139A_G + 1;
    private const int CH_8130 = CH_8139B + 1;
    private const int CH_8139C = CH_8130 + 1;
    private const int CH_8100 = CH_8139C + 1;
    private const int CH_8100B_8139D = CH_8100 + 1;
    private const int CH_8101 = CH_8100B_8139D + 1;
    private const int HasHltClk = (1 << 0);
    private const int HasLWake = (1 << 1);
    private const int Chip9346_op_mask = 0xc0;
    private const int Chip9346_op_read = 0x80;
    private const int Chip9346_op_write = 0x40;
    private const int Chip9346_op_ext_mask = 0xf0;
    private const int Chip9346_op_write_enable = 0x30;
    private const int Chip9346_op_write_all = 0x10;
    private const int Chip9346_op_write_disable = 0x00;
    private const int Chip9346_none = 0;
    private const int Chip9346_enter_command_mode = Chip9346_none + 1;
    private const int Chip9346_read_command = Chip9346_enter_command_mode + 1;
    private const int Chip9346_data_read = Chip9346_read_command + 1;
    private const int Chip9346_data_write = Chip9346_data_read + 1;
    private const int Chip9346_data_write_all = Chip9346_data_write + 1;

    private const int PciPeriod = 30;
    private const int PciRevision8139 = 0x10;
    private const int PciRevision8139CPlus = 0x20;
    private const int EepromAddressMask = 63;
    private const int MinimumPacketSize = 60;
    private const int VlanHeaderLength = 4;
    private static ReadOnlySpan<byte> BroadcastMac => [255, 255, 255, 255, 255, 255];

    [Conditional("DEBUG_RTL8139")]
    private static void Log(string message) => Debug.WriteLine(message);

    private static uint SetMasked(uint input, uint mask, uint current) =>
        (input & ~mask) | (current & mask);

    private static uint Mod2(uint value, uint size) => value & (size - 1);
    private static uint AlignReceive(uint value) => (value + 3) & ~3u;

    private static uint HardwareRevision(uint b30, uint b29, uint b28, uint b27, uint b26, uint b23, uint b22) =>
        b30 << 30 | b29 << 29 | b28 << 28 | b27 << 27 | b26 << 26 | b23 << 23 | b22 << 22;

    private static void DecodeEepromCommand(Rtl8139Eeprom eeprom, byte command)
    {
        Log($"eeprom command 0x{command:x2}");
        switch (command & Chip9346_op_mask)
        {
            case Chip9346_op_read:
                eeprom.Address = (byte)(command & EepromAddressMask);
                eeprom.Output = eeprom.Contents[eeprom.Address];
                eeprom.Do = 0;
                eeprom.Tick = 0;
                eeprom.Mode = Chip9346_data_read;
                Log($"eeprom read from address 0x{eeprom.Address:x2} data=0x{eeprom.Output:x4}");
                break;
            case Chip9346_op_write:
                eeprom.Address = (byte)(command & EepromAddressMask);
                eeprom.Input = 0;
                eeprom.Tick = 0;
                eeprom.Mode = Chip9346_none;
                Log($"eeprom begin write to address 0x{eeprom.Address:x2}");
                break;
            default:
                eeprom.Mode = Chip9346_none;
                switch (command & Chip9346_op_ext_mask)
                {
                    case Chip9346_op_write_enable: Log("eeprom write enabled"); break;
                    case Chip9346_op_write_all: Log("eeprom begin write all"); break;
                    case Chip9346_op_write_disable: Log("eeprom write disabled"); break;
                }
                break;
        }
    }

    private static void ShiftEepromClock(Rtl8139Eeprom eeprom)
    {
        int bit = eeprom.Di != 0 ? 1 : 0;
        eeprom.Tick++;
        Log($"eeprom: tick {eeprom.Tick} eedi={eeprom.Di} eedo={eeprom.Do}");
        switch (eeprom.Mode)
        {
            case Chip9346_enter_command_mode:
                if (bit != 0)
                {
                    eeprom.Mode = Chip9346_read_command;
                    eeprom.Tick = 0;
                    eeprom.Input = 0;
                    Log("eeprom: +++ synchronized, begin command read");
                }
                break;
            case Chip9346_read_command:
                eeprom.Input = (ushort)((eeprom.Input << 1) | (bit & 1));
                if (eeprom.Tick == 8)
                    DecodeEepromCommand(eeprom, (byte)(eeprom.Input & 0xff));
                break;
            case Chip9346_data_read:
                eeprom.Do = (byte)((eeprom.Output & 0x8000) != 0 ? 1 : 0);
                eeprom.Output <<= 1;
                if (eeprom.Tick == 16)
                {
                    eeprom.Mode = Chip9346_enter_command_mode;
                    eeprom.Input = 0;
                    eeprom.Tick = 0;
                    Log("eeprom: +++ end of read, awaiting next command");
                }
                break;
            case Chip9346_data_write:
                eeprom.Input = (ushort)((eeprom.Input << 1) | (bit & 1));
                if (eeprom.Tick == 16)
                {
                    Log($"eeprom write to address 0x{eeprom.Address:x2} data=0x{eeprom.Input:x4}");
                    eeprom.Contents[eeprom.Address] = eeprom.Input;
                    eeprom.Mode = Chip9346_none;
                    eeprom.Tick = 0;
                    eeprom.Input = 0;
                }
                break;
            case Chip9346_data_write_all:
                eeprom.Input = (ushort)((eeprom.Input << 1) | (bit & 1));
                if (eeprom.Tick == 16)
                {
                    Array.Fill(eeprom.Contents, eeprom.Input);
                    Log($"eeprom filled with data=0x{eeprom.Input:x4}");
                    eeprom.Mode = Chip9346_enter_command_mode;
                    eeprom.Tick = 0;
                    eeprom.Input = 0;
                }
                break;
        }
    }

    private static int GetEepromWire(Rtl8139State state) =>
        state.Eeprom.Cs == 0 ? 0 : state.Eeprom.Do;

    private static void SetEepromWire(Rtl8139State state, int cs, int sk, int di)
    {
        var eeprom = state.Eeprom;
        byte oldCs = eeprom.Cs;
        byte oldSk = eeprom.Sk;
        eeprom.Cs = (byte)cs;
        eeprom.Sk = (byte)sk;
        eeprom.Di = (byte)di;
        Log($"eeprom: +++ wires CS={eeprom.Cs} SK={eeprom.Sk} DI={eeprom.Di} DO={eeprom.Do}");
        if (oldCs == 0 && cs != 0)
        {
            eeprom.Tick = 0;
            eeprom.Input = 0;
            eeprom.Output = 0;
            eeprom.Mode = Chip9346_enter_command_mode;
            Log("=== eeprom: begin access, enter command mode");
        }
        if (cs == 0)
        {
            Log("=== eeprom: end access");
            return;
        }
        if (oldSk == 0 && sk != 0)
            ShiftEepromClock(eeprom);
    }

    private static void UpdateIrq(Rtl8139State state)
    {
        int level = (state.IntrStatus & state.IntrMask) != 0 ? 1 : 0;
        Log($"Set IRQ to {level} ({state.IntrStatus:x4} {state.IntrMask:x4})");
        BroadbandAdapter.SetPciIrq(state.Pci, level);
    }

    private static bool RxWrap(Rtl8139State state) => (state.RxConfig & (1 << 7)) != 0;
    private static bool ReceiverEnabled(Rtl8139State state) => (state.ChipCommand & CmdRxEnb) != 0;
    private static bool TransmitterEnabled(Rtl8139State state) => (state.ChipCommand & CmdTxEnb) != 0;

    private static void WriteReceiveBuffer(Rtl8139State state, ReadOnlySpan<byte> buffer)
    {
        uint size = (uint)buffer.Length;
        if (state.RxBufAddr + size > state.RxBufferSize)
        {
            uint wrapped = Mod2(state.RxBufAddr + size, state.RxBufferSize);
            if (wrapped != 0 && !(state.RxBufferSize < 65536 && RxWrap(state)))
            {
                Log($"rx packet wrapped in buffer at {size - wrapped}");
                if (size > wrapped)
                    BroadbandAdapter.WritePciDma(state.Pci, state.RxBuf + state.RxBufAddr, buffer[..(int)(size - wrapped)]);
                state.RxBufAddr = 0;
                BroadbandAdapter.WritePciDma(state.Pci, state.RxBuf, buffer.Slice((int)(size - wrapped), (int)wrapped));
                state.RxBufAddr = wrapped;
                return;
            }
        }
        BroadbandAdapter.WritePciDma(state.Pci, state.RxBuf + state.RxBufAddr, buffer);
        state.RxBufAddr += size;
    }

    internal static partial bool CanReceive(Rtl8139State state)
    {
        if (state.ClockEnabled == 0)
            return true;
        if (!ReceiverEnabled(state))
            return true;
        int available = (int)Mod2(unchecked(state.RxBufferSize + state.RxBufPtr - state.RxBufAddr), state.RxBufferSize);
        return available == 0 || available >= 1514 || (state.IntrMask & RxOverflow) != 0;
    }

    private static nint DoReceive(Rtl8139State state, scoped ReadOnlySpan<byte> buffer, bool interrupt)
    {
        int originalSize = buffer.Length;
        int size = originalSize;
        uint header = 0;
        Span<byte> padded = stackalloc byte[MinimumPacketSize + VlanHeaderLength];
        Log($"received len={size}");
        if (state.ClockEnabled == 0)
        {
            Log("stopped");
            return -1;
        }
        if (!ReceiverEnabled(state))
        {
            Log("receiver disabled");
            return -1;
        }
        if ((state.RxConfig & AcceptAllPhys) != 0)
        {
            Log("packet received in promiscuous mode");
        }
        else if (buffer[..6].SequenceEqual(BroadcastMac))
        {
            if ((state.RxConfig & AcceptBroadcast) == 0)
            {
                Log("broadcast packet rejected");
                return size;
            }
            header |= RxBroadcast;
            Log("broadcast packet received");
        }
        else if ((buffer[0] & 1) != 0)
        {
            if ((state.RxConfig & AcceptMulticast) == 0)
            {
                Log("multicast packet rejected");
                return size;
            }
            int multicast = (int)(BroadbandAdapter.NetCrc32(buffer[..6]) >> 26);
            if ((state.Mult[multicast >> 3] & (1 << (multicast & 7))) == 0)
            {
                Log("multicast address mismatch");
                return size;
            }
            header |= RxMulticast;
            Log("multicast packet received");
        }
        else if (state.Phys.AsSpan(0, 6).SequenceEqual(buffer[..6]))
        {
            if ((state.RxConfig & AcceptMyPhys) == 0)
            {
                Log("rejecting physical address matching packet");
                return size;
            }
            header |= RxPhysical;
            Log("physical address matching packet received");
        }
        else
        {
            Log("unknown packet");
            return size;
        }

        if (size < padded.Length)
        {
            buffer.CopyTo(padded);
            padded[size..].Clear();
            if (size < MinimumPacketSize)
                size = MinimumPacketSize;
            buffer = padded[..size];
        }
        Log("in ring Rx mode");
        uint available = Mod2(unchecked(state.RxBufferSize + state.RxBufPtr - state.RxBufAddr), state.RxBufferSize);
        if (available != 0 && AlignReceive((uint)size + 8) >= available)
        {
            Log($"rx overflow: rx buffer length {state.RxBufferSize} head 0x{state.RxBufAddr:x4} read 0x{state.RxBufPtr:x4} === available 0x{available:x4} need 0x{size + 8:x4}");
            state.IntrStatus |= RxOverflow;
            state.RxMissed++;
            UpdateIrq(state);
            return 0;
        }
        header |= RxStatusOK;
        header |= ((uint)(size + 4) << 16) & 0xffff0000;
        Span<byte> word = stackalloc byte[4];
        BinaryPrimitives.WriteUInt32LittleEndian(word, header);
        WriteReceiveBuffer(state, word);
        WriteReceiveBuffer(state, buffer);
        BinaryPrimitives.WriteUInt32LittleEndian(word, Crc32.HashToUInt32(buffer));
        WriteReceiveBuffer(state, word);
        state.RxBufAddr = Mod2(AlignReceive(state.RxBufAddr), state.RxBufferSize);
        Log($"received: rx buffer length {state.RxBufferSize} head 0x{state.RxBufAddr:x4} read 0x{state.RxBufPtr:x4}");
        state.IntrStatus |= RxOK;
        if (interrupt)
            UpdateIrq(state);
        return originalSize;
    }

    internal static partial nint Receive(Rtl8139State state, ReadOnlySpan<byte> buffer) =>
        DoReceive(state, buffer, true);

    private static void ResetReceiveRing(Rtl8139State state, uint size)
    {
        state.RxBufferSize = size;
        state.RxBufPtr = 0;
        state.RxBufAddr = 0;
    }

    private static void ResetPhy(Rtl8139State state)
    {
        state.BasicModeStatus = 0x7809;
        state.BasicModeStatus |= 0x0020;
        state.BasicModeStatus |= 0x04;
        state.NWayAdvert = 0x05e1;
        state.NWayLpar = 0x05e1;
        state.NWayExpansion = 0x0001;
        state.Cscr = CSCR_F_LINK_100 | CSCR_HEART_BIT | CSCR_LD;
        Sh4DreamcastRuntime.Scheduler.Request(state.SchedulerId, 2000000);
    }

    internal static partial void Reset(Rtl8139State state)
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
        state.TctrBase = 0;
        SetNextTimer(state);
    }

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

    private static bool IsReceiveBufferEmpty(Rtl8139State state)
    {
        int unread = (int)Mod2(unchecked(state.RxBufferSize + state.RxBufAddr - state.RxBufPtr), state.RxBufferSize);
        if (unread != 0)
        {
            Log($"receiver buffer data available 0x{unread:x4}");
            return false;
        }
        Log("receiver buffer is empty");
        return true;
    }

    private static uint ReadChipCommand(Rtl8139State state)
    {
        uint result = state.ChipCommand;
        if (IsReceiveBufferEmpty(state))
            result |= RxBufEmpty;
        Log($"ChipCmd read val=0x{result:x4}");
        return result;
    }

    private static bool ConfigWritable(Rtl8139State state)
    {
        if ((state.Cfg9346 & Chip9346_op_mask) == Cfg9346_ConfigWrite)
            return true;
        Log("Configuration registers are write-protected");
        return false;
    }

    private static void WriteBasicModeControl(Rtl8139State state, uint value)
    {
        value &= 0xffff;
        Log($"BasicModeCtrl register write(w) val=0x{value:x4}");
        uint mask = 0xccff | 0x3000 | 0x0100;
        if ((value & 0x8000) != 0)
            ResetPhy(state);
        state.BasicModeCtrl = (ushort)SetMasked(value, mask, state.BasicModeCtrl);
    }

    private static uint ReadBasicModeControl(Rtl8139State state)
    {
        uint result = state.BasicModeCtrl;
        Log($"BasicModeCtrl register read(w) val=0x{result:x4}");
        return result;
    }

    private static void WriteBasicModeStatus(Rtl8139State state, uint value)
    {
        value &= 0xffff;
        Log($"BasicModeStatus register write(w) val=0x{value:x4}");
        state.BasicModeStatus = (ushort)SetMasked(value, 0xff3f, state.BasicModeStatus);
    }

    private static uint ReadBasicModeStatus(Rtl8139State state)
    {
        uint result = state.BasicModeStatus;
        Log($"BasicModeStatus register read(w) val=0x{result:x4}");
        return result;
    }

    private static void WriteCfg9346(Rtl8139State state, uint value)
    {
        value &= 0xff;
        Log($"Cfg9346 write val=0x{value:x2}");
        value = SetMasked(value, 0x31, state.Cfg9346);
        uint mode = value & 0xc0;
        uint eeprom = value & 0x0f;
        if (mode == 0x80)
            SetEepromWire(state, (eeprom & 8) != 0 ? 1 : 0, (eeprom & 4) != 0 ? 1 : 0, (eeprom & 2) != 0 ? 1 : 0);
        else if (mode == 0x40)
        {
            value = 0;
            Reset(state);
        }
        state.Cfg9346 = (byte)value;
    }

    private static uint ReadCfg9346(Rtl8139State state)
    {
        uint result = state.Cfg9346;
        if ((result & 0xc0) == 0x80)
        {
            if (GetEepromWire(state) != 0)
                result |= 1;
            else
                result &= ~1u;
        }
        Log($"Cfg9346 read val=0x{result:x2}");
        return result;
    }

    private static void WriteConfig0(Rtl8139State state, uint value)
    {
        value &= 0xff;
        Log($"Config0 write val=0x{value:x2}");
        if (!ConfigWritable(state))
            return;
        state.Config0 = (byte)SetMasked(value, 0xf8, state.Config0);
    }

    private static uint ReadConfig0(Rtl8139State state)
    {
        uint result = state.Config0;
        Log($"Config0 read val=0x{result:x2}");
        return result;
    }

    private static void WriteConfig1(Rtl8139State state, uint value)
    {
        value &= 0xff;
        Log($"Config1 write val=0x{value:x2}");
        if (!ConfigWritable(state))
            return;
        state.Config1 = (byte)SetMasked(value, 0x0c, state.Config1);
    }

    private static uint ReadConfig1(Rtl8139State state)
    {
        uint result = state.Config1;
        Log($"Config1 read val=0x{result:x2}");
        return result;
    }

    private static void WriteConfig3(Rtl8139State state, uint value)
    {
        value &= 0xff;
        Log($"Config3 write val=0x{value:x2}");
        if (!ConfigWritable(state))
            return;
        state.Config3 = (byte)SetMasked(value, 0x8f, state.Config3);
    }

    private static uint ReadConfig3(Rtl8139State state)
    {
        uint result = state.Config3;
        Log($"Config3 read val=0x{result:x2}");
        return result;
    }

    private static void WriteConfig4(Rtl8139State state, uint value)
    {
        value &= 0xff;
        Log($"Config4 write val=0x{value:x2}");
        if (!ConfigWritable(state))
            return;
        state.Config4 = (byte)SetMasked(value, 0x0a, state.Config4);
    }

    private static uint ReadConfig4(Rtl8139State state)
    {
        uint result = state.Config4;
        Log($"Config4 read val=0x{result:x2}");
        return result;
    }

    private static void WriteConfig5(Rtl8139State state, uint value)
    {
        value &= 0xff;
        Log($"Config5 write val=0x{value:x2}");
        state.Config5 = (byte)SetMasked(value, 0x80, state.Config5);
    }

    private static uint ReadConfig5(Rtl8139State state)
    {
        uint result = state.Config5;
        Log($"Config5 read val=0x{result:x2}");
        return result;
    }

    private static void WriteTxConfig(Rtl8139State state, uint value)
    {
        if (!TransmitterEnabled(state))
        {
            Log($"transmitter disabled; no TxConfig write val=0x{value:x8}");
            return;
        }
        Log($"TxConfig write val=0x{value:x8}");
        state.TxConfig = SetMasked(value, TxVersionMask | 0x8070f80f, state.TxConfig);
    }

    private static void WriteTxConfigByte(Rtl8139State state, uint value)
    {
        Log($"RTL8139C TxConfig via write(b) val=0x{value:x2}");
        WriteTxConfig(state, (state.TxConfig & 0xffffff00) | (value & 0xff));
    }

    private static uint ReadTxConfig(Rtl8139State state)
    {
        uint result = state.TxConfig;
        Log($"TxConfig read val=0x{result:x4}");
        return result;
    }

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

    private static void TransferFrame(Rtl8139State state, ReadOnlySpan<byte> frame, bool interrupt)
    {
        if (frame.IsEmpty)
        {
            Log("+++ empty ethernet frame");
            return;
        }
        if ((state.TxConfig & TxLoopBack) == TxLoopBack)
        {
            Log("+++ transmit loopback mode");
            DoReceive(state, frame, interrupt);
        }
        else
            BroadbandAdapter.SendPacket(state, frame);
    }

    private static bool TransmitOne(Rtl8139State state, int descriptor)
    {
        if (!TransmitterEnabled(state))
        {
            Log($"+++ cannot transmit from descriptor {descriptor}: transmitter disabled");
            return false;
        }
        if ((state.TxStatus[descriptor] & TxHostOwns) != 0)
        {
            Log($"+++ cannot transmit from descriptor {descriptor}: owned by host ({state.TxStatus[descriptor]:x8})");
            return false;
        }
        Log($"+++ transmitting from descriptor {descriptor}");
        int size = (int)(state.TxStatus[descriptor] & 0x1fff);
        Span<byte> buffer = stackalloc byte[0x2000];
        Log($"+++ transmit reading {size} bytes from host memory at 0x{state.TxAddr[descriptor]:x8}");
        BroadbandAdapter.ReadPciDma(state.Pci, state.TxAddr[descriptor], buffer[..size]);
        state.TxStatus[descriptor] |= TxHostOwns;
        state.TxStatus[descriptor] |= TxStatOK;
        TransferFrame(state, buffer[..size], false);
        Log($"+++ transmitted {size} bytes from descriptor {descriptor}");
        state.IntrStatus |= TxOK;
        UpdateIrq(state);
        return true;
    }

    private static void Transmit(Rtl8139State state)
    {
        if (TransmitOne(state, (int)state.CurrentTxDescriptor))
            state.CurrentTxDescriptor = (state.CurrentTxDescriptor + 1) % 4;
        else
            Log($"transmitter queue stalled, current TxDesc = {state.CurrentTxDescriptor}");
    }

    private static void WriteTxStatus(Rtl8139State state, int offset, uint value)
    {
        int descriptor = offset / 4;
        Log($"TxStatus write offset=0x{offset:x} val=0x{value:x8} descriptor={descriptor}");
        value &= ~0xff00c000u;
        value = SetMasked(value, 0x00c00000, state.TxStatus[descriptor]);
        state.TxStatus[descriptor] = value;
        Transmit(state);
    }

    private static uint ReadTxRegister(uint[] registers, int baseAddress, byte address, int size)
    {
        int register = (address - baseAddress) / 4;
        int offset = address & 3;
        if ((address & (size - 1)) != 0)
        {
            Log($"not implemented read for TxStatus/TxAddr addr=0x{address:x} size=0x{size:x}");
            return 0;
        }
        switch (size)
        {
            case 1:
            case 2:
            case 4:
                uint result = (uint)((registers[register] >> (offset * 8)) & ((1ul << (size * 8)) - 1));
                Log($"TxStatus/TxAddr[{register}] read addr=0x{address:x} size=0x{size:x} val=0x{result:x8}");
                return result;
            default:
                Log($"unsupported size 0x{size:x} of TxStatus/TxAddr reading");
                return 0;
        }
    }

    private static ushort ReadTxSummary(Rtl8139State state)
    {
        ushort result = 0;
        for (int i = 0; i < 4; i++)
        {
            uint status = state.TxStatus[i];
            if ((status & TxStatOK) != 0) result |= (ushort)(TSAD_TOK0 << i);
            if ((status & TxUnderrun) != 0) result |= (ushort)(TSAD_TUN0 << i);
            if ((status & TxAborted) != 0) result |= (ushort)(TSAD_TABT0 << i);
            if ((status & TxHostOwns) != 0) result |= (ushort)(TSAD_OWN0 << i);
        }
        Log($"TSAD read val=0x{result:x4}");
        return result;
    }

    private static ushort ReadCscr(Rtl8139State state)
    {
        Log($"CSCR read val=0x{state.Cscr:x4}");
        return state.Cscr;
    }

    private static void WriteTxAddress(Rtl8139State state, int offset, uint value)
    {
        Log($"TxAddr write offset=0x{offset:x} val=0x{value:x8}");
        state.TxAddr[offset / 4] = value;
    }

    private static uint ReadTxAddress(Rtl8139State state, int offset)
    {
        uint result = state.TxAddr[offset / 4];
        Log($"TxAddr read offset=0x{offset:x} val=0x{result:x8}");
        return result;
    }

    private static void WriteRxBufferPointer(Rtl8139State state, uint value)
    {
        Log($"RxBufPtr write val=0x{value:x4}");
        state.RxBufPtr = Mod2(value + 0x10, state.RxBufferSize);
        Log($"CAPR write: rx buffer length {state.RxBufferSize} head 0x{state.RxBufAddr:x4} read 0x{state.RxBufPtr:x4}");
    }

    private static uint ReadRxBufferPointer(Rtl8139State state)
    {
        uint result = unchecked(state.RxBufPtr - 0x10);
        Log($"RxBufPtr read val=0x{result:x4}");
        return result;
    }

    private static uint ReadRxBufferAddress(Rtl8139State state)
    {
        Log($"RxBufAddr read val=0x{state.RxBufAddr:x4}");
        return state.RxBufAddr;
    }

    private static void WriteRxBuffer(Rtl8139State state, uint value)
    {
        Log($"RxBuf write val=0x{value:x8}");
        state.RxBuf = value;
    }

    private static uint ReadRxBuffer(Rtl8139State state)
    {
        Log($"RxBuf read val=0x{state.RxBuf:x8}");
        return state.RxBuf;
    }

    private static void WriteInterruptMask(Rtl8139State state, uint value)
    {
        Log($"IntrMask write(w) val=0x{value:x4}");
        state.IntrMask = (ushort)SetMasked(value, 0x1e00, state.IntrMask);
        UpdateIrq(state);
    }

    private static uint ReadInterruptMask(Rtl8139State state)
    {
        Log($"IntrMask read(w) val=0x{state.IntrMask:x4}");
        return state.IntrMask;
    }

    private static void WriteInterruptStatus(Rtl8139State state, uint value)
    {
        Log($"IntrStatus write(w) val=0x{value:x4}");
        ushort status = (ushort)(state.IntrStatus & ~value);
        status = (ushort)SetMasked(status, 0x1e00, state.IntrStatus);
        state.IntrStatus = 0;
        UpdateIrq(state);
        state.IntrStatus = status;
        SetNextTimer(state);
        UpdateIrq(state);
    }

    private static uint ReadInterruptStatus(Rtl8139State state)
    {
        Log($"IntrStatus read(w) val=0x{state.IntrStatus:x4}");
        return state.IntrStatus;
    }

    private static void WriteMultiInterrupt(Rtl8139State state, uint value)
    {
        Log($"MultiIntr write(w) val=0x{value:x4}");
        state.MultiIntr = (ushort)SetMasked(value, 0xf000, state.MultiIntr);
    }

    private static uint ReadMultiInterrupt(Rtl8139State state)
    {
        Log($"MultiIntr read(w) val=0x{state.MultiIntr:x4}");
        return state.MultiIntr;
    }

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
                    state.ClockEnabled = 1;
                else if (value == 'H')
                    state.ClockEnabled = 0;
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

    private static void SetNextTimer(Rtl8139State state)
    {
#if RTL8139_TIMER
        const long nanosecondsPerPeriod = (long)PciPeriod << 32;
        Log("entered rtl8139_set_next_tctr_time");
        while (state.TctrBase + nanosecondsPerPeriod <= Rtl8139VirtualTimer.NowNanoseconds)
            state.TctrBase += nanosecondsPerPeriod;
        if (state.TimerInt == 0)
            state.Timer!.Cancel();
        else
        {
            long delta = (long)state.TimerInt * PciPeriod;
            if (state.TctrBase + delta <= Rtl8139VirtualTimer.NowNanoseconds)
                delta += nanosecondsPerPeriod;
            state.Timer!.Schedule(state.TctrBase + delta);
        }
#endif
    }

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

    internal static partial void WritePort(Rtl8139State state, ulong address, ulong value, uint size)
    {
        switch (size)
        {
            case 1: WriteByte(state, (byte)address, (uint)value); break;
            case 2: WriteWord(state, (byte)address, (uint)value); break;
            case 4: WriteDword(state, (byte)address, (uint)value); break;
        }
    }

    internal static partial ulong ReadPort(Rtl8139State state, ulong address, uint size) => size switch
    {
        1 => ReadByte(state, (byte)address),
        2 => ReadWord(state, (byte)address),
        4 => ReadDword(state, (byte)address),
        _ => ulong.MaxValue
    };

#if RTL8139_TIMER
    private static void TimerExpired(Rtl8139State state)
    {
        if (state.ClockEnabled == 0)
        {
            Log(">>> timer: clock is not running");
            return;
        }
        state.IntrStatus |= PCSTimeout;
        UpdateIrq(state);
        SetNextTimer(state);
    }
#endif

    private static int ScheduledLinkChange(Rtl8139State state)
    {
        state.IntrStatus |= RxUnderrun;
        UpdateIrq(state);
        return 0;
    }

    private static void Unrealize(Rtl8139State state)
    {
#if RTL8139_TIMER
        try
        {
            state.Timer!.Cancel();
        }
        finally
        {
            state.Timer!.Dispose();
        }
#endif
    }

    internal static partial void Realize(Rtl8139State state)
    {
        Rtl8139PciDevice pci = state.Pci;
        pci.Config[Rtl8139PciDevice.InterruptPin] = 1;
        pci.Config[Rtl8139PciDevice.CapabilityList] = 0xdc;
        state.BarIo.Size = 0x100;
        state.BarMemory.Size = 0x100;
        BroadbandAdapter.RegisterPciBar(pci, 0, Rtl8139PciDevice.BaseAddressSpaceIo, state.BarIo);
        BroadbandAdapter.RegisterPciBar(pci, 1, Rtl8139PciDevice.BaseAddressSpaceMemory, state.BarMemory);

        byte[] mac = state.Config.MacAddress;
        state.Eeprom.Contents[0] = 0x8129;
        state.Eeprom.Contents[1] = Rtl8139PciDevice.VendorRealtek;
        state.Eeprom.Contents[2] = Rtl8139PciDevice.DeviceRealtek8139;
        state.Eeprom.Contents[7] = (ushort)(mac[0] | mac[1] << 8);
        state.Eeprom.Contents[8] = (ushort)(mac[2] | mac[3] << 8);
        state.Eeprom.Contents[9] = (ushort)(mac[4] | mac[5] << 8);

#if RTL8139_TIMER
        state.Timer = new Rtl8139VirtualTimer(() => TimerExpired(state));
#endif
    }

    internal static partial Rtl8139State Init(Rtl8139NicConfig config)
    {
        var state = new Rtl8139State(config);
        state.SchedulerId = Sh4DreamcastRuntime.Scheduler.Register(0,
            (_, _, _, _) => ScheduledLinkChange(state));
        return state;
    }

    internal static partial void Destroy(Rtl8139State state)
    {
        try
        {
            Unrealize(state);
        }
        finally
        {
            Sh4DreamcastRuntime.Scheduler.Unregister(state.SchedulerId);
        }
    }

    internal static partial void Serialize(Rtl8139State state, BinaryWriter writer)
    {
        writer.Write(state.Pci.Config);
        writer.Write(state.Pci.CheckMask);
        writer.Write(state.Pci.WriteMask);
        writer.Write(System.Runtime.InteropServices.MemoryMarshal.AsBytes(state.Pci.Regions.AsSpan()));
        writer.Write(state.Phys);
        writer.Write(state.Mult);
        foreach (uint value in state.TxStatus)
            writer.Write(value);
        foreach (uint value in state.TxAddr)
            writer.Write(value);
        writer.Write(state.RxBuf);
        writer.Write(state.RxBufferSize);
        writer.Write(state.RxBufPtr);
        writer.Write(state.RxBufAddr);
        writer.Write(state.IntrStatus);
        writer.Write(state.IntrMask);
        writer.Write(state.TxConfig);
        writer.Write(state.RxConfig);
        writer.Write(state.RxMissed);
        writer.Write(state.Cscr);
        writer.Write(state.Cfg9346);
        writer.Write(state.Config0);
        writer.Write(state.Config1);
        writer.Write(state.Config3);
        writer.Write(state.Config4);
        writer.Write(state.Config5);
        writer.Write(state.ClockEnabled);
        writer.Write(state.ChipCommand);
        writer.Write(state.MultiIntr);
        writer.Write(state.BasicModeCtrl);
        writer.Write(state.BasicModeStatus);
        writer.Write(state.NWayAdvert);
        writer.Write(state.NWayLpar);
        writer.Write(state.NWayExpansion);
        writer.Write(state.Config.MacAddress);
        writer.Write(state.CurrentTxDescriptor);
        foreach (ushort value in state.Eeprom.Contents)
            writer.Write(value);
        writer.Write(state.Eeprom.Mode);
        writer.Write(state.Eeprom.Tick);
        writer.Write(state.Eeprom.Address);
        writer.Write(state.Eeprom.Input);
        writer.Write(state.Eeprom.Output);
        writer.Write(state.Eeprom.Cs);
        writer.Write(state.Eeprom.Sk);
        writer.Write(state.Eeprom.Di);
        writer.Write(state.Eeprom.Do);
        writer.Write(state.Tctr);
        writer.Write(state.TimerInt);
        writer.Write(state.TctrBase);
        Sh4DreamcastRuntime.Scheduler.Serialize(writer, state.SchedulerId);
    }

    internal static partial bool Deserialize(Rtl8139State? state, BinaryReader reader, int version)
    {
        if (state is null)
        {
            Span<byte> skipped = stackalloc byte[1221];
            reader.BaseStream.ReadExactly(skipped);
            return false;
        }
        reader.BaseStream.ReadExactly(state.Pci.Config);
        reader.BaseStream.ReadExactly(state.Pci.CheckMask);
        reader.BaseStream.ReadExactly(state.Pci.WriteMask);
        reader.BaseStream.ReadExactly(System.Runtime.InteropServices.MemoryMarshal.AsBytes(state.Pci.Regions.AsSpan()));
        reader.BaseStream.ReadExactly(state.Phys);
        reader.BaseStream.ReadExactly(state.Mult);
        for (int i = 0; i < state.TxStatus.Length; i++)
            state.TxStatus[i] = reader.ReadUInt32();
        for (int i = 0; i < state.TxAddr.Length; i++)
            state.TxAddr[i] = reader.ReadUInt32();
        state.RxBuf = reader.ReadUInt32();
        state.RxBufferSize = reader.ReadUInt32();
        state.RxBufPtr = reader.ReadUInt32();
        state.RxBufAddr = reader.ReadUInt32();
        state.IntrStatus = reader.ReadUInt16();
        state.IntrMask = reader.ReadUInt16();
        state.TxConfig = reader.ReadUInt32();
        state.RxConfig = reader.ReadUInt32();
        state.RxMissed = reader.ReadUInt32();
        state.Cscr = reader.ReadUInt16();
        state.Cfg9346 = reader.ReadByte();
        state.Config0 = reader.ReadByte();
        state.Config1 = reader.ReadByte();
        state.Config3 = reader.ReadByte();
        state.Config4 = reader.ReadByte();
        state.Config5 = reader.ReadByte();
        state.ClockEnabled = reader.ReadByte();
        state.ChipCommand = reader.ReadByte();
        state.MultiIntr = reader.ReadUInt16();
        state.BasicModeCtrl = reader.ReadUInt16();
        state.BasicModeStatus = reader.ReadUInt16();
        state.NWayAdvert = reader.ReadUInt16();
        state.NWayLpar = reader.ReadUInt16();
        state.NWayExpansion = reader.ReadUInt16();
        reader.BaseStream.ReadExactly(state.Config.MacAddress);
        state.CurrentTxDescriptor = reader.ReadUInt32();
        for (int i = 0; i < state.Eeprom.Contents.Length; i++)
            state.Eeprom.Contents[i] = reader.ReadUInt16();
        state.Eeprom.Mode = reader.ReadInt32();
        state.Eeprom.Tick = reader.ReadUInt32();
        state.Eeprom.Address = reader.ReadByte();
        state.Eeprom.Input = reader.ReadUInt16();
        state.Eeprom.Output = reader.ReadUInt16();
        state.Eeprom.Cs = reader.ReadByte();
        state.Eeprom.Sk = reader.ReadByte();
        state.Eeprom.Di = reader.ReadByte();
        state.Eeprom.Do = reader.ReadByte();
        state.Tctr = reader.ReadUInt32();
        state.TimerInt = reader.ReadUInt32();
        state.TctrBase = reader.ReadInt64();
        if (version >= 833)
            Sh4DreamcastRuntime.Scheduler.Deserialize(reader, state.SchedulerId);

        return (state.ChipCommand & CmdRxEnb) != 0;
    }
}
