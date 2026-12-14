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

internal sealed partial class MapleConfigMap
{

    internal void GetAbsCoordinates(out int x, out int y)
    {
        MapleInputState state = MapleConfiguration.InputState[PlayerNumber()];
        x = state.AbsolutePosition.X;
        y = state.AbsolutePosition.Y;
    }


    internal void GetMouseInput(out byte buttons, out int x, out int y, out int wheel)
    {
        MapleInputState state = MapleConfiguration.InputState[PlayerNumber()];
        buttons = state.MouseButtons;
        x = state.RelativePosition.X;
        y = state.RelativePosition.Y * (InvertMouseY ? -1 : 1);
        wheel = state.RelativePosition.Wheel;
        state.RelativePosition = default;
    }

}
