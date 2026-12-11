using RetroMediaLab.Chips.Audio.Yamaha.AICA;
using RetroMediaLab.Chips.Video.NEC.PowerVr2;

namespace RetroMediaLab.Chips.CPU.Hitachi.SH4;

public static unsafe partial class Sh4MemoryWatch
{
    public abstract class Watcher
    {
        private bool _started;
        private Dictionary<uint, Page> _pages = [];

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
                    ProtectMemory(offset, PageSize);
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
            offset &= ~PageMask;
            ref Page? page = ref System.Runtime.InteropServices.CollectionsMarshal.GetValueRefOrAddDefault(_pages, offset, out bool exists);
            if (exists)
                return true;
            page = new Page();
            new ReadOnlySpan<byte>(GetMemoryPage(offset), (int)PageSize).CopyTo(page.Data);
            UnprotectMemory(offset, PageSize);
            return true;
        }

        public void GetPages(ref Dictionary<uint, Page> other)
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
