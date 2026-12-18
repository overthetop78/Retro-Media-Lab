using J = RetroMediaLab.Chips.Common.Dynarec.Jit;
using A = RetroMediaLab.Chips.CPU.Motorola.M68000.Common.M68000IrArithmetic;
using C = RetroMediaLab.Chips.CPU.Motorola.M68000.Common.M68000IrConstants;
using N = RetroMediaLab.Chips.CPU.Motorola.M68000.C68kJitConstants;

namespace RetroMediaLab.Chips.CPU.Motorola.M68000;

internal sealed partial class C68k
{
    private sealed partial class PortableInstructionEmitter
    {
        private J.Value ShiftLeft(J.Value value, J.Value count) => B(J.IrOp.ShiftLeft, value, count);
        private J.Value ShiftRight(J.Value value, J.Value count) => B(J.IrOp.ShiftRight, value, count);
        private J.Value ShiftSigned(J.Value value, J.Value count) => B(J.IrOp.ShiftArithmetic, value, count);
        private J.Value Both(J.Value first, J.Value second) => B(J.IrOp.And, first, second);
        private J.Value Different(J.Value first, J.Value second) => NonZero(Xor(first, second));
        private J.Value Remainder(J.Value value, uint modulus)
            => Sub(value, B(J.IrOp.Multiply, B(J.IrOp.DivideUnsigned32, value, U(modulus)), U(modulus)));
        private J.Value ShiftOverflow(J.Value source, J.Value count, int bits)
        {
            J.Value mask = And(ShiftSigned(U(N.SignedMinimum), Add(count, U((uint)(C.LongBits - bits)))),
                bits == C.LongBits ? uint.MaxValue : (1u << bits) - 1);
            J.Value selected = Both(source, mask);
            return _b.Choose(Both(NonZero(selected), Different(selected, mask)), U(C.OverflowFlag), U(0));
        }
        private void FinishRegisterShift(J.Value result, J.Value negative, J.Value notZero,
            J.Value carry, J.Value overflow, bool extend, int bits)
        {
            Store(N.Word.Carry, carry);
            if (extend) Store(N.Word.Extend, carry);
            Store(N.Word.Negative, negative);
            Store(N.Word.NotZero, notZero);
            Store(N.Word.Overflow, overflow);
            WriteRegisterSized(false, SourceRegister, result, bits);
            Ret();
        }
        private void FinishOrdinaryShift(J.Value result, J.Value carry, J.Value overflow,
            bool extend, int bits, bool maskNotZero)
            => FinishRegisterShift(result, Shr(result, (uint)(bits - C.ByteBits)),
                maskNotZero ? A.Truncate(_b, result, bits) : result, carry, overflow, extend, bits);

