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

    internal const uint ButtonC = 1u << 0;

    internal const uint ButtonB = 1u << 1;

    internal const uint ButtonA = 1u << 2;

    internal const uint ButtonStart = 1u << 3;

    internal const uint DpadUp = 1u << 4;

    internal const uint DpadDown = 1u << 5;

    internal const uint DpadLeft = 1u << 6;

    internal const uint DpadRight = 1u << 7;

    internal const uint ButtonY = 1u << 9;

    internal const uint ButtonX = 1u << 10;

    internal const uint Dpad2Up = 1u << 12;

    internal const uint Dpad2Down = 1u << 13;

    internal const uint Dpad2Left = 1u << 14;

    internal const uint Dpad2Right = 1u << 15;

    internal const uint ButtonReload = 1u << 16;

}
