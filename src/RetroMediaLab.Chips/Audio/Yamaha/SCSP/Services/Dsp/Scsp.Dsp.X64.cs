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
            internal static ReadOnlySpan<byte> UnwindInfo => [1,11,7,0,11,0x70,10,0x60,9,0xF0,7,0xE0,5,0xD0,3,0xC0,1,0x30,0,0];
            private static readonly (string Name,X64Register Register)[] Persistent =
                [("Shifted",R12),("Inputs",R13),("YReg",R14),("FrcReg",R15),("AdrsReg",Rsi),("MdecCt",Rdi)];
            protected override bool StateRegister(string name,out X64Register register)
            {
                foreach(var field in Persistent)if(field.Name==name){register=field.Register;return true;}
                register=default;return false;
            }
            private static readonly (string Name, X64Register Register)[] Pointers =
                [("Temp", R8), ("Coef", R9), ("Madrs", R11)];
            protected override bool CachedPointer(string name, out X64Register register)
            {
                foreach (var pointer in Pointers)
                    if (pointer.Name == name) { register = pointer.Register; return true; }
                register = default; return false;
            }
            protected override void Begin()
            {
                _a.Push(Rbx);_a.Push(R12);_a.Push(R13);_a.Push(R14);_a.Push(R15);_a.Push(Rsi);_a.Push(Rdi);
                _a.Move(Rcx,Rbx,Qword);
                foreach(var field in Persistent)LoadMemory(field.Name,field.Register);
                foreach (var pointer in Pointers) _a.Load(Rbx, Offset(pointer.Name), pointer.Register, Qword);
            }
            protected override void End()
            {
                foreach(var field in Persistent)StoreMemory(field.Name,field.Register);
                Move(0,Rax);
                _a.Pop(Rdi);_a.Pop(Rsi);_a.Pop(R15);_a.Pop(R14);_a.Pop(R13);_a.Pop(R12);_a.Pop(Rbx);_a.Return();
            }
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
