using Dynarec = RetroMediaLab.Chips.Common.Dynarec.Dynarec;
using M68000Constants = RetroMediaLab.Chips.CPU.Motorola.M68000.Common.M68000CompilationConstants;
using C68kConstants = RetroMediaLab.Chips.CPU.Motorola.M68000.C68kCompilationConstants;

namespace RetroMediaLab.Chips.CPU.Motorola.M68000;

internal sealed partial class C68k
{
    private sealed partial class PortableInstructionEmitter
    {
        private bool TryEmitMemoryShift()
        {
            if ((_tag & C68kConstants.FamilyMask) != C68kConstants.ShiftFamily ||
                ((_opcode >> C68kConstants.InstructionSizeShift) & C68kConstants.InstructionSizeMask) != C68kConstants.InstructionSizeMask)
                return false;
            var operation = (C68kConstants.MemoryShift)((_opcode >> C68kConstants.MemoryShiftSelection) & C68kConstants.OperandRegisterMask);
            OperandLocation destination = ResolveOperand(SourceMode, SourceRegister, M68000Constants.WordBits);
            PreIo();
            Dynarec.Value source = ReadOperand(destination, M68000Constants.WordBits);
            Dynarec.Value result;
            Dynarec.Value carry;
            Dynarec.Value overflow = U(0);
            bool updateExtend = operation is not (C68kConstants.MemoryShift.RotateRight or C68kConstants.MemoryShift.RotateLeft);
            bool left = operation is C68kConstants.MemoryShift.ArithmeticLeft or C68kConstants.MemoryShift.LogicalLeft
                or C68kConstants.MemoryShift.ExtendLeft or C68kConstants.MemoryShift.RotateLeft;
            carry = left ? Shr(source, M68000Constants.ByteBits - 1) : Shl(source, CarryShift);
            switch (operation)
            {
                case C68kConstants.MemoryShift.ArithmeticRight:
                    result = Or(Shr(source, 1), And(source, 1u << (M68000Constants.WordBits - 1)));
                    break;
                case C68kConstants.MemoryShift.ArithmeticLeft:
                    result = Shl(source, 1);
                    overflow = Shr(Xor(source, result), M68000Constants.ByteBits);
                    break;
                case C68kConstants.MemoryShift.LogicalRight:
                    result = Shr(source, 1);
                    break;
                case C68kConstants.MemoryShift.LogicalLeft:
                    result = Shl(source, 1);
                    break;
                case C68kConstants.MemoryShift.ExtendRight:
                    result = Or(Shr(source, 1), Shl(And(Load(C68kConstants.Word.Extend), M68000Constants.CarryFlag), M68000Constants.ByteBits - 1));
                    break;
                case C68kConstants.MemoryShift.ExtendLeft:
                    result = Or(Shl(source, 1), Shr(And(Load(C68kConstants.Word.Extend), M68000Constants.CarryFlag), ExtendShift));
                    break;
                case C68kConstants.MemoryShift.RotateRight:
                    result = Or(Shr(source, 1), Shl(source, M68000Constants.WordBits - 1));
                    break;
                case C68kConstants.MemoryShift.RotateLeft:
                    result = Or(Shl(source, 1), Shr(source, M68000Constants.WordBits - 1));
                    break;
                default:
                    throw new InvalidOperationException(C68kConstants.StateError);
            }
            Store(C68kConstants.Word.Overflow, overflow);
            Store(C68kConstants.Word.Carry, carry);
            if (updateExtend) Store(C68kConstants.Word.Extend, carry);
            Store(C68kConstants.Word.Negative, operation == C68kConstants.MemoryShift.LogicalRight ? U(0) : Shr(result, M68000Constants.ByteBits));
            bool maskZero = operation is C68kConstants.MemoryShift.ArithmeticLeft or C68kConstants.MemoryShift.LogicalLeft
                or C68kConstants.MemoryShift.ExtendLeft or C68kConstants.MemoryShift.RotateLeft or C68kConstants.MemoryShift.RotateRight;
            Store(C68kConstants.Word.NotZero, maskZero ? And(result, M68000Constants.WordMask) : result);
            WriteOperand(destination, result, M68000Constants.WordBits);
            PostIo();
            Ret();
            return true;
        }
    }
}
