using RetroMediaLab.Chips.Common.Registers;
using RetroMediaLab.Chips.Common.Memory;

namespace RetroMediaLab.Chips.Audio.Ricoh.RF5C164;

public sealed partial class Rf5c164
{
    private sealed class ChannelState
    {
        public uint Position;
        public uint StartPosition;
        public Register16 LoopStart;
        public Register16 FrequencyDelta;
        public byte Envelope;
        public byte Pan;
    }
    private sealed class PcmState
    {
        public readonly ChannelState[] Channels = new ChannelState[ChannelCount];
        public readonly short[] LastOutput = new short[OutputChannelCount];
        public int BankOffset;
        public ArrayPointer<byte> Bank { get => new(Ram, BankOffset); set => BankOffset = value - new ArrayPointer<byte>(Ram); }
        public byte Enabled;
        public byte ActiveChannels;
        public byte SelectedChannel;
        public readonly byte[] Ram = new byte[WaveRamSize];
        public uint RenderedCycles;
        public PcmState()
        {
            for (int i = 0; i < ChannelCount; i++) Channels[i] = new();
        }
    }
    private int _volume = FullVolume;
    private readonly PcmState _state = new();
}
