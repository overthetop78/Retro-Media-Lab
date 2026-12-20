using RetroMediaLab.Chips.CPU.Hitachi.SH2.Contracts;
using Sh2GenericJitConstants = RetroMediaLab.Chips.CPU.Hitachi.SH2.Sh2GenericJitConstants;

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
                if (_portableExecuting) throw new InvalidOperationException(Sh2GenericJitConstants.StateError);
                if (value == _useNativeMappedReads) return;
                Sh2NativeReadMap map = value && _bus is ISh2NativeMappedBus provider
                    ? provider.GetNativeReadMap() : default;
                if (!map.Pages.IsEmpty && map.Pages.Length < Sh2GenericJitConstants.ReadPageCount ||
                    map.Control.IsEmpty != map.CachePolicy.IsEmpty ||
                    !map.Control.IsEmpty && (map.Control.Length < Sh2GenericJitConstants.MinimumMapControlBytes || map.CachePolicy.Length < 1))
                    throw new InvalidOperationException(Sh2GenericJitConstants.MemoryError);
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
                if (_portableExecuting) throw new InvalidOperationException(Sh2GenericJitConstants.StateError);
                if (value == _useNativeCachedReads) return;
                Sh2NativeReadCache cache = value && _deferClockUpdates && _bus is ISh2NativeReadCacheBus provider
                    ? provider.GetNativeReadCache() : default;
                if (!cache.Cache.IsEmpty &&
                    (cache.Cache.Length < Sh2GenericJitConstants.CacheBytes || cache.Tags.Length < Sh2GenericJitConstants.CacheLines ||
                     cache.Valid.Length < Sh2GenericJitConstants.CacheLines || cache.Control.Length < Sh2GenericJitConstants.CacheControlBytes ||
                     cache.Policy.Length < 1 || cache.Lru.Length < Sh2GenericJitConstants.CacheSets))
                    throw new InvalidOperationException(Sh2GenericJitConstants.MemoryError);
                ClearCodeCache();
                _nativeReadCache = cache;
                _useNativeCachedReads = value;
            }
        }
    }
}
