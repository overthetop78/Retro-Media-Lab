using System.Buffers.Binary;
using System.Diagnostics;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Runtime.Intrinsics.X86;
using RetroMediaLab.Chips.Common.Compilation.X64;

namespace RetroMediaLab.Chips.CPU.Hitachi.SH4;

using static Sh4BlockEndType;
using static Sh4ShilOperation;
using static X64Register;
using static X64Width;

#if !SH4_DYNAREC_NONE
internal sealed unsafe partial class Sh4X64BlockCompiler
{
    private void GenerateNegc(Sh4ShilOpcode op)
    {
        X64Register rs2 = default;
        if (op.Source2.IsRegister)
        {
            rs2 = _allocator.MapRegister(op.Source2);
            if (_allocator.MapGeneral(op.Destination) == _allocator.MapGeneral(op.Source2))
            {
                Emitter.Move(rs2, Rcx, Dword);
                rs2 = Rcx;
            }
        }
        X64Register rd = _allocator.MapRegister(op.Destination);
        if (op.Source1.IsImmediate)
            Move(rd, op.Source1.Immediate);
        else if (_allocator.MapGeneral(op.Destination) != _allocator.MapGeneral(op.Source1))
            Emitter.Move(_allocator.MapRegister(op.Source1), rd, Dword);
        Emitter.Unary(X64Unary.Negate, rd, Qword);
        if (op.Source2.IsImmediate)
            Emitter.BinaryImmediate(X64Arithmetic.Subtract, unchecked((int)op.Source2.Immediate), rd, Qword);
        else
            Emitter.Binary(X64Arithmetic.Subtract, rs2, rd, Qword);
        X64Register rd2 = _allocator.MapRegister(op.Destination2);
        Emitter.Move(rd, rd2, Qword);
        Emitter.Shift(X64Shift.Right, 63, rd2, Qword);
    }

    private void GenerateSignedMultiply64(Sh4ShilOpcode op)
    {
        Emitter.MoveExtend(_allocator.MapRegister(op.Source1), Rax, Dword, Qword, true);
        if (op.Source2.IsRegister)
            Emitter.MoveExtend(_allocator.MapRegister(op.Source2), Rcx, Dword, Qword, true);
        else
            Emitter.MoveImmediate(unchecked((int)op.Source2.Immediate), Rcx, Qword);
        Emitter.Unary(X64Unary.Multiply, Rcx, Qword);
        Emitter.Move(Rax, _allocator.MapRegister(op.Destination), Dword);
        Emitter.Shift(X64Shift.Right, 32, Rax, Qword);
        Emitter.Move(Rax, _allocator.MapRegister(op.Destination2), Dword);
    }
}
#endif
