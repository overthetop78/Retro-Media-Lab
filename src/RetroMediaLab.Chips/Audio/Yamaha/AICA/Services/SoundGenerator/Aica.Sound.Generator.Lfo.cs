using System.Diagnostics;

namespace RetroMediaLab.Chips.Audio.Yamaha.AICA;

internal sealed unsafe partial class AicaSoundGenerator
{
    private enum LfoType
    {
        Sawtooth,
        Square,
        Triangle,
        Random
    }

    private sealed class Lfo
    {
        internal uint Counter;
        internal uint StartValue;
        internal byte State;
        internal byte Alfo;
        internal byte AlfoShift;
        internal Fp22_10 PlfoStep;
        internal uint PlfoScale;
        internal LfoType AlfoType;
        internal LfoType PlfoType;
        internal Action<Lfo> AlfoCalc = null!;
        internal Action<Lfo> PlfoCalc = null!;

        internal static readonly Action<Lfo>[] AlfoWaveCalc = new Action<Lfo>[4];
        internal static readonly Action<Lfo>[] PlfoWaveCalc = new Action<Lfo>[4];

        internal void Step()
        {
            Counter--;
            if (Counter == 0)
            {
                State++;
                Counter = StartValue;
                AlfoCalc(this);
                PlfoCalc(this);
            }
            else
            {
                if (AlfoType == LfoType.Random)
                    AlfoCalc(this);
                if (PlfoType == LfoType.Random)
                    PlfoCalc(this);
            }
        }

        internal void Reset()
        {
            State = 0;
            Counter = StartValue;
            AlfoCalc(this);
            PlfoCalc(this);
        }

        internal void SetStartValue(uint value) => StartValue = value;

        internal void CalcAlfo(LfoType type)
            => Alfo = (byte)(LfoWaveforms[((int)type << 8) | State] >> AlfoShift);

        internal void CalcPlfo(LfoType type)
            => PlfoStep.Full = (uint)PlfoScales[(int)PlfoScale,
                LfoWaveforms[((int)type << 8) | State]];

    }
}

internal sealed unsafe partial class AicaSoundGenerator
{
    private sealed partial class Channel
    {
        internal void UpdateLfo(bool derivedState)
        {
            Lfo.AlfoType = (LfoType)Ccd->ALFOWS;
            Lfo.PlfoType = (LfoType)Ccd->PLFOWS;
            if (Lfo.AlfoType == LfoType.Random && Lfo.PlfoType == LfoType.Random)
            {
                Lfo.SetStartValue(1);
                if (!derivedState)
                    Lfo.Counter = 1;
            }
            else
            {
                int n = (int)Ccd->LFOF;
                int s = n >> 2;
                int m = (~n) & 3;
                int g = 128 >> s;
                int l = (g - 1) << 2;
                int o = l + g * (m + 1);
                Lfo.SetStartValue((uint)o);
                if (!derivedState)
                    Lfo.Counter = (uint)o;
            }

            Lfo.AlfoShift = (byte)(8 - Ccd->ALFOS);
            Lfo.AlfoCalc = AicaSoundGenerator.Lfo.AlfoWaveCalc[Ccd->ALFOWS];
            Lfo.PlfoCalc = AicaSoundGenerator.Lfo.PlfoWaveCalc[Ccd->PLFOWS];
            Lfo.PlfoScale = Ccd->PLFOS;

            if (Ccd->LFORE != 0 && !derivedState)
                Lfo.Reset();
            else
            {
                Lfo.AlfoCalc(Lfo);
                Lfo.PlfoCalc(Lfo);
            }
            if (Ccd->ALFOS != 0)
                Debug.WriteLine($"[{ChannelNumber}] ALFO LFOF {Ccd->LFOF} wave {Ccd->ALFOWS} scale {Ccd->ALFOS}");
            if (Ccd->PLFOS != 0)
                Debug.WriteLine($"[{ChannelNumber}] PLFO LFOF {Ccd->LFOF} wave {Ccd->PLFOWS} scale {Ccd->PLFOS}");
        }
    }
}
