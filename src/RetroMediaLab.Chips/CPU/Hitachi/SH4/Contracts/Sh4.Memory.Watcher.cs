
namespace RetroMediaLab.Chips.CPU.Hitachi.SH4;

public sealed unsafe partial class Sh4Machine
{
    private static uint WatchPageSize => (uint)Environment.SystemPageSize;
    private static uint WatchPageMask => WatchPageSize - 1;

    public abstract class MemoryWatcher
    {
        private bool _started;
        private Dictionary<uint, MemoryWatchPage> _pages = [];

        public void Protect()
        {
            if (!_started)
            {
                ProtectMemory(0, uint.MaxValue);
                _started = true;
            }
            else
            {
                foreach (uint offset in _pages.Keys)
                    ProtectMemory(offset, WatchPageSize);
            }
        }

        public void Unprotect()
        {
            UnprotectMemory(0, uint.MaxValue);
        }

        public void Reset()
        {
            _started = false;
            _pages.Clear();
        }

        public bool Hit(nuint address)
        {
            uint offset = GetMemoryOffset(address);
            if (offset == uint.MaxValue)
                return false;
            offset &= ~WatchPageMask;
            ref MemoryWatchPage? page = ref System.Runtime.InteropServices.CollectionsMarshal.GetValueRefOrAddDefault(_pages, offset, out bool exists);
            if (exists)
                return true;
            page = new MemoryWatchPage();
            new ReadOnlySpan<byte>(GetMemoryPage(offset), (int)WatchPageSize).CopyTo(page.Data);
            UnprotectMemory(offset, WatchPageSize);
            return true;
        }

        public void GetPages(ref Dictionary<uint, MemoryWatchPage> other)
        {
            (_pages, other) = (other, _pages);
            _pages = [];
        }

        protected abstract void ProtectMemory(uint address, uint size);

        protected abstract void UnprotectMemory(uint address, uint size);

        protected abstract uint GetMemoryOffset(nuint pointer);

        protected abstract byte* GetMemoryPage(uint address);
    }

}
