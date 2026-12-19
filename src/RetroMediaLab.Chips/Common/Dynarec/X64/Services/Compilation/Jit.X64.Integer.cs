namespace RetroMediaLab.Chips.Common.Dynarec;

internal static partial class Jit
{
    internal sealed partial class X64BlockCompiler
    {
        private void EmitIntegerBinary(IrOp operation, Location left, Location right, Location result)
        {
            if (left.Kind == LocationKind.Constant && right.Kind != LocationKind.Constant &&
                operation is IrOp.Add or IrOp.Multiply or IrOp.And or IrOp.Or or IrOp.Xor)
                (left, right) = (right, left);

            X64.Width width = Width(left.Type);
            X64.Register a = ReadGeneral(left, X64.Register.Rax);
            bool immediate = right.Kind == LocationKind.Constant &&
                (width == X64.Width.Dword || unchecked((long)right.Low) is >= int.MinValue and <= int.MaxValue);
            X64.Register b = immediate ? X64.Register.Rcx : ReadGeneral(right, X64.Register.Rcx);
            X64.Register destination = result.Kind == LocationKind.Register
                ? (X64.Register)result.Register : X64.Register.Rax;
            if (!immediate && destination == b && a != b)
                destination = X64.Register.Rax;
            if (destination != a)
                _emitter.Move(a, destination, width);

            if (operation == IrOp.Multiply)
            {
                if (immediate)
                    _emitter.MultiplyImmediate(unchecked((int)right.Low), destination, destination, width);
                else
                    _emitter.MultiplySigned(b, destination, width);
            }
            else
            {
                X64.Arithmetic arithmetic = operation switch
                {
                    IrOp.Add => X64.Arithmetic.Add,
                    IrOp.Subtract => X64.Arithmetic.Subtract,
                    IrOp.And => X64.Arithmetic.And,
                    IrOp.Or => X64.Arithmetic.Or,
                    IrOp.Xor => X64.Arithmetic.Xor,
                    _ => throw new ArgumentException(IrErrors.Operation)
                };
                if (immediate)
                    _emitter.BinaryImmediate(arithmetic, unchecked((int)right.Low), destination, width);
                else
                    _emitter.Binary(arithmetic, b, destination, width);
            }
            WriteGeneral(result, destination);
        }

        private void EmitIntegerUnary(IrOp operation, Location source, Location result)
        {
            X64.Register value = ReadGeneral(source, X64.Register.Rax);
            X64.Register destination = result.Kind == LocationKind.Register
                ? (X64.Register)result.Register : X64.Register.Rax;
            if (value != destination)
                _emitter.Move(value, destination, Width(source.Type));
            _emitter.Unary(operation == IrOp.Not ? X64.Unary.Complement : X64.Unary.Negate,
                destination, Width(source.Type));
            WriteGeneral(result, destination);
        }

        private void EmitIntegerComparison(IrOp operation, Location left, Location right, Location result)
        {
            X64.Register a = ReadGeneral(left, X64.Register.Rax);
            X64.Register b = ReadGeneral(right, X64.Register.Rcx);
            _emitter.Binary(X64.Arithmetic.Compare, b, a, Width(left.Type));
            X64.Condition condition = operation switch
            {
                IrOp.Equal => X64.Condition.Zero,
                IrOp.LessSigned => X64.Condition.Less,
                IrOp.LessUnsigned => X64.Condition.Carry,
                _ => throw new ArgumentException(IrErrors.Operation)
            };
            _emitter.SetCondition(condition, X64.Register.Rax);
            _emitter.MoveExtend(X64.Register.Rax, X64.Register.Rax,
                X64.Width.Byte, X64.Width.Dword, signed: false);
            WriteGeneral(result, X64.Register.Rax);
        }

        private void EmitIntegerShift(IrOp operation, Location source, Location count, Location result)
        {
            X64.Register value = ReadGeneral(source, X64.Register.Rax);
            X64.Register destination = result.Kind == LocationKind.Register
                ? (X64.Register)result.Register : X64.Register.Rax;
            X64.Shift shift = operation switch
            {
                IrOp.ShiftLeft => X64.Shift.Left,
                IrOp.ShiftRight => X64.Shift.Right,
                IrOp.ShiftArithmetic => X64.Shift.ArithmeticRight,
                IrOp.RotateRight => X64.Shift.RotateRight,
                _ => throw new ArgumentException(IrErrors.Operation)
            };
            if (count.Kind != LocationKind.Constant)
            {
                X64.Register countRegister = ReadGeneral(count, X64.Register.Rcx);
                if (countRegister != X64.Register.Rcx)
                    _emitter.Move(countRegister, X64.Register.Rcx, X64.Width.Dword);
            }
            if (value != destination)
                _emitter.Move(value, destination, Width(source.Type));
            if (count.Kind == LocationKind.Constant)
                _emitter.Shift(shift, unchecked((byte)count.Low), destination, Width(source.Type));
            else
                _emitter.ShiftByCl(shift, destination, Width(source.Type));
            WriteGeneral(result, destination);
        }

