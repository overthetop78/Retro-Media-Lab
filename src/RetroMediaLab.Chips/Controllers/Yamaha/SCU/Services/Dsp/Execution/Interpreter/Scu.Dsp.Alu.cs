namespace RetroMediaLab.Chips.Controllers.Yamaha.SCU;
public sealed partial class Scu
{
    private void ExecuteDspAlu(uint instruction)
    {
        unchecked
        {
            uint operation = instruction >> DspAluShift;
            if (operation > DspAluRotateByte)
                return;
            uint accumulator = (uint)_dspHardware.AC.All;
            uint operand = (uint)_dspHardware.P.All;
            long upper = _dspHardware.AC.All & DspUpperMask;
            uint result;
            switch (operation)
            {
                case DspAluNop:
                    _dspHardware.ALU.All = _dspHardware.AC.All & DspValueMask;
                    return;
                case DspAluAnd:
                    result = accumulator & operand;
                    _dspHardware.ProgControlPort.C = 0;
                    break;
                case DspAluOr:
                    result = accumulator | operand;
                    _dspHardware.ProgControlPort.C = 0;
                    break;
                case DspAluXor:
                    result = accumulator ^ operand;
                    _dspHardware.ProgControlPort.C = 0;
                    break;
                case DspAluAdd:
                    result = accumulator + operand;
                    _dspHardware.ProgControlPort.C = (uint)(((ulong)accumulator + operand) >> DspCarry32Shift);
                    _dspHardware.ProgControlPort.V = (~(accumulator ^ operand) & (accumulator ^ result) & DspLowSignMask) != 0 ? 1u : 0u;
                    break;
                case DspAluSubtract:
                    result = accumulator - operand;
                    _dspHardware.ProgControlPort.C = accumulator < operand ? 1u : 0u;
                    _dspHardware.ProgControlPort.V = ((accumulator ^ operand) & (accumulator ^ result) & DspLowSignMask) != 0 ? 1u : 0u;
                    break;
                case DspAluAdd48:
                    long left = _dspHardware.AC.All & DspValueMask;
                    long right = _dspHardware.P.All & DspValueMask;
                    long sum = left + right;
                    _dspHardware.ALU.All = sum & DspValueMask;
                    _dspHardware.ProgControlPort.C = (uint)(sum >> DspCarry48Shift) & 1;
                    _dspHardware.ProgControlPort.V = (~(left ^ right) & (left ^ sum) & DspSignMask) != 0 ? 1u : 0u;
                    _dspHardware.ProgControlPort.Z = _dspHardware.ALU.All == 0 ? 1u : 0u;
                    _dspHardware.ProgControlPort.S = (uint)(_dspHardware.ALU.All >> DspSign48Shift);
                    return;
                case DspAluShiftRight:
                    result = (uint)((int)accumulator >> 1);
                    _dspHardware.ProgControlPort.C = accumulator & 1;
                    break;
                case DspAluRotateRight:
                    result = (accumulator >> 1) | (accumulator << DspRotateBitShift);
                    _dspHardware.ProgControlPort.C = accumulator & 1;
                    break;
                case DspAluShiftLeft:
                    result = accumulator << 1;
                    _dspHardware.ProgControlPort.C = accumulator >> DspRotateBitShift;
                    break;
                case DspAluRotateLeft:
                    result = (accumulator << 1) | (accumulator >> DspRotateBitShift);
                    _dspHardware.ProgControlPort.C = accumulator >> DspRotateBitShift;
                    break;
                case DspAluRotateByte:
                    result = (accumulator << DspRotateByteShift) | (accumulator >> DspRotateByteCarryShift);
                    _dspHardware.ProgControlPort.C = (accumulator >> DspRotateByteCarryShift) & 1;
                    break;
                default:
                    return;
            }

            _dspHardware.ALU.All = upper | result;
            _dspHardware.ProgControlPort.Z = result == 0 ? 1u : 0u;
            _dspHardware.ProgControlPort.S = result >> DspRotateBitShift;
        }
    }
}
