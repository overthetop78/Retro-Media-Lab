using System.Runtime.InteropServices;
using System.Numerics;

namespace RetroMediaLab.Chips.Common.Dynarec;

internal static partial class Jit
{
    internal sealed unsafe partial class NativeMemoryKernel : SafeHandle
    {
        internal void ValidateOwnershipTransfer()
            => ObjectDisposedException.ThrowIf(IsClosed, this);
        internal void TransferOwner(int thread) => _ownerThread = thread;

        private readonly object _instance;
        private int _ownerThread;
        private readonly int _codePageShift;
        private readonly MemoryLayout[] _layouts;
        private readonly NativePageTable?[] _tables;
        private readonly Dictionary<ulong, int> _spaces = [];
        private DependencyIndex? _index;

        internal NativeMemoryKernel(object instance, ReadOnlySpan<MemoryLayout> layouts,
            int ownerThread, int codePageShift) : base(0, ownsHandle: true)
        {
            ArgumentNullException.ThrowIfNull(instance);
            if (ownerThread != Environment.CurrentManagedThreadId ||
                (uint)codePageShift >= MemoryConstants.AddressBits)
                throw new ArgumentException(IrErrors.MemoryLayout);
            _ownerThread = ownerThread;
            _codePageShift = codePageShift;
            _instance = instance;
            _layouts = layouts.ToArray();
            _tables = new NativePageTable?[_layouts.Length];
            for (int position = 0; position < _layouts.Length; position++)
            {
                _layouts[position].Validate();
                _spaces.Add(_layouts[position].Space, position);
            }
            nuint bytes = checked((nuint)Math.Max(1, _layouts.Length) * (nuint)IntPtr.Size);
            void* roots = NativeMemory.AllocZeroed(bytes);
            if (roots == null)
                throw new OutOfMemoryException();
            SetHandle((nint)roots);
            try
            {
                for (int position = 0; position < _layouts.Length; position++)
                {
                    var table = new NativePageTable(_layouts[position]);
                    _tables[position] = table;
                    ((nint*)handle)[position] = table.Root;
                }
            }
            catch
            {
                Dispose();
                throw;
            }
        }

        public override bool IsInvalid => handle == 0;
        internal ReadOnlySpan<MemoryLayout> Layouts => _layouts;
        internal nint RootTable
        {
            get
            {
                EnsureOwner();
                return handle;
            }
        }

        internal void AttachIndex(DependencyIndex index)
        {
            EnsureOwner();
            ArgumentNullException.ThrowIfNull(index);
            if (_index is not null || !index.BelongsTo(_instance) || index.PageShift != _codePageShift)
                throw new InvalidOperationException(IrErrors.MemoryLayout);
            _index = index;
        }

        private DependencyIndex Index
            => _index ?? throw new InvalidOperationException(IrErrors.MemoryLayout);

        private NativePageTable Table(ulong space)
        {
            if (!_spaces.TryGetValue(space, out int position))
                throw new ArgumentOutOfRangeException(nameof(space));
            return _tables[position] ?? throw new InvalidOperationException(IrErrors.MemoryLayout);
        }

        private void EnsureOwner()
        {
            ObjectDisposedException.ThrowIf(IsClosed, this);
            if (Environment.CurrentManagedThreadId != _ownerThread)
                throw new InvalidOperationException(IrErrors.Link);
        }

        protected override bool ReleaseHandle()
        {
            try
            {
                _mappings.Clear();
                _physicalAliases.Clear();
                foreach (NativePageTable? table in _tables)
                    table?.Dispose();
            }
            finally
            {
                NativeMemory.Free((void*)handle);
                handle = 0;
            }
            return true;
        }
    }
}

internal static partial class Jit
{
    internal sealed unsafe partial class NativeMemoryKernel
    {
        private bool _directAccess;

        internal bool TryRead(Access access, ulong address, out Slot value)
        {
            EnsureOwner();
            if (_mappingChange)
                throw new InvalidOperationException(IrErrors.MemoryLayout);
            ValidateAccess(access, write: false);
            if (!Resolve(access, address, write: false, out nint host, out _, out _))
            {
                value = default;
                return false;
            }
            value = MemoryValueCodec.Decode(new ReadOnlySpan<byte>((void*)host, access.Bytes), access);
            return true;
        }

