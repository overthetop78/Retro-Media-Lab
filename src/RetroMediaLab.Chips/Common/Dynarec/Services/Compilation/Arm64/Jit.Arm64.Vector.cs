namespace RetroMediaLab.Chips.Common.Dynarec;
internal static partial class Jit
{
    internal sealed partial class Arm64BlockCompiler
    {
        private void EmitCopy(Location source, Location result)
        {
            if (result.Kind == LocationKind.Discard)
                return;
            if (source.IsVector)
                WriteVector(result, ReadVector(source, VectorScratch));
            else
                WriteGeneral(result, ReadGeneral(source, Arm64.Register.X0));
        }

        private void EmitVectorBinary(IrOp operation, Location left, Location right, Location result)
        {
            int a = ReadVector(left, VectorScratch);
            int b = ReadVector(right, SecondVectorScratch);
            int destination = result.Kind == LocationKind.Register ? result.Register : VectorScratch;
            switch (operation)
            {
                case IrOp.VectorAnd: _emitter.AndVector128(a, b, destination); break;
                case IrOp.VectorOr: _emitter.OrVector128(a, b, destination); break;
                case IrOp.VectorXor: _emitter.XorVector128(a, b, destination); break;
                case IrOp.VectorAddF32: _emitter.AddPackedSingle(a, b, destination); break;
                case IrOp.VectorMultiplyF32: _emitter.MultiplyPackedSingle(a, b, destination); break;
                case IrOp.FloatAdd when left.Type == IrType.F32: _emitter.AddSingle(a, b, destination); break;
                case IrOp.FloatSubtract when left.Type == IrType.F32: _emitter.SubtractSingle(a, b, destination); break;
                case IrOp.FloatMultiply when left.Type == IrType.F32: _emitter.MultiplySingle(a, b, destination); break;
                case IrOp.FloatDivide when left.Type == IrType.F32: _emitter.DivideSingle(a, b, destination); break;
                case IrOp.FloatAdd: _emitter.AddDouble(a, b, destination); break;
                case IrOp.FloatSubtract: _emitter.SubtractDouble(a, b, destination); break;
                case IrOp.FloatMultiply: _emitter.MultiplyDouble(a, b, destination); break;
                case IrOp.FloatDivide: _emitter.DivideDouble(a, b, destination); break;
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
    }
}
