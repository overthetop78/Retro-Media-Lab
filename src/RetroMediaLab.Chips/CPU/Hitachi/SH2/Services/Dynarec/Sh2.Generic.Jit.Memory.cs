using System.Buffers;
using System.Buffers.Binary;
using System.Runtime.CompilerServices;
using RetroMediaLab.Chips.CPU.Hitachi.SH2.Contracts;
using DynarecApi = RetroMediaLab.Chips.Common.Dynarec.Jit;
using Sh2GenericJitConstants = RetroMediaLab.Chips.CPU.Hitachi.SH2.Sh2GenericJitConstants;

namespace RetroMediaLab.Chips.CPU.Hitachi.SH2;

public partial class Sh2<TBus> where TBus : ISh2Bus
{
    private sealed unsafe partial class PortableFrontend
    {
        private static readonly DynarecApi.MemoryLayout[] Layouts =
        [
            new(Sh2GenericJitConstants.RegisterSpace, Sh2GenericJitConstants.RegisterPageShift, Sh2GenericJitConstants.RegisterPageShift, true),
            new(Sh2GenericJitConstants.Space.Physical, Sh2GenericJitConstants.PhysicalBits, Sh2GenericJitConstants.ReadPageShift, true),
            new(Sh2GenericJitConstants.Space.Cache, Sh2GenericJitConstants.ReadPageShift, Sh2GenericJitConstants.ReadPageShift, true),
            new(Sh2GenericJitConstants.Space.Tags, Sh2GenericJitConstants.ReadPageShift, Sh2GenericJitConstants.ReadPageShift, true),
            new(Sh2GenericJitConstants.Space.Valid, Sh2GenericJitConstants.ReadPageShift, Sh2GenericJitConstants.ReadPageShift, true),
            new(Sh2GenericJitConstants.Space.Control, Sh2GenericJitConstants.ReadPageShift, Sh2GenericJitConstants.ReadPageShift, true),
            new(Sh2GenericJitConstants.Space.CachePolicy, Sh2GenericJitConstants.ReadPageShift, Sh2GenericJitConstants.ReadPageShift, true),
            new(Sh2GenericJitConstants.Space.Lru, Sh2GenericJitConstants.ReadPageShift, Sh2GenericJitConstants.ReadPageShift, true),
            new(Sh2GenericJitConstants.Space.Pointers, Sh2GenericJitConstants.PointerTableBits, Sh2GenericJitConstants.ReadPageShift, true),
            new(Sh2GenericJitConstants.Space.ShadowPointers, Sh2GenericJitConstants.PointerTableBits, Sh2GenericJitConstants.ReadPageShift, true),
            new(Sh2GenericJitConstants.Space.MapControl, Sh2GenericJitConstants.ReadPageShift, Sh2GenericJitConstants.ReadPageShift, true),
            new(Sh2GenericJitConstants.Space.MapPolicy, Sh2GenericJitConstants.ReadPageShift, Sh2GenericJitConstants.ReadPageShift, true),
        ];
        private sealed class PinnedReadView(ulong space, MemoryHandle handle)
        {
            internal readonly ulong Space = space;
            internal MemoryHandle Handle = handle;
            internal int MappedPages;
        }
        private readonly List<PinnedReadView> _readPins = [];
        private DynarecApi.MemoryContext? _memoryContext;
        private Sh2NativeReadMap _adoptedMap;
        private Sh2NativeReadCache _adoptedCache;
        private nint[]? _shadowReadPointers;
        private byte[]? _physicalMapped;
        private bool _readViewsInstalled;

