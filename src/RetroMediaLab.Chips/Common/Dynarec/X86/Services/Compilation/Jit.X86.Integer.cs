namespace RetroMediaLab.Chips.Common.Dynarec;

internal static partial class Jit
{
    internal sealed partial class X86BlockCompiler
    {
        private void EmitBinaryWord(X86.Arithmetic operation, Location right, bool high, X86.Register destination)
        {
            if (right.Kind == LocationKind.Constant)
                _emitter.BinaryImmediate(operation,
                    unchecked((int)(high ? right.Low >> (sizeof(uint) * 8) : right.Low)), destination);
            else if (right.Kind == LocationKind.Home)
                _emitter.BinaryLoad(operation, Homes,
                    checked(right.HomeOffset + (high ? sizeof(uint) : 0)), destination);
            else
                _emitter.Binary(operation,
                    ReadWord(right, high, X86.Register.Ecx), destination);
        }

        private void EmitIntegerBinary(IrOp operation, Location left, Location right, Location result)
        {
            if (operation == IrOp.Multiply)
            {
                EmitMultiply(left, right, result);
                return;
            }
            X86.Arithmetic arithmetic = operation switch
            {
                IrOp.Add => X86.Arithmetic.Add,
                IrOp.Subtract => X86.Arithmetic.Subtract,
                IrOp.And => X86.Arithmetic.And,
                IrOp.Or => X86.Arithmetic.Or,
                IrOp.Xor => X86.Arithmetic.Xor,
                _ => throw new ArgumentException(IrErrors.Operation)
            };
            if (left.Type == IrType.I64)
            {
                ReadPair(left);
                EmitBinaryWord(arithmetic, right, high: false, X86.Register.Eax);
                X86.Arithmetic upper = operation switch
                {
                    IrOp.Add => X86.Arithmetic.AddCarry,
                    IrOp.Subtract => X86.Arithmetic.SubtractBorrow,
                    _ => arithmetic
                };
                EmitBinaryWord(upper, right, high: true, X86.Register.Edx);
                WritePair(result);
            }
            else
            {
                X86.Register value = ReadWord(left, high: false, X86.Register.Eax);
                if (value != X86.Register.Eax) _emitter.Move(value, X86.Register.Eax);
                EmitBinaryWord(arithmetic, right, high: false, X86.Register.Eax);
                WriteWord(result, X86.Register.Eax);
            }
        }

        private void EmitMultiply(Location left, Location right, Location result)
        {
            if (left.Type == IrType.I32)
            {
                X86.Register a = ReadWord(left, high: false, X86.Register.Eax);
                if (a != X86.Register.Eax) _emitter.Move(a, X86.Register.Eax);
                X86.Register b = ReadWord(right, high: false, X86.Register.Ecx);
                _emitter.MultiplySigned(b, X86.Register.Eax);
                WriteWord(result, X86.Register.Eax);
                return;
            }
            ReadPair(right);
            _emitter.Store(X86.Register.Eax, Context, FrameOffsets.Result);
            _emitter.Store(X86.Register.Edx, Context, FrameOffsets.Result + sizeof(uint));
            ReadPair(left);
            _emitter.MultiplySignedMemory(Context, FrameOffsets.Result, X86.Register.Edx);
            _emitter.Move(X86.Register.Eax, X86.Register.Ecx);
            _emitter.MultiplySignedMemory(Context, FrameOffsets.Result + sizeof(uint), X86.Register.Ecx);
            _emitter.Binary(X86.Arithmetic.Add, X86.Register.Ecx, X86.Register.Edx);
            _emitter.Store(X86.Register.Edx, Context, FrameOffsets.Result + sizeof(ulong));
            _emitter.MultiplyUnsignedMemory(Context, FrameOffsets.Result);
            _emitter.BinaryLoad(X86.Arithmetic.Add, Context,
                FrameOffsets.Result + sizeof(ulong), X86.Register.Edx);
            WritePair(result);
        }

        private void EmitIntegerUnary(IrOp operation, Location source, Location result)
        {
            if (source.Type == IrType.I64)
            {
                ReadPair(source);
                if (operation == IrOp.Not)
                {
                    _emitter.Complement(X86.Register.Eax);
                    _emitter.Complement(X86.Register.Edx);
                }
                else
                {
                    _emitter.Negate(X86.Register.Eax);
                    _emitter.BinaryImmediate(X86.Arithmetic.AddCarry, 0, X86.Register.Edx);
                    _emitter.Negate(X86.Register.Edx);
                }
                WritePair(result);
                return;
            }
            X86.Register value = ReadWord(source, high: false, X86.Register.Eax);
            if (value != X86.Register.Eax) _emitter.Move(value, X86.Register.Eax);
            if (operation == IrOp.Not) _emitter.Complement(X86.Register.Eax);
            else _emitter.Negate(X86.Register.Eax);
            WriteWord(result, X86.Register.Eax);
        }

        private void EmitBoolean(X86.Condition condition)
        {
            _emitter.SetCondition(condition, X86.Register.Eax);
            _emitter.ZeroExtendByte(X86.Register.Eax, X86.Register.Eax);
        }

