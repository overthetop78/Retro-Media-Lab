using System.Buffers.Binary;
using Dynarec = RetroMediaLab.Chips.Common.Dynarec.Dynarec;
using Sh4CompilationConstants = RetroMediaLab.Chips.CPU.Hitachi.SH4.Sh4CompilationConstants;

namespace RetroMediaLab.Chips.CPU.Hitachi.SH4;

internal sealed partial class Sh4PortableEmitter
{
    private void CheckCapturedCode(uint address, ReadOnlySpan<byte> raw)
    {
        Dynarec.Value changed = U(0);
        int offset = 0;
        while (offset < raw.Length)
        {
            uint current = checked(address + (uint)offset);
            int remaining = raw.Length - offset;
            int bytes = (current & 7) == 0 && remaining >= 8 ? 8
                : (current & 3) == 0 && remaining >= 4 ? 4
                : remaining >= 2 ? 2 : 1;
            Dynarec.DataType type = bytes == sizeof(ulong) ? Dynarec.DataType.I64 : Dynarec.DataType.I32;
            Sh4CompilationConstants.Helper read = bytes switch
            {
                1 => Sh4CompilationConstants.Helper.CodeRead8,
                2 => Sh4CompilationConstants.Helper.CodeRead16,
                4 => Sh4CompilationConstants.Helper.CodeRead32,
                _ => Sh4CompilationConstants.Helper.CodeRead64
            };
            Dynarec.Value actual = ReadNativeMemory(Constant((ulong)current), type,
                new Dynarec.MemoryAccess(Sh4CompilationConstants.CodeSpace, bytes, bytes,
                    false, false, (int)read));
            ulong expected = bytes switch
            {
                8 => BinaryPrimitives.ReadUInt64LittleEndian(raw[offset..]),
                4 => BinaryPrimitives.ReadUInt32LittleEndian(raw[offset..]),
                2 => BinaryPrimitives.ReadUInt16LittleEndian(raw[offset..]),
                _ => raw[offset]
            };
            Dynarec.Value identity = bytes == sizeof(ulong) ? Constant(expected) : U((uint)expected);
            Dynarec.Value equal = EmitBinary(Dynarec.IrOp.Equal, actual, identity, Dynarec.DataType.I32);
            changed = Or(changed, Zero(equal));
            offset += bytes;
        }
        BeginIf(changed);
        Call(Sh4CompilationConstants.Helper.InvalidateCode);
        Guard(U(1), Destination(U(unchecked((uint)_key.Pc))), Dynarec.ExitReason.Invalidated, 0);
        EndIf();
    }
}
