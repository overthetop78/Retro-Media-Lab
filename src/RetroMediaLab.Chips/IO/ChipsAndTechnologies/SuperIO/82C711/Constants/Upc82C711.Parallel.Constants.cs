namespace RetroMediaLab.Chips.IO.ChipsAndTechnologies.SuperIO.Chip82C711.Constants;

internal static class Upc82C711ParallelConstants
{
    internal const int DataRegister = 0;
    internal const int StatusRegister = 1;
    internal const int ControlRegister = 2;
    internal const byte InputDirection = 0x20;
    internal const byte ControlMask = 0x3f;
    internal const byte OpenBus = 0xff;
}
