using RetroMediaLab.Chips.CPU.ARM.Common.ARM26.Contracts;
using System.IO;
using RetroMediaLab.Chips.CPU.ARM.Common.ARM26.Enums;
using A3 = RetroMediaLab.Chips.CPU.ARM.ARM3.Constants.Arm3Constants;
using Arm26Constants = RetroMediaLab.Chips.CPU.ARM.Common.ARM26.Constants.Arm26Constants;

namespace RetroMediaLab.Chips.CPU.ARM.Common.ARM26.Services;

public sealed partial class CpuArm26
{
    public byte[] SaveContext()
    {
        using var stream = new MemoryStream(Arm26Constants.ContextSize);
        using var writer = new BinaryWriter(stream);
        writer.Write(Arm26Constants.ContextSignature);
        writer.Write((int)model);
        foreach (var value in _registers.AsSpan(0, Arm26Constants.RegisterCount)) writer.Write(value);
        foreach (var value in _pipeline) writer.Write(value);
        foreach (var value in _prefetchAborts) writer.Write(value);
        if (model == Arm26Model.Arm3)
        {
            foreach (var value in _cacheWords) writer.Write(value);
            foreach (var value in _cacheTags) writer.Write(value);
            foreach (var value in _cacheValid) writer.Write(value);
        }
        else
        {
            // Le format v1 réserve la même place pour toutes les révisions.
            Span<byte> emptyCache = stackalloc byte[A3.CacheStateBytes];
            emptyCache.Clear();
            writer.Write(emptyCache);
        }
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
}
