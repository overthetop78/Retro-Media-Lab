using Dynarec = RetroMediaLab.Chips.Common.Dynarec.Dynarec;
using M68000Arithmetic = RetroMediaLab.Chips.CPU.Motorola.M68000.Common.M68000CompilationArithmetic;
using M68000Constants = RetroMediaLab.Chips.CPU.Motorola.M68000.Common.M68000CompilationConstants;
using C68kConstants = RetroMediaLab.Chips.CPU.Motorola.M68000.C68kCompilationConstants;

namespace RetroMediaLab.Chips.CPU.Motorola.M68000;

internal sealed partial class C68k
{
    private sealed partial class PortableInstructionEmitter
    {
        private Dynarec.Value ShiftLeft(Dynarec.Value value, Dynarec.Value count) => B(Dynarec.IrOp.ShiftLeft, value, count);
        private Dynarec.Value ShiftRight(Dynarec.Value value, Dynarec.Value count) => B(Dynarec.IrOp.ShiftRight, value, count);
        private Dynarec.Value ShiftSigned(Dynarec.Value value, Dynarec.Value count) => B(Dynarec.IrOp.ShiftArithmetic, value, count);
        private Dynarec.Value Both(Dynarec.Value first, Dynarec.Value second) => B(Dynarec.IrOp.And, first, second);
        private Dynarec.Value Different(Dynarec.Value first, Dynarec.Value second) => NonZero(Xor(first, second));
        private Dynarec.Value Remainder(Dynarec.Value value, uint modulus)
            => M68000Arithmetic.ShiftRemainder(_b, value, modulus);
        private Dynarec.Value ShiftOverflow(Dynarec.Value source, Dynarec.Value count, int bits)
        {
            Dynarec.Value mask = And(ShiftSigned(U(C68kConstants.SignedMinimum), Add(count, U((uint)(M68000Constants.LongBits - bits)))),
                bits == M68000Constants.LongBits ? uint.MaxValue : (1u << bits) - 1);
            Dynarec.Value selected = Both(source, mask);
            return Choose(Both(NonZero(selected), Different(selected, mask)), U(M68000Constants.OverflowFlag), U(0));
        }
        private void FinishRegisterShift(Dynarec.Value result, Dynarec.Value negative, Dynarec.Value notZero,
            Dynarec.Value carry, Dynarec.Value overflow, bool extend, int bits)
        {
            Store(C68kConstants.Word.Carry, carry);
            if (extend) Store(C68kConstants.Word.Extend, carry);
            Store(C68kConstants.Word.Negative, negative);
            Store(C68kConstants.Word.NotZero, notZero);
            Store(C68kConstants.Word.Overflow, overflow);
            WriteRegisterSized(false, SourceRegister, result, bits);
            Ret();
        }
        private void FinishOrdinaryShift(Dynarec.Value result, Dynarec.Value carry, Dynarec.Value overflow,
            bool extend, int bits, bool maskNotZero)
            => FinishRegisterShift(result, Shr(result, (uint)(bits - M68000Constants.ByteBits)),
                maskNotZero ? M68000Arithmetic.Truncate(_b, result, bits) : result, carry, overflow, extend, bits);

