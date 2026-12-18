using J = RetroMediaLab.Chips.Common.Dynarec.Jit;
using A = RetroMediaLab.Chips.CPU.Motorola.M68000.Common.M68000IrArithmetic;
using C = RetroMediaLab.Chips.CPU.Motorola.M68000.Common.M68000IrConstants;
using N = RetroMediaLab.Chips.CPU.Motorola.M68000.C68kJitConstants;

namespace RetroMediaLab.Chips.CPU.Motorola.M68000;

internal sealed partial class C68k
{
    private sealed partial class PortableInstructionEmitter
    {
        private bool TryEmitMultiple()
        {
            if ((_tag & N.MultipleMask) != N.MultipleTag || SourceMode == 0) return false;
            bool reading = (_tag & N.MultipleReadMask) != 0;
            bool decrement = SourceMode == 4;
            bool postincrement = SourceMode == 3;
            int bits = (_tag & N.MultipleLongMask) != 0 ? C.LongBits : C.WordBits;
            uint bytes = (uint)(bits / C.ByteBits);
            J.Value mask = Immediate(C.WordBits);
            J.Value address = decrement || postincrement
                ? ReadRegister(true, SourceRegister)
                : ResolveOperand(SourceMode, SourceRegister, bits).Address;
            J.Value initialAddress = address;
            PreIo();
            // Unrolled when building IR, not a managed loop during execution.
            for (int bit = 0; bit < N.RegisterCount * 2; bit++)
            {
                int register = decrement ? N.RegisterCount * 2 - 1 - bit : bit;
                bool addressBank = register >= N.RegisterCount;
                int index = register % N.RegisterCount;
                J.Value selected = NonZero(And(mask, 1u << bit));
                J.Value transferAddress = decrement ? Sub(address, U(bytes)) : address;
                _b.BeginIf(selected);
                if (reading)
                {
                    J.Value value = ReadMemory(transferAddress, bits);
                    if (bits == C.WordBits) value = A.SignExtend(_b, value, bits);
                    WriteRegister(addressBank, index, value);
                }
                else
                {
                    // Read at this transfer, after all preceding bus callbacks.
                    J.Value value = ReadRegister(addressBank, index);
                    if (bits == C.WordBits) value = And(value, C.WordMask);
                    WriteMemory(transferAddress, value, bits, decrementOrder: decrement);
                }
                _b.EndIf();
                J.Value nextAddress = decrement ? transferAddress : Add(address, U(bytes));
                address = _b.Choose(selected, nextAddress, address);
            }
            if (decrement || postincrement) WriteRegister(true, SourceRegister, address);
            PostIo();
            J.Value transferred = decrement ? Sub(initialAddress, address) : Sub(address, initialAddress);
            Store(N.Word.ExecutionCycles,
                Sub(Cycles, B(J.IrOp.Multiply, transferred, U(N.MultipleCyclesPerByte))));
            Ret();
            return true;
        }
    }
}
