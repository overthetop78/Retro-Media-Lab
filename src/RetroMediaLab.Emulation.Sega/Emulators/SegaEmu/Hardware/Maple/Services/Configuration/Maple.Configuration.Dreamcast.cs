using static RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Hardware.Maple.MapleDeviceType;





namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Hardware.Maple;

internal sealed partial class MapleConfiguration
{

    private void CreateDreamcastDevices()
    {
        for (uint bus = 0; bus < MapleBusConstants.PortCount; bus++)
        {
            MapleDeviceType main = _owner.Settings.MainDevices[bus];
            if (main == None)
                continue;

            Create(main, bus, 5);
            for (uint slot = 0; slot < MapleSettings.ExpansionSlotCount; slot++)
            {
                MapleDeviceType expansion = _owner.Settings.ExpansionDevices[bus, slot];
                if (expansion != None)
                    Create(expansion, bus, slot);
            }
        }
    }

}
