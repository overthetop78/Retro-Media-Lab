using RetroMediaLab.Chips.CPU.ARM.Common.ARM26.Enums;
using C = RetroMediaLab.Chips.CPU.ARM.Common.ARM26.Constants.Arm26Constants;
using A3 = RetroMediaLab.Chips.CPU.ARM.ARM3.Constants.Arm3Constants;

namespace RetroMediaLab.Chips.CPU.ARM.Common.ARM26.Services;

public sealed partial class CpuArm26
{
    // Cache unifié virtuel : quatre ensembles, 64 voies, lignes de quatre mots.
    // Une entrée contient réellement les données : une écriture DMA ne devient
    // visible qu'après invalidation, comme sur le composant sans cohérence DMA.
    private readonly uint[] _cacheWords = model == Arm26Model.Arm3 ? new uint[A3.CacheWordCount] : [];
    private readonly uint[] _cacheTags = model == Arm26Model.Arm3 ? new uint[A3.CacheLineCount] : [];
    private readonly bool[] _cacheValid = model == Arm26Model.Arm3 ? new bool[A3.CacheLineCount] : [];
    private readonly Dictionary<uint, int> _cacheIndex = new(model == Arm26Model.Arm3 ? A3.CacheLineCount : 0);
    // Derived lookup hints, never part of the serialized ARM3 cache.
    private int _instructionCacheHint = A3.NoPendingCacheLine;
    private int _dataCacheHint = A3.NoPendingCacheLine;
    private uint _cacheControl;
    private uint _cacheable;
    private uint _cacheUpdateable;
    private uint _cacheDisruptive;
    private int _cacheReplacement = A3.CacheReplacementInitial;
    private bool _busLocked;
    private int _cacheFillLine = A3.NoPendingCacheLine;
    private int _cacheFillNextWord;
    private uint _cacheFillTag;
    private uint _cacheFillAddress;
    private bool _cacheFillUser;
    private bool _cacheFillInstruction;
    private bool _cacheFillAborted;

    private void ResetCache()
    {
        _cacheControl = _cacheable = _cacheUpdateable = _cacheDisruptive = 0;
        _cacheReplacement = A3.CacheReplacementInitial;
        _busLocked = false;
        _cacheFillLine = A3.NoPendingCacheLine;
        FlushCache();
    }

    private void FlushCache()
    {
        CompleteCacheFill();
        _cacheIndex.Clear();
        Array.Clear(_cacheValid);
    }
}
