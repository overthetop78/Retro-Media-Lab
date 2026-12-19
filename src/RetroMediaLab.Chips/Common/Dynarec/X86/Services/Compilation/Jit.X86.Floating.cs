namespace RetroMediaLab.Chips.Common.Dynarec;

internal static partial class Jit
{
    internal sealed partial class X86BlockCompiler
    {
        private void EmitCopy(Location source, Location result)
        {
            if (result.Kind == LocationKind.Discard)
                return;
            if (source.IsVector)
                WriteVector(result, ReadVector(source, VectorScratch));
            else if (source.Type == IrType.I64)
            {
                ReadPair(source);
                WritePair(result);
            }
            else
                WriteWord(result, ReadWord(source, high: false, X86.Register.Eax));
        }

        private void EmitVectorBinary(IrOp operation, Location left, Location right, Location result)
        {
            int a = ReadVector(left, VectorScratch);
            int b = ReadVector(right, SecondVectorScratch);
            int destination = result.Kind == LocationKind.Register ? result.Register : VectorScratch;
            if (destination == b && a != b)
                destination = VectorScratch;
            if (destination != a)
                _emitter.MoveVector128(a, destination);

            switch (operation)
            {
                case IrOp.VectorAnd: _emitter.AndVector128(b, destination); break;
                case IrOp.VectorOr: _emitter.OrVector128(b, destination); break;
                case IrOp.VectorXor: _emitter.XorVector128(b, destination); break;
                case IrOp.VectorAddF32: _emitter.AddSingle(b, destination, scalar: false); break;
                case IrOp.VectorMultiplyF32: _emitter.MultiplySingle(b, destination, scalar: false); break;
                case IrOp.FloatAdd when left.Type == IrType.F32: _emitter.AddSingle(b, destination); break;
                case IrOp.FloatSubtract when left.Type == IrType.F32: _emitter.SubtractSingle(b, destination); break;
                case IrOp.FloatMultiply when left.Type == IrType.F32: _emitter.MultiplySingle(b, destination); break;
                case IrOp.FloatDivide when left.Type == IrType.F32: _emitter.DivideSingle(b, destination); break;
                case IrOp.FloatAdd: _emitter.AddDouble(b, destination); break;
                case IrOp.FloatSubtract: _emitter.SubtractDouble(b, destination); break;
                case IrOp.FloatMultiply: _emitter.MultiplyDouble(b, destination); break;
                case IrOp.FloatDivide: _emitter.DivideDouble(b, destination); break;
                default: throw new ArgumentException(IrErrors.Operation);
            }
            WriteVector(result, destination);
        }

        private void EmitFloatSqrt(Location source, Location result)
        {
            int value = ReadVector(source, VectorScratch);
            int destination = result.Kind == LocationKind.Register ? result.Register : VectorScratch;
            if (source.Type == IrType.F32)
                _emitter.SqrtSingle(value, destination);
            else
                _emitter.SqrtDouble(value, destination);
            WriteVector(result, destination);
        }

        private void EmitConversion(IrOp operation, Location source, Location result)
        {
            if (operation == IrOp.Bitcast)
            {
                if (source.IsVector == result.IsVector)
                {
                    EmitCopy(source, result);
                    return;
                }
                if (source.IsVector)
                {
                    int value = ReadVector(source, VectorScratch);
                    if (result.Type == IrType.I32)
                    {
                        _emitter.MoveScalarToGeneral(value, X86.Register.Eax);
                        WriteWord(result, X86.Register.Eax);
                    }
                    else
                    {
                        StoreVector(source.Type, value, Context, FrameOffsets.Result);
                        _emitter.Load(Context, FrameOffsets.Result, X86.Register.Eax);
                        _emitter.Load(Context, FrameOffsets.Result + sizeof(uint), X86.Register.Edx);
                        WritePair(result);
                    }
                }
                else
                {
                    if (source.Type == IrType.I32)
                    {
                        X86.Register value = ReadWord(source, high: false, X86.Register.Eax);
                        _emitter.MoveGeneralToScalar(value, VectorScratch);
                    }
                    else
                    {
                        ReadPair(source);
                        _emitter.Store(X86.Register.Eax, Context, FrameOffsets.Result);
                        _emitter.Store(X86.Register.Edx, Context, FrameOffsets.Result + sizeof(uint));
                        LoadVector(result.Type, Context, FrameOffsets.Result, VectorScratch);
                    }
                    WriteVector(result, VectorScratch);
                }
                return;
            }
            X86.Register low = ReadWord(source, high: false, X86.Register.Eax);
            if (low != X86.Register.Eax) _emitter.Move(low, X86.Register.Eax);
            if (operation == IrOp.Truncate)
                WriteWord(result, X86.Register.Eax);
            else
            {
                if (operation == IrOp.SignExtend)
                {
                    _emitter.Move(X86.Register.Eax, X86.Register.Edx);
                    _emitter.ShiftRight(X86.Register.Edx, sizeof(uint) * 8 - 1, arithmetic: true);
                }
                else if (operation == IrOp.ZeroExtend)
                    _emitter.MoveImmediate(0, X86.Register.Edx);
                else
                    throw new ArgumentException(IrErrors.Operation);
                WritePair(result);
            }
        }

