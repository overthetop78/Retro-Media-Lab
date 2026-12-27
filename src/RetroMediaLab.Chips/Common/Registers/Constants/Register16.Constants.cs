namespace RetroMediaLab.Chips.Common.Registers;

internal static class Register16Constants
{
    internal const int Pack = 1;
    internal const int ByteBits = 8;
    internal const ushort LowByteMask = byte.MaxValue;
    internal const ushort HighByteMask = ushort.MaxValue ^ byte.MaxValue;
}
