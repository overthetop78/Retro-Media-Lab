
namespace RetroMediaLab.Chips.CPU.Hitachi.SH4;

public static unsafe partial class Sh4Machine
{
    public sealed class MemoryWatchPage
    {
        public readonly byte[] Data = new byte[(int)WatchPageSize];
    }

}
