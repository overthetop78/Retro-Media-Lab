using RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.GameAndWatch.Boards.WideScreen.Popeye.Constants;
namespace RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.GameAndWatch.Boards.WideScreen.Popeye;
internal sealed partial class PopeyeBoard
{
    private void Tone(int frequency, int milliseconds)
    {
        _toneFrequency=frequency; _toneSamples=PopeyeConstants.SampleRate*milliseconds/1000; _tonePhase=0;
    }
    private short NextSample()
    {
        if(_toneSamples==0) return 0;
        _toneSamples--; _tonePhase=(_tonePhase+_toneFrequency*2)%(PopeyeConstants.SampleRate*2);
        return _tonePhase < PopeyeConstants.SampleRate ? PopeyeConstants.SpeakerLevel : (short)-PopeyeConstants.SpeakerLevel;
    }
}
