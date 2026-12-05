using System.Runtime.InteropServices;
using RetroMediaLab.Chips.Common.Compilation.X64;
using static RetroMediaLab.Chips.Common.Compilation.X64.X64Register;
using static RetroMediaLab.Chips.Common.Compilation.X64.X64Width;
using static RetroMediaLab.Chips.Common.Compilation.X64.X64Arithmetic;
using static RetroMediaLab.Chips.Common.Compilation.X64.X64Shift;
using static RetroMediaLab.Chips.Common.Compilation.X64.X64Condition;

namespace RetroMediaLab.Chips.Audio.Yamaha.SCSP;

public sealed partial class Scsp
{
    internal sealed partial class Dsp
    {
        private abstract class NativeCompiler
        {
            protected readonly X64Emitter _a = new();
            private static int Offset(string name) => Marshal.OffsetOf<NativeContext>(name).ToInt32();
            private void Load(string name, X64Register register) => _a.Load(Rbx, Offset(name), register, Dword);
            private void Store(string name, X64Register register) => _a.Store(register, Rbx, Offset(name), Dword);
            private void Set(string name, int value) => _a.StoreImmediate(value, Rbx, Offset(name), Dword);
            protected void Move(int value, X64Register register) => _a.MoveImmediate(value, register, Dword);
            private void Binary(X64Arithmetic op, X64Register source, X64Register destination) => _a.Binary(op, source, destination, Dword);
            private void Immediate(X64Arithmetic op, int value, X64Register register) => _a.BinaryImmediate(op, value, register, Dword);
            private void Shift(X64Shift op, byte count, X64Register register) => _a.Shift(op, count, register, Dword);
            private void Sign(byte bits, X64Register register)
            { Shift(Left, (byte)(32-bits), register); Shift(ArithmeticRight, (byte)(32-bits), register); }
            private int Jump(X64Condition? condition=null) => _a.ReserveJump(condition);
            private void Mark(int jump) => _a.PatchJump(jump, _a.Position);
            protected abstract X64Register PointerRegister { get; }
            protected abstract X64Width PointerWidth { get; }
            protected abstract void Begin();
            protected abstract void End();
            protected abstract void Multiply();
            private void Pointer(string name) => _a.Load(Rbx, Offset(name), PointerRegister, PointerWidth);

            private void Read(string array, int index, X64Register output, bool word=false, bool signed=false)
            {
                Pointer(array);
                if (word) _a.LoadExtend(PointerRegister, index*2, output, Word, Dword, signed);
                else _a.Load(PointerRegister, index*4, output, Dword);
            }
            private void Write(string array, int index, X64Register value, bool word=false)
            { Pointer(array); _a.Store(value,PointerRegister,index*(word?2:4),word?Word:Dword); }
            private void ReadIndexed(string array, bool word=false)
            {
                Pointer(array);
                if (word) _a.LoadExtendIndexed(PointerRegister,Rax,2,0,Rax,Word,Dword,false);
                else _a.LoadIndexed(PointerRegister,Rax,2,0,Rax,Dword);
            }
            private void WriteIndexed(string array, bool word=false)
            { Pointer(array); _a.StoreIndexed(Rcx,PointerRegister,Rax,word?(byte)1:(byte)2,0,word?Word:Dword); }

            internal byte[] Compile(Instruction[] program)
            {
                Begin();
                foreach (ref readonly Instruction op in program.AsSpan()) Emit(in op);
                End();
                return _a.ToArray();
            }

