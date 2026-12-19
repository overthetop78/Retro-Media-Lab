namespace RetroMediaLab.Chips.Common.Dynarec;

internal static partial class Jit
{
    internal sealed partial class Arm64BlockCompiler
    {
        private ulong _checkpointPc;
        private uint _checkpointCycles;
        private bool _canRequestDeferred;

        private void StoreFrame64(int offset, ulong value)
        {
            _emitter.MoveImmediate(value, Arm64.Register.X1);
            StoreGeneral(Arm64.Register.X1, Context, offset, sizeof(ulong));
        }
        private void StoreFrame32(int offset, uint value)
        {
            _emitter.MoveImmediate(value, Arm64.Register.X1, wide: false);
            StoreGeneral(Arm64.Register.X1, Context, offset, sizeof(uint));
        }
        private void StoreKey(ulong pc)
        {
            if (!_identity.Options.ParameterizedPc)
                StoreFrame64(FrameOffsets.Pc, pc);
            StoreFrame64(FrameOffsets.Mode, _block.Key.Mode);
            StoreFrame64(FrameOffsets.Variant, _block.Key.Variant);
        }
        private void StoreReason(Exit reason) => StoreFrame32(FrameOffsets.Reason, (uint)reason);
        private void EmitReturn()
        {
            LoadGeneral(Context, FrameOffsets.ReturnAddress, AddressScratch, IntPtr.Size);
            _emitter.JumpRegister(AddressScratch);
        }
        private void EmitEntryGuard()
        {
            if (_hasCallbacks)
                StoreGeneral(Arm64.Register.Zero, Context, FrameOffsets.DynamicCycles, sizeof(ulong));
            EmitPendingExit(_block.Key.Pc, 0);
            LoadGeneral(Context, FrameOffsets.RemainingCycles, Arm64.Register.X0, sizeof(ulong));
            _emitter.MoveImmediate(_block.Terminal.Cycles, Arm64.Register.X1);
            _emitter.Compare(Arm64.Register.X0, Arm64.Register.X1);
            var fits = _emitter.CreateLabel();
            _emitter.Jump(fits, Arm64.Condition.GreaterOrEqual);
            StoreKey(_block.Key.Pc);
            StoreReason(Exit.Budget);
            EmitReturn();
            _emitter.Mark(fits);
        }
        private void EmitCharge(uint baseCycles)
        {
            _emitter.MoveImmediate(baseCycles, Arm64.Register.X0);
            if (_hasCallbacks)
            {
                LoadGeneral(Context, FrameOffsets.DynamicCycles, Arm64.Register.X1, sizeof(ulong));
                _emitter.Add(Arm64.Register.X0, Arm64.Register.X1, Arm64.Register.X0);
            }
            EmitChargeRegister();
        }
        private void EmitChargeCallback()
        {
            LoadGeneral(Context, FrameOffsets.CallbackCycles, Arm64.Register.X0, sizeof(uint));
            LoadGeneral(Context, FrameOffsets.DynamicCycles, Arm64.Register.X1, sizeof(ulong));
            _emitter.Add(Arm64.Register.X0, Arm64.Register.X1, Arm64.Register.X0);
            EmitChargeRegister();
        }
        private void EmitChargeRegister()
        {
            LoadGeneral(Context, FrameOffsets.RemainingCycles, Arm64.Register.X1, sizeof(ulong));
            _emitter.Subtract(Arm64.Register.X1, Arm64.Register.X0, Arm64.Register.X1);
            StoreGeneral(Arm64.Register.X1, Context, FrameOffsets.RemainingCycles, sizeof(ulong));
            LoadGeneral(Context, FrameOffsets.ExecutedCycles, Arm64.Register.X1, sizeof(ulong));
            _emitter.Add(Arm64.Register.X1, Arm64.Register.X0, Arm64.Register.X1);
            StoreGeneral(Arm64.Register.X1, Context, FrameOffsets.ExecutedCycles, sizeof(ulong));
        }
        private void EmitCheckpoint(Instruction node)
        {
            uint cycles = checked((uint)node.High);
            if (_canRequestDeferred)
                EmitPendingExit(node.Immediate, cycles);
            _checkpointPc = node.Immediate;
            _checkpointCycles = cycles;
            _canRequestDeferred = false;
        }
        private void EmitFaultExit()
        {
            StoreKey(_checkpointPc);
            EmitChargeCallback();
            StoreReason(Exit.Fault);
            EmitReturn();
        }
        private Arm64.Emitter.Label JumpIfNoPending()
        {
            LoadGeneral(Context, FrameOffsets.Pending, Arm64.Register.X0, sizeof(uint));
            _emitter.Compare(Arm64.Register.X0, Arm64.Register.Zero, wide: false);
            var clear = _emitter.CreateLabel();
            _emitter.Jump(clear, Arm64.Condition.Equal);
            return clear;
        }
        private void EmitPendingReason()
        {
            LoadGeneral(Context, FrameOffsets.Pending, Arm64.Register.X0, sizeof(uint));
            var done = _emitter.CreateLabel();
            EmitReasonBit(PendingExit.Stop, Exit.Stopped, done);
            EmitReasonBit(PendingExit.CodeChanged, Exit.CodeChanged, done);
            EmitReasonBit(PendingExit.Interrupt, Exit.Interrupt, done);
            StoreReason(Exit.Budget);
            _emitter.Mark(done);
        }
        private void EmitReasonBit(PendingExit bit, Exit reason, Arm64.Emitter.Label done)
        {
            _emitter.MoveImmediate((uint)bit, Arm64.Register.X1, wide: false);
            _emitter.And(Arm64.Register.X0, Arm64.Register.X1, Arm64.Register.X2, wide: false);
            _emitter.Compare(Arm64.Register.X2, Arm64.Register.Zero, wide: false);
            var absent = _emitter.CreateLabel();
            _emitter.Jump(absent, Arm64.Condition.Equal);
            StoreReason(reason);
            _emitter.Jump(done);
            _emitter.Mark(absent);
        }
        private void EmitPendingExit(ulong pc, uint cycles)
        {
            var clear = JumpIfNoPending();
            StoreKey(pc);
            EmitCharge(cycles);
            EmitPendingReason();
            EmitReturn();
            _emitter.Mark(clear);
        }
        private void EmitPendingAfterTerminal()
        {
            var clear = JumpIfNoPending();
            EmitPendingReason();
            EmitReturn();
            _emitter.Mark(clear);
        }
    }
}

