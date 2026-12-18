using J = RetroMediaLab.Chips.Common.Dynarec.Jit;
using C = RetroMediaLab.Chips.CPU.Motorola.M68000.Common.M68000IrConstants;
using N = RetroMediaLab.Chips.CPU.Motorola.M68000.C68kJitConstants;

namespace RetroMediaLab.Chips.CPU.Motorola.M68000;

internal sealed partial class C68k
{
    private sealed partial class PortableInstructionEmitter
    {
        private J.Value FetchWord(J.Value pc)
            => _b.Read(_b.Unary(J.IrOp.ZeroExtend, pc, J.IrType.I64), J.IrType.I32,
                new J.Access(N.FetchSpace, sizeof(ushort), 1, J.ByteOrder.Little, false));
        private J.Value FetchLong(J.Value pc)
        {
            J.Value high = FetchWord(pc);
            J.Value low = FetchWord(Add(pc, U(sizeof(ushort))));
            return Or(Shl(high, C.WordBits), low);
        }
    }
}
