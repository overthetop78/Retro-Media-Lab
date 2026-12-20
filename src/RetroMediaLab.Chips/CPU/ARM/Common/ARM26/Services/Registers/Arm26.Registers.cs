using RetroMediaLab.Chips.CPU.ARM.Common.ARM26.Contracts;
using RetroMediaLab.Chips.CPU.ARM.Common.ARM26.Enums;
using Arm26Constants = RetroMediaLab.Chips.CPU.ARM.Common.ARM26.Constants.Arm26Constants;

namespace RetroMediaLab.Chips.CPU.ARM.Common.ARM26.Services;

public sealed partial class CpuArm26
{
    public uint GetRegister(int register)
    {
        if ((uint)register >= Arm26Constants.RegisterCount) throw new ArgumentOutOfRangeException(nameof(register));
        return register == Arm26Constants.ProgramCounter ? ((_address + Arm26Constants.OperandPcOffset) & Arm26Constants.AddressMask) | _status : _registers[register];
    }

    private uint Operand(int register, bool includeStatus = true, int pcOffset = Arm26Constants.OperandPcOffset)
    {
        if (register == Arm26Constants.ProgramCounter)
            return ((InstructionAddress + (uint)pcOffset) & Arm26Constants.AddressMask) | (includeStatus ? _status : 0);
        if (register < Arm26Constants.FiqFirstBankedRegister || _operandMode == Mode)
            return _registers[register];
        var bank = PhysicalBank(register, _operandMode);
        return bank == PhysicalBank(register, Mode)
            ? _registers[register] : _banks[(int)bank, register - Arm26Constants.FiqFirstBankedRegister];
    }

    private static Arm26Mode PhysicalBank(int register, Arm26Mode mode) =>
        register < Arm26Constants.FiqFirstBankedRegister || (register < Arm26Constants.StackRegister && mode != Arm26Mode.Fiq)
            ? Arm26Mode.User : mode;

    private uint UserRegister(int register)
    {
        if (register == Arm26Constants.ProgramCounter) return Operand(register, pcOffset: Arm26Constants.StoredPcOffset);
        return register < Arm26Constants.FiqFirstBankedRegister || PhysicalBank(register, Mode) == Arm26Mode.User
            ? _registers[register] : _banks[(int)Arm26Mode.User, register - Arm26Constants.FiqFirstBankedRegister];
    }

    private void SetUserRegister(int register, uint value)
    {
        if (register < Arm26Constants.FiqFirstBankedRegister || PhysicalBank(register, Mode) == Arm26Mode.User)
            _registers[register] = value;
        else _banks[(int)Arm26Mode.User, register - Arm26Constants.FiqFirstBankedRegister] = value;
    }
}
