using System.Buffers;
using System.Buffers.Binary;
using System.Runtime.CompilerServices;
using RetroMediaLab.Chips.CPU.Hitachi.SH2.Contracts;
using J = RetroMediaLab.Chips.Common.Dynarec.Jit;
using N = RetroMediaLab.Chips.CPU.Hitachi.SH2.Sh2GenericJitConstants;

namespace RetroMediaLab.Chips.CPU.Hitachi.SH2;

public partial class Sh2<TBus> where TBus : ISh2Bus
{
    private sealed unsafe partial class PortableFrontend
    {
        private static readonly J.MemoryLayout[] Layouts =
        [
            new(N.RegisterSpace, N.RegisterPageShift, N.RegisterPageShift, true),
            new(N.Space.Physical, N.PhysicalBits, N.ReadPageShift, true),
            new(N.Space.Cache, N.ReadPageShift, N.ReadPageShift, true),
            new(N.Space.Tags, N.ReadPageShift, N.ReadPageShift, true),
            new(N.Space.Valid, N.ReadPageShift, N.ReadPageShift, true),
            new(N.Space.Control, N.ReadPageShift, N.ReadPageShift, true),
            new(N.Space.CachePolicy, N.ReadPageShift, N.ReadPageShift, true),
            new(N.Space.Lru, N.ReadPageShift, N.ReadPageShift, true),
            new(N.Space.Pointers, N.PointerTableBits, N.ReadPageShift, true),
            new(N.Space.ShadowPointers, N.PointerTableBits, N.ReadPageShift, true),
            new(N.Space.MapControl, N.ReadPageShift, N.ReadPageShift, true),
            new(N.Space.MapPolicy, N.ReadPageShift, N.ReadPageShift, true),
        ];
        private sealed class PinnedReadView(ulong space, MemoryHandle handle)
        {
            internal readonly ulong Space = space;
            internal MemoryHandle Handle = handle;
            internal int MappedPages;
        }
        private readonly List<PinnedReadView> _readPins = [];
        private J.MemoryContext? _memoryContext;
        private Sh2NativeReadMap _adoptedMap;
        private Sh2NativeReadCache _adoptedCache;
        private nint[]? _shadowReadPointers;
        private byte[]? _physicalMapped;
        private bool _readViewsInstalled;

