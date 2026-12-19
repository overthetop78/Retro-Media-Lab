namespace RetroMediaLab.Chips.Common.Dynarec;
internal static partial class Jit
{
    internal sealed partial class X86BlockCompiler
    {
        private static X86.Shift ShiftOperation(IrOp operation) => operation switch
        {
            IrOp.ShiftLeft => X86.Shift.Left,
            IrOp.ShiftRight => X86.Shift.Right,
            IrOp.ShiftArithmetic => X86.Shift.ArithmeticRight,
            IrOp.RotateRight => X86.Shift.RotateRight,
            _ => throw new ArgumentException(IrErrors.Operation)
        };

        private void EmitIntegerShift(IrOp operation, Location source, Location count, Location result)
        {
            if (source.Type == IrType.I32)
            {
                X86.Register input = ReadWord(source, high: false, X86.Register.Eax);
                if (input != X86.Register.Eax) _emitter.Move(input, X86.Register.Eax);
                if (count.Kind == LocationKind.Constant)
                {
                    byte immediate = unchecked((byte)(count.Low & (sizeof(uint) * 8 - 1)));
                    if (immediate != 0)
                        _emitter.ShiftImmediate(ShiftOperation(operation), X86.Register.Eax, immediate);
                }
                else
                {
                    X86.Register shift = ReadWord(count, high: false, X86.Register.Ecx);
                    if (shift != X86.Register.Ecx) _emitter.Move(shift, X86.Register.Ecx);
                    _emitter.ShiftCl(ShiftOperation(operation), X86.Register.Eax);
                }
                WriteWord(result, X86.Register.Eax);
                return;
            }
            ReadPair(source);
            if (count.Kind == LocationKind.Constant)
                EmitPairShiftConstant(operation, unchecked((byte)(count.Low & (sizeof(ulong) * 8 - 1))));
            else
            {
                X86.Register shift = ReadWord(count, high: false, X86.Register.Ecx);
                if (shift != X86.Register.Ecx) _emitter.Move(shift, X86.Register.Ecx);
                _emitter.BinaryImmediate(X86.Arithmetic.And, sizeof(ulong) * 8 - 1, X86.Register.Ecx);
                var small = _emitter.CreateLabel();
                var done = _emitter.CreateLabel();
                _emitter.BinaryImmediate(X86.Arithmetic.Compare, sizeof(uint) * 8, X86.Register.Ecx);
                _emitter.Jump(small, X86.Condition.Carry);
                switch (operation)
                {
                    case IrOp.ShiftLeft:
                        _emitter.Move(X86.Register.Eax, X86.Register.Edx);
                        _emitter.MoveImmediate(0, X86.Register.Eax);
                        _emitter.ShiftCl(X86.Shift.Left, X86.Register.Edx);
                        _emitter.Jump(done);
                        break;
                    case IrOp.ShiftRight:
                        _emitter.Move(X86.Register.Edx, X86.Register.Eax);
                        _emitter.MoveImmediate(0, X86.Register.Edx);
                        _emitter.ShiftCl(X86.Shift.Right, X86.Register.Eax);
                        _emitter.Jump(done);
                        break;
                    case IrOp.ShiftArithmetic:
                        _emitter.Move(X86.Register.Edx, X86.Register.Eax);
                        _emitter.ShiftRight(X86.Register.Edx, sizeof(uint) * 8 - 1, arithmetic: true);
                        _emitter.ShiftCl(X86.Shift.ArithmeticRight, X86.Register.Eax);
                        _emitter.Jump(done);
                        break;
                    case IrOp.RotateRight:
                        _emitter.Exchange(X86.Register.Eax, X86.Register.Edx);
                        break;
                    default: throw new ArgumentException(IrErrors.Operation);
                }
                _emitter.Mark(small);
                EmitPairShiftCl(operation);
                _emitter.Mark(done);
            }
            WritePair(result);
        }

