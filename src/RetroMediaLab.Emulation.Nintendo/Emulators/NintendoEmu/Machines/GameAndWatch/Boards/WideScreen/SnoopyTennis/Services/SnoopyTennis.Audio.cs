using RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.GameAndWatch.Boards.WideScreen.SnoopyTennis.Constants;
namespace RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.GameAndWatch.Boards.WideScreen.SnoopyTennis;
internal sealed partial class SnoopyTennisBoard
{
    private void Tone(int frequency, int milliseconds)
    {
        _toneFrequency=frequency; _toneSamples=SnoopyTennisConstants.SampleRate*milliseconds/1000; _tonePhase=0;
    }
    private short NextSample()
    {
        if(_toneSamples==0) return 0;
        _toneSamples--; _tonePhase=(_tonePhase+_toneFrequency*2)%(SnoopyTennisConstants.SampleRate*2);
        return _tonePhase < SnoopyTennisConstants.SampleRate ? SnoopyTennisConstants.SpeakerLevel : (short)-SnoopyTennisConstants.SpeakerLevel;
    }
}
