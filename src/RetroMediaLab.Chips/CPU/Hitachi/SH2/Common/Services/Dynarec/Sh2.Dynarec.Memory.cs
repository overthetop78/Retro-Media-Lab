using Contracts = RetroMediaLab.Chips.CPU.Hitachi.SH2.Contracts;
using System.Buffers;
using System.Runtime.CompilerServices;
using RetroMediaLab.Chips.CPU.Hitachi.SH2.Contracts;
using Dynarec = RetroMediaLab.Chips.Common.Dynarec.Dynarec;
using Sh2CompilationConstants = RetroMediaLab.Chips.CPU.Hitachi.SH2.Common.Sh2CompilationConstants;
namespace RetroMediaLab.Chips.CPU.Hitachi.SH2.Common;
internal partial class Sh2<TBus> where TBus : ISh2Bus
{
    private sealed unsafe partial class PortableFrontend
    {
        private static readonly Dynarec.MemorySpaceSpec[] Layouts =
        [
            new(Sh2CompilationConstants.Space.Words, Sh2CompilationConstants.DispatchAddressBits, Sh2CompilationConstants.WordPageShift),
            new(Sh2CompilationConstants.Space.Chains, Sh2CompilationConstants.ChainTableBits, Sh2CompilationConstants.ReadPageShift),
            new(Sh2CompilationConstants.Space.Physical, Sh2CompilationConstants.PhysicalBits, Sh2CompilationConstants.ReadPageShift),
            new(Sh2CompilationConstants.Space.Cache, Sh2CompilationConstants.ReadPageShift, Sh2CompilationConstants.ReadPageShift),
            new(Sh2CompilationConstants.Space.Tags, Sh2CompilationConstants.ReadPageShift, Sh2CompilationConstants.ReadPageShift),
            new(Sh2CompilationConstants.Space.Valid, Sh2CompilationConstants.ReadPageShift, Sh2CompilationConstants.ReadPageShift),
            new(Sh2CompilationConstants.Space.Control, Sh2CompilationConstants.ReadPageShift, Sh2CompilationConstants.ReadPageShift),
            new(Sh2CompilationConstants.Space.CachePolicy, Sh2CompilationConstants.ReadPageShift, Sh2CompilationConstants.ReadPageShift),
            new(Sh2CompilationConstants.Space.Lru, Sh2CompilationConstants.ReadPageShift, Sh2CompilationConstants.ReadPageShift),
            new(Sh2CompilationConstants.Space.Pointers, Sh2CompilationConstants.PointerTableBits, Sh2CompilationConstants.ReadPageShift),
            new(Sh2CompilationConstants.Space.ShadowPointers, Sh2CompilationConstants.PointerTableBits, Sh2CompilationConstants.ReadPageShift),
            new(Sh2CompilationConstants.Space.MapControl, Sh2CompilationConstants.ReadPageShift, Sh2CompilationConstants.ReadPageShift),
            new(Sh2CompilationConstants.Space.MapPolicy, Sh2CompilationConstants.ReadPageShift, Sh2CompilationConstants.ReadPageShift),
            new(Sh2CompilationConstants.OpcodeSpace, Sh2CompilationConstants.DispatchAddressBits, Sh2CompilationConstants.ReadPageShift)
        ];
        private sealed class PinnedReadView(ulong space, MemoryHandle handle, BorrowedMemory storage)
        {
            internal readonly ulong Space = space;
            internal MemoryHandle Handle = handle;
            internal readonly BorrowedMemory Storage = storage;
            internal int MappedPages;
        }
        private readonly List<PinnedReadView> _readPins = [];
        private readonly HashSet<uint> _wordPages = [];
        private ulong[]? _chains;
        private ReadOnlyMemory<byte> _chainSource;
        private uint _chainStart;
        private readonly Dictionary<uint, BorrowedMemory> _physicalViews = [];
        private readonly HashSet<uint> _pendingReadPages = [];
        private Sh2NativeReadMap _adoptedMap;
        private Sh2NativeReadCache _adoptedCache;
        private nint[]? _shadowReadPointers;
        private byte[]? _physicalMapped;
        private bool _readViewsInstalled;

