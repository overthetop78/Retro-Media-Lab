
namespace RetroMediaLab.Chips.Audio.Yamaha.YM3438;

public sealed partial class Ym3438
{
    private readonly int[] _channelVolumes = [100, 100, 100, 100, 100, 100];
    private static readonly int[] OutputChannelOrder = [1, 5, 3, 0, 4, 2];
    public Span<int> ChannelVolumes => _channelVolumes;
    public const uint Ym2612Mode = 1, ReadMode = 2;
    private uint chip_type = ReadMode;
    private readonly State _state = new();

    public Ym3438()
    {
        Reset();
    }

    public void Reset() => OPN2_Reset(_state);
    public void Configure(uint type)
    {
        if ((type & ~(Ym2612Mode | ReadMode)) != 0)
            throw new ArgumentOutOfRangeException(nameof(type));
        OPN2_SetChipType(type);
    }
    public void Clock(Span<short> stereo)
    {
        if (stereo.Length < 2)
            throw new ArgumentException("Two output channels are required.", nameof(stereo));
        int channel = OutputChannelOrder[(int)_state.cycles / 4];
        OPN2_Clock(_state, stereo);
        int volume = _channelVolumes[channel];
        if (volume != 100)
        {
            stereo[0] = (short)(stereo[0] * volume / 100);
            stereo[1] = (short)(stereo[1] * volume / 100);
        }
    }
    public void Write(uint port, byte data) => OPN2_Write(_state, port, data);
    public byte Read(uint port) => OPN2_Read(_state, port);
    public void SetTestPin(uint value) => OPN2_SetTestPin(_state, value);
    public uint ReadTestPin() => OPN2_ReadTestPin(_state);

}
