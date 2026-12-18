using J = RetroMediaLab.Chips.Common.Dynarec.Jit;
using C = RetroMediaLab.Chips.CPU.Motorola.M68000.Common.M68000IrConstants;
using N = RetroMediaLab.Chips.CPU.Motorola.M68000.C68kJitConstants;

namespace RetroMediaLab.Chips.CPU.Motorola.M68000;

internal sealed partial class C68k
{
    private sealed partial class PortableInstructionEmitter
    {
        private bool TryEmitMemoryShift()
        {
            if ((_tag & N.FamilyMask) != N.ShiftFamily ||
                ((_opcode >> N.InstructionSizeShift) & N.InstructionSizeMask) != N.InstructionSizeMask)
                return false;
            var operation = (N.MemoryShift)((_opcode >> N.MemoryShiftSelection) & N.OperandRegisterMask);
            OperandLocation destination = ResolveOperand(SourceMode, SourceRegister, C.WordBits);
            PreIo();
            J.Value source = ReadOperand(destination, C.WordBits);
            J.Value result;
            J.Value carry;
            J.Value overflow = U(0);
            bool updateExtend = operation is not (N.MemoryShift.RotateRight or N.MemoryShift.RotateLeft);
            bool left = operation is N.MemoryShift.ArithmeticLeft or N.MemoryShift.LogicalLeft
                or N.MemoryShift.ExtendLeft or N.MemoryShift.RotateLeft;
            carry = left ? Shr(source, C.ByteBits - 1) : Shl(source, CarryShift);
            switch (operation)
            {
                case N.MemoryShift.ArithmeticRight:
                    result = Or(Shr(source, 1), And(source, 1u << (C.WordBits - 1)));
                    break;
                case N.MemoryShift.ArithmeticLeft:
                    result = Shl(source, 1);
                    overflow = Shr(Xor(source, result), C.ByteBits);
                    break;
                case N.MemoryShift.LogicalRight:
                    result = Shr(source, 1);
                    break;
                case N.MemoryShift.LogicalLeft:
                    result = Shl(source, 1);
                    break;
                case N.MemoryShift.ExtendRight:
                    result = Or(Shr(source, 1), Shl(And(Load(N.Word.Extend), C.CarryFlag), C.ByteBits - 1));
                    break;
                case N.MemoryShift.ExtendLeft:
                    result = Or(Shl(source, 1), Shr(And(Load(N.Word.Extend), C.CarryFlag), ExtendShift));
                    break;
                case N.MemoryShift.RotateRight:
                    result = Or(Shr(source, 1), Shl(source, C.WordBits - 1));
                    break;
                case N.MemoryShift.RotateLeft:
                    result = Or(Shl(source, 1), Shr(source, C.WordBits - 1));
                    break;
                default:
                    throw new InvalidOperationException(N.StateError);
            }
            Store(N.Word.Overflow, overflow);
            Store(N.Word.Carry, carry);
            if (updateExtend) Store(N.Word.Extend, carry);
            Store(N.Word.Negative, operation == N.MemoryShift.LogicalRight ? U(0) : Shr(result, C.ByteBits));
            bool maskZero = operation is N.MemoryShift.ArithmeticLeft or N.MemoryShift.LogicalLeft
                or N.MemoryShift.ExtendLeft or N.MemoryShift.RotateLeft or N.MemoryShift.RotateRight;
            Store(N.Word.NotZero, maskZero ? And(result, C.WordMask) : result);
            WriteOperand(destination, result, C.WordBits);
            PostIo();
            Ret();
            return true;
        }
    }
}