        private bool TryEmitRegisterShift()
        {
            if ((_tag & N.FamilyMask) != N.ShiftFamily ||
                ((_opcode >> N.InstructionSizeShift) & N.InstructionSizeMask) == N.InstructionSizeMask)
                return false;
            int bits = OperandBits();
            uint width = (uint)bits;
            uint mask = bits == C.LongBits ? uint.MaxValue : (1u << bits) - 1;
            bool variable = (_opcode & N.ShiftRegisterCountMask) != 0;
            bool left = (_opcode & N.DirectionMask) != 0;
            var kind = (N.RegisterShift)((_opcode >> N.ShiftKindShift) & N.ShiftKindMask);
            J.Value count = variable ? And(ReadRegister(false, RegisterX), N.ShiftCountMask)
                : U((uint)((RegisterX + N.RegisterCount - 1) % N.RegisterCount + 1));
            J.Value source = ReadRegister(false, SourceRegister, bits);
            if (kind == N.RegisterShift.Arithmetic && !left) source = A.SignExtend(_b, source, bits);
            Store(N.Word.ExecutionCycles, Sub(Cycles, B(J.IrOp.Multiply, count, U(N.ShiftCyclesPerBit))));
            if (variable)
            {
                _b.BeginIf(Equal(count, 0));
                Store(N.Word.Overflow, U(0));
                Store(N.Word.Carry, kind == N.RegisterShift.Extend ? Load(N.Word.Extend) : U(0));
                Store(N.Word.Negative, Shr(source, width - C.ByteBits));
                Store(N.Word.NotZero, source);
                // No register write and no X replacement in the zero-count path.
                Ret();
                _b.EndIf();
            }
            switch (kind)
            {
                case N.RegisterShift.Arithmetic when !left:
                    if (variable)
                    {
                        _b.BeginIf(B(J.IrOp.LessUnsigned, U(width - 1), count));
                        J.Value sign = NonZero(And(source, 1u << (bits - 1)));
                        J.Value carry = _b.Choose(sign, U(C.CarryFlag), U(0));
                        FinishRegisterShift(_b.Choose(sign, U(mask), U(0)),
                            _b.Choose(sign, U(C.NegativeFlag), U(0)), _b.Choose(sign, U(1), U(0)),
                            carry, U(0), true, bits);
                        _b.EndIf();
                    }
                    J.Value arithmeticCarry = variable && bits != C.ByteBits
                        ? Shl(ShiftRight(source, Sub(count, U(1))), CarryShift)
                        : ShiftLeft(source, Sub(U(CarryShift + 1), count));
                    FinishOrdinaryShift(ShiftSigned(source, count), arithmeticCarry, U(0), true, bits, false);
                    return true;
                case N.RegisterShift.Arithmetic:
                    if (variable || bits == C.ByteBits)
                    {
                        _b.BeginIf(B(J.IrOp.LessUnsigned, U(width - 1), count));
                        // The source compares the register count to 256, 65536
                        // or zero here; none can match a nonzero count >= width.
                        J.Value carry = variable ? U(0) : Shl(source, CarryShift);
                        FinishRegisterShift(U(0), U(0), U(0), carry,
                            _b.Choose(NonZero(source), U(C.OverflowFlag), U(0)), true, bits);
                        _b.EndIf();
                    }
                    J.Value aslCarry = variable
                        ? bits == C.LongBits ? Shl(ShiftRight(source, Sub(U(width), count)), CarryShift)
                            : Shr(ShiftLeft(source, count), width - C.ByteBits)
                        : bits == C.ByteBits ? ShiftLeft(source, count)
                            : ShiftRight(source, Sub(U(width - C.ByteBits), count));
                    J.Value aslResult = ShiftLeft(source, count);
                    if (variable) aslResult = And(aslResult, mask);
                    FinishOrdinaryShift(aslResult, aslCarry, ShiftOverflow(source, count, bits), true, bits, !variable);
                    return true;
                case N.RegisterShift.Logical:
                    if (variable)
                    {
                        if (bits == C.LongBits)
                        {
                            _b.BeginIf(Equal(count, width));
                            J.Value edge = left ? Shl(source, CarryShift) : Shr(source, width - 1 - CarryShift);
                            FinishRegisterShift(U(0), U(0), U(0), edge, U(0), true, bits);
                            _b.EndIf();
                        }
                        _b.BeginIf(B(J.IrOp.LessUnsigned, U(width), count));
                        FinishRegisterShift(U(0), U(0), U(0), U(0), U(0), true, bits);
                        _b.EndIf();
                    }
                    if (!left)
                    {
                        J.Value carry = variable && bits != C.ByteBits
                            ? Shl(ShiftRight(source, Sub(count, U(1))), CarryShift)
                            : ShiftLeft(source, Sub(U(CarryShift + 1), count));
                        J.Value result = ShiftRight(source, count);
                        FinishRegisterShift(result, U(0), result, carry, U(0), true, bits);
                    }
                    else
                    {
                        J.Value carry = variable
                            ? bits == C.LongBits ? Shl(ShiftRight(source, Sub(U(width), count)), CarryShift)
                                : Shr(ShiftLeft(source, count), width - C.ByteBits)
                            : bits == C.ByteBits ? ShiftLeft(source, count)
                                : ShiftRight(source, Sub(U(width - C.ByteBits), count));
                        J.Value result = ShiftLeft(source, count);
                        if (variable) result = And(result, mask);
                        FinishOrdinaryShift(result, carry, U(0), true, bits, !variable);
                    }
                    return true;
                case N.RegisterShift.Extend:
                    EmitRegisterExtendRotation(source, count, bits, left, variable);
                    return true;
                case N.RegisterShift.Rotate:
                    EmitRegisterRotation(source, count, bits, left, variable);
                    return true;
                default:
                    throw new InvalidOperationException(N.StateError);
            }
        }

