namespace RetroMediaLab.Chips.Network.Rockwell.R6785;
public sealed partial class R6785
{
    private const byte K56ConfigurationFirst = 0x90;
    private const byte K56ConfigurationLast = 0x9d;
    private const byte V90ConfigurationFirst = 0xe0;
    private const byte V90ConfigurationLast = 0xf6;
    private static ReadOnlySpan<int> V34Speeds => [0, 2400, 4800, 7200, 9600, 12000, 14400, 16800, 19200, 21600, 24000, 26400, 28800, 31200, 33600];
    private static ReadOnlySpan<int> V90Speeds => [0, 28800, 29333, 30667, 32000, 33333, 34667, 36000, 37333, 38667, 40000, 41333, 42667, 44000, 45333, 46667, 48000, 49333, 50667, 52000, 53333, 54667, 56000];
}
