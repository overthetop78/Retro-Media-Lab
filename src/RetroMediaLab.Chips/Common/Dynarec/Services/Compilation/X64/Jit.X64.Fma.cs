namespace RetroMediaLab.Chips.Common.Dynarec;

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
