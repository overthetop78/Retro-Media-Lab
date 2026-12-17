using RetroMediaLab.Chips.CPU.ARM.Common.ARM26.Enums;
using C = RetroMediaLab.Chips.CPU.ARM.Common.ARM26.Constants.Arm26Constants;

namespace RetroMediaLab.Chips.CPU.ARM.Common.ARM26.Services;

public sealed partial class CpuArm26
{
    public uint GetRegister(int register)
    {
        if ((uint)register >= C.RegisterCount) throw new ArgumentOutOfRangeException(nameof(register));
        return register == C.ProgramCounter ? ((_address + C.OperandPcOffset) & C.AddressMask) | _status : _registers[register];
    }

    private uint Operand(int register, bool includeStatus = true, int pcOffset = C.OperandPcOffset)
    {
        if (register == C.ProgramCounter)
            return ((InstructionAddress + (uint)pcOffset) & C.AddressMask) | (includeStatus ? _status : 0);
        if (register < C.FiqFirstBankedRegister || _operandMode == Mode)
            return _registers[register];
        var bank = PhysicalBank(register, _operandMode);
        return bank == PhysicalBank(register, Mode)
            ? _registers[register] : _banks[(int)bank, register - C.FiqFirstBankedRegister];
    }

    private static Arm26Mode PhysicalBank(int register, Arm26Mode mode) =>
        register < C.FiqFirstBankedRegister || (register < C.StackRegister && mode != Arm26Mode.Fiq)
            ? Arm26Mode.User : mode;

    private uint UserRegister(int register)
    {
        if (register == C.ProgramCounter) return Operand(register, pcOffset: C.StoredPcOffset);
        return register < C.FiqFirstBankedRegister || PhysicalBank(register, Mode) == Arm26Mode.User
            ? _registers[register] : _banks[(int)Arm26Mode.User, register - C.FiqFirstBankedRegister];
    }

    private void SetUserRegister(int register, uint value)
    {
        if (register < C.FiqFirstBankedRegister || PhysicalBank(register, Mode) == Arm26Mode.User)
            _registers[register] = value;
        else _banks[(int)Arm26Mode.User, register - C.FiqFirstBankedRegister] = value;
    }
}
