using RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.GameAndWatch.Boards.WideScreen.Parachute.Constants;
namespace RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.GameAndWatch.Boards.WideScreen.Parachute;
internal sealed partial class ParachuteBoard
{
    private void Tone(int frequency, int milliseconds)
    {
        _toneFrequency=frequency; _toneSamples=ParachuteConstants.SampleRate*milliseconds/1000; _tonePhase=0;
    }
    private short NextSample()
    {
        if(_toneSamples==0) return 0;
        _toneSamples--; _tonePhase=(_tonePhase+_toneFrequency*2)%(ParachuteConstants.SampleRate*2);
        return _tonePhase < ParachuteConstants.SampleRate ? ParachuteConstants.SpeakerLevel : (short)-ParachuteConstants.SpeakerLevel;
    }
}
