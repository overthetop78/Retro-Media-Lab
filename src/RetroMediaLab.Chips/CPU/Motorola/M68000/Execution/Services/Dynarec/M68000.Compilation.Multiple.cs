using Dynarec = RetroMediaLab.Chips.Common.Dynarec.Dynarec;
using M68000Arithmetic = RetroMediaLab.Chips.CPU.Motorola.M68000.Common.M68000CompilationArithmetic;
using M68000Constants = RetroMediaLab.Chips.CPU.Motorola.M68000.Common.M68000CompilationConstants;
using M68000Metadata = RetroMediaLab.Chips.CPU.Motorola.M68000.Execution.M68000InstructionMetadata;
using M68000NativeConstants = RetroMediaLab.Chips.CPU.Motorola.M68000.Execution.M68000NativeConstants;

namespace RetroMediaLab.Chips.CPU.Motorola.M68000.Execution;

public sealed partial class Cpu68000<TBus> where TBus : class, ICpu68000Bus
{
    private sealed partial class PortableInstructionEmitter
    {
        private void EmitMovep()
        {
            int bits = _descriptor.HandlerWidth;
            Dynarec.Value address = EffectiveAddress(M68000Metadata.Form.Di, bits, x: false);
            if (_descriptor.First == M68000Metadata.Form.Re)
            {
                Dynarec.Value source = Read(DataX);
                for (int octet = 0; octet < bits / M68000Constants.ByteBits; octet++)
                {
                    int shift = bits - (octet + 1) * M68000Constants.ByteBits;
                    WriteMemory(Add(address, Const((uint)(octet * 2))),
                        And(ShiftRight(source, (uint)shift), M68000Constants.ByteMask), M68000Constants.ByteBits);
                }
                return;
            }

            RegisterReference destination = DataX;
            Dynarec.Value result = bits == M68000Constants.WordBits
                ? And(Read(destination), ~M68000Constants.WordMask) : Const(0);
            for (int octet = 0; octet < bits / M68000Constants.ByteBits; octet++)
            {
                Dynarec.Value value = ReadMemory(Add(address, Const((uint)(octet * 2))), M68000Constants.ByteBits);
                result = Or(result, ShiftLeft(value, (uint)(bits - (octet + 1) * M68000Constants.ByteBits)));
            }
            Write(destination, result);
        }

        private void EmitMovem()
        {
            int bits = _descriptor.HandlerWidth;
            bool toRegisters = _descriptor.First == M68000Metadata.Form.Er;
            M68000Metadata.Form form = _descriptor.Second;
            bool decrement = !toRegisters && form == M68000Metadata.Form.Pd;
            bool increment = toRegisters && form == M68000Metadata.Form.Pi;
            bool pcRelative = form is M68000Metadata.Form.Pcdi or M68000Metadata.Form.Pcix;
            uint bytes = (uint)(bits / M68000Constants.ByteBits);

            Scratch(M68000NativeConstants.Temporary.TransferMask, Immediate16());
            Dynarec.Value initialAddress = decrement || increment
                ? Read(AddressY) : EffectiveAddress(form, bits, x: false);
            Scratch(M68000NativeConstants.Temporary.TransferCursor, initialAddress);
            Scratch(M68000NativeConstants.Temporary.TransferCycles, Const(0));

            // Unrolled when building IR, never a managed loop in native execution.
            for (int bit = 0; bit < M68000NativeConstants.RegisterCount; bit++)
            {
                Dynarec.Value selected = NonZero(And(Scratch(M68000NativeConstants.Temporary.TransferMask), 1u << bit));
                BeginIf(selected);
                Dynarec.Value cursor = Scratch(M68000NativeConstants.Temporary.TransferCursor);
                if (decrement) cursor = Sub(cursor, Const(bytes));
                RegisterReference register = FixedRegister(decrement ? M68000NativeConstants.RegisterCount - 1 - bit : bit);

                if (toRegisters)
                {
                    Dynarec.Value value = ReadMemory(cursor, bits, pcRelative);
                    if (bits == M68000Constants.WordBits) value = M68000Arithmetic.SignExtend(_b, value, M68000Constants.WordBits);
                    Write(register, value);
                }
                else if (decrement && bits == M68000Constants.LongBits)
                {
                    // The second source read occurs after the low-word bus access.
                    WriteMemory(Add(cursor, Const(sizeof(ushort))),
                        And(Read(register), M68000Constants.WordMask), M68000Constants.WordBits);
                    WriteMemory(cursor, ShiftRight(Read(register), M68000Constants.WordBits), M68000Constants.WordBits);
                }
                else WriteMemory(cursor, Read(register, bits), bits);

                if (!decrement) cursor = Add(cursor, Const(bytes));
                Scratch(M68000NativeConstants.Temporary.TransferCursor, cursor);
                Scratch(M68000NativeConstants.Temporary.TransferCycles,
                    Add(Scratch(M68000NativeConstants.Temporary.TransferCycles), Const(bytes * 2)));
                EndIf();
            }

            Dynarec.Value finalAddress = Scratch(M68000NativeConstants.Temporary.TransferCursor);
            if (decrement || increment) Write(AddressY, finalAddress);
            // Even PC-relative variants finish with an ordinary word read.
            if (toRegisters) _ = ReadMemory(finalAddress, M68000Constants.WordBits);
            ChargeClocks(Scratch(M68000NativeConstants.Temporary.TransferCycles));
            if (bits == M68000Constants.LongBits) SkipRefresh();
        }

        private bool TryEmitMultiple()
        {
            switch (_descriptor.Operation)
            {
                case M68000Metadata.Operation.Movep: EmitMovep(); return true;
                case M68000Metadata.Operation.Movem: EmitMovem(); return true;
                default: return false;
            }
        }
    }
}
