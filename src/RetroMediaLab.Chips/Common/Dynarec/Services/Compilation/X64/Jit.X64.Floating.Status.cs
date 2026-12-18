namespace RetroMediaLab.Chips.Common.Dynarec;

internal static partial class Jit
{
    internal sealed partial class X64BlockCompiler
    {
        private void EmitClearFloatingStatus()
        {
            _emitter.StoreMxcsr(Context, FrameOffsets.GuestMxcsr);
            _emitter.Load(Context, FrameOffsets.GuestMxcsr, X64.Register.Rax, X64.Width.Dword);
            _emitter.BinaryImmediate(X64.Arithmetic.And, unchecked((int)~Native.FloatingConstants.MxcsrFlags), X64.Register.Rax, X64.Width.Dword);
            _emitter.Store(X64.Register.Rax, Context, FrameOffsets.GuestMxcsr, X64.Width.Dword);
            _emitter.LoadMxcsr(Context, FrameOffsets.GuestMxcsr);
        }

        private void EmitReadFloatingStatus(Location result)
        {
            _emitter.StoreMxcsr(Context, FrameOffsets.GuestMxcsr);
            _emitter.Load(Context, FrameOffsets.GuestMxcsr, X64.Register.Rdx, X64.Width.Dword);
            _emitter.Move(X64.Register.Rdx, X64.Register.Rax, X64.Width.Dword);
            _emitter.BinaryImmediate(X64.Arithmetic.And, 1, X64.Register.Rax, X64.Width.Dword);
            for (int target = 1; target <= 5; target++)
            {
                int source = target == 5 ? 1 : target + 1;
                _emitter.Move(X64.Register.Rdx, X64.Register.Rcx, X64.Width.Dword);
                _emitter.Shift(X64.Shift.Right, (byte)source, X64.Register.Rcx, X64.Width.Dword);
                _emitter.BinaryImmediate(X64.Arithmetic.And, 1, X64.Register.Rcx, X64.Width.Dword);
                _emitter.Shift(X64.Shift.Left, (byte)target, X64.Register.Rcx, X64.Width.Dword);
                _emitter.Binary(X64.Arithmetic.Or, X64.Register.Rcx, X64.Register.Rax, X64.Width.Dword);
            }
            WriteGeneral(result, X64.Register.Rax);
        }
    }
}
