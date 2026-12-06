
namespace RetroMediaLab.Chips.Audio.Yamaha.YM2413;

public sealed partial class Ym2413
{
    public sealed partial class Cycle
    {
        private readonly int[] _channelVolumes = [100, 100, 100, 100, 100, 100, 100, 100, 100];
        public Span<int> ChannelVolumes => _channelVolumes;
        public const uint Ym2413 = (uint)Variant.Ym2413, Ds1001 = (uint)Variant.Ds1001, Ym2413B = (uint)Variant.Ym2413B;
        private readonly State _state = new();

        public Cycle() => Reset(Ym2413);
        public void Reset(uint type)
        {
            if (type > Ym2413B) throw new ArgumentOutOfRangeException(nameof(type));
            OPLL_Reset(_state, type);
        }
        public void Clock(Span<int> buffer)
        {
            if (buffer.Length < 2) throw new ArgumentException("Two outputs are required.", nameof(buffer));
            OPLL_Clock(_state, buffer);
        }
        public void Write(uint port, byte data) => OPLL_Write(_state, port, data);


    }
}
