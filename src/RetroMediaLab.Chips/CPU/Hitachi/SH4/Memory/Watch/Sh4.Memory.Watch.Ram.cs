
namespace RetroMediaLab.Chips.CPU.Hitachi.SH4;

internal sealed unsafe partial class Sh4MemoryWatch
{
    internal sealed class RamWatcher(Sh4AddressSpace memory) : Sh4Machine.MemoryWatcher
    {
        private Sh4BlockManager BlockManager => memory.Recompiler?.BlockManager
            ?? throw new InvalidOperationException(Sh4CompilationConstants.StateError);

        protected override void ProtectMemory(uint address, uint size)
        {
            BlockManager.LockPage(address, Math.Min(memory.RamSize - address, size) & ~PageMask);
        }

        protected override void UnprotectMemory(uint address, uint size)
        {
            BlockManager.UnlockPage(address, Math.Min(memory.RamSize - address, size) & ~PageMask);
        }

        protected override uint GetMemoryOffset(nuint pointer) => BlockManager.GetRamOffset(pointer);

        protected override byte* GetMemoryPage(uint address) => (byte*)memory.RamBuffer + address;
    }

}