        private void EmitIntegerConversion(IrOp operation, Location source, Location result)
        {
            X64.Register value = ReadGeneral(source, X64.Register.Rax);
            if (operation == IrOp.SignExtend)
                _emitter.MoveExtend(value, X64.Register.Rax, X64.Width.Dword, X64.Width.Qword, signed: true);
            else
                _emitter.Move(value, X64.Register.Rax, X64.Width.Dword);
            WriteGeneral(result, X64.Register.Rax);
        }

        private void EmitSelect(Location condition, Location taken, Location notTaken, Location result)
        {
            X64.Register flag = ReadGeneral(condition, X64.Register.Rax);
            _emitter.Test(flag, flag, X64.Width.Dword);
            int falseJump = _emitter.ReserveJump(X64.Condition.Zero);
            EmitCopy(taken, result);
            int endJump = _emitter.ReserveJump();
            _emitter.PatchJump(falseJump, _emitter.Position);
            EmitCopy(notTaken, result);
            _emitter.PatchJump(endJump, _emitter.Position);
        }
    }
}

internal static partial class Jit
{
    internal sealed partial class X64BlockCompiler
    {
        private void EmitIntegerDivision(IrOp operation, Location left, Location right, Location result)
        {
            bool signed = operation == IrOp.DivideSigned32;
            X64.Register a = ReadGeneral(left, X64.Register.Rax);
            X64.Register b = ReadGeneral(right, X64.Register.Rcx);
            if (a != X64.Register.Rax) _emitter.Move(a, X64.Register.Rax, X64.Width.Dword);
            if (b != X64.Register.Rcx) _emitter.Move(b, X64.Register.Rcx, X64.Width.Dword);
            _emitter.Test(X64.Register.Rcx, X64.Register.Rcx, X64.Width.Dword);
            int zeroJump = _emitter.ReserveJump(X64.Condition.Zero);
            int overflowJump = -1;
            if (signed)
            {
                _emitter.BinaryImmediate(X64.Arithmetic.Compare, IntegerDivisionConstants.MinusOne32,
                    X64.Register.Rcx, X64.Width.Dword);
                int regularJump = _emitter.ReserveJump(X64.Condition.NotZero);
                _emitter.BinaryImmediate(X64.Arithmetic.Compare,
                    unchecked((int)IntegerDivisionConstants.SignedMinimum32), X64.Register.Rax, X64.Width.Dword);
                overflowJump = _emitter.ReserveJump(X64.Condition.Zero);
                _emitter.PatchJump(regularJump, _emitter.Position);
                _emitter.SignExtendDividend(X64.Width.Dword);
            }
            else
                _emitter.Binary(X64.Arithmetic.Xor, X64.Register.Rdx, X64.Register.Rdx, X64.Width.Dword);
            _emitter.Unary(signed ? X64.Unary.DivideSigned : X64.Unary.Divide,
                X64.Register.Rcx, X64.Width.Dword);
            int doneJump = _emitter.ReserveJump();
            _emitter.PatchJump(zeroJump, _emitter.Position);
            _emitter.MoveImmediate(0, X64.Register.Rax, X64.Width.Dword);
            _emitter.PatchJump(doneJump, _emitter.Position);
            if (overflowJump >= 0) _emitter.PatchJump(overflowJump, _emitter.Position);
            WriteGeneral(result, X64.Register.Rax);
        }
    }
}

internal static partial class Jit
{
    internal sealed partial class X64BlockCompiler
    {
        private void EmitDivideWideWordUnsignedLow(Location left, Location right, Location result)
        {
            X64.Register a = ReadGeneral(left, X64.Register.Rax);
            X64.Register b = ReadGeneral(right, X64.Register.Rcx);
            if (a != X64.Register.Rax) _emitter.Move(a, X64.Register.Rax, X64.Width.Qword);
            _emitter.Move(b, X64.Register.Rcx, X64.Width.Dword);
            _emitter.Test(X64.Register.Rcx, X64.Register.Rcx, X64.Width.Dword);
            int zero = _emitter.ReserveJump(X64.Condition.Zero);
            _emitter.Binary(X64.Arithmetic.Xor, X64.Register.Rdx, X64.Register.Rdx, X64.Width.Dword);
            _emitter.Unary(X64.Unary.Divide, X64.Register.Rcx, X64.Width.Qword);
            int done = _emitter.ReserveJump();
            _emitter.PatchJump(zero, _emitter.Position);
            _emitter.MoveImmediate(0, X64.Register.Rax, X64.Width.Dword);
            _emitter.PatchJump(done, _emitter.Position);
            WriteGeneral(result, X64.Register.Rax);
        }
    }
}

internal static partial class Jit
{
    internal sealed partial class X64BlockCompiler
    {
        private void EmitCountLeadingZeros32(Location source, Location result)
        {
            var value = ReadGeneral(source, X64.Register.Rax);
            _emitter.CountLeadingZeros32(value, X64.Register.Rax);
            WriteGeneral(result, X64.Register.Rax);
        }
    }
}
