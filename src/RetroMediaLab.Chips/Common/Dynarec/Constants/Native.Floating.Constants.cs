namespace RetroMediaLab.Chips.Common.Dynarec;
internal static partial class Native
{
    internal static class FloatingConstants
    {
        internal const int FxSaveBytes = 512;
        internal const int FxSaveAlignment = 16;
        internal const int MxcsrMaskOffset = 28;
        internal const int FxSaveExtension = 0;
        internal const uint MxcsrFlags = 0x3f;
        internal const uint MxcsrExceptionMasks = 0x1f80;
        internal const uint MxcsrRounding = 3u << 13;
        internal const uint MxcsrFlushOutput = 1u << 15;
        internal const uint MxcsrDenormalsZero = 1u << 6;
        internal const uint MxcsrBaseline = MxcsrFlags | MxcsrExceptionMasks | MxcsrRounding | MxcsrFlushOutput;
        internal const ulong ArmRounding = 3UL << 22;
        internal const ulong ArmFlush = 1UL << 24;
        internal const ulong ArmDefaultNaN = 1UL << 25;
        internal const ulong ArmAlternativeHalf = 1UL << 26;
        internal const ulong ArmControl = ArmRounding | ArmFlush | ArmDefaultNaN | ArmAlternativeHalf;
        internal const ulong ArmExceptionFlags = 0x1f;
        internal const ulong ArmInputDenormal = 1UL << 7;
        internal const ulong ArmSaturation = 1UL << 27;
        internal const ulong ArmStatus = ArmExceptionFlags | ArmInputDenormal | ArmSaturation;
    }
}
