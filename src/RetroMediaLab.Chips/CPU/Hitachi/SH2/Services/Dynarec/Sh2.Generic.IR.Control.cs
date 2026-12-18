using J = RetroMediaLab.Chips.Common.Dynarec.Jit;
using N = RetroMediaLab.Chips.CPU.Hitachi.SH2.Sh2GenericJitConstants;
using K = RetroMediaLab.Chips.CPU.Hitachi.SH2.Sh2InstructionKind;

namespace RetroMediaLab.Chips.CPU.Hitachi.SH2;

public partial class Sh2<TBus> where TBus : Contracts.ISh2Bus
{
    private sealed partial class PortableInstructionEmitter
    {
        private void ScheduleBranch(J.Value address, bool delayed)
        {
            Store(N.Word.PendingCounter, address);
            Store(N.Word.Branch, U((uint)(delayed ? N.DelayedBranch : N.ImmediateBranch)));
            Charge(1);
        }
        private void Push(J.Value value)
        {
            Register(N.RegisterCount - 1, Sub(Register(N.RegisterCount - 1), U(sizeof(uint))));
            WriteBus(Register(N.RegisterCount - 1), value, sizeof(uint));
        }
        private J.Value SignedLess64(J.Value first, J.Value second)
            => _b.Binary(J.IrOp.LessSigned, first, second, J.IrType.I32);
        private J.Value Clamp64(J.Value value, long minimum, long maximum)
        {
            J.Value low = _b.Constant(unchecked((ulong)minimum));
            J.Value high = _b.Constant(unchecked((ulong)maximum));
            J.Value lower = _b.Choose(SignedLess64(value, low), low, value);
            return _b.Choose(SignedLess64(high, lower), high, lower);
        }
        private void EmitMac(bool word)
        {
            int bytes = word ? sizeof(ushort) : sizeof(uint);
            J.Value first = ReadBus(Register(Rn), bytes, signed: true);
            Register(Rn, Add(Register(Rn), U((uint)bytes)));
            J.Value second = ReadBus(Register(Rm), bytes, signed: true);
            Register(Rm, Add(Register(Rm), U((uint)bytes)));
            J.Value product = _b.Binary(J.IrOp.Multiply, Wide(first, true), Wide(second, true), J.IrType.I64);
            J.Value saturated = StatusBit(N.SaturationBit);
            if (!word)
            {
                J.Value sum = _b.Binary(J.IrOp.Add, Accumulator, product, J.IrType.I64);
                StoreAccumulator(_b.Choose(saturated, Clamp64(sum, N.MacLongMinimum, N.MacLongMaximum), sum));
            }
            else
            {
                _b.BeginIf(Equal(saturated, 0));
                StoreAccumulator(_b.Binary(J.IrOp.Add, Accumulator, product, J.IrType.I64));
                _b.EndIf();
                _b.BeginIf(saturated);
                J.Value sum = _b.Binary(J.IrOp.Add, Wide(AccumulatorLow, true), product, J.IrType.I64);
                J.Value clamped = Clamp64(sum, int.MinValue, int.MaxValue);
                J.Value high = AccumulatorHigh;
                J.Value outside = Or(SignedLess64(sum, _b.Constant(unchecked((ulong)(long)int.MinValue))),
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
                case K.Nop: Complete(); return true;
                case K.Clrt: SetT(U(0)); Complete(); return true;
                case K.Sett: SetT(U(1)); Complete(); return true;
                case K.Clrmac: StoreAccumulator(_b.Constant(0UL)); Complete(); return true;
                case K.Macl: EmitMac(word: false); return true;
                case K.Macw: EmitMac(word: true); return true;
                case K.Undecoded:
                    Call(N.Helper.Illegal);
                    Complete();
                    return true;
                case K.Sleep:
                    Call(N.Helper.Sleep);
                    Complete();
                    return true;
                case K.Bt: case K.Bf: case K.Bts: case K.Bfs:
                {
                    RejectDelaySlot();
                    bool whenSet = _kind is K.Bt or K.Bts;
                    bool delayed = _kind is K.Bts or K.Bfs;
                    _b.BeginIf(whenSet ? T : Equal(T, 0));
                    uint displacement = unchecked((uint)((sbyte)_opcode * 2 + N.PcAdvance));
                    ScheduleBranch(Add(Pc, U(displacement)), delayed);
                    _b.EndIf();
                    Complete();
                    return true;
                }
                case K.Bra: case K.Bsr:
                {
                    RejectDelaySlot();
                    if (_kind == K.Bsr) Store(N.Word.Procedure, Pc);
                    int displacement = ((int)(_opcode & 0x0FFF) << 20) >> 20;
                    ScheduleBranch(Add(Pc, U(unchecked((uint)(displacement * 2 + N.PcAdvance)))), delayed: true);
                    Complete();
                    return true;
                }
                case K.Braf: case K.Bsrf:
                    RejectDelaySlot();
                    if (_kind == K.Bsrf) Store(N.Word.Procedure, Pc);
                    ScheduleBranch(Add(Pc, Add(U(N.PcAdvance), Register(Rn))), delayed: true);
                    Complete();
                    return true;
                case K.Jmp: case K.Jsr:
                    RejectDelaySlot();
                    if (_kind == K.Jsr) Store(N.Word.Procedure, Pc);
                    ScheduleBranch(Add(Register(Rn), U(N.PcAdvance)), delayed: true);
                    Complete();
                    return true;
                case K.Rts:
                    RejectDelaySlot();
                    ScheduleBranch(Add(Load(N.Word.Procedure), U(N.PcAdvance)), delayed: true);
                    Complete();
                    return true;
                case K.Rte:
                    RejectDelaySlot();
                    ScheduleBranch(Add(ReadBus(Register(N.RegisterCount - 1), sizeof(uint)), U(N.PcAdvance)), delayed: true);
                    Store(N.Word.Status, And(ReadBus(Add(Register(N.RegisterCount - 1), U(sizeof(uint))), sizeof(uint)), N.StatusMask));
                    Register(N.RegisterCount - 1, Add(Register(N.RegisterCount - 1), U(sizeof(ulong))));
                    Complete();
                    return true;
                case K.Trapa:
                    RejectDelaySlot();
                    Push(Load(N.Word.Status));
                    Push(Sub(Pc, U(N.InstructionBytes)));
                    ScheduleBranch(Add(ReadBus(Add(Load(N.Word.VectorBase), U((uint)(byte)_opcode * sizeof(uint))), sizeof(uint)),
                        U(N.PcAdvance)), delayed: false);
                    Complete();
                    return true;
                default: return false;
            }
        }
    }
}
