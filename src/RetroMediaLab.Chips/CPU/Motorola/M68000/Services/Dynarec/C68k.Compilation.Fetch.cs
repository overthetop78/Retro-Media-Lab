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
        private void DispatchNext()
        {
            // Same order as Next. The fetched word remains latched across a dispatch
            // miss, even when the bus changed the fetch bank during the read.
            PreIo();
            Dynarec.Value pc = Pc;
            Dynarec.Value opcode = FetchWord(pc);
            Store(C68kConstants.Word.Opcode, opcode);
            SetPc(Add(pc, U(sizeof(ushort))));
            Dynarec.Value index = Unary(Dynarec.IrOp.ZeroExtend,
                Shl(opcode, C68kConstants.InstructionAlignmentShift), Dynarec.DataType.I64);
            int next = _b.AddExit(_key, [], true, [new(Dynarec.LocationField.Pc, index)]);
            _b.Effect(Dynarec.IrOp.ChargeCycles, Dynarec.Value.None, Dynarec.Value.None,
                Dynarec.Value.None, immediate: C68kConstants.BodyBudget);
            _b.Exit(Dynarec.ExitReason.None, next);
            _ended = true;
        }

        private Dynarec.Value FetchLong(Dynarec.Value pc)
        {
            Dynarec.Value high = FetchWord(pc);
            Dynarec.Value low = FetchWord(Add(pc, U(sizeof(ushort))));
            return Or(Shl(high, M68000Constants.WordBits), low);
        }
    }
}
