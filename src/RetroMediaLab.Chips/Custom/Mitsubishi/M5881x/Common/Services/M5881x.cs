using RetroMediaLab.Chips.Custom.Mitsubishi.M5881x.Common.Constants;
using RetroMediaLab.Chips.Custom.Mitsubishi.M5881x.Common.Contracts;
using RetroMediaLab.Chips.Custom.Mitsubishi.M5881x.Common.Enums;
using RetroMediaLab.Chips.Custom.Mitsubishi.M5881x.Common.Interfaces;
using RetroMediaLab.Chips.Custom.Mitsubishi.M5881x.M58815P.Services;
using RetroMediaLab.Chips.Custom.Mitsubishi.M5881x.M58816P.Services;

namespace RetroMediaLab.Chips.Custom.Mitsubishi.M5881x.Common.Services;

/// <summary>Seul point d'entrée de la famille Mitsubishi pour les consommateurs extérieurs.</summary>
/// <remarks>Le modèle est possédé par cette instance. Il ne voit ni carte, ni cœur d'émulation.
/// Les sélecteurs exposent les jeux du circuit ; la carte choisit les positions accessibles à sa machine.</remarks>
public sealed partial class M5881x : IM5881x
{
    private readonly M5881xModel _model;
    private readonly M5881xVariant _variant;
    private M5881xInput _input;

    public M5881x(M5881xVariant variant, int randomSeed)
    {
        _variant = variant;
        _model = variant switch
        {
            M5881xVariant.M58815P => new M58815PModel(randomSeed),
            M5881xVariant.M58816P => new M58816PModel(randomSeed),
            _ => throw new ArgumentOutOfRangeException(nameof(variant), variant, null)
        };
        Reset();
    }

    public int Width => M5881xConstants.Width;
    public int Height => M5881xConstants.Height;
    public int FramesPerSecond => M5881xConstants.FramesPerSecond;
    public int SampleRate => M5881xConstants.SampleRate;
    public ReadOnlyMemory<byte> Video => _model.Video;
    public ReadOnlyMemory<short> Audio => _model.Audio;

    public void SetInput(in M5881xInput input)
    {
        if (input.Switches.Game is < M5881xGame.Volleyball or > M5881xGame.Shooting)
            throw new ArgumentOutOfRangeException(nameof(input));
        if (input.LeftDirection is < -1 or > 1 || input.RightDirection is < -1 or > 1)
            throw new ArgumentOutOfRangeException(nameof(input));
        _input = input;
    }

    public void Reset() => _model.Reset(_input);
    public void RunFrame() => _model.RunFrame(_input);
}
