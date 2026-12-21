using Dynarec = RetroMediaLab.Chips.Common.Dynarec.Dynarec;
using Sh4CompilationConstants = RetroMediaLab.Chips.CPU.Hitachi.SH4.Sh4CompilationConstants;
using static RetroMediaLab.Chips.CPU.Hitachi.SH4.Sh4BlockEndType;
using static RetroMediaLab.Chips.CPU.Hitachi.SH4.Sh4ShilOperation;

namespace RetroMediaLab.Chips.CPU.Hitachi.SH4;

internal sealed partial class Sh4PortableEmitter
{
    private void Call(Sh4CompilationConstants.Helper helper, params Dynarec.Value[] values)
        => CallService(helper, null, values);

    private Dynarec.Value ContextWord(uint offset) => LoadState(checked((int)offset), Dynarec.DataType.I32);
    private void ContextWord(uint offset, Dynarec.Value value) => StoreState(checked((int)offset), value);

    private int Destination(Dynarec.Value pc)
    {
        Dynarec.Value mode = EmitBinary(Dynarec.IrOp.Or,
            Extend(And(ContextWord(Sh4ContextLayout.Fpscr), Sh4CompilationConstants.FpscrCodeMask), false),
            EmitBinary(Dynarec.IrOp.And, LoadState(Sh4CompilationConstants.KeyModeOffset, Dynarec.DataType.I64),
                Constant(Sh4CompilationConstants.ConfigurationModeMask), Dynarec.DataType.I64), Dynarec.DataType.I64);
        Dynarec.Value variant = EmitBinary(Dynarec.IrOp.Or,
            Extend(And(ContextWord(Sh4ContextLayout.SrStatus), Sh4CompilationConstants.StatusCodeMask), false),
            EmitBinary(Dynarec.IrOp.And, LoadState(Sh4CompilationConstants.KeyVariantOffset, Dynarec.DataType.I64),
                Constant(~(ulong)uint.MaxValue), Dynarec.DataType.I64), Dynarec.DataType.I64);
        return _b.AddExit(new Dynarec.TranslationLocation(_root.Pc, _key.Mode, _key.Variant, 0), [], true,
        [
            new(Dynarec.LocationField.Pc, Extend(pc, false)),
            new(Dynarec.LocationField.Mode, mode),
            new(Dynarec.LocationField.Variant, variant)
        ]);
    }

    private bool TryEmitControl(Sh4ShilOpcode op)
    {
        switch (op.Operation)
        {
            case shop_jdyn:
            case shop_jcond:
            {
                Dynarec.Value value = Read(op.Source1);
                if (!op.Source2.IsNull) value = Add(value, Read(op.Source2));
                Write(op.Destination, value);
                return true;
            }
            case shop_sync_sr:
                Call(Sh4CompilationConstants.Helper.SyncSr);
                return true;
            case shop_sync_fpscr:
                Call(Sh4CompilationConstants.Helper.SyncFpscr);
                return true;
            case shop_pref:
                Call(Sh4CompilationConstants.Helper.Prefetch, Read(op.Source1));
                return true;
            case shop_guard_sr:
            {
                Dynarec.Value present = NonZero(And(ContextWord(Sh4ContextLayout.SrStatus), op.Source3.Immediate));
                Dynarec.Value invalid = op.Source2.Immediate == (uint)Sh4ExceptionEvent.SlotIllegalInstruction
                    ? Zero(present) : present;
                BeginIf(invalid);
                Call(Sh4CompilationConstants.Helper.RaiseException, U(op.Source1.Immediate), U(op.Source2.Immediate));
                Dynarec.Value pc = ContextWord(Sh4ContextLayout.Pc);
                Guard(U(1), Destination(pc), Dynarec.ExitReason.Stop, _instructionCycles);
                EndIf();
                return true;
            }
            case shop_illegal:
                Call(Sh4CompilationConstants.Helper.Illegal, Read(op.Source1), Read(op.Source2));
                Guard(U(1), Destination(ContextWord(Sh4ContextLayout.Pc)), Dynarec.ExitReason.Stop, _instructionCycles);
                return true;
            case shop_debug_1:
                Call(Sh4CompilationConstants.Helper.Debug1, Read(op.Source1));
                return true;
            case shop_debug_3:
                Call(Sh4CompilationConstants.Helper.Debug3, Read(op.Source1), Read(op.Source2), Read(op.Source3));
                return true;
            default:
                return false;
        }
    }

    private int FinishGuestBlock()
    {
        Dynarec.Value pc;
        switch (_block.BlockType)
        {
            case BET_StaticJump:
            case BET_StaticCall:
                pc = U(_block.BranchAddress);
                break;
            case BET_Cond_0:
            case BET_Cond_1:
            {
                Dynarec.Value condition = _block.HasConditionalJump
                    ? ContextWord(Sh4ContextLayout.DynamicPc)
                    : ContextWord(Sh4ContextLayout.SrT);
                condition = EmitBinary(Dynarec.IrOp.Equal, condition, U((uint)_block.BlockType & 1u), Dynarec.DataType.I32);
                pc = Choose(condition, U(_block.BranchAddress), U(_block.NextAddress));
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
                throw new InvalidOperationException(Sh4CompilationConstants.StateError);
        }
        ContextWord(Sh4ContextLayout.Pc, pc);
        if (_block.BlockType is BET_StaticIntr or BET_DynamicIntr)
            CallValue(Sh4CompilationConstants.Helper.UpdateInterrupts, Dynarec.DataType.I64);
        return Destination(ContextWord(Sh4ContextLayout.Pc));
    }
}
