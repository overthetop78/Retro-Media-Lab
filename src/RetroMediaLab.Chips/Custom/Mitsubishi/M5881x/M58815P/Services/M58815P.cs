using RetroMediaLab.Chips.Custom.Mitsubishi.M5881x.Common.Constants;
using RetroMediaLab.Chips.Custom.Mitsubishi.M5881x.Common.Contracts;
using RetroMediaLab.Chips.Custom.Mitsubishi.M5881x.Common.Services;
using RetroMediaLab.Chips.Custom.Mitsubishi.M5881x.M58815P.Constants;

namespace RetroMediaLab.Chips.Custom.Mitsubishi.M5881x.M58815P.Services;

/// <summary>Modèle interne à commandes directionnelles, sans connaissance de l'émulateur.</summary>
internal sealed class M58815PModel(int randomSeed) : M5881xModel(randomSeed)
{
    protected override void UpdatePaddles(in M5881xInput input)
    {
        LeftY = Move(LeftY, LeftHeight, input.LeftDirection);
        RightY = Move(RightY, RightHeight, input.RightDirection);
    }

    private static int Move(int position, int height, int direction)
    {
        var top = M5881xConstants.CourtTop - height;
        var span = M5881xConstants.CourtHeight + height;
        var value = position - top + direction * M58815PControlsConstants.StepPerFrame;
        return top + (value % span + span) % span;
    }
}
