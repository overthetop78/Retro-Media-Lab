using System;

namespace RetroMediaLab.Chips.Common.Dynarec;

internal static partial class Dynarec
{
    internal static class UnwindEncoding
    {
        internal const byte WindowsVersion = 1;
        internal const int PushNonvolatile = 0;
        internal const int AllocateLarge = 1;
        internal const int AllocateSmall = 2;
        internal const int SaveVector128 = 8;
        internal const int SaveVector128Far = 9;
        internal const int OperationShift = 8;
        internal const int InformationShift = 12;
        internal const int RegisterCount = 16;
        internal const int SmallAllocationMaximum = 128;
        internal const int GeneralScale = sizeof(ulong);
        internal const int VectorScale = 16;
        internal const int RecordAlignment = sizeof(uint);
        internal const uint SingleFunction = 1;
        internal const byte CieVersion = 1;
        internal static ReadOnlySpan<byte> CieAugmentation => [(byte)'z', (byte)'R', 0];
        internal const byte AbsolutePointer = 0;
        internal const byte DefineCfa = 0x0C;
        internal const byte SavedRegister = 0x05;
        internal const byte RestoreRegister = 0x06;
        internal const byte SameValue = 0x08;
        internal const byte AdvanceBase = 0x40;
        internal const byte Advance1 = 0x02;
        internal const byte Advance2 = 0x03;
        internal const byte Advance4 = 0x04;
        internal const int CompactAdvanceLimit = 64;
        internal const int LebShift = 7;
        internal const byte LebMask = 0x7F;
        internal const byte LebSign = 0x40;
        internal const byte LebContinuation = 0x80;
        internal const int X86Return = 8;
        internal const int X64Return = 16;
        internal const int X86VectorBase = 21;
        internal const int X64VectorBase = 17;
        internal const int ArmVectorBase = 64;
        internal static ReadOnlySpan<int> X64DwarfRegisters => [0, 2, 1, 3, 7, 6, 4, 5, 8, 9, 10, 11, 12, 13, 14, 15];
    }
    internal static class ArmUnwindEncoding
    {
        internal const int MaximumFunctionWords = 0x3FFFF;
        internal const int EpilogCountShift = 22, CodeWordsShift = 27;
        internal const int MaximumInlineCodeWords = 31, MaximumExtendedCodeWords = 255;
        internal const int ExtendedCodeWordsShift = 16;
        internal const int MaximumEpilogIndex = 0x3FF;
        internal const int FirstInteger = 19, LastIntegerPair = 27, FirstVector = 8, LastVectorPair = 14;
        internal const int RegisterHighShift = 2, RegisterLowShift = 6, RegisterLowMask = 3;
        internal const int MaximumPairOffset = 63, MediumUnits = 0x800, LargeUnits = 0x1000000;
        internal const int SmallUnits = 0x20, UnitBytes = 16, HighByteShift = 8, HighWordShift = 16;
        internal const int MediumHighMask = 7;
        internal const byte AllocateMedium = 0xC0, AllocateLarge = 0xE0;
        internal const byte SaveFpLrPre = 0x80, SaveIntegerPairPre = 0xCC, SaveVectorPair = 0xD8;
        internal const byte SetFrame = 0xE1, Nop = 0xE3, End = 0xE4, EndChain = 0xE5;
        internal const int PdataBytes = sizeof(uint) * 2;
    }

}
