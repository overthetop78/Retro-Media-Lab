
namespace RetroMediaLab.Chips.Audio.Yamaha.YM2612;

public sealed partial class Ym2612
{

    private readonly int[] _channelVolumes = [100, 100, 100, 100, 100, 100];
    public Span<int> ChannelVolumes => _channelVolumes;
    public const int Discrete = (int)Variant.Discrete, Integrated = (int)Variant.Integrated, Enhanced = (int)Variant.Enhanced;
    private const int YM2612_DISCRETE = Discrete, YM2612_INTEGRATED = Integrated, YM2612_ENHANCED = Enhanced;
    private const double M_PI = Math.PI;
    private readonly int[] _signals = new int[10];
    private readonly State ym2612;
    private static readonly int[] tl_tab = new int[13 * 2 * 256];
    private static readonly uint[] sin_tab = new uint[1024];
    private static readonly int[] lfo_pm_table = new int[128 * 8 * 32];
    private uint[] op_mask = DiscreteOutputMasks;
    private int chip_type;
    private ref int m2 => ref _signals[0];
    private ref int c1 => ref _signals[1];
    private ref int c2 => ref _signals[2];
    private ref int mem => ref _signals[3];
    private Span<int> out_fm => _signals.AsSpan(4, 6);
    private static double pow(double x, double y) => Math.Pow(x, y);
    private static double floor(double x) => Math.Floor(x);
    private static double sin(double x) => Math.Sin(x);
    private static double log(double x) => Math.Log(x);


    static Ym2612() => init_tables();

    public Ym2612()
    {
        ym2612 = new State();
        Configure(Discrete);
        Reset();
    }
    public void Configure(int type)
    {
        if ((uint)type > Enhanced) throw new ArgumentOutOfRangeException(nameof(type));
        YM2612Config(type);
    }
    public void Reset() => YM2612ResetChip();
    public void Write(uint address, uint value) => YM2612Write(address, value);
    public uint Read() => YM2612Read();
    public void Update(Span<int> stereo, int samples)
    {
        if (samples < 0 || samples > stereo.Length / 2) throw new ArgumentOutOfRangeException(nameof(samples));
        YM2612Update(stereo, samples);
    }
}
