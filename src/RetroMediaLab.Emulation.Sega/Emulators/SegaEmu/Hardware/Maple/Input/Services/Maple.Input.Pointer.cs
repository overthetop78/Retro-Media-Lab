namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Hardware.Maple;

internal sealed partial class MapleConfigMap
{

    internal void GetAbsCoordinates(out int x, out int y)
    {
        MapleInputState state = _device.Machine.Configuration.InputState[PlayerNumber()];
        x = state.AbsolutePosition.X;
        y = state.AbsolutePosition.Y;
    }


    internal void GetMouseInput(out byte buttons, out int x, out int y, out int wheel)
    {
        MapleInputState state = _device.Machine.Configuration.InputState[PlayerNumber()];
        buttons = state.MouseButtons;
        x = state.RelativePosition.X;
        y = state.RelativePosition.Y * (InvertMouseY ? -1 : 1);
        wheel = state.RelativePosition.Wheel;
        state.RelativePosition = default;
    }

}
