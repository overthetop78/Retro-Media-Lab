namespace RetroMediaLab.Chips.Common.Dynarec;

internal static partial class Jit
{
    internal sealed partial class Arm64BlockCompiler
    {
        private void EmitCountLeadingZeros32(Location source, Location result)
        {
            var value = ReadGeneral(source, Arm64.Register.X0);
            _emitter.CountLeadingZeros32(value, Arm64.Register.X0);
            WriteGeneral(result, Arm64.Register.X0);
        }
    }
}
