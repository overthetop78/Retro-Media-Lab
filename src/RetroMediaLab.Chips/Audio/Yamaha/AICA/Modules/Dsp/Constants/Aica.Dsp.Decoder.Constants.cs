namespace RetroMediaLab.Chips.Audio.Yamaha.AICA.Modules.Dsp;

internal sealed partial class AicaDsp
{
    private const int TemporaryReadShift = 9;
    private const uint TemporaryWriteMask = 0x100;
    private const int TemporaryWriteShift = 1;
    private const uint InputSelectXMask = 0x8000;
    private const int InputSelectYShift = 13;
    private const int InputReadShift = 7;
    private const uint InputReadMask = 0x3F;
    private const uint InputWriteMask = 0x40;
    private const int InputWriteShift = 1;
    private const uint OperationTableMask = 0x8000;
    private const uint MemoryWriteMask = 0x4000;
    private const uint MemoryReadMask = 0x2000;
    private const uint EffectWriteMask = 0x1000;
    private const int EffectAddressShift = 8;
    private const uint EffectAddressMask = 0xF;
    private const uint LoadAddressMask = 0x80;
    private const uint LoadFractionMask = 0x40;
    private const int ShiftSelectionShift = 4;
    private const uint LoadYMask = 8;
    private const uint NegateBMask = 4;
    private const uint ZeroBMask = 2;
    private const uint SelectBMask = 1;
    private const uint MemoryNoFloatMask = 0x8000;
    private const int MemoryAddressShift = 9;
    private const uint MemoryAddressMask = 0x3F;
    private const uint MemoryAddAddressMask = 0x100;
    private const uint MemoryNextAddressMask = 0x80;
    private const uint SelectionMask = 3;
}
