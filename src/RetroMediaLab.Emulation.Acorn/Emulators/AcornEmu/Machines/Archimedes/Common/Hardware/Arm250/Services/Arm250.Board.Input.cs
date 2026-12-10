using RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.Archimedes.Common.Hardware.Arm250.Enums;

namespace RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.Archimedes.Common.Hardware.Arm250.Services;

internal sealed partial class Arm250Board
{
    internal void SetInput(IReadOnlyList<EmulationControllerState> controllers)
    {
        if (_model != Arm250BoardModel.A3010) return;
        Joystick1 = ReadJoystick(controllers.Count > 0 ? controllers[0] : EmulationControllerState.Empty);
        Joystick2 = ReadJoystick(controllers.Count > 1 ? controllers[1] : EmulationControllerState.Empty);
    }

    private static byte ReadJoystick(EmulationControllerState controller)
    {
        // A3010 five active-low inputs; bit mapping follows MAME aa3010 input ports.
        // The unused upper bits retain the existing board value pending hardware confirmation.
        const int threshold = short.MaxValue / 2;
        byte value = 0xff;
        if (controller.LeftY < -threshold) value &= 0xfe;
        if (controller.LeftY > threshold) value &= 0xfd;
        if (controller.LeftX < -threshold) value &= 0xfb;
        if (controller.LeftX > threshold) value &= 0xf7;
        int fire = EmulationSdk.InputProcessing.ControllerButtonIndex(EmulationControllerCommandIds.A);
        if ((controller.Buttons & (1u << fire)) != 0) value &= 0xef;
        return value;
    }
}
