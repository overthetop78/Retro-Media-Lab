using RetroMediaLab.Chips.Controllers.Sega.Maple;
using RetroMediaLab.Chips.CPU.Hitachi.SH4;
using RetroMediaLab.Chips.Video.NEC.PowerVr2;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Hardware.JVS;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Hardware.RFID;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast;
using static RetroMediaLab.Chips.Controllers.Sega.Maple.MapleDeviceType;
using static RetroMediaLab.Chips.Controllers.Sega.Maple.MapleProtocol;
using static RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Hardware.Maple.MapleDevices;
using System.Buffers.Binary;
using System.Diagnostics;
using System.IO;

namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Hardware.Maple;

public abstract unsafe partial class MaplePeripheralBase : MapleBase
{
    protected bool RelayMapleLink()
    {
        var link = MapleLink.GetMapleLink(BusId, BusPort);
        return link is null || link.Send(*InMessage);
    }

}

internal abstract partial class BaseMapleLink : MapleLink, IDisposable
{
    protected virtual void GameTermination()
    {
    }

}

internal abstract partial class BaseMapleLink
{
    protected BaseMapleLink(bool storageSupported)
    {
        StorageSupported = storageSupported;
        Listen(EventHandler);
        if (IsGameStarted)
            VmuStorage = storageSupported && UsePhysicalVmuMemory;
    }


    public virtual void Dispose() => Unlisten(EventHandler);


    protected virtual void GameStarted()
    {
        VmuStorage = StorageSupported && UsePhysicalVmuMemory && IsConnected;
    }


    private void EventHandler(MapleLinkEvent kind)
    {
        switch (kind)
        {
            case MapleLinkEvent.Start:
                GameStarted();
                break;
            case MapleLinkEvent.Terminate:
                GameTermination();
                break;
            case MapleLinkEvent.LoadState:
                if (VmuStorage)
                {
                    Trace.TraceWarning("State loaded but VMU has storage enabled");
                    DisableStorage();
                }
                break;
        }
    }


    internal override bool HandleGetLastError(in MapleMessage message) => true;

}
