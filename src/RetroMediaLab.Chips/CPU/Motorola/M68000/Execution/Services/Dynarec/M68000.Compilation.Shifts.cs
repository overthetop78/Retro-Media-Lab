using Dynarec = RetroMediaLab.Chips.Common.Dynarec.Dynarec;
using M68000Arithmetic = RetroMediaLab.Chips.CPU.Motorola.M68000.Common.M68000CompilationArithmetic;
using M68000Constants = RetroMediaLab.Chips.CPU.Motorola.M68000.Common.M68000CompilationConstants;
using M68000Metadata = RetroMediaLab.Chips.CPU.Motorola.M68000.Execution.M68000InstructionMetadata;
using M68000NativeConstants = RetroMediaLab.Chips.CPU.Motorola.M68000.Execution.M68000NativeConstants;

namespace RetroMediaLab.Chips.CPU.Motorola.M68000.Execution;

public sealed partial class Cpu68000<TBus> where TBus : class, ICpu68000Bus
{
    private sealed partial class PortableInstructionEmitter
    {
        private Dynarec.Value ShiftValue(Dynarec.Value value, Dynarec.Value count, bool left)
            => Binary(left ? Dynarec.IrOp.ShiftLeft : Dynarec.IrOp.ShiftRight, value, count);

        private Dynarec.Value BoundedShift(Dynarec.Value value, Dynarec.Value count, bool left)
            => Choose(Binary(Dynarec.IrOp.LessUnsigned, count, Const(M68000Constants.LongBits)),
                ShiftValue(value, count, left), Const(0));

        private Dynarec.Value ShiftRemainder(Dynarec.Value count, uint period)
            => M68000Arithmetic.ShiftRemainder(_b, count, period);

        private Dynarec.Value RotateSource(Dynarec.Value source, Dynarec.Value count, int width, bool left)
        {
            Dynarec.Value complementary = Sub(Const((uint)width), count);
            Dynarec.Value first = width >= M68000Constants.LongBits
                ? BoundedShift(source, count, left) : ShiftValue(source, count, left);
            Dynarec.Value second = width >= M68000Constants.LongBits
                ? BoundedShift(source, complementary, !left) : ShiftValue(source, complementary, !left);
            Dynarec.Value result = Or(first, second);
            // Source ROL/ROR 9 and 17 deliberately do not truncate the result.
            return width is M68000Constants.ByteBits or M68000Constants.WordBits
                ? M68000Arithmetic.Truncate(_b, result, width) : result;
        }

        private void ShiftTiming(Dynarec.Value count, bool registerCount)
        {
            ChargeClocks(ShiftLeft(count, 1));
            if (registerCount) SkipRefresh();
        }

        private void ShiftResultFlags(Dynarec.Value result, int bits, Dynarec.Value carry,
            Dynarec.Value overflow, bool extend, bool logicalRight = false)
        {
            Store(M68000NativeConstants.Negative, logicalRight ? Const(0) : ShiftRight(result, (uint)(bits - M68000Constants.ByteBits)));
            Store(M68000NativeConstants.NotZero, result);
            Store(M68000NativeConstants.Overflow, overflow);
            Store(M68000NativeConstants.Carry, carry);
            if (extend) Store(M68000NativeConstants.Extend, carry);
        }

        private void EmitZeroShift(RegisterReference destination, Dynarec.Value source,
            int bits, bool throughExtend)
        {
            Store(M68000NativeConstants.Carry, throughExtend ? Load(M68000NativeConstants.Extend) : Const(0));
            // Small ROX zero-count handlers observe the full register for raw M68000NativeConstants.
            Dynarec.Value negative = throughExtend && bits != M68000Constants.LongBits ? Read(destination) : source;
            Store(M68000NativeConstants.Negative, ShiftRight(negative, (uint)(bits - M68000Constants.ByteBits)));
            Store(M68000NativeConstants.NotZero, source);
            Store(M68000NativeConstants.Overflow, Const(0));
        }

