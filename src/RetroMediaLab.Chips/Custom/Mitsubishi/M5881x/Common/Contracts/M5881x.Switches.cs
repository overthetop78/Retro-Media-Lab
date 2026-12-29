using RetroMediaLab.Chips.Custom.Mitsubishi.M5881x.Common.Enums;

namespace RetroMediaLab.Chips.Custom.Mitsubishi.M5881x.Common.Contracts;

/// <summary>État des sélecteurs externes de jeu, de raquettes et de vitesse.</summary>
public readonly record struct M5881xSwitches(
    M5881xGame Game,
    bool Doubles,
    bool SmallLeftPaddle,
    bool SmallRightPaddle,
    bool FastBall);
