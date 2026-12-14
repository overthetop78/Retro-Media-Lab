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
    internal const uint NAOMI_START_KEY = 1 << 15;

    internal const uint NAOMI_SERVICE_KEY = 1 << 14;

    internal const uint NAOMI_UP_KEY = 1 << 13;

    internal const uint NAOMI_DOWN_KEY = 1 << 12;

    internal const uint NAOMI_LEFT_KEY = 1 << 11;

    internal const uint NAOMI_RIGHT_KEY = 1 << 10;

    internal const uint NAOMI_BTN0_KEY = 1 << 9;

    internal const uint NAOMI_BTN1_KEY = 1 << 8;

    internal const uint NAOMI_BTN2_KEY = 1 << 7;

    internal const uint NAOMI_BTN3_KEY = 1 << 6;

    internal const uint NAOMI_BTN4_KEY = 1 << 5;

    internal const uint NAOMI_BTN5_KEY = 1 << 4;

    internal const uint NAOMI_BTN6_KEY = 1 << 3;

    internal const uint NAOMI_BTN7_KEY = 1 << 2;

    internal const uint NAOMI_BTN8_KEY = 1 << 16;

    internal const uint NAOMI_TEST_KEY = 1 << 18;

    internal const uint NAOMI_COIN_KEY = 1 << 19;

    internal const uint NAOMI_RELOAD_KEY = 1 << 17;

}
