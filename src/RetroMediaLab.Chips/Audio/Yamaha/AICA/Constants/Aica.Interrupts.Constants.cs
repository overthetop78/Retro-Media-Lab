namespace RetroMediaLab.Chips.Audio.Yamaha.AICA;

internal sealed partial class Aica
{
    private const int InterruptSourceCount = 11;
    private const uint InterruptSourceMask = (1u << InterruptSourceCount) - 1;
    private const uint SoftwareInterruptRequestMask = 1u << 5;
    private const int LastInterruptLevelBit = 7;
    private const uint ControlRegisterSlotMask = sizeof(uint) - 1;
    private const int RegisterByteBits = sizeof(byte) * 8;
}
