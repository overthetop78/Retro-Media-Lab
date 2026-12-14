using RetroMediaLab.Chips.Controllers.Sega.Maple;
using RetroMediaLab.Chips.CPU.Hitachi.SH4;
using RetroMediaLab.Chips.Video.NEC.PowerVr2;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Hardware.Maple;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Hardware.RFID;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast;
using static RetroMediaLab.Chips.Controllers.Sega.Maple.MapleProtocol;
using static RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Hardware.Maple.MapleDevices;
using System.Diagnostics;
using System.IO;
using System.Numerics;
using System.Text;

namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Hardware.JVS;

internal sealed class JvsNamcoV226Pcb : JvsIoBoard
{
    private sbyte _axisY;

    internal JvsNamcoV226Pcb(byte nodeId, MapleMieImpl parent, int firstPlayer = 0) : base(nodeId, parent, firstPlayer)
    {
        PlayerCount = 2;
        DigitalInCount = 16;
        CoinInputCount = 1;
        AnalogCount = 12;
        OutputCount = 6;
    }

    protected override string Id => "SEGA ENTERPRISES,LTD.;I/O BD JVS;837-13551 ;Ver1.00;98/10";

    protected override void ReadDigitalIn(ReadOnlySpan<uint> buttons, Span<uint> values)
    {
        base.ReadDigitalIn(buttons, values);
        for (int player = FirstPlayer; player < FirstPlayer + PlayerCount && player < 4; player++)
        {
            uint trigger = (uint)(MapleConfiguration.InputState[player].HalfAxes[(int)PlainJoystickTrigger.R] >> 10);
            int index = player - FirstPlayer;
            values[index] = ((trigger & 0x20) << 3) | ((trigger & 0x10) << 5) | ((trigger & 8) << 7)
                | ((trigger & 4) << 9) | ((trigger & 2) << 11) | ((trigger & 1) << 13)
                | (values[index] & (NAOMI_SERVICE_KEY | NAOMI_TEST_KEY | NAOMI_START_KEY))
                | ((values[index] & NAOMI_BTN0_KEY) >> 4);
        }
    }

    private ushort ReadJoystickX(int joystick)
    {
        var state = MapleConfiguration.InputState[joystick];
        sbyte axisX = (sbyte)(state.FullAxes[(int)PlainJoystickAxis.X1] >> 8);
        _axisY = (sbyte)(state.FullAxes[(int)PlainJoystickAxis.Y1] >> 8);
        LimitJoystickMagnitude(48, ref axisX, ref _axisY);
        return (ushort)((axisX + 128) << 8);
    }

    private ushort ReadJoystickY(int joystick) => (ushort)(Math.Min(0xff, 0x80 - _axisY) << 8);

    protected override ushort ReadAnalogAxis(int player, int axis, bool inverted) => axis switch
    {
        0 => ReadJoystickX(player), 1 => ReadJoystickY(player),
        4 => ReadJoystickX(player + 1), 5 => ReadJoystickY(player + 1),
        8 when player == 0 => ReadJoystickX(player + 2), 9 when player == 0 => ReadJoystickY(player + 2),
        _ => 0x8000
    };
}