        internal bool TryWrite(Access access, ulong address, Slot value,
            Action<BlockBinding> onRetired)
        {
            EnsureOwner();
            ArgumentNullException.ThrowIfNull(onRetired);
            if (_mappingChange || _directAccess)
                throw new InvalidOperationException(IrErrors.MemoryLayout);
            ValidateAccess(access, write: true);
            DependencyIndex index = Index;
            if (!Resolve(access, address, write: true, out nint host,
                out Dependency physical, out bool observed))
                return false;

            Span<byte> storage = stackalloc byte[AllocationConstants.SlotBytes];
            Span<byte> bytes = storage.Slice(0, access.Bytes);
            MemoryValueCodec.Encode(value, access, bytes);
            _directAccess = true;
            try
            {
                if (observed)
                    index.BeforeWrite(physical, onRetired);
                bytes.CopyTo(new Span<byte>((void*)host, access.Bytes));
                return true;
            }
            finally
            {
                _directAccess = false;
            }
        }

        internal void BeforePhysicalWrite(Dependency physical, Action<BlockBinding> onRetired)
        {
            EnsureOwner();
            if (_mappingChange || _directAccess)
                throw new InvalidOperationException(IrErrors.MemoryLayout);
            _directAccess = true;
            try
            {
                Index.BeforeWrite(physical, onRetired);
            }
            finally
            {
                _directAccess = false;
            }
        }

        private bool Resolve(Access access, ulong address, bool write,
            out nint host, out Dependency physical, out bool observed)
        {
            host = 0;
            physical = default;
            observed = false;
            NativePageTable table = Table(access.Space);
            MemoryLayout layout = table.Layout;
            if (!layout.Contains(address) ||
                (address & (uint)(access.Alignment - 1)) != 0 ||
                (ulong)(access.Bytes - 1) > ulong.MaxValue - address ||
                !layout.Contains(address + (ulong)(access.Bytes - 1)))
                return false;
            ulong offset = address & layout.PageMask;
            if ((ulong)access.Bytes > layout.PageBytes - offset)
                return false;
            FastPage* page = table.GetPage(address);
            if (page == null || page->Host == 0 ||
                (page->Flags & (write ? PageFlags.Write : PageFlags.Read)) == 0 ||
                offset > page->ValidBytes || (ulong)access.Bytes > page->ValidBytes - offset)
                return false;

            host = unchecked((nint)(unchecked((nuint)page->Host) + (nuint)offset));
            physical = new Dependency(page->PhysicalSpace,
                checked(page->PhysicalAddress + offset), checked((ulong)access.Bytes));
            observed = (page->Flags & PageFlags.Observed) != 0;
            return true;
        }

        private static void ValidateAccess(Access access, bool write)
        {
            if (access.Bytes is not (1 or 2 or 4 or 8 or AllocationConstants.SlotBytes) ||
                access.Alignment <= 0 || access.Alignment > access.Bytes ||
                !BitOperations.IsPow2((uint)access.Alignment) ||
                (uint)access.Order > (uint)ByteOrder.Big ||
                (access.SignExtend && (write || access.Bytes >= sizeof(uint))))
                throw new ArgumentException(IrErrors.Access);
        }
    }
}

internal static partial class Jit
{
    internal sealed unsafe partial class NativeMemoryKernel
    {
        private readonly record struct MappingKey(ulong Space, ulong Address);
        private sealed class Alias(FastPage value, nint descriptor, CodePage[] pages)
        {
            internal readonly FastPage Value = value;
            internal readonly nint Descriptor = descriptor;
            internal readonly CodePage[] Pages = pages;
            internal int Observed;
            internal bool Published;
        }

        private readonly Dictionary<MappingKey, Alias> _mappings = [];
        private readonly Dictionary<CodePage, HashSet<Alias>> _physicalAliases = [];
        private bool _mappingChange;

        internal void ObservationChanged(CodePage page, bool observed)
        {
            EnsureOwner();
            if (!_physicalAliases.TryGetValue(page, out HashSet<Alias>? aliases))
                return;
            foreach (Alias alias in aliases)
            {
                alias.Observed = checked(alias.Observed + (observed ? 1 : -1));
                if ((uint)alias.Observed > (uint)alias.Pages.Length)
                    throw new InvalidOperationException(IrErrors.MemoryLayout);
                if (!alias.Published)
                    continue;
                FastPage* descriptor = (FastPage*)alias.Descriptor;
                PageFlags flags = alias.Value.Flags;
                if (alias.Observed != 0)
                    flags |= PageFlags.Observed;
                descriptor->Flags = flags;
            }
        }

        private CodePage[] AliasPages(FastPage value)
        {
            new Dependency(value.PhysicalSpace, value.PhysicalAddress, value.ValidBytes).Validate();
            ulong first = value.PhysicalAddress >> _codePageShift;
            ulong last = checked(value.PhysicalAddress + (value.ValidBytes - 1UL)) >> _codePageShift;
            int count = checked((int)(last - first + 1));
            var pages = new CodePage[count];
            for (int position = 0; position < pages.Length; position++)
                pages[position] = new CodePage(value.PhysicalSpace, first + (ulong)position);
            return pages;
        }

