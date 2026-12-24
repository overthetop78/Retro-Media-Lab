namespace RetroMediaLab.Chips.Audio.Yamaha.SCSP;

public sealed partial class Scsp
{
    private void ApplySoundMasterVolume(Span<int> left, Span<int> right)
    {
        int gain = MasterVolumeGainTable[_masterVolume & SoundMasterVolumeMask];
        if (gain == (1 << SoundMasterVolumeGainBits))
            return;
        if (gain == 0)
        {
            left.Clear();
            right.Clear();
            return;
        }

        for (int i = 0; i < left.Length; i++)
        {
            left[i] = (left[i] * gain) >> SoundMasterVolumeGainBits;
            right[i] = (right[i] * gain) >> SoundMasterVolumeGainBits;
        }
    }
}
