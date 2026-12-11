using System.Buffers.Binary;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Saturn.Hardware.Memory;
using System.IO;
using static RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Saturn.Hardware.CD.SaturnCdBlockState;
using static RetroMediaLab.Chips.Common.Memory.MemoryAccess;
using RetroMediaLab.Chips.Controllers.Sega;
using RetroMediaLab.Chips.CPU.Hitachi.SH1.SH7034.Interfaces;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Saturn.Hardware.CD;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Saturn.Hardware.CD.Media;
using Block = RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Saturn.Hardware.CD.SaturnCdBlockState.Block;

namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Saturn.Hardware.CD;

internal sealed partial class SaturnCdBlock
{

    private const ushort HirqCmok = 0x0001;
    private const ushort HirqDrdy = 0x0002;
    private const ushort HirqCsct = 0x0004;
    private const ushort HirqBful = 0x0008;
    private const ushort HirqPend = 0x0010;
    private const ushort HirqDchg = 0x0020;
    private const ushort HirqEsel = 0x0040;
    private const ushort HirqEhst = 0x0080;
    private const ushort HirqEcpy = 0x0100;
    private const ushort HirqEfls = 0x0200;
    private const ushort HirqScdq = 0x0400;
    private const ushort HirqMped = 0x0800;
    private const ushort HirqMpcm = 0x1000;
    private const ushort HirqMpst = 0x2000;

    private const byte StatusBusy = 0x00;
    private const byte StatusPause = 0x01;
    private const byte StatusStandby = 0x02;
    private const byte StatusPlay = 0x03;
    private const byte StatusSeek = 0x04;
    private const byte StatusScan = 0x05;
    private const byte StatusOpen = 0x06;
    private const byte StatusNoDisc = 0x07;
    private const byte StatusRetry = 0x08;
    private const byte StatusError = 0x09;
    private const byte StatusFatal = 0x0A;
    private const byte StatusPeriodic = 0x20;
    private const byte StatusTransfer = 0x40;
    private const byte StatusWait = 0x80;
    private const byte StatusReject = 0xFF;

    private const int PlayTypeSector = 0x01;
    private const int PlayTypeFile = 0x02;
    private const int TransferInvalid = -1;
    private const int TransferGetSector = 0;
    private const int TransferGetDeleteSector = 2;
    private const int TransferPutSector = 3;
    private const int NetlinkCartridge = 8;
    private const int JapaneseModemCartridge = 10;
    private const uint CdClockHz = 11_289_600;

}
