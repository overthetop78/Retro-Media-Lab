using Dynarec = RetroMediaLab.Chips.Common.Dynarec.Dynarec;
using M68000Constants = RetroMediaLab.Chips.CPU.Motorola.M68000.Common.M68000CompilationConstants;
using M68000NativeConstants = RetroMediaLab.Chips.CPU.Motorola.M68000.Execution.M68000NativeConstants;

namespace RetroMediaLab.Chips.CPU.Motorola.M68000.Execution;

public sealed partial class Cpu68000<TBus> where TBus : class, ICpu68000Bus
{
    private sealed partial class PortableInstructionEmitter
    {
        private Dynarec.Value Immediate16() => ReadExtension(wide: false);
        private Dynarec.Value Immediate32() => ReadExtension(wide: true);

        private Dynarec.Value ConditionalImmediate16(Dynarec.Value taken)
        {
            if (_cpu._bus is not ICpu68000VersionedCodeBus)
                return CallValue(M68000NativeConstants.Helper.ConditionalImmediate16, taken);

            Scratch(M68000NativeConstants.Temporary.Extension, Const(0));
            BeginIf(taken);
            EmitExtension(wide: false);
            EndIf();
            return Scratch(M68000NativeConstants.Temporary.Extension);
        }

        private Dynarec.Value ReadExtension(bool wide)
        {
            if (_cpu._bus is not ICpu68000VersionedCodeBus)
                return CallValue(wide ? M68000NativeConstants.Helper.Immediate32 : M68000NativeConstants.Helper.Immediate16);
            EmitExtension(wide);
            return Scratch(M68000NativeConstants.Temporary.Extension);
        }

        private void EmitExtension(bool wide)
        {
            var service = wide ? M68000NativeConstants.Helper.Immediate32 : M68000NativeConstants.Helper.Immediate16;

            // A stale prefetch queue must be refilled by the bus before consuming it.
            var pc = Pc;
            var unavailable = Or(And(pc, 1), Equal(Scratch(M68000NativeConstants.Temporary.WindowReady), 0));
            if (_cpu._prefetch) unavailable = Or(unavailable, Xor(pc, Load(M68000NativeConstants.PrefetchAddress)));
            int direct = _b.CreateBlock();
            int refill = _b.CreateBlock();
            int done = _b.CreateBlock();
            _b.Branch(NonZero(unavailable), refill, direct);
            _b.SelectBlock(refill);
            Scratch(M68000NativeConstants.Temporary.Extension, CallValue(service));
            _b.Jump(done);

            _b.SelectBlock(direct);
            Dynarec.Value value;
            if (_cpu._prefetch)
            {
                value = Load(M68000NativeConstants.PrefetchData);
                if (wide)
                {
                    var second = Add(pc, Const(sizeof(ushort)));
                    SetPc(second);
                    value = Or(ShiftLeft(value, M68000Constants.WordBits), ReadMappedWord(second));
                }
                var next = Add(Pc, Const(sizeof(ushort)));
                SetPc(next);
                Store(M68000NativeConstants.PrefetchAddress, next);
                Store(M68000NativeConstants.PrefetchData, wide ? ReadEvenWord(next, mapped: true) : ReadMappedWord(next));
            }
            else
            {
                // Both words of a long observe the advanced PC. The first read
                // can switch banks before the second one.
                SetPc(Add(pc, Const(wide ? (uint)sizeof(uint) : sizeof(ushort))));
                value = ReadMappedWord(pc);
                if (wide) value = Or(ShiftLeft(value, M68000Constants.WordBits),
                    ReadEvenWord(Add(pc, Const(sizeof(ushort))), mapped: true));
            }
            Scratch(M68000NativeConstants.Temporary.Extension, value);
            _b.Jump(done);
            _b.SelectBlock(done);
        }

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
