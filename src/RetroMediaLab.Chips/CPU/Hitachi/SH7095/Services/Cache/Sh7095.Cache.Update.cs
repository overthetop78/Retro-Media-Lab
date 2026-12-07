namespace RetroMediaLab.Chips.CPU.Hitachi.SH7095.Services;

public sealed partial class Sh7095
{
    private void UpdateCached(uint address, byte value)
    {
        int line = FindLine(address);
        if (line >= 0)
        {
            int offset = line * 16 + (int)(address & 15);
            _codeVersions[line]++;
            if (_cache[offset] != value && (_compiledCacheWords[line] & (1 << (offset >> 1 & 7))) != 0) _codeEpochCounter++;
            _cache[offset] = value;
        }
    }
}
