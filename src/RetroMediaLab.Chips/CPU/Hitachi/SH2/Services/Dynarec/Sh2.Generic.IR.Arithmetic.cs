using J = RetroMediaLab.Chips.Common.Dynarec.Jit;
using N = RetroMediaLab.Chips.CPU.Hitachi.SH2.Sh2GenericJitConstants;
using K = RetroMediaLab.Chips.CPU.Hitachi.SH2.Sh2InstructionKind;

namespace RetroMediaLab.Chips.CPU.Hitachi.SH2;

public partial class Sh2<TBus> where TBus : Contracts.ISh2Bus
{
    private sealed partial class PortableInstructionEmitter
    {

        private J.Value SignedWord(J.Value value)
            => Binary(J.IrOp.ShiftArithmetic, Shl(value, 16), U(16));
        private bool TryEmitArithmetic()
        {
            switch (_kind)
            {
                case K.Add:
                    Register(Rn, Add(Register(Rn), Register(Rm)));
                    break;
                case K.Addi:
                    Register(Rn, Add(Register(Rn), U(unchecked((uint)(sbyte)_opcode))));
                    break;
                case K.Sub:
                    Register(Rn, Sub(Register(Rn), Register(Rm)));
                    break;
                case K.Neg:
                    Register(Rn, Sub(U(0), Register(Rm)));
                    break;
                case K.Dt:
                {
                    Store(N.Word.PollingEpoch, Add(Load(N.Word.PollingEpoch), U(1)));
                    J.Value result = Sub(Register(Rn), U(1));
                    Register(Rn, result);
                    SetT(Equal(result, 0));
                    if ((_key.Variant & N.IdleAccelerationProfile) != 0)
                    {
                        J.Value window = _b.Call((int)N.Helper.DtIdleWindow, J.IrType.I64, [U((uint)Rn)]);
                        J.Value loops = Low32(window);
                        _b.BeginIf(NonZero(loops));
                        Register(Rn, Sub(Register(Rn), loops));
                        Store(N.Word.PollingEpoch, Add(Load(N.Word.PollingEpoch), loops));
                        Store(N.Word.PendingCounter, Pc);
                        J.Value clocks = Low32(_b.Binary(J.IrOp.ShiftRight, window, _b.Constant(32UL), J.IrType.I64));
                        Charge(Binary(J.IrOp.Multiply, loops, clocks));
                        _b.EndIf();
                    }
                    break;
                }
                case K.Addc:
                {
                    J.Value destination = Register(Rn);
                    J.Value first = Add(Register(Rm), destination);
                    J.Value result = Add(first, T);
                    Register(Rn, result);
                    SetT(Or(Binary(J.IrOp.LessUnsigned, first, destination),
                        Binary(J.IrOp.LessUnsigned, result, first)));
                    break;
                }
                case K.Subc:
                {
                    J.Value destination = Register(Rn);
                    J.Value first = Sub(destination, Register(Rm));
                    J.Value result = Sub(first, T);
                    Register(Rn, result);
                    SetT(Or(Binary(J.IrOp.LessUnsigned, destination, first),
                        Binary(J.IrOp.LessUnsigned, first, result)));
                    break;
                }
                case K.Negc:
                {
                    J.Value first = Sub(U(0), Register(Rm));
                    J.Value result = Sub(first, T);
                    Register(Rn, result);
                    SetT(Or(NonZero(first), Binary(J.IrOp.LessUnsigned, first, result)));
                    break;
                }
                case K.Addv:
                case K.Subv:
                {
                    J.Value destination = Register(Rn);
                    J.Value source = Register(Rm);
                    bool subtract = _kind == K.Subv;
                    J.Value result = subtract ? Sub(destination, source) : Add(destination, source);
                    J.Value operands = subtract ? Xor(destination, source) : Not(Xor(destination, source));
                    J.Value overflow = Binary(J.IrOp.And, operands, Xor(destination, result));
                    Register(Rn, result);
                    SetT(Shr(overflow, 31));
                    break;
                }
                case K.Mull:
                    StoreLow( Binary(J.IrOp.Multiply, Register(Rn), Register(Rm)));
                    Complete();
                    return true;
                case K.Mulu:
                    StoreLow( Binary(J.IrOp.Multiply,
                        And(Register(Rn), ushort.MaxValue), And(Register(Rm), ushort.MaxValue)));
                    break;
                case K.Muls:
                    StoreLow( Binary(J.IrOp.Multiply,
                        SignedWord(Register(Rn)), SignedWord(Register(Rm))));
                    break;
                default:
                    return TryEmitExtendedArithmetic();
            }
            Complete();
            return true;
        }

