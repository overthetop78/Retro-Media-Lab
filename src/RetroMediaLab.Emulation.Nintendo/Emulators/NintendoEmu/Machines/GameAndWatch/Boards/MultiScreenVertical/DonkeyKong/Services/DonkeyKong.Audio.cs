using RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.GameAndWatch.Boards.MultiScreenVertical.DonkeyKong.Constants;
namespace RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.GameAndWatch.Boards.MultiScreenVertical.DonkeyKong;
internal sealed partial class DonkeyKongBoard
{
    private void Tone(int frequency, int milliseconds)
    {
        _toneFrequency=frequency; _toneSamples=DonkeyKongConstants.SampleRate*milliseconds/1000; _tonePhase=0;
    }
    private short NextSample()
    {
        if(_toneSamples==0) return 0;
        _toneSamples--; _tonePhase=(_tonePhase+_toneFrequency*2)%(DonkeyKongConstants.SampleRate*2);
        return _tonePhase < DonkeyKongConstants.SampleRate ? DonkeyKongConstants.SpeakerLevel : (short)-DonkeyKongConstants.SpeakerLevel;
    }
}
