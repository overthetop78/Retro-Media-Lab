using N = RetroMediaLab.Chips.CPU.MOS.MCS6500.Chip6502.Constants.Cpu6502JitConstants;
using C = RetroMediaLab.Chips.CPU.MOS.MCS6500.Chip6502.Constants.Cpu6502Constants;
using J = RetroMediaLab.Chips.Common.Dynarec.Jit;
using Op = RetroMediaLab.Chips.CPU.MOS.MCS6500.Chip6502.Enums.Cpu6502Operation;
using Mode = RetroMediaLab.Chips.CPU.MOS.MCS6500.Chip6502.Enums.Cpu6502AddressMode;

namespace RetroMediaLab.Chips.CPU.MOS.MCS6500.Chip6502.Services;

public partial class Cpu6502
{
    private sealed unsafe partial class PortableFrontend
    {
        private sealed partial class PhaseEmitter
        {
            private J.Value Nz(J.Value value)
            {
                value = Byte(value);
                Store(N.Word.P, NativeArithmetic.Nz(_b, Load(N.Word.P), value));
                return value;
            }

            private void SetFlag(byte flag, J.Value condition)
                => Store(N.Word.P, Or(And(Load(N.Word.P), unchecked((uint)~flag)),
                    _b.Choose(condition, Const(flag), Const(0))));

            private void Arithmetic(J.Value operand, bool subtract)
            {
                NativeArithmetic.Result result = subtract
                    ? NativeArithmetic.Sbc(_b, Load(N.Word.A), operand, Load(N.Word.P), _decimalMode, _cmos)
                    : NativeArithmetic.Adc(_b, Load(N.Word.A), operand, Load(N.Word.P), _decimalMode, _cmos);
                Store(N.Word.A, result.Value);
                Store(N.Word.P, result.Status);
            }

            private void Compare(N.Word register, J.Value value)
                => Store(N.Word.P,
                    NativeArithmetic.Compare(_b, Load(register), value, Load(N.Word.P)));

            private void ReadOperation(J.Value value)
            {
                switch (_operation)
                {
                    case Op.Ora: Store(N.Word.A, Nz(Or(Load(N.Word.A), value))); break;
                    case Op.And: Store(N.Word.A, Nz(And(Load(N.Word.A), value))); break;
                    case Op.Eor: Store(N.Word.A, Nz(Xor(Load(N.Word.A), value))); break;
                    case Op.Adc: Arithmetic(value, false); break;
                    case Op.Sbc: Arithmetic(value, true); break;
                    case Op.Lda: Store(N.Word.A, Nz(value)); break;
                    case Op.Ldx: Store(N.Word.X, Nz(value)); break;
                    case Op.Ldy: Store(N.Word.Y, Nz(value)); break;
                    case Op.Cmp: Compare(N.Word.A, value); break;
                    case Op.Cpx: Compare(N.Word.X, value); break;
                    case Op.Cpy: Compare(N.Word.Y, value); break;
                    case Op.Bit:
                        SetFlag(Zero, Equal(And(Load(N.Word.A), value), Const(0)));
                        Store(N.Word.P, Or(And(Load(N.Word.P), unchecked((uint)~(Negative | Overflow))),
                            And(value, Negative | Overflow)));
                        break;
                    case Op.BitImmediate:
                        SetFlag(Zero, Equal(And(Load(N.Word.A), value), Const(0)));
                        break;
                    case Op.Lax:
                        value = Nz(value);
                        Store(N.Word.A, value);
                        Store(N.Word.X, value);
                        break;
                    case Op.Las:
                        value = Nz(And(value, Load(N.Word.S)));
                        Store(N.Word.A, value);
                        Store(N.Word.X, value);
                        Store(N.Word.S, value);
                        break;
                    case Op.Anc:
                        value = Nz(And(Load(N.Word.A), value));
                        Store(N.Word.A, value);
                        SetFlag(Carry, NonZero(And(value, Negative)));
                        break;
                    case Op.Alr:
                        value = And(Load(N.Word.A), value);
                        SetFlag(Carry, NonZero(And(value, Carry)));
                        Store(N.Word.A, Nz(ShiftRight(value, 1)));
                        break;
                    case Op.Arr:
                        Arr(value);
                        break;
                    case Op.Xaa:
                        Store(N.Word.A, Nz(And(And(Or(Load(N.Word.A), Const(C.UnstableBusMask)),
                            Load(N.Word.X)), value)));
                        break;
                    case Op.Lxa:
                        value = Nz(And(Or(Load(N.Word.A), Const(C.UnstableBusMask)), value));
                        Store(N.Word.A, value);
                        Store(N.Word.X, value);
                        break;
                    case Op.Axs:
                        value = Subtract(And(Load(N.Word.A), Load(N.Word.X)), value);
                        SetFlag(Carry, NotBool(Binary(J.IrOp.LessSigned, value, Const(0))));
                        Store(N.Word.X, Nz(value));
                        break;
                    case Op.Nop:
                        break;
                    default:
                        throw new InvalidOperationException(N.StateError);
                }
            }

