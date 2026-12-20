using RetroMediaLab.Chips.CPU.ARM.Common.ARM26.Contracts;
using RetroMediaLab.Chips.CPU.ARM.Common.ARM26.Enums;
using Arm26Constants = RetroMediaLab.Chips.CPU.ARM.Common.ARM26.Constants.Arm26Constants;
using A3 = RetroMediaLab.Chips.CPU.ARM.ARM3.Constants.Arm3Constants;

namespace RetroMediaLab.Chips.CPU.ARM.Common.ARM26.Services;

public sealed partial class CpuArm26
{
    private bool ReadWord(uint address, bool sequential, bool userMode, bool instruction, out uint value)
    {
        if (model == Arm26Model.Arm3 && !_busLocked && (_cacheControl & A3.CacheEnable) != 0)
            return ReadCachedWord(address, userMode, instruction, sequential, out value);
        if (_cacheFillLine != A3.NoPendingCacheLine) CompleteCacheFill();
        Cycles++;
        return bus.TryReadWord(address, sequential, userMode, instruction, out value);
    }

    private bool ReadByte(uint address, bool userMode, out byte value)
    {
        if (model == Arm26Model.Arm3 && !_busLocked && (_cacheControl & A3.CacheEnable) != 0 && CachedByteAddress(address, userMode))
        {
            var success = ReadCachedWord(address & ~Arm26Constants.WordAlignmentMask, userMode, false, false, out var word);
            value = (byte)(word >> ((int)(address & Arm26Constants.WordAlignmentMask) * Arm26Constants.ByteBits));
            return success;
        }
        if (_cacheFillLine != A3.NoPendingCacheLine) CompleteCacheFill();
        Cycles++;
        return bus.TryReadByte(address, userMode, out value);
    }

    private bool WriteWord(uint address, uint value, bool sequential, bool userMode)
    {
        if (_cacheFillLine != A3.NoPendingCacheLine) CompleteCacheFill();
        Cycles++;
        var success = bus.TryWriteWord(address, value, sequential, userMode);
        if (success && model == Arm26Model.Arm3) UpdateCache(address, value, false, userMode);
        return success;
    }

    private bool WriteByte(uint address, byte value, bool userMode)
    {
        if (_cacheFillLine != A3.NoPendingCacheLine) CompleteCacheFill();
        Cycles++;
        var success = bus.TryWriteByte(address, value, userMode);
        if (success && model == Arm26Model.Arm3) UpdateCache(address, value, true, userMode);
        return success;
    }
}
