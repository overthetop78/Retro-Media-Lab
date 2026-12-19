namespace RetroMediaLab.Chips.Video.Sega.VDP;

public sealed partial class Vdp
{
    private const int MergeLutEntries = 0x10000;

    private const int RemapLineOrigin = 32;
    private const int RemapRedShift = 16;
    private const int RemapGreenShift = 8;
    private const int RemapDecayShift = 8;
    private const uint RemapChannelMask = 0xff;
    private const uint RemapAlphaMask = 0xff000000;
}