            private J.Value ModifyValue(J.Value value)
            {
                J.Value carry = And(Load(N.Word.P), Carry);
                J.Value modified;
                switch (_operation)
                {
                    case Op.Asl:
                    case Op.Slo:
                        SetFlag(Carry, NonZero(And(value, Negative)));
                        modified = ShiftLeft(value, 1);
                        break;
                    case Op.Rol:
                    case Op.Rla:
                        SetFlag(Carry, NonZero(And(value, Negative)));
                        modified = Or(ShiftLeft(value, 1), carry);
                        break;
                    case Op.Lsr:
                    case Op.Sre:
                        SetFlag(Carry, NonZero(And(value, Carry)));
                        modified = ShiftRight(value, 1);
                        break;
                    case Op.Ror:
                    case Op.Rra:
                        SetFlag(Carry, NonZero(And(value, Carry)));
                        modified = Or(ShiftRight(value, 1), ShiftLeft(carry, N.SignBitShift));
                        break;
                    case Op.Dec:
                    case Op.Dcp:
                        modified = Subtract(value, Const(1));
                        break;
                    case Op.Inc:
                    case Op.Isc:
                        modified = Add(value, Const(1));
                        break;
                    case Op.Tsb:
                        SetFlag(Zero, Equal(And(Load(N.Word.A), value), Const(0)));
                        return Byte(Or(value, Load(N.Word.A)));
                    case Op.Trb:
                        SetFlag(Zero, Equal(And(Load(N.Word.A), value), Const(0)));
                        return Byte(And(value, _b.Unary(J.IrOp.Not, Load(N.Word.A), J.IrType.I32)));
                    default:
                        throw new InvalidOperationException(N.StateError);
                }
                modified = Byte(modified);
                return _cmos ? Nz(modified) : modified;
            }

            private void ModifiedOperation(J.Value value)
            {
                switch (_operation)
                {
                    case Op.Slo: Store(N.Word.A, Nz(Or(Load(N.Word.A), value))); break;
                    case Op.Rla: Store(N.Word.A, Nz(And(Load(N.Word.A), value))); break;
                    case Op.Sre: Store(N.Word.A, Nz(Xor(Load(N.Word.A), value))); break;
                    case Op.Rra: Arithmetic(value, false); break;
                    case Op.Dcp: Compare(N.Word.A, value); break;
                    case Op.Isc: Arithmetic(value, true); break;
                    default: Nz(value); break;
                }
            }

