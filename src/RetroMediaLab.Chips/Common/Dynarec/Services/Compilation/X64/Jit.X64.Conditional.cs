namespace RetroMediaLab.Chips.Common.Dynarec;

internal static partial class Jit
{
    internal sealed partial class X64BlockCompiler
    {
        private readonly Stack<int> _conditionalEnds = [];

        private void EmitBeginIf(Location condition)
        {
            X64.Register value = ReadGeneral(condition, X64.Register.Rax);
            _emitter.Test(value, value, X64.Width.Dword);
            _conditionalEnds.Push(_emitter.ReserveJump(X64.Condition.Zero));
        }

        private void EmitEndIf()
            => _emitter.PatchJump(_conditionalEnds.Pop(), _emitter.Position);
    }
}
