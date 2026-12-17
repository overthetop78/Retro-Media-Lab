using RetroMediaLab.Chips.CPU.ARM.Common.ARM26.Enums;
using C = RetroMediaLab.Chips.CPU.ARM.Common.ARM26.Constants.Arm26Constants;

namespace RetroMediaLab.Chips.CPU.ARM.Common.ARM26.Services;

public sealed partial class CpuArm26
{
    private void SetStatus(uint value, bool deferBankReads = false)
    {
        var previous = Mode;
        var allowed = previous == Arm26Mode.User ? C.FlagsMask : C.StatusMask;
        var next = (_status & ~allowed) | (value & allowed);
        if ((next & C.ModeMask) != (_status & C.ModeMask))
        {
            for (var register = C.FiqFirstBankedRegister; register < C.ProgramCounter; register++)
                _banks[(int)PhysicalBank(register, previous), register - C.FiqFirstBankedRegister] = _registers[register];
            _status = next;
            for (var register = C.FiqFirstBankedRegister; register < C.ProgramCounter; register++)
                _registers[register] = _banks[(int)PhysicalBank(register, Mode), register - C.FiqFirstBankedRegister];
            if (deferBankReads && model == Arm26Model.Arm2) _deferredOperandMode = previous;
        }
        else _status = next;
    }

    private void SetMode(Arm26Mode mode)
    {
        // Une exception peut changer de mode depuis User, indépendamment des droits du programme.
        var previous = Mode;
        if (previous == mode) return;
        for (var register = C.FiqFirstBankedRegister; register < C.ProgramCounter; register++)
            _banks[(int)PhysicalBank(register, previous), register - C.FiqFirstBankedRegister] = _registers[register];
        _status = (_status & ~C.ModeMask) | (uint)mode;
        for (var register = C.FiqFirstBankedRegister; register < C.ProgramCounter; register++)
            _registers[register] = _banks[(int)PhysicalBank(register, mode), register - C.FiqFirstBankedRegister];
    }

    private void SetNz(uint result)
    {
        _status = (_status & ~(C.Negative | C.Zero)) | (result & C.Negative) | (result == 0 ? C.Zero : 0);
    }

    private void SetLogicalFlags(uint result, bool carry)
    {
        _status = (_status & ~(C.Negative | C.Zero | C.Carry)) |
            (result & C.Negative) | (result == 0 ? C.Zero : 0u) | (carry ? C.Carry : 0u);
    }

    private void SetArithmeticFlags(uint result, bool carry, bool overflow)
    {
        _status = (_status & ~C.FlagsMask) | (result & C.Negative) |
            (result == 0 ? C.Zero : 0u) | (carry ? C.Carry : 0u) | (overflow ? C.Overflow : 0u);
    }

    private void SetCarry(bool value) => _status = value ? _status | C.Carry : _status & ~C.Carry;

    private void SetOverflow(bool value) => _status = value ? _status | C.Overflow : _status & ~C.Overflow;
}
