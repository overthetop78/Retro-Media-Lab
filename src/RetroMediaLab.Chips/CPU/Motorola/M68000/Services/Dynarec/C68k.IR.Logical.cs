using J = RetroMediaLab.Chips.Common.Dynarec.Jit;
using N = RetroMediaLab.Chips.CPU.Motorola.M68000.C68kJitConstants;

namespace RetroMediaLab.Chips.CPU.Motorola.M68000;

internal sealed partial class C68k
{
    private sealed partial class PortableInstructionEmitter
    {
        private bool TryEmitExchange()
        {
            bool firstAddress;
            bool secondAddress;
            switch (_tag)
            {
                case N.ExchangeDataTag: firstAddress = false; secondAddress = false; break;
                case N.ExchangeAddressTag: firstAddress = true; secondAddress = true; break;
                case N.ExchangeMixedTag: firstAddress = false; secondAddress = true; break;
                default: return false;
            }
            J.Value second = ReadRegister(secondAddress, SourceRegister);
            J.Value first = ReadRegister(firstAddress, RegisterX);
            WriteRegister(firstAddress, RegisterX, second);
            WriteRegister(secondAddress, SourceRegister, first);
            Ret();
            return true;
        }

        private bool TryEmitLogical()
        {
            var family = (N.Family)(_tag & N.FamilyMask);
            bool exclusive = family == N.Family.Compare;
            if (family is not (N.Family.Or or N.Family.And or N.Family.Compare)) return false;
            int opmode = (_opcode >> N.InstructionSizeShift) & N.OperandRegisterMask;
            if (opmode is 3 or 7) return false; // MUL/DIV or CMPA belong to their own families.
            bool toDestination = opmode >= 4;
            if (exclusive && (!toDestination || SourceMode == 1)) return false;
            if (toDestination && !exclusive && SourceMode < 2) return false; // BCD/EXG.
            int bits = OperandBits();
            J.IrOp operation = exclusive ? J.IrOp.Xor
                : family == N.Family.And ? J.IrOp.And : J.IrOp.Or;
            if (!toDestination)
            {
                J.Value source = ReadSource(bits, out bool memory);
                J.Value destination = ReadRegister(address: false, RegisterX, bits);
                J.Value result = B(operation, destination, source);
                WriteLogicalFlags(result, bits);
                WriteRegisterSized(address: false, RegisterX, result, bits);
                if (memory) PostIo();
            }
            else
            {
                // The data operand precedes destination extension-word fetches.
                J.Value source = ReadRegister(address: false, RegisterX, bits);
                OperandLocation destination = ResolveOperand(SourceMode, SourceRegister, bits);
                if (destination.IsMemory) PreIo();
                J.Value result = B(operation, ReadOperand(destination, bits), source);
                WriteLogicalFlags(result, bits);
                WriteOperand(destination, result, bits);
                if (destination.IsMemory) PostIo();
            }
            Ret();
            return true;
        }
    }
}