        private void PinReadView<T>(ulong space, ReadOnlyMemory<T> source, bool writable = false) where T : unmanaged
        {
            if (source.IsEmpty) throw new InvalidOperationException(Sh2CompilationConstants.MemoryError);
            Dynarec.GuestMemory context = _memory ?? throw new InvalidOperationException(Sh2CompilationConstants.MemoryError);
            MemoryHandle handle = source.Pin();
            bool adopted = false;
            try
            {
                if (handle.Pointer == null) throw new InvalidOperationException(Sh2CompilationConstants.MemoryError);
                int bytes = checked(source.Length * Unsafe.SizeOf<T>());
                var view = new PinnedReadView(space, handle, new((nint)handle.Pointer, bytes));
                _readPins.Add(view);
                adopted = true;
                int pages = checked((int)(((long)bytes + Sh2CompilationConstants.ReadPageBytes - 1) >> Sh2CompilationConstants.ReadPageShift));
                for (int page = 0; page < pages; page++)
                {
                    int offset = checked(page * Sh2CompilationConstants.ReadPageBytes);
                    view.MappedPages = page + 1;
                    Memory<byte> slice = view.Storage.Memory.Slice(offset,
                        Math.Min(Sh2CompilationConstants.ReadPageBytes, bytes - offset));
                    if (writable) context.MapRam(space, (ulong)(uint)offset, slice);
                    else context.MapRom(space, (ulong)(uint)offset, slice);
                }
            }
            finally { if (!adopted) handle.Dispose(); }
        }

        private Sh2CompilationConstants.MemoryFlags MapWordRegions(ReadOnlySpan<Sh2WordReadRegion> regions)
        {
            const int pageSize = Sh2CompilationConstants.WordPageBytes;
            Sh2CompilationConstants.MemoryFlags flags = 0;
            foreach (Sh2WordReadRegion region in regions)
            {
                if ((region.Start & (pageSize - 1)) != 0 || region.Memory.IsEmpty ||
                    (region.Memory.Length & 1) != 0 ||
                    (ulong)region.Start + (uint)region.Memory.Length > (ulong)uint.MaxValue + 1)
                    throw new InvalidOperationException(Sh2CompilationConstants.MemoryError);
                Memory<byte> ram = region.WritableMemory;
                if (!ram.IsEmpty) flags |= Sh2CompilationConstants.MemoryFlags.WordWrites;
                for (int offset = 0; offset < region.Memory.Length;)
                {
                    uint address = region.Start + (uint)offset;
                    if (!_wordPages.Add(address)) throw new InvalidOperationException(Sh2CompilationConstants.MemoryError);
                    int count = Math.Min(pageSize, region.Memory.Length - offset);
                    if (ram.IsEmpty)
                        _memory!.MapRom(Sh2CompilationConstants.Space.Words, address, region.Memory.Slice(offset, count));
                    else
                        _memory!.MapRam(Sh2CompilationConstants.Space.Words, address, ram.Slice(offset, count));
                    offset += count;
                }
            }
            return flags;
        }

