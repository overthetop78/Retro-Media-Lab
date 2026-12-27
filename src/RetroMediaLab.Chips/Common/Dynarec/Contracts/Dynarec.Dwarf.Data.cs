namespace RetroMediaLab.Chips.Common.Dynarec;

internal static partial class Dynarec
{
    private readonly record struct DwarfData(byte[] Bytes, int FdeOffset);
}
