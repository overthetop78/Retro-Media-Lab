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
    private void CheckBlock(bool forceChecks, Sh4RuntimeBlockInfo block)
    {
        if (Context.Mmu.Enabled || forceChecks)
            Move(CallRegisters[0], block.Address);
        nuint failure = (nuint)(delegate* unmanaged<uint, void>)&Sh4X64Recompiler.BlockCheckFailed;
        if (Context.Mmu.Enabled)
        {
            Address(Rax, Context.NativeAddress + Sh4ContextLayout.Pc);
            Emitter.BinaryMemoryImmediate(X64.Arithmetic.Compare, unchecked((int)block.VirtualAddress), Rax, 0, Dword);
            Emitter.JumpRelativeAddress(ExecutableStart, failure, X64.Condition.NotZero);
        }
        if (!forceChecks)
            return;

        int size = (int)block.GuestCodeSize;
        uint sourceAddress = block.Address;
        int vectorWidth = Avx512F.IsSupported && size >= 64 ? 64
            : Avx2.IsSupported && size >= 32 ? 32
            : Sse2.IsSupported && size >= 16 ? 16
            : 0;
        if (vectorWidth != 0 && MemoryPointer(sourceAddress, size) is var code && code != null)
        {
            int vectorBytes = size - size % vectorWidth;
            int skipSnapshot = Emitter.ReserveJump();
            int snapshot = Emitter.Position;
            Emitter.Append(new ReadOnlySpan<byte>(code, vectorBytes));
            Emitter.PatchJump(skipSnapshot, Emitter.Position);

            for (int offset = 0; offset < vectorBytes; offset += vectorWidth)
            {
                Address(Rax, (nuint)(code + offset));
                CompareBlockVector(vectorWidth, snapshot + offset, failure);
            }
            size -= vectorBytes;
            if (size == 0)
                return;
            sourceAddress += (uint)vectorBytes;
        }

        byte* pointer = MemoryPointer(sourceAddress, size > 8 ? 8 : size);
        if (pointer != null)
        {
            while (size > 0)
            {
                nuint address = (nuint)pointer;
                Address(Rax, address);
                if (size >= 8 && (address & 7) == 0)
                {
                    Emitter.MoveImmediate(unchecked((long)*(ulong*)pointer), Rdx, Qword);
                    Emitter.BinaryStore(X64.Arithmetic.Compare, Rdx, Rax, 0, Qword);
                    size -= 8;
                    sourceAddress += 8;
                }
                else if (size >= 4 && (address & 3) == 0)
                {
                    Move(Rdx, *(uint*)pointer);
                    Emitter.BinaryStore(X64.Arithmetic.Compare, Rdx, Rax, 0, Dword);
                    size -= 4;
                    sourceAddress += 4;
                }
                else
                {
                    Move(Rdx, *(ushort*)pointer);
                    Emitter.BinaryStore(X64.Arithmetic.Compare, Rdx, Rax, 0, Word);
                    size -= 2;
                    sourceAddress += 2;
                }
                Emitter.JumpRelativeAddress(ExecutableStart, failure, X64.Condition.NotZero);
                pointer = MemoryPointer(sourceAddress, size > 8 ? 8 : size);
            }
        }
    }

    private void CompareBlockVector(int width, int snapshotOffset, nuint failure)
    {
        Emitter.Append(width switch
        {
            64 => [0x62, 0xf1, 0xfe, 0x48, 0x6f, 0x05], // vmovdqu64 zmm0, [rip+disp32]
            32 => [0xc5, 0xfe, 0x6f, 0x05], // vmovdqu ymm0, [rip+disp32]
            _ => [0xf3, 0x0f, 0x6f, 0x05], // movdqu xmm0, [rip+disp32]
        });
        Span<byte> displacement = stackalloc byte[sizeof(int)];
        BinaryPrimitives.WriteInt32LittleEndian(displacement, snapshotOffset - Emitter.Position - displacement.Length);
        Emitter.Append(displacement);

        switch (width)
        {
            case 64:
                Emitter.Append([0x62, 0xf1, 0x7d, 0x48, 0x76, 0x08]); // vpcmpeqd k1, zmm0, [rax]
                Emitter.Append([0xc5, 0xf8, 0x98, 0xc9]); // kortestw k1, k1
                Emitter.Append([0xc5, 0xf8, 0x77]); // vzeroupper
                Emitter.JumpRelativeAddress(ExecutableStart, failure, X64.Condition.NoCarry);
                return;
            case 32:
                Emitter.Append([0xc5, 0xfd, 0x74, 0x00]); // vpcmpeqb ymm0, ymm0, [rax]
                Emitter.Append([0xc5, 0xfd, 0xd7, 0xd0]); // vpmovmskb edx, ymm0
                Emitter.Append([0xc5, 0xf8, 0x77]); // vzeroupper
                Emitter.BinaryImmediate(X64.Arithmetic.Compare, -1, Rdx, Dword);
                break;
            default:
                Emitter.Append([0xf3, 0x0f, 0x6f, 0x08]); // movdqu xmm1, [rax]
                Emitter.Append([0x66, 0x0f, 0x74, 0xc1]); // pcmpeqb xmm0, xmm1
                Emitter.Append([0x66, 0x0f, 0xd7, 0xd0]); // pmovmskb edx, xmm0
                Emitter.BinaryImmediate(X64.Arithmetic.Compare, ushort.MaxValue, Rdx, Dword);
                break;
        }
        Emitter.JumpRelativeAddress(ExecutableStart, failure, X64.Condition.NotZero);
    }
}
#endif
