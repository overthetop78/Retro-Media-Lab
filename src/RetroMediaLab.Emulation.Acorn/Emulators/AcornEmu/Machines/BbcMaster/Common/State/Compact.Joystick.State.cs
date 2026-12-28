using CompactJoystickContextConstants = RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMaster.Common.Constants.CompactJoystickContextConstants;
namespace RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMaster.Common.Services;

internal sealed partial class CompactJoystick
{
    private sealed class ContextState
    {
        public required int Version { get; init; }
        public required byte Port { get; init; }
    }
}
