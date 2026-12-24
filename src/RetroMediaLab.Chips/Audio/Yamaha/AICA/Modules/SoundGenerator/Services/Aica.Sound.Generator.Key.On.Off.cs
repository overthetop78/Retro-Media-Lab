using System.Diagnostics;

namespace RetroMediaLab.Chips.Audio.Yamaha.AICA.Modules.SoundGenerator;

internal sealed unsafe partial class AicaSoundGenerator
{
    private sealed partial class Channel
    {
        internal void Disable()
        {
            Enabled = false;
            SetAegState(EgState.Release);
            Aeg.SetValue(AegMaximumAttenuation);
            Ca = 0;
        }

        private void KeyOn()
        {
            if (Aeg.State != EgState.Release)
                return;

            Enabled = true;
            SetAegState(EgState.Attack);
            Aeg.SetValue(AegKeyOnAttenuation);
            SetFegState(EgState.Attack);
            Ca = 0;
            StepPosition.Full = 0;
            Loop.Looped = 0;
            ResetAdpcm();
            _stepStreamInitial(this);
            Debug.WriteLine($"[{ChannelNumber}] KEY_ON PCMS={Ccd->PCMS} @ {(double)OutputSampleRate * UpdateRate / SamplePositionUnit:g} Hz, LPCTL {Ccd->LPCTL} - AEG AR {Ccd->AR} DC1R {Ccd->D1R} DC2V {Ccd->DL << EnvelopeDecayLevelShift} DC2R {Ccd->D2R} RR {Ccd->RR} - KRS {Ccd->KRS} OCT {Ccd->OCT} FNS {Ccd->FNS} - SA {Sa:x} LSA {Ccd->LSA:x} LEA {Ccd->LEA:x}");
        }

        private void KeyOff()
        {
            if (Aeg.State == EgState.Release)
                return;
            Debug.WriteLine($"[{ChannelNumber}] KEY_OFF -> AEG {(int)EgState.Release}");
            SetAegState(EgState.Release);
            SetFegState(EgState.Release);
        }
    }
}
