using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;

namespace RetroMediaLab.Chips.Audio.Yamaha.AICA;

internal static unsafe partial class AicaSoundGenerator
{
    private static int FPs(int a, int bits) => a >> bits;

    private static int FPMul(int a, int b, int bits) => (a * b) >> bits;

    private static uint FPMul(uint a, uint b, int bits) => (a * b) >> bits;

    private static long FPMul(long a, long b, int bits) => (a * b) >> bits;

    private static T ReadAicaRam<T>(uint address) where T : unmanaged =>
        *(T*)(AicaInterface.Ram + (address & AicaInterface.RamMask & ~((uint)sizeof(T) - 1)));

    private static readonly Channel[] Channels = new Channel[64];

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

        for (int index = 0; index < Channels.Length; index++)
            Channels[index] = new Channel();
    }

    internal static void Init()
    {
        Array.Clear(CddaSector);
        _cddaIndex = CddaSize;
        Channel.InitAll();
        Beep.Init();
        AicaDsp.Init();
    }

    internal static void Term() => AicaDsp.Term();

    internal static void WriteChannelReg(uint channel, uint register, int size) => Channels[channel].RegWrite(register, size);

    internal static void ReadCommonReg(uint register, bool isByte)
    {
        AicaCommonData* common = AicaMemory.CommonData;
        switch (register)
        {
            case 0x2808:
            case 0x2809:
                if (Aica.MidiSendBuffer.Count != 0)
                {
                    if (!isByte || register == 0x2808)
                    {
                        common->MIBUF = Aica.MidiSendBuffer.Dequeue();
                    }
                    common->MIEMP = 0;
                    common->MIFUL = 1;
                }
                else
                {
                    common->MIEMP = 1;
                    common->MIFUL = 0;
                }
                common->MIOVF = 0;
                common->MOEMP = 1;
                common->MOFUL = 0;
                break;
            case 0x2810:
            case 0x2811:
            {
                Channel channel = Channels[common->MSLC];

                common->LP = channel.Loop.Looped;
                if (common->AFSEL == 1)
                    Trace.TraceWarning("FEG monitor (AFSEL=1) not supported");
                int aeg = channel.Aeg.GetValue();
                if (aeg > 0x3bf)
                    common->EG = 0x1fff;
                else
                    common->EG = unchecked((uint)aeg);
                common->SGC = (uint)channel.Aeg.State;

                if (!isByte || register == 0x2811)
                    channel.Loop.Looped = 0;
                break;
            }
            case 0x2814:
            case 0x2815:
            {
                Channel channel = Channels[common->MSLC];
                common->CA = channel.Ca;
                if (channel.Loop.Lea > channel.Loop.Lsa && channel.Loop.Lea > 3)
                    common->CA = Math.Min(common->CA, channel.Loop.Lea - 3);
                break;
            }
        }
    }

    private const int SaveVersion22 = 817;
    private const int SaveVersion28 = 823;
    private const int SaveVersion49 = 844;
    private const int SaveVersion56 = 851;

    internal static void Serialize(BinaryWriter writer)
    {
        foreach (Channel channel in Channels)
        {
            writer.Write(channel.Sa);
            writer.Write(channel.Ca);
            writer.Write(channel.StepPosition.Full);
            writer.Write(channel.S0);
            writer.Write(channel.S1);
            writer.Write(channel.Loop.Looped);
            writer.Write(channel.Adpcm.LastQuant);
            writer.Write(channel.Adpcm.LoopStartQuant);
            writer.Write(channel.Adpcm.LoopStartPreviousSample);
            writer.Write(channel.Adpcm.InLoop);
            writer.Write(channel.NoiseState);

            writer.Write(channel.Aeg.Value);
            writer.Write((int)channel.Aeg.State);
            writer.Write(channel.Feg.Value);
            writer.Write((int)channel.Feg.State);
            writer.Write(channel.Feg.Previous1);
            writer.Write(channel.Feg.Previous2);
            writer.Write(channel.Feg.Fraction);

            writer.Write(channel.Lfo.Counter);
            writer.Write(channel.Lfo.State);
            writer.Write(channel.Enabled);
        }
        Beep.Serialize(writer);
        writer.Write(MemoryMarshal.AsBytes(CddaSector.AsSpan()));
        writer.Write(_cddaIndex);
        writer.Write((uint)Aica.MidiSendBuffer.Count);
        foreach (byte value in Aica.MidiSendBuffer)
            writer.Write(value);
    }

    internal static void Deserialize(BinaryReader reader, int version)
    {
        foreach (Channel channel in Channels)
        {
            channel.Quiet = true;
            channel.Sa = reader.ReadUInt32();
            channel.Ca = reader.ReadUInt32();
            channel.StepPosition.Full = reader.ReadUInt32();
            channel.UpdatePitch();
            channel.S0 = reader.ReadInt32();
            channel.S1 = reader.ReadInt32();
            channel.Loop.Looped = reader.ReadByte();
            channel.UpdateLoop();
            channel.Adpcm.LastQuant = reader.ReadInt32();
            channel.Adpcm.LoopStartQuant = reader.ReadInt32();
            channel.Adpcm.LoopStartPreviousSample = reader.ReadInt32();
            channel.Adpcm.InLoop = reader.ReadBoolean();
            channel.NoiseState = reader.ReadUInt32();
            channel.UpdateAttenuations();
            channel.UpdateDspMix();

            channel.Aeg.Value = reader.ReadInt32();
            channel.Aeg.State = (EgState)reader.ReadInt32();
            channel.SetAegState(channel.Aeg.State);
            channel.UpdateAeg();
            channel.Feg.Value = reader.ReadUInt32();
            channel.Feg.State = (EgState)reader.ReadInt32();
            channel.Feg.Previous1 = reader.ReadInt32();
            channel.Feg.Previous2 = reader.ReadInt32();
            if (version >= SaveVersion56)
            {
                channel.Feg.Fraction = reader.ReadInt32();
            }
            else
            {
                channel.Feg.Fraction = 0;
                channel.Feg.Previous1 = 0;
                channel.Feg.Previous2 = 0;
            }
            channel.SetFegState(channel.Feg.State);
            channel.UpdateFeg();
            channel.UpdateStreamStep();

            channel.Lfo.Counter = reader.ReadUInt32();
            channel.Lfo.State = reader.ReadByte();
            channel.UpdateLfo(true);
            channel.Enabled = reader.ReadBoolean();
            channel.Quiet = false;
        }
        Beep.Deserialize(reader, version);
        reader.BaseStream.ReadExactly(MemoryMarshal.AsBytes(CddaSector.AsSpan()));
        _cddaIndex = reader.ReadUInt32();
        Aica.MidiSendBuffer.Clear();
        if (version >= SaveVersion28)
        {
            uint size = reader.ReadUInt32();
            for (uint index = 0; index < size; index++)
            {
                byte value = reader.ReadByte();
                Aica.MidiSendBuffer.Enqueue(value);
            }
        }
    }
}
