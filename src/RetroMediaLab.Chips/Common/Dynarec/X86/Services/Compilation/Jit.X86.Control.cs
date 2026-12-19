namespace RetroMediaLab.Chips.Common.Dynarec;

internal static partial class Jit
{
    internal sealed partial class X86BlockCompiler
    {
        private ulong _checkpointPc;
        private uint _checkpointCycles;
        private bool _canRequestDeferred;

        private void StoreFrame64(int offset, ulong value)
        {
            StoreConstantWord(Context, offset, unchecked((uint)value));
            StoreConstantWord(Context, checked(offset + sizeof(uint)), unchecked((uint)(value >> (sizeof(uint) * 8))));
        }
        private void StoreKey(ulong pc)
        {
            if (!_identity.Options.ParameterizedPc)
                StoreFrame64(FrameOffsets.Pc, pc);
            StoreFrame64(FrameOffsets.Mode, _block.Key.Mode);
            StoreFrame64(FrameOffsets.Variant, _block.Key.Variant);
        }
        private void StoreReason(Exit reason)
            => StoreConstantWord(Context, FrameOffsets.Reason, (uint)reason);
        private void EmitReturn()
        {
            _emitter.Load(Context, FrameOffsets.ReturnAddress, X86.Register.Ecx);
            _emitter.JumpRegister(X86.Register.Ecx);
        }
        private void EmitEntryGuard()
        {
            if (_hasCallbacks)
                StoreFrame64(FrameOffsets.DynamicCycles, 0);
            EmitPendingExit(_block.Key.Pc, 0);
            _emitter.Load(Context, FrameOffsets.RemainingCycles + sizeof(uint), X86.Register.Edx);
            _emitter.Test(X86.Register.Edx, X86.Register.Edx);
            var insufficient = _emitter.CreateLabel();
            var fits = _emitter.CreateLabel();
            _emitter.Jump(insufficient, X86.Condition.Sign);
            _emitter.Jump(fits, X86.Condition.NotZero);
            _emitter.Load(Context, FrameOffsets.RemainingCycles, X86.Register.Eax);
            _emitter.BinaryImmediate(X86.Arithmetic.Compare, unchecked((int)_block.Terminal.Cycles), X86.Register.Eax);
            _emitter.Jump(fits, X86.Condition.NoCarry);
            _emitter.Mark(insufficient);
            StoreKey(_block.Key.Pc);
            StoreReason(Exit.Budget);
            EmitReturn();
            _emitter.Mark(fits);
        }
        private void EmitCharge(uint baseCycles)
        {
            _emitter.MoveImmediate(baseCycles, X86.Register.Eax);
            _emitter.MoveImmediate(0, X86.Register.Edx);
            if (_hasCallbacks)
                AddDynamicCycles();
            EmitChargePair();
        }
        private void AddDynamicCycles()
        {
            _emitter.BinaryLoad(X86.Arithmetic.Add, Context, FrameOffsets.DynamicCycles, X86.Register.Eax);
            _emitter.BinaryLoad(X86.Arithmetic.AddCarry, Context,
                FrameOffsets.DynamicCycles + sizeof(uint), X86.Register.Edx);
        }
        private void EmitChargeCallback()
        {
            _emitter.Load(Context, FrameOffsets.CallbackCycles, X86.Register.Eax);
            _emitter.MoveImmediate(0, X86.Register.Edx);
            AddDynamicCycles();
            EmitChargePair();
        }
        private void EmitChargePair()
        {
            _emitter.BinaryStore(X86.Arithmetic.Subtract, X86.Register.Eax, Context, FrameOffsets.RemainingCycles);
            _emitter.BinaryStore(X86.Arithmetic.SubtractBorrow, X86.Register.Edx,
                Context, FrameOffsets.RemainingCycles + sizeof(uint));
            _emitter.BinaryStore(X86.Arithmetic.Add, X86.Register.Eax, Context, FrameOffsets.ExecutedCycles);
            _emitter.BinaryStore(X86.Arithmetic.AddCarry, X86.Register.Edx,
                Context, FrameOffsets.ExecutedCycles + sizeof(uint));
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
        private X86.Emitter.Label JumpIfNoPending()
        {
            _emitter.Load(Context, FrameOffsets.Pending, X86.Register.Ecx);
            _emitter.Test(X86.Register.Ecx, X86.Register.Ecx);
            var clear = _emitter.CreateLabel();
            _emitter.Jump(clear, X86.Condition.Zero);
            return clear;
        }
        private void EmitReasonBit(PendingExit bit, Exit reason, X86.Emitter.Label done)
        {
            _emitter.Move(X86.Register.Ecx, X86.Register.Edx);
            _emitter.BinaryImmediate(X86.Arithmetic.And, unchecked((int)bit), X86.Register.Edx);
            var absent = _emitter.CreateLabel();
            _emitter.Jump(absent, X86.Condition.Zero);
            StoreReason(reason);
            _emitter.Jump(done);
            _emitter.Mark(absent);
        }
        private void EmitPendingReason()
        {
            _emitter.Load(Context, FrameOffsets.Pending, X86.Register.Ecx);
            var done = _emitter.CreateLabel();
            EmitReasonBit(PendingExit.Stop, Exit.Stopped, done);
            EmitReasonBit(PendingExit.CodeChanged, Exit.CodeChanged, done);
            EmitReasonBit(PendingExit.Interrupt, Exit.Interrupt, done);
            StoreReason(Exit.Budget);
            _emitter.Mark(done);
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
    internal sealed partial class X86BlockCompiler
    {
        private readonly Stack<X86.Emitter.Label> _conditionalEnds = [];

        private void EmitBeginIf(Location condition)
        {
            X86.Register value = ReadWord(condition, high: false, X86.Register.Eax);
            _emitter.Test(value, value);
            var end = _emitter.CreateLabel();
            _emitter.Jump(end, X86.Condition.Zero);
            _conditionalEnds.Push(end);
        }

        private void EmitEndIf() => _emitter.Mark(_conditionalEnds.Pop());
    }
}

internal static partial class Jit
{
    internal sealed partial class X86BlockCompiler
    {
        private void EmitGuard(Instruction node, InstructionAllocation allocation)
        {
            Location condition = allocation.Inputs[0];
            X86.Register value = ReadWord(condition, high: false, X86.Register.Eax);
            _emitter.Test(value, value);
            var continueBlock = _emitter.CreateLabel();
            _emitter.Jump(continueBlock, X86.Condition.Zero);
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
