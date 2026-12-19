namespace RetroMediaLab.Chips.Common.Dynarec;

internal static partial class Jit
{
    internal sealed partial class Arm64BlockCompiler
    {
        private void EmitIntegerBinary(IrOp operation, Location left, Location right, Location result)
        {
            Arm64.Register a = ReadGeneral(left, Arm64.Register.X0);
            Arm64.Register b = ReadGeneral(right, Arm64.Register.X1);
            Arm64.Register destination = result.Kind == LocationKind.Register
                ? (Arm64.Register)result.Register : Arm64.Register.X2;
            bool wide = Wide(left.Type);
            switch (operation)
            {
                case IrOp.Add: _emitter.Add(a, b, destination, wide); break;
                case IrOp.Subtract: _emitter.Subtract(a, b, destination, wide); break;
                case IrOp.Multiply: _emitter.Multiply(a, b, destination, wide); break;
                case IrOp.And: _emitter.And(a, b, destination, wide); break;
                case IrOp.Or: _emitter.Or(a, b, destination, wide); break;
                case IrOp.Xor: _emitter.Xor(a, b, destination, wide); break;
                default: throw new ArgumentException(IrErrors.Operation);
            }
            WriteGeneral(result, destination);
        }

        private void EmitIntegerUnary(IrOp operation, Location source, Location result)
        {
            Arm64.Register value = ReadGeneral(source, Arm64.Register.X0);
            Arm64.Register destination = result.Kind == LocationKind.Register
                ? (Arm64.Register)result.Register : Arm64.Register.X1;
            if (operation == IrOp.Not)
                _emitter.Complement(value, destination, Wide(source.Type));
            else if (operation == IrOp.Negate)
                _emitter.Subtract(Arm64.Register.Zero, value, destination, Wide(source.Type));
            else
                throw new ArgumentException(IrErrors.Operation);
            WriteGeneral(result, destination);
        }

        private void EmitIntegerShift(IrOp operation, Location source, Location count, Location result)
        {
            Arm64.Register value = ReadGeneral(source, Arm64.Register.X0);
            Arm64.Register shift = ReadGeneral(count, Arm64.Register.X1);
            Arm64.Register destination = result.Kind == LocationKind.Register
                ? (Arm64.Register)result.Register : Arm64.Register.X2;
            bool wide = Wide(source.Type);
            switch (operation)
            {
                case IrOp.ShiftLeft: _emitter.ShiftLeftVariable(value, shift, destination, wide); break;
                case IrOp.ShiftRight: _emitter.ShiftRightVariable(value, shift, destination, wide); break;
                case IrOp.ShiftArithmetic: _emitter.ShiftArithmeticVariable(value, shift, destination, wide); break;
                case IrOp.RotateRight: _emitter.RotateRightVariable(value, shift, destination, wide); break;
                default: throw new ArgumentException(IrErrors.Operation);
            }
            WriteGeneral(result, destination);
        }

        private void EmitIntegerComparison(IrOp operation, Location left, Location right, Location result)
        {
            Arm64.Register a = ReadGeneral(left, Arm64.Register.X0);
            Arm64.Register b = ReadGeneral(right, Arm64.Register.X1);
            _emitter.Compare(a, b, Wide(left.Type));
            Arm64.Condition condition = operation switch
            {
                IrOp.Equal => Arm64.Condition.Equal,
                IrOp.LessSigned => Arm64.Condition.Less,
                IrOp.LessUnsigned => Arm64.Condition.NoCarry,
                _ => throw new ArgumentException(IrErrors.Operation)
            };
            Arm64.Register destination = result.Kind == LocationKind.Register
                ? (Arm64.Register)result.Register : Arm64.Register.X0;
            _emitter.SetCondition(condition, destination);
            WriteGeneral(result, destination);
        }

