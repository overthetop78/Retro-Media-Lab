using RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.GameAndWatch.Boards.WideScreen.MickeyMouse.Constants;
namespace RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.GameAndWatch.Boards.WideScreen.MickeyMouse;
internal sealed partial class MickeyMouseBoard
{
    private void Tone(int frequency, int milliseconds)
    {
        _toneFrequency=frequency; _toneSamples=MickeyMouseConstants.SampleRate*milliseconds/1000; _tonePhase=0;
    }
    private short NextSample()
    {
        if(_toneSamples==0) return 0;
        _toneSamples--; _tonePhase=(_tonePhase+_toneFrequency*2)%(MickeyMouseConstants.SampleRate*2);
        return _tonePhase < MickeyMouseConstants.SampleRate ? MickeyMouseConstants.SpeakerLevel : (short)-MickeyMouseConstants.SpeakerLevel;
    }
}
