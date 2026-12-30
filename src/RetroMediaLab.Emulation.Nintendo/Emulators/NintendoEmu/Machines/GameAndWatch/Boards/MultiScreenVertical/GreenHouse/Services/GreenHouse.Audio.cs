using RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.GameAndWatch.Boards.MultiScreenVertical.GreenHouse.Constants;
namespace RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.GameAndWatch.Boards.MultiScreenVertical.GreenHouse;
internal sealed partial class GreenHouseBoard
{
    private void Tone(int frequency, int milliseconds)
    {
        _toneFrequency=frequency; _toneSamples=GreenHouseConstants.SampleRate*milliseconds/1000; _tonePhase=0;
    }
    private short NextSample()
    {
        if(_toneSamples==0) return 0;
        _toneSamples--; _tonePhase=(_tonePhase+_toneFrequency*2)%(GreenHouseConstants.SampleRate*2);
        return _tonePhase < GreenHouseConstants.SampleRate ? GreenHouseConstants.SpeakerLevel : (short)-GreenHouseConstants.SpeakerLevel;
    }
}
