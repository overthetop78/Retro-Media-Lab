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

internal static partial class MapleDevices
{
    internal const string SegaControllerName = "Dreamcast Controller";

    internal const string SegaDreameyeName1 = "Dreamcast Camera Flash  Device";

    internal const string SegaDreameyeName2 = "Dreamcast Camera Flash LDevice";

    internal const string SegaLightGunName = "Dreamcast Gun";

    internal const string SegaBrand = "Produced By or Under License From SEGA ENTERPRISES,LTD.";

}
