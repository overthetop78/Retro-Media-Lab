using RetroMediaLab.Chips.CPU.ARM.ARM250.Constants;
using RetroMediaLab.Chips.CPU.ARM.ARM250.Contracts;

namespace RetroMediaLab.Chips.CPU.ARM.ARM250.Services;

public sealed partial class Arm250
{
    public static Arm250HardwareDescription HardwareDescription { get; } = new(
        Arm250VidcConstants.DefaultWidth, Arm250VidcConstants.DefaultHeight,
        Arm250VidcConstants.PixelBytes, Arm250IocConstants.ControlPins);
}
