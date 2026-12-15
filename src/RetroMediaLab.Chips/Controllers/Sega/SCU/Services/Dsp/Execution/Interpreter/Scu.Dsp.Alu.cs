namespace RetroMediaLab.Chips.Controllers.Sega.SCU;
public sealed partial class Scu
{
    private void ExecuteDspAlu(uint instruction)
    {
        unchecked
        {
            uint operation = instruction >> DspAluShift;
            if (operation > DspAluRotateByte)
                return;
            uint accumulator = (uint)_dsp.AC.All;
            uint operand = (uint)_dsp.P.All;
            long upper = _dsp.AC.All & DspUpperMask;
            uint result;
            switch (operation)
            {
                case DspAluNop:
                    _dsp.ALU.All = _dsp.AC.All & DspValueMask;
                    return;
                case DspAluAnd:
                    result = accumulator & operand;
                    _dsp.ProgControlPort.C = 0;
                    break;
                case DspAluOr:
                    result = accumulator | operand;
                    _dsp.ProgControlPort.C = 0;
                    break;
                case DspAluXor:
                    result = accumulator ^ operand;
                    _dsp.ProgControlPort.C = 0;
                    break;
                case DspAluAdd:
                    result = accumulator + operand;
                    _dsp.ProgControlPort.C = (uint)(((ulong)accumulator + operand) >> DspCarry32Shift);
                    _dsp.ProgControlPort.V = (~(accumulator ^ operand) & (accumulator ^ result) & DspLowSignMask) != 0 ? 1u : 0u;
                    break;
                case DspAluSubtract:
                    result = accumulator - operand;
                    _dsp.ProgControlPort.C = accumulator < operand ? 1u : 0u;
                    _dsp.ProgControlPort.V = ((accumulator ^ operand) & (accumulator ^ result) & DspLowSignMask) != 0 ? 1u : 0u;
                    break;
                case DspAluAdd48:
                    long left = _dsp.AC.All & DspValueMask;
                    long right = _dsp.P.All & DspValueMask;
                    long sum = left + right;
                    _dsp.ALU.All = sum & DspValueMask;
                    _dsp.ProgControlPort.C = (uint)(sum >> DspCarry48Shift) & 1;
                    _dsp.ProgControlPort.V = (~(left ^ right) & (left ^ sum) & DspSignMask) != 0 ? 1u : 0u;
                    _dsp.ProgControlPort.Z = _dsp.ALU.All == 0 ? 1u : 0u;
                    _dsp.ProgControlPort.S = (uint)(_dsp.ALU.All >> DspSign48Shift);
                    return;
                case DspAluShiftRight:
                    result = (uint)((int)accumulator >> 1);
                    _dsp.ProgControlPort.C = accumulator & 1;
                    break;
                case DspAluRotateRight:
                    result = (accumulator >> 1) | (accumulator << DspRotateBitShift);
                    _dsp.ProgControlPort.C = accumulator & 1;
                    break;
                case DspAluShiftLeft:
                    result = accumulator << 1;
                    _dsp.ProgControlPort.C = accumulator >> DspRotateBitShift;
                    break;
                case DspAluRotateLeft:
                    result = (accumulator << 1) | (accumulator >> DspRotateBitShift);
                    _dsp.ProgControlPort.C = accumulator >> DspRotateBitShift;
                    break;
                case DspAluRotateByte:
                    result = (accumulator << DspRotateByteShift) | (accumulator >> DspRotateByteCarryShift);
                    _dsp.ProgControlPort.C = (accumulator >> DspRotateByteCarryShift) & 1;
                    break;
                default:
                    return;
            }

            _dsp.ALU.All = upper | result;
            _dsp.ProgControlPort.Z = result == 0 ? 1u : 0u;
            _dsp.ProgControlPort.S = result >> DspRotateBitShift;
        }
    }
}
