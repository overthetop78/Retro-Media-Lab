namespace RetroMediaLab.Chips.Audio.Ricoh.RF5C164;

public sealed partial class Rf5c164
{
    private const int ChannelCount = 8;
    private const int OutputChannelCount = 2;
    private const int ChannelMask = ChannelCount - 1;
    private const int ChannelSelectBit = 0x40;
    private const int ChipEnableBit = 0x80;
    private const uint EnvelopeRegister = 0;
    private const uint PanRegister = 1;
    private const uint FrequencyLowRegister = 2;
    private const uint FrequencyHighRegister = 3;
    private const uint LoopLowRegister = 4;
    private const uint LoopHighRegister = 5;
    private const uint StartRegister = 6;
    private const uint ControlRegister = 7;
    private const uint ChannelDisableRegister = 8;
    private const uint PositionRegistersStart = 0x10;
    private const uint PositionRegistersEnd = PositionRegistersStart + ChannelCount * 2;
    private const int PositionFractionBits = 11;
    private const int StartPositionShift = PositionFractionBits + 8;
    private const int WaveRamSize = 1 << 16;
    private const int WaveRamMask = WaveRamSize - 1;
    private const int WaveBankShift = 12;
    private const int WaveBankSize = 1 << WaveBankShift;
    private const int WaveBankMask = WaveBankSize - 1;
    private const int WaveBankCount = WaveRamSize / WaveBankSize;
    private const uint PcmClockDivider = 384;
    private const int FullVolume = 100;
    private const byte LoopMarker = byte.MaxValue;
    private const int SampleSignBit = 0x80;
    private const int SampleMagnitudeMask = SampleSignBit - 1;
    private const int PanBits = 4;
    private const int PanMask = (1 << PanBits) - 1;
    private const int OutputGainShift = 5;
    private const uint ContextSignature = 0x43504652; // RFPC
    private const uint ContextVersion = 1;
    private const int ContextVersionOffset = sizeof(uint);
    private const int ContextClockRatioOffset = ContextVersionOffset + sizeof(uint);
    private const int ContextCyclesOffset = ContextClockRatioOffset + sizeof(uint);
    private const int ContextHeaderSize = ContextCyclesOffset + sizeof(uint);
    private const int ChannelPositionOffset = 0;
    private const int ChannelStartPositionOffset = ChannelPositionOffset + sizeof(uint);
    private const int ChannelLoopStartOffset = ChannelStartPositionOffset + sizeof(uint);
    private const int ChannelFrequencyOffset = ChannelLoopStartOffset + sizeof(ushort);
    private const int ChannelEnvelopeOffset = ChannelFrequencyOffset + sizeof(ushort);
    private const int ChannelPanOffset = ChannelEnvelopeOffset + sizeof(byte);
    private const int ChannelContextSize = 16;
    private const int ContextBankOffset = ContextHeaderSize + ChannelContextSize * ChannelCount + OutputChannelCount * sizeof(short);
    private const int ContextEnabledOffset = ContextBankOffset + sizeof(byte);
    private const int ContextActiveChannelsOffset = ContextEnabledOffset + sizeof(byte);
    private const int ContextSelectedChannelOffset = ContextActiveChannelsOffset + sizeof(byte);
    private const int ContextRamOffset = ContextSelectedChannelOffset + sizeof(byte);
    public const int ContextSize = ContextRamOffset + WaveRamSize;
}