        private void RegisterAlias(Alias alias)
        {
            try
            {
                foreach (CodePage page in alias.Pages)
                {
                    if (Index.IsObserved(page.Space, page.Number << _codePageShift))
                        alias.Observed++;
                    if (!_physicalAliases.TryGetValue(page, out HashSet<Alias>? aliases))
                    {
                        aliases = [];
                        _physicalAliases.Add(page, aliases);
                    }
                    aliases.Add(alias);
                }
            }
            catch
            {
                UnregisterAlias(alias);
                throw;
            }
        }

        private void UnregisterAlias(Alias alias)
        {
            alias.Published = false;
            foreach (CodePage page in alias.Pages)
            {
                if (!_physicalAliases.TryGetValue(page, out HashSet<Alias>? aliases))
                    continue;
                aliases.Remove(alias);
                if (aliases.Count == 0)
                    _physicalAliases.Remove(page);
            }
        }
    }
}

internal static partial class Jit
{
    internal sealed unsafe partial class NativeMemoryKernel
    {
        internal void Map(ulong space, ulong address, FastPage value,
            Action<BlockBinding> onRetired)
        {
            EnsureOwner();
            ArgumentNullException.ThrowIfNull(onRetired);
            if (_mappingChange || _directAccess || (value.Flags & PageFlags.Observed) != 0)
                throw new InvalidOperationException(IrErrors.MemoryLayout);
            DependencyIndex index = Index;
            NativePageTable table = Table(space);
            table.ValidatePage(address, value);
            var key = new MappingKey(space, address);
            _mappings.TryGetValue(key, out Alias? old);
            CodePage[] pages = AliasPages(value);
            _mappings.EnsureCapacity(checked(_mappings.Count + 1));
            _mappingChange = true;
            Alias? alias = null;
            bool published = false;
            try
            {
                FastPage* descriptor = table.EnsurePage(address);
                alias = new Alias(value, (nint)descriptor, pages);
                RegisterAlias(alias);
                index.BeforeWrite(new Dependency(space, address, table.Layout.PageBytes), onRetired);
                if (old is not null &&
                    (old.Value.PhysicalSpace != space || old.Value.PhysicalAddress != address))
                {
                    index.BeforeWrite(new Dependency(old.Value.PhysicalSpace,
                        old.Value.PhysicalAddress, old.Value.ValidBytes), onRetired);
                }
                if (alias.Observed != 0)
                    value.Flags |= PageFlags.Observed;
                table.PublishPage(address, value);
                published = true;
                alias.Published = true;
                _mappings[key] = alias;
                if (old is not null)
                    UnregisterAlias(old);
            }
            catch
            {
                if (!published)
                {
                    if (alias is not null)
                        UnregisterAlias(alias);
                    table.PruneEmptyPath(address);
                }
                throw;
            }
            finally
            {
                _mappingChange = false;
            }
        }

        internal void Unmap(ulong space, ulong address, Action<BlockBinding> onRetired)
        {
            EnsureOwner();
            ArgumentNullException.ThrowIfNull(onRetired);
            if (_mappingChange || _directAccess)
                throw new InvalidOperationException(IrErrors.MemoryLayout);
            DependencyIndex index = Index;
            NativePageTable table = Table(space);
            if (!table.Layout.Contains(address) || (address & table.Layout.PageMask) != 0)
                throw new ArgumentOutOfRangeException(nameof(address));
            var key = new MappingKey(space, address);
            if (!_mappings.TryGetValue(key, out Alias? alias))
            {
                FastPage* existing = table.GetPage(address);
                if (existing != null && existing->Host != 0)
                    throw new InvalidOperationException(IrErrors.MemoryLayout);
                table.UnmapPage(address);
                return;
            }

            _mappingChange = true;
            try
            {
                index.BeforeWrite(new Dependency(space, address, table.Layout.PageBytes), onRetired);
                if (alias.Value.PhysicalSpace != space || alias.Value.PhysicalAddress != address)
                {
                    index.BeforeWrite(new Dependency(alias.Value.PhysicalSpace,
                        alias.Value.PhysicalAddress, alias.Value.ValidBytes), onRetired);
                }
                _mappings.Remove(key);
                UnregisterAlias(alias);
                table.UnmapPage(address);
            }
            finally
            {
                _mappingChange = false;
            }
        }
    }
}
