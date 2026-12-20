using DynarecApi = RetroMediaLab.Chips.Common.Dynarec.Jit;
using Sh2GenericJitConstants = RetroMediaLab.Chips.CPU.Hitachi.SH2.Sh2GenericJitConstants;
using InstructionKind = RetroMediaLab.Chips.CPU.Hitachi.SH2.Sh2InstructionKind;

namespace RetroMediaLab.Chips.CPU.Hitachi.SH2;

public partial class Sh2<TBus> where TBus : Contracts.ISh2Bus
{
    private sealed partial class PortableInstructionEmitter
    {

        private DynarecApi.Value SignedWord(DynarecApi.Value value)
            => Binary(DynarecApi.IrOp.ShiftArithmetic, Shl(value, 16), U(16));
        private bool TryEmitArithmetic()
        {
            switch (_kind)
            {
                case InstructionKind.Add:
                    Register(Rn, Add(Register(Rn), Register(Rm)));
                    break;
                case InstructionKind.Addi:
                    Register(Rn, Add(Register(Rn), U(unchecked((uint)(sbyte)_opcode))));
                    break;
                case InstructionKind.Sub:
                    Register(Rn, Sub(Register(Rn), Register(Rm)));
                    break;
                case InstructionKind.Neg:
                    Register(Rn, Sub(U(0), Register(Rm)));
                    break;
                case InstructionKind.Dt:
                {
                    Store(Sh2GenericJitConstants.Word.PollingEpoch, Add(Load(Sh2GenericJitConstants.Word.PollingEpoch), U(1)));
                    DynarecApi.Value result = Sub(Register(Rn), U(1));
                    Register(Rn, result);
                    SetT(Equal(result, 0));
                    if ((_key.Variant & Sh2GenericJitConstants.IdleAccelerationProfile) != 0)
                    {
                        DynarecApi.Value window = _b.Call((int)Sh2GenericJitConstants.Helper.DtIdleWindow, DynarecApi.IrType.I64, [U((uint)Rn)]);
                        DynarecApi.Value loops = Low32(window);
                        _b.BeginIf(NonZero(loops));
                        Register(Rn, Sub(Register(Rn), loops));
                        Store(Sh2GenericJitConstants.Word.PollingEpoch, Add(Load(Sh2GenericJitConstants.Word.PollingEpoch), loops));
                        Store(Sh2GenericJitConstants.Word.PendingCounter, Pc);
                        DynarecApi.Value clocks = Low32(_b.Binary(DynarecApi.IrOp.ShiftRight, window, U(Sh2GenericJitConstants.RegisterBits), DynarecApi.IrType.I64));
                        Charge(Binary(DynarecApi.IrOp.Multiply, loops, clocks));
                        _b.EndIf();
                    }
                    break;
                }
                case InstructionKind.Addc:
                {
                    DynarecApi.Value destination = Register(Rn);
                    DynarecApi.Value first = Add(Register(Rm), destination);
                    DynarecApi.Value result = Add(first, T);
                    Register(Rn, result);
                    SetT(Or(Binary(DynarecApi.IrOp.LessUnsigned, first, destination),
                        Binary(DynarecApi.IrOp.LessUnsigned, result, first)));
                    break;
                }
                case InstructionKind.Subc:
                {
                    DynarecApi.Value destination = Register(Rn);
                    DynarecApi.Value first = Sub(destination, Register(Rm));
                    DynarecApi.Value result = Sub(first, T);
                    Register(Rn, result);
                    SetT(Or(Binary(DynarecApi.IrOp.LessUnsigned, destination, first),
                        Binary(DynarecApi.IrOp.LessUnsigned, first, result)));
                    break;
                }
                case InstructionKind.Negc:
                {
                    DynarecApi.Value first = Sub(U(0), Register(Rm));
                    DynarecApi.Value result = Sub(first, T);
                    Register(Rn, result);
                    SetT(Or(NonZero(first), Binary(DynarecApi.IrOp.LessUnsigned, first, result)));
                    break;
                }
                case InstructionKind.Addv:
                case InstructionKind.Subv:
                {
                    DynarecApi.Value destination = Register(Rn);
                    DynarecApi.Value source = Register(Rm);
                    bool subtract = _kind == InstructionKind.Subv;
                    DynarecApi.Value result = subtract ? Sub(destination, source) : Add(destination, source);
                    DynarecApi.Value operands = subtract ? Xor(destination, source) : Not(Xor(destination, source));
                    DynarecApi.Value overflow = Binary(DynarecApi.IrOp.And, operands, Xor(destination, result));
                    Register(Rn, result);
                    SetT(Shr(overflow, 31));
                    break;
                }
                case InstructionKind.Mull:
                    StoreLow( Binary(DynarecApi.IrOp.Multiply, Register(Rn), Register(Rm)));
                    Complete();
                    return true;
                case InstructionKind.Mulu:
                    StoreLow( Binary(DynarecApi.IrOp.Multiply,
                        And(Register(Rn), ushort.MaxValue), And(Register(Rm), ushort.MaxValue)));
                    break;
                case InstructionKind.Muls:
                    StoreLow( Binary(DynarecApi.IrOp.Multiply,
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
                case InstructionKind.And: Register(Rn, Binary(DynarecApi.IrOp.And, Register(Rn), Register(Rm))); break;
                case InstructionKind.Or: Register(Rn, Or(Register(Rn), Register(Rm))); break;
                case InstructionKind.Xor: Register(Rn, Xor(Register(Rn), Register(Rm))); break;
                case InstructionKind.Not: Register(Rn, Not(Register(Rm))); break;
                case InstructionKind.Andi: Register(0, And(Register(0), (byte)_opcode)); break;
                case InstructionKind.Ori: Register(0, Or(Register(0), U((byte)_opcode))); break;
                case InstructionKind.Xori: Register(0, Xor(Register(0), U((byte)_opcode))); break;
                case InstructionKind.Tst: SetT(Equal(Binary(DynarecApi.IrOp.And, Register(Rn), Register(Rm)), 0)); break;
                case InstructionKind.Tsti: SetT(Equal(And(Register(0), (byte)_opcode), 0)); break;
                case InstructionKind.Cmpeq: SetT(Binary(DynarecApi.IrOp.Equal, Register(Rn), Register(Rm))); break;
                case InstructionKind.Cmpim: SetT(Equal(Register(0), unchecked((uint)(sbyte)_opcode))); break;
                case InstructionKind.Cmpgt: SetT(Binary(DynarecApi.IrOp.LessSigned, Register(Rm), Register(Rn))); break;
                case InstructionKind.Cmphi: SetT(Binary(DynarecApi.IrOp.LessUnsigned, Register(Rm), Register(Rn))); break;
                case InstructionKind.Cmpge: SetT(Equal(Binary(DynarecApi.IrOp.LessSigned, Register(Rn), Register(Rm)), 0)); break;
                case InstructionKind.Cmphs: SetT(Equal(Binary(DynarecApi.IrOp.LessUnsigned, Register(Rn), Register(Rm)), 0)); break;
                case InstructionKind.Cmppl: SetT(Binary(DynarecApi.IrOp.LessSigned, U(0), Register(Rn))); break;
                case InstructionKind.Cmppz: SetT(Equal(Binary(DynarecApi.IrOp.LessSigned, Register(Rn), U(0)), 0)); break;
                case InstructionKind.Cmpstr:
                {
                    DynarecApi.Value different = Xor(Register(Rn), Register(Rm));
                    DynarecApi.Value anyEqual = Equal(And(different, byte.MaxValue), 0);
                    for (uint shift = 8; shift < 32; shift += 8)
                        anyEqual = Or(anyEqual, Equal(And(Shr(different, shift), byte.MaxValue), 0));
                    SetT(anyEqual);
                    break;
                }
                case InstructionKind.Extub: Register(Rn, And(Register(Rm), byte.MaxValue)); break;
                case InstructionKind.Extuw: Register(Rn, And(Register(Rm), ushort.MaxValue)); break;
                case InstructionKind.Extsb:
                    Register(Rn, Binary(DynarecApi.IrOp.ShiftArithmetic, Shl(Register(Rm), 24), U(24)));
                    break;
                case InstructionKind.Extsw: Register(Rn, SignedWord(Register(Rm))); break;
                case InstructionKind.Swapb:
                {
                    DynarecApi.Value source = Register(Rm);
                    Register(Rn, Or(And(source, ~((uint)ushort.MaxValue)),
                        Or(Shl(And(source, byte.MaxValue), 8), And(Shr(source, 8), byte.MaxValue))));
                    break;
                }
                case InstructionKind.Swapw:
                {
                    DynarecApi.Value source = Register(Rm);
                    Register(Rn, Or(Shl(source, 16), Shr(source, 16)));
                    break;
                }
                case InstructionKind.Xtrct:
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
                case InstructionKind.Shll:
                case InstructionKind.Shal:
                {
                    DynarecApi.Value source = Register(Rn);
                    SetT(Shr(source, 31));
                    Register(Rn, Shl(source, 1));
                    break;
                }
                case InstructionKind.Shlr:
                case InstructionKind.Shar:
                {
                    DynarecApi.Value source = Register(Rn);
                    SetT(And(source, 1));
                    Register(Rn, _kind == InstructionKind.Shar
                        ? Binary(DynarecApi.IrOp.ShiftArithmetic, source, U(1)) : Shr(source, 1));
                    break;
                }
                case InstructionKind.Shll2: Register(Rn, Shl(Register(Rn), 2)); break;
                case InstructionKind.Shll8: Register(Rn, Shl(Register(Rn), 8)); break;
                case InstructionKind.Shll16: Register(Rn, Shl(Register(Rn), 16)); break;
                case InstructionKind.Shlr2: Register(Rn, Shr(Register(Rn), 2)); break;
                case InstructionKind.Shlr8: Register(Rn, Shr(Register(Rn), 8)); break;
                case InstructionKind.Shlr16: Register(Rn, Shr(Register(Rn), 16)); break;
                case InstructionKind.Rotl:
                case InstructionKind.Rotr:
                case InstructionKind.Rotcl:
                case InstructionKind.Rotcr:
                {
                    bool left = _kind is InstructionKind.Rotl or InstructionKind.Rotcl;
                    bool throughCarry = _kind is InstructionKind.Rotcl or InstructionKind.Rotcr;
                    DynarecApi.Value source = Register(Rn);
                    DynarecApi.Value shiftedOut = left ? Shr(source, 31) : And(source, 1);
                    DynarecApi.Value shiftedIn = throughCarry ? T : shiftedOut;
                    DynarecApi.Value result = left ? Or(Shl(source, 1), shiftedIn)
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

        private void Charge(DynarecApi.Value clocks) => Call(Sh2GenericJitConstants.Helper.Charge, clocks);
        private void StoreLow(DynarecApi.Value result) => StoreAccumulatorParts(AccumulatorHigh, result);
        private bool TryEmitExtendedArithmetic()
        {
            switch (_kind)
            {
                case InstructionKind.Dmuls:
                case InstructionKind.Dmulu:
                    StoreAccumulator(_b.Binary(DynarecApi.IrOp.Multiply,
                        Wide(Register(Rn), _kind == InstructionKind.Dmuls), Wide(Register(Rm), _kind == InstructionKind.Dmuls), DynarecApi.IrType.I64));
                    break;
                case InstructionKind.Div0u:
                    StatusBit(Sh2GenericJitConstants.DivisorSignBit, U(0));
                    StatusBit(Sh2GenericJitConstants.QuotientBit, U(0));
                    SetT(U(0));
                    break;
                case InstructionKind.Div0s:
                {
                    DynarecApi.Value q = Shr(Register(Rn), 31);
                    DynarecApi.Value m = Shr(Register(Rm), 31);
                    StatusBit(Sh2GenericJitConstants.QuotientBit, q);
                    StatusBit(Sh2GenericJitConstants.DivisorSignBit, m);
                    SetT(Xor(q, m));
                    break;
                }
                case InstructionKind.Div1:
                {
                    DynarecApi.Value oldQ = StatusBit(Sh2GenericJitConstants.QuotientBit);
                    DynarecApi.Value sign = Shr(Register(Rn), 31);
                    StatusBit(Sh2GenericJitConstants.QuotientBit, sign);
                    DynarecApi.Value first = Wide(Or(Shl(Register(Rn), 1), T), false);
                    // The generic source does not publish shifted Rn before Rm.
                    DynarecApi.Value source = Wide(Register(Rm), false);
                    DynarecApi.Value m = StatusBit(Sh2GenericJitConstants.DivisorSignBit);
                    DynarecApi.Value subtract = Binary(DynarecApi.IrOp.Equal, oldQ, m);
                    DynarecApi.Value result = _b.Choose(subtract,
                        _b.Binary(DynarecApi.IrOp.Subtract, first, source, DynarecApi.IrType.I64),
                        _b.Binary(DynarecApi.IrOp.Add, first, source, DynarecApi.IrType.I64));
                    Register(Rn, Low32(result));
                    DynarecApi.Value high = Low32(_b.Binary(DynarecApi.IrOp.ShiftRight, result, U(Sh2GenericJitConstants.RegisterBits), DynarecApi.IrType.I64));
                    DynarecApi.Value q = Xor(Xor(sign, m), And(high, 1));
                    StatusBit(Sh2GenericJitConstants.QuotientBit, q);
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
