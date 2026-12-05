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
        internal void UpdatePitch()
        {
            int octave = (int)Ccd->OCT;
            uint rate = 1024 | Ccd->FNS;
            if ((octave & 8) != 0)
                rate >>= 16 - octave;
            else
            {
                bool adpcm = Ccd->SSCTL == 0 && Ccd->PCMS is 2 or 3;
                if (adpcm)
                    octave = Math.Min(octave, 1);
                rate <<= octave;
            }
            UpdateRate = rate;
        }
    }

}
