using RetroMediaLab.Chips.Custom.Mitsubishi.M5881x.Common.Constants;
using RetroMediaLab.Chips.Custom.Mitsubishi.M5881x.Common.Contracts;
using RetroMediaLab.Chips.Custom.Mitsubishi.M5881x.Common.Services;

namespace RetroMediaLab.Chips.Custom.Mitsubishi.M5881x.M58816P.Services;

/// <summary>Modèle interne à potentiomètres ; chaque position est bornée, sans rebouclage.</summary>
internal sealed class M58816PModel(int randomSeed) : M5881xModel(randomSeed)
{
    protected override void UpdatePaddles(in M5881xInput input)
    {
        LeftY = Position(input.LeftPosition, LeftHeight);
        RightY = Position(input.RightPosition, RightHeight);
    }

    private static int Position(ushort value, int height) =>
        M5881xConstants.CourtTop + (int)((long)value * (M5881xConstants.CourtHeight - height) / ushort.MaxValue);
}
