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

    private void AuthenticateDevice()
    {
        int mpegAuthentication = _executingCommandData[1] & 0xFF;
        if (mpegAuthentication != 1)
        {
            int filterNumber = _executingCommandData[2] >> 8;
            if (filterNumber >= MaxSelectors)
            {
                ReportCdStatus(StatusReject);
                SetHirq(HirqCmok);
                return;
            }
        }

        if ((Area.Status & 0xF) != StatusNoDisc && (Area.Status & 0xF) != StatusOpen)
        {
            Area.Status = StatusBusy;
            Area.Reg.Cr1 = (ushort)((Area.Status << 8) | 0xFF);
            Area.Reg.Cr2 = 0xFFFF;
            Area.Reg.Cr3 = 0xFFFF;
            Area.Reg.Cr4 = 0xFFFF;

            if (mpegAuthentication == 1)
            {
                SetHirq(HirqMped);
                Area.MpegAuthentication = 2;
            }
            else
            {
                RefreshMediaToc();
                if (Area.Toc[0] != uint.MaxValue && (Area.Toc[0] & 0x40000000) == 0)
                {
                    Area.SaturnAuthentication = 1;
                    Area.CommandExecutionTiming = CdClocksToMicroseconds(200);
                    Area.DelayedHirq = HirqEfls;
                }
                else
                {
                    StartDiscAuthentication(_executingCommandData[2] >> 8);
                    ReportCdStatus(Area.Status);
                    SetHirq(HirqCmok);
                    return;
                }
            }

            Area.Status = StatusPause;
        }
        else
        {
            if (mpegAuthentication == 1)
            {
                SetHirq(HirqMped);
                Area.MpegAuthentication = 2;
            }
            else
            {
                Area.OneSectorStored = true;
                SetHirq(HirqEfls | HirqCsct);
            }
        }

        ReportCdStatus(Area.Status);
        SetHirq(HirqCmok);
    }

    private void StartDiscAuthentication(int filterNumber)
    {
        _connections.ClearCdda();
        DisconnectFilterInput(filterNumber);
        Filter filter = Area.Filters[filterNumber];
        filter.TrueConnection = (byte)filterNumber;
        filter.FalseConnection = 0xFF;
        filter.Fad = filter.Range = 0;
        filter.Mode = 0;
        Area.CdDeviceOutput = filter;
        Area.CdDeviceOutputNumber = (byte)filterNumber;
        Area.SaturnAuthentication = 0xFF;
        _authenticatingDisc = true;
        _authenticationFilter = filterNumber;
        _seekOriginFad = ReportedFad == uint.MaxValue ? 0 : ReportedFad;
        _seekPauseFad = 150;
        _seekToPlayback = false;
        _initialSeekPhase = InitialSeekPhase.Position;
        _initialSeekMicroseconds = CdClocksToMicroseconds(500);
    }

    private void FinishDiscAuthentication(ushort result)
    {
        _authenticatingDisc = false;
        Area.SaturnAuthentication = result;
        Area.CdDeviceOutput = null;
        Area.CdDeviceOutputNumber = 0xFF;
        ClearSelectorPartition(Area.Partitions[_authenticationFilter]);
        if (result != 0)
            Area.OneSectorStored = true;
        SetHirq(result != 0 ? (ushort)(HirqEfls | HirqCsct) : HirqEfls);
    }

    private ushort ReadDiscAuthentication(uint fad)
    {
        Span<byte> sector = stackalloc byte[2448];
        if (Area.CdInterface!.ReadSectorFad(fad, sector) == 0)
            return 0;

        int dataOffset = sector[15] == 2 ? 24 : 16;
        return sector.Slice(dataOffset, 16).SequenceEqual("SEGA SEGASATURN "u8) ? (ushort)4 : (ushort)2;
    }

    private void IsDeviceAuthenticated()
    {
        Area.Reg.Cr1 = (ushort)(Area.Status << 8);
        if (_executingCommandData[1] != 0)
            Area.Reg.Cr2 = Area.MpegAuthentication;
        else
            Area.Reg.Cr2 = Area.SaturnAuthentication;
        Area.Reg.Cr3 = 0;
        Area.Reg.Cr4 = 0;
        SetHirq(HirqCmok);
    }

}
