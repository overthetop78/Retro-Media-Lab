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
    private void GenerateFrswap(Sh4ShilOpcode op)
    {
        Address(Rax, ParameterAddress(op.Source1));
        Address(Rcx, ParameterAddress(op.Destination));
        if (Avx512F.IsSupported)
        {
            Emitter.LoadAlignedPackedSingle(0, Rax, 0, 512);
            Emitter.LoadAlignedPackedSingle(1, Rcx, 0, 512);
            Emitter.StoreAlignedPackedSingle(1, Rax, 0, 512);
            Emitter.StoreAlignedPackedSingle(0, Rcx, 0, 512);
        }
        else if (Avx.IsSupported)
        {
            Emitter.LoadAlignedPackedSingle(0, Rax, 0, 256);
            Emitter.LoadAlignedPackedSingle(1, Rcx, 0, 256);
            Emitter.StoreAlignedPackedSingle(1, Rax, 0, 256);
            Emitter.StoreAlignedPackedSingle(0, Rcx, 0, 256);
            Emitter.LoadAlignedPackedSingle(0, Rax, 32, 256);
            Emitter.LoadAlignedPackedSingle(1, Rcx, 32, 256);
            Emitter.StoreAlignedPackedSingle(1, Rax, 32, 256);
            Emitter.StoreAlignedPackedSingle(0, Rcx, 32, 256);
        }
        else
        {
            for (int index = 0; index < 4; index++)
            {
                Emitter.LoadAlignedPackedSingle(0, Rax, index * 16, 128);
                Emitter.LoadAlignedPackedSingle(1, Rcx, index * 16, 128);
                Emitter.StoreAlignedPackedSingle(1, Rax, index * 16, 128);
                Emitter.StoreAlignedPackedSingle(0, Rcx, index * 16, 128);
            }
        }
    }

    private void GenerateFmac(Sh4ShilOpcode op)
    {
        int rs1 = _allocator.MapXRegister(op.Source1);
        int rs2 = _allocator.MapXRegister(op.Source2);
        int rs3 = _allocator.MapXRegister(op.Source3);
        int rd = _allocator.MapXRegister(op.Destination);
        if (rd == rs2)
        {
            MoveScalar(1, rs2);
            rs2 = 1;
        }
        if (rd == rs3)
        {
            MoveScalar(2, rs3);
            rs3 = 2;
        }
        if (op.Source1.IsImmediate)
        {
            Move(Rax, op.Source1.Immediate);
            MoveGeneralToFloat(rd, Rax);
        }
        else if (rd != rs1)
            MoveScalar(rd, rs1);
        if (Fma.IsSupported && !Sh4Configuration.RollbackEnabled)
            Emitter.FusedMultiplyAdd231ScalarSingle(rd, rs2, rs3);
        else
        {
            MoveScalar(0, rs2);
            EmitSseRegister(0xF3, 0x59, 0, rs3);
            EmitSseRegister(0xF3, 0x58, rd, 0);
        }
    }
}
#endif
