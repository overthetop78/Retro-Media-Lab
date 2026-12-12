using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Constants;

namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Services;

internal sealed partial class ManagedCore
{
    private static uint DreamcastMaracasButtons(uint buttons)
    {
        uint pressed = 0;
        if ((buttons & DreamcastMaracasConstants.SourceA) != 0) pressed |= DreamcastMaracasConstants.ButtonA;
        if ((buttons & DreamcastMaracasConstants.SourceB) != 0) pressed |= DreamcastMaracasConstants.ButtonB;
        if ((buttons & DreamcastMaracasConstants.SourceC) != 0) pressed |= DreamcastMaracasConstants.ButtonC;
        if ((buttons & DreamcastMaracasConstants.SourceD) != 0) pressed |= DreamcastMaracasConstants.ButtonD;
        if ((buttons & DreamcastMaracasConstants.SourceZ) != 0) pressed |= DreamcastMaracasConstants.ButtonZ;
        if ((buttons & DreamcastMaracasConstants.SourceStart) != 0) pressed |= DreamcastMaracasConstants.Start;
        return pressed;
    }
}
