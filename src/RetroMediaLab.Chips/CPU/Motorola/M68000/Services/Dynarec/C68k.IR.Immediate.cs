using J = RetroMediaLab.Chips.Common.Dynarec.Jit;
using A = RetroMediaLab.Chips.CPU.Motorola.M68000.Common.M68000IrArithmetic;
using C = RetroMediaLab.Chips.CPU.Motorola.M68000.Common.M68000IrConstants;
using N = RetroMediaLab.Chips.CPU.Motorola.M68000.C68kJitConstants;

namespace RetroMediaLab.Chips.CPU.Motorola.M68000;

internal sealed partial class C68k
{
    private sealed partial class PortableInstructionEmitter
    {
        private int OperandBits()
            => ((_opcode >> N.InstructionSizeShift) & N.InstructionSizeMask) switch
            {
                0 => C.ByteBits,
                1 => C.WordBits,
                2 => C.LongBits,
                _ => throw new InvalidOperationException(N.StateError)
            };
        private int SourceMode => (_opcode >> N.OperandModeShift) & N.OperandRegisterMask;
        private int SourceRegister => _opcode & N.OperandRegisterMask;
        private int RegisterX => (_opcode >> N.RegisterXShift) & N.OperandRegisterMask;

        private bool TryEmitMoveq()
        {
            if (_tag != N.MoveqTag) return false;
            J.Value result = U(unchecked((uint)(sbyte)_opcode));
            Store(N.Word.Carry, U(0));
            Store(N.Word.Overflow, U(0));
            // Op7000 stores the full sign-extended value in raw N, not result >> 24.
            Store(N.Word.Negative, result);
            Store(N.Word.NotZero, result);
            WriteRegister(address: false, RegisterX, result);
            Ret();
            return true;
        }

        private bool TryEmitImmediate()
        {
            if (_tag is N.OriCcr or N.OriSr or N.AndiCcr or N.AndiSr or N.EoriCcr or N.EoriSr)
                return false;
            var operation = (N.ImmediateOperation)(_tag & N.OperationFamilyMask);
            if (operation is not (N.ImmediateOperation.Or or N.ImmediateOperation.And or
                N.ImmediateOperation.Subtract or N.ImmediateOperation.Add or
                N.ImmediateOperation.ExclusiveOr or N.ImmediateOperation.Compare)) return false;

            int bits = OperandBits();
            J.Value source = Immediate(bits);
            OperandLocation destination = ResolveOperand(SourceMode, SourceRegister, bits);
            if (destination.IsMemory) PreIo();
            J.Value previous = ReadOperand(destination, bits);
            J.Value result;
            switch (operation)
            {
                case N.ImmediateOperation.Or:
                    result = Or(previous, source);
                    WriteLogicalFlags(result, bits);
                    break;
                case N.ImmediateOperation.And:
                    result = B(J.IrOp.And, previous, source);
                    WriteLogicalFlags(result, bits);
                    break;
                case N.ImmediateOperation.ExclusiveOr:
                    result = Xor(previous, source);
                    WriteLogicalFlags(result, bits);
                    break;
                case N.ImmediateOperation.Add:
                case N.ImmediateOperation.Subtract:
                case N.ImmediateOperation.Compare:
                    A.Result arithmetic = A.AddSubtract(_b, source, previous, bits,
                        subtract: operation != N.ImmediateOperation.Add, extend: false,
                        Load(N.Word.Extend), Load(N.Word.NotZero), c68kLongCarry: true);
                    result = arithmetic.WideValue;
                    WriteArithmeticFlags(arithmetic.Flags, extend: operation != N.ImmediateOperation.Compare);
                    break;
                default: throw new InvalidOperationException(N.StateError);
            }
            if (operation != N.ImmediateOperation.Compare) WriteOperand(destination, result, bits);
            if (destination.IsMemory) PostIo();
            Ret();
            return true;
        }
    }
}
