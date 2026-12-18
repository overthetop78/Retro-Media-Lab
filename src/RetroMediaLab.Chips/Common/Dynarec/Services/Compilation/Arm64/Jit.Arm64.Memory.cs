namespace RetroMediaLab.Chips.Common.Dynarec;
internal static partial class Jit
{
    internal sealed partial class Arm64BlockCompiler
    {
        private void EmitMemory(Instruction node, InstructionAllocation allocation)
        {
            Access access = _block.Accesses[node.Auxiliary];
            bool write = node.Op == IrOp.WriteMemory;
            var slow = _emitter.CreateLabel();
            var done = _emitter.CreateLabel();
            if (_identity.Options.FastMemory)
            {
                int preparedVector = write
                    ? PrepareMemoryWrite(access, allocation.Inputs[1])
                    : AllocationConstants.NoRegister;
                EmitMemoryLookup(access, allocation.Inputs[0], write, slow);
                if (write)
                    EmitFastWrite(access, allocation.Inputs[1], preparedVector);
                else
                    EmitFastRead(access, allocation.Result);
                _emitter.Jump(done);
            }
            _emitter.Mark(slow);
            EmitArguments(allocation.Inputs);
            StoreFrame32(FrameOffsets.AccessId, checked((uint)node.Auxiliary));
            EmitNativeCallback(write ? CallbackSlots.WriteMemory : CallbackSlots.ReadMemory,
                allocation.AcrossCall, checked((uint)node.Immediate));
            if (!write)
                EmitCallbackValue(allocation.Result);
            _emitter.Mark(done);
        }
    }
}
