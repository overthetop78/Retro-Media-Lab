using RetroMediaLab.Chips.Custom.Mitsubishi.M5881x.Common.Contracts;

namespace RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.ColorTvGame6.Contracts;

/// <summary>Commandes de la machine ; la carte traduit leur présentation vers l'API de la famille Mitsubishi.</summary>
internal readonly record struct ColorTvGame6Input(
    M5881xSwitches Switches,
    bool ResetPressed,
    int LeftDirection,
    int RightDirection,
    ushort LeftPosition,
    ushort RightPosition);
