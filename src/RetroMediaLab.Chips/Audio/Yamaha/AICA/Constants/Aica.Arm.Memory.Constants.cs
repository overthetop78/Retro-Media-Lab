namespace RetroMediaLab.Chips.Audio.Yamaha.AICA;

internal sealed partial class AicaArmMemory
{
    private const uint RegisterL = 0x2D00;
    private const uint RegisterM = 0x2D04;
    private const uint RegisterAddressMask = 0x7FFF;
    private const uint AddressMask = 0x00FFFFFF;
    private const uint RamWindowSize = 0x800000;
    private const uint WordByteOffsetMask = sizeof(uint) - 1;
    private const int ByteBits = sizeof(byte) * 8;
    private const int WordBits = sizeof(uint) * ByteBits;
}
