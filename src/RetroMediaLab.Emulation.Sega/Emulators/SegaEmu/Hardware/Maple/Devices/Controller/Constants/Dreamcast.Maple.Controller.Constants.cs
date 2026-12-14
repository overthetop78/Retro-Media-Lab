namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Hardware.Maple;

internal static partial class DreamcastMapleController
{
    private const uint Capabilities = 0xfe060f00;
    private const uint VerticalDirections = 0x30;
    private const uint HorizontalDirections = 0xc0;
    private const uint SecondaryVerticalDirections = 0x3000;
    private const uint SecondaryHorizontalDirections = 0xc000;
    private const uint UnusedButtons = 0xf901;
    private const int StickCenter = 128;
    private const int StatusSize = 112;
    private const int ConditionSize = 12;
    private static ReadOnlySpan<byte> Version => "Version 1.010,1998/09/28,315-6211-AB   ,Analog Module : The 4th Edition.5/8  +DF"u8;

}
