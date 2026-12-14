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

    internal void GetInput(PlainJoystickState joystick)
    {
        MapleInputState state = MapleConfiguration.InputState[PlayerNumber()];
        if (MapleSettings.Platform.IsConsole)
        {
            joystick.Keys = state.Keys;
            for (int axis = 0; axis < (int)PlainJoystickAxis.Count; axis++)
                joystick.Joy[axis] = GetBtFromSgn(state.FullAxes[axis]);
            joystick.Trigger[(int)PlainJoystickTrigger.R] = (byte)(state.HalfAxes[(int)PlainJoystickTrigger.R] >> 8);
            joystick.Trigger[(int)PlainJoystickTrigger.L] = (byte)(state.HalfAxes[(int)PlainJoystickTrigger.L] >> 8);
            joystick.Trigger[(int)PlainJoystickTrigger.L2] = (byte)(state.HalfAxes[(int)PlainJoystickTrigger.L2] >> 8);
            joystick.Trigger[(int)PlainJoystickTrigger.R2] = (byte)(state.HalfAxes[(int)PlainJoystickTrigger.R2] >> 8);
        }
        else if ((MapleSettings.Platform.System == Sh4PlatformSystem.Atomiswave))
        {
#if LIBRETRO
            joystick.Keys = state.Keys;
#else
            uint[] mapping = MapleSettings.Input.LightGunGame ? AtomiswaveLightGunButtons : AtomiswaveButtons;
            joystick.Keys = uint.MaxValue;
            for (int i = 0; i < AtomiswaveButtons.Length; i++)
            {
                if ((state.Keys & (1u << i)) == 0)
                    joystick.Keys &= ~mapping[i];
            }
#endif
            if (MapleArcadeDevices.Devices?.Inputs is { } game)
            {
                for (int axis = 0; axis < (int)PlainJoystickAxis.Count; axis++)
                {
                    var definition = game.Axes[axis];
                    if (definition.Name is null)
                    {
                        joystick.Joy[axis] = 0x80;
                        continue;
                    }

                    if (definition.Type == MapleArcadeAxisType.Full)
                    {
                        joystick.Joy[axis] = definition.Axis switch
                        {
                            0 => GetBtFromSgn(state.FullAxes[(int)PlainJoystickAxis.X1]),
                            1 => GetBtFromSgn(state.FullAxes[(int)PlainJoystickAxis.Y1]),
                            2 => GetBtFromSgn(state.FullAxes[(int)PlainJoystickAxis.X2]),
                            3 => GetBtFromSgn(state.FullAxes[(int)PlainJoystickAxis.Y2]),
                            _ => 0x80
                        };
                    }
                    else
                    {
                        joystick.Joy[axis] = definition.Axis switch
                        {
                            4 => (byte)(state.HalfAxes[(int)PlainJoystickTrigger.R] >> 8),
                            5 => (byte)(state.HalfAxes[(int)PlainJoystickTrigger.L] >> 8),
                            6 => (byte)(state.HalfAxes[(int)PlainJoystickTrigger.R2] >> 8),
                            7 => (byte)(state.HalfAxes[(int)PlainJoystickTrigger.L2] >> 8),
                            _ => 0
                        };
                    }
                    if (definition.Inverted)
                        joystick.Joy[axis] = joystick.Joy[axis] == 0 ? (byte)0xff : (byte)(0x100 - joystick.Joy[axis]);
                }
            }
            else
            {
                joystick.Joy[(int)PlainJoystickAxis.X1] = GetBtFromSgn(state.FullAxes[(int)PlainJoystickAxis.X1]);
                joystick.Joy[(int)PlainJoystickAxis.Y1] = GetBtFromSgn(state.FullAxes[(int)PlainJoystickAxis.Y1]);
                joystick.Joy[(int)PlainJoystickAxis.X2] = (byte)(state.HalfAxes[(int)PlainJoystickTrigger.R] >> 8);
                joystick.Joy[(int)PlainJoystickAxis.Y2] = (byte)(state.HalfAxes[(int)PlainJoystickTrigger.L] >> 8);
            }
        }
    }

}