        private bool TryEmitLogical()
        {
            switch (_kind)
            {
                case K.And: Register(Rn, Binary(J.IrOp.And, Register(Rn), Register(Rm))); break;
                case K.Or: Register(Rn, Or(Register(Rn), Register(Rm))); break;
                case K.Xor: Register(Rn, Xor(Register(Rn), Register(Rm))); break;
                case K.Not: Register(Rn, Not(Register(Rm))); break;
                case K.Andi: Register(0, And(Register(0), (byte)_opcode)); break;
                case K.Ori: Register(0, Or(Register(0), U((byte)_opcode))); break;
                case K.Xori: Register(0, Xor(Register(0), U((byte)_opcode))); break;
                case K.Tst: SetT(Equal(Binary(J.IrOp.And, Register(Rn), Register(Rm)), 0)); break;
                case K.Tsti: SetT(Equal(And(Register(0), (byte)_opcode), 0)); break;
                case K.Cmpeq: SetT(Binary(J.IrOp.Equal, Register(Rn), Register(Rm))); break;
                case K.Cmpim: SetT(Equal(Register(0), unchecked((uint)(sbyte)_opcode))); break;
                case K.Cmpgt: SetT(Binary(J.IrOp.LessSigned, Register(Rm), Register(Rn))); break;
                case K.Cmphi: SetT(Binary(J.IrOp.LessUnsigned, Register(Rm), Register(Rn))); break;
                case K.Cmpge: SetT(Equal(Binary(J.IrOp.LessSigned, Register(Rn), Register(Rm)), 0)); break;
                case K.Cmphs: SetT(Equal(Binary(J.IrOp.LessUnsigned, Register(Rn), Register(Rm)), 0)); break;
                case K.Cmppl: SetT(Binary(J.IrOp.LessSigned, U(0), Register(Rn))); break;
                case K.Cmppz: SetT(Equal(Binary(J.IrOp.LessSigned, Register(Rn), U(0)), 0)); break;
                case K.Cmpstr:
                {
                    J.Value different = Xor(Register(Rn), Register(Rm));
                    J.Value anyEqual = Equal(And(different, byte.MaxValue), 0);
                    for (uint shift = 8; shift < 32; shift += 8)
                        anyEqual = Or(anyEqual, Equal(And(Shr(different, shift), byte.MaxValue), 0));
                    SetT(anyEqual);
                    break;
                }
                case K.Extub: Register(Rn, And(Register(Rm), byte.MaxValue)); break;
                case K.Extuw: Register(Rn, And(Register(Rm), ushort.MaxValue)); break;
                case K.Extsb:
                    Register(Rn, Binary(J.IrOp.ShiftArithmetic, Shl(Register(Rm), 24), U(24)));
                    break;
                case K.Extsw: Register(Rn, SignedWord(Register(Rm))); break;
                case K.Swapb:
                {
                    J.Value source = Register(Rm);
                    Register(Rn, Or(And(source, ~((uint)ushort.MaxValue)),
                        Or(Shl(And(source, byte.MaxValue), 8), And(Shr(source, 8), byte.MaxValue))));
                    break;
                }
                case K.Swapw:
                {
                    J.Value source = Register(Rm);
                    Register(Rn, Or(Shl(source, 16), Shr(source, 16)));
                    break;
                }
                case K.Xtrct:
                    Register(Rn, Or(Shl(Register(Rm), 16), Shr(Register(Rn), 16)));
                    break;
                default:
                    return TryEmitSingleRegisterShift();
            }
            Complete();
            return true;
        }

