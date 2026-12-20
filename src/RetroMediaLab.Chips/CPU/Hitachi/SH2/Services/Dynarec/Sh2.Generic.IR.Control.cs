using DynarecApi = RetroMediaLab.Chips.Common.Dynarec.Jit;
using Sh2GenericJitConstants = RetroMediaLab.Chips.CPU.Hitachi.SH2.Sh2GenericJitConstants;
using InstructionKind = RetroMediaLab.Chips.CPU.Hitachi.SH2.Sh2InstructionKind;

namespace RetroMediaLab.Chips.CPU.Hitachi.SH2;

public partial class Sh2<TBus> where TBus : Contracts.ISh2Bus
{
    private sealed partial class PortableInstructionEmitter
    {
        private void ScheduleBranch(DynarecApi.Value address, bool delayed)
        {
            Store(Sh2GenericJitConstants.Word.PendingCounter, address);
            Store(Sh2GenericJitConstants.Word.Branch, U((uint)(delayed ? Sh2GenericJitConstants.DelayedBranch : Sh2GenericJitConstants.ImmediateBranch)));
            Charge(1);
        }
        private void Push(DynarecApi.Value value)
        {
            Register(Sh2GenericJitConstants.RegisterCount - 1, Sub(Register(Sh2GenericJitConstants.RegisterCount - 1), U(sizeof(uint))));
            WriteBus(Register(Sh2GenericJitConstants.RegisterCount - 1), value, sizeof(uint));
        }
        private DynarecApi.Value SignedLess64(DynarecApi.Value first, DynarecApi.Value second)
            => _b.Binary(DynarecApi.IrOp.LessSigned, first, second, DynarecApi.IrType.I32);
        private DynarecApi.Value Clamp64(DynarecApi.Value value, long minimum, long maximum)
        {
            DynarecApi.Value low = _b.Constant(unchecked((ulong)minimum));
            DynarecApi.Value high = _b.Constant(unchecked((ulong)maximum));
            DynarecApi.Value lower = _b.Choose(SignedLess64(value, low), low, value);
            return _b.Choose(SignedLess64(high, lower), high, lower);
        }
        private void EmitMac(bool word)
        {
            int bytes = word ? sizeof(ushort) : sizeof(uint);
            DynarecApi.Value first = ReadBus(Register(Rn), bytes, signed: true);
            Register(Rn, Add(Register(Rn), U((uint)bytes)));
            DynarecApi.Value second = ReadBus(Register(Rm), bytes, signed: true);
            Register(Rm, Add(Register(Rm), U((uint)bytes)));
            DynarecApi.Value product = _b.Binary(DynarecApi.IrOp.Multiply, Wide(first, true), Wide(second, true), DynarecApi.IrType.I64);
            DynarecApi.Value saturated = StatusBit(Sh2GenericJitConstants.SaturationBit);
            if (!word)
            {
                DynarecApi.Value sum = _b.Binary(DynarecApi.IrOp.Add, Accumulator, product, DynarecApi.IrType.I64);
                StoreAccumulator(_b.Choose(saturated, Clamp64(sum, Sh2GenericJitConstants.MacLongMinimum, Sh2GenericJitConstants.MacLongMaximum), sum));
            }
            else
            {
                _b.BeginIf(Equal(saturated, 0));
                StoreAccumulator(_b.Binary(DynarecApi.IrOp.Add, Accumulator, product, DynarecApi.IrType.I64));
                _b.EndIf();
                _b.BeginIf(saturated);
                DynarecApi.Value sum = _b.Binary(DynarecApi.IrOp.Add, Wide(AccumulatorLow, true), product, DynarecApi.IrType.I64);
                DynarecApi.Value clamped = Clamp64(sum, int.MinValue, int.MaxValue);
                DynarecApi.Value high = AccumulatorHigh;
                DynarecApi.Value outside = Or(SignedLess64(sum, _b.Constant(unchecked((ulong)(long)int.MinValue))),
                    SignedLess64(_b.Constant((ulong)int.MaxValue), sum));
                StoreAccumulatorParts(_b.Choose(outside, Or(high, U(1)), high), Low32(clamped));
                _b.EndIf();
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
                case InstructionKind.Clrmac: StoreAccumulator(_b.Constant(0UL)); Complete(); return true;
                case InstructionKind.Macl: EmitMac(word: false); return true;
                case InstructionKind.Macw: EmitMac(word: true); return true;
                case InstructionKind.Undecoded:
                    Call(Sh2GenericJitConstants.Helper.Illegal);
                    Complete();
                    return true;
                case InstructionKind.Sleep:
                    Call(Sh2GenericJitConstants.Helper.Sleep);
                    Complete();
                    return true;
                case InstructionKind.Bt: case InstructionKind.Bf: case InstructionKind.Bts: case InstructionKind.Bfs:
                {
                    RejectDelaySlot();
                    bool whenSet = _kind is InstructionKind.Bt or InstructionKind.Bts;
                    bool delayed = _kind is InstructionKind.Bts or InstructionKind.Bfs;
                    _b.BeginIf(whenSet ? T : Equal(T, 0));
                    uint displacement = unchecked((uint)((sbyte)_opcode * 2 + Sh2GenericJitConstants.PcAdvance));
                    ScheduleBranch(Add(Pc, U(displacement)), delayed);
                    _b.EndIf();
                    Complete();
                    return true;
                }
                case InstructionKind.Bra: case InstructionKind.Bsr:
                {
                    RejectDelaySlot();
                    if (_kind == InstructionKind.Bsr) Store(Sh2GenericJitConstants.Word.Procedure, Pc);
                    int displacement = ((int)(_opcode & 0x0FFF) << 20) >> 20;
                    ScheduleBranch(Add(Pc, U(unchecked((uint)(displacement * 2 + Sh2GenericJitConstants.PcAdvance)))), delayed: true);
                    Complete();
                    return true;
                }
                case InstructionKind.Braf: case InstructionKind.Bsrf:
                    RejectDelaySlot();
                    if (_kind == InstructionKind.Bsrf) Store(Sh2GenericJitConstants.Word.Procedure, Pc);
                    ScheduleBranch(Add(Pc, Add(U(Sh2GenericJitConstants.PcAdvance), Register(Rn))), delayed: true);
                    Complete();
                    return true;
                case InstructionKind.Jmp: case InstructionKind.Jsr:
                    RejectDelaySlot();
                    if (_kind == InstructionKind.Jsr) Store(Sh2GenericJitConstants.Word.Procedure, Pc);
                    ScheduleBranch(Add(Register(Rn), U(Sh2GenericJitConstants.PcAdvance)), delayed: true);
                    Complete();
                    return true;
                case InstructionKind.Rts:
                    RejectDelaySlot();
                    ScheduleBranch(Add(Load(Sh2GenericJitConstants.Word.Procedure), U(Sh2GenericJitConstants.PcAdvance)), delayed: true);
                    Complete();
                    return true;
                case InstructionKind.Rte:
                    RejectDelaySlot();
                    ScheduleBranch(Add(ReadBus(Register(Sh2GenericJitConstants.RegisterCount - 1), sizeof(uint)), U(Sh2GenericJitConstants.PcAdvance)), delayed: true);
                    Store(Sh2GenericJitConstants.Word.Status, And(ReadBus(Add(Register(Sh2GenericJitConstants.RegisterCount - 1), U(sizeof(uint))), sizeof(uint)), Sh2GenericJitConstants.StatusMask));
                    Register(Sh2GenericJitConstants.RegisterCount - 1, Add(Register(Sh2GenericJitConstants.RegisterCount - 1), U(sizeof(ulong))));
                    Complete();
                    return true;
                case InstructionKind.Trapa:
                    RejectDelaySlot();
                    Push(Load(Sh2GenericJitConstants.Word.Status));
                    Push(Sub(Pc, U(Sh2GenericJitConstants.InstructionBytes)));
                    ScheduleBranch(Add(ReadBus(Add(Load(Sh2GenericJitConstants.Word.VectorBase), U((uint)(byte)_opcode * sizeof(uint))), sizeof(uint)),
                        U(Sh2GenericJitConstants.PcAdvance)), delayed: false);
                    Complete();
                    return true;
                default: return false;
            }
        }
    }
}
