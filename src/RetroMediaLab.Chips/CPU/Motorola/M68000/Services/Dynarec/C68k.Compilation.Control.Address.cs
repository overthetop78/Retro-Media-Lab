using Dynarec = RetroMediaLab.Chips.Common.Dynarec.Dynarec;
using M68000Constants = RetroMediaLab.Chips.CPU.Motorola.M68000.Common.M68000CompilationConstants;
using C68kConstants = RetroMediaLab.Chips.CPU.Motorola.M68000.C68kCompilationConstants;

namespace RetroMediaLab.Chips.CPU.Motorola.M68000;

internal sealed partial class C68k
{
    private sealed partial class PortableInstructionEmitter
    {
        private bool TryEmitControlAddress()
        {
            bool lea = (_tag & C68kConstants.LeaMask) == C68kConstants.LeaTag;
            ushort form = (ushort)(_tag & C68kConstants.OperandFormMask);
            bool pea = form == C68kConstants.PeaTag && SourceMode != 0;
            bool jsr = form == C68kConstants.JsrTag;
            bool jump = form == C68kConstants.JumpTag;
            if (!lea && !pea && !jsr && !jump) return false;

            // Dispatch tags originate in the existing jump table: invalid
            // addressing forms retain that table's exception handler.
            OperandLocation operand = ResolveOperand(SourceMode, SourceRegister, M68000Constants.LongBits);
            Dynarec.Value address = operand.Address;
            if (lea)
            {
                WriteRegister(true, RegisterX, address);
            }
            else if (pea)
            {
                PreIo();
                PushLong(address);
                PostIo();
            }
            else if (jsr)
            {
                PreIo();
                PushLong(Sub(Pc, Load(C68kConstants.Word.FetchBias)));
                Jump(address);
                PostIo();
            }
            else
            {
                Jump(address);
            }
            Ret();
            return true;
        }
    }
}