        private void EmitIntegerComparison(IrOp operation, Location left, Location right, Location result)
        {
            if (left.Type == IrType.I32)
            {
                X86.Register a = ReadWord(left, high: false, X86.Register.Eax);
                if (a != X86.Register.Eax) _emitter.Move(a, X86.Register.Eax);
                EmitBinaryWord(X86.Arithmetic.Compare, right, high: false, X86.Register.Eax);
                EmitBoolean(operation switch
                {
                    IrOp.Equal => X86.Condition.Zero,
                    IrOp.LessSigned => X86.Condition.Less,
                    IrOp.LessUnsigned => X86.Condition.Carry,
                    _ => throw new ArgumentException(IrErrors.Operation)
                });
                WriteWord(result, X86.Register.Eax);
                return;
            }
            ReadPair(left);
            EmitBinaryWord(X86.Arithmetic.Compare, right, high: true, X86.Register.Edx);
            var yes = _emitter.CreateLabel();
            var no = _emitter.CreateLabel();
            var done = _emitter.CreateLabel();
            if (operation == IrOp.Equal)
                _emitter.Jump(no, X86.Condition.NotZero);
            else
            {
                _emitter.Jump(yes, operation == IrOp.LessSigned ? X86.Condition.Less : X86.Condition.Carry);
                _emitter.Jump(no, operation == IrOp.LessSigned ? X86.Condition.Greater : X86.Condition.Above);
            }
            EmitBinaryWord(X86.Arithmetic.Compare, right, high: false, X86.Register.Eax);
            _emitter.Jump(yes, operation == IrOp.Equal ? X86.Condition.Zero : X86.Condition.Carry);
            _emitter.Mark(no);
            _emitter.MoveImmediate(0, X86.Register.Eax);
            _emitter.Jump(done);
            _emitter.Mark(yes);
            _emitter.MoveImmediate(1, X86.Register.Eax);
            _emitter.Mark(done);
            WriteWord(result, X86.Register.Eax);
        }
    }
}

internal static partial class Jit
{
    internal sealed partial class X86BlockCompiler
    {
        private void EmitIntegerDivision(IrOp operation, Location left, Location right, Location result)
        {
            bool signed = operation == IrOp.DivideSigned32;
            X86.Register a = ReadWord(left, high: false, X86.Register.Eax);
            X86.Register b = ReadWord(right, high: false, X86.Register.Ecx);
            if (a != X86.Register.Eax) _emitter.Move(a, X86.Register.Eax);
            if (b != X86.Register.Ecx) _emitter.Move(b, X86.Register.Ecx);
            X86.Emitter.Label zero = _emitter.CreateLabel();
            X86.Emitter.Label regular = _emitter.CreateLabel();
            X86.Emitter.Label done = _emitter.CreateLabel();
            _emitter.Test(X86.Register.Ecx, X86.Register.Ecx);
            _emitter.Jump(zero, X86.Condition.Zero);
            if (signed)
            {
                _emitter.BinaryImmediate(X86.Arithmetic.Compare, IntegerDivisionConstants.MinusOne32, X86.Register.Ecx);
                _emitter.Jump(regular, X86.Condition.NotZero);
                _emitter.BinaryImmediate(X86.Arithmetic.Compare,
                    unchecked((int)IntegerDivisionConstants.SignedMinimum32), X86.Register.Eax);
                _emitter.Jump(done, X86.Condition.Zero);
            }
            _emitter.Mark(regular);
            if (signed) _emitter.SignExtendIntegerDividend32();
            else _emitter.Binary(X86.Arithmetic.Xor, X86.Register.Edx, X86.Register.Edx);
            _emitter.DivideInteger32(X86.Register.Ecx, signed);
            _emitter.Jump(done);
            _emitter.Mark(zero);
            _emitter.MoveImmediate(0, X86.Register.Eax);
            _emitter.Mark(done);
            WriteWord(result, X86.Register.Eax);
        }
    }
}

internal static partial class Jit
{
    internal sealed partial class X86BlockCompiler
    {
        private void EmitDivideWideWordUnsignedLow(Location left, Location right, Location result)
        {
            ReadPair(left);
            X86.Register divisor = ReadWord(right, high: false, X86.Register.Ecx);
            if (divisor != X86.Register.Ecx) _emitter.Move(divisor, X86.Register.Ecx);
            X86.Emitter.Label zero = _emitter.CreateLabel();
            X86.Emitter.Label done = _emitter.CreateLabel();
            _emitter.Test(X86.Register.Ecx, X86.Register.Ecx);
            _emitter.Jump(zero, X86.Condition.Zero);
            // Result est une zone de marshalling réservée du frame, pas un home SSA.
            _emitter.Store(X86.Register.Eax, Context, FrameOffsets.Result);
            _emitter.Move(X86.Register.Edx, X86.Register.Eax);
            _emitter.Binary(X86.Arithmetic.Xor, X86.Register.Edx, X86.Register.Edx);
            _emitter.DivideInteger32(X86.Register.Ecx, signed: false);
            // EDX contient maintenant le reste de la division du mot haut.
            _emitter.Load(Context, FrameOffsets.Result, X86.Register.Eax);
            _emitter.DivideInteger32(X86.Register.Ecx, signed: false);
            _emitter.Jump(done);
            _emitter.Mark(zero);
            _emitter.MoveImmediate(0, X86.Register.Eax);
            _emitter.Mark(done);
            WriteWord(result, X86.Register.Eax);
        }
    }
}

internal static partial class Jit
{
    internal sealed partial class X86BlockCompiler
    {
        private void EmitCountLeadingZeros32(Location source, Location result)
        {
            var value = ReadWord(source, high: false, X86.Register.Eax);
            _emitter.CountLeadingZeros32(value, X86.Register.Eax);
            WriteWord(result, X86.Register.Eax);
        }
    }
}
