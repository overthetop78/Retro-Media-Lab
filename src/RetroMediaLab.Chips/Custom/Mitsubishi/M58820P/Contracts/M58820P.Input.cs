using RetroMediaLab.Chips.Custom.Mitsubishi.M58820P.Enums;

namespace RetroMediaLab.Chips.Custom.Mitsubishi.M58820P.Contracts;

/// <summary>Entrées fonctionnelles du circuit, indépendantes du périphérique hôte et de la carte.</summary>
public readonly record struct M58820PInput(M58820PCourse Course, M58820PSpeed Speed,
    bool Zigzag, bool GuardRailCollision, bool BadRoad, bool DenseTraffic,
    short LeftSteering, short RightSteering, bool HighGear, bool StartPressed);
