using J = RetroMediaLab.Chips.Common.Dynarec.Jit;
using N = RetroMediaLab.Chips.CPU.Hitachi.SH4.Sh4PortableConstants;
using static RetroMediaLab.Chips.CPU.Hitachi.SH4.Sh4BlockEndType;
using static RetroMediaLab.Chips.CPU.Hitachi.SH4.Sh4ShilOperation;

namespace RetroMediaLab.Chips.CPU.Hitachi.SH4;

internal sealed partial class Sh4PortableEmitter
{
    private void Call(N.Helper helper, params J.Value[] values)
        => _b.Call((int)helper, null, values, _callbackCycleOffset);

    private J.Value ContextWord(uint offset) => _b.LoadState(checked((int)offset), J.IrType.I32);
    private void ContextWord(uint offset, J.Value value) => _b.StoreState(checked((int)offset), value);

    private J.Destination Destination(J.Value pc)
    {
        J.Value mode = _b.Binary(J.IrOp.Or,
            Extend(And(ContextWord(Sh4ContextLayout.Fpscr), N.FpscrCodeMask), false),
            _b.Binary(J.IrOp.And, _b.LoadState(N.KeyModeOffset, J.IrType.I64),
                _b.Constant(N.MmuMode), J.IrType.I64), J.IrType.I64);
        J.Value variant = _b.Binary(J.IrOp.Or,
            Extend(And(ContextWord(Sh4ContextLayout.SrStatus), N.StatusCodeMask), false),
            _b.Binary(J.IrOp.And, _b.LoadState(N.KeyVariantOffset, J.IrType.I64),
                _b.Constant(~(ulong)uint.MaxValue), J.IrType.I64), J.IrType.I64);
        return new(Extend(pc, false), mode, variant);
    }

    private bool TryEmitControl(Sh4ShilOpcode op)
    {
        switch (op.Operation)
        {
            case shop_jdyn:
            case shop_jcond:
            {
                J.Value value = Read(op.Source1);
                if (!op.Source2.IsNull) value = Add(value, Read(op.Source2));
                Write(op.Destination, value);
                return true;
            }
            case shop_sync_sr:
                Call(N.Helper.SyncSr);
                return true;
            case shop_sync_fpscr:
                Call(N.Helper.SyncFpscr);
                return true;
            case shop_pref:
                Call(N.Helper.Prefetch, Read(op.Source1));
                return true;
            case shop_guard_sr:
            {
                J.Value present = NonZero(And(ContextWord(Sh4ContextLayout.SrStatus), op.Source3.Immediate));
                J.Value invalid = op.Source2.Immediate == (uint)Sh4ExceptionEvent.SlotIllegalInstruction
                    ? Zero(present) : present;
                _b.BeginIf(invalid);
                Call(N.Helper.RaiseException, U(op.Source1.Immediate), U(op.Source2.Immediate));
                J.Value pc = ContextWord(Sh4ContextLayout.Pc);
                _b.Guard(U(1), Destination(pc), J.Exit.Stopped, _instructionCycles);
                _b.EndIf();
                return true;
            }
            case shop_illegal:
                Call(N.Helper.Illegal, Read(op.Source1), Read(op.Source2));
                _b.Guard(U(1), Destination(ContextWord(Sh4ContextLayout.Pc)), J.Exit.Stopped, _instructionCycles);
                return true;
            case shop_debug_1:
                Call(N.Helper.Debug1, Read(op.Source1));
                return true;
            case shop_debug_3:
                Call(N.Helper.Debug3, Read(op.Source1), Read(op.Source2), Read(op.Source3));
                return true;
            default:
                return false;
        }
    }

    private J.Destination FinishGuestBlock()
    {
        J.Value pc;
        switch (_block.BlockType)
        {
            case BET_StaticJump:
            case BET_StaticCall:
                pc = U(_block.BranchAddress);
                break;
            case BET_Cond_0:
            case BET_Cond_1:
            {
                J.Value condition = _block.HasConditionalJump
                    ? ContextWord(Sh4ContextLayout.DynamicPc)
                    : ContextWord(Sh4ContextLayout.SrT);
                condition = _b.Binary(J.IrOp.Equal, condition, U((uint)_block.BlockType & 1u), J.IrType.I32);
                pc = _b.Choose(condition, U(_block.BranchAddress), U(_block.NextAddress));
                break;
            }
            case BET_DynamicJump:
            case BET_DynamicCall:
            case BET_DynamicRet:
            case BET_DynamicIntr:
                pc = ContextWord(Sh4ContextLayout.DynamicPc);
                break;
            case BET_StaticIntr:
                pc = U(_block.NextAddress);
                break;
            default:
                throw new InvalidOperationException(N.StateError);
        }
        ContextWord(Sh4ContextLayout.Pc, pc);
        if (_block.BlockType is BET_StaticIntr or BET_DynamicIntr)
            Call(N.Helper.UpdateInterrupts);
        return Destination(ContextWord(Sh4ContextLayout.Pc));
    }
}
