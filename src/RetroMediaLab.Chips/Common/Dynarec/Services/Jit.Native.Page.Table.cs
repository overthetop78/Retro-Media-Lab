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
