using RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.GameAndWatch.Boards.Silver.Ball.Constants;
namespace RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.GameAndWatch.Boards.Silver.Ball;
internal static class BallGameTables
{
    internal static readonly int[] LastPlace = [8, 10, 12];
    internal static readonly int[] Frequencies = [BallGameConstants.InnerFrequency, BallGameConstants.MiddleFrequency, BallGameConstants.OuterFrequency];
    internal static readonly string[][] BallSegments =
    [
        ["5.1.1", "6.0.0", "6.0.1", "7.1.0", "7.1.1", "8.1.0", "8.1.1", "4.2.0", "4.2.1", "5.2.1"],
        ["5.1.1", "6.1.0", "6.1.1", "7.2.0", "7.2.1", "7.0.0", "8.3.0", "8.0.0", "8.0.1", "4.1.0", "4.1.1", "5.2.1"],
        ["5.1.1", "6.2.0", "6.2.1", "7.3.0", "7.3.1", "7.0.1", "8.3.1", "8.2.1", "8.2.0", "4.3.0", "4.3.1", "4.0.0", "4.0.1", "5.2.1"]
    ];
    internal static readonly string[][] PoseSegments = [["5.2.0", "5.3.1"], ["5.0.0", "5.1.0", "5.3.1"], ["5.0.1", "5.1.0"]];
    // Table des sept segments du compteur Ball : bits des deux communs LCD.
    internal static readonly byte[] DigitLow = [14, 0, 12, 8, 2, 10, 14, 2, 14, 10];
    internal static readonly byte[] DigitHigh = [11, 9, 7, 15, 13, 14, 14, 11, 15, 15];
}
