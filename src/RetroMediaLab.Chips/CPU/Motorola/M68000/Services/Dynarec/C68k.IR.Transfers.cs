using J = RetroMediaLab.Chips.Common.Dynarec.Jit;
using A = RetroMediaLab.Chips.CPU.Motorola.M68000.Common.M68000IrArithmetic;
using C = RetroMediaLab.Chips.CPU.Motorola.M68000.Common.M68000IrConstants;
using N = RetroMediaLab.Chips.CPU.Motorola.M68000.C68kJitConstants;

namespace RetroMediaLab.Chips.CPU.Motorola.M68000;

internal sealed partial class C68k
{
    private sealed partial class PortableInstructionEmitter
    {
        private bool TryEmitMove()
        {
            var family = (N.Family)(_tag & N.FamilyMask);
            int bits;
            switch (family)
            {
                case N.Family.MoveByte: bits = C.ByteBits; break;
                case N.Family.MoveWord: bits = C.WordBits; break;
                case N.Family.MoveLong: bits = C.LongBits; break;
                default: return false;
            }
            J.Value source = ReadSource(bits, out bool sourceMemory);
            int destinationMode = (_opcode >> N.InstructionSizeShift) & N.OperandRegisterMask;
            if (destinationMode == 1)
            {
                // MOVEA writes a full address register and never changes flags.
                if (bits == C.WordBits) source = A.SignExtend(_b, source, C.WordBits);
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
