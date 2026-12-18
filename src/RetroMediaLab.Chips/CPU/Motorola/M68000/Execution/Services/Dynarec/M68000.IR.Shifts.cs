using J = RetroMediaLab.Chips.Common.Dynarec.Jit;
using A = RetroMediaLab.Chips.CPU.Motorola.M68000.Common.M68000IrArithmetic;
using C = RetroMediaLab.Chips.CPU.Motorola.M68000.Common.M68000IrConstants;
using M = RetroMediaLab.Chips.CPU.Motorola.M68000.Execution.M68000InstructionMetadata;
using N = RetroMediaLab.Chips.CPU.Motorola.M68000.Execution.M68000JitConstants;

namespace RetroMediaLab.Chips.CPU.Motorola.M68000.Execution;

public sealed partial class Cpu68000<TBus> where TBus : class, ICpu68000Bus
{
    private sealed partial class PortableInstructionEmitter
    {
        private J.Value ShiftValue(J.Value value, J.Value count, bool left)
            => Binary(left ? J.IrOp.ShiftLeft : J.IrOp.ShiftRight, value, count);

        private J.Value BoundedShift(J.Value value, J.Value count, bool left)
            => _b.Choose(Binary(J.IrOp.LessUnsigned, count, Const(C.LongBits)),
                ShiftValue(value, count, left), Const(0));

        private J.Value ShiftRemainder(J.Value count, uint period)
        {
            J.Value quotient = Binary(J.IrOp.DivideUnsigned32, count, Const(period));
            return Sub(count, Binary(J.IrOp.Multiply, quotient, Const(period)));
        }

        private J.Value RotateSource(J.Value source, J.Value count, int width, bool left)
        {
            J.Value complementary = Sub(Const((uint)width), count);
            J.Value first = width >= C.LongBits
                ? BoundedShift(source, count, left) : ShiftValue(source, count, left);
            J.Value second = width >= C.LongBits
                ? BoundedShift(source, complementary, !left) : ShiftValue(source, complementary, !left);
            J.Value result = Or(first, second);
            // Source ROL/ROR 9 and 17 deliberately do not truncate the result.
            return width is C.ByteBits or C.WordBits
                ? A.Truncate(_b, result, width) : result;
        }

        private void ShiftTiming(J.Value count, bool registerCount)
        {
            ChargeClocks(ShiftLeft(count, 1));
            if (registerCount) SkipRefresh();
        }

        private void ShiftResultFlags(J.Value result, int bits, J.Value carry,
            J.Value overflow, bool extend, bool logicalRight = false)
        {
            Store(N.Negative, logicalRight ? Const(0) : ShiftRight(result, (uint)(bits - C.ByteBits)));
            Store(N.NotZero, result);
            Store(N.Overflow, overflow);
            Store(N.Carry, carry);
            if (extend) Store(N.Extend, carry);
        }

        private void EmitZeroShift(RegisterReference destination, J.Value source,
            int bits, bool throughExtend)
        {
            Store(N.Carry, throughExtend ? Load(N.Extend) : Const(0));
            // Small ROX zero-count handlers observe the full register for raw N.
            J.Value negative = throughExtend && bits != C.LongBits ? Read(destination) : source;
            Store(N.Negative, ShiftRight(negative, (uint)(bits - C.ByteBits)));
            Store(N.NotZero, source);
            Store(N.Overflow, Const(0));
        }

