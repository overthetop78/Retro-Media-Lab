using RetroMediaLab.Chips.CPU.ARM.Common.ARM26.Contracts;
using System.Numerics;
using RetroMediaLab.Chips.CPU.ARM.Common.ARM26.Enums;
using Arm26Constants = RetroMediaLab.Chips.CPU.ARM.Common.ARM26.Constants.Arm26Constants;

namespace RetroMediaLab.Chips.CPU.ARM.Common.ARM26.Services;

public sealed partial class CpuArm26
{
    private void SingleTransfer(uint instruction)
    {
        var baseRegister = (int)(
            (instruction >> Arm26Constants.BaseRegisterShift) &
            Arm26Constants.RegisterMask);

        var destination = (int)(
            (instruction >> Arm26Constants.DestinationRegisterShift) &
            Arm26Constants.RegisterMask);

        if (IsSimpleWordTransfer(
            instruction, baseRegister, destination))
        {
            var displacement = WordTransferDisplacement(instruction);

            if ((instruction & Arm26Constants.Load) != 0)
                LoadWordImmediate(baseRegister, destination, displacement);
            else
                StoreWordImmediate(baseRegister, destination, displacement);

            return;
        }

        SingleTransferDecoded(
            instruction, baseRegister, destination);
    }

    private static bool IsSimpleWordTransfer(
        uint instruction,
        int baseRegister,
        int destination)
    {
        const uint mask =
            Arm26Constants.ImmediateOperand |
            Arm26Constants.PreIndex |
            Arm26Constants.WriteBack |
            Arm26Constants.ByteTransfer;

        return (instruction & mask) == Arm26Constants.PreIndex &&
               baseRegister != Arm26Constants.ProgramCounter &&
               destination != Arm26Constants.ProgramCounter;
    }

    private static int WordTransferDisplacement(uint instruction)
    {
        var offset = (int)(instruction & Arm26Constants.TransferOffsetMask);

        return (instruction & Arm26Constants.AddOffset) != 0
            ? offset
            : -offset;
    }

    private void LoadWordImmediate(
        int baseRegister,
        int destination,
        int displacement)
    {
        var address = unchecked(
            Operand(baseRegister, includeStatus: false) +
            (uint)displacement);

        if (!ValidDataAddress(address))
        {
            AddressException();
            return;
        }

        _nextFetchSequential = false;

        if (!ReadWord(
            address,
            false,
            Mode == Arm26Mode.User,
            false,
            out var value))
        {
            DataAbort();
            return;
        }

        value = BitOperations.RotateRight(
            value,
            (int)(address & Arm26Constants.WordAlignmentMask) * Arm26Constants.ByteBits);

        MergeInternalCycle();

        _registers[destination] = value;
    }

    private void StoreWordImmediate(
        int baseRegister,
        int source,
        int displacement)
    {
        var address = unchecked(
            Operand(baseRegister, includeStatus: false) +
            (uint)displacement);

        if (!ValidDataAddress(address))
        {
            AddressException();
            return;
        }

        _nextFetchSequential = false;

        var value = Operand(source, pcOffset: Arm26Constants.StoredPcOffset);

        if (!WriteWord(
            address,
            value,
            false,
            Mode == Arm26Mode.User))
        {
            DataAbort();
        }
    }

    private void SingleTransferDecoded(uint instruction, int baseRegister, int destination)
    {
        var preIndex = (instruction & Arm26Constants.PreIndex) != 0;
        var writeBack = !preIndex || (instruction & Arm26Constants.WriteBack) != 0;
        var user = Mode == Arm26Mode.User || (!preIndex && (instruction & Arm26Constants.WriteBack) != 0);
        var byteTransfer = (instruction & Arm26Constants.ByteTransfer) != 0;
        var load = (instruction & Arm26Constants.Load) != 0;
        var offset = instruction & Arm26Constants.TransferOffsetMask;
        if ((instruction & Arm26Constants.ImmediateOperand) != 0)
        {
            var carry = (_status & Arm26Constants.Carry) != 0;
            offset = Shift(Operand((int)(instruction & Arm26Constants.RegisterMask)),
                (ArmShiftType)((instruction >> Arm26Constants.ShiftTypeShift) & Arm26Constants.ShiftTypeMask),
                (int)((instruction >> Arm26Constants.ImmediateShiftShift) & Arm26Constants.ImmediateShiftMask), true, ref carry);
        }
        var original = Operand(baseRegister, includeStatus: false);
        var updated = (instruction & Arm26Constants.AddOffset) != 0 ? unchecked(original + offset) : unchecked(original - offset);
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
                value = BitOperations.RotateRight(value, (int)(address & Arm26Constants.WordAlignmentMask) * Arm26Constants.ByteBits);
            }
        }
        else
        {
            value = Operand(destination, pcOffset: Arm26Constants.StoredPcOffset);
            success = byteTransfer ? WriteByte(address, (byte)value, user)
                : WriteWord(address, value, false, user);
        }
        // Les ARM2/ARM3 abandonnent le transfert simple sans modifier les registres.
        if (!success) { DataAbort(); return; }
        if (writeBack && baseRegister != Arm26Constants.ProgramCounter) _registers[baseRegister] = updated;
        if (!load) return;
        MergeInternalCycle();
        if (destination == Arm26Constants.ProgramCounter) SetProgramCounter(value);
        else _registers[destination] = value;
    }
}
