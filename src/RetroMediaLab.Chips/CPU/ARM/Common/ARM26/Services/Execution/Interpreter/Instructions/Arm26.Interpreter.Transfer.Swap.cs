using RetroMediaLab.Chips.CPU.ARM.Common.ARM26.Contracts;
using System.Numerics;
using RetroMediaLab.Chips.CPU.ARM.Common.ARM26.Enums;
using Arm26Constants = RetroMediaLab.Chips.CPU.ARM.Common.ARM26.Constants.Arm26Constants;

namespace RetroMediaLab.Chips.CPU.ARM.Common.ARM26.Services;

public sealed partial class CpuArm26
{
    private void Swap(uint instruction)
    {
        if (model == Arm26Model.Arm2) { UndefinedInstruction(); return; }
        var address = Operand((int)((instruction >> Arm26Constants.BaseRegisterShift) & Arm26Constants.RegisterMask), includeStatus: false);
        if (!ValidDataAddress(address)) { AddressException(); return; }
        var source = Operand((int)(instruction & Arm26Constants.RegisterMask), pcOffset: Arm26Constants.StoredPcOffset);
        var destination = (int)((instruction >> Arm26Constants.DestinationRegisterShift) & Arm26Constants.RegisterMask);
        var user = Mode == Arm26Mode.User;
        var success = false;
        uint value = 0;
        _nextFetchSequential = false;
        CompleteCacheFill();
        _busLocked = true;
        bus.SetBusLock(true);
        try
        {
            if ((instruction & Arm26Constants.ByteTransfer) != 0)
            {
                var read = ReadByte(address, user, out var octet);
                value = octet;
                success = read && WriteByte(address, (byte)source, user);
            }
            else
            {
                var read = ReadWord(address, false, user, false, out value);
                value = BitOperations.RotateRight(value, (int)(address & Arm26Constants.WordAlignmentMask) * Arm26Constants.ByteBits);
                success = read && WriteWord(address, source, false, user);
            }
        }
        finally
        {
            _busLocked = false;
            bus.SetBusLock(false);
        }
        if (!success) { DataAbort(); return; }
        InternalCycle();
        if (destination == Arm26Constants.ProgramCounter) SetProgramCounter(value);
        else _registers[destination] = value;
    }
}
