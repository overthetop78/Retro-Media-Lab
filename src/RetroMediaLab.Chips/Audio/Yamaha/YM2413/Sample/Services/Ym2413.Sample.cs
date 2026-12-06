
namespace RetroMediaLab.Chips.Audio.Yamaha.YM2413;

public sealed partial class Ym2413
{
    public sealed partial class Sample
    {
        private readonly int[] _channelVolumes = [100, 100, 100, 100, 100, 100, 100, 100, 100];
        public Span<int> ChannelVolumes => _channelVolumes;

        private const double M_PI = Math.PI;
        private readonly State ym2413 = new();
        private static readonly int[] tl_tab = new int[11 * 2 * 256];
        private static readonly uint[] sin_tab = new uint[1024 * 2];
        private int _melodyOutput;
        private int _rhythmOutput;
        private uint LFO_AM;
        private int LFO_PM;
        private static double pow(double x, double y) => Math.Pow(x, y);
        private static double floor(double x) => Math.Floor(x);
        private static double sin(double x) => Math.Sin(x);
        private static double log(double x) => Math.Log(x);

        static Sample() => init_tables();
        public Sample() => OPLL_initalize();
        public void Reset() => YM2413ResetChip();
        public void Write(uint address, uint value) => YM2413Write(address, value);
        public void Update(Span<int> stereo, int samples)
        {
            if (samples < 0 || samples > stereo.Length / 2) throw new ArgumentOutOfRangeException(nameof(samples));
            YM2413Update(stereo, samples);
        }


    }
}