            private void Emit(in Instruction op)
            {
                if (op.Ira < 0x20) { Read("Mems",op.Ira,Rax); Store("Inputs",Rax); }
                else if (op.Ira < 0x30) { Read("Mixs",op.Ira&15,Rax); Shift(Left,4,Rax); Store("Inputs",Rax); }
                else if (op.Ira < 0x32) { Read("Exts",op.Ira&1,Rax,true,true); Shift(Left,8,Rax); Store("Inputs",Rax); }
                Load("Inputs",Rax); Sign(24,Rax); Store("SignedInput",Rax);

                switch(op.Ysel)
                {
                    case 0: Load("FrcReg",Rax); break;
                    case 1: Read("Coef",op.Coef,Rax,true); break;
                    case 2: Load("YReg",Rax); Shift(Right,11,Rax); Immediate(And,0x1FFF,Rax); break;
                    default: Load("YReg",Rax); Shift(Right,4,Rax); Immediate(And,0xFFF,Rax); break;
                }
                Store("Exponent",Rax); // Scratch until the multiply; pack uses it only later.
                if(op.Yrl!=0) { Load("SignedInput",Rax); Immediate(And,0xFFFFFF,Rax); Store("YReg",Rax); }

                Load("Shifted",Rax); Sign(26,Rax);
                if(((op.Shift&1)^(op.Shift>>1))!=0) Shift(Left,1,Rax);
                if((op.Shift>>1)==0)
                {
                    Immediate(Compare,0x7FFFFF,Rax);int upper=Jump(LessOrEqual);Move(0x7FFFFF,Rax);Mark(upper);
                    Immediate(Compare,-0x800000,Rax);int lower=Jump(GreaterOrEqual);Move(-0x800000,Rax);Mark(lower);
                }
                Immediate(And,0xFFFFFF,Rax);Store("ShifterOutput",Rax);
                if(op.Frcl!=0)
                {
                    if(op.Shift==3)Immediate(And,0xFFF,Rax);else Shift(Right,11,Rax);
                    Store("FrcReg",Rax);
                }

                Load("MdecCt",Rax);Immediate(Add,op.Tra,Rax);Immediate(And,127,Rax);
                ReadIndexed("Temp");Sign(24,Rax);Store("TempValue",Rax);
                Load("Exponent",Rax);Sign(13,Rax);
                Load(op.Xsel!=0?"SignedInput":"TempValue",Rcx);
                Multiply();
                if(op.Zero==0)
                {
                    Load(op.Bsel!=0?"Shifted":"TempValue",Rcx);
                    if(op.Negb!=0)_a.Unary(X64Unary.Negate,Rcx,Dword);
                    Binary(Add,Rcx,Rax);
                }
                Immediate(And,0x3FFFFFF,Rax);Store("Shifted",Rax);
                if(op.Ewt!=0) { Load("ShifterOutput",Rcx);Shift(Right,8,Rcx);Write("Efreg",op.Ewa,Rcx,true); }
                if(op.Twt!=0)
                {
                    Load("MdecCt",Rax);Immediate(Add,op.Twa,Rax);Immediate(And,127,Rax);
                    Load("ShifterOutput",Rcx);WriteIndexed("Temp");
                }
                if(op.Iwt!=0) { Load("MrdValue",Rcx);Write("Mems",op.Iwa,Rcx); }
                EmitPendingMemory();

                Read("Madrs",op.Masa,Rax,true);
                if(op.Nxadr!=0)Immediate(Add,1,Rax);
                if(op.Adreb!=0) { Load("AdrsReg",Rcx);Sign(12,Rcx);Binary(Add,Rcx,Rax); }
                Immediate(And,0xFFFF,Rax);
                if(op.Table==0)
                {
                    Load("MdecCt",Rcx);Binary(Add,Rcx,Rax);Immediate(And,0xFFFF,Rax);
                    Load("Rbl",Rcx);Move(0x2000,Rdx);_a.ShiftByCl(Left,Rdx,Dword);
                    Immediate(Subtract,1,Rdx);Binary(And,Rdx,Rax);
                }
                Load("Rbp",Rcx);Shift(Left,12,Rcx);Binary(Add,Rcx,Rax);
                Immediate(And,0x7FFFF,Rax);Store("IoAddr",Rax);
                if(op.Mrd!=0)Set("NeedRead",1+op.Nofl);
                if(op.Mwt!=0)
                {
                    Set("NeedWrite",1);Load("ShifterOutput",Rax);
                    if(op.Nofl!=0)Shift(Right,8,Rax);else EmitPack();
                    Immediate(And,0xFFFF,Rax);Store("WriteData",Rax);
                }
                if(op.Adrl!=0)
                {
                    if(op.Shift==3) { Load("ShifterOutput",Rax);Shift(Right,12,Rax); }
                    else { Load("SignedInput",Rax);Shift(ArithmeticRight,16,Rax);Immediate(And,0xFFF,Rax); }
                    Store("AdrsReg",Rax);
                }
            }

