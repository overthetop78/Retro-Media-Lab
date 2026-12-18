namespace RetroMediaLab.Chips.Common.Dynarec;

internal static partial class Jit
{
    internal sealed partial class X86BlockCompiler
    {
        private void EmitClearFloatingStatus()
        {
            _emitter.StoreMxcsr(Context, FrameOffsets.GuestMxcsr);
            _emitter.Load(Context, FrameOffsets.GuestMxcsr, X86.Register.Eax);
            _emitter.BinaryImmediate(X86.Arithmetic.And, unchecked((int)~Native.FloatingConstants.MxcsrFlags), X86.Register.Eax);
            _emitter.Store(X86.Register.Eax, Context, FrameOffsets.GuestMxcsr);
            _emitter.LoadMxcsr(Context, FrameOffsets.GuestMxcsr);
        }

        private void EmitReadFloatingStatus(Location result)
        {
            _emitter.StoreMxcsr(Context, FrameOffsets.GuestMxcsr);
            _emitter.Load(Context, FrameOffsets.GuestMxcsr, X86.Register.Edx);
            _emitter.Move(X86.Register.Edx, X86.Register.Eax);
            _emitter.BinaryImmediate(X86.Arithmetic.And, 1, X86.Register.Eax);
            for (int target = 1; target <= 5; target++)
            {
                int source = target == 5 ? 1 : target + 1;
                _emitter.Move(X86.Register.Edx, X86.Register.Ecx);
                _emitter.ShiftImmediate(X86.Shift.Right, X86.Register.Ecx, (byte)source);
                _emitter.BinaryImmediate(X86.Arithmetic.And, 1, X86.Register.Ecx);
                _emitter.ShiftImmediate(X86.Shift.Left, X86.Register.Ecx, (byte)target);
                _emitter.Binary(X86.Arithmetic.Or, X86.Register.Ecx, X86.Register.Eax);
            }
            WriteWord(result, X86.Register.Eax);
        }
    }
}
