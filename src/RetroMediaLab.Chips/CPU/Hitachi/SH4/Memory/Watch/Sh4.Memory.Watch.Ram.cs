using RetroMediaLab.Chips.Audio.Yamaha.AICA;
using RetroMediaLab.Chips.Video.NEC.PowerVr2;

namespace RetroMediaLab.Chips.CPU.Hitachi.SH4;

public static unsafe partial class Sh4MemoryWatch
{
    public sealed class RamWatcher : Watcher
    {
        private static Sh4BlockManager BlockManager => Sh4RecompilerDriver.Current.BlockManager;

        protected override void ProtectMemory(uint address, uint size)
        {
            BlockManager.LockPage(address, Math.Min(Sh4DreamcastRuntime.Platform.RamSize - address, size) & ~PageMask);
        }

        protected override void UnprotectMemory(uint address, uint size)
        {
            BlockManager.UnlockPage(address, Math.Min(Sh4DreamcastRuntime.Platform.RamSize - address, size) & ~PageMask);
        }

        protected override uint GetMemoryOffset(nuint pointer) => BlockManager.GetRamOffset(pointer);

        protected override byte* GetMemoryPage(uint address) => (byte*)Sh4DreamcastRuntime.AddressSpace.RamBuffer + address;
    }

}
