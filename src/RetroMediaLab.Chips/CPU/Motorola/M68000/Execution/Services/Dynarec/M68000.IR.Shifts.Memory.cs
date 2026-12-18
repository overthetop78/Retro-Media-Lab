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
        private bool TryEmitMemoryShift()
        {
            if (_descriptor.First is M.Form.S or M.Form.R) return false;
            M.Operation operation = _descriptor.Operation;
            if (operation is not (M.Operation.Asr or M.Operation.Asl or
                M.Operation.Lsr or M.Operation.Lsl or M.Operation.Ror or
                M.Operation.Rol or M.Operation.Roxr or M.Operation.Roxl)) return false;

            OperandLocation destination = ResolveOperand(_descriptor.First, C.WordBits);
            J.Value source = ReadOperand(destination, C.WordBits);
            J.Value result;
            J.Value carry;
            J.Value overflow = Const(0);
            bool extend = operation is not (M.Operation.Rol or M.Operation.Ror);
            bool flagsBeforeWrite = operation is M.Operation.Roxl or M.Operation.Roxr;

            switch (operation)
            {
                case M.Operation.Asr:
                    result = Or(ShiftRight(source, 1), And(source, 0x8000));
                    carry = ShiftLeft(source, C.CarryShift);
                    break;
                case M.Operation.Lsr:
                    result = ShiftRight(source, 1);
                    carry = ShiftLeft(source, C.CarryShift);
                    break;
                case M.Operation.Asl:
                case M.Operation.Lsl:
                    result = And(ShiftLeft(source, 1), C.WordMask);
                    carry = ShiftRight(source, 7);
                    if (operation == M.Operation.Asl)
                    {
                        J.Value signs = And(source, 0xc000);
                        J.Value same = Or(Equal(signs, 0), Equal(signs, 0xc000));
                        overflow = ShiftLeft(Equal(same, 0), 7);
                    }
                    break;
                case M.Operation.Ror:
                    result = And(Or(ShiftRight(source, 1), ShiftLeft(source, 15)), C.WordMask);
                    carry = ShiftLeft(source, C.CarryShift);
                    break;
                case M.Operation.Rol:
                    result = And(Or(ShiftLeft(source, 1), ShiftRight(source, 15)), C.WordMask);
                    carry = ShiftRight(source, 7);
                    break;
                case M.Operation.Roxr:
                case M.Operation.Roxl:
                    J.Value extended = Or(source, ShiftLeft(And(ShiftRight(Load(N.Extend), C.CarryShift), 1), C.WordBits));
                    J.Value rotated = operation == M.Operation.Roxr
                        ? Or(ShiftRight(extended, 1), ShiftLeft(extended, C.WordBits))
                        : Or(ShiftLeft(extended, 1), ShiftRight(extended, C.WordBits));
                    carry = ShiftRight(rotated, C.CarryShift);
                    result = And(rotated, C.WordMask);
                    // Source handlers publish both before touching the destination bus.
                    Store(N.Carry, carry);
                    Store(N.Extend, carry);
                    break;
                default: throw new InvalidOperationException(N.StateError);
            }

            WriteOperand(destination, result, C.WordBits);
            Store(N.Negative, operation == M.Operation.Lsr ? Const(0) : ShiftRight(result, C.CarryShift));
            Store(N.NotZero, result);
            Store(N.Overflow, overflow);
            if (!flagsBeforeWrite)
            {
                Store(N.Carry, carry);
                if (extend) Store(N.Extend, carry);
            }
            return true;
        }
    }
}