            private void ImpliedOperation()
            {
                if (_mode == Mode.Accumulator)
                {
                    J.Value value = ModifyValue(Load(N.Word.A));
                    Store(N.Word.A, _cmos ? value : Nz(value));
                    return;
                }
                switch (_operation)
                {
                    case Op.Tax: Store(N.Word.X, Nz(Load(N.Word.A))); break;
                    case Op.Tay: Store(N.Word.Y, Nz(Load(N.Word.A))); break;
                    case Op.Txa: Store(N.Word.A, Nz(Load(N.Word.X))); break;
                    case Op.Tya: Store(N.Word.A, Nz(Load(N.Word.Y))); break;
                    case Op.Tsx: Store(N.Word.X, Nz(Load(N.Word.S))); break;
                    case Op.Txs: Store(N.Word.S, Load(N.Word.X)); break;
                    case Op.Dex: Store(N.Word.X, Nz(Subtract(Load(N.Word.X), Const(1)))); break;
                    case Op.Dey: Store(N.Word.Y, Nz(Subtract(Load(N.Word.Y), Const(1)))); break;
                    case Op.Inx: Store(N.Word.X, Nz(Add(Load(N.Word.X), Const(1)))); break;
                    case Op.Iny: Store(N.Word.Y, Nz(Add(Load(N.Word.Y), Const(1)))); break;
                    case Op.Clc: SetFlag(Carry, Const(0)); break;
                    case Op.Sec: SetFlag(Carry, Const(1)); break;
                    case Op.Cli: SetFlag(InterruptDisable, Const(0)); break;
                    case Op.Sei: SetFlag(InterruptDisable, Const(1)); break;
                    case Op.Clv: SetFlag(Overflow, Const(0)); break;
                    case Op.Cld: SetFlag(Decimal, Const(0)); break;
                    case Op.Sed: SetFlag(Decimal, Const(1)); break;
                    case Op.Nop: break;
                    default: throw new InvalidOperationException(N.StateError);
                }
            }

            private J.Value BranchTaken()
            {
                byte flag;
                bool asserted;
                switch (_operation)
                {
                    case Op.Bpl: flag = Negative; asserted = false; break;
                    case Op.Bmi: flag = Negative; asserted = true; break;
                    case Op.Bvc: flag = Overflow; asserted = false; break;
                    case Op.Bvs: flag = Overflow; asserted = true; break;
                    case Op.Bcc: flag = Carry; asserted = false; break;
                    case Op.Bcs: flag = Carry; asserted = true; break;
                    case Op.Bne: flag = Zero; asserted = false; break;
                    case Op.Beq: flag = Zero; asserted = true; break;
                    case Op.Bra: return Const(1);
                    default: throw new InvalidOperationException(N.StateError);
                }
                J.Value set = NonZero(And(Load(N.Word.P), flag));
                return asserted ? set : NotBool(set);
            }

            private void Arr(J.Value operand)
            {
                J.Value masked = Byte(And(Load(N.Word.A), operand));
                J.Value rotated = Nz(Or(ShiftRight(masked, 1),
                    ShiftLeft(And(Load(N.Word.P), Carry), N.SignBitShift)));
                SetFlag(Overflow, NonZero(And(Xor(rotated, ShiftLeft(rotated, 1)), Overflow)));
                if (!_decimalMode)
                {
                    SetFlag(Carry, NonZero(And(rotated, Overflow)));
                    Store(N.Word.A, rotated);
                    return;
                }
                J.Value lowSum = Add(And(masked, N.NibbleMask), And(masked, Carry));
                J.Value fixLow = Binary(J.IrOp.LessUnsigned, Const(N.ArrLowThreshold), lowSum);
                J.Value corrected = _b.Choose(fixLow,
                    Or(And(rotated, N.UpperNibbleMask),
                        And(Add(rotated, Const(N.DecimalLowCorrection)), N.NibbleMask)), rotated);
                J.Value highSum = Add(And(masked, N.UpperNibbleMask), And(masked, N.DecimalLowCarry));
                J.Value carry = Binary(J.IrOp.LessUnsigned, Const(N.ArrHighThreshold), highSum);
                corrected = _b.Choose(carry, Add(corrected, Const(N.DecimalHighCorrection)), corrected);
                Store(N.Word.A, corrected);
                SetFlag(Carry, carry);
            }
        }
    }
}
