using RetroMediaLab.Chips.CPU.ARM.Common.ARM26.Contracts;
using RetroMediaLab.Chips.CPU.ARM.Common.ARM26.Enums;
using Arm26Constants = RetroMediaLab.Chips.CPU.ARM.Common.ARM26.Constants.Arm26Constants;
using Arm3Constants = RetroMediaLab.Chips.CPU.ARM.ARM3.Constants.Arm3Constants;

namespace RetroMediaLab.Chips.CPU.ARM.Common.ARM26.Services;

public sealed partial class CpuArm26
{
    // Cache unifié virtuel : quatre ensembles, 64 voies, lignes de quatre mots.
    // Une entrée contient réellement les données : une écriture DMA ne devient
    // visible qu'après invalidation, comme sur le composant sans cohérence DMA.
    private readonly uint[] _cacheWords = model == Arm26Model.Arm3 ? new uint[Arm3Constants.CacheWordCount] : [];
    private readonly uint[] _cacheTags = model == Arm26Model.Arm3 ? new uint[Arm3Constants.CacheLineCount] : [];
    private readonly bool[] _cacheValid = model == Arm26Model.Arm3 ? new bool[Arm3Constants.CacheLineCount] : [];
    private readonly Dictionary<uint, int> _cacheIndex = new(model == Arm26Model.Arm3 ? Arm3Constants.CacheLineCount : 0);
    // Derived lookup hints, never part of the serialized ARM3 cache.
    private int _instructionCacheHint = Arm3Constants.NoPendingCacheLine;
    private int _dataCacheHint = Arm3Constants.NoPendingCacheLine;
    private uint _cacheControl;
    private uint _cacheable;
    private uint _cacheUpdateable;
    private uint _cacheDisruptive;
    private int _cacheReplacement = Arm3Constants.CacheReplacementInitial;
    private bool _busLocked;
    private int _cacheFillLine = Arm3Constants.NoPendingCacheLine;
    private int _cacheFillNextWord;
    private uint _cacheFillTag;
    private uint _cacheFillAddress;
    private bool _cacheFillUser;
    private bool _cacheFillInstruction;
    private bool _cacheFillAborted;

    private void ResetCache()
    {
        _cacheControl = _cacheable = _cacheUpdateable = _cacheDisruptive = 0;
        _cacheReplacement = Arm3Constants.CacheReplacementInitial;
        _busLocked = false;
        _cacheFillLine = Arm3Constants.NoPendingCacheLine;
        FlushCache();
    }

    private void FlushCache()
    {
        CompleteCacheFill();
        _cacheIndex.Clear();
        Array.Clear(_cacheValid);
    }
}
