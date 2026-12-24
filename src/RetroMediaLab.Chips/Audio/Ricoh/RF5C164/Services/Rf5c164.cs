using RetroMediaLab.Chips.Audio.Common.Resampling;

namespace RetroMediaLab.Chips.Audio.Ricoh.RF5C164;

public sealed partial class Rf5c164
{
    private readonly uint _clockRatio;
    private readonly BandLimitedBuffer _output;
    public int Volume { get => _volume; set => _volume = value; }
    public Rf5c164(BandLimitedBuffer output, int clockMultiplier = 1)
    {
        ArgumentNullException.ThrowIfNull(output);
        ArgumentOutOfRangeException.ThrowIfLessThan(clockMultiplier, 1);
        _clockRatio = checked(PcmClockDivider * (uint)clockMultiplier);
        _output = output;
    }
    public void Initialize(double clock, int sampleRate) => _output.SetRates(clock / _clockRatio, sampleRate);
    public void Reset()
    {
        foreach (ChannelState channel in _state.Channels)
        {
            channel.Position = channel.StartPosition = 0;
            channel.LoopStart = channel.FrequencyDelta = default;
            channel.Envelope = 0;
            channel.Pan = byte.MaxValue;
        }
        _state.LastOutput.AsSpan().Clear();
        _state.Ram.AsSpan().Clear();
        _state.Enabled = _state.ActiveChannels = _state.SelectedChannel = 0;
        _state.BankOffset = 0;
        _state.RenderedCycles = 0;
        _output.Clear();
    }
}
