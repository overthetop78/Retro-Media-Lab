using System.Buffers.Binary;
using System.Diagnostics;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Runtime.Intrinsics.X86;
using RetroMediaLab.Chips.Common.Dynarec;

namespace RetroMediaLab.Chips.CPU.Hitachi.SH4;

using static Sh4BlockEndType;
using static Sh4ShilOperation;
using static X64.Register;
using static X64.Width;

#if !SH4_DYNAREC_NONE
internal sealed unsafe partial class Sh4X64BlockCompiler
{
    private void GenerateNegc(Sh4ShilOpcode op)
    {
        X64.Register rs2 = default;
        if (op.Source2.IsRegister)
        {
            rs2 = _allocator.MapRegister(op.Source2);
            if (_allocator.MapGeneral(op.Destination) == _allocator.MapGeneral(op.Source2))
            {
                Emitter.Move(rs2, Rcx, Dword);
                rs2 = Rcx;
            }
        }
        X64.Register rd = _allocator.MapRegister(op.Destination);
        if (op.Source1.IsImmediate)
            Move(rd, op.Source1.Immediate);
        else if (_allocator.MapGeneral(op.Destination) != _allocator.MapGeneral(op.Source1))
            Emitter.Move(_allocator.MapRegister(op.Source1), rd, Dword);
        Emitter.Unary(X64.Unary.Negate, rd, Qword);
        if (op.Source2.IsImmediate)
            Emitter.BinaryImmediate(X64.Arithmetic.Subtract, unchecked((int)op.Source2.Immediate), rd, Qword);
        else
            Emitter.Binary(X64.Arithmetic.Subtract, rs2, rd, Qword);
        X64.Register rd2 = _allocator.MapRegister(op.Destination2);
        Emitter.Move(rd, rd2, Qword);
        Emitter.Shift(X64.Shift.Right, 63, rd2, Qword);
    }

    private void GenerateSignedMultiply64(Sh4ShilOpcode op)
    {
        Emitter.MoveExtend(_allocator.MapRegister(op.Source1), Rax, Dword, Qword, true);
        if (op.Source2.IsRegister)
            Emitter.MoveExtend(_allocator.MapRegister(op.Source2), Rcx, Dword, Qword, true);
        else
            Emitter.MoveImmediate(unchecked((int)op.Source2.Immediate), Rcx, Qword);
        Emitter.Unary(X64.Unary.Multiply, Rcx, Qword);
        Emitter.Move(Rax, _allocator.MapRegister(op.Destination), Dword);
        Emitter.Shift(X64.Shift.Right, 32, Rax, Qword);
        Emitter.Move(Rax, _allocator.MapRegister(op.Destination2), Dword);
    }
}
#endif
