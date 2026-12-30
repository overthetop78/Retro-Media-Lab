using RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.GameAndWatch.Boards.MultiScreenVertical.DonkeyKongII.Constants;
namespace RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.GameAndWatch.Boards.MultiScreenVertical.DonkeyKongII;
internal sealed partial class DonkeyKongIIBoard
{
    private void Tone(int frequency, int milliseconds)
    {
        _toneFrequency=frequency; _toneSamples=DonkeyKongIIConstants.SampleRate*milliseconds/1000; _tonePhase=0;
    }
    private short NextSample()
    {
        if(_toneSamples==0) return 0;
        _toneSamples--; _tonePhase=(_tonePhase+_toneFrequency*2)%(DonkeyKongIIConstants.SampleRate*2);
        return _tonePhase < DonkeyKongIIConstants.SampleRate ? DonkeyKongIIConstants.SpeakerLevel : (short)-DonkeyKongIIConstants.SpeakerLevel;
    }
}
