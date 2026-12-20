using Dynarec = RetroMediaLab.Chips.Common.Dynarec.Dynarec;
using M68000Constants = RetroMediaLab.Chips.CPU.Motorola.M68000.Common.M68000CompilationConstants;
using M68000NativeConstants = RetroMediaLab.Chips.CPU.Motorola.M68000.Execution.M68000NativeConstants;

namespace RetroMediaLab.Chips.CPU.Motorola.M68000.Execution;

public sealed partial class Cpu68000<TBus> where TBus : class, ICpu68000Bus
{
    private sealed partial class PortableInstructionEmitter
    {
        private Dynarec.Value GuestPointer(Dynarec.Value address, bool octet)
        {
            Dynarec.Value masked = And(address, M68000NativeConstants.GuestAddressMask);
            if (octet) masked = Xor(masked, Const(1));
            return Unary(Dynarec.IrOp.ZeroExtend, masked, Dynarec.DataType.I64);
        }
        private static Dynarec.MemoryAccess GuestAccess(ulong space, int bytes)
        {
            if (bytes is not (sizeof(byte) or sizeof(ushort)))
                throw new ArgumentOutOfRangeException(nameof(bytes));
            bool mapped = space == M68000NativeConstants.MappedReadSpace;
            M68000NativeConstants.Helper read = mapped
                ? bytes == sizeof(byte) ? M68000NativeConstants.Helper.MemoryReadPc8 : M68000NativeConstants.Helper.MemoryReadPc16
                : bytes == sizeof(byte) ? M68000NativeConstants.Helper.MemoryRead8 : M68000NativeConstants.Helper.MemoryRead16;
            return new(space, bytes, 1, false, false, (int)read,
                (int)(bytes == sizeof(byte) ? M68000NativeConstants.Helper.MemoryWrite8 : M68000NativeConstants.Helper.MemoryWrite16));
        }
        private Dynarec.Value ReadEvenWord(Dynarec.Value address, bool mapped)
            => ReadNativeMemory(GuestPointer(address, octet: false), Dynarec.DataType.I32,
                GuestAccess(mapped ? M68000NativeConstants.MappedReadSpace : M68000NativeConstants.DataReadSpace, sizeof(ushort)));
        private void WriteEvenWord(Dynarec.Value address, Dynarec.Value value)
            => WriteNativeMemory(GuestPointer(address, octet: false), value,
                GuestAccess(M68000NativeConstants.DataWriteSpace, sizeof(ushort)));

        private Dynarec.Value ReadMemory(Dynarec.Value address, int bits, bool pcRelative = false)
        {
            if (bits == M68000Constants.ByteBits)
                return pcRelative
                    ? CallValue(M68000NativeConstants.Helper.ReadPcRelative8, address)
                    : ReadNativeMemory(GuestPointer(address, octet: true), Dynarec.DataType.I32,
                        GuestAccess(M68000NativeConstants.DataReadSpace, sizeof(byte)));
            if (bits is not (M68000Constants.WordBits or M68000Constants.LongBits))
                throw new ArgumentOutOfRangeException(nameof(bits));

            Dynarec.Value odd = NonZero(And(address, 1));
            BeginIf(odd);
            M68000NativeConstants.Helper helper = pcRelative
                ? bits == M68000Constants.WordBits ? M68000NativeConstants.Helper.ReadPcRelative16 : M68000NativeConstants.Helper.ReadPcRelative32
                : bits == M68000Constants.WordBits ? M68000NativeConstants.Helper.Read16 : M68000NativeConstants.Helper.Read32;
            Scratch(M68000NativeConstants.Temporary.MemoryValue, CallValue(helper, address));
            EndIf();
            BeginIf(Equal(odd, 0));
            Dynarec.Value value = ReadEvenWord(address, pcRelative);
            if (bits == M68000Constants.LongBits)
            {
                Dynarec.Value low = ReadEvenWord(Add(address, Const(sizeof(ushort))), pcRelative);
                value = Or(ShiftLeft(value, M68000Constants.WordBits), low);
            }
            Scratch(M68000NativeConstants.Temporary.MemoryValue, value);
            EndIf();
            return Scratch(M68000NativeConstants.Temporary.MemoryValue);
        }

        private void WriteMemory(Dynarec.Value address, Dynarec.Value value, int bits)
        {
            if (bits == M68000Constants.ByteBits)
            {
                WriteNativeMemory(GuestPointer(address, octet: true), value,
                    GuestAccess(M68000NativeConstants.DataWriteSpace, sizeof(byte)));
                return;
            }
            if (bits is not (M68000Constants.WordBits or M68000Constants.LongBits))
                throw new ArgumentOutOfRangeException(nameof(bits));
            Dynarec.Value odd = NonZero(And(address, 1));
            BeginIf(odd);
            Call(bits == M68000Constants.WordBits ? M68000NativeConstants.Helper.Write16 : M68000NativeConstants.Helper.Write32, address, value);
            EndIf();
            BeginIf(Equal(odd, 0));
            if (bits == M68000Constants.LongBits)
            {
                WriteEvenWord(address, ShiftRight(value, M68000Constants.WordBits));
                WriteEvenWord(Add(address, Const(sizeof(ushort))), And(value, M68000Constants.WordMask));
            }
            else WriteEvenWord(address, value);
            EndIf();
        }
    }
}
