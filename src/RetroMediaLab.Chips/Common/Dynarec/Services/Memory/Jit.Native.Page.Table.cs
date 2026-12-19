using System.Runtime.InteropServices;

namespace RetroMediaLab.Chips.Common.Dynarec;

internal static partial class Jit
{
    internal sealed unsafe partial class NativePageTable : IDisposable
    {
        private sealed class Node : IDisposable
        {
            internal nint Address { get; private set; }
            internal readonly bool Leaf;
            internal readonly Dictionary<int, Node>? Children;
            internal int Mapped;
            internal int Count => Leaf ? Mapped : Children!.Count;

            internal Node(bool leaf, int entries)
            {
                Leaf = leaf;
                Children = leaf ? null : [];
                nuint bytes = checked((nuint)entries *
                    (nuint)(leaf ? MemoryConstants.DescriptorBytes : IntPtr.Size));
                Address = (nint)NativeMemory.AllocZeroed(bytes);
                if (Address == 0)
                    throw new OutOfMemoryException();
            }

            public void Dispose()
            {
                if (Address == 0)
                    return;
                if (Children is not null)
                {
                    foreach (Node child in Children.Values)
                        child.Dispose();
                    Children.Clear();
                }
                NativeMemory.Free((void*)Address);
                Address = 0;
                Mapped = 0;
            }
        }

        internal MemoryLayout Layout { get; }
        private readonly Node _root;
        private bool _disposed;
        internal nint Root
        {
            get
            {
                ObjectDisposedException.ThrowIf(_disposed, this);
                return _root.Address;
            }
        }

        internal NativePageTable(MemoryLayout layout)
        {
            layout.Validate();
            Layout = layout;
            bool leaf = layout.Flat || layout.Levels == 1;
            _root = new Node(leaf, layout.Flat ? layout.FlatEntries : MemoryConstants.RadixEntries);
        }

        internal FastPage* GetPage(ulong address)
            => Locate(address, create: false, out Node? leaf, out int index)
                ? (FastPage*)leaf!.Address + index : null;

        internal FastPage* EnsurePage(ulong address)
        {
            try
            {
                if (!Locate(address, create: true, out Node? leaf, out int index))
                    throw new ArgumentOutOfRangeException(nameof(address));
                return (FastPage*)leaf!.Address + index;
            }
            catch
            {
                PruneEmptyPath(address);
                throw;
            }
        }

        private bool Locate(ulong address, bool create, out Node? leaf, out int index)
        {
            ObjectDisposedException.ThrowIf(_disposed, this);
            leaf = null;
            index = 0;
            if (!Layout.Contains(address))
                return false;
            if (Layout.Flat)
            {
                leaf = _root;
                index = checked((int)(address >> Layout.PageShift));
                return true;
            }

            Node node = _root;
            for (int level = Layout.Levels - 1; level > 0; level--)
            {
                int slot = RadixIndex(address, level);
                if (!node.Children!.TryGetValue(slot, out Node? child))
                {
                    if (!create)
                        return false;
                    child = new Node(level == 1, MemoryConstants.RadixEntries);
                    try
                    {
                        node.Children.Add(slot, child);
                    }
                    catch
                    {
                        child.Dispose();
                        throw;
                    }
                    ((nint*)node.Address)[slot] = child.Address;
                }
                node = child;
            }
            leaf = node;
            index = RadixIndex(address, 0);
            return true;
        }

        private int RadixIndex(ulong address, int level)
            => (int)((address >> (Layout.PageShift + level * MemoryConstants.RadixBits)) &
                MemoryConstants.RadixMask);

        public void Dispose()
        {
            if (_disposed)
                return;
            _disposed = true;
            _root.Dispose();
        }
    }
}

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