        private void PrepareReadViews()
        {
            Sh2NativeReadMap map = _cpu._useNativeMappedReads ? _cpu._nativeReadMap : default;
            Sh2NativeReadCache cache = _cpu._useNativeCachedReads ? _cpu._nativeReadCache : default;
            if (_readViewsInstalled && map.Equals(_adoptedMap) && cache.Equals(_adoptedCache)) return;
            ReleaseReadViews(unmap: true);
            _adoptedMap = map;
            _adoptedCache = cache;
            Sh2CompilationConstants.MemoryFlags flags = 0;
            try
            {
                if (!map.WordRegions.IsEmpty) flags |= MapWordRegions(map.WordRegions.Span);
                if (!map.WordRegions.IsEmpty && map.StableInstructionWindows && _cpu._deferClockUpdates
                    && _cpu._readWaitBus is null && BitConverter.IsLittleEndian)
                {
                    _chains = new ulong[Sh2CompilationConstants.ChainWordCount];
                    PinReadView<ulong>(Sh2CompilationConstants.Space.Chains, _chains);
                }
                if (!map.Pages.IsEmpty)
                {
                    if (map.Pages.Length < Sh2CompilationConstants.ReadPageCount || map.Control.IsEmpty != map.CachePolicy.IsEmpty ||
                        !map.Control.IsEmpty && (map.Control.Length < Sh2CompilationConstants.MinimumMapControlBytes || map.CachePolicy.Length < 1))
                        throw new InvalidOperationException(Sh2CompilationConstants.MemoryError);
                    _shadowReadPointers = GC.AllocateArray<nint>(Sh2CompilationConstants.ReadPageCount, pinned: true);
                    _physicalMapped = new byte[Sh2CompilationConstants.ReadPageCount];
                    PinReadView(Sh2CompilationConstants.Space.Pointers, map.Pages[..Sh2CompilationConstants.ReadPageCount]);
                    PinReadView<nint>(Sh2CompilationConstants.Space.ShadowPointers, _shadowReadPointers);
                    for (int page = 0; page < Sh2CompilationConstants.ReadPageCount; page++)
                        if (map.Pages.Span[page] != 0) RefreshReadPage((uint)page);
                    flags |= Sh2CompilationConstants.MemoryFlags.Mapped;
                    if (!map.Control.IsEmpty)
                    {
                        PinReadView(Sh2CompilationConstants.Space.MapControl, map.Control[..Sh2CompilationConstants.MinimumMapControlBytes]);
                        PinReadView(Sh2CompilationConstants.Space.MapPolicy, map.CachePolicy[..1]);
                        flags |= Sh2CompilationConstants.MemoryFlags.MapControl;
                    }
                }
                if (!cache.Cache.IsEmpty)
                {
                    if (cache.Cache.Length < Sh2CompilationConstants.CacheBytes || cache.Tags.Length < Sh2CompilationConstants.CacheLines ||
                        cache.Valid.Length < Sh2CompilationConstants.CacheLines || cache.Control.Length < Sh2CompilationConstants.CacheControlBytes ||
                        cache.Policy.Length < 1 || cache.Lru.Length < Sh2CompilationConstants.CacheSets)
                        throw new InvalidOperationException(Sh2CompilationConstants.MemoryError);
                    PinReadView(Sh2CompilationConstants.Space.Cache, cache.Cache[..Sh2CompilationConstants.CacheBytes]);
                    PinReadView(Sh2CompilationConstants.Space.Tags, cache.Tags[..Sh2CompilationConstants.CacheLines]);
                    PinReadView(Sh2CompilationConstants.Space.Valid, cache.Valid[..Sh2CompilationConstants.CacheLines]);
                    PinReadView(Sh2CompilationConstants.Space.Control, cache.Control[..Sh2CompilationConstants.CacheControlBytes]);
                    PinReadView(Sh2CompilationConstants.Space.CachePolicy, cache.Policy[..1]);
                    PinReadView<byte>(Sh2CompilationConstants.Space.Lru, cache.Lru[..Sh2CompilationConstants.CacheSets], writable: true);
                    flags |= Sh2CompilationConstants.MemoryFlags.Cached;
                }
                _cpu._portableMemoryFlags = (uint)flags;
                _readViewsInstalled = true;
            }
            finally
            {
                // On failure retain pins until a safe retry or engine closure.
                if (!_readViewsInstalled) _cpu._portableMemoryFlags = 0;
            }
        }
        private void RequestReadPageRefresh(uint page)
        {
            if (page >= Sh2CompilationConstants.ReadPageCount)
                throw new InvalidOperationException(Sh2CompilationConstants.MemoryError);
            _pendingReadPages.Add(page);
        }
        private void ApplyReadPageRefreshes()
        {
            foreach (uint page in _pendingReadPages) RefreshReadPage(page);
            _pendingReadPages.Clear();
        }
        private void RefreshReadPage(uint page)
        {
            if (page >= Sh2CompilationConstants.ReadPageCount || _shadowReadPointers is null || _physicalMapped is null)
                throw new InvalidOperationException(Sh2CompilationConstants.MemoryError);
            Dynarec.GuestMemory context = _memory ?? throw new InvalidOperationException(Sh2CompilationConstants.MemoryError);
            nint pointer = _adoptedMap.Pages.Span[(int)page];
            ulong address = (ulong)page << Sh2CompilationConstants.ReadPageShift;
            _physicalViews.TryGetValue(page, out BorrowedMemory? previous);
            if (pointer == 0)
            {
                context.Unmap(Sh2CompilationConstants.Space.Physical, address);
                _physicalMapped[(int)page] = 0;
                _physicalViews.Remove(page);
                ((IDisposable?)previous)?.Dispose();
            }
            else
            {
                var storage = new BorrowedMemory(pointer, Sh2CompilationConstants.ReadPageBytes);
                bool adopted = false;
                try
                {
                    // Record ownership before mapping so a partial failure is retained.
                    _physicalViews[page] = storage;
                    adopted = true;
                    _physicalMapped[(int)page] = 1;
                    context.MapRom(Sh2CompilationConstants.Space.Physical, address, storage.Memory);
                }
                finally
                {
                    if (!adopted) ((IDisposable)storage).Dispose();
                    ((IDisposable?)previous)?.Dispose();
                }
            }
            _shadowReadPointers[(int)page] = pointer;
        }
        private void ReleaseReadViews(bool unmap)
        {
            _cpu._chainEnabled = 0;
            _chainSource = default;
            _chains = null;
            _cpu._portableMemoryFlags = 0;
            _readViewsInstalled = false;
            if (unmap && _memory is { } context)
            {
                foreach (uint address in _wordPages)
                    context.Unmap(Sh2CompilationConstants.Space.Words, address);
                if (_physicalMapped is { } mapped)
                    for (int page = 0; page < mapped.Length; page++)
                        if (mapped[page] != 0)
                        {
                            context.Unmap(Sh2CompilationConstants.Space.Physical, (ulong)(uint)page << Sh2CompilationConstants.ReadPageShift);
                            mapped[page] = 0;
                        }
                foreach (PinnedReadView view in _readPins)
                    while (view.MappedPages != 0)
                    {
                        int page = view.MappedPages - 1;
                        context.Unmap(view.Space, (ulong)(uint)page << Sh2CompilationConstants.ReadPageShift);
                        view.MappedPages = page;
                    }
            }
            List<Exception>? errors = null;
            try
            {
                foreach (PinnedReadView view in _readPins)
                {
                    try { view.Handle.Dispose(); }
                    catch (Exception error) { (errors ??= []).Add(error); }
                    finally { ((IDisposable)view.Storage).Dispose(); }
                }
                foreach (BorrowedMemory storage in _physicalViews.Values)
                    ((IDisposable)storage).Dispose();
            }
            finally
            {
                _readPins.Clear();
                _wordPages.Clear();
                _physicalViews.Clear();
                _pendingReadPages.Clear();
                _shadowReadPointers = null;
                _physicalMapped = null;
                _adoptedMap = default;
                _adoptedCache = default;
            }
            if (errors is not null) throw new AggregateException(Sh2CompilationConstants.MemoryError, errors);
        }
        // The supplier owns the memory; these views never free its storage.
        private sealed class BorrowedMemory : MemoryManager<byte>
        {
            private nint _address;
            private readonly int _length;
            internal BorrowedMemory(nint address, int length)
            {
                if (address == 0 || length <= 0) throw new InvalidOperationException(Sh2CompilationConstants.MemoryError);
                _address = address; _length = length;
            }
            public override Span<byte> GetSpan()
            {
                ObjectDisposedException.ThrowIf(_address == 0, this);
                return new((void*)_address, _length);
            }
            public override MemoryHandle Pin(int elementIndex = 0)
            {
                ObjectDisposedException.ThrowIf(_address == 0, this);
                if ((uint)elementIndex > (uint)_length) throw new ArgumentOutOfRangeException(nameof(elementIndex));
                return new((byte*)_address + elementIndex);
            }
            public override void Unpin() { }
            protected override void Dispose(bool disposing) => _address = 0;
        }
    }
}
