using RetroMediaLab.Chips.CPU.ARM.Common.ARM26.Contracts;
using RetroMediaLab.Chips.CPU.ARM.Common.ARM26.Enums;
using Arm26Constants = RetroMediaLab.Chips.CPU.ARM.Common.ARM26.Constants.Arm26Constants;

namespace RetroMediaLab.Chips.CPU.ARM.Common.ARM26.Services;

public sealed partial class CpuArm26
{
    private void SetStatus(uint value, bool deferBankReads = false)
    {
        var previous = Mode;
        var allowed = previous == Arm26Mode.User ? Arm26Constants.FlagsMask : Arm26Constants.StatusMask;
        var next = (_status & ~allowed) | (value & allowed);
        if ((next & Arm26Constants.ModeMask) != (_status & Arm26Constants.ModeMask))
        {
            for (var register = Arm26Constants.FiqFirstBankedRegister; register < Arm26Constants.ProgramCounter; register++)
                _banks[(int)PhysicalBank(register, previous), register - Arm26Constants.FiqFirstBankedRegister] = _registers[register];
            _status = next;
            for (var register = Arm26Constants.FiqFirstBankedRegister; register < Arm26Constants.ProgramCounter; register++)
                _registers[register] = _banks[(int)PhysicalBank(register, Mode), register - Arm26Constants.FiqFirstBankedRegister];
            if (deferBankReads && model == Arm26Model.Arm2) _deferredOperandMode = previous;
        }
        else _status = next;
    }

    private void SetMode(Arm26Mode mode)
    {
        // Une exception peut changer de mode depuis User, indépendamment des droits du programme.
        var previous = Mode;
        if (previous == mode) return;
        for (var register = Arm26Constants.FiqFirstBankedRegister; register < Arm26Constants.ProgramCounter; register++)
            _banks[(int)PhysicalBank(register, previous), register - Arm26Constants.FiqFirstBankedRegister] = _registers[register];
        _status = (_status & ~Arm26Constants.ModeMask) | (uint)mode;
        for (var register = Arm26Constants.FiqFirstBankedRegister; register < Arm26Constants.ProgramCounter; register++)
            _registers[register] = _banks[(int)PhysicalBank(register, mode), register - Arm26Constants.FiqFirstBankedRegister];
    }

    private void SetNz(uint result)
    {
        _status = (_status & ~(Arm26Constants.Negative | Arm26Constants.Zero)) | (result & Arm26Constants.Negative) | (result == 0 ? Arm26Constants.Zero : 0);
    }

    private void SetLogicalFlags(uint result, bool carry)
    {
        _status = (_status & ~(Arm26Constants.Negative | Arm26Constants.Zero | Arm26Constants.Carry)) |
            (result & Arm26Constants.Negative) | (result == 0 ? Arm26Constants.Zero : 0u) | (carry ? Arm26Constants.Carry : 0u);
    }

    private void SetArithmeticFlags(uint result, bool carry, bool overflow)
    {
        _status = (_status & ~Arm26Constants.FlagsMask) | (result & Arm26Constants.Negative) |
            (result == 0 ? Arm26Constants.Zero : 0u) | (carry ? Arm26Constants.Carry : 0u) | (overflow ? Arm26Constants.Overflow : 0u);
    }

    private void SetCarry(bool value) => _status = value ? _status | Arm26Constants.Carry : _status & ~Arm26Constants.Carry;

    private void SetOverflow(bool value) => _status = value ? _status | Arm26Constants.Overflow : _status & ~Arm26Constants.Overflow;
}
