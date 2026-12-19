namespace RetroMediaLab.Chips.Common.Dynarec;

internal static partial class Jit
{
    internal sealed partial class X64BlockCompiler
    {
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

        private void EmitBitcast(Location source, Location result)
        {
            bool integerSource = Integer(source.Type);
            bool integerResult = Integer(result.Type);
            if (integerSource == integerResult)
            {
                EmitCopy(source, result);
                return;
            }
            if (integerSource)
            {
                X64.Register value = ReadGeneral(source, X64.Register.Rax);
                _emitter.MoveGeneralToScalar(value, VectorScratch, Width(source.Type));
                WriteVector(result, VectorScratch);
            }
            else
            {
                int value = ReadVector(source, VectorScratch);
                _emitter.MoveScalarToGeneral(value, X64.Register.Rax, Width(result.Type));
                WriteGeneral(result, X64.Register.Rax);
            }
        }
    }
}

internal static partial class Jit
{
    internal sealed partial class X64BlockCompiler
    {
        private void EmitSignedIntegerToFloat(Location source, Location result)
        {
            X64.Register value = ReadGeneral(source, X64.Register.Rax);
            _emitter.ConvertSignedWordToFloat(value, VectorScratch, result.Type == IrType.F64);
            WriteVector(result, VectorScratch);
        }
        private void EmitFloatToSignedIntegerInRange(Location source, Location result)
        {
            int value = ReadVector(source, VectorScratch);
            _emitter.ConvertFloatToSignedWordTruncate(value, X64.Register.Rax, source.Type == IrType.F64);
            WriteGeneral(result, X64.Register.Rax);
        }
    }
}

internal static partial class Jit
{
    internal sealed partial class X64BlockCompiler
    {
        private void EmitClearFloatingStatus()
        {
            _emitter.StoreMxcsr(Context, FrameOffsets.GuestMxcsr);
            _emitter.Load(Context, FrameOffsets.GuestMxcsr, X64.Register.Rax, X64.Width.Dword);
            _emitter.BinaryImmediate(X64.Arithmetic.And, unchecked((int)~Native.FloatingConstants.MxcsrFlags), X64.Register.Rax, X64.Width.Dword);
            _emitter.Store(X64.Register.Rax, Context, FrameOffsets.GuestMxcsr, X64.Width.Dword);
            _emitter.LoadMxcsr(Context, FrameOffsets.GuestMxcsr);
        }

        private void EmitReadFloatingStatus(Location result)
        {
            _emitter.StoreMxcsr(Context, FrameOffsets.GuestMxcsr);
            _emitter.Load(Context, FrameOffsets.GuestMxcsr, X64.Register.Rdx, X64.Width.Dword);
            _emitter.Move(X64.Register.Rdx, X64.Register.Rax, X64.Width.Dword);
            _emitter.BinaryImmediate(X64.Arithmetic.And, 1, X64.Register.Rax, X64.Width.Dword);
            for (int target = 1; target <= 5; target++)
            {
                int source = target == 5 ? 1 : target + 1;
                _emitter.Move(X64.Register.Rdx, X64.Register.Rcx, X64.Width.Dword);
                _emitter.Shift(X64.Shift.Right, (byte)source, X64.Register.Rcx, X64.Width.Dword);
                _emitter.BinaryImmediate(X64.Arithmetic.And, 1, X64.Register.Rcx, X64.Width.Dword);
                _emitter.Shift(X64.Shift.Left, (byte)target, X64.Register.Rcx, X64.Width.Dword);
                _emitter.Binary(X64.Arithmetic.Or, X64.Register.Rcx, X64.Register.Rax, X64.Width.Dword);
            }
            WriteGeneral(result, X64.Register.Rax);
        }
    }
}

internal static partial class Jit
{
    internal sealed partial class X64BlockCompiler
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
