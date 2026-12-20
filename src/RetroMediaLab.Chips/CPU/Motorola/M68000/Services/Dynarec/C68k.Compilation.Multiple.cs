using Dynarec = RetroMediaLab.Chips.Common.Dynarec.Dynarec;
using M68000Arithmetic = RetroMediaLab.Chips.CPU.Motorola.M68000.Common.M68000CompilationArithmetic;
using M68000Constants = RetroMediaLab.Chips.CPU.Motorola.M68000.Common.M68000CompilationConstants;
using C68kConstants = RetroMediaLab.Chips.CPU.Motorola.M68000.C68kCompilationConstants;

namespace RetroMediaLab.Chips.CPU.Motorola.M68000;

internal sealed partial class C68k
{
    private sealed partial class PortableInstructionEmitter
    {
        private bool TryEmitMultiple()
        {
            if ((_tag & C68kConstants.MultipleMask) != C68kConstants.MultipleTag || SourceMode == 0) return false;
            bool reading = (_tag & C68kConstants.MultipleReadMask) != 0;
            bool decrement = SourceMode == 4;
            bool postincrement = SourceMode == 3;
            int bits = (_tag & C68kConstants.MultipleLongMask) != 0 ? M68000Constants.LongBits : M68000Constants.WordBits;
            uint bytes = (uint)(bits / M68000Constants.ByteBits);
            Dynarec.Value mask = Immediate(M68000Constants.WordBits);
            Dynarec.Value address = decrement || postincrement
                ? ReadRegister(true, SourceRegister)
                : ResolveOperand(SourceMode, SourceRegister, bits).Address;
            Dynarec.Value initialAddress = address;
            PreIo();
            // Unrolled when building IR, not a managed loop during execution.
            for (int bit = 0; bit < C68kConstants.RegisterCount * 2; bit++)
            {
                int register = decrement ? C68kConstants.RegisterCount * 2 - 1 - bit : bit;
                bool addressBank = register >= C68kConstants.RegisterCount;
                int index = register % C68kConstants.RegisterCount;
                Dynarec.Value selected = NonZero(And(mask, 1u << bit));
                Dynarec.Value transferAddress = decrement ? Sub(address, U(bytes)) : address;
                BeginIf(selected);
                if (reading)
                {
                    Dynarec.Value value = ReadMemory(transferAddress, bits);
                    if (bits == M68000Constants.WordBits) value = M68000Arithmetic.SignExtend(_b, value, bits);
                    WriteRegister(addressBank, index, value);
                }
                else
                {
                    // Read at this transfer, after all preceding bus callbacks.
                    Dynarec.Value value = ReadRegister(addressBank, index);
                    if (bits == M68000Constants.WordBits) value = And(value, M68000Constants.WordMask);
                    WriteMemory(transferAddress, value, bits, decrementOrder: decrement);
                }
                EndIf();
                Dynarec.Value nextAddress = decrement ? transferAddress : Add(address, U(bytes));
                address = Choose(selected, nextAddress, address);
            }
            if (decrement || postincrement) WriteRegister(true, SourceRegister, address);
            PostIo();
            Dynarec.Value transferred = decrement ? Sub(initialAddress, address) : Sub(address, initialAddress);
            Store(C68kConstants.Word.ExecutionCycles,
                Sub(Cycles, B(Dynarec.IrOp.Multiply, transferred, U(C68kConstants.MultipleCyclesPerByte))));
            Ret();
            return true;
        }
    }
}
