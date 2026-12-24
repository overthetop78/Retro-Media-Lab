namespace RetroMediaLab.Chips.Audio.Yamaha.AICA;

internal sealed partial class AicaInterface
{
    private const uint AramSizeMax = 8 * 1024 * 1024;
    internal const uint ArmClock = 45_158_400 / 2;
    private const uint RegisterAddressMask = 0x7FFF;
    private const uint ArmResetRegisterAddress = 0x2C00;
    private const uint VregRegisterAddress = 0x2C01;
    private const uint ArmResetMask = 1;
    private const int VregByteShift = sizeof(byte) * 8;
    private const string ArmResetRegisterLabel = "ARMRST";
    private const string VregRegisterLabel = "VREG";
}
