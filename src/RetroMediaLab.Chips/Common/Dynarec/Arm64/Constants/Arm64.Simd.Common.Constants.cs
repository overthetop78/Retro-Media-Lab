namespace RetroMediaLab.Chips.Common.Dynarec;

internal static partial class Arm64
{
    internal static class SimdCommonEncoding
    {
        internal const int VectorBytes = 16;
        internal const uint AddDouble = 0x1e602800;
        internal const uint SubtractDouble = 0x1e603800;
        internal const uint MultiplyDouble = 0x1e600800;
        internal const uint DivideDouble = 0x1e601800;
        internal const uint SqrtDouble = 0x1e61c000;
        internal const uint And = 0x4e201c00;
        internal const uint Or = 0x4ea01c00;
        internal const uint Xor = 0x6e201c00;
        internal const uint GeneralToSingle = 0x1e270000;
        internal const uint SingleToGeneral = 0x1e260000;
        internal const uint GeneralToDouble = 0x9e670000;
        internal const uint DoubleToGeneral = 0x9e660000;
        internal const uint StoreSingle = 0xbd000000;
        internal const uint StoreDouble = 0xfd000000;
        internal const uint StoreVector = 0x3d800000;
        internal const uint StoreSingleUnscaled = 0xbc000000;
        internal const uint StoreDoubleUnscaled = 0xfc000000;
        internal const uint StoreVectorUnscaled = 0x3c800000;
        internal const uint LoadBit = 0x00400000;
        internal const int UnsignedMaximum = 4095;
        internal const int SignedMinimum = -256;
        internal const int SignedMaximum = 255;
        internal const uint SignedMask = 0x1ff;
        internal const int UnsignedShift = 10;
        internal const int SignedShift = 12;
        internal const int BaseShift = 5;
    }
}
