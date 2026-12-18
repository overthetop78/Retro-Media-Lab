namespace RetroMediaLab.Chips.Common.Dynarec;

internal static partial class Jit
{
    internal sealed partial class Arm64BlockCompiler
    {
        private void EmitSignedIntegerToFloat(Location source, Location result)
        {
            Arm64.Register value = ReadGeneral(source, Arm64.Register.X0);
            _emitter.ConvertSignedWordToFloat(value, VectorScratch, result.Type == IrType.F64);
            WriteVector(result, VectorScratch);
        }
        private void EmitFloatToSignedIntegerInRange(Location source, Location result)
        {
            int value = ReadVector(source, VectorScratch);
            _emitter.ConvertFloatToSignedWordTruncate(value, Arm64.Register.X0, source.Type == IrType.F64);
            WriteGeneral(result, Arm64.Register.X0);
        }
    }
}
