namespace RetroMediaLab.Chips.Common.Dynarec;

internal static partial class Jit
{
    internal sealed partial class X86BlockCompiler
    {
        private readonly Stack<X86.Emitter.Label> _conditionalEnds = [];

        private void EmitBeginIf(Location condition)
        {
            X86.Register value = ReadWord(condition, high: false, X86.Register.Eax);
            _emitter.Test(value, value);
            var end = _emitter.CreateLabel();
            _emitter.Jump(end, X86.Condition.Zero);
            _conditionalEnds.Push(end);
        }

        private void EmitEndIf() => _emitter.Mark(_conditionalEnds.Pop());
    }
}
