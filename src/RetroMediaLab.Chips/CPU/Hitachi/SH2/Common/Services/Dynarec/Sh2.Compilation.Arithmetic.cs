using Contracts = RetroMediaLab.Chips.CPU.Hitachi.SH2.Contracts;
using Dynarec = RetroMediaLab.Chips.Common.Dynarec.Dynarec;
using Sh2CompilationConstants = RetroMediaLab.Chips.CPU.Hitachi.SH2.Common.Sh2CompilationConstants;
using InstructionKind = RetroMediaLab.Chips.CPU.Hitachi.SH2.Common.Enums.Sh2InstructionKind;

namespace RetroMediaLab.Chips.CPU.Hitachi.SH2.Common;

internal partial class Sh2<TBus> where TBus : Contracts.ISh2Bus
{
    private sealed partial class PortableInstructionEmitter
    {

        private Dynarec.Value SignedWord(Dynarec.Value value)
            => Binary(Dynarec.IrOp.ShiftArithmetic, Shl(value, 16), U(16));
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
                    Store(Sh2CompilationConstants.Word.PollingEpoch, Add(Load(Sh2CompilationConstants.Word.PollingEpoch), U(1)));
                    Dynarec.Value result = Sub(Register(Rn), U(1));
                    Register(Rn, result);
                    SetT(Equal(result, 0));
                    if ((_key.Variant & Sh2CompilationConstants.IdleAccelerationProfile) != 0)
                    {
                        Dynarec.Value window = CallService(Sh2CompilationConstants.Helper.DtIdleWindow, Dynarec.DataType.I64, [U((uint)Rn)]);
                        Dynarec.Value loops = Low32(window);
                        BeginIf(NonZero(loops));
                        Register(Rn, Sub(Register(Rn), loops));
                        Store(Sh2CompilationConstants.Word.PollingEpoch, Add(Load(Sh2CompilationConstants.Word.PollingEpoch), loops));
                        Store(Sh2CompilationConstants.Word.PendingCounter, Pc);
                        Dynarec.Value clocks = Low32(EmitBinary(Dynarec.IrOp.ShiftRight, window, U(Sh2CompilationConstants.RegisterBits), Dynarec.DataType.I64));
                        Charge(Binary(Dynarec.IrOp.Multiply, loops, clocks));
                        EndIf();
                    }
                    break;
                }
                case InstructionKind.Addc:
                {
                    Dynarec.Value destination = Register(Rn);
                    Dynarec.Value first = Add(Register(Rm), destination);
                    Dynarec.Value result = Add(first, T);
                    Register(Rn, result);
                    SetT(Or(Binary(Dynarec.IrOp.LessUnsigned, first, destination),
                        Binary(Dynarec.IrOp.LessUnsigned, result, first)));
                    break;
                }
                case InstructionKind.Subc:
                {
                    Dynarec.Value destination = Register(Rn);
                    Dynarec.Value first = Sub(destination, Register(Rm));
                    Dynarec.Value result = Sub(first, T);
                    Register(Rn, result);
                    SetT(Or(Binary(Dynarec.IrOp.LessUnsigned, destination, first),
                        Binary(Dynarec.IrOp.LessUnsigned, first, result)));
                    break;
                }
                case InstructionKind.Negc:
                {
                    Dynarec.Value first = Sub(U(0), Register(Rm));
                    Dynarec.Value result = Sub(first, T);
                    Register(Rn, result);
                    SetT(Or(NonZero(first), Binary(Dynarec.IrOp.LessUnsigned, first, result)));
                    break;
                }
                case InstructionKind.Addv:
                case InstructionKind.Subv:
                {
                    Dynarec.Value destination = Register(Rn);
                    Dynarec.Value source = Register(Rm);
                    bool subtract = _kind == InstructionKind.Subv;
                    Dynarec.Value result = subtract ? Sub(destination, source) : Add(destination, source);
                    Dynarec.Value operands = subtract ? Xor(destination, source) : Not(Xor(destination, source));
                    Dynarec.Value overflow = Binary(Dynarec.IrOp.And, operands, Xor(destination, result));
                    Register(Rn, result);
                    SetT(Shr(overflow, 31));
                    break;
                }
                case InstructionKind.Mull:
                    StoreLow( Binary(Dynarec.IrOp.Multiply, Register(Rn), Register(Rm)));
                    Complete();
                    return true;
                case InstructionKind.Mulu:
                    StoreLow( Binary(Dynarec.IrOp.Multiply,
                        And(Register(Rn), ushort.MaxValue), And(Register(Rm), ushort.MaxValue)));
                    break;
                case InstructionKind.Muls:
                    StoreLow( Binary(Dynarec.IrOp.Multiply,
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
                case InstructionKind.And: Register(Rn, Binary(Dynarec.IrOp.And, Register(Rn), Register(Rm))); break;
                case InstructionKind.Or: Register(Rn, Or(Register(Rn), Register(Rm))); break;
                case InstructionKind.Xor: Register(Rn, Xor(Register(Rn), Register(Rm))); break;
                case InstructionKind.Not: Register(Rn, Not(Register(Rm))); break;
                case InstructionKind.Andi: Register(0, And(Register(0), (byte)_opcode)); break;
                case InstructionKind.Ori: Register(0, Or(Register(0), U((byte)_opcode))); break;
                case InstructionKind.Xori: Register(0, Xor(Register(0), U((byte)_opcode))); break;
                case InstructionKind.Tst: SetT(Equal(Binary(Dynarec.IrOp.And, Register(Rn), Register(Rm)), 0)); break;
                case InstructionKind.Tsti: SetT(Equal(And(Register(0), (byte)_opcode), 0)); break;
                case InstructionKind.Cmpeq: SetT(Binary(Dynarec.IrOp.Equal, Register(Rn), Register(Rm))); break;
                case InstructionKind.Cmpim: SetT(Equal(Register(0), unchecked((uint)(sbyte)_opcode))); break;
                case InstructionKind.Cmpgt: SetT(Binary(Dynarec.IrOp.LessSigned, Register(Rm), Register(Rn))); break;
                case InstructionKind.Cmphi: SetT(Binary(Dynarec.IrOp.LessUnsigned, Register(Rm), Register(Rn))); break;
                case InstructionKind.Cmpge: SetT(Equal(Binary(Dynarec.IrOp.LessSigned, Register(Rn), Register(Rm)), 0)); break;
                case InstructionKind.Cmphs: SetT(Equal(Binary(Dynarec.IrOp.LessUnsigned, Register(Rn), Register(Rm)), 0)); break;
                case InstructionKind.Cmppl: SetT(Binary(Dynarec.IrOp.LessSigned, U(0), Register(Rn))); break;
                case InstructionKind.Cmppz: SetT(Equal(Binary(Dynarec.IrOp.LessSigned, Register(Rn), U(0)), 0)); break;
                case InstructionKind.Cmpstr:
                {
                    Dynarec.Value different = Xor(Register(Rn), Register(Rm));
                    Dynarec.Value anyEqual = Equal(And(different, byte.MaxValue), 0);
                    for (uint shift = 8; shift < 32; shift += 8)
                        anyEqual = Or(anyEqual, Equal(And(Shr(different, shift), byte.MaxValue), 0));
                    SetT(anyEqual);
                    break;
                }
                case InstructionKind.Extub: Register(Rn, And(Register(Rm), byte.MaxValue)); break;
                case InstructionKind.Extuw: Register(Rn, And(Register(Rm), ushort.MaxValue)); break;
                case InstructionKind.Extsb:
                    Register(Rn, Binary(Dynarec.IrOp.ShiftArithmetic, Shl(Register(Rm), 24), U(24)));
                    break;
                case InstructionKind.Extsw: Register(Rn, SignedWord(Register(Rm))); break;
                case InstructionKind.Swapb:
                {
                    Dynarec.Value source = Register(Rm);
                    Register(Rn, Or(And(source, ~((uint)ushort.MaxValue)),
                        Or(Shl(And(source, byte.MaxValue), 8), And(Shr(source, 8), byte.MaxValue))));
                    break;
                }
                case InstructionKind.Swapw:
                {
                    Dynarec.Value source = Register(Rm);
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
                    Dynarec.Value source = Register(Rn);
                    SetT(Shr(source, 31));
                    Register(Rn, Shl(source, 1));
                    break;
                }
                case InstructionKind.Shlr:
                case InstructionKind.Shar:
                {
                    Dynarec.Value source = Register(Rn);
                    SetT(And(source, 1));
                    Register(Rn, _kind == InstructionKind.Shar
                        ? Binary(Dynarec.IrOp.ShiftArithmetic, source, U(1)) : Shr(source, 1));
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
                    Dynarec.Value source = Register(Rn);
                    Dynarec.Value shiftedOut = left ? Shr(source, 31) : And(source, 1);
                    Dynarec.Value shiftedIn = throughCarry ? T : shiftedOut;
                    Dynarec.Value result = left ? Or(Shl(source, 1), shiftedIn)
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

        private void Charge(Dynarec.Value clocks) => Call(Sh2CompilationConstants.Helper.Charge, clocks);
        private void StoreLow(Dynarec.Value result) => StoreAccumulatorParts(AccumulatorHigh, result);
        private bool TryEmitExtendedArithmetic()
        {
            switch (_kind)
            {
                case InstructionKind.Dmuls:
                case InstructionKind.Dmulu:
                    StoreAccumulator(EmitBinary(Dynarec.IrOp.Multiply,
                        Wide(Register(Rn), _kind == InstructionKind.Dmuls), Wide(Register(Rm), _kind == InstructionKind.Dmuls), Dynarec.DataType.I64));
                    break;
                case InstructionKind.Div0u:
                    StatusBit(Sh2CompilationConstants.DivisorSignBit, U(0));
                    StatusBit(Sh2CompilationConstants.QuotientBit, U(0));
                    SetT(U(0));
                    break;
                case InstructionKind.Div0s:
                {
                    Dynarec.Value q = Shr(Register(Rn), 31);
                    Dynarec.Value m = Shr(Register(Rm), 31);
                    StatusBit(Sh2CompilationConstants.QuotientBit, q);
                    StatusBit(Sh2CompilationConstants.DivisorSignBit, m);
                    SetT(Xor(q, m));
                    break;
                }
                case InstructionKind.Div1:
                {
                    Dynarec.Value oldQ = StatusBit(Sh2CompilationConstants.QuotientBit);
                    Dynarec.Value sign = Shr(Register(Rn), 31);
                    StatusBit(Sh2CompilationConstants.QuotientBit, sign);
                    Dynarec.Value first = Wide(Or(Shl(Register(Rn), 1), T), false);
                    // The generic source does not publish shifted Rn before Rm.
                    Dynarec.Value source = Wide(Register(Rm), false);
                    Dynarec.Value m = StatusBit(Sh2CompilationConstants.DivisorSignBit);
                    Dynarec.Value subtract = Binary(Dynarec.IrOp.Equal, oldQ, m);
                    Dynarec.Value result = Choose(subtract,
                        EmitBinary(Dynarec.IrOp.Subtract, first, source, Dynarec.DataType.I64),
                        EmitBinary(Dynarec.IrOp.Add, first, source, Dynarec.DataType.I64));
                    Register(Rn, Low32(result));
                    Dynarec.Value high = Low32(EmitBinary(Dynarec.IrOp.ShiftRight, result, U(Sh2CompilationConstants.RegisterBits), Dynarec.DataType.I64));
                    Dynarec.Value q = Xor(Xor(sign, m), And(high, 1));
                    StatusBit(Sh2CompilationConstants.QuotientBit, q);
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
