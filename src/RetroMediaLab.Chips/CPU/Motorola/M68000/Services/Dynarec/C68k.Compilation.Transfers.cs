using Dynarec = RetroMediaLab.Chips.Common.Dynarec.Dynarec;
using M68000Arithmetic = RetroMediaLab.Chips.CPU.Motorola.M68000.Common.M68000CompilationArithmetic;
using M68000Constants = RetroMediaLab.Chips.CPU.Motorola.M68000.Common.M68000CompilationConstants;
using C68kConstants = RetroMediaLab.Chips.CPU.Motorola.M68000.C68kCompilationConstants;

namespace RetroMediaLab.Chips.CPU.Motorola.M68000;

internal sealed partial class C68k
{
    private sealed partial class PortableInstructionEmitter
    {
        private bool TryEmitMove()
        {
            var family = (C68kConstants.Family)(_tag & C68kConstants.FamilyMask);
            int bits;
            switch (family)
            {
                case C68kConstants.Family.MoveByte: bits = M68000Constants.ByteBits; break;
                case C68kConstants.Family.MoveWord: bits = M68000Constants.WordBits; break;
                case C68kConstants.Family.MoveLong: bits = M68000Constants.LongBits; break;
                default: return false;
            }
            Dynarec.Value source = ReadSource(bits, out bool sourceMemory);
            int destinationMode = (_opcode >> C68kConstants.InstructionSizeShift) & C68kConstants.OperandRegisterMask;
            if (destinationMode == 1)
            {
                // MOVEA writes a full address register and never changes flags.
                if (bits == M68000Constants.WordBits) source = M68000Arithmetic.SignExtend(_b, source, M68000Constants.WordBits);
                WriteRegister(address: true, RegisterX, source);
                if (sourceMemory) PostIo();
                Ret();
                return true;
            }

            // Source handlers publish flags before destination extensions are fetched.
            WriteLogicalFlags(source, bits);
            OperandLocation destination = ResolveOperand(destinationMode, RegisterX, bits);
            if (destination.IsMemory && !sourceMemory) PreIo();
            // C68k MOVE.L uses WriteLongFast, including its pre-decrement forms.
            WriteOperand(destination, source, bits);
            if (sourceMemory || destination.IsMemory) PostIo();
            Ret();
            return true;
        }
    }
}
