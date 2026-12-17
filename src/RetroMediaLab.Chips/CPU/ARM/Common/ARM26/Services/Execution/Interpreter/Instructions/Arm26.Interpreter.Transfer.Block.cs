using System.Numerics;
using RetroMediaLab.Chips.CPU.ARM.Common.ARM26.Enums;
using C = RetroMediaLab.Chips.CPU.ARM.Common.ARM26.Constants.Arm26Constants;

namespace RetroMediaLab.Chips.CPU.ARM.Common.ARM26.Services;

public sealed partial class CpuArm26
{
    private void BlockTransfer(uint instruction)
    {
        var list = instruction & C.RegisterListMask;
        var span = (uint)((list == 0 ? C.RegisterCount : BitOperations.PopCount(list)) * C.WordBytes);
        BlockTransferDecoded(instruction, (int)((instruction >> C.BaseRegisterShift) & C.RegisterMask),
            list == 0 ? C.EmptyRegisterList : list, span);
    }

    private void BlockTransferDecoded(uint instruction, int baseRegister, uint list, uint span)
    {
        var increment = (instruction & C.AddOffset) != 0;
        var preIndex = (instruction & C.PreIndex) != 0;
        var writeBack = (instruction & C.WriteBack) != 0;
        var load = (instruction & C.Load) != 0;
        var restoreStatus = (instruction & C.BlockStatusTransfer) != 0;
        var hasPc = (list & C.EmptyRegisterList) != 0;
        var userRegisters = restoreStatus && (!load || !hasPc);
        var original = Operand(baseRegister, includeStatus: false);
        var updated = increment ? unchecked(original + span) : unchecked(original - span);
        var address = increment ? unchecked(original + (preIndex ? C.WordBytes : 0u))
            : unchecked(original - span + (preIndex ? 0u : C.WordBytes));
        if (!ValidDataAddress(address))
        {
            if (writeBack && baseRegister != C.ProgramCounter) _registers[baseRegister] = updated;
            AddressException();
            return;
        }
        var user = Mode == Arm26Mode.User;
        var aborted = false;
        var sequential = false;
        var loadedBase = false;
        uint loadedPc = 0;
        _nextFetchSequential = false;
        for (var remaining = list; remaining != 0; remaining &= remaining - 1u)
        {
            var register = BitOperations.TrailingZeroCount(remaining);
            var busAddress = address & C.AddressByteMask;
            if (load)
            {
                if (!ReadWord(busAddress, sequential, user, false, out var value)) aborted = true;
                if (!aborted)
                {
                    if (register == C.ProgramCounter) loadedPc = value;
                    else if (userRegisters) SetUserRegister(register, value);
                    else _registers[register] = value;
                    if (register == baseRegister && (!userRegisters || PhysicalBank(register, Mode) == Arm26Mode.User))
                        loadedBase = true;
                }
            }
            else
            {
                var value = userRegisters ? UserRegister(register) : Operand(register, pcOffset: C.StoredPcOffset);
                if (register == baseRegister && writeBack && sequential &&
                    (!userRegisters || PhysicalBank(register, Mode) == Arm26Mode.User)) value = updated;
                if (!WriteWord(busAddress, value, sequential, user)) aborted = true;
            }
            sequential = true;
            address = unchecked(address + C.WordBytes);
        }
        if (baseRegister != C.ProgramCounter)
        {
            if (aborted) _registers[baseRegister] = writeBack ? updated : original;
            else if (writeBack && !loadedBase) _registers[baseRegister] = updated;
        }
        if (load) MergeInternalCycle();
        if (aborted) DataAbort();
        else if (load && hasPc) SetProgramCounter(loadedPc, restoreStatus);
    }
}
