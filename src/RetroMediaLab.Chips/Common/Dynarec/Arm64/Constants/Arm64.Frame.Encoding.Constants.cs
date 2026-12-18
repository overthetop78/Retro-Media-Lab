namespace RetroMediaLab.Chips.Common.Dynarec;

internal static partial class Arm64
{
    internal static class FrameEncoding
    {
        internal const uint StorePairGeneral = 0xa9000000;
        internal const uint LoadPairGeneral = 0xa9400000;
        internal const uint StorePairPre = 0xa9800000;
        internal const uint LoadPairPost = 0xa8c00000;
        internal const uint StorePairDouble = 0x6d000000;
        internal const uint LoadPairDouble = 0x6d400000;
        internal const uint ReadFpcr = 0xd53b4400;
        internal const uint WriteFpcr = 0xd51b4400;
        internal const uint ReadFpsr = 0xd53b4420;
        internal const uint WriteFpsr = 0xd51b4420;
        internal const int PairScale = sizeof(ulong);
        internal const int PairMin = -64;
        internal const int PairMax = 63;
        internal const uint PairMask = 0x7f;
        internal const int PairImmediateShift = 15;
        internal const int PairSecondShift = 10;
        internal const int BaseShift = 5;
        internal const int StackAlignment = 16;
        internal const int IntegerSaveBytes = 10 * sizeof(ulong);
        internal const int VectorSaveBytes = 8 * sizeof(ulong);
        internal const int SaveAreaBytes = IntegerSaveBytes + VectorSaveBytes;
        internal const int FramePointerBytes = 2 * sizeof(ulong);
        internal const int CanonicalFrameBytes = SaveAreaBytes + FramePointerBytes;
    }
}
