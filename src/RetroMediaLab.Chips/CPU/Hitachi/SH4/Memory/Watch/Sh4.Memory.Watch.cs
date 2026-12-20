namespace RetroMediaLab.Chips.CPU.Hitachi.SH4;

internal sealed unsafe partial class Sh4MemoryWatch(Sh4AddressSpace memory)
{
    private static uint PageSize => (uint)Environment.SystemPageSize;
    private static uint PageMask => PageSize - 1;
    internal readonly RamWatcher Ram = new(memory);
}
