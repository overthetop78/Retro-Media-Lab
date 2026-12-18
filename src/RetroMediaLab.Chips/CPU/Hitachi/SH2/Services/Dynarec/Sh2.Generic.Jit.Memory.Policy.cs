using RetroMediaLab.Chips.CPU.Hitachi.SH2.Contracts;
using N = RetroMediaLab.Chips.CPU.Hitachi.SH2.Sh2GenericJitConstants;

namespace RetroMediaLab.Chips.CPU.Hitachi.SH2;

public partial class Sh2<TBus> where TBus : ISh2Bus
{
    private bool _useNativeMappedReads;
    private Sh2NativeReadMap _nativeReadMap;
    private bool _useNativeCachedReads;
    private Sh2NativeReadCache _nativeReadCache;

    public bool UseNativeMappedReads
    {
        get => _useNativeMappedReads;
        set
        {
            lock (_portableGate)
            {
                ObjectDisposedException.ThrowIf(_portableDisposed, this);
                if (_portableExecuting) throw new InvalidOperationException(N.StateError);
                if (value == _useNativeMappedReads) return;
                Sh2NativeReadMap map = value && _bus is ISh2NativeMappedBus provider
                    ? provider.GetNativeReadMap() : default;
                if (!map.Pages.IsEmpty && map.Pages.Length < N.ReadPageCount ||
                    map.Control.IsEmpty != map.CachePolicy.IsEmpty ||
                    !map.Control.IsEmpty && (map.Control.Length < N.MinimumMapControlBytes || map.CachePolicy.Length < 1))
                    throw new InvalidOperationException(N.MemoryError);
                ClearCodeCache();
                _nativeReadMap = map;
                _useNativeMappedReads = value;
            }
        }
    }
    public bool UseNativeCachedReads
    {
        get => _useNativeCachedReads;
        set
        {
            lock (_portableGate)
            {
                ObjectDisposedException.ThrowIf(_portableDisposed, this);
                if (_portableExecuting) throw new InvalidOperationException(N.StateError);
                if (value == _useNativeCachedReads) return;
                Sh2NativeReadCache cache = value && _deferClockUpdates && _bus is ISh2NativeReadCacheBus provider
                    ? provider.GetNativeReadCache() : default;
                if (!cache.Cache.IsEmpty &&
                    (cache.Cache.Length < N.CacheBytes || cache.Tags.Length < N.CacheLines ||
                     cache.Valid.Length < N.CacheLines || cache.Control.Length < N.CacheControlBytes ||
                     cache.Policy.Length < 1 || cache.Lru.Length < N.CacheSets))
                    throw new InvalidOperationException(N.MemoryError);
                ClearCodeCache();
                _nativeReadCache = cache;
                _useNativeCachedReads = value;
            }
        }
    }
}
