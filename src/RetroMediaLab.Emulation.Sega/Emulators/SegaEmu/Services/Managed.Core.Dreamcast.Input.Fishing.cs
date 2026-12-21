using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Hardware.Maple;
using RetroMediaLab.Emulation.Sega.Common.Machines.Common.Constants;

namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Services;

internal sealed partial class ManagedCore
{
    private void SetDreamcastFishingAcceleration(int port, EmulationControllerState state)
    {
        float z = state.Controls.GetValueOrDefault(SegaInputCommandIds.FishingZ);
        _dreamcast!.Maple.SetThirdHorizontalAxis(port, (short)(Math.Clamp(z, -1, 1) * short.MaxValue));
    }
}
