using J = RetroMediaLab.Chips.Common.Dynarec.Jit;
using C = RetroMediaLab.Chips.CPU.Motorola.M68000.Common.M68000IrConstants;
using N = RetroMediaLab.Chips.CPU.Motorola.M68000.C68kJitConstants;

namespace RetroMediaLab.Chips.CPU.Motorola.M68000;

internal sealed partial class C68k
{
    private sealed partial class PortableInstructionEmitter
    {
        private bool TryEmitControlAddress()
        {
            bool lea = (_tag & N.LeaMask) == N.LeaTag;
            ushort form = (ushort)(_tag & N.OperandFormMask);
            bool pea = form == N.PeaTag && SourceMode != 0;
            bool jsr = form == N.JsrTag;
            bool jump = form == N.JumpTag;
            if (!lea && !pea && !jsr && !jump) return false;

            // Dispatch tags originate in the existing jump table: invalid
            // addressing forms retain that table's exception handler.
            OperandLocation operand = ResolveOperand(SourceMode, SourceRegister, C.LongBits);
            J.Value address = operand.Address;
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
                PushLong(Sub(Pc, Load(N.Word.FetchBias)));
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