        public void AttachMemory(J.MemoryContext context)
        {
            if (_memoryContext is not null) throw new InvalidOperationException(N.MemoryError);
            _memoryContext = context;
            context.Map(N.RegisterSpace, 0, new J.FastPage
            {
                Host = _cpu.PortableRegisterPointer,
                Flags = J.PageFlags.Read | J.PageFlags.Write,
                ValidBytes = N.RegisterBytes, PhysicalSpace = N.RegisterSpace, PhysicalAddress = 0
            });
        }
        public void DetachMemory(J.MemoryContext context)
        {
            if (ReferenceEquals(_memoryContext, context)) _memoryContext = null;
        }
        private void PinReadView<T>(ulong space, ReadOnlyMemory<T> source, bool writable = false) where T : unmanaged
        {
            if (source.IsEmpty) throw new InvalidOperationException(N.MemoryError);
            J.MemoryContext context = _memoryContext ?? throw new InvalidOperationException(N.MemoryError);
            MemoryHandle handle = source.Pin();
            bool adopted = false;
            try
            {
                if (handle.Pointer == null) throw new InvalidOperationException(N.MemoryError);
                var view = new PinnedReadView(space, handle);
                _readPins.Add(view);
                adopted = true;
                int bytes = checked(source.Length * Unsafe.SizeOf<T>());
                int pages = checked((int)(((long)bytes + N.ReadPageBytes - 1) >> N.ReadPageShift));
                for (int page = 0; page < pages; page++)
                {
                    int offset = checked(page * N.ReadPageBytes);
                    // Adopt the slot before Map, so partial failures remain owned.
                    view.MappedPages = page + 1;
                    context.Map(space, (ulong)(uint)offset, new J.FastPage
                    {
                        Host = (nint)handle.Pointer + offset,
                        Flags = writable ? J.PageFlags.Read | J.PageFlags.Write : J.PageFlags.Read,
                        ValidBytes = checked((uint)Math.Min(N.ReadPageBytes, bytes - offset)),
                        PhysicalSpace = space, PhysicalAddress = (ulong)(uint)offset
                    });
                }
            }
            finally { if (!adopted) handle.Dispose(); }
        }
        private void PrepareReadViews()
        {
            Sh2NativeReadMap map = _cpu._useNativeMappedReads ? _cpu._nativeReadMap : default;
            Sh2NativeReadCache cache = _cpu._useNativeCachedReads ? _cpu._nativeReadCache : default;
            if (_readViewsInstalled && map.Equals(_adoptedMap) && cache.Equals(_adoptedCache)) return;
            ReleaseReadViews(unmap: true);
            _adoptedMap = map;
            _adoptedCache = cache;
            N.MemoryFlags flags = 0;
            try
            {
                if (!map.Pages.IsEmpty)
                {
                    if (map.Pages.Length < N.ReadPageCount || map.Control.IsEmpty != map.CachePolicy.IsEmpty ||
                        !map.Control.IsEmpty && (map.Control.Length < N.MinimumMapControlBytes || map.CachePolicy.Length < 1))
                        throw new InvalidOperationException(N.MemoryError);
                    _shadowReadPointers = GC.AllocateArray<nint>(N.ReadPageCount, pinned: true);
                    _physicalMapped = new byte[N.ReadPageCount];
                    PinReadView(N.Space.Pointers, map.Pages[..N.ReadPageCount]);
                    PinReadView<nint>(N.Space.ShadowPointers, _shadowReadPointers);
                    for (int page = 0; page < N.ReadPageCount; page++)
                        if (map.Pages.Span[page] != 0) RefreshReadPage((uint)page);
                    flags |= N.MemoryFlags.Mapped;
                    if (!map.Control.IsEmpty)
                    {
                        PinReadView(N.Space.MapControl, map.Control[..N.MinimumMapControlBytes]);
                        PinReadView(N.Space.MapPolicy, map.CachePolicy[..1]);
                        flags |= N.MemoryFlags.MapControl;
                    }
                }
                if (!cache.Cache.IsEmpty)
                {
                    if (cache.Cache.Length < N.CacheBytes || cache.Tags.Length < N.CacheLines ||
                        cache.Valid.Length < N.CacheLines || cache.Control.Length < N.CacheControlBytes ||
                        cache.Policy.Length < 1 || cache.Lru.Length < N.CacheSets)
                        throw new InvalidOperationException(N.MemoryError);
                    PinReadView(N.Space.Cache, cache.Cache[..N.CacheBytes]);
                    PinReadView(N.Space.Tags, cache.Tags[..N.CacheLines]);
                    PinReadView(N.Space.Valid, cache.Valid[..N.CacheLines]);
                    PinReadView(N.Space.Control, cache.Control[..N.CacheControlBytes]);
                    PinReadView(N.Space.CachePolicy, cache.Policy[..1]);
                    PinReadView<byte>(N.Space.Lru, cache.Lru[..N.CacheSets], writable: true);
                    flags |= N.MemoryFlags.Cached;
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
        private void RefreshReadPage(uint page)
        {
            if (page >= N.ReadPageCount || _shadowReadPointers is null || _physicalMapped is null)
                throw new InvalidOperationException(N.MemoryError);
            J.MemoryContext context = _memoryContext ?? throw new InvalidOperationException(N.MemoryError);
            nint pointer = _adoptedMap.Pages.Span[(int)page];
            ulong address = (ulong)page << N.ReadPageShift;
            if (pointer == 0)
            {
                context.Unmap(N.Space.Physical, address);
                _physicalMapped[(int)page] = 0;
            }
            else
            {
                _physicalMapped[(int)page] = 1;
                context.Map(N.Space.Physical, address, new J.FastPage
                {
                    Host = pointer, Flags = J.PageFlags.Read, ValidBytes = N.ReadPageBytes,
                    PhysicalSpace = N.Space.Physical, PhysicalAddress = address
                });
            }
            _shadowReadPointers[(int)page] = pointer;
        }
        private void ReleaseReadViews(bool unmap)
        {
            _cpu._portableMemoryFlags = 0;
            _readViewsInstalled = false;
            if (unmap && _memoryContext is { } context)
            {
                if (_physicalMapped is { } mapped)
                    for (int page = 0; page < mapped.Length; page++)
                        if (mapped[page] != 0)
                        {
                            context.Unmap(N.Space.Physical, (ulong)(uint)page << N.ReadPageShift);
                            mapped[page] = 0;
                        }
                foreach (PinnedReadView view in _readPins)
                    while (view.MappedPages != 0)
                    {
                        int page = view.MappedPages - 1;
                        context.Unmap(view.Space, (ulong)(uint)page << N.ReadPageShift);
                        view.MappedPages = page;
                    }
            }
            List<Exception>? errors = null;
            try
            {
                foreach (PinnedReadView view in _readPins)
                {
                    try { view.Handle.Dispose(); }
                    catch (Exception exception) { (errors ??= []).Add(exception); }
                }
            }
            finally
            {
                _readPins.Clear();
                _shadowReadPointers = null;
                _physicalMapped = null;
                _adoptedMap = default;
                _adoptedCache = default;
            }
            if (errors is not null) throw new AggregateException(N.MemoryError, errors);
        }
    }
}
