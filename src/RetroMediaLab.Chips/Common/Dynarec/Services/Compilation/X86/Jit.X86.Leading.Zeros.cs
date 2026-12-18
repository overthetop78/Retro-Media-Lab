namespace RetroMediaLab.Chips.Common.Dynarec;

internal static partial class Jit
{
    internal sealed partial class X86BlockCompiler
    {
        private void EmitCountLeadingZeros32(Location source, Location result)
        {
            var value = ReadWord(source, high: false, X86.Register.Eax);
            _emitter.CountLeadingZeros32(value, X86.Register.Eax);
            WriteWord(result, X86.Register.Eax);
        }
    }
}
