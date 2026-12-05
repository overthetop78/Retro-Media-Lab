using RetroMediaLab.Chips.Common.Compilation.X64;
using static RetroMediaLab.Chips.Common.Compilation.X64.X64Register;
using static RetroMediaLab.Chips.Common.Compilation.X64.X64Width;

namespace RetroMediaLab.Chips.Audio.Yamaha.SCSP;

public sealed partial class Scsp
{
    internal sealed partial class Dsp
    {
        private sealed class X64Compiler : NativeCompiler
        {
            protected override X64Register PointerRegister => R10;
            protected override X64Width PointerWidth => Qword;
            protected override void Begin() { _a.Push(Rbx); _a.Move(Rcx,Rbx,Qword); }
            protected override void End() { Move(0,Rax); _a.Pop(Rbx); _a.Return(); }
            protected override void Multiply()
            {
                _a.MoveExtend(Rax,Rax,Dword,Qword,true);
                _a.MoveExtend(Rcx,Rcx,Dword,Qword,true);
                _a.MultiplySigned(Rcx,Rax,Qword);
                _a.Shift(X64Shift.ArithmeticRight,12,Rax,Qword);
            }
        }
    }
}
