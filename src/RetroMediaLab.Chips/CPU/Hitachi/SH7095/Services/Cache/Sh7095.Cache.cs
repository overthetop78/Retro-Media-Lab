using Sh7095Constants = RetroMediaLab.Chips.CPU.Hitachi.SH7095.Constants.Sh7095Constants;

namespace RetroMediaLab.Chips.CPU.Hitachi.SH7095.Services;

public sealed partial class Sh7095
{
    private readonly byte[] _cache = new byte[Sh7095Constants.CacheBytes], _valid = new byte[Sh7095Constants.CacheLines], _lru = new byte[Sh7095Constants.CacheSets];

    private readonly uint[] _tags = new uint[Sh7095Constants.CacheLines];
}
