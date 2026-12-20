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
        private bool TryEmitMemoryShift()
        {
            if (_descriptor.First is M68000Metadata.Form.S or M68000Metadata.Form.R) return false;
            M68000Metadata.Operation operation = _descriptor.Operation;
            if (operation is not (M68000Metadata.Operation.Asr or M68000Metadata.Operation.Asl or
                M68000Metadata.Operation.Lsr or M68000Metadata.Operation.Lsl or M68000Metadata.Operation.Ror or
                M68000Metadata.Operation.Rol or M68000Metadata.Operation.Roxr or M68000Metadata.Operation.Roxl)) return false;

            OperandLocation destination = ResolveOperand(_descriptor.First, M68000Constants.WordBits);
            Dynarec.Value source = ReadOperand(destination, M68000Constants.WordBits);
            Dynarec.Value result;
            Dynarec.Value carry;
            Dynarec.Value overflow = Const(0);
            bool extend = operation is not (M68000Metadata.Operation.Rol or M68000Metadata.Operation.Ror);
            bool flagsBeforeWrite = operation is M68000Metadata.Operation.Roxl or M68000Metadata.Operation.Roxr;

            switch (operation)
            {
                case M68000Metadata.Operation.Asr:
                    result = Or(ShiftRight(source, 1), And(source, 0x8000));
                    carry = ShiftLeft(source, M68000Constants.CarryShift);
                    break;
                case M68000Metadata.Operation.Lsr:
                    result = ShiftRight(source, 1);
                    carry = ShiftLeft(source, M68000Constants.CarryShift);
                    break;
                case M68000Metadata.Operation.Asl:
                case M68000Metadata.Operation.Lsl:
                    result = And(ShiftLeft(source, 1), M68000Constants.WordMask);
                    carry = ShiftRight(source, 7);
                    if (operation == M68000Metadata.Operation.Asl)
                    {
                        Dynarec.Value signs = And(source, 0xc000);
                        Dynarec.Value same = Or(Equal(signs, 0), Equal(signs, 0xc000));
                        overflow = ShiftLeft(Equal(same, 0), 7);
                    }
                    break;
                case M68000Metadata.Operation.Ror:
                    result = And(Or(ShiftRight(source, 1), ShiftLeft(source, 15)), M68000Constants.WordMask);
                    carry = ShiftLeft(source, M68000Constants.CarryShift);
                    break;
                case M68000Metadata.Operation.Rol:
                    result = And(Or(ShiftLeft(source, 1), ShiftRight(source, 15)), M68000Constants.WordMask);
                    carry = ShiftRight(source, 7);
                    break;
                case M68000Metadata.Operation.Roxr:
                case M68000Metadata.Operation.Roxl:
                    Dynarec.Value extended = Or(source, ShiftLeft(And(ShiftRight(Load(M68000NativeConstants.Extend), M68000Constants.CarryShift), 1), M68000Constants.WordBits));
                    Dynarec.Value rotated = operation == M68000Metadata.Operation.Roxr
                        ? Or(ShiftRight(extended, 1), ShiftLeft(extended, M68000Constants.WordBits))
                        : Or(ShiftLeft(extended, 1), ShiftRight(extended, M68000Constants.WordBits));
                    carry = ShiftRight(rotated, M68000Constants.CarryShift);
                    result = And(rotated, M68000Constants.WordMask);
                    // Source handlers publish both before touching the destination bus.
                    Store(M68000NativeConstants.Carry, carry);
                    Store(M68000NativeConstants.Extend, carry);
                    break;
                default: throw new InvalidOperationException(M68000NativeConstants.StateError);
            }

            WriteOperand(destination, result, M68000Constants.WordBits);
            Store(M68000NativeConstants.Negative, operation == M68000Metadata.Operation.Lsr ? Const(0) : ShiftRight(result, M68000Constants.CarryShift));
            Store(M68000NativeConstants.NotZero, result);
            Store(M68000NativeConstants.Overflow, overflow);
            if (!flagsBeforeWrite)
            {
                Store(M68000NativeConstants.Carry, carry);
                if (extend) Store(M68000NativeConstants.Extend, carry);
            }
            return true;
        }
    }
}
