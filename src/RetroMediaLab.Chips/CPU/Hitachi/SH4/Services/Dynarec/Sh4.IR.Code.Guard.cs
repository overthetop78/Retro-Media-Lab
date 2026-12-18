using System.Buffers.Binary;
using J = RetroMediaLab.Chips.Common.Dynarec.Jit;
using N = RetroMediaLab.Chips.CPU.Hitachi.SH4.Sh4PortableConstants;

namespace RetroMediaLab.Chips.CPU.Hitachi.SH4;

internal sealed partial class Sh4PortableEmitter
{
    private void CheckCapturedCode(uint address, ReadOnlySpan<byte> raw)
    {
        J.Value changed = U(0);
        int offset = 0;
        while (offset < raw.Length)
        {
            uint current = checked(address + (uint)offset);
            int remaining = raw.Length - offset;
            int bytes = (current & 7) == 0 && remaining >= 8 ? 8
                : (current & 3) == 0 && remaining >= 4 ? 4
                : remaining >= 2 ? 2 : 1;
            J.IrType type = bytes == sizeof(ulong) ? J.IrType.I64 : J.IrType.I32;
            J.Value actual = _b.Read(_b.Constant((ulong)current), type,
                new J.Access(N.CodeSpace, bytes, bytes, J.ByteOrder.Little, false));
            ulong expected = bytes switch
            {
                8 => BinaryPrimitives.ReadUInt64LittleEndian(raw[offset..]),
                4 => BinaryPrimitives.ReadUInt32LittleEndian(raw[offset..]),
                2 => BinaryPrimitives.ReadUInt16LittleEndian(raw[offset..]),
                _ => raw[offset]
            };
            J.Value identity = bytes == sizeof(ulong) ? _b.Constant(expected) : U((uint)expected);
            J.Value equal = _b.Binary(J.IrOp.Equal, actual, identity, J.IrType.I32);
            changed = Or(changed, Zero(equal));
            offset += bytes;
        }
        _b.BeginIf(changed);
        Call(N.Helper.InvalidateCode);
        _b.Guard(U(1), Destination(U(unchecked((uint)_key.Pc))), J.Exit.CodeChanged, 0);
        _b.EndIf();
    }
}