        private bool TryEmitRegisterShift()
        {
            if ((_tag & C68kConstants.FamilyMask) != C68kConstants.ShiftFamily ||
                ((_opcode >> C68kConstants.InstructionSizeShift) & C68kConstants.InstructionSizeMask) == C68kConstants.InstructionSizeMask)
                return false;
            int bits = OperandBits();
            uint width = (uint)bits;
            uint mask = bits == M68000Constants.LongBits ? uint.MaxValue : (1u << bits) - 1;
            bool variable = (_opcode & C68kConstants.ShiftRegisterCountMask) != 0;
            bool left = (_opcode & C68kConstants.DirectionMask) != 0;
            var kind = (C68kConstants.RegisterShift)((_opcode >> C68kConstants.ShiftKindShift) & C68kConstants.ShiftKindMask);
            Dynarec.Value count = variable ? And(ReadRegister(false, RegisterX), C68kConstants.ShiftCountMask)
                : U((uint)((RegisterX + C68kConstants.RegisterCount - 1) % C68kConstants.RegisterCount + 1));
            Dynarec.Value source = ReadRegister(false, SourceRegister, bits);
            if (kind == C68kConstants.RegisterShift.Arithmetic && !left) source = M68000Arithmetic.SignExtend(_b, source, bits);
            Store(C68kConstants.Word.ExecutionCycles, Sub(Cycles, B(Dynarec.IrOp.Multiply, count, U(C68kConstants.ShiftCyclesPerBit))));
            if (variable)
            {
                BeginIf(Equal(count, 0));
                Store(C68kConstants.Word.Overflow, U(0));
                Store(C68kConstants.Word.Carry, kind == C68kConstants.RegisterShift.Extend ? Load(C68kConstants.Word.Extend) : U(0));
                Store(C68kConstants.Word.Negative, Shr(source, width - M68000Constants.ByteBits));
                Store(C68kConstants.Word.NotZero, source);
                // No register write and no X replacement in the zero-count path.
                Ret();
                EndIf();
            }
            switch (kind)
            {
                case C68kConstants.RegisterShift.Arithmetic when !left:
                    if (variable)
                    {
                        BeginIf(B(Dynarec.IrOp.LessUnsigned, U(width - 1), count));
                        Dynarec.Value sign = NonZero(And(source, 1u << (bits - 1)));
                        Dynarec.Value carry = Choose(sign, U(M68000Constants.CarryFlag), U(0));
                        FinishRegisterShift(Choose(sign, U(mask), U(0)),
                            Choose(sign, U(M68000Constants.NegativeFlag), U(0)), Choose(sign, U(1), U(0)),
                            carry, U(0), true, bits);
                        EndIf();
                    }
                    Dynarec.Value arithmeticCarry = variable && bits != M68000Constants.ByteBits
                        ? Shl(ShiftRight(source, Sub(count, U(1))), CarryShift)
                        : ShiftLeft(source, Sub(U(CarryShift + 1), count));
                    FinishOrdinaryShift(ShiftSigned(source, count), arithmeticCarry, U(0), true, bits, false);
                    return true;
                case C68kConstants.RegisterShift.Arithmetic:
                    if (variable || bits == M68000Constants.ByteBits)
                    {
                        BeginIf(B(Dynarec.IrOp.LessUnsigned, U(width - 1), count));
                        // The source compares the register count to 256, 65536
                        // or zero here; none can match a nonzero count >= width.
                        Dynarec.Value carry = variable ? U(0) : Shl(source, CarryShift);
                        FinishRegisterShift(U(0), U(0), U(0), carry,
                            Choose(NonZero(source), U(M68000Constants.OverflowFlag), U(0)), true, bits);
                        EndIf();
                    }
                    Dynarec.Value aslCarry = variable
                        ? bits == M68000Constants.LongBits ? Shl(ShiftRight(source, Sub(U(width), count)), CarryShift)
                            : Shr(ShiftLeft(source, count), width - M68000Constants.ByteBits)
                        : bits == M68000Constants.ByteBits ? ShiftLeft(source, count)
                            : ShiftRight(source, Sub(U(width - M68000Constants.ByteBits), count));
                    Dynarec.Value aslResult = ShiftLeft(source, count);
                    if (variable) aslResult = And(aslResult, mask);
                    FinishOrdinaryShift(aslResult, aslCarry, ShiftOverflow(source, count, bits), true, bits, !variable);
                    return true;
                case C68kConstants.RegisterShift.Logical:
                    if (variable)
                    {
                        if (bits == M68000Constants.LongBits)
                        {
                            BeginIf(Equal(count, width));
                            Dynarec.Value edge = left ? Shl(source, CarryShift) : Shr(source, width - 1 - CarryShift);
                            FinishRegisterShift(U(0), U(0), U(0), edge, U(0), true, bits);
                            EndIf();
                        }
                        BeginIf(B(Dynarec.IrOp.LessUnsigned, U(width), count));
                        FinishRegisterShift(U(0), U(0), U(0), U(0), U(0), true, bits);
                        EndIf();
                    }
                    if (!left)
                    {
                        Dynarec.Value carry = variable && bits != M68000Constants.ByteBits
                            ? Shl(ShiftRight(source, Sub(count, U(1))), CarryShift)
                            : ShiftLeft(source, Sub(U(CarryShift + 1), count));
                        Dynarec.Value result = ShiftRight(source, count);
                        FinishRegisterShift(result, U(0), result, carry, U(0), true, bits);
                    }
                    else
                    {
                        Dynarec.Value carry = variable
                            ? bits == M68000Constants.LongBits ? Shl(ShiftRight(source, Sub(U(width), count)), CarryShift)
                                : Shr(ShiftLeft(source, count), width - M68000Constants.ByteBits)
                            : bits == M68000Constants.ByteBits ? ShiftLeft(source, count)
                                : ShiftRight(source, Sub(U(width - M68000Constants.ByteBits), count));
                        Dynarec.Value result = ShiftLeft(source, count);
                        if (variable) result = And(result, mask);
                        FinishOrdinaryShift(result, carry, U(0), true, bits, !variable);
                    }
                    return true;
                case C68kConstants.RegisterShift.Extend:
                    EmitRegisterExtendRotation(source, count, bits, left, variable);
                    return true;
                case C68kConstants.RegisterShift.Rotate:
                    EmitRegisterRotation(source, count, bits, left, variable);
                    return true;
                default:
                    throw new InvalidOperationException(C68kConstants.StateError);
            }
        }

