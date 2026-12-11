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

    private void SetCdDeviceConnection()
    {
        int number = _executingCommandData[2] >> 8;
        if (number == 0xFF)
            Area.CdDeviceOutput = null;
        else if (number < MaxSelectors)
            Area.CdDeviceOutput = Area.Filters[number];

        Area.CdDeviceOutputNumber = (byte)number;
        ReportFilterChange();
    }

    private void GetCdDeviceConnection()
    {
        Area.Reg.Cr1 = (ushort)(Area.Status << 8);
        Area.Reg.Cr2 = 0;
        Area.Reg.Cr3 = (ushort)(Area.CdDeviceOutputNumber << 8);
        Area.Reg.Cr4 = 0;
        SetHirq(HirqCmok);
    }

    private void GetLastBufferDestination()
    {
        Area.Reg.Cr1 = (ushort)(Area.Status << 8);
        Area.Reg.Cr2 = 0;
        Area.Reg.Cr3 = (ushort)(Area.LastBuffer << 8);
        Area.Reg.Cr4 = 0;
        SetHirq(HirqCmok);
    }

    private void SetFilterRange()
    {
        if (!TryGetCommandFilterNumber(out int filterNumber))
            return;

        Filter filter = Area.Filters[filterNumber];
        filter.Fad = ((uint)(_executingCommandData[0] & 0xFF) << 16) | _executingCommandData[1];
        filter.Range = ((uint)(_executingCommandData[2] & 0xFF) << 16) | _executingCommandData[3];
        ReportFilterChange();
    }

    private void GetFilterRange()
    {
        if (!TryGetCommandFilterNumber(out int filterNumber))
            return;

        Filter filter = Area.Filters[filterNumber];
        Area.Reg.Cr1 = (ushort)(((uint)Area.Status << 8) | ((filter.Fad & 0xFF0000) >> 16));
        Area.Reg.Cr2 = unchecked((ushort)filter.Fad);
        Area.Reg.Cr3 = (ushort)((filter.Range & 0xFF0000) >> 16);
        Area.Reg.Cr4 = unchecked((ushort)filter.Range);
        SetHirq(HirqCmok);
    }

    private void SetFilterSubheaderConditions()
    {
        if (!TryGetCommandFilterNumber(out int filterNumber))
            return;

        Filter filter = Area.Filters[filterNumber];
        filter.Channel = unchecked((byte)_executingCommandData[0]);
        filter.SubmodeMask = (byte)(_executingCommandData[1] >> 8);
        filter.CodingInfoMask = unchecked((byte)_executingCommandData[1]);
        filter.FileId = unchecked((byte)_executingCommandData[2]);
        filter.SubmodeValue = (byte)(_executingCommandData[3] >> 8);
        filter.CodingInfoValue = unchecked((byte)_executingCommandData[3]);
        ReportFilterChange();
    }

    private void GetFilterSubheaderConditions()
    {
        if (!TryGetCommandFilterNumber(out int filterNumber))
            return;

        Filter filter = Area.Filters[filterNumber];
        Area.Reg.Cr1 = (ushort)((Area.Status << 8) | filter.Channel);
        Area.Reg.Cr2 = (ushort)((filter.SubmodeMask << 8) | filter.CodingInfoMask);
        Area.Reg.Cr3 = filter.FileId;
        Area.Reg.Cr4 = (ushort)((filter.SubmodeValue << 8) | filter.CodingInfoValue);
        SetHirq(HirqCmok | HirqEsel);
    }

    private void SetFilterMode()
    {
        if (!TryGetCommandFilterNumber(out int filterNumber))
            return;

        Filter filter = Area.Filters[filterNumber];
        filter.Mode = unchecked((byte)_executingCommandData[0]);

        if ((filter.Mode & 0x80) != 0)
        {
            filter.Mode = 0;
            filter.Fad = 0;
            filter.Range = 0;
            filter.Channel = 0;
            filter.SubmodeMask = 0;
            filter.CodingInfoMask = 0;
            filter.SubmodeValue = 0;
            filter.CodingInfoValue = 0;
        }

        ReportFilterChange();
    }

    private static void ResetFilterConditions(Filter filter)
    {
        filter.Mode = 0;
        filter.Fad = 0;
        filter.Range = 0xFFFFFFFF;
        filter.Channel = 0;
        filter.FileId = 0;
        filter.SubmodeMask = 0;
        filter.CodingInfoMask = 0;
        filter.SubmodeValue = 0;
        filter.CodingInfoValue = 0;
    }

    private void GetFilterMode()
    {
        if (!TryGetCommandFilterNumber(out int filterNumber))
            return;

        Filter filter = Area.Filters[filterNumber];
        Area.Reg.Cr1 = (ushort)((Area.Status << 8) | filter.Mode);
        Area.Reg.Cr2 = 0;
        Area.Reg.Cr3 = 0;
        Area.Reg.Cr4 = 0;
        SetHirq(HirqCmok | HirqEsel);
    }

    private void SetFilterConnection()
    {
        if (!TryGetCommandFilterNumber(out int filterNumber))
            return;

        Filter filter = Area.Filters[filterNumber];
        if ((_executingCommandData[0] & 1) != 0)
            filter.TrueConnection = (byte)(_executingCommandData[1] >> 8);
        if ((_executingCommandData[0] & 2) != 0)
            filter.FalseConnection = unchecked((byte)_executingCommandData[1]);

        ReportFilterChange();
    }

    private void GetFilterConnection()
    {
        if (!TryGetCommandFilterNumber(out int filterNumber))
            return;

        Filter filter = Area.Filters[filterNumber];
        Area.Reg.Cr1 = (ushort)(Area.Status << 8);
        Area.Reg.Cr2 = (ushort)((filter.TrueConnection << 8) | filter.FalseConnection);
        Area.Reg.Cr3 = 0;
        Area.Reg.Cr4 = 0;
        SetHirq(HirqCmok);
    }

    private bool TryGetCommandFilterNumber(out int filterNumber)
    {
        filterNumber = _executingCommandData[2] >> 8;
        if (filterNumber < MaxSelectors)
            return true;

        ReportCdStatus(StatusReject);
        SetHirq(HirqCmok);
        return false;
    }

    private void ReportFilterChange()
    {
        ReportCdStatus(Area.Status);
        SetHirq(HirqCmok | HirqEsel);
    }

    private static bool MatchesSectorFilter(Filter filter, Block block)
    {
        bool matches = true;
        if (block.IsMode2)
        {
            if ((filter.Mode & 1) != 0 && block.FileNumber != filter.FileId)
                matches = false;
            if ((filter.Mode & 2) != 0 && block.ChannelNumber != filter.Channel)
                matches = false;
            if ((filter.Mode & 4) != 0 && (block.Submode & filter.SubmodeMask) != filter.SubmodeValue)
                matches = false;
            if ((filter.Mode & 8) != 0 && (block.CodingInfo & filter.CodingInfoMask) != filter.CodingInfoValue)
                matches = false;
            if ((filter.Mode & 0x10) != 0)
                matches = !matches;
        }

        if ((filter.Mode & 0x40) != 0
            && (block.Fad < filter.Fad || block.Fad >= unchecked(filter.Fad + filter.Range)))
            matches = false;

        return matches;
    }

}
