using J = RetroMediaLab.Chips.Common.Dynarec.Jit;
using C = RetroMediaLab.Chips.CPU.Motorola.M68000.Common.M68000IrConstants;
using N = RetroMediaLab.Chips.CPU.Motorola.M68000.Execution.M68000JitConstants;

namespace RetroMediaLab.Chips.CPU.Motorola.M68000.Execution;

public sealed partial class Cpu68000<TBus> where TBus : class, ICpu68000Bus
{
    private sealed partial class PortableInstructionEmitter
    {
        private J.Value GuestPointer(J.Value address, bool octet)
        {
            J.Value masked = And(address, N.GuestAddressMask);
            if (octet) masked = Xor(masked, Const(1));
            return _b.Unary(J.IrOp.ZeroExtend, masked, J.IrType.I64);
        }
        private static J.Access GuestAccess(ulong space, int bytes)
            => new(space, bytes, 1, J.ByteOrder.Little, false);
        private J.Value ReadEvenWord(J.Value address, bool mapped)
            => _b.Read(GuestPointer(address, octet: false), J.IrType.I32,
                GuestAccess(mapped ? N.MappedReadSpace : N.DataReadSpace, sizeof(ushort)));
        private void WriteEvenWord(J.Value address, J.Value value)
            => _b.Write(GuestPointer(address, octet: false), value,
                GuestAccess(N.DataWriteSpace, sizeof(ushort)));

        private J.Value ReadMemory(J.Value address, int bits, bool pcRelative = false)
        {
            if (bits == C.ByteBits)
                return pcRelative
                    ? CallValue(N.Helper.ReadPcRelative8, address)
                    : _b.Read(GuestPointer(address, octet: true), J.IrType.I32,
                        GuestAccess(N.DataReadSpace, sizeof(byte)));
            if (bits is not (C.WordBits or C.LongBits))
                throw new ArgumentOutOfRangeException(nameof(bits));

            J.Value odd = NonZero(And(address, 1));
            _b.BeginIf(odd);
            N.Helper helper = pcRelative
                ? bits == C.WordBits ? N.Helper.ReadPcRelative16 : N.Helper.ReadPcRelative32
                : bits == C.WordBits ? N.Helper.Read16 : N.Helper.Read32;
            Scratch(N.Temporary.MemoryValue, CallValue(helper, address));
            _b.EndIf();
            _b.BeginIf(Equal(odd, 0));
            J.Value value = ReadEvenWord(address, pcRelative);
            if (bits == C.LongBits)
            {
                J.Value low = ReadEvenWord(Add(address, Const(sizeof(ushort))), pcRelative);
                value = Or(ShiftLeft(value, C.WordBits), low);
            }
            Scratch(N.Temporary.MemoryValue, value);
            _b.EndIf();
            return Scratch(N.Temporary.MemoryValue);
        }

        private void WriteMemory(J.Value address, J.Value value, int bits)
        {
            if (bits == C.ByteBits)
            {
                _b.Write(GuestPointer(address, octet: true), value,
                    GuestAccess(N.DataWriteSpace, sizeof(byte)));
                return;
            }
            if (bits is not (C.WordBits or C.LongBits))
                throw new ArgumentOutOfRangeException(nameof(bits));
            J.Value odd = NonZero(And(address, 1));
            _b.BeginIf(odd);
            Call(bits == C.WordBits ? N.Helper.Write16 : N.Helper.Write32, address, value);
            _b.EndIf();
            _b.BeginIf(Equal(odd, 0));
            if (bits == C.LongBits)
            {
                WriteEvenWord(address, ShiftRight(value, C.WordBits));
                WriteEvenWord(Add(address, Const(sizeof(ushort))), And(value, C.WordMask));
            }
            else WriteEvenWord(address, value);
            _b.EndIf();
        }
    }
}
