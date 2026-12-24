using System.Diagnostics;

namespace RetroMediaLab.Chips.Audio.Yamaha.AICA.Modules.SoundGenerator;

internal sealed unsafe partial class AicaSoundGenerator
{
    private sealed partial class Lfo
    {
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

        internal void CalcAlfo(LfoType type)
            => Alfo = (byte)(LfoWaveforms[((int)type << LfoPhaseBits) | State] >> AlfoShift);

        internal void CalcPlfo(LfoType type)
            => PlfoStep.Full = (uint)PlfoScales[(int)PlfoScale,
                LfoWaveforms[((int)type << LfoPhaseBits) | State]];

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
            uint period;
            if (Lfo.AlfoType == LfoType.Random && Lfo.PlfoType == LfoType.Random)
                period = 1;
            else
            {
                int frequency = (int)Ccd->LFOF;
                int octave = frequency >> LfoPeriodOctaveShift;
                int fine = (~frequency) & LfoPeriodFineMask;
                int basePeriod = LfoPeriodBase >> octave;
                period = (uint)(((basePeriod - 1) << LfoPeriodOctaveShift) + basePeriod * (fine + 1));
            }
            Lfo.StartValue = period;
            if (!derivedState)
                Lfo.Counter = period;

            Lfo.AlfoShift = (byte)(LfoPhaseBits - Ccd->ALFOS);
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
                Debug.WriteLine($"[{ChannelNumber}] ALFO LFOF {Ccd->LFOF} ALFOWS {Ccd->ALFOWS} ALFOS {Ccd->ALFOS}");
            if (Ccd->PLFOS != 0)
                Debug.WriteLine($"[{ChannelNumber}] PLFO LFOF {Ccd->LFOF} PLFOWS {Ccd->PLFOWS} PLFOS {Ccd->PLFOS}");
        }
    }
}
