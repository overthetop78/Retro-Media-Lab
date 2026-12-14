using RetroMediaLab.Chips.Controllers.Sega.Maple;
using RetroMediaLab.Chips.CPU.Hitachi.SH4;
using RetroMediaLab.Chips.Video.NEC.PowerVr2;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Hardware.JVS;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Hardware.RFID;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast;
using static RetroMediaLab.Chips.Controllers.Sega.Maple.MapleDeviceType;
using static RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Hardware.Maple.AtomiswaveKey;
using System.Diagnostics;
using System.IO;
using System.Security.Cryptography;

namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Hardware.Maple;

internal static partial class MapleConfiguration
{

    private static void CreateDreamcastDevices()
    {
        for (uint bus = 0; bus < MapleBusConstants.PortCount; bus++)
        {
            MapleDeviceType main = MapleSettings.MainDevices[bus];
            if (main == None)
                continue;

            Create(main, bus, 5);
            for (uint slot = 0; slot < MapleSettings.ExpansionSlotCount; slot++)
            {
                MapleDeviceType expansion = MapleSettings.ExpansionDevices[bus, slot];
                if (expansion != None)
                    Create(expansion, bus, slot);
            }
        }
    }

}
