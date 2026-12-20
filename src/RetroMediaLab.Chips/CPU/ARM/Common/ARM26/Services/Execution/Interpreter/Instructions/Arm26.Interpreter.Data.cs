using System.Numerics;
using RetroMediaLab.Chips.CPU.ARM.Common.ARM26.Enums;
using Arm26Constants = RetroMediaLab.Chips.CPU.ARM.Common.ARM26.Constants.Arm26Constants;

namespace RetroMediaLab.Chips.CPU.ARM.Common.ARM26.Services;

public sealed partial class CpuArm26
{
    private void DataProcessing(uint instruction) =>
        DataProcessingDecoded(instruction,
            (ArmDataOperation)((instruction >> Arm26Constants.OperationShift) & Arm26Constants.OperationMask),
            (int)((instruction >> Arm26Constants.DestinationRegisterShift) & Arm26Constants.RegisterMask),
            (int)((instruction >> Arm26Constants.BaseRegisterShift) & Arm26Constants.RegisterMask));

    private void DataProcessingDecoded(uint instruction, ArmDataOperation operation, int destination, int baseRegister)
    {
        var left = Operand(baseRegister, includeStatus: false);
        // Les opérations sans modification de PSR ni écriture de R15
        // n'ont pas besoin de calculer les retenues ou débordements.
        var test = operation is >= ArmDataOperation.Test and <= ArmDataOperation.CompareNegative;
        if (!test && destination != Arm26Constants.ProgramCounter && (instruction & Arm26Constants.SetFlags) == 0)
        {
            var fastRight = DataOperandValue(instruction);
            var carryBit = operation is ArmDataOperation.AddCarry or ArmDataOperation.SubtractCarry or
                ArmDataOperation.ReverseSubtractCarry ? CarryBit() : 0u;
            _registers[destination] = unchecked(operation switch
            {
                ArmDataOperation.And => left & fastRight,
                ArmDataOperation.ExclusiveOr => left ^ fastRight,
                ArmDataOperation.Subtract => left - fastRight,
                ArmDataOperation.ReverseSubtract => fastRight - left,
                ArmDataOperation.Add => left + fastRight,
                ArmDataOperation.AddCarry => left + fastRight + carryBit,
                ArmDataOperation.SubtractCarry => left - fastRight - (1u - carryBit),
                ArmDataOperation.ReverseSubtractCarry => fastRight - left - (1u - carryBit),
                ArmDataOperation.Or => left | fastRight,
                ArmDataOperation.Move => fastRight,
                ArmDataOperation.BitClear => left & ~fastRight,
                _ => ~fastRight
            });
            return;
        }
        var right = DataOperand(instruction, out var carry);
        var overflow = (_status & Arm26Constants.Overflow) != 0;
        var carryIn = (_status & Arm26Constants.Carry) != 0;
        var arithmetic = false;
        uint result;
        switch (operation)
        {
            case ArmDataOperation.And:
            case ArmDataOperation.Test: result = left & right; break;
            case ArmDataOperation.ExclusiveOr:
            case ArmDataOperation.TestEqual: result = left ^ right; break;
            case ArmDataOperation.Subtract:
            case ArmDataOperation.Compare:
                result = AddWithCarry(left, ~right, true, out carry, out overflow); arithmetic = true; break;
            case ArmDataOperation.ReverseSubtract:
                result = AddWithCarry(right, ~left, true, out carry, out overflow); arithmetic = true; break;
            case ArmDataOperation.Add:
            case ArmDataOperation.CompareNegative:
                result = AddWithCarry(left, right, false, out carry, out overflow); arithmetic = true; break;
            case ArmDataOperation.AddCarry:
                result = AddWithCarry(left, right, carryIn, out carry, out overflow); arithmetic = true; break;
            case ArmDataOperation.SubtractCarry:
                result = AddWithCarry(left, ~right, carryIn, out carry, out overflow); arithmetic = true; break;
            case ArmDataOperation.ReverseSubtractCarry:
                result = AddWithCarry(right, ~left, carryIn, out carry, out overflow); arithmetic = true; break;
            case ArmDataOperation.Or: result = left | right; break;
            case ArmDataOperation.Move: result = right; break;
            case ArmDataOperation.BitClear: result = left & ~right; break;
            default: result = ~right; break;
        }
        if (test && destination == Arm26Constants.ProgramCounter)
        {
            SetStatus(result, deferBankReads: true);
            return;
        }
        if (!test && destination == Arm26Constants.ProgramCounter)
        {
            SetProgramCounter(result, (instruction & Arm26Constants.SetFlags) != 0);
            return;
        }
        if (test || (instruction & Arm26Constants.SetFlags) != 0)
        {
            if (arithmetic) SetArithmeticFlags(result, carry, overflow);
            else SetLogicalFlags(result, carry);
        }
        if (!test) _registers[destination] = result;
    }

    private uint CarryBit() => (_status & Arm26Constants.Carry) != 0 ? 1u : 0u;

    // Sans écriture du PSR, le résultat de la retenue du shifter est inutile.
    // RRX continue néanmoins à lire C, et les décalages par registre à fusionner leur cycle.
    private uint DataOperandValue(uint instruction)
    {
        if ((instruction & Arm26Constants.ImmediateOperand) != 0)
            return BitOperations.RotateRight(instruction & Arm26Constants.ByteMask,
                (int)((instruction >> Arm26Constants.RotateShift) & Arm26Constants.RotateMask) * Arm26Constants.RotateUnit);
        if ((instruction & (Arm26Constants.RegisterShift | (Arm26Constants.ImmediateShiftMask << Arm26Constants.ImmediateShiftShift) |
            (Arm26Constants.ShiftTypeMask << Arm26Constants.ShiftTypeShift))) == 0)
            return Operand((int)(instruction & Arm26Constants.RegisterMask));
        return DataOperand(instruction, out _);
    }

    private uint DataOperand(uint instruction, out bool carry)
    {
        carry = (_status & Arm26Constants.Carry) != 0;
        if ((instruction & Arm26Constants.ImmediateOperand) != 0)
        {
            var rotation = (int)((instruction >> Arm26Constants.RotateShift) & Arm26Constants.RotateMask) * Arm26Constants.RotateUnit;
            var immediate = BitOperations.RotateRight(instruction & Arm26Constants.ByteMask, rotation);
            if (rotation != 0) carry = (immediate & Arm26Constants.Negative) != 0;
            return immediate;
        }
        var registerShift = (instruction & Arm26Constants.RegisterShift) != 0;
        var amount = registerShift
            ? (int)(Operand((int)((instruction >> Arm26Constants.ShiftRegisterShift) & Arm26Constants.RegisterMask)) & Arm26Constants.ByteMask)
            : (int)((instruction >> Arm26Constants.ImmediateShiftShift) & Arm26Constants.ImmediateShiftMask);
        var value = Operand((int)(instruction & Arm26Constants.RegisterMask),
            pcOffset: registerShift ? Arm26Constants.StoredPcOffset : Arm26Constants.OperandPcOffset);
        if (registerShift) MergeInternalCycle();
        return Shift(value, (ArmShiftType)((instruction >> Arm26Constants.ShiftTypeShift) & Arm26Constants.ShiftTypeMask),
            amount, !registerShift, ref carry);
    }
}
