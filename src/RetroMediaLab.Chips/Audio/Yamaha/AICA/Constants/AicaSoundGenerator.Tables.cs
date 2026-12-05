namespace RetroMediaLab.Chips.Audio.Yamaha.AICA;

internal static unsafe partial class AicaSoundGenerator
{
    private static readonly int[] VolumeLut = new int[16];
    private static readonly uint[] SendLevel =
    [
        255, 14 << 3, 13 << 3, 12 << 3, 11 << 3, 10 << 3, 9 << 3, 8 << 3,
        7 << 3, 6 << 3, 5 << 3, 4 << 3, 3 << 3, 2 << 3, 1 << 3, 0 << 3
    ];
    private static readonly int[] TlLut = new int[256 + 768];

    private static readonly double[] AegAttackTime =
    [
        -1,-1,8100.0,6900.0,6000.0,4800.0,4000.0,3400.0,3000.0,2400.0,2000.0,1700.0,1500.0,
        1200.0,1000.0,860.0,760.0,600.0,500.0,430.0,380.0,300.0,250.0,220.0,190.0,150.0,130.0,110.0,95.0,
        76.0,63.0,55.0,47.0,38.0,31.0,27.0,24.0,19.0,15.0,13.0,12.0,9.4,7.9,6.8,6.0,4.7,3.8,3.4,3.0,2.4,
        2.0,1.8,1.6,1.3,1.1,0.93,0.85,0.65,0.53,0.44,0.40,0.35,0.0,0.0
    ];

    private static readonly double[] AegDsrTime =
    [
        -1,-1,118200.0,101300.0,88600.0,70900.0,59100.0,50700.0,44300.0,35500.0,29600.0,25300.0,22200.0,17700.0,
        14800.0,12700.0,11100.0,8900.0,7400.0,6300.0,5500.0,4400.0,3700.0,3200.0,2800.0,2200.0,1800.0,1600.0,1400.0,1100.0,
        920.0,790.0,690.0,550.0,460.0,390.0,340.0,270.0,230.0,200.0,170.0,140.0,110.0,98.0,85.0,68.0,57.0,49.0,43.0,34.0,
        28.0,25.0,22.0,18.0,14.0,12.0,11.0,8.5,7.1,6.1,5.4,4.3,3.6,3.1
    ];

    private static readonly float[] PlfosScale =
    [
        0f, 3.61f, 7.22f, 14.44f, 28.88f, 57.75f, 115.5f, 231f
    ];
    private static readonly int[,] PlfoScales = new int[8, 256];

    private const int EgStepBits = 16;
    private const int AegAttackShift = 16;

    private static readonly uint[] AegAttackSamples = new uint[64];
    private static readonly uint[] AegDsrSamples = new uint[64];
    private static readonly uint[] FegSamples = new uint[64];

    private static readonly string[] StreamNames =
    [
        "0: 16-bit PCM (two's complement format)",
        "1: 8-bit PCM (two's complement format)",
        "2: 4-bit ADPCM (Yamaha format)",
        "3: 4-bit ADPCM long stream"
    ];

    private static readonly int[] AdpcmQs =
    [
        0x0e6, 0x0e6, 0x0e6, 0x0e6, 0x133, 0x199, 0x200, 0x266,
    ];

    private static readonly int[] AdpcmScale =
    [
        1, 3, 5, 7, 9, 11, 13, 15,
    ];

    private static readonly int[] QTable =
    [
        2048,  1536,  1024,   512,
        0,  -256,  -512,  -768,
        -1024, -1280, -1536, -1792,
        -2048, -2176, -2304, -2432,
        -2560, -2688, -2816, -2944,
        -3072, -3136, -3200, -3264,
        -3328, -3392, -3456, -3520,
        -3584, -3648, -3712, -3776
    ];

    private const uint RandomFactor = 0x41c64e6d;
    private const uint RandomTerm = 0x3039;

    private static uint CalcEgSteps(float time)
    {
        const double allSteps = 1024 * (1 << EgStepBits) - 1;
        if (time < 0)
            return 0;
        if (time == 0)
            return (uint)allSteps;

        double samples = 44.1 * time;
        double steps = allSteps / samples;
        return (uint)Math.Round(steps, MidpointRounding.AwayFromZero);
    }

    private static uint CalcAttackEgSteps(float time)
    {
        if (time < 0)
            return 0;
        if (time == 0)
            return 1 << AegAttackShift;

        double samples = 44.1 * time;
        double factor = (1.0 / (1.0 - 1.0 / Math.Pow(0x280, 1.0 / samples))) * (1 << AegAttackShift);
        return (uint)Math.Round(factor, MidpointRounding.AwayFromZero);
    }
}