        private void EmitPlainShiftActive(RegisterReference destination, Dynarec.Value source,
            Dynarec.Value count, int bits, bool registerCount, bool left, bool arithmetic)
        {
            uint mask = bits == M68000Constants.LongBits ? uint.MaxValue : (1u << bits) - 1;
            Dynarec.Value result;
            if (!left && arithmetic)
            {
                Dynarec.Value signed = M68000Arithmetic.SignExtend(_b, source, bits);
                result = M68000Arithmetic.Truncate(_b, Binary(Dynarec.IrOp.ShiftArithmetic, signed, count), bits);
            }
            else result = M68000Arithmetic.Truncate(_b, ShiftValue(source, count, left), bits);

            ShiftTiming(count, registerCount);
            bool strict = arithmetic || bits == M68000Constants.LongBits;
            Dynarec.Value small = Binary(Dynarec.IrOp.LessUnsigned, count, Const((uint)bits + (strict ? 0u : 1u)));
            if (!registerCount) small = Const(1); // Encoded count is 1..8, with source immediate rules.
            BeginIf(small);
            WriteSized(destination, result, bits);
            Dynarec.Value carry;
            if (!left)
                carry = bits == M68000Constants.ByteBits || !registerCount
                    ? ShiftValue(source, Sub(Const(9), count), left: true)
                    : ShiftLeft(ShiftValue(source, Sub(count, Const(1)), left: false), M68000Constants.CarryShift);
            else if (bits == M68000Constants.ByteBits)
                carry = ShiftValue(source, count, left: true);
            else if (!registerCount)
                carry = ShiftValue(source, Sub(Const((uint)(bits - M68000Constants.ByteBits)), count), left: false);
            else if (bits == M68000Constants.WordBits)
                carry = ShiftRight(ShiftValue(source, count, left: true), M68000Constants.CarryShift);
            else
                carry = ShiftLeft(ShiftValue(source, Sub(Const(M68000Constants.LongBits), count), left: false), M68000Constants.CarryShift);

            Dynarec.Value overflow = Const(0);
            if (left && arithmetic)
            {
                Dynarec.Value extent = Add(count, Const(1));
                Dynarec.Value topMask = Choose(
                    Binary(Dynarec.IrOp.LessUnsigned, extent, Const((uint)bits)),
                    And(ShiftValue(Const(mask), Sub(Const((uint)bits), extent), left: true), mask), Const(mask));
                Dynarec.Value signs = Binary(Dynarec.IrOp.And, source, topMask);
                Dynarec.Value all = Binary(Dynarec.IrOp.Equal, signs, topMask);
                if (bits == M68000Constants.ByteBits && !registerCount)
                    all = Binary(Dynarec.IrOp.And, all, Binary(Dynarec.IrOp.LessUnsigned, count, Const(M68000Constants.ByteBits)));
                overflow = ShiftLeft(Equal(Or(Equal(signs, 0), all), 0), 7);
            }
            ShiftResultFlags(result, bits, carry, overflow, extend: true, logicalRight: !left && !arithmetic);
            EndIf();

            if (!registerCount) return;
            BeginIf(Equal(small, 0));
            if (!left && arithmetic)
            {
                Dynarec.Value negative = NonZero(And(source, 1u << (bits - 1)));
                Dynarec.Value fill = Choose(negative, Const(mask), Const(0));
                WriteSized(destination, fill, bits);
                Store(M68000NativeConstants.Carry, ShiftLeft(negative, M68000Constants.CarryShift));
                Store(M68000NativeConstants.Extend, ShiftLeft(negative, M68000Constants.CarryShift));
                Store(M68000NativeConstants.Negative, ShiftLeft(negative, 7));
                Store(M68000NativeConstants.NotZero, Choose(negative, Const(uint.MaxValue), Const(0)));
                Store(M68000NativeConstants.Overflow, Const(0));
            }
            else
            {
                WriteSized(destination, Const(0), bits);
                Dynarec.Value tailCarry = Const(0);
                if (left && arithmetic || bits == M68000Constants.LongBits)
                {
                    Dynarec.Value last = left ? And(source, 1) : ShiftRight(source, M68000Constants.LongBits - 1);
                    tailCarry = Choose(Equal(count, (uint)bits), ShiftLeft(last, M68000Constants.CarryShift), Const(0));
                }
                ShiftResultFlags(Const(0), bits, tailCarry,
                    left && arithmetic ? ShiftLeft(NonZero(source), 7) : Const(0), extend: true);
            }
            EndIf();
        }

        private void EmitRotateActive(RegisterReference destination, Dynarec.Value source,
            Dynarec.Value count, int bits, bool registerCount, bool left)
        {
            Dynarec.Value effective = And(count, (uint)bits - 1);
            Dynarec.Value result = RotateSource(source, effective, bits, left);
            ShiftTiming(count, registerCount);
            bool omitFullTurnWrite = registerCount && left && bits != M68000Constants.LongBits;
            if (omitFullTurnWrite) BeginIf(NonZero(effective));
            WriteSized(destination, result, bits);
            if (omitFullTurnWrite) EndIf();

            Dynarec.Value carry;
            if (!registerCount)
            {
                carry = left
                    ? bits == M68000Constants.ByteBits ? ShiftValue(source, count, true)
                        : ShiftValue(source, Sub(Const((uint)(bits - M68000Constants.ByteBits)), count), false)
                    : ShiftValue(source, Sub(Const(9), count), true);
            }
            else if (left)
            {
                carry = bits == M68000Constants.LongBits
                    ? ShiftLeft(ShiftValue(source, And(Sub(Const(M68000Constants.LongBits), effective), M68000Constants.LongBits - 1), false), M68000Constants.CarryShift)
                    : bits == M68000Constants.WordBits
                        ? ShiftRight(ShiftValue(source, effective, true), M68000Constants.CarryShift)
                        : ShiftValue(source, effective, true);
                if (bits != M68000Constants.LongBits)
                    carry = Choose(Equal(effective, 0), ShiftLeft(And(source, 1), M68000Constants.CarryShift), carry);
            }
            else
            {
                Dynarec.Value bit = And(Sub(effective, Const(1)), (uint)bits - 1);
                carry = bits == M68000Constants.ByteBits
                    ? ShiftValue(source, Sub(Const(M68000Constants.ByteBits), bit), true)
                    : ShiftLeft(ShiftValue(source, bit, false), M68000Constants.CarryShift);
            }
            ShiftResultFlags(result, bits, carry, Const(0), extend: false);
        }

