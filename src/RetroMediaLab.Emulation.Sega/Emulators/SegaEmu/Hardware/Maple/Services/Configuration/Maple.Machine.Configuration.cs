using RetroMediaLab.Chips.Controllers.Sega.Maple;
using RetroMediaLab.Chips.CPU.Hitachi.SH4;
using RetroMediaLab.Chips.Video.NEC.PowerVr2;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Hardware.JVS;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Hardware.RFID;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast;
using System.IO;

namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Hardware.Maple;

public static partial class MapleMachine
{

    public static void ConfigurePort(int port, MapleDeviceType device, ReadOnlySpan<MapleDeviceType> expansions)
    {
        if (expansions.Length > ExpansionSlotCount)
            throw new ArgumentOutOfRangeException(nameof(expansions));

        MapleSettings.MainDevices[port] = device;
        for (int slot = 0; slot < ExpansionSlotCount; slot++)
            MapleSettings.ExpansionDevices[port, slot] = slot < expansions.Length ? expansions[slot] : MapleDeviceType.None;
    }


    public static void ConfigureStorage(Func<string> arcadePath) => MapleHostStorage.Configure(arcadePath);

}
