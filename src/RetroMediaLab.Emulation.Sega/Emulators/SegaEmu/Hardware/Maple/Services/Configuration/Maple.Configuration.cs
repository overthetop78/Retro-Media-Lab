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
    internal static int GetPortCount(MapleDeviceType type) => type switch
    {
        MapleDeviceType.SegaController or MapleDeviceType.SegaControllerXl => 2,
        MapleDeviceType.LightGun or MapleDeviceType.TwinStick or MapleDeviceType.AsciiStick
            or MapleDeviceType.RacingController => 1,
        _ => 0
    };


    internal static readonly MapleInputState[] InputState = [new(), new(), new(), new()];

}
