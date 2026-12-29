using RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Constants;

namespace RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Functions;

/// <summary>Réutilise les libellés communs et conserve les termes propres à chaque machine.</summary>
internal static class NintendoEmuResourceFunctions
{
    internal static string ForMachine(string prefix, string suffix) => suffix switch
    {
        "Reset" => NintendoEmuResourceConstants.Reset,
        "Options" => NintendoEmuResourceConstants.Options,
        "Revision" => NintendoEmuResourceConstants.Revision,
        "Down" => NintendoEmuResourceConstants.Down,
        "Right" => NintendoEmuResourceConstants.Right,
        "Serve" => NintendoEmuResourceConstants.Serve,
        "Pass" => NintendoEmuResourceConstants.Pass,
        "Place" => NintendoEmuResourceConstants.Place,
        "Pad1" or "Pad2" or "Switches" or "Game"
        or "SmallLeftPaddle" or "SmallRightPaddle" or "FastBall" or "Logic"
        or "Volleyball" or "Tennis" or "Hockey" or "PaddleUp" or "PaddleDown"
        or "NextGame" or "Doubles" or "Singles" or "Double" or "Doubles.Help" => NintendoEmuResourceConstants.SharedPrefix + suffix,
        _ => prefix + suffix
    };
}
