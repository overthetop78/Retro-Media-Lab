using J = RetroMediaLab.Chips.Common.Dynarec.Jit;
using A = RetroMediaLab.Chips.CPU.Motorola.M68000.Common.M68000IrArithmetic;
using C = RetroMediaLab.Chips.CPU.Motorola.M68000.Common.M68000IrConstants;
using M = RetroMediaLab.Chips.CPU.Motorola.M68000.Execution.M68000InstructionMetadata;
using N = RetroMediaLab.Chips.CPU.Motorola.M68000.Execution.M68000JitConstants;

namespace RetroMediaLab.Chips.CPU.Motorola.M68000.Execution;

public sealed partial class Cpu68000<TBus> where TBus : class, ICpu68000Bus
{
    private sealed partial class PortableInstructionEmitter
    {
        private void EmitMovep()
        {
            int bits = _descriptor.HandlerWidth;
            J.Value address = EffectiveAddress(M.Form.Di, bits, x: false);
            if (_descriptor.First == M.Form.Re)
            {
                J.Value source = Read(DataX);
                for (int octet = 0; octet < bits / C.ByteBits; octet++)
                {
                    int shift = bits - (octet + 1) * C.ByteBits;
                    WriteMemory(Add(address, Const((uint)(octet * 2))),
                        And(ShiftRight(source, (uint)shift), C.ByteMask), C.ByteBits);
                }
                return;
            }

            RegisterReference destination = DataX;
            J.Value result = bits == C.WordBits
                ? And(Read(destination), ~C.WordMask) : Const(0);
            for (int octet = 0; octet < bits / C.ByteBits; octet++)
            {
                J.Value value = ReadMemory(Add(address, Const((uint)(octet * 2))), C.ByteBits);
                result = Or(result, ShiftLeft(value, (uint)(bits - (octet + 1) * C.ByteBits)));
            }
            Write(destination, result);
        }

        private void EmitMovem()
        {
            int bits = _descriptor.HandlerWidth;
            bool toRegisters = _descriptor.First == M.Form.Er;
            M.Form form = _descriptor.Second;
            bool decrement = !toRegisters && form == M.Form.Pd;
            bool increment = toRegisters && form == M.Form.Pi;
            bool pcRelative = form is M.Form.Pcdi or M.Form.Pcix;
            uint bytes = (uint)(bits / C.ByteBits);

            Scratch(N.Temporary.TransferMask, Immediate16());
            J.Value initialAddress = decrement || increment
                ? Read(AddressY) : EffectiveAddress(form, bits, x: false);
            Scratch(N.Temporary.TransferCursor, initialAddress);
            Scratch(N.Temporary.TransferCycles, Const(0));

            // Unrolled when building IR, never a managed loop in native execution.
            for (int bit = 0; bit < N.RegisterCount; bit++)
            {
                J.Value selected = NonZero(And(Scratch(N.Temporary.TransferMask), 1u << bit));
                _b.BeginIf(selected);
                J.Value cursor = Scratch(N.Temporary.TransferCursor);
                if (decrement) cursor = Sub(cursor, Const(bytes));
                RegisterReference register = FixedRegister(decrement ? N.RegisterCount - 1 - bit : bit);

                if (toRegisters)
                {
                    J.Value value = ReadMemory(cursor, bits, pcRelative);
                    if (bits == C.WordBits) value = A.SignExtend(_b, value, C.WordBits);
                    Write(register, value);
                }
                else if (decrement && bits == C.LongBits)
                {
                    // The second source read occurs after the low-word bus access.
                    WriteMemory(Add(cursor, Const(sizeof(ushort))),
                        And(Read(register), C.WordMask), C.WordBits);
                    WriteMemory(cursor, ShiftRight(Read(register), C.WordBits), C.WordBits);
                }
                else WriteMemory(cursor, Read(register, bits), bits);

                if (!decrement) cursor = Add(cursor, Const(bytes));
                Scratch(N.Temporary.TransferCursor, cursor);
                Scratch(N.Temporary.TransferCycles,
                    Add(Scratch(N.Temporary.TransferCycles), Const(bytes * 2)));
                _b.EndIf();
            }

            J.Value finalAddress = Scratch(N.Temporary.TransferCursor);
            if (decrement || increment) Write(AddressY, finalAddress);
            // Even PC-relative variants finish with an ordinary word read.
            if (toRegisters) _ = ReadMemory(finalAddress, C.WordBits);
            ChargeClocks(Scratch(N.Temporary.TransferCycles));
            if (bits == C.LongBits) SkipRefresh();
        }

        private bool TryEmitMultiple()
        {
            switch (_descriptor.Operation)
            {
                case M.Operation.Movep: EmitMovep(); return true;
                case M.Operation.Movem: EmitMovem(); return true;
                default: return false;
            }
        }
    }
}
