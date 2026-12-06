namespace RetroMediaLab.Chips.Common.Dynarec;

internal static partial class X64
{
    // Hardware register numbers are used; high byte registers have separate identities.
    internal enum Register : byte
    {
        Rax, Rcx, Rdx, Rbx, Rsp, Rbp, Rsi, Rdi, R8, R9, R10, R11, R12, R13, R14, R15,
        Ah, Ch, Dh, Bh
    }
}
