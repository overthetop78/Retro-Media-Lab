using System.Numerics;
using RetroMediaLab.Chips.CPU.ARM.Common.ARM26.Enums;
using C = RetroMediaLab.Chips.CPU.ARM.Common.ARM26.Constants.Arm26Constants;

namespace RetroMediaLab.Chips.CPU.ARM.Common.ARM26.Services;

public sealed partial class CpuArm26
{
    private void SingleTransfer(uint instruction) =>
        SingleTransferDecoded(instruction,
            (int)((instruction >> C.BaseRegisterShift) & C.RegisterMask),
            (int)((instruction >> C.DestinationRegisterShift) & C.RegisterMask));

    private void SingleTransferDecoded(uint instruction, int baseRegister, int destination)
    {
        var preIndex = (instruction & C.PreIndex) != 0;
        var writeBack = !preIndex || (instruction & C.WriteBack) != 0;
        var user = Mode == Arm26Mode.User || (!preIndex && (instruction & C.WriteBack) != 0);
        var byteTransfer = (instruction & C.ByteTransfer) != 0;
        var load = (instruction & C.Load) != 0;
        var offset = instruction & C.TransferOffsetMask;
        if ((instruction & C.ImmediateOperand) != 0)
        {
            var carry = (_status & C.Carry) != 0;
            offset = Shift(Operand((int)(instruction & C.RegisterMask)),
                (ArmShiftType)((instruction >> C.ShiftTypeShift) & C.ShiftTypeMask),
                (int)((instruction >> C.ImmediateShiftShift) & C.ImmediateShiftMask), true, ref carry);
        }
        var original = Operand(baseRegister, includeStatus: false);
        var updated = (instruction & C.AddOffset) != 0 ? unchecked(original + offset) : unchecked(original - offset);
        var address = preIndex ? updated : original;
        if (!ValidDataAddress(address)) { AddressException(); return; }
        _nextFetchSequential = false;
        uint value;
        bool success;
        if (load)
        {
            if (byteTransfer)
            {
                success = ReadByte(address, user, out var octet);
                value = octet;
            }
            else
            {
                success = ReadWord(address, false, user, false, out value);
                value = BitOperations.RotateRight(value, (int)(address & C.WordAlignmentMask) * C.ByteBits);
            }
        }
        else
        {
            value = Operand(destination, pcOffset: C.StoredPcOffset);
            success = byteTransfer ? WriteByte(address, (byte)value, user)
                : WriteWord(address, value, false, user);
        }
        // Les ARM2/ARM3 abandonnent le transfert simple sans modifier les registres.
        if (!success) { DataAbort(); return; }
        if (writeBack && baseRegister != C.ProgramCounter) _registers[baseRegister] = updated;
        if (!load) return;
        MergeInternalCycle();
        if (destination == C.ProgramCounter) SetProgramCounter(value);
        else _registers[destination] = value;
    }
}
