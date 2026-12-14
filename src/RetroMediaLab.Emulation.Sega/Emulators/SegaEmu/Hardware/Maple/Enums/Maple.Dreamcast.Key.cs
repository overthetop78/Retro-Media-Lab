using RetroMediaLab.Chips.Controllers.Sega.Maple;
using RetroMediaLab.Chips.CPU.Hitachi.SH4;
using RetroMediaLab.Chips.Video.NEC.PowerVr2;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Hardware.JVS;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Hardware.RFID;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast;
using System.IO;

namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Hardware.Maple;

internal enum DreamcastKey
{
    ButtonC = 1 << 0,
    ButtonB = 1 << 1,
    ButtonA = 1 << 2,
    ButtonStart = 1 << 3,
    DpadUp = 1 << 4,
    DpadDown = 1 << 5,
    DpadLeft = 1 << 6,
    DpadRight = 1 << 7,
    ButtonZ = 1 << 8,
    ButtonY = 1 << 9,
    ButtonX = 1 << 10,
    ButtonD = 1 << 11,
    Dpad2Up = 1 << 12,
    Dpad2Down = 1 << 13,
    Dpad2Left = 1 << 14,
    Dpad2Right = 1 << 15,
    ButtonReload = 1 << 16,
    ButtonInsertCard = 1 << 17,
    LastBitmapButton = ButtonInsertCard,

    None = 0,
    GroupMask = 0x0f000000,

    EmulatorButtons = 0x03000000,
    EmulatorMenu,
    EmulatorEscape,
    EmulatorPause,
    EmulatorFastForward,
    EmulatorLoadState,
    EmulatorSaveState,
    EmulatorNextSlot,
    EmulatorPreviousSlot,
    EmulatorLoadStateRam,
    EmulatorSaveStateRam,
    EmulatorBypassKeyboard,
    EmulatorScreenshot,
    EmulatorServiceMode,

    AxisTriggers = 0x01000000,
    AxisLt,
    AxisRt,
    AxisLt2,
    AxisRt2,
    AxisSticks = 0x02000000,
    AxisLeft,
    AxisRight,
    AxisUp,
    AxisDown,
    Axis2Left,
    Axis2Right,
    Axis2Up,
    Axis2Down,
    Axis3Left,
    Axis3Right,
    Axis3Up,
    Axis3Down,

    EmulatorAxisNone = 0
}
