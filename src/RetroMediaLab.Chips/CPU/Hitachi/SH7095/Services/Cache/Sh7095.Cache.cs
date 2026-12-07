using C = RetroMediaLab.Chips.CPU.Hitachi.SH7095.Constants.Sh7095Constants;

namespace RetroMediaLab.Chips.CPU.Hitachi.SH7095.Services;

public sealed partial class Sh7095
{
    private readonly byte[] _cache = new byte[C.CacheBytes], _valid = new byte[C.CacheLines], _lru = new byte[C.CacheSets];

    private readonly uint[] _tags = new uint[C.CacheLines];
}
