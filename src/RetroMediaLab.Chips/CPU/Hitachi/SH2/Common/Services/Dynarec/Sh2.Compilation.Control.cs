using Contracts = RetroMediaLab.Chips.CPU.Hitachi.SH2.Contracts;
using Dynarec = RetroMediaLab.Chips.Common.Dynarec.Dynarec;
using Sh2CompilationConstants = RetroMediaLab.Chips.CPU.Hitachi.SH2.Common.Sh2CompilationConstants;
using InstructionKind = RetroMediaLab.Chips.CPU.Hitachi.SH2.Common.Enums.Sh2InstructionKind;

namespace RetroMediaLab.Chips.CPU.Hitachi.SH2.Common;

internal partial class Sh2<TBus> where TBus : Contracts.ISh2Bus
{
    private sealed partial class PortableInstructionEmitter
    {
        private void RejectDelaySlot()
        {
            if (_length > 1) return; // A sequence can only start outside a delay slot.
            BeginIf(Equal(Load(Sh2CompilationConstants.Word.Branch), Sh2CompilationConstants.ImmediateBranch));
            Call(Sh2CompilationConstants.Helper.IllegalSlot);
            Complete();
            EndIf();
        }

        private void ScheduleBranch(Dynarec.Value address, bool delayed)
        {
            Store(Sh2CompilationConstants.Word.PendingCounter, address);
            Store(Sh2CompilationConstants.Word.Branch, U((uint)(delayed ? Sh2CompilationConstants.DelayedBranch : Sh2CompilationConstants.ImmediateBranch)));
            Charge(_kind is InstructionKind.Bt or InstructionKind.Bf ? Sh2ExecutionConstants.TakenBranchExtraClocks : (uint)Sh2ExecutionConstants.DelayedBranchExtraClocks);
        }
        private void Push(Dynarec.Value value)
        {
            Register(Sh2CompilationConstants.RegisterCount - 1, Sub(Register(Sh2CompilationConstants.RegisterCount - 1), U(sizeof(uint))));
            WriteBus(Register(Sh2CompilationConstants.RegisterCount - 1), value, sizeof(uint));
        }
        private Dynarec.Value SignedLess64(Dynarec.Value first, Dynarec.Value second)
            => EmitBinary(Dynarec.IrOp.LessSigned, first, second, Dynarec.DataType.I32);
        private Dynarec.Value Clamp64(Dynarec.Value value, long minimum, long maximum)
        {
            Dynarec.Value low = Constant(unchecked((ulong)minimum));
            Dynarec.Value high = Constant(unchecked((ulong)maximum));
            Dynarec.Value lower = Choose(SignedLess64(value, low), low, value);
            return Choose(SignedLess64(high, lower), high, lower);
        }
        private void EmitMac(bool word)
        {
            int bytes = word ? sizeof(ushort) : sizeof(uint);
            Dynarec.Value first = ReadBus(Register(Rn), bytes, signed: true);
            Register(Rn, Add(Register(Rn), U((uint)bytes)));
            Dynarec.Value second = ReadBus(Register(Rm), bytes, signed: true);
            Register(Rm, Add(Register(Rm), U((uint)bytes)));
            Dynarec.Value product = EmitBinary(Dynarec.IrOp.Multiply, Wide(first, true), Wide(second, true), Dynarec.DataType.I64);
            Dynarec.Value saturated = StatusBit(Sh2CompilationConstants.SaturationBit);
            if (!word)
            {
                Dynarec.Value sum = EmitBinary(Dynarec.IrOp.Add, Accumulator, product, Dynarec.DataType.I64);
                StoreAccumulator(Choose(saturated, Clamp64(sum, Sh2CompilationConstants.MacLongMinimum, Sh2CompilationConstants.MacLongMaximum), sum));
            }
            else
            {
                BeginIf(Equal(saturated, 0));
                StoreAccumulator(EmitBinary(Dynarec.IrOp.Add, Accumulator, product, Dynarec.DataType.I64));
                EndIf();
                BeginIf(saturated);
                Dynarec.Value sum = EmitBinary(Dynarec.IrOp.Add, Wide(AccumulatorLow, true), product, Dynarec.DataType.I64);
                Dynarec.Value clamped = Clamp64(sum, int.MinValue, int.MaxValue);
                Dynarec.Value high = AccumulatorHigh;
                Dynarec.Value outside = Or(SignedLess64(sum, Constant(unchecked((ulong)(long)int.MinValue))),
                    SignedLess64(Constant((ulong)int.MaxValue), sum));
                StoreAccumulatorParts(Choose(outside, Or(high, U(1)), high), Low32(clamped));
                EndIf();
            }
            Complete();
        }
        private bool TryEmitControl()
        {
            switch (_kind)
            {
                case InstructionKind.Nop: Complete(); return true;
                case InstructionKind.Clrt: SetT(U(0)); Complete(); return true;
                case InstructionKind.Sett: SetT(U(1)); Complete(); return true;
                case InstructionKind.Clrmac: StoreAccumulator(Constant(0UL)); Complete(); return true;
                case InstructionKind.Macl: EmitMac(word: false); return true;
                case InstructionKind.Macw: EmitMac(word: true); return true;
                case InstructionKind.Undecoded:
                    Call(Sh2CompilationConstants.Helper.Illegal);
                    Complete();
                    return true;
                case InstructionKind.Sleep:
                    Call(Sh2CompilationConstants.Helper.Sleep);
                    Complete();
                    return true;
                case InstructionKind.Bt: case InstructionKind.Bf: case InstructionKind.Bts: case InstructionKind.Bfs:
                {
                    RejectDelaySlot();
                    bool whenSet = _kind is InstructionKind.Bt or InstructionKind.Bts;
                    bool delayed = _kind is InstructionKind.Bts or InstructionKind.Bfs;
                    BeginIf(whenSet ? T : Equal(T, 0));
                    uint displacement = unchecked((uint)((sbyte)_opcode * 2 + Sh2CompilationConstants.PcAdvance));
                    ScheduleBranch(Add(Pc, U(displacement)), delayed);
                    EndIf();
                    Complete();
                    return true;
                }
                case InstructionKind.Bra: case InstructionKind.Bsr:
                {
                    RejectDelaySlot();
                    if (_kind == InstructionKind.Bsr) Store(Sh2CompilationConstants.Word.Procedure, Pc);
                    int displacement = ((int)(_opcode & 0x0FFF) << 20) >> 20;
                    ScheduleBranch(Add(Pc, U(unchecked((uint)(displacement * 2 + Sh2CompilationConstants.PcAdvance)))), delayed: true);
                    Complete();
                    return true;
                }
                case InstructionKind.Braf: case InstructionKind.Bsrf:
                    RejectDelaySlot();
                    if (_kind == InstructionKind.Bsrf) Store(Sh2CompilationConstants.Word.Procedure, Pc);
                    ScheduleBranch(Add(Pc, Add(U(Sh2CompilationConstants.PcAdvance), Register(Rn))), delayed: true);
                    Complete();
                    return true;
                case InstructionKind.Jmp: case InstructionKind.Jsr:
                    RejectDelaySlot();
                    if (_kind == InstructionKind.Jsr) Store(Sh2CompilationConstants.Word.Procedure, Pc);
                    ScheduleBranch(Add(Register(Rn), U(Sh2CompilationConstants.PcAdvance)), delayed: true);
                    Complete();
                    return true;
                case InstructionKind.Rts:
                    RejectDelaySlot();
                    ScheduleBranch(Add(Load(Sh2CompilationConstants.Word.Procedure), U(Sh2CompilationConstants.PcAdvance)), delayed: true);
                    Complete();
                    return true;
                case InstructionKind.Rte:
                    RejectDelaySlot();
                    ScheduleBranch(Add(ReadBus(Register(Sh2CompilationConstants.RegisterCount - 1), sizeof(uint)), U(Sh2CompilationConstants.PcAdvance)), delayed: true);
                    Store(Sh2CompilationConstants.Word.Status, And(ReadBus(Add(Register(Sh2CompilationConstants.RegisterCount - 1), U(sizeof(uint))), sizeof(uint)), Sh2CompilationConstants.StatusMask));
                    Register(Sh2CompilationConstants.RegisterCount - 1, Add(Register(Sh2CompilationConstants.RegisterCount - 1), U(sizeof(ulong))));
                    Complete();
                    return true;
                case InstructionKind.Trapa:
                    RejectDelaySlot();
                    Push(Load(Sh2CompilationConstants.Word.Status));
                    Push(Sub(Pc, U(Sh2CompilationConstants.InstructionBytes)));
                    ScheduleBranch(Add(ReadBus(Add(Load(Sh2CompilationConstants.Word.VectorBase), U((uint)(byte)_opcode * sizeof(uint))), sizeof(uint)),
                        U(Sh2CompilationConstants.PcAdvance)), delayed: false);
                    Complete();
                    return true;
                default: return false;
            }
        }
    }
}
