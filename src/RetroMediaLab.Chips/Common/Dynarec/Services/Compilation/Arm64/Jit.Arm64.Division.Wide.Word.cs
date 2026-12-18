namespace RetroMediaLab.Chips.Common.Dynarec;

internal static partial class Jit
{
    internal sealed partial class Arm64BlockCompiler
    {
        private void EmitDivideWideWordUnsignedLow(Location left, Location right, Location result)
        {
            Arm64.Register a = ReadGeneral(left, Arm64.Register.X0);
            Arm64.Register b = ReadGeneral(right, Arm64.Register.X1);
            if (a != Arm64.Register.X0) _emitter.Move(a, Arm64.Register.X0, wide: true);
            _emitter.Move(b, Arm64.Register.X1, wide: false);
            _emitter.DivideInteger(Arm64.Register.X0, Arm64.Register.X1, Arm64.Register.X0, signed: false, wide: true);
            WriteGeneral(result, Arm64.Register.X0);
        }
    }
}
