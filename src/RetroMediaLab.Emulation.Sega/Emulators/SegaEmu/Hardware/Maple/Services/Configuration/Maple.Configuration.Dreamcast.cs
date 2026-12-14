using static RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Hardware.Maple.MapleDeviceType;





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
