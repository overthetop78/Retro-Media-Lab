using Cpu6502JitConstants = RetroMediaLab.Chips.CPU.MOS.MCS6500.Chip6502.Constants.Cpu6502JitConstants;
using Cpu6502Constants = RetroMediaLab.Chips.CPU.MOS.MCS6500.Chip6502.Constants.Cpu6502Constants;
using Dynarec = RetroMediaLab.Chips.Common.Dynarec.Jit;
using Op = RetroMediaLab.Chips.CPU.MOS.MCS6500.Chip6502.Enums.Cpu6502Operation;
using Mode = RetroMediaLab.Chips.CPU.MOS.MCS6500.Chip6502.Enums.Cpu6502AddressMode;

namespace RetroMediaLab.Chips.CPU.MOS.MCS6500.Chip6502.Services;

public partial class Cpu6502
{
    private sealed unsafe partial class PortableFrontend
    {
        private sealed partial class PhaseEmitter
        {
            private Dynarec.Value Nz(Dynarec.Value value)
            {
                value = Byte(value);
                Store(Cpu6502JitConstants.Word.P, NativeArithmetic.Nz(_b, Load(Cpu6502JitConstants.Word.P), value));
                return value;
            }

            private void SetFlag(byte flag, Dynarec.Value condition)
                => Store(Cpu6502JitConstants.Word.P, Or(And(Load(Cpu6502JitConstants.Word.P), unchecked((uint)~flag)),
                    _b.Choose(condition, Const(flag), Const(0))));

            private void Arithmetic(Dynarec.Value operand, bool subtract)
            {
                NativeArithmetic.Result result = subtract
                    ? NativeArithmetic.Sbc(_b, Load(Cpu6502JitConstants.Word.A), operand, Load(Cpu6502JitConstants.Word.P), _decimalMode, _cmos)
                    : NativeArithmetic.Adc(_b, Load(Cpu6502JitConstants.Word.A), operand, Load(Cpu6502JitConstants.Word.P), _decimalMode, _cmos);
                Store(Cpu6502JitConstants.Word.A, result.Value);
                Store(Cpu6502JitConstants.Word.P, result.Status);
            }

            private void Compare(Cpu6502JitConstants.Word register, Dynarec.Value value)
                => Store(Cpu6502JitConstants.Word.P,
                    NativeArithmetic.Compare(_b, Load(register), value, Load(Cpu6502JitConstants.Word.P)));

