using System.IO;
using RetroMediaLab.Chips.CPU.ARM.Common.ARM26.Enums;
using C = RetroMediaLab.Chips.CPU.ARM.Common.ARM26.Constants.Arm26Constants;

namespace RetroMediaLab.Chips.CPU.ARM.Common.ARM26.Services;

public sealed partial class CpuArm26
{
    public byte[] SaveContext()
    {
        using var stream = new MemoryStream();
        using var writer = new BinaryWriter(stream);
        writer.Write(0x41323601u);
        writer.Write((int)model);
        foreach (var value in _registers) writer.Write(value);
        foreach (var value in _pipeline) writer.Write(value);
        foreach (var value in _prefetchAborts) writer.Write(value);
        foreach (var value in _cacheWords) writer.Write(value);
        foreach (var value in _cacheTags) writer.Write(value);
        foreach (var value in _cacheValid) writer.Write(value);
        foreach (var value in _banks) writer.Write(value);
        writer.Write((uint)_operandMode);
        writer.Write(_deferredOperandMode.HasValue ? (int)_deferredOperandMode.Value : -1);
        writer.Write(_address);
        writer.Write(_status);
        writer.Write(_pipelineReady);
        writer.Write(_nextFetchSequential);
        writer.Write(_cacheControl);
        writer.Write(_cacheable);
        writer.Write(_cacheUpdateable);
        writer.Write(_cacheDisruptive);
        writer.Write(_cacheReplacement);
        writer.Write(_busLocked);
        writer.Write(_cacheFillLine);
        writer.Write(_cacheFillNextWord);
        writer.Write(_cacheFillTag);
        writer.Write(_cacheFillAddress);
        writer.Write(_cacheFillUser);
        writer.Write(_cacheFillInstruction);
        writer.Write(_cacheFillAborted);
        writer.Write(InstructionAddress);
        writer.Write(Cycles);
        writer.Write(Instructions);
        return stream.ToArray();
    }

    public bool CanLoadContext(ReadOnlySpan<byte> state) => ParseContext(state) is not null;

    public void LoadContext(ReadOnlySpan<byte> state)
    {
        var parsed = ParseContext(state) ?? throw new ArgumentException("Invalid ARM26 context.", nameof(state));
        parsed._registers.CopyTo(_registers, 0);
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

    private CpuArm26? ParseContext(ReadOnlySpan<byte> state)
    {
        if (state.Length != 5648) return null;
        try
        {
            using var stream = new MemoryStream(state.ToArray(), writable: false);
            using var reader = new BinaryReader(stream);
            if (reader.ReadUInt32() != 0x41323601u || reader.ReadInt32() != (int)model) return null;
            var parsed = new CpuArm26(bus, model);
            for (int i = 0; i < parsed._registers.Length; i++) parsed._registers[i] = reader.ReadUInt32();
            for (int i = 0; i < parsed._pipeline.Length; i++) parsed._pipeline[i] = reader.ReadUInt32();
            for (int i = 0; i < parsed._prefetchAborts.Length; i++) parsed._prefetchAborts[i] = ReadFlag(reader);
            for (int i = 0; i < parsed._cacheWords.Length; i++) parsed._cacheWords[i] = reader.ReadUInt32();
            for (int i = 0; i < parsed._cacheTags.Length; i++) parsed._cacheTags[i] = reader.ReadUInt32();
            for (int i = 0; i < parsed._cacheValid.Length; i++) parsed._cacheValid[i] = ReadFlag(reader);
            for (int bank = 0; bank < C.ModeCount; bank++)
                for (int register = 0; register < C.FiqBankedRegisters; register++)
                    parsed._banks[bank, register] = reader.ReadUInt32();
            parsed._operandMode = (Arm26Mode)reader.ReadUInt32();
            int deferred = reader.ReadInt32();
            if ((uint)parsed._operandMode > 3 || deferred < -1 || deferred > 3) return null;
            parsed._deferredOperandMode = deferred < 0 ? null : (Arm26Mode)deferred;
            parsed._address = reader.ReadUInt32();
            parsed._status = reader.ReadUInt32();
            parsed._pipelineReady = ReadFlag(reader);
            parsed._nextFetchSequential = ReadFlag(reader);
            parsed._cacheControl = reader.ReadUInt32();
            parsed._cacheable = reader.ReadUInt32();
            parsed._cacheUpdateable = reader.ReadUInt32();
            parsed._cacheDisruptive = reader.ReadUInt32();
            parsed._cacheReplacement = reader.ReadInt32();
            parsed._busLocked = ReadFlag(reader);
            parsed._cacheFillLine = reader.ReadInt32();
            parsed._cacheFillNextWord = reader.ReadInt32();
            parsed._cacheFillTag = reader.ReadUInt32();
            parsed._cacheFillAddress = reader.ReadUInt32();
            parsed._cacheFillUser = ReadFlag(reader);
            parsed._cacheFillInstruction = ReadFlag(reader);
            parsed._cacheFillAborted = ReadFlag(reader);
            parsed.InstructionAddress = reader.ReadUInt32();
            parsed.Cycles = reader.ReadInt64();
            parsed.Instructions = reader.ReadInt64();
            if (stream.Position != stream.Length || (parsed._address & ~C.AddressMask) != 0
                || (parsed._status & ~C.StatusMask) != 0 || parsed.Cycles < 0 || parsed.Instructions < 0
                || parsed._cacheReplacement < 0 || parsed._cacheReplacement >= C.CacheWays
                || parsed._cacheFillLine < C.NoPendingCacheLine || parsed._cacheFillLine >= parsed._cacheValid.Length
                || parsed._cacheFillNextWord < 0 || parsed._cacheFillNextWord > C.CacheLineWords) return null;
            for (int line = 0; line < parsed._cacheValid.Length; line++)
                if (parsed._cacheValid[line] && !parsed._cacheIndex.TryAdd(parsed._cacheTags[line], line)) return null;
            return parsed;
        }
        catch (Exception exception) when (exception is IOException or InvalidDataException) { return null; }
    }

    private static bool ReadFlag(BinaryReader reader)
    {
        byte value = reader.ReadByte();
        if (value > 1) throw new InvalidDataException("Invalid ARM26 flag.");
        return value != 0;
    }
}
