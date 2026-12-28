using Contracts = RetroMediaLab.Chips.CPU.Hitachi.SH2.Contracts;
using Dynarec = RetroMediaLab.Chips.Common.Dynarec.Dynarec;
using Word = RetroMediaLab.Chips.CPU.Hitachi.SH2.Common.Sh2CompilationConstants.Word;
using static RetroMediaLab.Chips.CPU.Hitachi.SH2.Common.Sh2CompilationConstants;

namespace RetroMediaLab.Chips.CPU.Hitachi.SH2.Common;

internal partial class Sh2<TBus> where TBus : Contracts.ISh2Bus
{
    private sealed partial class PortableInstructionEmitter
    {
        private Dynarec.Value WideEquals(Dynarec.Value a, Dynarec.Value b)
            => EmitBinary(Dynarec.IrOp.Equal, a, b, Dynarec.DataType.I32);

        private Dynarec.Value WideLess(Dynarec.Value a, Dynarec.Value b)
            => EmitBinary(Dynarec.IrOp.LessUnsigned, a, b, Dynarec.DataType.I32);

        private Dynarec.Value WideAdd(Dynarec.Value a, Dynarec.Value b)
            => EmitBinary(Dynarec.IrOp.Add, a, b, Dynarec.DataType.I64);

        private Dynarec.Value ReadChainWord(ulong space, Dynarec.Value offset)
            => ReadMemory(UnsignedAddress(offset), Dynarec.DataType.I64, RequiredViewAccess(space, sizeof(ulong), false));

        // One shared native tail per domain. No state is committed until the
        // live fetch, event margin and interrupt checks all agree.
        internal Dynarec.IrRegion CompileAdvance()
        {
            int ordinary = _b.CreateBlock();
            void Require(Dynarec.Value condition)
            {
                int next = _b.CreateBlock();
                _b.Branch(condition, next, ordinary);
                _b.SelectBlock(next);
            }

            Dynarec.Value branch = Load(Word.Branch);
            Dynarec.Value irq = Binary(Dynarec.IrOp.LessUnsigned,
                And(Shr(Load(Word.Status), InterruptMaskShift), 15), Load(Word.IrqLevel));
            Require(Equal(Or(Load(Word.ExecutionRequests), Or(irq, Equal(branch, DelayedBranch))), 0));
            Dynarec.Value pc = Choose(Equal(branch, ImmediateBranch), Load(Word.PendingCounter), Add(Pc, U(InstructionBytes)));
            Dynarec.Value address = Sub(pc, U(PcAdvance));
            Dynarec.Value offset = Shl(And(address, ChainIndexMask), ChainEntryShift - InstructionAlignmentShift);
            Dynarec.Value tag = ReadChainWord(Space.Chains, offset);
            Dynarec.Value plan = Low32(EmitBinary(Dynarec.IrOp.ShiftRight, tag, U(RegisterBits), Dynarec.DataType.I64));
            Require(Both(NonZero(plan), Binary(Dynarec.IrOp.Equal, Low32(tag), address)));

            Dynarec.Value cost = Shr(plan, CostShift);
            Dynarec.Value until = WideAdd(LoadWide(Word.Cycles), Wide(cost, false));
            Dynarec.Value limit = WideAdd(until, Constant(Sh2ExecutionConstants.DelayedBranchExtraClocks));
            Require(Both(WideLess(limit, LoadWide(Word.ExecutionEnd)), WideLess(limit, LoadWide(Word.BusDeadline))));

            Dynarec.Value last = And(Shr(plan, LengthShift), WordsPerKey - 1);
            Dynarec.Value mask = EmitBinary(Dynarec.IrOp.ShiftRight, Constant(ulong.MaxValue),
                Binary(Dynarec.IrOp.Multiply, Sub(U(WordsPerKey - 1), last), U(OpcodeBits)), Dynarec.DataType.I64);
            Dynarec.Value words = ReadChainWord(Space.Chains, Add(offset, U(sizeof(ulong))));
            Dynarec.Value live = ReadChainWord(Space.Words, address);
            Require(WideEquals(EmitBinary(Dynarec.IrOp.And, live, mask, Dynarec.DataType.I64), words));

            Store(Word.Branch, U(0));
            Store(Word.InterruptDelay, U(0));
            Store(Word.ProgramCounter, pc);
            DeferClocks(until, cost);
            Store(Word.FetchAddress, Add(address, Shl(last, InstructionAlignmentShift)));
            Store(Word.Opcode, And(plan, BodyMask));
            Store(Word.Words, words);
            Store(Word.Length, Add(last, U(1)));
            DispatchFetchedInstruction();

            _b.SelectBlock(ordinary);
            AdvanceThroughBus();
            _b.AddDependency(new(OpcodeSpace, AdvanceAddress, sizeof(ushort), FrontendRevision));
            return _b.Finish(_entry);
        }
    }
}