            private void EmitPendingMemory()
            {
                Load("NeedRead",Rax);_a.Test(Rax,Rax,Dword);int write=Jump(Zero);
                Load("IoAddr",Rax);Load("RamWords",Rcx);Binary(Compare,Rcx,Rax);
                int outside=Jump(NoCarry);ReadIndexed("Ram",true);int loaded=Jump();
                Mark(outside);Move(0,Rax);Mark(loaded);
                Load("NeedRead",Rcx);Immediate(Compare,2,Rcx);int packed=Jump(NotZero);
                Shift(Left,8,Rax);int converted=Jump();Mark(packed);EmitUnpack();Mark(converted);
                Store("MrdValue",Rax);Set("NeedRead",0);int done=Jump();
                Mark(write);Load("NeedWrite",Rax);_a.Test(Rax,Rax,Dword);int noWrite=Jump(Zero);
                Load("IoAddr",Rax);Load("RamWords",Rcx);Binary(Compare,Rcx,Rax);int outsideWrite=Jump(NoCarry);
                Load("WriteData",Rcx);WriteIndexed("Ram",true);Mark(outsideWrite);Set("NeedWrite",0);
                Mark(noWrite);Mark(done);
            }

            // SCSP dspfloat_to_int, not AICA UNPACK. EAX is the unsigned 16-bit input.
            private void EmitUnpack()
            {
                _a.Move(Rax,Rdx,Dword);Immediate(And,0x8000,Rdx);Shift(Left,16,Rdx);Shift(ArithmeticRight,1,Rdx);
                _a.Move(Rax,Rcx,Dword);Shift(Right,11,Rcx);Immediate(And,15,Rcx);
                Immediate(And,0x7FF,Rax);Immediate(Compare,12,Rcx);int noLeading=Jump(NoCarry);
                Immediate(Or,0x800,Rax);Mark(noLeading);
                Shift(Left,19,Rax);Binary(Xor,Rdx,Rax);
                Immediate(Compare,11,Rcx);int exponentOk=Jump(BelowOrEqual);Move(11,Rcx);Mark(exponentOk);
                Immediate(Add,8,Rcx);_a.ShiftByCl(ArithmeticRight,Rax,Dword);Immediate(And,0xFFFFFF,Rax);
            }

            // SCSP int_to_dspfloat. The forced bit guarantees nonzero BSR input.
            private void EmitPack()
            {
                Shift(Left,8,Rax);_a.Move(Rax,Rdx,Dword);Shift(ArithmeticRight,31,Rdx);
                _a.Move(Rax,Rcx,Dword);Binary(Xor,Rdx,Rcx);Shift(Left,1,Rcx);Immediate(Or,1<<19,Rcx);
                _a.Append([0x0F,0xBD,0xC9]); // bsr ecx,ecx
                Move(31,Rdx);Binary(Subtract,Rcx,Rdx);Store("Exponent",Rdx);
                _a.Move(Rdx,Rcx,Dword);Immediate(Compare,12,Rcx);int notTwelve=Jump(NotZero);
                Immediate(Subtract,1,Rcx);Mark(notTwelve);
                Move(19,Rdx);Binary(Subtract,Rcx,Rdx);_a.Move(Rdx,Rcx,Dword);
                _a.ShiftByCl(ArithmeticRight,Rax,Dword);Immediate(And,0x87FF,Rax);
                Load("Exponent",Rcx);Shift(Left,11,Rcx);Binary(Or,Rcx,Rax);
            }
        }
    }
}
