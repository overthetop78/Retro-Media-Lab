namespace RetroMediaLab.Chips.Audio.Yamaha.AICA.Modules.ARM.ARM7DI;

internal sealed unsafe partial class Arm7Di
{
    private static class CompilationConstants
    {
        internal const uint RegisterBits = sizeof(uint) * 8;
        internal const int StateWords = 64, StateBytes = StateWords * sizeof(uint);
        internal const int PointWord = 50, OpcodeWord = 51, FetchWord = 52;
        internal const int ModeWord = 54, VariantWord = 56;
        internal const int PointBits = sizeof(byte) * 8;
        internal const ulong PointMask = byte.MaxValue;
        internal const int InstructionBytes = sizeof(uint), PcOperandAdvance = 8;
        internal const uint InstructionAddressMask = ~((uint)InstructionBytes - 1);
        internal const uint BaseCycles = 6;
        internal const uint ControlTransferCycles = 3;
        internal const uint Negative = 0x80000000, Zero = 0x40000000, Carry = 0x20000000, Overflow = 0x10000000;
        internal const uint FlagsMask = Negative | Zero | Carry | Overflow;
        internal const string FrontendId = "a0f091db-c2cc-43d9-9b54-986d781f3fa5";
        internal const ulong FrontendRevision = 13, StateRevision = 1, HelperRevision = 8;
        internal const int ArenaBytes = 16 * 1024 * 1024;
        internal const ulong GuestMemorySpace = 1, DataMemorySpace = 2, DataReadSpace = 3;
        internal const uint DataAddressMask = 0x00FFFFFF, RamWindowBytes = 0x00800000;
        internal const int GuestAddressBits = 32, MemoryPageShift = 12;
        internal const ulong GuestAddressSpan = 1UL << GuestAddressBits;
        internal const int BlockInstructions = 16;
        internal const ulong InstructionBudget = 1;
    }
}
