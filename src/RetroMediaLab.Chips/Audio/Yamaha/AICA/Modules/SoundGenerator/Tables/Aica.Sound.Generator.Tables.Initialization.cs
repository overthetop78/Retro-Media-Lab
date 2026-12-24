namespace RetroMediaLab.Chips.Audio.Yamaha.AICA.Modules.SoundGenerator;

internal sealed unsafe partial class AicaSoundGenerator
{
    static AicaSoundGenerator()
    {
        Channel.StreamStepLut[(int)SampleFormat.Pcm16, 0, 0] = static channel => channel.StreamStep(SampleFormat.Pcm16, false, false);
        Channel.StreamStepLut[(int)SampleFormat.Pcm8, 0, 0] = static channel => channel.StreamStep(SampleFormat.Pcm8, false, false);
        Channel.StreamStepLut[(int)SampleFormat.Adpcm, 0, 0] = static channel => channel.StreamStep(SampleFormat.Adpcm, false, false);
        Channel.StreamStepLut[(int)SampleFormat.AdpcmStream, 0, 0] = static channel => channel.StreamStep(SampleFormat.AdpcmStream, false, false);
        Channel.StreamStepLut[(int)SampleFormat.Noise, 0, 0] = static channel => channel.StreamStep(SampleFormat.Noise, false, false);
        Channel.StreamStepLut[(int)SampleFormat.Pcm16, 0, 1] = static channel => channel.StreamStep(SampleFormat.Pcm16, false, true);
        Channel.StreamStepLut[(int)SampleFormat.Pcm8, 0, 1] = static channel => channel.StreamStep(SampleFormat.Pcm8, false, true);
        Channel.StreamStepLut[(int)SampleFormat.Adpcm, 0, 1] = static channel => channel.StreamStep(SampleFormat.Adpcm, false, true);
        Channel.StreamStepLut[(int)SampleFormat.AdpcmStream, 0, 1] = static channel => channel.StreamStep(SampleFormat.AdpcmStream, false, true);
        Channel.StreamStepLut[(int)SampleFormat.Noise, 0, 1] = static channel => channel.StreamStep(SampleFormat.Noise, false, true);
        Channel.StreamStepLut[(int)SampleFormat.Pcm16, 1, 0] = static channel => channel.StreamStep(SampleFormat.Pcm16, true, false);
        Channel.StreamStepLut[(int)SampleFormat.Pcm8, 1, 0] = static channel => channel.StreamStep(SampleFormat.Pcm8, true, false);
        Channel.StreamStepLut[(int)SampleFormat.Adpcm, 1, 0] = static channel => channel.StreamStep(SampleFormat.Adpcm, true, false);
        Channel.StreamStepLut[(int)SampleFormat.AdpcmStream, 1, 0] = static channel => channel.StreamStep(SampleFormat.AdpcmStream, true, false);
        Channel.StreamStepLut[(int)SampleFormat.Noise, 1, 0] = static channel => channel.StreamStep(SampleFormat.Noise, true, false);
        Channel.StreamStepLut[(int)SampleFormat.Pcm16, 1, 1] = static channel => channel.StreamStep(SampleFormat.Pcm16, true, true);
        Channel.StreamStepLut[(int)SampleFormat.Pcm8, 1, 1] = static channel => channel.StreamStep(SampleFormat.Pcm8, true, true);
        Channel.StreamStepLut[(int)SampleFormat.Adpcm, 1, 1] = static channel => channel.StreamStep(SampleFormat.Adpcm, true, true);
        Channel.StreamStepLut[(int)SampleFormat.AdpcmStream, 1, 1] = static channel => channel.StreamStep(SampleFormat.AdpcmStream, true, true);
        Channel.StreamStepLut[(int)SampleFormat.Noise, 1, 1] = static channel => channel.StreamStep(SampleFormat.Noise, true, true);
        Channel.StreamInitialStepLut[(int)SampleFormat.Pcm16] = static channel => channel.StepDecodeSampleInitial(SampleFormat.Pcm16);
        Channel.StreamInitialStepLut[(int)SampleFormat.Pcm8] = static channel => channel.StepDecodeSampleInitial(SampleFormat.Pcm8);
        Channel.StreamInitialStepLut[(int)SampleFormat.Adpcm] = static channel => channel.StepDecodeSampleInitial(SampleFormat.Adpcm);
        Channel.StreamInitialStepLut[(int)SampleFormat.AdpcmStream] = static channel => channel.StepDecodeSampleInitial(SampleFormat.AdpcmStream);
        Channel.StreamInitialStepLut[(int)SampleFormat.Noise] = static channel => channel.StepDecodeSampleInitial(SampleFormat.Noise);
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
            VolumeLut[index] = (int)((1 << MixerVolumeFractionBits) / Math.Pow(2.0, (VolumeLut.Length - 1 - index) / MasterVolumeStepsPerDoubling));

        for (int index = 0; index < TotalLevelTableEntries; index++)
            TlLut[index] = (int)((1 << MixerVolumeFractionBits) / Math.Pow(2.0, index / TotalLevelStepsPerDoubling));

        for (int index = 0; index < EnvelopeRateCount; index++)
        {
            AegAttackSamples[index] = CalcAttackEgSteps((float)AegAttackTime[index]);
            AegDsrSamples[index] = CalcEgSteps((float)AegDsrTime[index]);
            FegSamples[index] = AegDsrSamples[index];
        }

        for (int scale = 0; scale < PlfosScale.Length; scale++)
        {
            float limit = PlfosScale[scale];
            for (int index = -(LfoPhaseCount / 2); index < LfoPhaseCount / 2; index++)
                PlfoScales[scale, index + LfoPhaseCount / 2] = (int)((float)SamplePositionUnit * MathF.Pow(2f, limit * index / (LfoPhaseCount / 2f) / PitchCentsPerOctave));
        }


    }
}
