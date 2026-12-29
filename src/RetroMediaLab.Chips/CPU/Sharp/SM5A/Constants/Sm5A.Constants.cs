namespace RetroMediaLab.Chips.CPU.Sharp.SM5A.Constants;

internal static class Sm5AConstants
{
    internal const int ProgramSize = 0x740, ProgramMask = 0x7ff, RamWords = 65;
    internal const int OscillatorHz = 32768, InstructionTicks = 2, DividerMask = 0x7fff;
    internal const int LcdPeriodTicks = 32, OutputGroups = 9;
    internal const ushort ResetVector = 0x3c0;
}
