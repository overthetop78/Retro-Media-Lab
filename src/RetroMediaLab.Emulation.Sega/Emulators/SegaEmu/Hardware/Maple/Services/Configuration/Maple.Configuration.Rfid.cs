using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Hardware.RFID;








namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Hardware.Maple;

internal sealed partial class MapleConfiguration
{
    internal void InsertRfidCard(int player)
    {
        MapleDevice? device = _owner.Interface.Devices[1 + player, 5];
        if (device is not null && device.DeviceType == MapleDeviceType.RfidReaderWriter)
            ((MapleRfidReaderWriterImpl)device).InsertCard();
    }


    internal void SetRfidCardData(int player, ReadOnlySpan<byte> data)
    {
        MapleDevice? device = _owner.Interface.Devices[1 + player, 5];
        if (device is not null && device.DeviceType == MapleDeviceType.RfidReaderWriter)
            ((MapleRfidReaderWriterImpl)device).SetCardData(data);
    }


    internal ReadOnlyMemory<byte>? GetRfidCardData(int player)
    {
        MapleDevice? device = _owner.Interface.Devices[1 + player, 5];
        return device is not null && device.DeviceType == MapleDeviceType.RfidReaderWriter
            ? ((MapleRfidReaderWriterImpl)device).GetCardData() : null;
    }

}
