using RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.GameAndWatch.Boards.WideScreen.TurtleBridge.Constants;
namespace RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.GameAndWatch.Boards.WideScreen.TurtleBridge;
internal sealed partial class TurtleBridgeBoard
{
    private void Tone(int frequency, int milliseconds)
    {
        _toneFrequency=frequency; _toneSamples=TurtleBridgeConstants.SampleRate*milliseconds/1000; _tonePhase=0;
    }
    private short NextSample()
    {
        if(_toneSamples==0) return 0;
        _toneSamples--; _tonePhase=(_tonePhase+_toneFrequency*2)%(TurtleBridgeConstants.SampleRate*2);
        return _tonePhase < TurtleBridgeConstants.SampleRate ? TurtleBridgeConstants.SpeakerLevel : (short)-TurtleBridgeConstants.SpeakerLevel;
    }
}
