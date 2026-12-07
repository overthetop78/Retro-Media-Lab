namespace RetroMediaLab.Chips.CPU.Hitachi.SH7095.Services;

public sealed partial class Sh7095
{
    [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)]
    private byte ReadCompareRegister(int offset) => (byte)(((_io[0x17] & 0x10) != 0 ? _ocrb : _ocra) >> ((1 - (offset & 1)) * 8));

    [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)]
    private void WriteCompareRegister(int offset, byte value)
    {
        int shift = (1 - (offset & 1)) * 8;
        if ((_io[0x17] & 0x10) != 0) _ocrb = (ushort)((_ocrb & ~(255 << shift)) | value << shift);
        else _ocra = (ushort)((_ocra & ~(255 << shift)) | value << shift);
    }
}
