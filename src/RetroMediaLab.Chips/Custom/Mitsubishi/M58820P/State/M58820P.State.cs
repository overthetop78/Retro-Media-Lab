using RetroMediaLab.Chips.Custom.Mitsubishi.M58820P.Contracts;
using ChipConstants = RetroMediaLab.Chips.Custom.Mitsubishi.M58820P.Constants.M58820PConstants;

namespace RetroMediaLab.Chips.Custom.Mitsubishi.M58820P.Services;

public sealed partial class M58820P
{
    private readonly byte[] _video = new byte[ChipConstants.Width * ChipConstants.Height * sizeof(uint)];
    private readonly short[] _audio = new short[ChipConstants.SamplesPerFrame];
    private readonly int[] _scores = new int[2];
    private readonly int[] _crashFrames = new int[2];
    private readonly int[] _playerX = new int[2];
    private readonly TrafficCar[] _traffic = new TrafficCar[4];
    private readonly Random _random;
    private M58820PInput _input;
    private int _remainingFrames;
    private int _frame;
    private int _scroll;
    private int _audioPhase;
    private int _endToneFrames;
    private uint _noise = 1;
    private bool _running;
    private bool _startPressed;

    private struct TrafficCar
    {
        internal int X, Y, Direction;
    }
}