        private void EmitExtendRotateActive(RegisterReference destination, Dynarec.Value source,
            Dynarec.Value count, int bits, bool registerCount, bool left)
        {
            Dynarec.Value effective = ShiftRemainder(count, (uint)bits + 1);
            Dynarec.Value oldExtend = And(ShiftRight(Load(M68000NativeConstants.Extend), M68000Constants.CarryShift), 1);
            if (bits != M68000Constants.LongBits)
            {
                Dynarec.Value extended = Or(source, ShiftLeft(oldExtend, (uint)bits));
                Dynarec.Value rotated = RotateSource(extended, effective, bits + 1, left);
                Dynarec.Value result = M68000Arithmetic.Truncate(_b, rotated, bits);
                ShiftTiming(count, registerCount);
                Dynarec.Value carry = ShiftRight(rotated, (uint)(bits - M68000Constants.ByteBits));
                Store(M68000NativeConstants.Carry, carry);
                Store(M68000NativeConstants.Extend, carry);
                WriteSized(destination, result, bits);
                Store(M68000NativeConstants.Negative, ShiftRight(result, (uint)(bits - M68000Constants.ByteBits)));
                Store(M68000NativeConstants.NotZero, result);
                Store(M68000NativeConstants.Overflow, Const(0));
                return;
            }

            Dynarec.Value insertedBit = left ? Sub(effective, Const(1)) : Sub(Const(M68000Constants.LongBits), effective);
            Dynarec.Value outgoingBit = left ? Sub(Const(M68000Constants.LongBits), effective) : Sub(effective, Const(1));
            Dynarec.Value rotatedLong = RotateSource(source, effective, M68000Constants.LongBits + 1, left);
            Dynarec.Value resultLong = Or(Binary(Dynarec.IrOp.And, rotatedLong,
                Not(ShiftValue(Const(1), insertedBit, true))), ShiftValue(oldExtend, insertedBit, true));
            Dynarec.Value carryLong = ShiftLeft(NonZero(Binary(Dynarec.IrOp.And, source,
                ShiftValue(Const(1), outgoingBit, true))), M68000Constants.CarryShift);
            ShiftTiming(count, registerCount);
            BeginIf(NonZero(effective));
            Write(destination, resultLong);
            Store(M68000NativeConstants.Extend, carryLong);
            EndIf();
            Dynarec.Value actualResult = Choose(NonZero(effective), resultLong, source);
            Store(M68000NativeConstants.Carry, Load(M68000NativeConstants.Extend));
            Store(M68000NativeConstants.Negative, ShiftRight(actualResult, M68000Constants.LongBits - M68000Constants.ByteBits));
            Store(M68000NativeConstants.NotZero, actualResult);
            Store(M68000NativeConstants.Overflow, Const(0));
        }

        private bool TryEmitRegisterShift()
        {
            if (_descriptor.First is not (M68000Metadata.Form.S or M68000Metadata.Form.R)) return false;
            M68000Metadata.Operation operation = _descriptor.Operation;
            if (operation is not (M68000Metadata.Operation.Asr or M68000Metadata.Operation.Asl or M68000Metadata.Operation.Lsr or
                M68000Metadata.Operation.Lsl or M68000Metadata.Operation.Rol or M68000Metadata.Operation.Ror or M68000Metadata.Operation.Roxl or M68000Metadata.Operation.Roxr)) return false;
            int bits = _descriptor.HandlerWidth;
            bool registerCount = _descriptor.First == M68000Metadata.Form.R;
            RegisterReference destination = DataY;
            Dynarec.Value count = registerCount ? And(Read(DataX), 63)
                : Add(And(Sub(ShiftRight(Ir, 9), Const(1)), 7), Const(1));
            Dynarec.Value source = Read(destination, bits);
            bool throughExtend = operation is M68000Metadata.Operation.Roxl or M68000Metadata.Operation.Roxr;
            bool left = operation is M68000Metadata.Operation.Asl or M68000Metadata.Operation.Lsl or M68000Metadata.Operation.Rol or M68000Metadata.Operation.Roxl;

            if (registerCount)
            {
                BeginIf(Equal(count, 0));
                EmitZeroShift(destination, source, bits, throughExtend);
                EndIf();
                BeginIf(NonZero(count));
            }
            if (throughExtend) EmitExtendRotateActive(destination, source, count, bits, registerCount, left);
            else if (operation is M68000Metadata.Operation.Rol or M68000Metadata.Operation.Ror)
                EmitRotateActive(destination, source, count, bits, registerCount, left);
            else EmitPlainShiftActive(destination, source, count, bits, registerCount, left,
                operation is M68000Metadata.Operation.Asr or M68000Metadata.Operation.Asl);
            if (registerCount) EndIf();
            return true;
        }
    }
}
