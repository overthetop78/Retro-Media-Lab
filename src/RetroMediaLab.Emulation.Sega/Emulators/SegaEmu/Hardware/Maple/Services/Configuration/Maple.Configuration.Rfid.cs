using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Hardware.RFID;








namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Hardware.Maple;

internal static partial class MapleConfiguration
{
    internal static void InsertRfidCard(int player)
    {
        MapleDevice? device = MapleInterface.Devices[1 + player, 5];
        if (device is not null && device.DeviceType == MapleDeviceType.RfidReaderWriter)
            ((MapleRfidReaderWriterImpl)device).InsertCard();
    }


    internal static void SetRfidCardData(int player, ReadOnlySpan<byte> data)
    {
        MapleDevice? device = MapleInterface.Devices[1 + player, 5];
        if (device is not null && device.DeviceType == MapleDeviceType.RfidReaderWriter)
            ((MapleRfidReaderWriterImpl)device).SetCardData(data);
    }


    internal static ReadOnlyMemory<byte>? GetRfidCardData(int player)
    {
        MapleDevice? device = MapleInterface.Devices[1 + player, 5];
        return device is not null && device.DeviceType == MapleDeviceType.RfidReaderWriter
            ? ((MapleRfidReaderWriterImpl)device).GetCardData() : null;
    }

}
