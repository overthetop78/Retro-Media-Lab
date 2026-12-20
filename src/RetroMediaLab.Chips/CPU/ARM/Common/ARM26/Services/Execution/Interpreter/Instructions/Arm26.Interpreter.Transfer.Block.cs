using RetroMediaLab.Chips.CPU.ARM.Common.ARM26.Contracts;
using System.Numerics;
using RetroMediaLab.Chips.CPU.ARM.Common.ARM26.Enums;
using Arm26Constants = RetroMediaLab.Chips.CPU.ARM.Common.ARM26.Constants.Arm26Constants;

namespace RetroMediaLab.Chips.CPU.ARM.Common.ARM26.Services;

public sealed partial class CpuArm26
{
    private void BlockTransfer(uint instruction)
    {
        var list = instruction & Arm26Constants.RegisterListMask;
        var span = (uint)((list == 0 ? Arm26Constants.RegisterCount : BitOperations.PopCount(list)) * Arm26Constants.WordBytes);
        BlockTransferDecoded(instruction, (int)((instruction >> Arm26Constants.BaseRegisterShift) & Arm26Constants.RegisterMask),
            list == 0 ? Arm26Constants.EmptyRegisterList : list, span);
    }

    private void BlockTransferDecoded(uint instruction, int baseRegister, uint list, uint span)
    {
        var increment = (instruction & Arm26Constants.AddOffset) != 0;
        var preIndex = (instruction & Arm26Constants.PreIndex) != 0;
        var writeBack = (instruction & Arm26Constants.WriteBack) != 0;
        var load = (instruction & Arm26Constants.Load) != 0;
        var restoreStatus = (instruction & Arm26Constants.BlockStatusTransfer) != 0;
        var hasPc = (list & Arm26Constants.EmptyRegisterList) != 0;
        var userRegisters = restoreStatus && (!load || !hasPc);
        var original = Operand(baseRegister, includeStatus: false);
        var updated = increment ? unchecked(original + span) : unchecked(original - span);
        var address = increment ? unchecked(original + (preIndex ? Arm26Constants.WordBytes : 0u))
            : unchecked(original - span + (preIndex ? 0u : Arm26Constants.WordBytes));
        if (!ValidDataAddress(address))
        {
            if (writeBack && baseRegister != Arm26Constants.ProgramCounter) _registers[baseRegister] = updated;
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
            var busAddress = address & Arm26Constants.AddressByteMask;
            if (load)
            {
                if (!ReadWord(busAddress, sequential, user, false, out var value)) aborted = true;
                if (!aborted)
                {
                    if (register == Arm26Constants.ProgramCounter) loadedPc = value;
                    else if (userRegisters) SetUserRegister(register, value);
                    else _registers[register] = value;
                    if (register == baseRegister && (!userRegisters || PhysicalBank(register, Mode) == Arm26Mode.User))
                        loadedBase = true;
                }
            }
            else
            {
                var value = userRegisters ? UserRegister(register) : Operand(register, pcOffset: Arm26Constants.StoredPcOffset);
                if (register == baseRegister && writeBack && sequential &&
                    (!userRegisters || PhysicalBank(register, Mode) == Arm26Mode.User)) value = updated;
                if (!WriteWord(busAddress, value, sequential, user)) aborted = true;
            }
            sequential = true;
            address = unchecked(address + Arm26Constants.WordBytes);
        }
        if (baseRegister != Arm26Constants.ProgramCounter)
        {
            if (aborted) _registers[baseRegister] = writeBack ? updated : original;
            else if (writeBack && !loadedBase) _registers[baseRegister] = updated;
        }
        if (load) MergeInternalCycle();
        if (aborted) DataAbort();
        else if (load && hasPc) SetProgramCounter(loadedPc, restoreStatus);
    }
}
