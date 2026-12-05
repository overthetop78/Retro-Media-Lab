using System.Diagnostics;
using System.Runtime.InteropServices;
#if CLIP_WARN
using RetroMediaLab.Chips.CPU.Hitachi.SH4;
#endif

namespace RetroMediaLab.Chips.Audio.Yamaha.AICA;

internal static unsafe partial class AicaSoundGenerator
{
    private sealed partial class Channel
    {
        private void Enable() => Enabled = true;

        internal void Disable()
        {
            Enabled = false;
            SetAegState(EgState.Release);
            Aeg.SetValue(0x3ff);
            Ca = 0;
        }

        private void KeyOn()
        {
            if (Aeg.State != EgState.Release)
                return;

            Enable();
            SetAegState(EgState.Attack);
            Aeg.SetValue(0x280);
            SetFegState(EgState.Attack);
            Ca = 0;
            StepPosition.Full = 0;
            Loop.Looped = 0;
            Adpcm.Reset(this);
            _stepStreamInitial(this);
            Debug.WriteLine($"[{ChannelNumber}] KEY_ON {StreamNames[Ccd->PCMS]} @ {44100.0 * UpdateRate / 1024:g} Hz, loop {Ccd->LPCTL} - AEG AR {Ccd->AR} DC1R {Ccd->D1R} DC2V {Ccd->DL << 5} DC2R {Ccd->D2R} RR {Ccd->RR} - KRS {Ccd->KRS} OCT {Ccd->OCT} FNS {Ccd->FNS} - SA {Sa:x} LSA {Ccd->LSA:x} LEA {Ccd->LEA:x}");
        }

        private void KeyOff()
        {
            if (Aeg.State == EgState.Release)
                return;
            Debug.WriteLine($"[{ChannelNumber}] KEY_OFF -> Release");
            SetAegState(EgState.Release);
            SetFegState(EgState.Release);
        }
    }

}