        private void EmitRegisterExtendRotation(Dynarec.Value source, Dynarec.Value originalCount, int bits, bool left, bool variable)
        {
            uint width = (uint)bits;
            Dynarec.Value count = variable ? Remainder(originalCount, width + 1) : originalCount;
            if (bits != M68000Constants.LongBits)
            {
                Dynarec.Value extended = Or(source, Shl(And(Load(C68kConstants.Word.Extend), M68000Constants.CarryFlag), width - M68000Constants.ByteBits));
                Dynarec.Value result = left
                    ? Or(ShiftLeft(extended, count), ShiftRight(extended, Sub(U(width + 1), count)))
                    : Or(ShiftRight(extended, count), ShiftLeft(extended, Sub(U(width + 1), count)));
                FinishOrdinaryShift(result, Shr(result, width - M68000Constants.ByteBits), U(0), true, bits, true);
                return;
            }
            if (variable)
            {
                BeginIf(Equal(count, 0));
                FinishOrdinaryShift(source, Load(C68kConstants.Word.Extend), U(0), false, bits, false);
                EndIf();
            }
            Dynarec.Value oldExtend = And(Load(C68kConstants.Word.Extend), M68000Constants.CarryFlag);
            Dynarec.Value carry = variable
                ? Shl(ShiftRight(source, Sub(U(width), count)), ExtendShift)
                : left ? ShiftRight(source, Sub(U(width - CarryShift), count))
                    : ShiftLeft(source, Sub(U(CarryShift + 1), count));
            BeginIf(Equal(count, 1));
            Dynarec.Value one = left ? Or(Shl(source, 1), Shr(oldExtend, ExtendShift))
                : Or(Shr(source, 1), Shl(oldExtend, width - ExtendShift - 1));
            FinishOrdinaryShift(one, carry, U(0), true, bits, false);
            EndIf();
            Dynarec.Value rotated = left
                ? Or(ShiftLeft(source, count), ShiftRight(source, Sub(U(width + 1), count)))
                : Or(ShiftRight(source, count), ShiftLeft(source, Sub(U(width + 1), count)));
            Dynarec.Value insert = variable
                ? left ? ShiftLeft(Shr(oldExtend, ExtendShift), Sub(count, U(1)))
                    : ShiftRight(Shl(oldExtend, width - ExtendShift - 1), Sub(count, U(1)))
                : left ? ShiftRight(oldExtend, Sub(U(ExtendShift + 1), count))
                    : ShiftLeft(oldExtend, Sub(U(width - ExtendShift), count));
            FinishOrdinaryShift(Or(rotated, insert), carry, U(0), true, bits, false);
        }

        private void EmitRegisterRotation(Dynarec.Value source, Dynarec.Value originalCount, int bits, bool left, bool variable)
        {
            uint width = (uint)bits;
            Dynarec.Value count = variable ? And(originalCount, width - 1) : originalCount;
            if (variable && left)
            {
                BeginIf(Equal(count, 0));
                FinishOrdinaryShift(source, Shl(source, CarryShift), U(0), false, bits, false);
                EndIf();
            }
            Dynarec.Value result = left
                ? Or(ShiftLeft(source, count), ShiftRight(source, Sub(U(width), count)))
                : Or(ShiftRight(source, count), ShiftLeft(source, Sub(U(width), count)));
            Dynarec.Value carry;
            if (left)
            {
                carry = variable
                    ? bits == M68000Constants.LongBits ? Shl(ShiftRight(source, Sub(U(width), count)), CarryShift)
                        : Shr(ShiftLeft(source, count), width - M68000Constants.ByteBits)
                    : bits == M68000Constants.ByteBits ? ShiftLeft(source, count)
                        : ShiftRight(source, Sub(U(width - M68000Constants.ByteBits), count));
                if (variable && bits != M68000Constants.LongBits) result = M68000Arithmetic.Truncate(_b, result, bits);
            }
            else if (variable)
            {
                Dynarec.Value last = And(Sub(count, U(1)), width - 1);
                carry = bits == M68000Constants.ByteBits ? ShiftLeft(source, Sub(U(CarryShift), last))
                    : Shl(ShiftRight(source, last), CarryShift);
            }
            else carry = ShiftLeft(source, Sub(U(CarryShift + 1), count));
            FinishOrdinaryShift(result, carry, U(0), false, bits, true);
        }
    }
}
