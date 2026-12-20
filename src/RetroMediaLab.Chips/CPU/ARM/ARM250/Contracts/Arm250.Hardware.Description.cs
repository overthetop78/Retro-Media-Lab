namespace RetroMediaLab.Chips.CPU.ARM.ARM250.Contracts;

public readonly record struct Arm250HardwareDescription(
    int VideoWidth, int VideoHeight, int VideoPixelBytes, byte ControlInputMask);
