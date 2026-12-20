using Dynarec = RetroMediaLab.Chips.Common.Dynarec.Dynarec;
using M68000Arithmetic = RetroMediaLab.Chips.CPU.Motorola.M68000.Common.M68000CompilationArithmetic;
using M68000Constants = RetroMediaLab.Chips.CPU.Motorola.M68000.Common.M68000CompilationConstants;
using C68kConstants = RetroMediaLab.Chips.CPU.Motorola.M68000.C68kCompilationConstants;

namespace RetroMediaLab.Chips.CPU.Motorola.M68000;

internal sealed partial class C68k
{
    private sealed partial class PortableInstructionEmitter
    {
        private int OperandBits()
            => ((_opcode >> C68kConstants.InstructionSizeShift) & C68kConstants.InstructionSizeMask) switch
            {
                0 => M68000Constants.ByteBits,
                1 => M68000Constants.WordBits,
                2 => M68000Constants.LongBits,
                _ => throw new InvalidOperationException(C68kConstants.StateError)
            };
        private int SourceMode => (_opcode >> C68kConstants.OperandModeShift) & C68kConstants.OperandRegisterMask;
        private int SourceRegister => _opcode & C68kConstants.OperandRegisterMask;
        private int RegisterX => (_opcode >> C68kConstants.RegisterXShift) & C68kConstants.OperandRegisterMask;

        private bool TryEmitMoveq()
        {
            if (_tag != C68kConstants.MoveqTag) return false;
            Dynarec.Value result = U(unchecked((uint)(sbyte)_opcode));
            Store(C68kConstants.Word.Carry, U(0));
            Store(C68kConstants.Word.Overflow, U(0));
            // Op7000 stores the full sign-extended value in raw N, not result >> 24.
            Store(C68kConstants.Word.Negative, result);
            Store(C68kConstants.Word.NotZero, result);
            WriteRegister(address: false, RegisterX, result);
            Ret();
            return true;
        }

        private bool TryEmitImmediate()
        {
            if (_tag is C68kConstants.OriCcr or C68kConstants.OriSr or C68kConstants.AndiCcr or C68kConstants.AndiSr or C68kConstants.EoriCcr or C68kConstants.EoriSr)
                return false;
            var operation = (C68kConstants.ImmediateOperation)(_tag & C68kConstants.OperationFamilyMask);
            if (operation is not (C68kConstants.ImmediateOperation.Or or C68kConstants.ImmediateOperation.And or
                C68kConstants.ImmediateOperation.Subtract or C68kConstants.ImmediateOperation.Add or
                C68kConstants.ImmediateOperation.ExclusiveOr or C68kConstants.ImmediateOperation.Compare)) return false;

            int bits = OperandBits();
            Dynarec.Value source = Immediate(bits);
            OperandLocation destination = ResolveOperand(SourceMode, SourceRegister, bits);
            if (destination.IsMemory) PreIo();
            Dynarec.Value previous = ReadOperand(destination, bits);
            Dynarec.Value result;
            switch (operation)
            {
                case C68kConstants.ImmediateOperation.Or:
                    result = Or(previous, source);
                    WriteLogicalFlags(result, bits);
                    break;
                case C68kConstants.ImmediateOperation.And:
                    result = B(Dynarec.IrOp.And, previous, source);
                    WriteLogicalFlags(result, bits);
                    break;
                case C68kConstants.ImmediateOperation.ExclusiveOr:
                    result = Xor(previous, source);
                    WriteLogicalFlags(result, bits);
                    break;
                case C68kConstants.ImmediateOperation.Add:
                case C68kConstants.ImmediateOperation.Subtract:
                case C68kConstants.ImmediateOperation.Compare:
                    M68000Arithmetic.Result arithmetic = M68000Arithmetic.AddSubtract(_b, source, previous, bits,
                        subtract: operation != C68kConstants.ImmediateOperation.Add, extend: false,
                        Load(C68kConstants.Word.Extend), Load(C68kConstants.Word.NotZero), c68kLongCarry: true);
                    result = arithmetic.WideValue;
                    WriteArithmeticFlags(arithmetic.Flags, extend: operation != C68kConstants.ImmediateOperation.Compare);
                    break;
                default: throw new InvalidOperationException(C68kConstants.StateError);
            }
            if (operation != C68kConstants.ImmediateOperation.Compare) WriteOperand(destination, result, bits);
            if (destination.IsMemory) PostIo();
            Ret();
            return true;
        }
    }
}