        private void EmitRegisterExtendRotation(J.Value source, J.Value originalCount, int bits, bool left, bool variable)
        {
            uint width = (uint)bits;
            J.Value count = variable ? Remainder(originalCount, width + 1) : originalCount;
            if (bits != C.LongBits)
            {
                J.Value extended = Or(source, Shl(And(Load(N.Word.Extend), C.CarryFlag), width - C.ByteBits));
                J.Value result = left
                    ? Or(ShiftLeft(extended, count), ShiftRight(extended, Sub(U(width + 1), count)))
                    : Or(ShiftRight(extended, count), ShiftLeft(extended, Sub(U(width + 1), count)));
                FinishOrdinaryShift(result, Shr(result, width - C.ByteBits), U(0), true, bits, true);
                return;
            }
            if (variable)
            {
                _b.BeginIf(Equal(count, 0));
                FinishOrdinaryShift(source, Load(N.Word.Extend), U(0), false, bits, false);
                _b.EndIf();
            }
            J.Value oldExtend = And(Load(N.Word.Extend), C.CarryFlag);
            J.Value carry = variable
                ? Shl(ShiftRight(source, Sub(U(width), count)), ExtendShift)
                : left ? ShiftRight(source, Sub(U(width - CarryShift), count))
                    : ShiftLeft(source, Sub(U(CarryShift + 1), count));
            _b.BeginIf(Equal(count, 1));
            J.Value one = left ? Or(Shl(source, 1), Shr(oldExtend, ExtendShift))
                : Or(Shr(source, 1), Shl(oldExtend, width - ExtendShift - 1));
            FinishOrdinaryShift(one, carry, U(0), true, bits, false);
            _b.EndIf();
            J.Value rotated = left
                ? Or(ShiftLeft(source, count), ShiftRight(source, Sub(U(width + 1), count)))
                : Or(ShiftRight(source, count), ShiftLeft(source, Sub(U(width + 1), count)));
            J.Value insert = variable
                ? left ? ShiftLeft(Shr(oldExtend, ExtendShift), Sub(count, U(1)))
                    : ShiftRight(Shl(oldExtend, width - ExtendShift - 1), Sub(count, U(1)))
                : left ? ShiftRight(oldExtend, Sub(U(ExtendShift + 1), count))
                    : ShiftLeft(oldExtend, Sub(U(width - ExtendShift), count));
            FinishOrdinaryShift(Or(rotated, insert), carry, U(0), true, bits, false);
        }

        private void EmitRegisterRotation(J.Value source, J.Value originalCount, int bits, bool left, bool variable)
        {
            uint width = (uint)bits;
            J.Value count = variable ? And(originalCount, width - 1) : originalCount;
            if (variable && left)
            {
                _b.BeginIf(Equal(count, 0));
                FinishOrdinaryShift(source, Shl(source, CarryShift), U(0), false, bits, false);
                _b.EndIf();
            }
            J.Value result = left
                ? Or(ShiftLeft(source, count), ShiftRight(source, Sub(U(width), count)))
                : Or(ShiftRight(source, count), ShiftLeft(source, Sub(U(width), count)));
            J.Value carry;
            if (left)
            {
                carry = variable
                    ? bits == C.LongBits ? Shl(ShiftRight(source, Sub(U(width), count)), CarryShift)
                        : Shr(ShiftLeft(source, count), width - C.ByteBits)
                    : bits == C.ByteBits ? ShiftLeft(source, count)
                        : ShiftRight(source, Sub(U(width - C.ByteBits), count));
                if (variable && bits != C.LongBits) result = A.Truncate(_b, result, bits);
            }
            else if (variable)
            {
                J.Value last = And(Sub(count, U(1)), width - 1);
                carry = bits == C.ByteBits ? ShiftLeft(source, Sub(U(CarryShift), last))
                    : Shl(ShiftRight(source, last), CarryShift);
            }
            else carry = ShiftLeft(source, Sub(U(CarryShift + 1), count));
            FinishOrdinaryShift(result, carry, U(0), false, bits, true);
        }
    }
}
