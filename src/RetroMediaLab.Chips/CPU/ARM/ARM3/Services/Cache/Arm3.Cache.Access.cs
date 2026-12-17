using RetroMediaLab.Chips.CPU.ARM.Common.ARM26.Enums;
using C = RetroMediaLab.Chips.CPU.ARM.Common.ARM26.Constants.Arm26Constants;
using A3 = RetroMediaLab.Chips.CPU.ARM.ARM3.Constants.Arm3Constants;

namespace RetroMediaLab.Chips.CPU.ARM.Common.ARM26.Services;

public sealed partial class CpuArm26
{
    private uint CacheTag(uint address, bool user) => (address & ~A3.CacheLineMask) |
        (user && (_cacheControl & A3.CacheShared) == 0 ? A3.CacheUserTag : 0);

    private static uint CacheRegion(uint address) => 1u << (int)((address & C.AddressByteMask) >> A3.CacheRegionShift);

    private bool CachedByteAddress(uint address, bool user) =>
        (_cacheable & CacheRegion(address)) != 0 || _cacheIndex.ContainsKey(CacheTag(address, user));

    private bool TryLocateCacheLine(uint tag, bool instruction, out int line)
    {
        ref var hint = ref (instruction ? ref _instructionCacheHint : ref _dataCacheHint);
        // A replacement, flush or restore may leave a stale hint. The real
        // valid bit and tag are authoritative; no invalidation protocol is needed.
        if (hint != A3.NoPendingCacheLine && _cacheValid[hint] && _cacheTags[hint] == tag)
        {
            line = hint;
            return true;
        }
        if (!_cacheIndex.TryGetValue(tag, out line)) return false;
        hint = line;
        return true;
    }

    private bool ReadCachedWord(uint address, bool user, bool instruction, bool sequential, out uint value)
    {
        var tag = CacheTag(address, user);
        var word = (int)((address & A3.CacheLineMask) / C.WordBytes);
        if (_cacheFillLine != A3.NoPendingCacheLine)
        {
            if (sequential && tag == _cacheFillTag)
            {
                var pendingLine = _cacheFillLine;
                if (word < _cacheFillNextWord) InternalCycle();
                else ReadCacheFillThrough(word);
                value = _cacheWords[pendingLine * A3.CacheLineWords + word];
                return true;
            }
            CompleteCacheFill();
        }
        if (TryLocateCacheLine(tag, instruction, out var line))
        {
            InternalCycle();
            value = _cacheWords[line * A3.CacheLineWords + word];
            return true;
        }
        if ((_cacheable & CacheRegion(address)) == 0)
        {
            Cycles++;
            return bus.TryReadWord(address, sequential, user, instruction, out value);
        }
        var set = (int)((address >> A3.CacheLineShift) & (A3.CacheSets - 1));
        line = set * A3.CacheWays + _cacheReplacement;
        if (_cacheValid[line]) _cacheIndex.Remove(_cacheTags[line]);
        _cacheValid[line] = false;
        _cacheFillLine = line;
        _cacheFillNextWord = 0;
        _cacheFillTag = tag;
        _cacheFillAddress = address & ~A3.CacheLineMask;
        _cacheFillUser = user;
        _cacheFillInstruction = instruction;
        _cacheFillAborted = false;
        // Générateur de remplacement pseudo-aléatoire à six bits de l'ARM3.
        if (((_cacheReplacement ^ (_cacheReplacement >> 1)) & 1) == 0)
            _cacheReplacement |= A3.CacheReplacementFeedback;
        _cacheReplacement >>= 1;
        ReadCacheFillThrough(word);
        value = _cacheFillAborted ? 0 : _cacheWords[line * A3.CacheLineWords + word];
        return !_cacheFillAborted;
    }

    private void UpdateCache(uint address, uint value, bool octet, bool user)
    {
        var region = CacheRegion(address);
        if ((_cacheDisruptive & region) != 0) { FlushCache(); return; }
        if ((_cacheControl & A3.CacheEnable) == 0 || (_cacheUpdateable & region) == 0 ||
            !TryLocateCacheLine(CacheTag(address, user), false, out var line)) return;
        var index = line * A3.CacheLineWords + (int)((address & A3.CacheLineMask) / C.WordBytes);
        if (!octet) _cacheWords[index] = value;
        else
        {
            var shift = (int)(address & C.WordAlignmentMask) * C.ByteBits;
            _cacheWords[index] = (_cacheWords[index] & ~(C.ByteMask << shift)) | ((value & C.ByteMask) << shift);
        }
    }
}
