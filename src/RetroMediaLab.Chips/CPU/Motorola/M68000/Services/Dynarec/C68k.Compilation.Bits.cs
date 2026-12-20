using Dynarec = RetroMediaLab.Chips.Common.Dynarec.Dynarec;
using M68000Constants = RetroMediaLab.Chips.CPU.Motorola.M68000.Common.M68000CompilationConstants;
using C68kConstants = RetroMediaLab.Chips.CPU.Motorola.M68000.C68kCompilationConstants;

namespace RetroMediaLab.Chips.CPU.Motorola.M68000;

internal sealed partial class C68k
{
    private sealed partial class PortableInstructionEmitter
    {
        private bool TryEmitBits()
        {
            bool immediate = (_tag & C68kConstants.OperationFamilyMask) == C68kConstants.StaticBitFamily;
            if (!immediate && (_tag & C68kConstants.DynamicBitMask) != C68kConstants.DynamicBitFamily) return false;
            if (SourceMode == 1) return false; // MOVEP, not an address-register bit operand.
            var operation = (C68kConstants.BitOperation)((_opcode >> C68kConstants.InstructionSizeShift) & C68kConstants.InstructionSizeMask);
            int bits = SourceMode == 0 ? M68000Constants.LongBits : M68000Constants.ByteBits;
            Dynarec.Value number = immediate ? Immediate(M68000Constants.ByteBits)
                : ReadRegister(address: false, RegisterX, bits);
            Dynarec.Value mask = B(Dynarec.IrOp.ShiftLeft, U(1), And(number, (uint)bits - 1));
            if (SourceMode == 7 && SourceRegister == 4)
            {
                if (operation != C68kConstants.BitOperation.Test) throw new InvalidOperationException(C68kConstants.StateError);
                Store(C68kConstants.Word.NotZero, B(Dynarec.IrOp.And, Immediate(M68000Constants.ByteBits), mask));
                Ret();
                return true;
            }
            OperandLocation destination = ResolveOperand(SourceMode, SourceRegister, bits);
            if (destination.IsMemory) PreIo();
            Dynarec.Value value = ReadOperand(destination, bits);
            Store(C68kConstants.Word.NotZero, B(Dynarec.IrOp.And, value, mask));
            if (operation != C68kConstants.BitOperation.Test)
            {
                Dynarec.Value result = operation switch
                {
                    C68kConstants.BitOperation.Change => Xor(value, mask),
                    C68kConstants.BitOperation.Clear => B(Dynarec.IrOp.And, value, Not(mask)),
                    C68kConstants.BitOperation.Set => Or(value, mask),
                    _ => throw new InvalidOperationException(C68kConstants.StateError)
                };
                WriteOperand(destination, result, bits);
            }
            if (destination.IsMemory) PostIo();
            Ret();
            return true;
        }
    }
}
