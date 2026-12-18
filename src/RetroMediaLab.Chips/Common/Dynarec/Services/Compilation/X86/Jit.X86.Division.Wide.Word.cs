namespace RetroMediaLab.Chips.Common.Dynarec;

internal static partial class Jit
{
    internal sealed partial class X86BlockCompiler
    {
        private void EmitDivideWideWordUnsignedLow(Location left, Location right, Location result)
        {
            ReadPair(left);
            X86.Register divisor = ReadWord(right, high: false, X86.Register.Ecx);
            if (divisor != X86.Register.Ecx) _emitter.Move(divisor, X86.Register.Ecx);
            X86.Emitter.Label zero = _emitter.CreateLabel();
            X86.Emitter.Label done = _emitter.CreateLabel();
            _emitter.Test(X86.Register.Ecx, X86.Register.Ecx);
            _emitter.Jump(zero, X86.Condition.Zero);
            // Result est une zone de marshalling réservée du frame, pas un home SSA.
            _emitter.Store(X86.Register.Eax, Context, FrameOffsets.Result);
            _emitter.Move(X86.Register.Edx, X86.Register.Eax);
            _emitter.Binary(X86.Arithmetic.Xor, X86.Register.Edx, X86.Register.Edx);
            _emitter.DivideInteger32(X86.Register.Ecx, signed: false);
            // EDX contient maintenant le reste de la division du mot haut.
            _emitter.Load(Context, FrameOffsets.Result, X86.Register.Eax);
            _emitter.DivideInteger32(X86.Register.Ecx, signed: false);
            _emitter.Jump(done);
            _emitter.Mark(zero);
            _emitter.MoveImmediate(0, X86.Register.Eax);
            _emitter.Mark(done);
            WriteWord(result, X86.Register.Eax);
        }
    }
}
