using Dynarec = RetroMediaLab.Chips.Common.Dynarec.Dynarec;
using M68000Constants = RetroMediaLab.Chips.CPU.Motorola.M68000.Common.M68000CompilationConstants;
using C68kConstants = RetroMediaLab.Chips.CPU.Motorola.M68000.C68kCompilationConstants;

namespace RetroMediaLab.Chips.CPU.Motorola.M68000;

internal sealed partial class C68k
{
    private sealed partial class PortableInstructionEmitter
    {
        private Dynarec.Value FetchWord(Dynarec.Value pc)
        {
            Dynarec.Value address = Unary(Dynarec.IrOp.ZeroExtend, pc, Dynarec.DataType.I64);
            Dynarec.Value direct = NonZero(Load(C68kConstants.Word.FetchReady));
            BeginIf(direct);
            Store(C68kConstants.Word.FetchValue, ReadMemory(address, Dynarec.DataType.I32,
                new Dynarec.MemoryAccess(C68kConstants.FetchSpace, sizeof(ushort), 1, false, false,
                    (int)C68kConstants.Helper.FetchWord)));
            EndIf();
            BeginIf(Equal(direct, 0));
            Store(C68kConstants.Word.FetchValue,
                CallService(C68kConstants.Helper.FetchWord, Dynarec.DataType.I32, [address]));
            EndIf();
            return Load(C68kConstants.Word.FetchValue);
        }
        private Dynarec.Value FetchLong(Dynarec.Value pc)
        {
            Dynarec.Value high = FetchWord(pc);
            Dynarec.Value low = FetchWord(Add(pc, U(sizeof(ushort))));
            return Or(Shl(high, M68000Constants.WordBits), low);
        }
    }
}
