using RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.GameAndWatch.Boards.Silver.Vermin.Constants;
namespace RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.GameAndWatch.Boards.Silver.Vermin;
internal sealed partial class VerminBoard
{
    private void Tone(int frequency, int milliseconds)
    {
        _toneFrequency=frequency; _toneSamples=VerminConstants.SampleRate*milliseconds/1000; _tonePhase=0;
    }
    private short NextSample()
    {
        if(_toneSamples==0) return 0;
        _toneSamples--; _tonePhase=(_tonePhase+_toneFrequency*2)%(VerminConstants.SampleRate*2);
        return _tonePhase < VerminConstants.SampleRate ? VerminConstants.SpeakerLevel : (short)-VerminConstants.SpeakerLevel;
    }
}
