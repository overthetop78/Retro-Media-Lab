namespace RetroMediaLab.Chips.Common.Dynarec;

internal static partial class Jit
{
    internal sealed partial class X64BlockCompiler
    {
        private void EmitMemory(Instruction node, InstructionAllocation allocation)
        {
            Access access = _block.Accesses[node.Auxiliary];
            bool write = node.Op == IrOp.WriteMemory;
            int? directEnd = null;
            var slow = new List<int>();
            if (_identity.Options.FastMemory)
            {
                int preparedVector = AllocationConstants.NoRegister;
                if (write && !Integer(allocation.Inputs[1].Type))
                    preparedVector = ReadVector(allocation.Inputs[1], VectorScratch);
                EmitMemoryLookup(access, allocation.Inputs[0], write, slow);
                if (write)
                    EmitFastWrite(access, allocation.Inputs[1], preparedVector);
                else
                    EmitFastRead(access, allocation.Result);
                directEnd = _emitter.ReserveJump();
            }

            int slowOffset = _emitter.Position;
            foreach (int patch in slow)
                _emitter.PatchJump(patch, slowOffset);
            EmitArguments(allocation.Inputs);
            _emitter.StoreImmediate(node.Auxiliary, Context, FrameOffsets.AccessId, X64.Width.Dword);
            EmitNativeCallback(write ? CallbackSlots.WriteMemory : CallbackSlots.ReadMemory,
                allocation.AcrossCall, checked((uint)node.Immediate));
            if (!write)
                EmitCallbackValue(allocation.Result);
            if (directEnd is int end)
                _emitter.PatchJump(end, _emitter.Position);
        }
    }
}
