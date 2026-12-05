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
        internal void UpdateDspMix()
        {
            VolMix.DspOut = ((AicaDsp.DspState*)AicaDsp.StateAddress)->MIXS + Ccd->ISEL;
        }

        internal void UpdateAttenuations()
        {
            uint total = Ccd->VOFF != 0 ? 0 : Ccd->TL;
            uint full = total + SendLevel[Ccd->DISDL];
            uint pan = full + SendLevel[(~Ccd->DIPAN) & 0xf];
            if ((Ccd->DIPAN & 0x10) != 0)
            {
                VolMix.DlAtt = full;
                VolMix.DrAtt = pan;
            }
            else
            {
                VolMix.DlAtt = pan;
                VolMix.DrAtt = full;
            }
            VolMix.DspAtt = total + SendLevel[Ccd->IMXL];
        }
    }

}
