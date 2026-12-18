namespace RetroMediaLab.Chips.CPU.Hitachi.SH4;

internal sealed unsafe partial class Sh4AddressSpace
{
    internal static bool TryGetDirectCodeView(uint address, uint length, out nint pointer)
    {
        pointer = 0;
        if (length == 0 || (ulong)address + length > (ulong)uint.MaxValue + 1)
            return false;
        nuint mapped = GetBlockMapping(address, out uint contiguous);
        if (mapped == 0 || length > contiguous)
            return false;
        pointer = (nint)mapped;
        return true;
    }
}
