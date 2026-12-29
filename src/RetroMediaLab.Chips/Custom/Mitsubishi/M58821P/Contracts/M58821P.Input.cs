using RetroMediaLab.Chips.Custom.Mitsubishi.M58821P.Enums;

namespace RetroMediaLab.Chips.Custom.Mitsubishi.M58821P.Contracts;

/// <summary>Positions des commandes matérielles : sélecteurs, potentiomètre et boutons.</summary>
public readonly record struct M58821PInput(M58821PGame Game, int Balls, short Paddle, bool Serve, bool Reset);
