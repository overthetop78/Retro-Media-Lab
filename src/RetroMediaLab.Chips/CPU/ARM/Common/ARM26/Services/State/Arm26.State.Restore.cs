using RetroMediaLab.Chips.CPU.ARM.Common.ARM26.Enums;
using Arm26Constants = RetroMediaLab.Chips.CPU.ARM.Common.ARM26.Constants.Arm26Constants;

namespace RetroMediaLab.Chips.CPU.ARM.Common.ARM26.Services;

public sealed partial class CpuArm26
{
    public bool CanLoadContext(ReadOnlySpan<byte> state)
    {
        using var parsed = ParseContext(state);
        return parsed is not null;
    }

    public void LoadContext(ReadOnlySpan<byte> state)
    {
        using var parsed = ParseContext(state) ?? throw new ArgumentException("Invalid ARM26 context.", nameof(state));
        InvalidatePortableCode();
        parsed._registers.AsSpan(0, Arm26Constants.RegisterCount).CopyTo(_registers);
        parsed._pipeline.CopyTo(_pipeline, 0);
        parsed._prefetchAborts.CopyTo(_prefetchAborts, 0);
        parsed._cacheWords.CopyTo(_cacheWords, 0);
        parsed._cacheTags.CopyTo(_cacheTags, 0);
        parsed._cacheValid.CopyTo(_cacheValid, 0);
        Array.Copy(parsed._banks, _banks, _banks.Length);
        _operandMode = parsed._operandMode;
        _deferredOperandMode = parsed._deferredOperandMode;
        _address = parsed._address;
        _status = parsed._status;
        _pipelineReady = parsed._pipelineReady;
        _nextFetchSequential = parsed._nextFetchSequential;
        _cacheControl = parsed._cacheControl;
        _cacheable = parsed._cacheable;
        _cacheUpdateable = parsed._cacheUpdateable;
        _cacheDisruptive = parsed._cacheDisruptive;
        _cacheReplacement = parsed._cacheReplacement;
        _busLocked = parsed._busLocked;
        _cacheFillLine = parsed._cacheFillLine;
        _cacheFillNextWord = parsed._cacheFillNextWord;
        _cacheFillTag = parsed._cacheFillTag;
        _cacheFillAddress = parsed._cacheFillAddress;
        _cacheFillUser = parsed._cacheFillUser;
        _cacheFillInstruction = parsed._cacheFillInstruction;
        _cacheFillAborted = parsed._cacheFillAborted;
        InstructionAddress = parsed.InstructionAddress;
        Cycles = parsed.Cycles;
        Instructions = parsed.Instructions;
        _cacheIndex.Clear();
        foreach (var entry in parsed._cacheIndex) _cacheIndex.Add(entry.Key, entry.Value);
    }
}
