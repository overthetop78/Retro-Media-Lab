using RetroMediaLab.Chips.Controllers.Sega.Maple;
using RetroMediaLab.Chips.CPU.Hitachi.SH4;
using RetroMediaLab.Chips.Video.NEC.PowerVr2;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Hardware.JVS;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Hardware.RFID;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast;
using System.IO;

namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Hardware.Maple;

internal static partial class MapleDevices
{
    internal const uint AWAVE_START_KEY = 1 << 3;

    internal const uint AWAVE_BTN0_KEY = 1 << 2;

    internal const uint AWAVE_BTN1_KEY = 1 << 1;

    internal const uint AWAVE_BTN2_KEY = 1 << 0;

    internal const uint AWAVE_BTN3_KEY = 1 << 10;

    internal const uint AWAVE_BTN4_KEY = 1 << 9;

    internal const uint AWAVE_UP_KEY = 1 << 4;

    internal const uint AWAVE_DOWN_KEY = 1 << 5;

    internal const uint AWAVE_LEFT_KEY = 1 << 6;

    internal const uint AWAVE_RIGHT_KEY = 1 << 7;

    internal const uint AWAVE_SERVICE_KEY = 1 << 13;

    internal const uint AWAVE_TEST_KEY = 1 << 14;

    internal const uint AWAVE_COIN_KEY = 1 << 16;

    internal const uint AWAVE_TRIGGER_KEY = 1 << 17;

}
