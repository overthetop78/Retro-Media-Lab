using RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.GameAndWatch.Boards.MultiScreenVertical.DonkeyKongII.Enums;
namespace RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.GameAndWatch.Boards.MultiScreenVertical.DonkeyKongII;
internal sealed partial class DonkeyKongIIBoard
{
    private DonkeyKongIIMode _mode;
    private int _score,_bestA,_bestB,_totalScore,_row,_column,_lives,_lifeDisplay,_counter,_gameTick,_gamePhase,_moveCommand,_movePhase,_moveTick,_dropPhase,_keyRow,_keyColumn,_keyFlashPhase,_keyMovePhase,_keyMoveStep,_handPose,_locks,_unlockStage,_unlockPoints,_kongPose,_rescueStep,_eventStep,_eventPhase,_awardRemaining,_awardPhase,_awardInterval,_chanceThreshold,_chanceFrames,_settingRepeat,_clockSeconds,_clockFrames,_toneSamples,_toneFrequency,_tonePhase,_alarmSeconds,_alarmFrames;
    private bool _gameB,_stopped,_alarmEnabled,_juniorVisible,_keyVisible,_keyMoving,_marioVisible,_kongVisible,_doubleScore,_sparkLeftSpawned,_sparkRightSpawned,_disposed,_dirty=true;
    private uint _pad,_panel,_previousPad,_previousPanel,_random=0x6d2b79f5;
    private long _elapsedSamples;
    private string? _clockDirectory;
    private readonly bool[] _enemies=new bool[90];
    private readonly List<(int Command,int Phase)> _pendingMoves=[];
    internal DonkeyKongIIMode Mode=>_mode;
    internal int Score=>_score;
    internal int Row=>_row;
    internal int Column=>_column;
    internal int Lives=>_lives;
    internal int Locks=>System.Numerics.BitOperations.PopCount((uint)_locks);
    internal int KeyRow=>_keyRow;
    internal int KeyColumn=>_keyColumn;
    private int RandomChoice(int maximum){_random^=_random<<13;_random^=_random>>17;_random^=_random<<5;return(int)(_random%(uint)maximum);}
    private int StepPhase()=>(int)Math.Max(7200L,36000L-(_gameB?_counter*78L:_counter*60L)-_score*20L);
    private bool At(int row,int column)=>_row==row&&_column==column;
}
