using RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.GameAndWatch.Boards.WideScreen.FireAttack.Constants;
namespace RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.GameAndWatch.Boards.WideScreen.FireAttack;
internal sealed partial class FireAttackBoard
{
    private void Tone(int frequency, int milliseconds)
    {
        _toneFrequency=frequency; _toneSamples=FireAttackConstants.SampleRate*milliseconds/1000; _tonePhase=0;
    }
    private short NextSample()
    {
        if(_toneSamples==0) return 0;
        _toneSamples--; _tonePhase=(_tonePhase+_toneFrequency*2)%(FireAttackConstants.SampleRate*2);
        return _tonePhase < FireAttackConstants.SampleRate ? FireAttackConstants.SpeakerLevel : (short)-FireAttackConstants.SpeakerLevel;
    }
}