        public void AttachMemory(DynarecApi.MemoryContext context)
        {
            if (_memoryContext is not null) throw new InvalidOperationException(Sh2GenericJitConstants.MemoryError);
            _memoryContext = context;
            context.Map(Sh2GenericJitConstants.RegisterSpace, 0, new DynarecApi.FastPage
            {
                Host = _cpu.PortableRegisterPointer,
                Flags = DynarecApi.PageFlags.Read | DynarecApi.PageFlags.Write,
                ValidBytes = Sh2GenericJitConstants.RegisterBytes, PhysicalSpace = Sh2GenericJitConstants.RegisterSpace, PhysicalAddress = 0
            });
        }
        public void DetachMemory(DynarecApi.MemoryContext context)
        {
            if (ReferenceEquals(_memoryContext, context)) _memoryContext = null;
        }
        private void PinReadView<T>(ulong space, ReadOnlyMemory<T> source, bool writable = false) where T : unmanaged
        {
            if (source.IsEmpty) throw new InvalidOperationException(Sh2GenericJitConstants.MemoryError);
            DynarecApi.MemoryContext context = _memoryContext ?? throw new InvalidOperationException(Sh2GenericJitConstants.MemoryError);
            MemoryHandle handle = source.Pin();
            bool adopted = false;
            try
            {
                if (handle.Pointer == null) throw new InvalidOperationException(Sh2GenericJitConstants.MemoryError);
                var view = new PinnedReadView(space, handle);
                _readPins.Add(view);
                adopted = true;
                int bytes = checked(source.Length * Unsafe.SizeOf<T>());
                int pages = checked((int)(((long)bytes + Sh2GenericJitConstants.ReadPageBytes - 1) >> Sh2GenericJitConstants.ReadPageShift));
                for (int page = 0; page < pages; page++)
                {
                    int offset = checked(page * Sh2GenericJitConstants.ReadPageBytes);
                    // Adopt the slot before Map, so partial failures remain owned.
                    view.MappedPages = page + 1;
                    context.Map(space, (ulong)(uint)offset, new DynarecApi.FastPage
                    {
                        Host = (nint)handle.Pointer + offset,
                        Flags = writable ? DynarecApi.PageFlags.Read | DynarecApi.PageFlags.Write : DynarecApi.PageFlags.Read,
                        ValidBytes = checked((uint)Math.Min(Sh2GenericJitConstants.ReadPageBytes, bytes - offset)),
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
            Sh2GenericJitConstants.MemoryFlags flags = 0;
            try
            {
                if (!map.Pages.IsEmpty)
                {
                    if (map.Pages.Length < Sh2GenericJitConstants.ReadPageCount || map.Control.IsEmpty != map.CachePolicy.IsEmpty ||
                        !map.Control.IsEmpty && (map.Control.Length < Sh2GenericJitConstants.MinimumMapControlBytes || map.CachePolicy.Length < 1))
                        throw new InvalidOperationException(Sh2GenericJitConstants.MemoryError);
                    _shadowReadPointers = GC.AllocateArray<nint>(Sh2GenericJitConstants.ReadPageCount, pinned: true);
                    _physicalMapped = new byte[Sh2GenericJitConstants.ReadPageCount];
                    PinReadView(Sh2GenericJitConstants.Space.Pointers, map.Pages[..Sh2GenericJitConstants.ReadPageCount]);
                    PinReadView<nint>(Sh2GenericJitConstants.Space.ShadowPointers, _shadowReadPointers);
                    for (int page = 0; page < Sh2GenericJitConstants.ReadPageCount; page++)
                        if (map.Pages.Span[page] != 0) RefreshReadPage((uint)page);
                    flags |= Sh2GenericJitConstants.MemoryFlags.Mapped;
                    if (!map.Control.IsEmpty)
                    {
                        PinReadView(Sh2GenericJitConstants.Space.MapControl, map.Control[..Sh2GenericJitConstants.MinimumMapControlBytes]);
                        PinReadView(Sh2GenericJitConstants.Space.MapPolicy, map.CachePolicy[..1]);
                        flags |= Sh2GenericJitConstants.MemoryFlags.MapControl;
                    }
                }
                if (!cache.Cache.IsEmpty)
                {
                    if (cache.Cache.Length < Sh2GenericJitConstants.CacheBytes || cache.Tags.Length < Sh2GenericJitConstants.CacheLines ||
                        cache.Valid.Length < Sh2GenericJitConstants.CacheLines || cache.Control.Length < Sh2GenericJitConstants.CacheControlBytes ||
                        cache.Policy.Length < 1 || cache.Lru.Length < Sh2GenericJitConstants.CacheSets)
                        throw new InvalidOperationException(Sh2GenericJitConstants.MemoryError);
                    PinReadView(Sh2GenericJitConstants.Space.Cache, cache.Cache[..Sh2GenericJitConstants.CacheBytes]);
                    PinReadView(Sh2GenericJitConstants.Space.Tags, cache.Tags[..Sh2GenericJitConstants.CacheLines]);
                    PinReadView(Sh2GenericJitConstants.Space.Valid, cache.Valid[..Sh2GenericJitConstants.CacheLines]);
                    PinReadView(Sh2GenericJitConstants.Space.Control, cache.Control[..Sh2GenericJitConstants.CacheControlBytes]);
                    PinReadView(Sh2GenericJitConstants.Space.CachePolicy, cache.Policy[..1]);
                    PinReadView<byte>(Sh2GenericJitConstants.Space.Lru, cache.Lru[..Sh2GenericJitConstants.CacheSets], writable: true);
                    flags |= Sh2GenericJitConstants.MemoryFlags.Cached;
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
            if (page >= Sh2GenericJitConstants.ReadPageCount || _shadowReadPointers is null || _physicalMapped is null)
                throw new InvalidOperationException(Sh2GenericJitConstants.MemoryError);
            DynarecApi.MemoryContext context = _memoryContext ?? throw new InvalidOperationException(Sh2GenericJitConstants.MemoryError);
            nint pointer = _adoptedMap.Pages.Span[(int)page];
            ulong address = (ulong)page << Sh2GenericJitConstants.ReadPageShift;
            if (pointer == 0)
            {
                context.Unmap(Sh2GenericJitConstants.Space.Physical, address);
                _physicalMapped[(int)page] = 0;
            }
            else
            {
                _physicalMapped[(int)page] = 1;
                context.Map(Sh2GenericJitConstants.Space.Physical, address, new DynarecApi.FastPage
                {
                    Host = pointer, Flags = DynarecApi.PageFlags.Read, ValidBytes = Sh2GenericJitConstants.ReadPageBytes,
                    PhysicalSpace = Sh2GenericJitConstants.Space.Physical, PhysicalAddress = address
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
                            context.Unmap(Sh2GenericJitConstants.Space.Physical, (ulong)(uint)page << Sh2GenericJitConstants.ReadPageShift);
                            mapped[page] = 0;
                        }
                foreach (PinnedReadView view in _readPins)
                    while (view.MappedPages != 0)
                    {
                        int page = view.MappedPages - 1;
                        context.Unmap(view.Space, (ulong)(uint)page << Sh2GenericJitConstants.ReadPageShift);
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
            if (errors is not null) throw new AggregateException(Sh2GenericJitConstants.MemoryError, errors);
        }
    }
}
