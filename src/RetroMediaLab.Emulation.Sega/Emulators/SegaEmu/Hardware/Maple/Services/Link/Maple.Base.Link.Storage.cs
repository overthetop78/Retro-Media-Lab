using RetroMediaLab.Chips.Controllers.Sega.Maple;
using RetroMediaLab.Chips.CPU.Hitachi.SH4;
using RetroMediaLab.Chips.Video.NEC.PowerVr2;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Hardware.JVS;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Hardware.RFID;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast;
using System.Diagnostics;
using System.IO;

namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Hardware.Maple;

internal abstract partial class BaseMapleLink
{

    protected readonly bool StorageSupported;

    protected bool VmuStorage;

}

internal abstract partial class BaseMapleLink
{

    protected void DisableStorage()
    {
        if (!VmuStorage)
            return;
        VmuStorage = false;
        if (IsGameStarted)
        {
            int bus = Bus;
            uint ports = Ports;
            RunOnEmulationThread(() =>
            {
                if (bus != -1 && (ports & 1) != 0)
                    MapleInterface.ReconnectDevice(bus, 0);
                if (bus != -1 && (ports & 2) != 0)
                    MapleInterface.ReconnectDevice(bus, 1);
            });
        }
    }


    internal override bool StorageEnabled
    {
        get
        {
            if (!IsConnected)
                return false;
            if (!IsGameStarted)
                return StorageSupported && UsePhysicalVmuMemory;
            return VmuStorage;
        }
    }

}
