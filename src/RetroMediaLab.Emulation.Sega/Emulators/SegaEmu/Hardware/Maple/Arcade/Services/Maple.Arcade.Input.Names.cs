using System.Numerics;


namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Hardware.Maple;

internal static partial class MapleDevices
{


    internal static string? GetCurrentGameButtonName(MapleMachine machine, DreamcastKey key)
    {
        if (machine.Arcade.Devices?.Inputs is not { } game || key == DreamcastKey.None || key > DreamcastKey.LastBitmapButton)
            return null;
        int position = BitOperations.TrailingZeroCount((uint)key);
        if (position >= NaomiButtons.Length)
            return null;
        uint arcadeKey = machine.Settings.Platform.IsNaomi ? NaomiButtons[position]
            : (machine.Settings.Input.LightGunGame ? MapleConfigMap.AtomiswaveLightGunButtons : MapleConfigMap.AtomiswaveButtons)[position];
        for (int i = 0; game.Buttons[i].Source != 0; i++)
            if (game.Buttons[i].Source == arcadeKey)
                return game.Buttons[i].Name;
        return null;
    }


    internal static string? GetCurrentGameAxisName(MapleMachine machine, DreamcastKey axis)
    {
        if (machine.Arcade.Devices?.Inputs is not { } game || axis == DreamcastKey.None)
            return null;
        for (int i = 0; game.Axes[i].Name is not null; i++)
        {
            switch (game.Axes[i].Axis)
            {
                case 0:
                    if (axis is not (DreamcastKey.AxisLeft or DreamcastKey.AxisRight)) continue;
                    break;
                case 1:
                    if (axis is not (DreamcastKey.AxisUp or DreamcastKey.AxisDown)) continue;
                    break;
                case 2:
                    if (axis is not (DreamcastKey.Axis2Left or DreamcastKey.Axis2Right)) continue;
                    break;
                case 3:
                    if (axis is not (DreamcastKey.Axis2Up or DreamcastKey.Axis2Down)) continue;
                    break;
                case 4: if (axis != DreamcastKey.AxisRt) continue; break;
                case 5: if (axis != DreamcastKey.AxisLt) continue; break;
                case 6: if (axis != DreamcastKey.AxisRt2) continue; break;
                case 7: if (axis != DreamcastKey.AxisLt2) continue; break;
                default: continue;
            }
            return game.Axes[i].Name;
        }
        return null;
    }

}
