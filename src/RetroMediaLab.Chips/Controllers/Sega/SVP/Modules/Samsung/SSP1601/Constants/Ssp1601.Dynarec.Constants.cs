namespace RetroMediaLab.Chips.Controllers.Sega.SVP.Modules.Samsung.SSP1601;

internal static class Ssp1601DynarecConstants
{
    internal const int ProgramBytes = 0x20000;
    internal const int CodePageShift = 12;
    internal const int CodePageBytes = 1 << CodePageShift;
    internal const int MaximumBlockInstructions = 32;
    internal const uint MaximumInstructionCycles = 2;
    internal const int DispatchAddressBits = 16;
    internal const int ArenaBytes = 16 * 1024 * 1024;

    internal const int RawPcOffset = Ssp1601.ContextSize;
    internal const int StateBytes = Ssp1601.ContextSize + sizeof(int);
    internal const int GeneralBase = 0x400;
    internal const int PointerBase = 0x440;
    internal const int StackBase = 0x448;
    internal const int StackWords = 6;
    internal const int RegisterBytes = sizeof(uint);
    internal const int HighShift = 16;
    internal const uint WordMask = 0xFFFF;
    internal const uint ByteMask = 0xFF;
    internal const uint LowFlags = 0x0FFF;
    internal const uint FlagL = 0x1000;
    internal const uint FlagZ = 0x2000;
    internal const uint FlagV = 0x4000;
    internal const uint FlagN = 0x8000;
    internal const ulong InternalRamSpace = 1;
    internal const ulong ProgramSpace = 2;
    internal const int InternalRamBytes = 0x400;
    internal const int ProgramAddressBits = 17;
    internal const int PageShift = 10;
    internal const string FrontendId = "d4947a2c-fde7-43cb-8501-c9eb78891107";
    internal const int Revision = 3;
    internal const string StateError = "Invalid SSP1601 dynarec state.";

    internal enum Helper
    {
        ProgramRead,
        ExternalRead,
        ExternalWrite,
        AccumulatorLowRead,
        StackRead,
        StackWrite,
        ShouldYield,
        ReadRam,
        WriteRam
    }
}
