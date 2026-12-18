namespace RetroMediaLab.Chips.Common.Dynarec;

internal static partial class Jit
{
    internal sealed partial class X64BlockCompiler
    {
        private void EmitCountLeadingZeros32(Location source, Location result)
        {
            var value = ReadGeneral(source, X64.Register.Rax);
            _emitter.CountLeadingZeros32(value, X64.Register.Rax);
            WriteGeneral(result, X64.Register.Rax);
        }
    }
}
