using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Constants;

namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Services;

internal sealed partial class ManagedCore
{
    private static uint DreamcastTwinStickControls(EmulationControllerState state)
    {
        uint pressed = 0;
        if ((state.Buttons & DreamcastTwinStickConstants.SourceD) != 0) pressed |= DreamcastTwinStickConstants.ButtonD;
        if (state.LeftX < -DreamcastTwinStickConstants.DirectionThreshold) pressed |= DreamcastTwinStickConstants.LeftLeft;
        else if (state.LeftX > DreamcastTwinStickConstants.DirectionThreshold) pressed |= DreamcastTwinStickConstants.LeftRight;
        if (state.LeftY < -DreamcastTwinStickConstants.DirectionThreshold) pressed |= DreamcastTwinStickConstants.LeftUp;
        else if (state.LeftY > DreamcastTwinStickConstants.DirectionThreshold) pressed |= DreamcastTwinStickConstants.LeftDown;
        if (state.RightX < -DreamcastTwinStickConstants.DirectionThreshold) pressed |= DreamcastTwinStickConstants.RightLeft;
        else if (state.RightX > DreamcastTwinStickConstants.DirectionThreshold) pressed |= DreamcastTwinStickConstants.RightRight;
        if (state.RightY < -DreamcastTwinStickConstants.DirectionThreshold) pressed |= DreamcastTwinStickConstants.RightUp;
        else if (state.RightY > DreamcastTwinStickConstants.DirectionThreshold) pressed |= DreamcastTwinStickConstants.RightDown;
        return pressed;
    }
}
