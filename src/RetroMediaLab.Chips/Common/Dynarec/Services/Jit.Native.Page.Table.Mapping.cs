namespace RetroMediaLab.Chips.Common.Dynarec;

internal static partial class Jit
{
    internal sealed unsafe partial class NativePageTable
    {
        internal void PublishPage(ulong address, FastPage value)
        {
            ValidatePage(address, value);
            if (!Locate(address, create: false, out Node? leaf, out int index))
                throw new InvalidOperationException(IrErrors.MemoryLayout);
            FastPage* page = (FastPage*)leaf!.Address + index;
            int mapped = page->Host == 0 ? checked(leaf.Mapped + 1) : leaf.Mapped;
            Volatile.Write(ref page->Host, 0);
            page->Flags = value.Flags;
            page->ValidBytes = value.ValidBytes;
            page->PhysicalSpace = value.PhysicalSpace;
            page->PhysicalAddress = value.PhysicalAddress;
            leaf.Mapped = mapped;
            Volatile.Write(ref page->Host, value.Host);
        }

        internal void ValidatePage(ulong address, FastPage value)
        {
            ObjectDisposedException.ThrowIf(_disposed, this);
            const PageFlags known = PageFlags.Read | PageFlags.Write | PageFlags.Observed;
            if ((address & Layout.PageMask) != 0 || !Layout.Contains(address) ||
                value.Host == 0 || value.ValidBytes == 0 || value.ValidBytes > Layout.PageBytes ||
                (value.Flags & ~known) != 0)
                throw new ArgumentException(IrErrors.MemoryLayout);
            new Dependency(Layout.Space, address, value.ValidBytes).Validate();
            ulong last = checked(address + (value.ValidBytes - 1UL));
            if (!Layout.Contains(last))
                throw new ArgumentException(IrErrors.MemoryLayout);
            new Dependency(value.PhysicalSpace, value.PhysicalAddress, value.ValidBytes).Validate();
            nuint host = unchecked((nuint)value.Host);
            if ((nuint)(value.ValidBytes - 1) > nuint.MaxValue - host)
                throw new ArgumentException(IrErrors.MemoryLayout);
        }

        internal void UnmapPage(ulong address)
        {
            ObjectDisposedException.ThrowIf(_disposed, this);
            if ((address & Layout.PageMask) != 0 || !Layout.Contains(address))
                throw new ArgumentOutOfRangeException(nameof(address));
            if (Locate(address, create: false, out Node? leaf, out int index))
            {
                FastPage* page = (FastPage*)leaf!.Address + index;
                if (page->Host != 0)
                {
                    Volatile.Write(ref page->Host, 0);
                    page->Flags = PageFlags.None;
                    page->ValidBytes = 0;
                    page->PhysicalSpace = 0;
                    page->PhysicalAddress = 0;
                    leaf.Mapped--;
                }
            }
            PruneEmptyPath(address);
        }

        internal void PruneEmptyPath(ulong address)
        {
            if (_disposed || Layout.Flat || !Layout.Contains(address))
                return;
            Prune(_root, Layout.Levels - 1, address);
        }

        private void Prune(Node node, int level, ulong address)
        {
            if (level == 0)
                return;
            int slot = RadixIndex(address, level);
            if (!node.Children!.TryGetValue(slot, out Node? child))
                return;
            Prune(child, level - 1, address);
            if (child.Count == 0)
            {
                ((nint*)node.Address)[slot] = 0;
                node.Children.Remove(slot);
                child.Dispose();
            }
        }
    }
}
