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

    private Dynarec.Value DispatchAddress(Dynarec.Value pc)
    {
        Dynarec.Value address = Extend(pc, false);
        return _dispatchIssue == 0 ? address : EmitBinary(Dynarec.IrOp.Or, address,
            Constant(Sh4CompilationConstants.DispatchAddress(0, _dispatchIssue)), Dynarec.DataType.I64);
    }

    private int Destination(Dynarec.Value pc, bool publishControl = false)
    {
        Dynarec.Value mode = EmitBinary(Dynarec.IrOp.Or,
            Extend(And(ContextWord(Sh4ContextLayout.Fpscr), Sh4CompilationConstants.FpscrCodeMask), false),
            EmitBinary(Dynarec.IrOp.And, LoadState(Sh4CompilationConstants.KeyModeOffset, Dynarec.DataType.I64),
                Constant(Sh4CompilationConstants.ConfigurationModeMask), Dynarec.DataType.I64), Dynarec.DataType.I64);
        Dynarec.Value variant = EmitBinary(Dynarec.IrOp.Or,
            Extend(And(ContextWord(Sh4ContextLayout.SrStatus), Sh4CompilationConstants.StatusCodeMask), false),
            EmitBinary(Dynarec.IrOp.And, LoadState(Sh4CompilationConstants.KeyVariantOffset, Dynarec.DataType.I64),
                Constant(~(ulong)uint.MaxValue), Dynarec.DataType.I64), Dynarec.DataType.I64);
        // A linked block skips CommitKey. Its checkpoints must see the same control
        // words as the dispatcher, even when FSCHG ran without a managed service.
        Dynarec.StateBinding[] bindings = publishControl
            ? [
                new(Field(Sh4CompilationConstants.KeyModeOffset, Dynarec.DataType.I64), mode),
                new(Field(Sh4CompilationConstants.KeyVariantOffset, Dynarec.DataType.I64), variant)
            ]
            : [];
        return _b.AddExit(new Dynarec.TranslationLocation(_root.Pc, _key.Mode, _key.Variant, 0), bindings, true,
        [
            new(Dynarec.LocationField.Pc, DispatchAddress(pc)),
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
                Guard(U(1), pc, Dynarec.ExitReason.Stop, _instructionCycles);
                EndIf();
                return true;
            }
            case shop_illegal:
                Call(Sh4CompilationConstants.Helper.Illegal, Read(op.Source1), Read(op.Source2));
                Guard(U(1), ContextWord(Sh4ContextLayout.Pc), Dynarec.ExitReason.Stop, _instructionCycles);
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

    private void FinishGuestBlock()
    {
        bool controlMayChange = _controlCheckRequired || _directControlWrite;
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
                int taken = _b.CreateBlock(), notTaken = _b.CreateBlock();
                _b.Branch(condition, taken, notTaken);
                _b.SelectBlock(taken);
                FinishGuestDestination(U(_block.BranchAddress), false, controlMayChange);
                _b.SelectBlock(notTaken);
                FinishGuestDestination(U(_block.NextAddress), false, controlMayChange);
                return;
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
        FinishGuestDestination(pc, _block.BlockType is BET_StaticIntr or BET_DynamicIntr, controlMayChange);
    }

    private void FinishGuestDestination(Dynarec.Value pc, bool updateInterrupts, bool controlMayChange)
    {
        ContextWord(Sh4ContextLayout.Pc, pc);
        if (updateInterrupts)
        {
            controlMayChange = true;
            CallValue(Sh4CompilationConstants.Helper.UpdateInterrupts, Dynarec.DataType.I64);
            pc = ContextWord(Sh4ContextLayout.Pc);
        }

        int dispatch = _b.CreateBlock(), advance = _b.CreateBlock();
        Dynarec.Value ended = EmitBinary(Dynarec.IrOp.LessSigned,
            ContextWord(Sh4ContextLayout.CycleCounter), U(1), Dynarec.DataType.I32);
        _b.Branch(ended, advance, dispatch);

        _b.SelectBlock(advance);
        ContextWord(Sh4ContextLayout.CycleCounter,
            Add(ContextWord(Sh4ContextLayout.CycleCounter), U(Sh4Scheduler.TimeSlice)));
        Dynarec.Value eventDue = EmitBinary(Dynarec.IrOp.LessSigned,
            ContextWord(Sh4ContextLayout.SchedulerNext), U(Sh4Scheduler.TimeSlice), Dynarec.DataType.I32);
        Dynarec.Value interruptPending = NonZero(ContextWord(Sh4ContextLayout.InterruptPending));
        Dynarec.Value debtRemaining = EmitBinary(Dynarec.IrOp.LessSigned,
            ContextWord(Sh4ContextLayout.CycleCounter), U(1), Dynarec.DataType.I32);
        int synchronize = _b.CreateBlock(), advanceOnly = _b.CreateBlock();
        _b.Branch(Or(Or(eventDue, interruptPending), debtRemaining), synchronize, advanceOnly);

        _b.SelectBlock(advanceOnly);
        ContextWord(Sh4ContextLayout.SchedulerNext,
            Sub(ContextWord(Sh4ContextLayout.SchedulerNext), U(Sh4Scheduler.TimeSlice)));
        _b.Jump(dispatch);

        _b.SelectBlock(synchronize);
        CallValue(Sh4CompilationConstants.Helper.SynchronizeTime, Dynarec.DataType.I64);
        FinishNativeDestination(ContextWord(Sh4ContextLayout.Pc), true);

        _b.SelectBlock(dispatch);
        FinishNativeDestination(pc, controlMayChange);
    }

    private void FinishNativeDestination(Dynarec.Value pc, bool controlMayChange)
    {
#if RML_DYNAREC_COUNTERS
        if (_block.ObserveBoundary)
        {
            _b.Exit(Dynarec.ExitReason.Stop, Destination(pc));
            return;
        }
#endif
        // A normal entry has a fixed domain unless an instruction or helper changed it.
        // Resumed entries and directly written controls retain their full publication.
        if (!controlMayChange && _key.Continuation == 0 &&
            (_key.Mode & Sh4CompilationConstants.MmuMode) == 0)
        {
            int destination = _b.AddExit(
                new Dynarec.TranslationLocation(_root.Pc, _key.Mode, _key.Variant, 0), [], true,
                [new(Dynarec.LocationField.Pc, DispatchAddress(pc))]);
            _b.Exit(Dynarec.ExitReason.None, destination);
            return;
        }

        Dynarec.Value mmu = EmitBinary(Dynarec.IrOp.And,
            LoadState(Sh4CompilationConstants.KeyModeOffset, Dynarec.DataType.I64), Constant(Sh4CompilationConstants.MmuMode), Dynarec.DataType.I64);
        Dynarec.Value translated = EmitBinary(Dynarec.IrOp.LessUnsigned, Constant(0UL), mmu, Dynarec.DataType.I32);
        Guard(translated, pc, Dynarec.ExitReason.Stop, _block.GuestCycles);
        _b.Exit(Dynarec.ExitReason.None, Destination(pc, publishControl: _directControlWrite));
    }
}
