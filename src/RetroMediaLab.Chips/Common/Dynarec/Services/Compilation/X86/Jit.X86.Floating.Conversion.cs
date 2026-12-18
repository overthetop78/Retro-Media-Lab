namespace RetroMediaLab.Chips.Common.Dynarec;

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
