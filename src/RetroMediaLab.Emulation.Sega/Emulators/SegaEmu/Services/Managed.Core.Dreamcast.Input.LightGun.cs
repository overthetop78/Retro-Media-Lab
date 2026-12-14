using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Hardware.Maple;
using RetroMediaLab.Chips.Controllers.Sega.Maple;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Constants;

namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Services;

internal sealed partial class ManagedCore
{
    private void SetDreamcastLightGunPosition(int port, EmulationControllerState state)
    {
        int x = state.LeftX;
        int y = state.LeftY;
        MapleMachine.SetAbsolutePointer(port,
            (x + DreamcastLightGunConstants.AxisMaximum) * (DreamcastLightGunConstants.Width - 1) / DreamcastLightGunConstants.AxisSpan,
            (y + DreamcastLightGunConstants.AxisMaximum) * (DreamcastLightGunConstants.Height - 1) / DreamcastLightGunConstants.AxisSpan);
    }
}
