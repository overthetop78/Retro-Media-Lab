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
}
