namespace RetroMediaLab.Chips.Common.Dynarec;

internal static partial class Jit
{
    internal sealed partial class X64BlockCompiler
    {
        private void EmitEntryGuard()
        {
            if (_hasCallbacks)
                _emitter.StoreImmediate(0, Context, FrameOffsets.DynamicCycles, X64.Width.Qword);
            EmitPendingExit(_block.Key.Pc, 0);
            _emitter.Load(Context, FrameOffsets.RemainingCycles, X64.Register.Rax, X64.Width.Qword);
            _emitter.MoveImmediate(_block.Terminal.Cycles, X64.Register.Rcx, X64.Width.Qword);
            _emitter.Binary(X64.Arithmetic.Compare, X64.Register.Rcx, X64.Register.Rax, X64.Width.Qword);
            int fits = _emitter.ReserveJump(X64.Condition.GreaterOrEqual);
            StoreKey(_block.Key.Pc);
            StoreReason(Exit.Budget);
            EmitReturn();
            _emitter.PatchJump(fits, _emitter.Position);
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

        private void EmitCharge(uint cycles)
        {
            if (_hasCallbacks)
            {
                _emitter.Load(Context, FrameOffsets.DynamicCycles, X64.Register.Rcx, X64.Width.Qword);
                if (cycles != 0)
                {
                    _emitter.MoveImmediate(cycles, X64.Register.Rdx, X64.Width.Qword);
                    _emitter.Binary(X64.Arithmetic.Add, X64.Register.Rdx, X64.Register.Rcx, X64.Width.Qword);
                }
            }
            else
            {
                if (cycles == 0) return;
                _emitter.MoveImmediate(cycles, X64.Register.Rcx, X64.Width.Qword);
            }
            EmitChargeRegister();
        }

        private void EmitChargeCallback()
        {
            _emitter.Load(Context, FrameOffsets.CallbackCycles, X64.Register.Rcx, X64.Width.Dword);
            _emitter.Load(Context, FrameOffsets.DynamicCycles, X64.Register.Rdx, X64.Width.Qword);
            _emitter.Binary(X64.Arithmetic.Add, X64.Register.Rdx, X64.Register.Rcx, X64.Width.Qword);
            EmitChargeRegister();
        }

        private void EmitChargeRegister()
        {
            _emitter.BinaryStore(X64.Arithmetic.Subtract, X64.Register.Rcx,
                Context, FrameOffsets.RemainingCycles, X64.Width.Qword);
            _emitter.BinaryStore(X64.Arithmetic.Add, X64.Register.Rcx,
                Context, FrameOffsets.ExecutedCycles, X64.Width.Qword);
        }

        private void StoreKey(ulong pc)
        {
            if (!_identity.Options.ParameterizedPc)
                StoreFrame64(FrameOffsets.Pc, pc);
            StoreFrame64(FrameOffsets.Mode, _block.Key.Mode);
            StoreFrame64(FrameOffsets.Variant, _block.Key.Variant);
        }

        private void StoreReason(Exit reason)
            => _emitter.StoreImmediate(unchecked((int)reason), Context,
                FrameOffsets.Reason, X64.Width.Dword);

        private void EmitReturn()
        {
            _emitter.Load(Context, FrameOffsets.ReturnAddress, AddressScratch, X64.Width.Qword);
            _emitter.JumpRegister(AddressScratch);
        }

        private void EmitFaultExit()
        {
            StoreKey(_checkpointPc);
            EmitChargeCallback();
            StoreReason(Exit.Fault);
            EmitReturn();
        }

        private int TestPending()
        {
            _emitter.Load(Context, FrameOffsets.Pending, X64.Register.Rax, X64.Width.Dword);
            _emitter.Test(X64.Register.Rax, X64.Register.Rax, X64.Width.Dword);
            return _emitter.ReserveJump(X64.Condition.Zero);
        }

        private void EmitPendingReason()
        {
            _emitter.Load(Context, FrameOffsets.Pending, X64.Register.Rax, X64.Width.Dword);
            _emitter.TestImmediate((int)PendingExit.Stop, X64.Register.Rax, X64.Width.Dword);
            int notStopped = _emitter.ReserveJump(X64.Condition.Zero);
            StoreReason(Exit.Stopped);
            int stopEnd = _emitter.ReserveJump();
            _emitter.PatchJump(notStopped, _emitter.Position);
            _emitter.TestImmediate((int)PendingExit.CodeChanged, X64.Register.Rax, X64.Width.Dword);
            int notChanged = _emitter.ReserveJump(X64.Condition.Zero);
            StoreReason(Exit.CodeChanged);
            int changeEnd = _emitter.ReserveJump();
            _emitter.PatchJump(notChanged, _emitter.Position);
            _emitter.TestImmediate((int)PendingExit.Interrupt, X64.Register.Rax, X64.Width.Dword);
            int notInterrupted = _emitter.ReserveJump(X64.Condition.Zero);
            StoreReason(Exit.Interrupt);
            int interruptEnd = _emitter.ReserveJump();
            _emitter.PatchJump(notInterrupted, _emitter.Position);
            StoreReason(Exit.Budget);
            _emitter.PatchJump(stopEnd, _emitter.Position);
            _emitter.PatchJump(changeEnd, _emitter.Position);
            _emitter.PatchJump(interruptEnd, _emitter.Position);
        }

        private void EmitPendingExit(ulong pc, uint cycles)
        {
            int clear = TestPending();
            StoreKey(pc);
            EmitCharge(cycles);
            EmitPendingReason();
            EmitReturn();
            _emitter.PatchJump(clear, _emitter.Position);
        }

        private void EmitPendingAfterTerminal()
        {
            int clear = TestPending();
            EmitPendingReason();
            EmitReturn();
            _emitter.PatchJump(clear, _emitter.Position);
        }
    }
}

internal static partial class Jit
{
    internal sealed partial class X64BlockCompiler
    {
        private readonly Stack<int> _conditionalEnds = [];

        private void EmitBeginIf(Location condition)
        {
            X64.Register value = ReadGeneral(condition, X64.Register.Rax);
            _emitter.Test(value, value, X64.Width.Dword);
            _conditionalEnds.Push(_emitter.ReserveJump(X64.Condition.Zero));
        }

        private void EmitEndIf()
            => _emitter.PatchJump(_conditionalEnds.Pop(), _emitter.Position);
    }
}

internal static partial class Jit
{
    internal sealed partial class X64BlockCompiler
    {
        private void EmitGuard(Instruction node, InstructionAllocation allocation)
        {
            Location condition = allocation.Inputs[0];
            X64.Register value = ReadGeneral(condition, X64.Register.Rax);
            _emitter.Test(value, value, X64.Width.Dword);
            int continueBlock = _emitter.ReserveJump(X64.Condition.Zero);
            StoreKeyValue(FrameOffsets.Pc, allocation.Inputs[IrConstants.GuardKeyFirstOperand]);
            StoreKeyValue(FrameOffsets.Mode, allocation.Inputs[IrConstants.GuardKeyFirstOperand + 1]);
            StoreKeyValue(FrameOffsets.Variant, allocation.Inputs[IrConstants.GuardVariantOperand]);
            EmitCharge(checked((uint)node.Immediate));
            StoreReason((Exit)checked((uint)node.High));
            EmitReturn();
            _emitter.PatchJump(continueBlock, _emitter.Position);
        }
    }
}
