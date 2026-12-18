namespace RetroMediaLab.Chips.Common.Dynarec;

internal static partial class Jit
{
    internal sealed partial class X64BlockCompiler
    {
        private void EmitIntegerDivision(IrOp operation, Location left, Location right, Location result)
        {
            bool signed = operation == IrOp.DivideSigned32;
            X64.Register a = ReadGeneral(left, X64.Register.Rax);
            X64.Register b = ReadGeneral(right, X64.Register.Rcx);
            if (a != X64.Register.Rax) _emitter.Move(a, X64.Register.Rax, X64.Width.Dword);
            if (b != X64.Register.Rcx) _emitter.Move(b, X64.Register.Rcx, X64.Width.Dword);
            _emitter.Test(X64.Register.Rcx, X64.Register.Rcx, X64.Width.Dword);
            int zeroJump = _emitter.ReserveJump(X64.Condition.Zero);
            int overflowJump = -1;
            if (signed)
            {
                _emitter.BinaryImmediate(X64.Arithmetic.Compare, IntegerDivisionConstants.MinusOne32,
                    X64.Register.Rcx, X64.Width.Dword);
                int regularJump = _emitter.ReserveJump(X64.Condition.NotZero);
                _emitter.BinaryImmediate(X64.Arithmetic.Compare,
                    unchecked((int)IntegerDivisionConstants.SignedMinimum32), X64.Register.Rax, X64.Width.Dword);
                overflowJump = _emitter.ReserveJump(X64.Condition.Zero);
                _emitter.PatchJump(regularJump, _emitter.Position);
                _emitter.SignExtendDividend(X64.Width.Dword);
            }
            else
                _emitter.Binary(X64.Arithmetic.Xor, X64.Register.Rdx, X64.Register.Rdx, X64.Width.Dword);
            _emitter.Unary(signed ? X64.Unary.DivideSigned : X64.Unary.Divide,
                X64.Register.Rcx, X64.Width.Dword);
            int doneJump = _emitter.ReserveJump();
            _emitter.PatchJump(zeroJump, _emitter.Position);
            _emitter.MoveImmediate(0, X64.Register.Rax, X64.Width.Dword);
            _emitter.PatchJump(doneJump, _emitter.Position);
            if (overflowJump >= 0) _emitter.PatchJump(overflowJump, _emitter.Position);
            WriteGeneral(result, X64.Register.Rax);
        }
    }
}
