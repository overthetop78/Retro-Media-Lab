namespace RetroMediaLab.Chips.Custom.Mitsubishi.M5881x.Common.Contracts;

/// <summary>Entrées externes, sans référence vers la carte ou l'émulateur.</summary>
/// <param name="Switches">Sélecteurs de la console.</param>
/// <param name="ResetPressed">Niveau du bouton de remise à zéro.</param>
/// <param name="LeftDirection">Contact gauche : -1, 0 ou 1 ; utilisé par le M58815P.</param>
/// <param name="RightDirection">Contact droit : -1, 0 ou 1 ; utilisé par le M58815P.</param>
/// <param name="LeftPosition">Potentiomètre gauche de 0 à 65535 ; utilisé par le M58816P.</param>
/// <param name="RightPosition">Potentiomètre droit de 0 à 65535 ; utilisé par le M58816P.</param>
public readonly record struct M5881xInput(
    M5881xSwitches Switches,
    bool ResetPressed,
    int LeftDirection,
    int RightDirection,
    ushort LeftPosition,
    ushort RightPosition,
    bool FirePressed = false);
