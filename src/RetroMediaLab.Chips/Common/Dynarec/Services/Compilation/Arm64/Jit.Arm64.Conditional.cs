namespace RetroMediaLab.Chips.Common.Dynarec;

internal static partial class Jit
{
    internal sealed partial class Arm64BlockCompiler
    {
        private readonly Stack<Arm64.Emitter.Label> _conditionalEnds = [];

        private void EmitBeginIf(Location condition)
        {
            Arm64.Register value = ReadGeneral(condition, Arm64.Register.X0);
            _emitter.Compare(value, Arm64.Register.Zero, wide: false);
            var end = _emitter.CreateLabel();
            _emitter.Jump(end, Arm64.Condition.Equal);
            _conditionalEnds.Push(end);
        }

        private void EmitEndIf() => _emitter.Mark(_conditionalEnds.Pop());
    }
}
