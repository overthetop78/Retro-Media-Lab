using RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.ColorTvGameRacing112.Enums;

namespace RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.ColorTvGameRacing112.Contracts;

/// <summary>Positions des sélecteurs et interrupteurs du panneau de la console.</summary>
internal readonly record struct Racing112Settings(Racing112Course Course, Racing112Speed Speed,
    bool Zigzag, bool GuardRailCollision, bool BadRoad, bool DenseTraffic);
