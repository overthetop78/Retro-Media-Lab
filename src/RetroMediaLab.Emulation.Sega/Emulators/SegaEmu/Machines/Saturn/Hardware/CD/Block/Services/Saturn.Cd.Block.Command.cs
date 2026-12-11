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

    private void CompleteDelayedCommand()
    {
        SetHirq(Area.DelayedHirq);
    }

    private void ExecuteCommand()
    {
        _executingCommandData[0] = Area.Reg.Cr1;
        _executingCommandData[1] = Area.Reg.Cr2;
        _executingCommandData[2] = Area.Reg.Cr3;
        _executingCommandData[3] = Area.Reg.Cr4;
        int instruction = _executingCommandData[0] >> 8;
        Area.Reg.Hirq &= unchecked((ushort)~HirqCmok);
        UpdateInterruptLine();

        if (_authenticatingDisc)
        {
            Area.Reg.Cr1 = Area.Reg.Cr2 = Area.Reg.Cr3 = Area.Reg.Cr4 = 0xFFFF;
            SetHirq(HirqCmok);
            return;
        }

        switch (instruction)
        {
            case 0x00: GetStatus(); break;
            case 0x01: GetHardwareInfo(); break;
            case 0x02: GetToc(); break;
            case 0x03: GetSessionInfo(); break;
            case 0x04: InitializeCdSystem(); break;
            case 0x05: OpenTray(); break;
            case 0x06: EndDataTransfer(); break;
            case 0x10: PlayDisc(); break;
            case 0x11: SeekDisc(); break;
            case 0x12: ScanDisc(); break;
            case 0x20: GetSubcodeQRw(); break;
            case 0x30: SetCdDeviceConnection(); break;
            case 0x31: GetCdDeviceConnection(); break;
            case 0x32: GetLastBufferDestination(); break;
            case 0x40: SetFilterRange(); break;
            case 0x41: GetFilterRange(); break;
            case 0x42: SetFilterSubheaderConditions(); break;
            case 0x43: GetFilterSubheaderConditions(); break;
            case 0x44: SetFilterMode(); break;
            case 0x45: GetFilterMode(); break;
            case 0x46: SetFilterConnection(); break;
            case 0x47: GetFilterConnection(); break;
            case 0x48: ResetSelector(); break;
            case 0x50: GetBufferSize(); break;
            case 0x51: GetSectorNumber(); break;
            case 0x52: CalculateActualSize(); break;
            case 0x53: GetActualSize(); break;
            case 0x54: GetSectorInfo(); break;
            case 0x55: ExecuteFadSearch(); break;
            case 0x56: GetFadSearchResults(); break;
            case 0x60: SetSectorLength(); break;
            case 0x61: GetSectorData(); break;
            case 0x62: DeleteSectorData(); break;
            case 0x63: GetThenDeleteSectorData(); break;
            case 0x64: PutSectorData(); break;
            case 0x65: CopySectorData(); break;
            case 0x66: MoveSectorData(); break;
            case 0x67: GetCopyError(); break;
            case 0x70: ChangeDirectory(); break;
            case 0x71: ReadDirectory(); break;
            case 0x72: GetFileSystemScope(); break;
            case 0x73: GetFileInfo(); break;
            case 0x74: ReadFile(); break;
            case 0x75: AbortFile(); break;
            case 0x90: MpegGetStatus(); break;
            case 0x91: MpegGetInterrupt(); break;
            case 0x92: MpegSetInterruptMask(); break;
            case 0x93: MpegInitialize(); break;
            case 0x94: MpegSetMode(); break;
            case 0x95: MpegPlay(); break;
            case 0x96: MpegSetDecodingMethod(); break;
            case 0x9A: MpegSetConnection(); break;
            case 0x9B: MpegGetConnection(); break;
            case 0x9D: MpegSetStream(); break;
            case 0x9E: MpegGetStream(); break;
            case 0xA0: MpegDisplay(); break;
            case 0xA1: MpegSetWindow(); break;
            case 0xA2: MpegSetBorderColor(); break;
            case 0xA3: MpegSetFade(); break;
            case 0xA4: MpegSetVideoEffects(); break;
            case 0xAF: MpegSetLsi(); break;
            case 0xE0: AuthenticateDevice(); break;
            case 0xE1: IsDeviceAuthenticated(); break;
            case 0xE2: GetMpegRom(); break;
        }
    }

}
