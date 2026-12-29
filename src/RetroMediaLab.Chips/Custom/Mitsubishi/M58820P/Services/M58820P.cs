using RetroMediaLab.Chips.Custom.Mitsubishi.M58820P.Contracts;
using RetroMediaLab.Chips.Custom.Mitsubishi.M58820P.Enums;
using ChipConstants = RetroMediaLab.Chips.Custom.Mitsubishi.M58820P.Constants.M58820PConstants;

namespace RetroMediaLab.Chips.Custom.Mitsubishi.M58820P.Services;

/// <summary>Modèle fonctionnel du circuit de course Mitsubishi M58820P.</summary>
/// <remarks>Le circuit ne connaît ni carte, ni émulateur, ni périphérique hôte. Les paramètres de présentation restent approximatifs.</remarks>
public sealed partial class M58820P
{
    public M58820P(int randomSeed = 17)
    {
        _random = new M58820PRandom(randomSeed);
        Reset();
    }

    public static int NominalFrameRate => ChipConstants.FrameRate;
    public static int NominalSampleRate => ChipConstants.SampleRate;
    public int Width => ChipConstants.Width;
    public int Height => ChipConstants.Height;
    public ReadOnlyMemory<byte> Video => _video;
    public ReadOnlyMemory<short> Audio => _audio;
    public M58820PStatus Status => new(_scores[0], _scores[1], _remainingFrames, _running, _crashFrames[0] != 0, _crashFrames[1] != 0);

    public void SetInput(in M58820PInput input)
    {
        if (input.Course is < M58820PCourse.Wide or > M58820PCourse.TwoPlayers) throw new ArgumentOutOfRangeException(nameof(input));
        if (input.Speed is < M58820PSpeed.Low or > M58820PSpeed.High) throw new ArgumentOutOfRangeException(nameof(input));
        var changed = input.Course != _input.Course;
        _input = input;
        if (changed) ConfigureTraffic();
    }

    public void Reset()
    {
        Array.Clear(_scores);
        Array.Clear(_crashFrames);
        _remainingFrames = ChipConstants.RaceFrames;
        _frame = _scroll = _audioPhase = _endToneFrames = 0;
        _noise = 1;
        _running = _startPressed = false;
        ConfigureTraffic();
        DrawFrame();
        Array.Clear(_audio);
    }

    public void RunFrame()
    {
        if (_input.StartPressed && !_startPressed)
        {
            Array.Clear(_scores);
            Array.Clear(_crashFrames);
            _remainingFrames = ChipConstants.RaceFrames;
            _running = true;
            _endToneFrames = 0;
            ConfigureTraffic();
        }
        _startPressed = _input.StartPressed;
        _frame++;
        if (_running)
        {
            AdvanceRace();
            if (--_remainingFrames == 0)
            {
                _running = false;
                _endToneFrames = ChipConstants.EndToneFrames;
            }
        }
        DrawFrame();
        RenderAudio();
    }
}
