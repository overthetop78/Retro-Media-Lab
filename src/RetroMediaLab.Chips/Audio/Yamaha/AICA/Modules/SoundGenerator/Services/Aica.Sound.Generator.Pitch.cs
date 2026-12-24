namespace RetroMediaLab.Chips.Audio.Yamaha.AICA.Modules.SoundGenerator;

internal sealed unsafe partial class AicaSoundGenerator
{
    private sealed partial class Channel
    {
        internal void UpdatePitch()
        {
            int octave = (int)Ccd->OCT;
            uint rate = (uint)SamplePositionUnit | Ccd->FNS;
            if ((octave & OctaveSignBit) != 0)
                rate >>= OctaveEncodingRange - octave;
            else
            {
                bool adpcm = Ccd->SSCTL == 0 && Ccd->PCMS is (uint)SampleFormat.Adpcm or (uint)SampleFormat.AdpcmStream;
                if (adpcm)
                    octave = Math.Min(octave, AdpcmMaximumOctave);
                rate <<= octave;
            }
            UpdateRate = rate;
        }
    }
}
