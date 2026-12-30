using RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.GameAndWatch.Boards.MultiScreenVertical.GreenHouse.Enums;
namespace RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.GameAndWatch.Boards.MultiScreenVertical.GreenHouse;
internal sealed partial class GreenHouseBoard
{
    private GreenHouseMode _mode;
    private int _score,_bestA,_bestB,_totalScore,_row,_column,_gamePhase,_gameTick,_moveCommand,_movePhase,_moveTick,_armPhase,_sprayDelay,_topSprayColumn,_topSprayPhase,_topSprayTick,_misses,_missFamily,_missStep,_eventPhase,_awardPhase,_awardRemaining,_chanceThreshold,_chanceFrames,_settingRepeat,_clockSeconds,_clockFrames,_idleSeconds,_toneSamples,_toneFrequency,_tonePhase,_alarmSeconds,_alarmFrames;
    private uint _pad,_panel,_previousPad,_previousPanel,_random=0x6d2b79f5;
    private long _elapsedSamples;
    private bool _gameB,_stopped,_alarmEnabled,_doubleScore,_disposed,_dirty=true;
    private string? _clockDirectory;
    private readonly int[] _worms=new int[2],_wormCounter=new int[2],_spiders=new int[2],_smoke=new int[2],_deathRow=new int[4],_deathPhase=new int[4],_deathStep=new int[4],_flowers=new int[4];
    private readonly bool[] _smokeGenerate=new bool[2],_spiderSkip=new bool[2];
    internal GreenHouseMode Mode=>_mode;
    internal int Score=>_score;
    internal int Row=>_row;
    internal int Column=>_column;
    internal int Misses=>_misses;
    private int TickPhase=>(_gameB?340-(_score/10%10)*10-(_score/100%10)*10:340)*60;
    private int RandomChoice(int maximum){_random^=_random<<13;_random^=_random>>17;_random^=_random<<5;return(int)(_random%(uint)maximum);}
}