        private void EmitPlainShiftActive(RegisterReference destination, J.Value source,
            J.Value count, int bits, bool registerCount, bool left, bool arithmetic)
        {
            uint mask = bits == C.LongBits ? uint.MaxValue : (1u << bits) - 1;
            J.Value result;
            if (!left && arithmetic)
            {
                J.Value signed = A.SignExtend(_b, source, bits);
                result = A.Truncate(_b, Binary(J.IrOp.ShiftArithmetic, signed, count), bits);
            }
            else result = A.Truncate(_b, ShiftValue(source, count, left), bits);

            ShiftTiming(count, registerCount);
            bool strict = arithmetic || bits == C.LongBits;
            J.Value small = Binary(J.IrOp.LessUnsigned, count, Const((uint)bits + (strict ? 0u : 1u)));
            if (!registerCount) small = Const(1); // Encoded count is 1..8, with source immediate rules.
            _b.BeginIf(small);
            WriteSized(destination, result, bits);
            J.Value carry;
            if (!left)
                carry = bits == C.ByteBits || !registerCount
                    ? ShiftValue(source, Sub(Const(9), count), left: true)
                    : ShiftLeft(ShiftValue(source, Sub(count, Const(1)), left: false), C.CarryShift);
            else if (bits == C.ByteBits)
                carry = ShiftValue(source, count, left: true);
            else if (!registerCount)
                carry = ShiftValue(source, Sub(Const((uint)(bits - C.ByteBits)), count), left: false);
            else if (bits == C.WordBits)
                carry = ShiftRight(ShiftValue(source, count, left: true), C.CarryShift);
            else
                carry = ShiftLeft(ShiftValue(source, Sub(Const(C.LongBits), count), left: false), C.CarryShift);

            J.Value overflow = Const(0);
            if (left && arithmetic)
            {
                J.Value extent = Add(count, Const(1));
                J.Value topMask = _b.Choose(
                    Binary(J.IrOp.LessUnsigned, extent, Const((uint)bits)),
                    And(ShiftValue(Const(mask), Sub(Const((uint)bits), extent), left: true), mask), Const(mask));
                J.Value signs = Binary(J.IrOp.And, source, topMask);
                J.Value all = Binary(J.IrOp.Equal, signs, topMask);
                if (bits == C.ByteBits && !registerCount)
                    all = Binary(J.IrOp.And, all, Binary(J.IrOp.LessUnsigned, count, Const(C.ByteBits)));
                overflow = ShiftLeft(Equal(Or(Equal(signs, 0), all), 0), 7);
            }
            ShiftResultFlags(result, bits, carry, overflow, extend: true, logicalRight: !left && !arithmetic);
            _b.EndIf();

            if (!registerCount) return;
            _b.BeginIf(Equal(small, 0));
            if (!left && arithmetic)
            {
                J.Value negative = NonZero(And(source, 1u << (bits - 1)));
                J.Value fill = _b.Choose(negative, Const(mask), Const(0));
                WriteSized(destination, fill, bits);
                Store(N.Carry, ShiftLeft(negative, C.CarryShift));
                Store(N.Extend, ShiftLeft(negative, C.CarryShift));
                Store(N.Negative, ShiftLeft(negative, 7));
                Store(N.NotZero, _b.Choose(negative, Const(uint.MaxValue), Const(0)));
                Store(N.Overflow, Const(0));
            }
            else
            {
                WriteSized(destination, Const(0), bits);
                J.Value tailCarry = Const(0);
                if (left && arithmetic || bits == C.LongBits)
                {
                    J.Value last = left ? And(source, 1) : ShiftRight(source, C.LongBits - 1);
                    tailCarry = _b.Choose(Equal(count, (uint)bits), ShiftLeft(last, C.CarryShift), Const(0));
                }
                ShiftResultFlags(Const(0), bits, tailCarry,
                    left && arithmetic ? ShiftLeft(NonZero(source), 7) : Const(0), extend: true);
            }
            _b.EndIf();
        }

        private void EmitRotateActive(RegisterReference destination, J.Value source,
            J.Value count, int bits, bool registerCount, bool left)
        {
            J.Value effective = And(count, (uint)bits - 1);
            J.Value result = RotateSource(source, effective, bits, left);
            ShiftTiming(count, registerCount);
            bool omitFullTurnWrite = registerCount && left && bits != C.LongBits;
            if (omitFullTurnWrite) _b.BeginIf(NonZero(effective));
            WriteSized(destination, result, bits);
            if (omitFullTurnWrite) _b.EndIf();

            J.Value carry;
            if (!registerCount)
            {
                carry = left
                    ? bits == C.ByteBits ? ShiftValue(source, count, true)
                        : ShiftValue(source, Sub(Const((uint)(bits - C.ByteBits)), count), false)
                    : ShiftValue(source, Sub(Const(9), count), true);
            }
            else if (left)
            {
                carry = bits == C.LongBits
                    ? ShiftLeft(ShiftValue(source, And(Sub(Const(C.LongBits), effective), C.LongBits - 1), false), C.CarryShift)
                    : bits == C.WordBits
                        ? ShiftRight(ShiftValue(source, effective, true), C.CarryShift)
                        : ShiftValue(source, effective, true);
                if (bits != C.LongBits)
                    carry = _b.Choose(Equal(effective, 0), ShiftLeft(And(source, 1), C.CarryShift), carry);
            }
            else
            {
                J.Value bit = And(Sub(effective, Const(1)), (uint)bits - 1);
                carry = bits == C.ByteBits
                    ? ShiftValue(source, Sub(Const(C.ByteBits), bit), true)
                    : ShiftLeft(ShiftValue(source, bit, false), C.CarryShift);
            }
            ShiftResultFlags(result, bits, carry, Const(0), extend: false);
        }

