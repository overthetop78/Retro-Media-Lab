using RetroMediaLab.Chips.CPU.ARM.Common.ARM26.Enums;
using Arm26Constants = RetroMediaLab.Chips.CPU.ARM.Common.ARM26.Constants.Arm26Constants;
using Arm3Constants = RetroMediaLab.Chips.CPU.ARM.ARM3.Constants.Arm3Constants;

namespace RetroMediaLab.Chips.CPU.ARM.Common.ARM26.Services;

public sealed partial class CpuArm26
{
    private uint CacheTag(uint address, bool user) => (address & ~Arm3Constants.CacheLineMask) |
        (user && (_cacheControl & Arm3Constants.CacheShared) == 0 ? Arm3Constants.CacheUserTag : 0);

    private static uint CacheRegion(uint address) => 1u << (int)((address & Arm26Constants.AddressByteMask) >> Arm3Constants.CacheRegionShift);

    private bool CachedByteAddress(uint address, bool user) =>
        (_cacheable & CacheRegion(address)) != 0 || _cacheIndex.ContainsKey(CacheTag(address, user));

    private bool TryLocateCacheLine(uint tag, bool instruction, out int line)
    {
        ref var hint = ref (instruction ? ref _instructionCacheHint : ref _dataCacheHint);
        // A replacement, flush or restore may leave a stale hint. The real
        // valid bit and tag are authoritative; no invalidation protocol is needed.
        if (hint != Arm3Constants.NoPendingCacheLine && _cacheValid[hint] && _cacheTags[hint] == tag)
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
        var word = (int)((address & Arm3Constants.CacheLineMask) / Arm26Constants.WordBytes);
        if (_cacheFillLine != Arm3Constants.NoPendingCacheLine)
        {
            if (sequential && tag == _cacheFillTag)
            {
                var pendingLine = _cacheFillLine;
                if (word < _cacheFillNextWord) InternalCycle();
                else ReadCacheFillThrough(word);
                value = _cacheWords[pendingLine * Arm3Constants.CacheLineWords + word];
                return true;
            }
            CompleteCacheFill();
        }
        if (TryLocateCacheLine(tag, instruction, out var line))
        {
            InternalCycle();
            value = _cacheWords[line * Arm3Constants.CacheLineWords + word];
            return true;
        }
        if ((_cacheable & CacheRegion(address)) == 0)
        {
            Cycles++;
            return bus.TryReadWord(address, sequential, user, instruction, out value);
        }
        var set = (int)((address >> Arm3Constants.CacheLineShift) & (Arm3Constants.CacheSets - 1));
        line = set * Arm3Constants.CacheWays + _cacheReplacement;
        if (_cacheValid[line]) _cacheIndex.Remove(_cacheTags[line]);
        _cacheValid[line] = false;
        _cacheFillLine = line;
        _cacheFillNextWord = 0;
        _cacheFillTag = tag;
        _cacheFillAddress = address & ~Arm3Constants.CacheLineMask;
        _cacheFillUser = user;
        _cacheFillInstruction = instruction;
        _cacheFillAborted = false;
        // Générateur de remplacement pseudo-aléatoire à six bits de l'ARM3.
        if (((_cacheReplacement ^ (_cacheReplacement >> 1)) & 1) == 0)
            _cacheReplacement |= Arm3Constants.CacheReplacementFeedback;
        _cacheReplacement >>= 1;
        ReadCacheFillThrough(word);
        value = _cacheFillAborted ? 0 : _cacheWords[line * Arm3Constants.CacheLineWords + word];
        return !_cacheFillAborted;
    }

    private void UpdateCache(uint address, uint value, bool octet, bool user)
    {
        var region = CacheRegion(address);
        if ((_cacheDisruptive & region) != 0) { FlushCache(); return; }
        if ((_cacheControl & Arm3Constants.CacheEnable) == 0 || (_cacheUpdateable & region) == 0 ||
            !TryLocateCacheLine(CacheTag(address, user), false, out var line)) return;
        var index = line * Arm3Constants.CacheLineWords + (int)((address & Arm3Constants.CacheLineMask) / Arm26Constants.WordBytes);
        if (!octet) _cacheWords[index] = value;
        else
        {
            var shift = (int)(address & Arm26Constants.WordAlignmentMask) * Arm26Constants.ByteBits;
            _cacheWords[index] = (_cacheWords[index] & ~(Arm26Constants.ByteMask << shift)) | ((value & Arm26Constants.ByteMask) << shift);
        }
    }
}
