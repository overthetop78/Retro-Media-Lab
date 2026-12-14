using RetroMediaLab.Chips.Controllers.Sega.Maple;
using RetroMediaLab.Chips.CPU.Hitachi.SH4;
using RetroMediaLab.Chips.Video.NEC.PowerVr2;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Hardware.JVS;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Hardware.RFID;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast;
using System.IO;

namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Hardware.Maple;

internal enum AtomiswaveKey : uint
{
    Start = MapleDevices.AWAVE_START_KEY,
    Button0 = MapleDevices.AWAVE_BTN0_KEY,
    Button1 = MapleDevices.AWAVE_BTN1_KEY,
    Button2 = MapleDevices.AWAVE_BTN2_KEY,
    Button3 = MapleDevices.AWAVE_BTN3_KEY,
    Button4 = MapleDevices.AWAVE_BTN4_KEY,
    Up = MapleDevices.AWAVE_UP_KEY,
    Down = MapleDevices.AWAVE_DOWN_KEY,
    Left = MapleDevices.AWAVE_LEFT_KEY,
    Right = MapleDevices.AWAVE_RIGHT_KEY,
    Service = MapleDevices.AWAVE_SERVICE_KEY,
    Test = MapleDevices.AWAVE_TEST_KEY,
    Coin = MapleDevices.AWAVE_COIN_KEY,
    Trigger = MapleDevices.AWAVE_TRIGGER_KEY
}