            private void ReadOperation(Dynarec.Value value)
            {
                switch (_operation)
                {
                    case Op.Ora: Store(Cpu6502JitConstants.Word.A, Nz(Or(Load(Cpu6502JitConstants.Word.A), value))); break;
                    case Op.And: Store(Cpu6502JitConstants.Word.A, Nz(And(Load(Cpu6502JitConstants.Word.A), value))); break;
                    case Op.Eor: Store(Cpu6502JitConstants.Word.A, Nz(Xor(Load(Cpu6502JitConstants.Word.A), value))); break;
                    case Op.Adc: Arithmetic(value, false); break;
                    case Op.Sbc: Arithmetic(value, true); break;
                    case Op.Lda: Store(Cpu6502JitConstants.Word.A, Nz(value)); break;
                    case Op.Ldx: Store(Cpu6502JitConstants.Word.X, Nz(value)); break;
                    case Op.Ldy: Store(Cpu6502JitConstants.Word.Y, Nz(value)); break;
                    case Op.Cmp: Compare(Cpu6502JitConstants.Word.A, value); break;
                    case Op.Cpx: Compare(Cpu6502JitConstants.Word.X, value); break;
                    case Op.Cpy: Compare(Cpu6502JitConstants.Word.Y, value); break;
                    case Op.Bit:
                        SetFlag(Zero, Equal(And(Load(Cpu6502JitConstants.Word.A), value), Const(0)));
                        Store(Cpu6502JitConstants.Word.P, Or(And(Load(Cpu6502JitConstants.Word.P), unchecked((uint)~(Negative | Overflow))),
                            And(value, Negative | Overflow)));
                        break;
                    case Op.BitImmediate:
                        SetFlag(Zero, Equal(And(Load(Cpu6502JitConstants.Word.A), value), Const(0)));
                        break;
                    case Op.Lax:
                        value = Nz(value);
                        Store(Cpu6502JitConstants.Word.A, value);
                        Store(Cpu6502JitConstants.Word.X, value);
                        break;
                    case Op.Las:
                        value = Nz(And(value, Load(Cpu6502JitConstants.Word.S)));
                        Store(Cpu6502JitConstants.Word.A, value);
                        Store(Cpu6502JitConstants.Word.X, value);
                        Store(Cpu6502JitConstants.Word.S, value);
                        break;
                    case Op.Anc:
                        value = Nz(And(Load(Cpu6502JitConstants.Word.A), value));
                        Store(Cpu6502JitConstants.Word.A, value);
                        SetFlag(Carry, NonZero(And(value, Negative)));
                        break;
                    case Op.Alr:
                        value = And(Load(Cpu6502JitConstants.Word.A), value);
                        SetFlag(Carry, NonZero(And(value, Carry)));
                        Store(Cpu6502JitConstants.Word.A, Nz(ShiftRight(value, 1)));
                        break;
                    case Op.Arr:
                        Arr(value);
                        break;
                    case Op.Xaa:
                        Store(Cpu6502JitConstants.Word.A, Nz(And(And(Or(Load(Cpu6502JitConstants.Word.A), Const(Cpu6502Constants.UnstableBusMask)),
                            Load(Cpu6502JitConstants.Word.X)), value)));
                        break;
                    case Op.Lxa:
                        value = Nz(And(Or(Load(Cpu6502JitConstants.Word.A), Const(Cpu6502Constants.UnstableBusMask)), value));
                        Store(Cpu6502JitConstants.Word.A, value);
                        Store(Cpu6502JitConstants.Word.X, value);
                        break;
                    case Op.Axs:
                        value = Subtract(And(Load(Cpu6502JitConstants.Word.A), Load(Cpu6502JitConstants.Word.X)), value);
                        SetFlag(Carry, NotBool(Binary(Dynarec.IrOp.LessSigned, value, Const(0))));
                        Store(Cpu6502JitConstants.Word.X, Nz(value));
                        break;
                    case Op.Nop:
                        break;
                    default:
                        throw new InvalidOperationException(Cpu6502JitConstants.StateError);
                }
            }

            private Dynarec.Value ModifyValue(Dynarec.Value value)
            {
                Dynarec.Value carry = And(Load(Cpu6502JitConstants.Word.P), Carry);
                Dynarec.Value modified;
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
                        modified = Or(ShiftRight(value, 1), ShiftLeft(carry, Cpu6502JitConstants.SignBitShift));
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
                        SetFlag(Zero, Equal(And(Load(Cpu6502JitConstants.Word.A), value), Const(0)));
                        return Byte(Or(value, Load(Cpu6502JitConstants.Word.A)));
                    case Op.Trb:
                        SetFlag(Zero, Equal(And(Load(Cpu6502JitConstants.Word.A), value), Const(0)));
                        return Byte(And(value, _b.Unary(Dynarec.IrOp.Not, Load(Cpu6502JitConstants.Word.A), Dynarec.IrType.I32)));
                    default:
                        throw new InvalidOperationException(Cpu6502JitConstants.StateError);
                }
                modified = Byte(modified);
                return _cmos ? Nz(modified) : modified;
            }

            private void ModifiedOperation(Dynarec.Value value)
            {
                switch (_operation)
                {
                    case Op.Slo: Store(Cpu6502JitConstants.Word.A, Nz(Or(Load(Cpu6502JitConstants.Word.A), value))); break;
                    case Op.Rla: Store(Cpu6502JitConstants.Word.A, Nz(And(Load(Cpu6502JitConstants.Word.A), value))); break;
                    case Op.Sre: Store(Cpu6502JitConstants.Word.A, Nz(Xor(Load(Cpu6502JitConstants.Word.A), value))); break;
                    case Op.Rra: Arithmetic(value, false); break;
                    case Op.Dcp: Compare(Cpu6502JitConstants.Word.A, value); break;
                    case Op.Isc: Arithmetic(value, true); break;
                    default: Nz(value); break;
                }
            }