        private void EmitExtendRotateActive(RegisterReference destination, J.Value source,
            J.Value count, int bits, bool registerCount, bool left)
        {
            J.Value effective = ShiftRemainder(count, (uint)bits + 1);
            J.Value oldExtend = And(ShiftRight(Load(N.Extend), C.CarryShift), 1);
            if (bits != C.LongBits)
            {
                J.Value extended = Or(source, ShiftLeft(oldExtend, (uint)bits));
                J.Value rotated = RotateSource(extended, effective, bits + 1, left);
                J.Value result = A.Truncate(_b, rotated, bits);
                ShiftTiming(count, registerCount);
                J.Value carry = ShiftRight(rotated, (uint)(bits - C.ByteBits));
                Store(N.Carry, carry);
                Store(N.Extend, carry);
                WriteSized(destination, result, bits);
                Store(N.Negative, ShiftRight(result, (uint)(bits - C.ByteBits)));
                Store(N.NotZero, result);
                Store(N.Overflow, Const(0));
                return;
            }

            J.Value insertedBit = left ? Sub(effective, Const(1)) : Sub(Const(C.LongBits), effective);
            J.Value outgoingBit = left ? Sub(Const(C.LongBits), effective) : Sub(effective, Const(1));
            J.Value rotatedLong = RotateSource(source, effective, C.LongBits + 1, left);
            J.Value resultLong = Or(Binary(J.IrOp.And, rotatedLong,
                Not(ShiftValue(Const(1), insertedBit, true))), ShiftValue(oldExtend, insertedBit, true));
            J.Value carryLong = ShiftLeft(NonZero(Binary(J.IrOp.And, source,
                ShiftValue(Const(1), outgoingBit, true))), C.CarryShift);
            ShiftTiming(count, registerCount);
            _b.BeginIf(NonZero(effective));
            Write(destination, resultLong);
            Store(N.Extend, carryLong);
            _b.EndIf();
            J.Value actualResult = _b.Choose(NonZero(effective), resultLong, source);
            Store(N.Carry, Load(N.Extend));
            Store(N.Negative, ShiftRight(actualResult, C.LongBits - C.ByteBits));
            Store(N.NotZero, actualResult);
            Store(N.Overflow, Const(0));
        }

        private bool TryEmitRegisterShift()
        {
            if (_descriptor.First is not (M.Form.S or M.Form.R)) return false;
            M.Operation operation = _descriptor.Operation;
            if (operation is not (M.Operation.Asr or M.Operation.Asl or M.Operation.Lsr or
                M.Operation.Lsl or M.Operation.Rol or M.Operation.Ror or M.Operation.Roxl or M.Operation.Roxr)) return false;
            int bits = _descriptor.HandlerWidth;
            bool registerCount = _descriptor.First == M.Form.R;
            RegisterReference destination = DataY;
            J.Value count = registerCount ? And(Read(DataX), 63)
                : Add(And(Sub(ShiftRight(Ir, 9), Const(1)), 7), Const(1));
            J.Value source = Read(destination, bits);
            bool throughExtend = operation is M.Operation.Roxl or M.Operation.Roxr;
            bool left = operation is M.Operation.Asl or M.Operation.Lsl or M.Operation.Rol or M.Operation.Roxl;

            if (registerCount)
            {
                _b.BeginIf(Equal(count, 0));
                EmitZeroShift(destination, source, bits, throughExtend);
                _b.EndIf();
                _b.BeginIf(NonZero(count));
            }
            if (throughExtend) EmitExtendRotateActive(destination, source, count, bits, registerCount, left);
            else if (operation is M.Operation.Rol or M.Operation.Ror)
                EmitRotateActive(destination, source, count, bits, registerCount, left);
            else EmitPlainShiftActive(destination, source, count, bits, registerCount, left,
                operation is M.Operation.Asr or M.Operation.Asl);
            if (registerCount) _b.EndIf();
            return true;
        }
    }
}