        private void EmitSelect(Location condition, Location whenTrue, Location whenFalse, Location result)
        {
            X86.Register test = ReadWord(condition, high: false, X86.Register.Eax);
            _emitter.Test(test, test);
            var otherwise = _emitter.CreateLabel();
            var done = _emitter.CreateLabel();
            _emitter.Jump(otherwise, X86.Condition.Zero);
            EmitCopy(whenTrue, result);
            _emitter.Jump(done);
            _emitter.Mark(otherwise);
            EmitCopy(whenFalse, result);
            _emitter.Mark(done);
        }
    }
}

internal static partial class Jit
{
    internal sealed partial class X86BlockCompiler
    {
        private void EmitSignedIntegerToFloat(Location source, Location result)
        {
            X86.Register value = ReadWord(source, high: false, X86.Register.Eax);
            _emitter.ConvertSignedWordToFloat(value, VectorScratch, result.Type == IrType.F64);
            WriteVector(result, VectorScratch);
        }
        private void EmitFloatToSignedIntegerInRange(Location source, Location result)
        {
            int value = ReadVector(source, VectorScratch);
            _emitter.ConvertFloatToSignedWordTruncate(value, X86.Register.Eax, source.Type == IrType.F64);
            WriteWord(result, X86.Register.Eax);
        }
    }
}

internal static partial class Jit
{
    internal sealed partial class X86BlockCompiler
    {
        private void EmitClearFloatingStatus()
        {
            _emitter.StoreMxcsr(Context, FrameOffsets.GuestMxcsr);
            _emitter.Load(Context, FrameOffsets.GuestMxcsr, X86.Register.Eax);
            _emitter.BinaryImmediate(X86.Arithmetic.And, unchecked((int)~Native.FloatingConstants.MxcsrFlags), X86.Register.Eax);
            _emitter.Store(X86.Register.Eax, Context, FrameOffsets.GuestMxcsr);
            _emitter.LoadMxcsr(Context, FrameOffsets.GuestMxcsr);
        }

        private void EmitReadFloatingStatus(Location result)
        {
            _emitter.StoreMxcsr(Context, FrameOffsets.GuestMxcsr);
            _emitter.Load(Context, FrameOffsets.GuestMxcsr, X86.Register.Edx);
            _emitter.Move(X86.Register.Edx, X86.Register.Eax);
            _emitter.BinaryImmediate(X86.Arithmetic.And, 1, X86.Register.Eax);
            for (int target = 1; target <= 5; target++)
            {
                int source = target == 5 ? 1 : target + 1;
                _emitter.Move(X86.Register.Edx, X86.Register.Ecx);
                _emitter.ShiftImmediate(X86.Shift.Right, X86.Register.Ecx, (byte)source);
                _emitter.BinaryImmediate(X86.Arithmetic.And, 1, X86.Register.Ecx);
                _emitter.ShiftImmediate(X86.Shift.Left, X86.Register.Ecx, (byte)target);
                _emitter.Binary(X86.Arithmetic.Or, X86.Register.Ecx, X86.Register.Eax);
            }
            WriteWord(result, X86.Register.Eax);
        }
    }
}

internal static partial class Jit
{
    internal sealed partial class X86BlockCompiler
    {
        private void EmitFusedMultiplyAdd(Location accumulator, Location left, Location right, Location result)
        {
            if ((_identity.Target.Features & Native.HostFeatures.Fma) == 0)
                throw new ArgumentException(IrErrors.Operation);
            int a = ReadVector(accumulator, VectorScratch);
            int b = ReadVector(left, SecondVectorScratch);
            int c = ReadVector(right, RegisterPools.FmaThirdScratch);
            if (a != VectorScratch) _emitter.MoveVector128(a, VectorScratch);
            if (result.Type == IrType.F32)
                _emitter.FusedMultiplyAdd231ScalarSingle(VectorScratch, b, c);
            else
                _emitter.FusedMultiplyAdd231ScalarDouble(VectorScratch, b, c);
            WriteVector(result, VectorScratch);
        }
    }
}
