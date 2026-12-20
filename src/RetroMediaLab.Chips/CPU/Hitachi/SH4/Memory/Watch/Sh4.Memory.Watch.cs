namespace RetroMediaLab.Chips.CPU.Hitachi.SH4;

internal static unsafe partial class Sh4MemoryWatch
{
    private static uint PageSize => (uint)Environment.SystemPageSize;
    private static uint PageMask => PageSize - 1;
    public static readonly RamWatcher Ram = new();
}
