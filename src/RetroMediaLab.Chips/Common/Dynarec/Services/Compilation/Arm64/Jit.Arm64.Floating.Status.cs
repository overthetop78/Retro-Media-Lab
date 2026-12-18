namespace RetroMediaLab.Chips.Common.Dynarec;

internal static partial class Jit
{
    internal sealed partial class Arm64BlockCompiler
    {
        private void EmitClearFloatingStatus()
        {
            _emitter.ReadFpsr(Arm64.Register.X0);
            _emitter.MoveImmediate(~(Native.FloatingConstants.ArmExceptionFlags | Native.FloatingConstants.ArmInputDenormal), Arm64.Register.X1);
            _emitter.And(Arm64.Register.X0, Arm64.Register.X1, Arm64.Register.X0);
            _emitter.WriteFpsr(Arm64.Register.X0);
        }

        private void EmitReadFloatingStatus(Location result)
        {
            _emitter.ReadFpsr(Arm64.Register.X2);
            _emitter.MoveImmediate(Native.FloatingConstants.ArmExceptionFlags, Arm64.Register.X1);
            _emitter.And(Arm64.Register.X2, Arm64.Register.X1, Arm64.Register.X0);
            _emitter.ShiftRight(Arm64.Register.X2, 2, Arm64.Register.X2);
            _emitter.MoveImmediate(1UL << 5, Arm64.Register.X1);
            _emitter.And(Arm64.Register.X2, Arm64.Register.X1, Arm64.Register.X2);
            _emitter.Or(Arm64.Register.X0, Arm64.Register.X2, Arm64.Register.X0);
            WriteGeneral(result, Arm64.Register.X0);
        }
    }
}
