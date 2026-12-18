namespace RetroMediaLab.Chips.Common.Dynarec;

internal static partial class Jit
{
    internal sealed partial class Arm64BlockCompiler
    {
        private void EmitFusedMultiplyAdd(Location accumulator, Location left, Location right, Location result)
        {
            int a = ReadVector(accumulator, VectorScratch);
            int b = ReadVector(left, SecondVectorScratch);
            int c = ReadVector(right, RegisterPools.FmaThirdScratch);
            if (result.Type == IrType.F32)
                _emitter.FusedMultiplyAddSingle(a, b, c, VectorScratch);
            else
                _emitter.FusedMultiplyAddDouble(a, b, c, VectorScratch);
            WriteVector(result, VectorScratch);
        }
    }
}
