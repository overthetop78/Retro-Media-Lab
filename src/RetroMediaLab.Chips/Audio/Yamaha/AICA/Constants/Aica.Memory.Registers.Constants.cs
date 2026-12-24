namespace RetroMediaLab.Chips.Audio.Yamaha.AICA;

internal sealed partial class AicaMemory
{
    private const uint RegisterAddressMask = RegisterSize - 1;
    private const int ChannelRegisterShift = 7;
    private const uint ChannelRegisterMask = (1u << ChannelRegisterShift) - 1;
    private const uint CommonRegisterEnd = 0x2818;
    private const uint RingControlAddress = 0x2804;
    private const uint MidiOutputAddress = 0x280C;
    private const uint DspStateRegisterAddress = 0x4000;
    private const uint DspMemoryRegisterAddress = 0x4400;
    private const uint DspMixRegisterAddress = 0x4500;
    private const uint DspStateRegisterEnd = 0x4580;
    private const uint DspReservedHalfwordMask = sizeof(ushort);
    private const uint DspUpperHalfwordMask = sizeof(uint);
    private const int DspStateRegisterStride = sizeof(ulong);
    private const int RegisterByteBits = sizeof(byte) * 8;
    private const int RegisterHalfwordBits = sizeof(ushort) * 8;
    private const int SignedBytePromotionShift = 24;
    private const int DspMixLowBits = 4;
    private const int DspMixLowMask = (1 << DspMixLowBits) - 1;
    private const int DspMixUpperByteShift = 12;
    private const int DspMixLowerByteMask = 0x00000FFF;
    private const int DspMixUpperByteMask = unchecked((int)0xFFFFF00F);
    private const int DspTemporaryUpperByteMask = unchecked((int)0xFFFF00FF);
    private const string DspReadLabel = "DSP R";
    private const string DspWriteLabel = "DSP W";
    private const string DspTemporaryMemoryLabel = "TEMP/MEMS";
    private const string DspMixLabel = "MIXS";
}
