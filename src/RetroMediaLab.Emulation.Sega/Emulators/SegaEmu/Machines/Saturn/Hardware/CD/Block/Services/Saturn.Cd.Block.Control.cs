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

    public int Initialize(int cartridgeType, int coreId, string? cdPath, string? mpegPath,
        string? modemIp, string? modemPort)
    {
        _area = new SaturnCdBlockState
        {
            CartridgeType = cartridgeType,
            MpegPath = mpegPath,
        };

        bool initialized = false;
        try
        {
            int result = ChangeCdCore(coreId, cdPath);
            if (result != 0)
                return result;

            Reset();

            if (Area.CartridgeType == NetlinkCartridge)
            {
                result = _connections.InitializeNetlink(modemIp, modemPort);
                if (result != 0)
                    return result;
            }
            else if (Area.CartridgeType == JapaneseModemCartridge)
            {
                result = _connections.InitializeJapaneseModem(modemIp, modemPort);
                if (result != 0)
                    return result;
            }

            _initialProgram = new InitialProgram();
            initialized = true;
            return 0;
        }
        finally
        {
            if (!initialized)
                Dispose();
        }
    }

    private int ChangeCdCore(int coreId, string? cdPath, bool initializing = true)
    {
        Area.CdInterface?.Deinitialize();

        if (coreId == SaturnCdInterface.Default)
            coreId = 0;

        foreach (SaturnCdInterface cdInterface in _connections.CdInterfaces)
        {
            if (cdInterface.Id == coreId)
            {
                Area.CdInterface = cdInterface;
                break;
            }
        }

        if (Area.CdInterface is null)
        {
            Area.CdInterface = _connections.DummyCd;
            return -1;
        }

        if (Area.CdInterface.Initialize(cdPath) != 0)
        {
            _connections.ReportCdInitializationError(Area.CdInterface.Name);
            Area.CdInterface = _connections.DummyCd;
        }

        if (initializing)
        {
            Area.DiskChanged = 1;
            Area.Status = StatusPause;
            _connections.RecheckRegion();
        }
        return 0;
    }

    public void Dispose()
    {
        SaturnCdBlockState? area = _area;
        if (area is null)
            return;

        try
        {
            area.CdInterface?.Deinitialize();
        }
        finally
        {
            try
            {
                if (area.CartridgeType == NetlinkCartridge)
                    _connections.DeinitializeNetlink();
                else if (area.CartridgeType == JapaneseModemCartridge)
                    _connections.DeinitializeJapaneseModem();
            }
            finally
            {
                _area = null;
                _initialProgram = null;
                UpdateInterruptLine();
            }
        }
    }

}
