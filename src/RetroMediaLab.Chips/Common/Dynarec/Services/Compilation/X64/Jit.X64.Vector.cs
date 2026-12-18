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