        private bool TryEmitSingleRegisterShift()
        {
            switch (_kind)
            {
                case K.Shll:
                case K.Shal:
                {
                    J.Value source = Register(Rn);
                    SetT(Shr(source, 31));
                    Register(Rn, Shl(source, 1));
                    break;
                }
                case K.Shlr:
                case K.Shar:
                {
                    J.Value source = Register(Rn);
                    SetT(And(source, 1));
                    Register(Rn, _kind == K.Shar
                        ? Binary(J.IrOp.ShiftArithmetic, source, U(1)) : Shr(source, 1));
                    break;
                }
                case K.Shll2: Register(Rn, Shl(Register(Rn), 2)); break;
                case K.Shll8: Register(Rn, Shl(Register(Rn), 8)); break;
                case K.Shll16: Register(Rn, Shl(Register(Rn), 16)); break;
                case K.Shlr2: Register(Rn, Shr(Register(Rn), 2)); break;
                case K.Shlr8: Register(Rn, Shr(Register(Rn), 8)); break;
                case K.Shlr16: Register(Rn, Shr(Register(Rn), 16)); break;
                case K.Rotl:
                case K.Rotr:
                case K.Rotcl:
                case K.Rotcr:
                {
                    bool left = _kind is K.Rotl or K.Rotcl;
                    bool throughCarry = _kind is K.Rotcl or K.Rotcr;
                    J.Value source = Register(Rn);
                    J.Value shiftedOut = left ? Shr(source, 31) : And(source, 1);
                    J.Value shiftedIn = throughCarry ? T : shiftedOut;
                    J.Value result = left ? Or(Shl(source, 1), shiftedIn)
                        : Or(Shr(source, 1), Shl(shiftedIn, 31));
                    Register(Rn, result);
                    SetT(shiftedOut);
                    break;
                }
                default: return false;
            }
            Complete();
            return true;
        }

        private void Charge(J.Value clocks) => Call(N.Helper.Charge, clocks);
        private void StoreLow(J.Value result) => StoreAccumulatorParts(AccumulatorHigh, result);
        private bool TryEmitExtendedArithmetic()
        {
            switch (_kind)
            {
                case K.Dmuls:
                case K.Dmulu:
                    StoreAccumulator(_b.Binary(J.IrOp.Multiply,
                        Wide(Register(Rn), _kind == K.Dmuls), Wide(Register(Rm), _kind == K.Dmuls), J.IrType.I64));
                    break;
                case K.Div0u:
                    StatusBit(N.DivisorSignBit, U(0));
                    StatusBit(N.QuotientBit, U(0));
                    SetT(U(0));
                    break;
                case K.Div0s:
                {
                    J.Value q = Shr(Register(Rn), 31);
                    J.Value m = Shr(Register(Rm), 31);
                    StatusBit(N.QuotientBit, q);
                    StatusBit(N.DivisorSignBit, m);
                    SetT(Xor(q, m));
                    break;
                }
                case K.Div1:
                {
                    J.Value oldQ = StatusBit(N.QuotientBit);
                    J.Value sign = Shr(Register(Rn), 31);
                    StatusBit(N.QuotientBit, sign);
                    J.Value first = Wide(Or(Shl(Register(Rn), 1), T), false);
                    // The generic source does not publish shifted Rn before Rm.
                    J.Value source = Wide(Register(Rm), false);
                    J.Value m = StatusBit(N.DivisorSignBit);
                    J.Value subtract = Binary(J.IrOp.Equal, oldQ, m);
                    J.Value result = _b.Choose(subtract,
                        _b.Binary(J.IrOp.Subtract, first, source, J.IrType.I64),
                        _b.Binary(J.IrOp.Add, first, source, J.IrType.I64));
                    Register(Rn, Low32(result));
                    J.Value high = Low32(_b.Binary(J.IrOp.ShiftRight, result, _b.Constant(32UL), J.IrType.I64));
                    J.Value q = Xor(Xor(sign, m), And(high, 1));
                    StatusBit(N.QuotientBit, q);
                    SetT(Sub(U(1), Xor(q, m)));
                    break;
                }
                default: return false;
            }
            Complete();
            return true;
        }
    }
}
