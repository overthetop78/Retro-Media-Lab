namespace RetroMediaLab.Chips.Audio.Yamaha.YM2612;

public sealed partial class Ym2612
{
    private readonly int[] _channelVolumes =
        [ChannelVolumeUnit, ChannelVolumeUnit, ChannelVolumeUnit, ChannelVolumeUnit, ChannelVolumeUnit, ChannelVolumeUnit];
    private readonly int[] _signals = new int[SignalCount];
    private readonly State _state;
    private uint[] op_mask = DiscreteOutputMasks;
    private int chip_type;

    private ref int Modulator2Input => ref _signals[Modulator2SignalIndex];
    private ref int Carrier1Input => ref _signals[Carrier1SignalIndex];
    private ref int Carrier2Input => ref _signals[Carrier2SignalIndex];
    private ref int MemoryInput => ref _signals[MemorySignalIndex];
    private Span<int> ChannelOutputs => _signals.AsSpan(ModulationSignalCount, ChannelCount);

    private sealed class State
    {
        public readonly ChannelState[] CH = new ChannelState[ChannelCount];
        public byte dacen;
        public int dacout;
        public readonly OpnState OPN = new();

        public State()
        {
            for (int i = 0; i < ChannelCount; i++) CH[i] = new ChannelState();
        }
    }
}
