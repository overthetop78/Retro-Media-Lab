namespace RetroMediaLab.Chips.Common.Dynarec;
internal static partial class X64
{
    internal partial class Emitter
    {
        public void SwapBytes(X64.Register register, X64.Width width)
        {
            if (width is not (X64.Width.Dword or X64.Width.Qword) || register > X64.Register.R15)
                throw new ArgumentOutOfRangeException(nameof(width));
            Prefix(width, null, register);
            Byte(X86.InstructionEncoding.Escape);
            Byte(X86.InstructionEncoding.ByteSwap |
                ((int)register & X86.InstructionEncoding.RegisterMask));
        }
    }
}
