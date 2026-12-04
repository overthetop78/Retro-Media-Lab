using RetroMediaLab.Chips.Audio.Common.Resampling;

namespace RetroMediaLab.Chips.Audio.Ricoh.RF5C164;

public sealed partial class Rf5c164
{
    private readonly uint ClockRatio;
    private readonly BandLimitedBuffer _output;
    private int pcm_volume = 100;
    public int Volume { get => pcm_volume; set => pcm_volume = value; }
    public Rf5c164(BandLimitedBuffer output, int clockMultiplier = 1)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(clockMultiplier, 1);
        ClockRatio = checked(384u * (uint)clockMultiplier);
        _output = output;
    }
    public void Initialize(double clock, int sampleRate) => _output.SetRates(clock / ClockRatio, sampleRate);
    public void Reset()
    {
        foreach (chan_t channel in pcm.chan)
        {
            channel.addr = channel.st = 0;
            channel.ls = channel.fd = default;
            channel.env = 0;
            channel.pan = 0xff;
        }
        pcm.sampleOutput.AsSpan().Clear();
        pcm.ram.AsSpan().Clear();
        pcm.enabled = pcm.status = pcm.index = 0;
        pcm.BankOffset = 0;
        pcm.cycles = 0;
        _output.Clear();
    }
    public void Update(uint samples) => pcm_update(samples);
    public void Write(uint address, byte data, uint cycles) => pcm_write(address, data, cycles);
    public byte Read(uint address, uint cycles) => pcm_read(address, cycles);
}
