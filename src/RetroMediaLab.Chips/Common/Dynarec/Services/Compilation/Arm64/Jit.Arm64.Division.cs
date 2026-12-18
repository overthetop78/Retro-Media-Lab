namespace RetroMediaLab.Chips.Common.Dynarec;

internal static partial class Jit
{
    internal sealed partial class Arm64BlockCompiler
    {
        private void EmitIntegerDivision(IrOp operation, Location left, Location right, Location result)
        {
            Arm64.Register a = ReadGeneral(left, Arm64.Register.X0);
            Arm64.Register b = ReadGeneral(right, Arm64.Register.X1);
            Arm64.Register destination = result.Kind == LocationKind.Register
                ? (Arm64.Register)result.Register : Arm64.Register.X2;
            _emitter.DivideInteger(a, b, destination, operation == IrOp.DivideSigned32, wide: false);
            WriteGeneral(result, destination);
        }
    }
}
