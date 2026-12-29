using RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.GameAndWatch.Boards.Silver.Flagman.Enums;
namespace RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.GameAndWatch.Boards.Silver.Flagman;
internal sealed partial class FlagmanBoard
{
    private FlagmanMode _mode;
    private readonly byte[] _sequence = new byte[60];
    private int _score, _bestA, _bestB, _lives, _position, _target, _shownFlags, _bars, _phaseFrames, _settingRepeat;
    private bool _gameB, _replayRound, _stopped, _disposed, _dirty = true;
    private uint _pad, _panel, _previousPad, _previousPanel;
    private int _clockSeconds, _clockFrames, _idleSeconds;
    private long _elapsedSamples, _responseSamples;
    private int _toneSamples, _toneFrequency, _tonePhase;
    private string? _clockDirectory;
    internal int Score => _score;
    internal int Lives => _lives;
    internal int Target => _target;
    internal int Position => _position;
    internal FlagmanMode Mode => _mode;
    internal uint LastPad => _previousPad;
    internal int ExpectedFlag => _gameB ? _target : FlagAt(_position);
}