internal static partial class Jit
{
    internal sealed partial class Arm64BlockCompiler
    {
        private readonly Stack<Arm64.Emitter.Label> _conditionalEnds = [];

        private void EmitBeginIf(Location condition)
        {
            Arm64.Register value = ReadGeneral(condition, Arm64.Register.X0);
            _emitter.Compare(value, Arm64.Register.Zero, wide: false);
            var end = _emitter.CreateLabel();
            _emitter.Jump(end, Arm64.Condition.Equal);
            _conditionalEnds.Push(end);
        }

        private void EmitEndIf() => _emitter.Mark(_conditionalEnds.Pop());
    }
}

internal static partial class Jit
{
    internal sealed partial class Arm64BlockCompiler
    {
        private void EmitGuard(Instruction node, InstructionAllocation allocation)
        {
            Location condition = allocation.Inputs[0];
            Arm64.Register value = ReadGeneral(condition, Arm64.Register.X0);
            _emitter.Compare(value, Arm64.Register.Zero, wide: false);
            var continueBlock = _emitter.CreateLabel();
            _emitter.Jump(continueBlock, Arm64.Condition.Equal);
            StoreKeyValue(FrameOffsets.Pc, allocation.Inputs[IrConstants.GuardKeyFirstOperand]);
            StoreKeyValue(FrameOffsets.Mode, allocation.Inputs[IrConstants.GuardKeyFirstOperand + 1]);
            StoreKeyValue(FrameOffsets.Variant, allocation.Inputs[IrConstants.GuardVariantOperand]);
            EmitCharge(checked((uint)node.Immediate));
            StoreReason((Exit)checked((uint)node.High));
            EmitReturn();
            _emitter.Mark(continueBlock);
        }
    }
}
