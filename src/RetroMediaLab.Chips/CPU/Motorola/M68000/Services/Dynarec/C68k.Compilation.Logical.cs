using Dynarec = RetroMediaLab.Chips.Common.Dynarec.Dynarec;
using C68kConstants = RetroMediaLab.Chips.CPU.Motorola.M68000.C68kCompilationConstants;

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
                case C68kConstants.ExchangeDataTag: firstAddress = false; secondAddress = false; break;
                case C68kConstants.ExchangeAddressTag: firstAddress = true; secondAddress = true; break;
                case C68kConstants.ExchangeMixedTag: firstAddress = false; secondAddress = true; break;
                default: return false;
            }
            Dynarec.Value second = ReadRegister(secondAddress, SourceRegister);
            Dynarec.Value first = ReadRegister(firstAddress, RegisterX);
            WriteRegister(firstAddress, RegisterX, second);
            WriteRegister(secondAddress, SourceRegister, first);
            Ret();
            return true;
        }

        private bool TryEmitLogical()
        {
            var family = (C68kConstants.Family)(_tag & C68kConstants.FamilyMask);
            bool exclusive = family == C68kConstants.Family.Compare;
            if (family is not (C68kConstants.Family.Or or C68kConstants.Family.And or C68kConstants.Family.Compare)) return false;
            int opmode = (_opcode >> C68kConstants.InstructionSizeShift) & C68kConstants.OperandRegisterMask;
            if (opmode is 3 or 7) return false; // MUL/DIV or CMPA belong to their own families.
            bool toDestination = opmode >= 4;
            if (exclusive && (!toDestination || SourceMode == 1)) return false;
            if (toDestination && !exclusive && SourceMode < 2) return false; // BCD/EXG.
            int bits = OperandBits();
            Dynarec.IrOp operation = exclusive ? Dynarec.IrOp.Xor
                : family == C68kConstants.Family.And ? Dynarec.IrOp.And : Dynarec.IrOp.Or;
            if (!toDestination)
            {
                Dynarec.Value source = ReadSource(bits, out bool memory);
                Dynarec.Value destination = ReadRegister(address: false, RegisterX, bits);
                Dynarec.Value result = B(operation, destination, source);
                WriteLogicalFlags(result, bits);
                WriteRegisterSized(address: false, RegisterX, result, bits);
                if (memory) PostIo();
            }
            else
            {
                // The data operand precedes destination extension-word fetches.
                Dynarec.Value source = ReadRegister(address: false, RegisterX, bits);
                OperandLocation destination = ResolveOperand(SourceMode, SourceRegister, bits);
                if (destination.IsMemory) PreIo();
                Dynarec.Value result = B(operation, ReadOperand(destination, bits), source);
                WriteLogicalFlags(result, bits);
                WriteOperand(destination, result, bits);
                if (destination.IsMemory) PostIo();
            }
            Ret();
            return true;
        }
    }
}
