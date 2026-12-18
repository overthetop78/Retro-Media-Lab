using J = RetroMediaLab.Chips.Common.Dynarec.Jit;
using C = RetroMediaLab.Chips.CPU.Motorola.M68000.Common.M68000IrConstants;
using N = RetroMediaLab.Chips.CPU.Motorola.M68000.C68kJitConstants;

namespace RetroMediaLab.Chips.CPU.Motorola.M68000;

internal sealed partial class C68k
{
    private sealed partial class PortableInstructionEmitter
    {
        private bool TryEmitBits()
        {
            bool immediate = (_tag & N.OperationFamilyMask) == N.StaticBitFamily;
            if (!immediate && (_tag & N.DynamicBitMask) != N.DynamicBitFamily) return false;
            if (SourceMode == 1) return false; // MOVEP, not an address-register bit operand.
            var operation = (N.BitOperation)((_opcode >> N.InstructionSizeShift) & N.InstructionSizeMask);
            int bits = SourceMode == 0 ? C.LongBits : C.ByteBits;
            J.Value number = immediate ? Immediate(C.ByteBits)
                : ReadRegister(address: false, RegisterX, bits);
            J.Value mask = B(J.IrOp.ShiftLeft, U(1), And(number, (uint)bits - 1));
            if (SourceMode == 7 && SourceRegister == 4)
            {
                if (operation != N.BitOperation.Test) throw new InvalidOperationException(N.StateError);
                Store(N.Word.NotZero, B(J.IrOp.And, Immediate(C.ByteBits), mask));
                Ret();
                return true;
            }
            OperandLocation destination = ResolveOperand(SourceMode, SourceRegister, bits);
            if (destination.IsMemory) PreIo();
            J.Value value = ReadOperand(destination, bits);
            Store(N.Word.NotZero, B(J.IrOp.And, value, mask));
            if (operation != N.BitOperation.Test)
            {
                J.Value result = operation switch
                {
                    N.BitOperation.Change => Xor(value, mask),
                    N.BitOperation.Clear => B(J.IrOp.And, value, Not(mask)),
                    N.BitOperation.Set => Or(value, mask),
                    _ => throw new InvalidOperationException(N.StateError)
                };
                WriteOperand(destination, result, bits);
            }
            if (destination.IsMemory) PostIo();
            Ret();
            return true;
        }
    }
}
