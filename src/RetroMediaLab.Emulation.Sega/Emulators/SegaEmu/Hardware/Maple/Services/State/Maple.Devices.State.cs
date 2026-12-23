using static RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Hardware.Maple.MapleDeviceType;





namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Hardware.Maple;

internal sealed partial class MapleConfiguration
{

    internal void SerializeDevices(BinaryWriter writer, Action<BinaryWriter>? captureController)
    {
        captureController?.Invoke(writer);
        for (int bus = 0; bus < MapleBusConstants.PortCount; bus++)
        for (int port = 0; port < 6; port++)
        {
            MapleDevice? device = _owner.Interface.Devices[bus, port];
            writer.Write((byte)(device?.DeviceType ?? None));
            device?.Serialize(writer);
        }
    }


    internal void DeserializeDevices(BinaryReader reader, bool rollback, Action<BinaryReader>? restoreController)
    {
        if (!rollback)
            DestroyDevices(false);
        restoreController?.Invoke(reader);
        for (uint bus = 0; bus < MapleBusConstants.PortCount; bus++)
        for (uint port = 0; port < 6; port++)
        {
            var type = (MapleDeviceType)reader.ReadByte();
            if (type != None)
            {
                if (!rollback && type != NaomiJamma)
                    Create(type, bus, port);
                _owner.Interface.Devices[bus, port]!.Deserialize(reader);
            }
        }
    }

}
