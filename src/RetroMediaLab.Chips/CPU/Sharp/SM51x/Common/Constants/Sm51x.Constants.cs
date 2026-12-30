namespace RetroMediaLab.Chips.CPU.Sharp.SM51x.Common.Constants;

internal static class Sm51xConstants
{
    internal const int OscillatorHz = 32768;
    internal const int DividerMask = 32767;
    internal const int ResetVector = 0xdc0;
    internal const int WakeVector = 0x400;
    internal const int LcdPeriod = 32;
    internal static ReadOnlySpan<byte> ToneCycles =>
    [
        0,0,7,8,8,9,9,10,11,11,12,13,14,14,0,0,
        0,0,8,8,9,9,10,11,11,12,13,13,14,15,0,0,
        0,0,8,8,9,9,10,10,11,12,12,13,14,15,0,0,
        0,0,8,9,9,10,10,11,11,12,13,14,14,15,0,0
    ];
}
