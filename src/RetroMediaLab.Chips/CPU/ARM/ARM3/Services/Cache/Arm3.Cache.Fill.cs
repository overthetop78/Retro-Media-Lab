using RetroMediaLab.Chips.CPU.ARM.Common.ARM26.Enums;
using Arm26Constants = RetroMediaLab.Chips.CPU.ARM.Common.ARM26.Constants.Arm26Constants;
using Arm3Constants = RetroMediaLab.Chips.CPU.ARM.ARM3.Constants.Arm3Constants;

namespace RetroMediaLab.Chips.CPU.ARM.Common.ARM26.Services;

public sealed partial class CpuArm26
{
    private void ReadCacheFillThrough(int word)
    {
        while (_cacheFillLine != Arm3Constants.NoPendingCacheLine && _cacheFillNextWord <= word) ReadPendingCacheWord();
    }

    private void CompleteCacheFill()
    {
        while (_cacheFillLine != Arm3Constants.NoPendingCacheLine) ReadPendingCacheWord();
    }

    private void ReadPendingCacheWord()
    {
        var line = _cacheFillLine;
        var word = _cacheFillNextWord;
        Cycles++;
        var success = bus.TryReadWord(_cacheFillAddress + (uint)(word * Arm26Constants.WordBytes), word != 0,
            _cacheFillUser, _cacheFillInstruction, out var data);
        // ARM3 samples ABORT only for the aligned first word of a line fetch.
        // The remaining words share its page and access permissions.
        if (word == 0 && !success)
        {
            _cacheFillAborted = true;
            _cacheFillLine = Arm3Constants.NoPendingCacheLine;
            return;
        }
        _cacheWords[line * Arm3Constants.CacheLineWords + word] = data;
        if (++_cacheFillNextWord != Arm3Constants.CacheLineWords) return;
        _cacheTags[line] = _cacheFillTag;
        _cacheValid[line] = true;
        _cacheIndex.Add(_cacheFillTag, line);
        _cacheFillLine = Arm3Constants.NoPendingCacheLine;
    }
}
