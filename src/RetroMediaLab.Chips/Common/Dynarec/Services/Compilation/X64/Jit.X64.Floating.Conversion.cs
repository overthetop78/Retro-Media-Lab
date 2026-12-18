namespace RetroMediaLab.Chips.Common.Dynarec;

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
