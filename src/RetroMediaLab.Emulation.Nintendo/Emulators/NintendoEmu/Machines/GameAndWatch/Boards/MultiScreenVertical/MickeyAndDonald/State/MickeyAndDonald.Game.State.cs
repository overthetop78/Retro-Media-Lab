using RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.GameAndWatch.Boards.MultiScreenVertical.MickeyAndDonald.Enums;
namespace RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.GameAndWatch.Boards.MultiScreenVertical.MickeyAndDonald;
internal sealed partial class MickeyAndDonaldBoard
{
    private MickeyAndDonaldMode _mode;
    private int _score,_bestA,_bestB,_totalScore,_level,_mickey,_donald,_gamePhase,_gameTick,_fireColumn,_leak,_patched,_leakPhase,_leakPose,_misses,_missStep,_eventPhase,_bonusStep,_minniePose,_goofyPose,_chanceThreshold,_chanceFrames,_settingRepeat,_clockSeconds,_clockFrames,_idleSeconds,_toneSamples,_toneFrequency,_tonePhase,_alarmSeconds,_alarmFrames;
    private uint _pad,_panel,_previousPad,_previousPanel,_random=0x6d2b79f5;
    private long _elapsedSamples;
    private bool _gameB,_stopped,_alarmEnabled,_flowing,_doubleScore,_disposed,_dirty=true;
    private string? _clockDirectory;
    private readonly bool[] _hose=new bool[16],_water=new bool[32],_fire=new bool[32],_active=new bool[4];
    internal MickeyAndDonaldMode Mode=>_mode;
    internal int Score=>_score;
    internal int Level=>_level;
    internal int MickeyRow=>_mickey;
    internal int DonaldColumn=>_donald;
    internal int Misses=>_misses;
    private int RandomChoice(int maximum)
    {
        _random^=_random<<13;_random^=_random>>17;_random^=_random<<5;
        return maximum>0?(int)(_random%(uint)maximum):0;
    }
}
