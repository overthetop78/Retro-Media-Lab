using RetroMediaLab.Chips.CPU.ARM.Common.ARM26.Contracts;
using System.IO;
using RetroMediaLab.Chips.CPU.ARM.Common.ARM26.Enums;
using Arm26Constants = RetroMediaLab.Chips.CPU.ARM.Common.ARM26.Constants.Arm26Constants;
using A3 = RetroMediaLab.Chips.CPU.ARM.ARM3.Constants.Arm3Constants;

namespace RetroMediaLab.Chips.CPU.ARM.Common.ARM26.Services;

public sealed partial class CpuArm26
{
    private CpuArm26? ParseContext(ReadOnlySpan<byte> state)
    {
        if (state.Length != Arm26Constants.ContextSize) return null;
        CpuArm26? parsed = null;
        bool transferred = false;
        try
        {
            using var stream = new MemoryStream(state.ToArray(), writable: false);
            using var reader = new BinaryReader(stream);
            if (reader.ReadUInt32() != Arm26Constants.ContextSignature || reader.ReadInt32() != (int)model) return null;
            parsed = new CpuArm26(bus, model);
            for (int i = 0; i < Arm26Constants.RegisterCount; i++) parsed._registers[i] = reader.ReadUInt32();
            for (int i = 0; i < parsed._pipeline.Length; i++) parsed._pipeline[i] = reader.ReadUInt32();
            for (int i = 0; i < parsed._prefetchAborts.Length; i++) parsed._prefetchAborts[i] = ReadFlag(reader);
            if (model == Arm26Model.Arm3)
            {
                for (int i = 0; i < parsed._cacheWords.Length; i++) parsed._cacheWords[i] = reader.ReadUInt32();
                for (int i = 0; i < parsed._cacheTags.Length; i++) parsed._cacheTags[i] = reader.ReadUInt32();
                for (int i = 0; i < parsed._cacheValid.Length; i++) parsed._cacheValid[i] = ReadFlag(reader);
            }
            else
            {
                if (state.Slice((int)stream.Position, A3.CacheStateBytes).IndexOfAnyExcept((byte)0) >= 0)
                    return null;
                stream.Position += A3.CacheStateBytes;
            }
            for (int bank = 0; bank < Arm26Constants.ModeCount; bank++)
                for (int register = 0; register < Arm26Constants.FiqBankedRegisters; register++)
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
            if (stream.Position != stream.Length || (parsed._address & ~Arm26Constants.AddressMask) != 0
                || (parsed._status & ~Arm26Constants.StatusMask) != 0 || parsed.Cycles < 0 || parsed.Instructions < 0
                || parsed._cacheReplacement < 0 || parsed._cacheReplacement >= A3.CacheWays
                || parsed._cacheFillLine < A3.NoPendingCacheLine || parsed._cacheFillLine >= parsed._cacheValid.Length
                || parsed._cacheFillNextWord < 0 || parsed._cacheFillNextWord > A3.CacheLineWords) return null;
            if ((parsed.InstructionAddress & ~Arm26Constants.AddressMask) != 0) return null;
            if (model != Arm26Model.Arm3 &&
                parsed._cacheFillLine != A3.NoPendingCacheLine)
                return null;
            for (int line = 0; line < parsed._cacheValid.Length; line++)
            {
                if (!parsed._cacheValid[line]) continue;
                var tag = parsed._cacheTags[line];
                if (model != Arm26Model.Arm3 || !ValidCacheTag(tag, line) || !parsed._cacheIndex.TryAdd(tag, line)) return null;
            }
            if (parsed._cacheFillLine != A3.NoPendingCacheLine &&
                (parsed._cacheFillNextWord >= A3.CacheLineWords ||
                 parsed._cacheValid[parsed._cacheFillLine] || parsed._cacheFillAborted ||
                 (parsed._cacheFillAddress & ~(Arm26Constants.AddressMask & ~A3.CacheLineMask)) != 0 ||
                 parsed._cacheFillTag != parsed.CacheTag(parsed._cacheFillAddress, parsed._cacheFillUser) ||
                 !ValidCacheTag(parsed._cacheFillTag, parsed._cacheFillLine) ||
                 parsed._cacheIndex.ContainsKey(parsed._cacheFillTag))) return null;
            transferred = true;
            return parsed;
        }
        catch (Exception exception) when (exception is IOException or InvalidDataException) { return null; }
        finally
        {
            if (!transferred)
                parsed?.Dispose();
        }
    }

    private static bool ValidCacheTag(uint tag, int line) =>
        (tag & ~((Arm26Constants.AddressMask & ~A3.CacheLineMask) | A3.CacheUserTag)) == 0 &&
        ((tag >> A3.CacheLineShift) & (A3.CacheSets - 1)) == (uint)(line / A3.CacheWays);

    private static bool ReadFlag(BinaryReader reader)
    {
        byte value = reader.ReadByte();
        if (value > 1) throw new InvalidDataException("Invalid ARM26 flag.");
        return value != 0;
    }
}