        private void EmitSelect(Location condition, Location whenTrue, Location whenFalse, Location result)
        {
            if (!whenTrue.IsVector)
            {
                Arm64.Register guard = ReadGeneral(condition, Arm64.Register.X2);
                Arm64.Register a = ReadGeneral(whenTrue, Arm64.Register.X0);
                Arm64.Register b = ReadGeneral(whenFalse, Arm64.Register.X1);
                _emitter.Compare(guard, Arm64.Register.Zero, wide: false);
                Arm64.Register destination = result.Kind == LocationKind.Register
                    ? (Arm64.Register)result.Register : Arm64.Register.X0;
                _emitter.Select(a, b, destination, Arm64.Condition.NotEqual, Wide(whenTrue.Type));
                WriteGeneral(result, destination);
                return;
            }
            Arm64.Register test = ReadGeneral(condition, Arm64.Register.X0);
            _emitter.Compare(test, Arm64.Register.Zero, wide: false);
            var otherwise = _emitter.CreateLabel();
            var done = _emitter.CreateLabel();
            _emitter.Jump(otherwise, Arm64.Condition.Equal);
            WriteVector(result, ReadVector(whenTrue, VectorScratch));
            _emitter.Jump(done);
            _emitter.Mark(otherwise);
            WriteVector(result, ReadVector(whenFalse, VectorScratch));
            _emitter.Mark(done);
        }

        private void EmitConversion(IrOp operation, Location source, Location result)
        {
            if (operation == IrOp.Bitcast && source.IsVector == result.IsVector)
            {
                EmitCopy(source, result);
                return;
            }
            if (operation == IrOp.Bitcast && source.IsVector)
            {
                int value = ReadVector(source, VectorScratch);
                _emitter.MoveScalarToGeneral(value, Arm64.Register.X0, Wide(result.Type));
                WriteGeneral(result, Arm64.Register.X0);
                return;
            }
            Arm64.Register input = ReadGeneral(source, Arm64.Register.X0);
            if (operation == IrOp.Bitcast)
            {
                _emitter.MoveGeneralToScalar(input, VectorScratch, result.Type == IrType.F64);
                WriteVector(result, VectorScratch);
                return;
            }
            Arm64.Register destination = result.Kind == LocationKind.Register
                ? (Arm64.Register)result.Register : Arm64.Register.X1;
            if (operation == IrOp.SignExtend)
            {
                _emitter.ShiftLeft(input, sizeof(uint) * 8, destination, wide: true);
                _emitter.ShiftRight(destination, sizeof(uint) * 8, destination, wide: true, arithmetic: true);
            }
            else if (operation is IrOp.ZeroExtend or IrOp.Truncate)
                _emitter.Move(input, destination, wide: false);
            else
                throw new ArgumentException(IrErrors.Operation);
            WriteGeneral(result, destination);
        }
    }
}

internal static partial class Jit
{
    internal sealed partial class Arm64BlockCompiler
    {
        private void EmitIntegerDivision(IrOp operation, Location left, Location right, Location result)
        {
            Arm64.Register a = ReadGeneral(left, Arm64.Register.X0);
            Arm64.Register b = ReadGeneral(right, Arm64.Register.X1);
            Arm64.Register destination = result.Kind == LocationKind.Register
                ? (Arm64.Register)result.Register : Arm64.Register.X2;
            _emitter.DivideInteger(a, b, destination, operation == IrOp.DivideSigned32, wide: false);
            WriteGeneral(result, destination);
        }
    }
}

internal static partial class Jit
{
    internal sealed partial class Arm64BlockCompiler
    {
        private void EmitDivideWideWordUnsignedLow(Location left, Location right, Location result)
        {
            Arm64.Register a = ReadGeneral(left, Arm64.Register.X0);
            Arm64.Register b = ReadGeneral(right, Arm64.Register.X1);
            if (a != Arm64.Register.X0) _emitter.Move(a, Arm64.Register.X0, wide: true);
            _emitter.Move(b, Arm64.Register.X1, wide: false);
            _emitter.DivideInteger(Arm64.Register.X0, Arm64.Register.X1, Arm64.Register.X0, signed: false, wide: true);
            WriteGeneral(result, Arm64.Register.X0);
        }
    }
}

internal static partial class Jit
{
    internal sealed partial class Arm64BlockCompiler
    {
        private void EmitCountLeadingZeros32(Location source, Location result)
        {
            var value = ReadGeneral(source, Arm64.Register.X0);
            _emitter.CountLeadingZeros32(value, Arm64.Register.X0);
            WriteGeneral(result, Arm64.Register.X0);
        }
    }
}