            private void ImpliedOperation()
            {
                if (_mode == Mode.Accumulator)
                {
                    Dynarec.Value value = ModifyValue(Load(Cpu6502JitConstants.Word.A));
                    Store(Cpu6502JitConstants.Word.A, _cmos ? value : Nz(value));
                    return;
                }
                switch (_operation)
                {
                    case Op.Tax: Store(Cpu6502JitConstants.Word.X, Nz(Load(Cpu6502JitConstants.Word.A))); break;
                    case Op.Tay: Store(Cpu6502JitConstants.Word.Y, Nz(Load(Cpu6502JitConstants.Word.A))); break;
                    case Op.Txa: Store(Cpu6502JitConstants.Word.A, Nz(Load(Cpu6502JitConstants.Word.X))); break;
                    case Op.Tya: Store(Cpu6502JitConstants.Word.A, Nz(Load(Cpu6502JitConstants.Word.Y))); break;
                    case Op.Tsx: Store(Cpu6502JitConstants.Word.X, Nz(Load(Cpu6502JitConstants.Word.S))); break;
                    case Op.Txs: Store(Cpu6502JitConstants.Word.S, Load(Cpu6502JitConstants.Word.X)); break;
                    case Op.Dex: Store(Cpu6502JitConstants.Word.X, Nz(Subtract(Load(Cpu6502JitConstants.Word.X), Const(1)))); break;
                    case Op.Dey: Store(Cpu6502JitConstants.Word.Y, Nz(Subtract(Load(Cpu6502JitConstants.Word.Y), Const(1)))); break;
                    case Op.Inx: Store(Cpu6502JitConstants.Word.X, Nz(Add(Load(Cpu6502JitConstants.Word.X), Const(1)))); break;
                    case Op.Iny: Store(Cpu6502JitConstants.Word.Y, Nz(Add(Load(Cpu6502JitConstants.Word.Y), Const(1)))); break;
                    case Op.Clc: SetFlag(Carry, Const(0)); break;
                    case Op.Sec: SetFlag(Carry, Const(1)); break;
                    case Op.Cli: SetFlag(InterruptDisable, Const(0)); break;
                    case Op.Sei: SetFlag(InterruptDisable, Const(1)); break;
                    case Op.Clv: SetFlag(Overflow, Const(0)); break;
                    case Op.Cld: SetFlag(Decimal, Const(0)); break;
                    case Op.Sed: SetFlag(Decimal, Const(1)); break;
                    case Op.Nop: break;
                    default: throw new InvalidOperationException(Cpu6502JitConstants.StateError);
                }
            }

            private Dynarec.Value BranchTaken()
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
                    default: throw new InvalidOperationException(Cpu6502JitConstants.StateError);
                }
                Dynarec.Value set = NonZero(And(Load(Cpu6502JitConstants.Word.P), flag));
                return asserted ? set : NotBool(set);
            }

            private void Arr(Dynarec.Value operand)
            {
                Dynarec.Value masked = Byte(And(Load(Cpu6502JitConstants.Word.A), operand));
                Dynarec.Value rotated = Nz(Or(ShiftRight(masked, 1),
                    ShiftLeft(And(Load(Cpu6502JitConstants.Word.P), Carry), Cpu6502JitConstants.SignBitShift)));
                SetFlag(Overflow, NonZero(And(Xor(rotated, ShiftLeft(rotated, 1)), Overflow)));
                if (!_decimalMode)
                {
                    SetFlag(Carry, NonZero(And(rotated, Overflow)));
                    Store(Cpu6502JitConstants.Word.A, rotated);
                    return;
                }
                Dynarec.Value lowSum = Add(And(masked, Cpu6502JitConstants.NibbleMask), And(masked, Carry));
                Dynarec.Value fixLow = Binary(Dynarec.IrOp.LessUnsigned, Const(Cpu6502JitConstants.ArrLowThreshold), lowSum);
                Dynarec.Value corrected = _b.Choose(fixLow,
                    Or(And(rotated, Cpu6502JitConstants.UpperNibbleMask),
                        And(Add(rotated, Const(Cpu6502JitConstants.DecimalLowCorrection)), Cpu6502JitConstants.NibbleMask)), rotated);
                Dynarec.Value highSum = Add(And(masked, Cpu6502JitConstants.UpperNibbleMask), And(masked, Cpu6502JitConstants.DecimalLowCarry));
                Dynarec.Value carry = Binary(Dynarec.IrOp.LessUnsigned, Const(Cpu6502JitConstants.ArrHighThreshold), highSum);
                corrected = _b.Choose(carry, Add(corrected, Const(Cpu6502JitConstants.DecimalHighCorrection)), corrected);
                Store(Cpu6502JitConstants.Word.A, corrected);
                SetFlag(Carry, carry);
            }
        }
    }
}