        private void EmitPairShiftCl(IrOp operation)
        {
            switch (operation)
            {
                case IrOp.ShiftLeft:
                    _emitter.DoubleShiftCl(X86.Register.Eax, X86.Register.Edx, right: false);
                    _emitter.ShiftCl(X86.Shift.Left, X86.Register.Eax);
                    break;
                case IrOp.ShiftRight:
                case IrOp.ShiftArithmetic:
                    _emitter.DoubleShiftCl(X86.Register.Edx, X86.Register.Eax, right: true);
                    _emitter.ShiftCl(operation == IrOp.ShiftArithmetic
                        ? X86.Shift.ArithmeticRight : X86.Shift.Right, X86.Register.Edx);
                    break;
                case IrOp.RotateRight:
                    _emitter.Store(X86.Register.Eax, Context, FrameOffsets.Result);
                    _emitter.Store(X86.Register.Edx, Context, FrameOffsets.Result + sizeof(uint));
                    _emitter.DoubleShiftCl(X86.Register.Edx, X86.Register.Eax, right: true);
                    _emitter.Load(Context, FrameOffsets.Result, X86.Register.Edx);
                    _emitter.DoubleShiftClMemory(X86.Register.Edx, Context,
                        FrameOffsets.Result + sizeof(uint), right: true);
                    _emitter.Load(Context, FrameOffsets.Result + sizeof(uint), X86.Register.Edx);
                    break;
                default: throw new ArgumentException(IrErrors.Operation);
            }
        }

        private void EmitPairShiftConstant(IrOp operation, byte count)
        {
            if (count == 0)
                return;
            if (count >= sizeof(uint) * 8)
            {
                byte lowCount = checked((byte)(count - sizeof(uint) * 8));
                switch (operation)
                {
                    case IrOp.ShiftLeft:
                        _emitter.Move(X86.Register.Eax, X86.Register.Edx);
                        _emitter.MoveImmediate(0, X86.Register.Eax);
                        if (lowCount != 0) _emitter.ShiftImmediate(X86.Shift.Left, X86.Register.Edx, lowCount);
                        return;
                    case IrOp.ShiftRight:
                        _emitter.Move(X86.Register.Edx, X86.Register.Eax);
                        _emitter.MoveImmediate(0, X86.Register.Edx);
                        if (lowCount != 0) _emitter.ShiftImmediate(X86.Shift.Right, X86.Register.Eax, lowCount);
                        return;
                    case IrOp.ShiftArithmetic:
                        _emitter.Move(X86.Register.Edx, X86.Register.Eax);
                        _emitter.ShiftRight(X86.Register.Edx, sizeof(uint) * 8 - 1, arithmetic: true);
                        if (lowCount != 0) _emitter.ShiftImmediate(X86.Shift.ArithmeticRight, X86.Register.Eax, lowCount);
                        return;
                    case IrOp.RotateRight:
                        _emitter.Exchange(X86.Register.Eax, X86.Register.Edx);
                        count = lowCount;
                        break;
                    default: throw new ArgumentException(IrErrors.Operation);
                }
                if (count == 0)
                    return;
            }
            switch (operation)
            {
                case IrOp.ShiftLeft:
                    _emitter.DoubleShiftImmediate(X86.Register.Eax, X86.Register.Edx, count, right: false);
                    _emitter.ShiftImmediate(X86.Shift.Left, X86.Register.Eax, count);
                    break;
                case IrOp.ShiftRight:
                case IrOp.ShiftArithmetic:
                    _emitter.DoubleShiftImmediate(X86.Register.Edx, X86.Register.Eax, count, right: true);
                    _emitter.ShiftImmediate(operation == IrOp.ShiftArithmetic
                        ? X86.Shift.ArithmeticRight : X86.Shift.Right, X86.Register.Edx, count);
                    break;
                case IrOp.RotateRight:
                    _emitter.Move(X86.Register.Eax, X86.Register.Ecx);
                    _emitter.DoubleShiftImmediate(X86.Register.Edx, X86.Register.Eax, count, right: true);
                    _emitter.DoubleShiftImmediate(X86.Register.Ecx, X86.Register.Edx, count, right: true);
                    break;
                default: throw new ArgumentException(IrErrors.Operation);
            }
        }
    }
}
