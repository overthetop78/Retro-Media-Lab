namespace RetroMediaLab.Chips.Common.Dynarec;

internal static partial class Jit
{
    internal sealed partial class X64BlockCompiler
    {
        private void EmitDivideWideWordUnsignedLow(Location left, Location right, Location result)
        {
            X64.Register a = ReadGeneral(left, X64.Register.Rax);
            X64.Register b = ReadGeneral(right, X64.Register.Rcx);
            if (a != X64.Register.Rax) _emitter.Move(a, X64.Register.Rax, X64.Width.Qword);
            _emitter.Move(b, X64.Register.Rcx, X64.Width.Dword);
            _emitter.Test(X64.Register.Rcx, X64.Register.Rcx, X64.Width.Dword);
            int zero = _emitter.ReserveJump(X64.Condition.Zero);
            _emitter.Binary(X64.Arithmetic.Xor, X64.Register.Rdx, X64.Register.Rdx, X64.Width.Dword);
            _emitter.Unary(X64.Unary.Divide, X64.Register.Rcx, X64.Width.Qword);
            int done = _emitter.ReserveJump();
            _emitter.PatchJump(zero, _emitter.Position);
            _emitter.MoveImmediate(0, X64.Register.Rax, X64.Width.Dword);
            _emitter.PatchJump(done, _emitter.Position);
            WriteGeneral(result, X64.Register.Rax);
        }
    }
}
