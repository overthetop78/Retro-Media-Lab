namespace RetroMediaLab.Chips.Controllers.NEC.Holly;

public readonly record struct HollyGraphicsHardware(
    uint VideoRamSize,
    uint VideoRamMask,
    bool Arcade,
    bool GeometryEnabled);
