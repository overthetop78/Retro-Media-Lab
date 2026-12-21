using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Hardware.Maple;
using RetroMediaLab.Chips.CPU.Hitachi.SH4;
using RetroMediaLab.Chips.Controllers.NEC.Holly;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Hardware.RFID;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast;
using static RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Hardware.Maple.MapleProtocol;
using static RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Hardware.Maple.MapleDevices;
using System.Diagnostics;
using System.IO;
using System.Numerics;
using System.Text;

namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Hardware.JVS;

internal sealed class JvsNamcoV226 : JvsIoBoard
{
    private sbyte _axisY;

    internal JvsNamcoV226(byte nodeId, MapleMieImpl parent, int firstPlayer = 0) : base(nodeId, parent, firstPlayer)
    {
        PlayerCount = 1;
        DigitalInCount = 16;
        CoinInputCount = 1;
        AnalogCount = 12;
        OutputCount = 6;
    }

    protected override string Id => "SEGA ENTERPRISES,LTD.;I/O BD JVS;837-13551 ;Ver1.00;98/10";

    protected override void ReadDigitalIn(ReadOnlySpan<uint> buttons, Span<uint> values)
    {
        base.ReadDigitalIn(buttons, values);
        values[0] = ((values[0] & NAOMI_BTN0_KEY) << 6)
            | ((values[1] & NAOMI_BTN0_KEY) << 2)
            | ((values[2] & NAOMI_BTN0_KEY) << 1)
            | ((values[3] & NAOMI_BTN0_KEY) >> 1)
            | ((values[0] & NAOMI_BTN3_KEY) << 3)
            | (values[0] & (NAOMI_TEST_KEY | NAOMI_SERVICE_KEY | NAOMI_UP_KEY | NAOMI_DOWN_KEY));
    }

    private ushort ReadJoystickX(int joystick)
    {
        var state = Parent.Machine.Configuration.InputState[joystick];
        sbyte axisX = (sbyte)(state.FullAxes[(int)PlainJoystickAxis.X1] >> 8);
        _axisY = (sbyte)(state.FullAxes[(int)PlainJoystickAxis.Y1] >> 8);
        LimitJoystickMagnitude(64, ref axisX, ref _axisY);
        return (ushort)(Math.Min(0xff, 0x80 - axisX) << 8);
    }

    private ushort ReadJoystickY(int joystick) => (ushort)(Math.Min(0xff, 0x80 - _axisY) << 8);

    protected override ushort ReadAnalogAxis(int player, int axis, bool inverted) => axis switch
    {
        0 => ReadJoystickX(0), 1 => ReadJoystickY(0),
        2 => ReadJoystickX(1), 3 => ReadJoystickY(1),
        4 => ReadJoystickX(2), 5 => ReadJoystickY(2),
        6 => ReadJoystickX(3), 7 => ReadJoystickY(3),
        8 => Parent.Machine.Configuration.InputState[0].HalfAxes[(int)PlainJoystickTrigger.R],
        9 => Parent.Machine.Configuration.InputState[1].HalfAxes[(int)PlainJoystickTrigger.R],
        10 => Parent.Machine.Configuration.InputState[2].HalfAxes[(int)PlainJoystickTrigger.R],
        11 => Parent.Machine.Configuration.InputState[3].HalfAxes[(int)PlainJoystickTrigger.R],
        _ => 0x8000
    };
}
