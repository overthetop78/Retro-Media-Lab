namespace RetroMediaLab.Chips.Common.Dynarec;

internal static partial class Jit
{
    internal sealed partial class X86BlockCompiler
    {
        private void EmitIntegerDivision(IrOp operation, Location left, Location right, Location result)
        {
            bool signed = operation == IrOp.DivideSigned32;
            X86.Register a = ReadWord(left, high: false, X86.Register.Eax);
            X86.Register b = ReadWord(right, high: false, X86.Register.Ecx);
            if (a != X86.Register.Eax) _emitter.Move(a, X86.Register.Eax);
            if (b != X86.Register.Ecx) _emitter.Move(b, X86.Register.Ecx);
            X86.Emitter.Label zero = _emitter.CreateLabel();
            X86.Emitter.Label regular = _emitter.CreateLabel();
            X86.Emitter.Label done = _emitter.CreateLabel();
            _emitter.Test(X86.Register.Ecx, X86.Register.Ecx);
            _emitter.Jump(zero, X86.Condition.Zero);
            if (signed)
            {
                _emitter.BinaryImmediate(X86.Arithmetic.Compare, IntegerDivisionConstants.MinusOne32, X86.Register.Ecx);
                _emitter.Jump(regular, X86.Condition.NotZero);
                _emitter.BinaryImmediate(X86.Arithmetic.Compare,
                    unchecked((int)IntegerDivisionConstants.SignedMinimum32), X86.Register.Eax);
                _emitter.Jump(done, X86.Condition.Zero);
            }
            _emitter.Mark(regular);
            if (signed) _emitter.SignExtendIntegerDividend32();
            else _emitter.Binary(X86.Arithmetic.Xor, X86.Register.Edx, X86.Register.Edx);
            _emitter.DivideInteger32(X86.Register.Ecx, signed);
            _emitter.Jump(done);
            _emitter.Mark(zero);
            _emitter.MoveImmediate(0, X86.Register.Eax);
            _emitter.Mark(done);
            WriteWord(result, X86.Register.Eax);
        }
    }
}
