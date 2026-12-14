using RetroMediaLab.Chips.Controllers.Sega.Maple;
using RetroMediaLab.Chips.CPU.Hitachi.SH4;
using RetroMediaLab.Chips.Video.NEC.PowerVr2;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Hardware.JVS;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Hardware.RFID;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast;
using static RetroMediaLab.Chips.Controllers.Sega.Maple.MapleProtocol;
using static RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Hardware.Maple.MapleDevices;
using System.Diagnostics;
using System.IO;
using System.Numerics;
using System.Text;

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
