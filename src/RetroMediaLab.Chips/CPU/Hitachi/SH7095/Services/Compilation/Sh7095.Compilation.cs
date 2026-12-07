namespace RetroMediaLab.Chips.CPU.Hitachi.SH7095.Services;

public sealed partial class Sh7095
{
    private readonly uint[] _codeVersions = new uint[256];

    private readonly byte[] _compiledCacheWords = new byte[256];

    private uint _codeEpochCounter;

    private uint _fetchMapVersion;

    private ulong CacheCodeEpoch => (((ulong)_fetchMapVersion << 32) | _codeEpochCounter) + 1;
}
