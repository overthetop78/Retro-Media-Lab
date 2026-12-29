namespace RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.GameAndWatch.Boards.Silver.Flagman;
internal static class FlagmanGameTables
{
    internal static readonly string[] Commands = ["Number1", "Number2", "Number3", "Number4"];
    internal static readonly int[] Frequencies = [2640, 2270, 1940, 1740];
    internal static readonly int[] ToneMilliseconds = [100, 120, 110, 110];
    internal static readonly int[] GameBBarMilliseconds = [320, 160, 83, 73, 62, 51, 40];
    internal static readonly int[] ReusedColumns = [4, 1, 7, 9, 2, 6, 3, 8, 0, 5];
    internal static readonly string[] LimbUp = ["2.0.0", "8.3.0", "2.2.0", "8.1.0"];
    internal static readonly string[] LimbDown = ["2.1.0", "8.2.0", "2.3.0", "8.0.0"];
    internal static readonly string[] Boxes = ["2.0.1", "2.1.1", "2.2.1", "2.3.1"];
    internal static readonly string[] Bars = ["7.0.1", "8.3.1", "8.2.1", "8.1.1", "8.0.1"];
    internal static readonly byte[] DigitLow = [14, 0, 12, 8, 2, 10, 14, 2, 14, 10];
    internal static readonly byte[] DigitHigh = [11, 9, 7, 15, 13, 14, 14, 11, 15, 15];
}
