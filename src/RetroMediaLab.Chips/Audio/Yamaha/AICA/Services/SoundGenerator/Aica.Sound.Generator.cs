namespace RetroMediaLab.Chips.Audio.Yamaha.AICA;

internal sealed unsafe partial class AicaSoundGenerator
{
    private readonly Aica _aica;
    private ulong _activeChannels;
    internal Action<short, short>? SampleOutput;

    private static int FPs(int a, int bits) => a >> bits;

    private static int FPMul(int a, int b, int bits) => (a * b) >> bits;

    private static uint FPMul(uint a, uint b, int bits) => (a * b) >> bits;

    private static long FPMul(long a, long b, int bits) => (a * b) >> bits;

    private T ReadAicaRam<T>(uint address) where T : unmanaged =>
        *(T*)(_aica.Port.Ram + (address & _aica.Port.RamMask & ~((uint)sizeof(T) - 1)));

    private readonly Channel[] Channels = new Channel[64];

    static AicaSoundGenerator()
    {
        Channel.StreamStepLut[(int)PcmType.Pcm16, 0, 0] = static channel => channel.StreamStep(PcmType.Pcm16, false, false);
        Channel.StreamStepLut[(int)PcmType.Pcm8, 0, 0] = static channel => channel.StreamStep(PcmType.Pcm8, false, false);
        Channel.StreamStepLut[(int)PcmType.Adpcm, 0, 0] = static channel => channel.StreamStep(PcmType.Adpcm, false, false);
        Channel.StreamStepLut[(int)PcmType.AdpcmStream, 0, 0] = static channel => channel.StreamStep(PcmType.AdpcmStream, false, false);
        Channel.StreamStepLut[(int)PcmType.Noise, 0, 0] = static channel => channel.StreamStep(PcmType.Noise, false, false);
        Channel.StreamStepLut[(int)PcmType.Pcm16, 0, 1] = static channel => channel.StreamStep(PcmType.Pcm16, false, true);
        Channel.StreamStepLut[(int)PcmType.Pcm8, 0, 1] = static channel => channel.StreamStep(PcmType.Pcm8, false, true);
        Channel.StreamStepLut[(int)PcmType.Adpcm, 0, 1] = static channel => channel.StreamStep(PcmType.Adpcm, false, true);
        Channel.StreamStepLut[(int)PcmType.AdpcmStream, 0, 1] = static channel => channel.StreamStep(PcmType.AdpcmStream, false, true);
        Channel.StreamStepLut[(int)PcmType.Noise, 0, 1] = static channel => channel.StreamStep(PcmType.Noise, false, true);
        Channel.StreamStepLut[(int)PcmType.Pcm16, 1, 0] = static channel => channel.StreamStep(PcmType.Pcm16, true, false);
        Channel.StreamStepLut[(int)PcmType.Pcm8, 1, 0] = static channel => channel.StreamStep(PcmType.Pcm8, true, false);
        Channel.StreamStepLut[(int)PcmType.Adpcm, 1, 0] = static channel => channel.StreamStep(PcmType.Adpcm, true, false);
        Channel.StreamStepLut[(int)PcmType.AdpcmStream, 1, 0] = static channel => channel.StreamStep(PcmType.AdpcmStream, true, false);
        Channel.StreamStepLut[(int)PcmType.Noise, 1, 0] = static channel => channel.StreamStep(PcmType.Noise, true, false);
        Channel.StreamStepLut[(int)PcmType.Pcm16, 1, 1] = static channel => channel.StreamStep(PcmType.Pcm16, true, true);
        Channel.StreamStepLut[(int)PcmType.Pcm8, 1, 1] = static channel => channel.StreamStep(PcmType.Pcm8, true, true);
        Channel.StreamStepLut[(int)PcmType.Adpcm, 1, 1] = static channel => channel.StreamStep(PcmType.Adpcm, true, true);
        Channel.StreamStepLut[(int)PcmType.AdpcmStream, 1, 1] = static channel => channel.StreamStep(PcmType.AdpcmStream, true, true);
        Channel.StreamStepLut[(int)PcmType.Noise, 1, 1] = static channel => channel.StreamStep(PcmType.Noise, true, true);
        Channel.StreamInitialStepLut[(int)PcmType.Pcm16] = static channel => channel.StepDecodeSampleInitial(PcmType.Pcm16);
        Channel.StreamInitialStepLut[(int)PcmType.Pcm8] = static channel => channel.StepDecodeSampleInitial(PcmType.Pcm8);
        Channel.StreamInitialStepLut[(int)PcmType.Adpcm] = static channel => channel.StepDecodeSampleInitial(PcmType.Adpcm);
        Channel.StreamInitialStepLut[(int)PcmType.AdpcmStream] = static channel => channel.StepDecodeSampleInitial(PcmType.AdpcmStream);
        Channel.StreamInitialStepLut[(int)PcmType.Noise] = static channel => channel.StepDecodeSampleInitial(PcmType.Noise);
        Channel.AegStepLut[(int)EgState.Attack] = static channel => channel.AegStep(EgState.Attack);
        Channel.AegStepLut[(int)EgState.Decay1] = static channel => channel.AegStep(EgState.Decay1);
        Channel.AegStepLut[(int)EgState.Decay2] = static channel => channel.AegStep(EgState.Decay2);
        Channel.AegStepLut[(int)EgState.Release] = static channel => channel.AegStep(EgState.Release);
        Channel.FegStepLut[(int)EgState.Attack] = static channel => channel.FegStep(EgState.Attack);
        Channel.FegStepLut[(int)EgState.Decay1] = static channel => channel.FegStep(EgState.Decay1);
        Channel.FegStepLut[(int)EgState.Decay2] = static channel => channel.FegStep(EgState.Decay2);
        Channel.FegStepLut[(int)EgState.Release] = static channel => channel.FegStep(EgState.Release);
        Lfo.AlfoWaveCalc[(int)LfoType.Sawtooth] = static lfo => lfo.CalcAlfo(LfoType.Sawtooth);
        Lfo.AlfoWaveCalc[(int)LfoType.Square] = static lfo => lfo.CalcAlfo(LfoType.Square);
        Lfo.AlfoWaveCalc[(int)LfoType.Triangle] = static lfo => lfo.CalcAlfo(LfoType.Triangle);
        Lfo.AlfoWaveCalc[(int)LfoType.Random] = static lfo => lfo.CalcAlfo(LfoType.Random);
        Lfo.PlfoWaveCalc[(int)LfoType.Sawtooth] = static lfo => lfo.CalcPlfo(LfoType.Sawtooth);
        Lfo.PlfoWaveCalc[(int)LfoType.Square] = static lfo => lfo.CalcPlfo(LfoType.Square);
        Lfo.PlfoWaveCalc[(int)LfoType.Triangle] = static lfo => lfo.CalcPlfo(LfoType.Triangle);
        Lfo.PlfoWaveCalc[(int)LfoType.Random] = static lfo => lfo.CalcPlfo(LfoType.Random);

        for (int index = 1; index < VolumeLut.Length; index++)
            VolumeLut[index] = (int)((1 << 15) / Math.Pow(2.0, (15 - index) / 2.0));

        for (int index = 0; index < 256; index++)
            TlLut[index] = (int)((1 << 15) / Math.Pow(2.0, index / 16.0));

        for (int index = 0; index < 64; index++)
        {
            AegAttackSamples[index] = CalcAttackEgSteps((float)AegAttackTime[index]);
            AegDsrSamples[index] = CalcEgSteps((float)AegDsrTime[index]);
            FegSamples[index] = AegDsrSamples[index];
        }

        for (int scale = 0; scale < 8; scale++)
        {
            float limit = PlfosScale[scale];
            for (int index = -128; index < 128; index++)
                PlfoScales[scale, index + 128] = (int)(1024f * MathF.Pow(2f, limit * index / 128f / 1200f));
        }


    }

    internal AicaSoundGenerator(Aica aica)
    {
        _aica = aica;
        for (int index = 0; index < Channels.Length; index++)
            Channels[index] = new Channel(this, index);
    }

    internal void Init()
    {
        Channel.InitAll(this);
        _aica.Dsp.Init();
    }

    internal void Term() => _aica.Dsp.Term();

    internal void WriteChannelReg(uint channel, uint register, int size) => Channels[channel].RegWrite(register, size);

    private const int SaveVersion28 = 823;
    private const int SaveVersion56 = 851;
}
