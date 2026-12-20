namespace RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMaster.Compact.Constants;

internal static class CompactEepromConstants
{
    internal const byte ClockMask = 0x20;
    internal const byte DataMask = 0x10;
    internal const byte OpenInputs = unchecked((byte)~(ClockMask | DataMask));
}
