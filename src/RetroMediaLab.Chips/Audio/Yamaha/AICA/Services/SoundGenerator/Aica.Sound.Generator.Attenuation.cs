namespace RetroMediaLab.Chips.Audio.Yamaha.AICA;

internal sealed unsafe partial class AicaSoundGenerator
{
    private sealed partial class Channel
    {
        internal void UpdateDspMix()
        {
            VolMix.DspOut = ((AicaDsp.DspState*)_owner._aica.Dsp.StateAddress)->MIXS + Ccd->ISEL;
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
